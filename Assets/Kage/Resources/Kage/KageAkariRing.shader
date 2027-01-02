// Akari's ten rings: dark lacquer with gold standing out of it (Akari_RingRelief.png). AkariRingMesh turns them in the three dimensions of the stage and lights every corner; here the light falls into three flat
// steps, as it does on her drawing, and a ring that attacks glows in the engraving.
Shader "Kage/AkariRing"
{
    Properties
    {
        _MainTex ("Relief: red the gold, green its edges", 2D) = "black" {}
        _Hollow ("In the violet of an echo", Float) = 0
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
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Hollow.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _Hollow;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 metal : COLOR;            // the colour of the engraving, and how much of the ring is there
                float4 uv : TEXCOORD0;          // place on the relief, light, heat (below 0: a flat edge with no engraving)
                half4 lacquer : TEXCOORD1;
            };
            struct Varyings
            {
                float4 pos : SV_POSITION;
                half4 metal : COLOR;
                float4 uv : TEXCOORD0;
                half4 lacquer : TEXCOORD1;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.positionOS.xyz);
                o.metal = v.metal;
                o.uv = v.uv;
                o.lacquer = v.lacquer;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half2 relief = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.xy).rg;
                half light = i.uv.z, heat = max(0, i.uv.w), plain = step(i.uv.w, -0.5);
                half lit = smoothstep(-0.12, 0.06, light), shine = smoothstep(0.70, 0.80, light);
                half3 lacquer = i.lacquer.rgb * (0.7 + 1.1 * lit) + i.metal.rgb * (0.05 + 0.34 * shine);
                half3 metal = i.metal.rgb * (0.42 + 0.5 * lit + 1.0 * shine) * (0.45 + 1.1 * relief.g);
                half3 c = lerp(lacquer, metal, relief.r);
                c += i.metal.rgb * heat * (0.03 + 0.85 * relief.r) + heat * heat * 0.10 * relief.r;
                c = lerp(c, i.lacquer.rgb, plain);
                if (_Hollow > 0.5) c = HollowFx(c, _Hollow, 0);
                return half4(c, i.metal.a);
            }
            ENDHLSL
        }
    }
}
