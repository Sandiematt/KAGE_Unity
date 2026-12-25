// A drawing of the sprite Kage laid over his gear by the depth of its sheet (KageDresser). No camera draws it.
// The colour is the sheet's own texel. The depth is found again for each of a pixel's samples, so an arm in front of a breastplate has a smooth edge.
Shader "Kage/Body"
{
    Properties
    {
        _MainTex ("Sheet", 2D) = "black" {}
        _DepthTex ("Depth", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_DepthTex);
            float4 _BodyRect;       // where he lies in the picture: x, y, width, height in pixels
            float4 _BodySheet;      // the corner of the drawing on its sheet, pixels; sheet pixels in a pixel of the picture
            float4 _GearSize;       // 2 / width, 2 / height

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 middle : TEXCOORD0;              // on the sheet, pixels, at the middle of the pixel
                sample float2 at : TEXCOORD1;           // the same at each of its samples
            };

            Varyings vert(float3 corner : POSITION)
            {
                Varyings o;
                float2 at = (_BodyRect.xy + corner.xy * _BodyRect.zw) * _GearSize.xy - 1;
                #if UNITY_UV_STARTS_AT_TOP
                at.y = -at.y;
                #endif
                o.positionCS = float4(at, UNITY_NEAR_CLIP_VALUE, 1);
                o.middle = o.at = _BodySheet.xy + corner.xy * _BodyRect.zw * _BodySheet.z;
                return o;
            }

            // The depth sheet is half as large, counts from the same corner and holds 0 where he is not. Four of its texels lie round a sample. Where they are of
            // one surface their depth is blended. Where a near and a far one meet, the sample is on the one that has more of it: that gives the edge its line, and
            // no depth between the two that nothing has. Block compression may leave a little where nothing was, so the first few steps count as nothing too.
            float Depth(float2 sheet)
            {
                float2 t = sheet * .5 - .5;
                int2 i = (int2)floor(t);
                float2 f = t - i;
                float4 v = 255 * float4(LOAD_TEXTURE2D(_DepthTex, i).r, LOAD_TEXTURE2D(_DepthTex, i + int2(1, 0)).r,
                                        LOAD_TEXTURE2D(_DepthTex, i + int2(0, 1)).r, LOAD_TEXTURE2D(_DepthTex, i + int2(1, 1)).r);
                float4 w = float4((1 - f.x) * (1 - f.y), f.x * (1 - f.y), (1 - f.x) * f.y, f.x * f.y) + 1e-4;
                w *= v > 4.5;
                float whole = dot(w, 1);
                if (whole <= 0) return max(max(v.x, v.y), max(v.z, v.w)) > .5 ? 1 : 255;
                float low = min(min(w.x > 0 ? v.x : 999, w.y > 0 ? v.y : 999), min(w.z > 0 ? v.z : 999, w.w > 0 ? v.w : 999));
                float high = max(max(w.x > 0 ? v.x : 0, w.y > 0 ? v.y : 0), max(w.z > 0 ? v.z : 0, w.w > 0 ? v.w : 0));
                if (high - low > 7)     // 2.5 mm
                {
                    float4 nearer = w * (v < (low + high) * .5);
                    float share = dot(nearer, 1);
                    w = share * 2 >= whole ? nearer : w - nearer;
                }
                return dot(w, v) / dot(w, 1);
            }

            float4 frag(Varyings i, out float depth : SV_Depth) : SV_Target
            {
                float4 c;
                if (_BodySheet.z > .99) c = LOAD_TEXTURE2D(_MainTex, (int2)floor(i.middle));
                else
                {
                    float2 size;
                    _MainTex.GetDimensions(size.x, size.y);
                    c = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, i.middle / size, 0);
                }
                clip(c.a - .001);
                // the sheet holds 1 + 254 parts of 90 mm
                float d = saturate((Depth(i.at) - 1) / 254);
                #if UNITY_REVERSED_Z
                depth = 1 - d;
                #else
                depth = d;
                #endif
                return float4(c.rgb * c.a, c.a);
            }
            ENDHLSL
        }
    }
}
