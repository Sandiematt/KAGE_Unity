// The finished picture of the sprite Kage in his gear (KageDresser), and the copies its ghosts keep. The texture holds colour times alpha.
// While he stands he breathes (Breath.hlsl): the finished picture is bent, so his gear and his weapon go with him. A copy has no breath, _BreathAt.w is 0.
// _Color, _FlashColor and _Flash mean what they mean in Kage/Unlit, so whatever tints, flashes and fades a sprite does the same to him.
Shader "Kage/Dressed"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "black" {}
        [HDR] _Color ("Tint", Color) = (1,1,1,1)
        [HDR] _FlashColor ("Flash Colour", Color) = (1,1,1,1)
        _Flash ("Flash Amount", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        ZTest LEqual
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../Breath.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 at : TEXCOORD1;          // the place in the world; z: 1 when it breathes
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            float4 _MainTex_ST;
            float4 _Color;
            float4 _FlashColor;
            float _Flash;

            Varyings vert(Attributes v)
            {
                Varyings o;
                float breathes = _BreathAt.w > 0;
                // a margin, so that what rises is not cut off at the picture's edge
                float2 out_ = (v.uv * 2 - 1) * .05 * breathes;
                float3 world = TransformObjectToWorld(v.positionOS.xyz + float3(out_, 0));
                o.positionCS = TransformWorldToHClip(world);
                o.at = float3(world.xy, breathes);
                o.color = v.color;
                o.uv = TRANSFORM_TEX((v.uv + out_), _MainTex);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float seen = 1;
                if (i.at.z > 0)
                {
                    // from metres to the picture: it lies square on the screen, mirrored or not
                    float2 by = Breathe(i.at.xy);
                    float4x4 back = GetWorldToObjectMatrix();
                    uv -= by * float2(back[0][0], back[1][1]) * _MainTex_ST.xy;
                    seen = all(uv == clamp(uv, 0, _MainTex_ST.xy));
                }
                half4 c = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0) * seen;
                c *= half4(i.color.rgb * i.color.a, i.color.a);
                c.rgb = lerp(c.rgb, _FlashColor.rgb * c.a, _Flash);
                c *= half4(_Color.rgb * _Color.a, _Color.a);
                return c;
            }
            ENDHLSL
        }
    }
}
