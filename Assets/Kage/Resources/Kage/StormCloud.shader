// The inked storm clouds over the Gate Bridge (StormClouds.cs). Their picture holds no colours but four maps, made from Tripo's clouds by Tools/tripo_ink:
//   R how much light from above a place gets, G the ink line, B how soon lightning behind and inside the cloud shows there (thin edges and folds first), A the cloud.
// The tones are cut here, at the size the cloud has on the screen, so every edge is hard and none is blurred by a zoom. Lightning is a fourth and a fifth tone that eats its way in from the rim.
Shader "Kage/StormCloud"
{
    Properties
    {
        _MainTex ("Maps", 2D) = "black" {}
        _Color ("Alpha: a flash over all of it", Color) = (1,1,1,0)
        _FarDark ("Far, underside", Color) = (0.227,0.082,0.188,1)
        _FarMid ("Far, body", Color) = (0.353,0.122,0.235,1)
        _FarLight ("Far, top", Color) = (0.486,0.184,0.29,1)
        _NearDark ("Near, underside", Color) = (0.078,0.039,0.102,1)
        _NearMid ("Near, body", Color) = (0.133,0.067,0.165,1)
        _NearLight ("Near, top", Color) = (0.22,0.125,0.235,1)
        _Ink ("Ink", Color) = (0.055,0.027,0.071,1)
        _Rim ("Rim by the moon", Color) = (0.824,0.235,0.275,1)
        _Flash ("Lightning", Color) = (0.961,0.251,0.29,1)
        _Hot ("Lightning, its heart", Color) = (1,0.827,0.749,1)
        _Churn ("Clocks of the churning", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;       // r: 0 far to 1 near, g: lightning, b: the moon's light on the rim, a: opacity
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 at : TEXCOORD1;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST, _Color;
                float4 _FarDark, _FarMid, _FarLight, _NearDark, _NearMid, _NearLight, _Ink, _Rim, _Flash, _Hot;
                float4 _Churn;
            CBUFFER_END

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                o.at = v.positionOS.xy;
                return o;
            }

            // A hard step with one pixel of smoothing, however large the picture is drawn.
            float Cut(float value, float at)
            {
                float w = max(fwidth(value), 1e-4);
                return saturate((value - at) / w + .5);
            }

            half4 frag (Varyings i) : SV_Target
            {
                // The billows roll over slowly: the picture is pulled about by a few thousandths, along waves that stand in the sky while the cloud passes through them.
                float2 roll = float2(sin(i.at.y * 3.1 + _Churn.x) + .6 * sin(i.at.x * 2.3 - _Churn.y), sin(i.at.x * 2.7 + _Churn.z) + .6 * sin(i.at.y * 3.7 - _Churn.w));
                float4 map = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv + roll * float2(.0011, .0022));
                float near_ = i.color.r, lit = saturate(i.color.g + _Color.a);

                float3 dark = lerp(_FarDark.rgb, _NearDark.rgb, near_), mid = lerp(_FarMid.rgb, _NearMid.rgb, near_), light = lerp(_FarLight.rgb, _NearLight.rgb, near_);
                float3 c = lerp(dark, mid, Cut(map.r, .36));
                c = lerp(c, light, Cut(map.r, .66));
                // the moon's light along the edge, where the cloud is thin
                c = lerp(c, _Rim.rgb, Cut(map.b, .86) * i.color.b);
                // lightning: from the rim inwards as it grows, its heart hot
                c = lerp(c, _Flash.rgb, Cut(map.b, 1.02 - .92 * lit) * step(.03, lit));
                c = lerp(c, _Hot.rgb, Cut(map.b, 1.42 - .74 * lit) * step(.55, lit));
                c = lerp(c, _Ink.rgb, map.g);
                return half4(c, map.a * i.color.a);
            }
            ENDHLSL
        }
    }
}
