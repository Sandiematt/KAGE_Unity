Shader "Kage/AkariToon3D"
{
    Properties
    {
        _MainTex ("Lacquer", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Ink ("Shadow", Color) = (0.063,0.035,0.114,1)
        [HDR] _Gold ("Gold edge", Color) = (0.83,0.69,0.42,1)
        [HDR] _Crimson ("Crimson edge", Color) = (0.914,0.11,0.333,1)
        _EdgeMask ("Trim (R gold, G crimson)", 2D) = "black" {}
        _Dusk ("Far hand", Range(0,1)) = 0
        [HideInInspector] _Hannya ("Hannya gold and eyes", Float) = 0
        _FlashColor ("Flash", Color) = (1,1,1,1)
        _Flash ("Flash amount", Range(0,1)) = 0
    }
    SubShader
    {
        // Keep the fighter's sorting order. Place the solid mesh behind the Z=0
        // painting plane so its own depth buffer never clips a later fist or tell.
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        ZWrite On
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_EdgeMask); SAMPLER(sampler_EdgeMask);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST, _Color, _Ink, _Gold, _Crimson, _FlashColor;
                float _Flash, _Dusk, _Hannya;
            CBUFFER_END
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalVS : TEXCOORD1;
            };
            Varyings vert(float3 pos : POSITION, float3 n : NORMAL, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(pos);
                o.normalVS = TransformWorldToViewDir(TransformObjectToWorldNormal(n));
                o.uv = TRANSFORM_TEX(uv, _MainTex);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half4 paint = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                // Where a bevel wraps beyond the print, show the dark metal underneath.
                paint.rgb = lerp(_Ink.rgb, paint.rgb, paint.a);
                clip(_Color.a - 0.001);
                // Orthographic eye is +Z in view space. Face the visible side
                // toward it irrespective of triangle winding or mirrored scale.
                float3 n = SafeNormalize(i.normalVS);
                n *= n.z < 0 ? -1 : 1;
                half key = dot(n, float3(-0.42, 0.65, 0.63));
                half3 lacquer = lerp(_Ink.rgb, paint.rgb, 0.45 + 0.35 * step(0.24, key) + 0.2 * step(0.65, key));
                half rim = step(n.z, 0.32);
                half spec = step(0.94, key);
                half2 mask = SAMPLE_TEXTURE2D(_EdgeMask, sampler_EdgeMask, i.uv).rg;
                half3 trim = mask.r * _Gold.rgb + mask.g * _Crimson.rgb;
                half3 c = lacquer + paint.rgb * (0.24 * spec + 0.35 * rim) + trim * (0.24 + 0.76 * rim);
                if (_Hannya > 0)
                {
                    // Gild the horn tips and let only the painted eye slits catch light.
                    half gold = smoothstep(.882, .963, i.uv.y);
                    half slit = step(.377, i.uv.y) * step(i.uv.y, .48) * smoothstep(.32, .8, paint.r);
                    c = lerp(c, _Gold.rgb * (.62 + .3 * rim), gold);
                    c += slit * (.32 * _Crimson.rgb + half3(.2,.05,.06));
                }
                half grey = dot(c, half3(0.299, 0.587, 0.114));
                c = lerp(c, lerp(grey.xxx, c, 0.75) * 0.6 + half3(0.051, 0.019, 0.050) * 0.4, _Dusk);
                return half4(lerp(c, _FlashColor.rgb, _Flash), 1) * _Color;
            }
            ENDHLSL
        }
    }
}
