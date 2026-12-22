Shader "Kage/YariSilk"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Back
        ZWrite On
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                // Centre and cross-section vector in the mirrored Tenrin stage.
                float4 _Spine[37];
                float4 _Weave; // intervals, phase, light, stage depth
            CBUFFER_END

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 n : TEXCOORD0;
                float2 silk : TEXCOORD1;
            };

            Varyings vert(float3 p : POSITION, float3 n : NORMAL)
            {
                // The straight Tripo braid runs from 0 to 1 on X with radius .052.
                float along = saturate(p.x) * _Weave.x;
                int j = min((int)along, (int)_Weave.x - 1);
                float4 section = lerp(_Spine[j], _Spine[j+1], along-j);
                float width = length(section.zw);
                float2 up = section.zw / max(width, .00001);
                float2 tangent = float2(up.y, -up.x);
                float2 xy = section.xy + section.zw * (p.y / .052);
                Varyings o;
                o.pos = TransformObjectToHClip(float3(xy, _Weave.w + p.z * width / .052));
                o.n = float3(tangent*n.x + up*n.y, n.z);
                o.silk = float2(p.x, width);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                clip(i.silk.y - .001);
                half3 n = SafeNormalize(i.n);
                half light = dot(n, half3(-.46,.61,-.64));
                half glint = pow(saturate(light), 7);
                half ray = pow(saturate(cos(i.silk.x * 17 - _Weave.y)), 8);
                half3 c = lerp(half3(.15,.018,.005), half3(1.42,.47,.024), smoothstep(-.05,.52, light));
                c += half3(1.64,1.57,.8) * (glint + .43*ray);
                c += half3(.9,.26,.013) * smoothstep(.72, .91, 1 - abs(n.z));
                return half4(c * _Weave.z,1);
            }
            ENDHLSL
        }
    }
}
