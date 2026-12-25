// The contour of Iwakudaki's thrown stones: the mesh pushed out by _Line metres on the screen, its far side alone, in ink. Drawn before the stone itself.
Shader "Kage/Weapons/IwakudakiInk"
{
    Properties
    {
        _Fault ("Heat, phase, floor", Vector) = (1,0,-0.025,0)
        _Line ("Line, metres", Float) = 0.014
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Front
        ZWrite On
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Fault;
                float _Line;
            CBUFFER_END
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float height : TEXCOORD0;
            };

            Varyings vert(float3 p : POSITION, float3 normal : NORMAL)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(p);
                float2 away = TransformObjectToWorldNormal(normal).xy;
                world.xy += away * (_Line / max(length(away), 1e-3));
                o.pos = TransformWorldToHClip(world);
                o.height = world.y;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                clip(i.height - _Fault.z);
                return half4(.004, .003, .0037, 1);       // #0D0A0C
            }
            ENDHLSL
        }
    }
}
