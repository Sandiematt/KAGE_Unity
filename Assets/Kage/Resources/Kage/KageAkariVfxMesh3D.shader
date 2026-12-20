Shader "Kage/AkariVfxMesh3D"
{
    Properties
    {
        _MainTex ("Ink", 2D) = "white" {}
        _NoiseTex ("Erosion", 2D) = "gray" {}
        [HDR] _Color ("Tint", Color) = (1,1,1,1)
        _PhaseDark ("Ink shadow", Color) = (0.063,0.035,0.114,1)
        _PhaseBase ("Body", Color) = (0.914,0.11,0.333,1)
        _PhaseHigh ("Rim", Color) = (1,0.596,0.678,1)
        _ScrollSpeed ("UV per second", Vector) = (0,0,0,0)
        _Dissolve ("Dissolve", Range(0,1)) = 0
        [HideInInspector] _Bite ("Jaw closure", Float) = 0
        [HideInInspector] _SolarEye ("Winged eye", Float) = 0
        [HideInInspector] _Wind ("Wind bands", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST, _NoiseTex_ST, _Color, _PhaseDark, _PhaseBase, _PhaseHigh, _ScrollSpeed;
                float _Dissolve, _SrcBlend, _DstBlend, _Bite, _SolarEye, _Wind;
            CBUFFER_END
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;
                float3 normalVS : TEXCOORD1;
                half4 color : COLOR;
            };
            Varyings vert(float3 pos : POSITION, float3 n : NORMAL, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                // Pull the teeth together while the corners stay at the hinge.
                if (_Bite > 0)
                    pos.y -= sign(pos.y) * min(abs(pos.y), 0.18) * _Bite * saturate(1.25 - 2.5 * abs(pos.x));
                o.pos = TransformObjectToHClip(pos);
                o.normalVS = TransformWorldToViewDir(TransformObjectToWorldNormal(n));
                float2 scroll = _Time.y * _ScrollSpeed.xy;
                o.uv = float4(TRANSFORM_TEX(uv, _MainTex) + scroll, TRANSFORM_TEX(uv, _NoiseTex) - scroll);
                o.color = color;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                // Akari's Effekseer T_NoiseTile02 stores its variation in alpha.
                half noise = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, frac(i.uv.zw)).a;
                half cut = noise + 0.05 - 1.06 * _Dissolve;
                clip(cut);
                half4 ink = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, frac(i.uv.xy));
                float3 n = SafeNormalize(i.normalVS);
                half fresnel = 1 - saturate(abs(n.z));
                half band = abs(dot(n, float3(-0.42, 0.65, 0.63)));
                half3 c = lerp(_PhaseDark.rgb, _PhaseBase.rgb, 0.2 + 0.65 * step(0.55, band));
                half edge = max(smoothstep(0.43, 0.62, fresnel), 1 - step(0.04, cut));
                c = lerp(c, _PhaseHigh.rgb, edge);
                if (_Wind > 0)
                {
                    half wave = frac(3 * i.uv.x + 2 * i.uv.y + noise * .19);
                    c = lerp(c, _PhaseHigh.rgb, .64 * step(.88, wave));
                    ink.a *= smoothstep(.02, .34, wave);
                }
                if (_SolarEye > 0)
                {
                    // Elliptical gold iris on the boss of the relief, anchored to the unscrolled UV.
                    float2 d = (i.uv.xy - _Time.y * _ScrollSpeed.xy - float2(.5, .249)) * float2(7.4, 8.9);
                    float lid = abs(d.y) + .9 * d.x * d.x;
                    float radius = length(d * float2(1.7, 1));
                    c = lerp(c, _PhaseDark.rgb, 1 - smoothstep(.97, 1.03, lid));
                    half3 iris = _PhaseHigh.rgb * (.62 + .38 * step(.65, radius));
                    iris *= 1 - .65 * smoothstep(.79, .85, radius);
                    c = lerp(c, iris, 1 - smoothstep(.75, .81, lid));
                    c = lerp(c, _PhaseDark.rgb, 1 - smoothstep(.12, .16, abs(d.x) + .29 * d.y * d.y));
                    c += _PhaseHigh.rgb * (1 - smoothstep(.055, .09, length(d + float2(.15,-.2))));
                }
                return half4(c, 1) * ink * i.color * _Color;
            }
            ENDHLSL
        }
    }
}
