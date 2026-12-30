// The flames about Akari. Two layers of one painted tile (Akari_Flames.png) rise behind her, sway, are eaten away towards the rim of the place they have, and take the colours of her phase:
// ink where they are thinnest, so that they stand on a bright stage too, then their body, their rim and a hot middle. The colours come out premultiplied: the ink covers, the light adds.
Shader "Kage/AkariFlames"
{
    Properties
    {
        _MainTex ("Flames", 2D) = "black" {}
        _Ink ("Ink", Color) = (0.3,0,0.1,1)
        _Body ("Body", Color) = (1,0.3,0.6,1)
        [HDR] _Rim ("Rim", Color) = (1,0.6,0.8,1)
        [HDR] _Core ("Core", Color) = (1,0.9,1,1)
        _Place ("Half width, height, how much of them, time", Vector) = (1,3,1,0)
        _Lean ("Blown sideways, drawn together, start", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST, _Ink, _Body, _Rim, _Core, _Place, _Lean;
            CBUFFER_END

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 at : TEXCOORD0;          // metres from the middle of her feet
                float4 uv : TEXCOORD1;          // the two layers
            };

            float2 Layer(float2 at, float scale, float speed, float off, float sway)
            {
                float t = _Place.w;
                float x = at.x / (1 + 0.10 * max(0, at.y)) * (1 + 0.35 * _Lean.y);
                x += sway * sin(at.y * 2.3 - t * 3.1 + off * 5) * (0.2 + 0.3 * max(0, at.y));
                return float2(x / (1.6 * scale) + off, 1 + at.y / (3.2 * scale) - t * speed / scale - off * 1.7);
            }

            // The card has rows enough for the sway, so all of this is done at its corners.
            Varyings vert(float4 pos : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.at = uv;
                float3 p = pos.xyz;
                p.x += _Lean.x * uv.y * uv.y * 0.16;
                o.pos = TransformObjectToHClip(p);
                o.uv = float4(Layer(uv, 1.25, 0.55, 0.13, 0.16), Layer(uv, 0.8, 0.85, 0.57, 0.12));
                return o;
            }

            half4 Tint(half l)
            {
                half cover = smoothstep(0.05, 0.3, l) * 0.92;
                half3 c = lerp(_Ink.rgb, _Body.rgb, smoothstep(0.05, 0.35, l)) * cover;
                c += _Rim.rgb * (smoothstep(0.28, 0.85, l) * 0.7) + _Core.rgb * (smoothstep(0.7, 1.0, l) * 0.8);
                return half4(c, cover);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float up = saturate(i.at.y / _Place.y), round = up * sqrt(up);
                half2 rim = smoothstep(half2(0.44, 0.42), half2(1.0, 1.0), half2(abs(i.at.x) / (_Place.x * (1 - 0.55 * round)), up));
                half cut = 0.05 + 0.95 * rim.x + 0.95 * rim.y + (1 - _Place.z);
                half foot = smoothstep(-0.05, 0.12, i.at.y);
                half2 l = half2(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.xy).r, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.zw).r);
                l = saturate((l * 1.16 + 0.12 * _Lean.z - cut) / max(0.2, 1 - 0.55 * cut)) * foot * half2(0.7, 1);
                // nothing is left at the rim of its place: scraps there looked like scratches on the picture
                half edge = max(rim.x, rim.y);
                l *= 1 - edge * edge * edge;
                half4 far = Tint(l.x), near = Tint(l.y);
                return half4(far.rgb * (1 - near.a) + near.rgb, far.a * (1 - near.a) + near.a);
            }
            ENDHLSL
        }
    }
}
