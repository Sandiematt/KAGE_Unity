// The dark rim round the water dragon's head: its hull pushed out along the normals and filled flat, drawn under the head (MizuchiHead.shader).
Shader "Kage/MizuchiInk"
{
    Properties
    {
        _Deep ("Abyss", Color) = (0, .078, .157, 1)
        _Flow ("Travel, dissolve, light, rim in mesh units", Vector) = (0, 0, 1, .02)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Deep, _Flow;
            CBUFFER_END

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 p : TEXCOORD0;
            };

            Varyings vert(float3 p : POSITION, float3 n : NORMAL)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(p + n*_Flow.w);
                o.p = p;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // The same cut as the head's, so the rim breaks up with it.
                float3 p = i.p;
                float phase = 12*p.x + _Flow.x + 4*abs(p.z);
                float crest = sin(26*p.y + 2*sin(phase) + sin(phase*1.7 + 9*p.y));
                clip(.76 - .77*p.x + .13*crest - 1.3*_Flow.y);
                return half4(_Deep.rgb, 1);
            }
            ENDHLSL
        }
    }
}
