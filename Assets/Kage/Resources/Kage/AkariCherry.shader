Shader "Kage/AkariCherry"
{
    SubShader
    {
        // Draw between the lake and its bank in the game's transparent sort order.
        // Only the tree writes depth. Its nearest branch is behind the z=0 combat plane.
        Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        ZWrite On
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Metre-spaced samples from SakuraFall, local X from -4 to +4.
            float4 _Breeze[9];
            float _BreezeTime;

            struct Vertex
            {
                float4 position : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 pivot : TEXCOORD1;
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Vertex v)
            {
                Varyings o;
                float3 p = v.pivot;
                float sampleX = clamp(p.x + 4, 0, 8);
                int k = min((int)sampleX, 7);
                float3 wind = lerp(_Breeze[k].xyz, _Breeze[k+1].xyz, sampleX-k);

                // Displace entire cross sections together. The roots and lower
                // trunk stay anchored even when a gust reaches the outer limbs.
                float reach = length(float2(p.x * .68, p.y - 1.1));
                float flex = smoothstep(.4, 2.65, reach) * smoothstep(.85, 1.7, p.y);
                float2 bend = float2(wind.x, -.105*p.x*wind.x + .045*wind.y);
                float2 pos = v.position.xy + flex * bend;
                if (v.uv.x < 1.5)
                {
                    // Neighbouring sprays ripple together. Individual blooms tilt
                    // about their centres with a shorter period and a depth offset.
                    float phase = dot(p, float3(-4.2, 3.7, 6.1));
                    float gust = .26 + abs(wind.z);
                    float wave = sin(6.3*_BreezeTime + phase);
                    float flutter = sin(10.2*_BreezeTime + 3.7*phase);
                    float2 arm = v.position.xy - p.xy;
                    pos += gust * (.012 * float2(wave, .78*wave + .39*flutter)
                        + .19 * flutter * float2(-arm.y, arm.x));
                }
                o.position = TransformObjectToHClip(float3(pos, v.position.z));
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                if (i.uv.x > 1.5) return i.color; // wood
                float r = length(i.uv);
                // cos(5 theta) folds the disc into five sectors. Cut a small
                // cleft at the centre of each broad, rounded petal tip.
                float x = i.uv.x / max(r, .0001);
                float lobe = x * (5 + x*x * (16*x*x - 20));
                float edge = .98 - .44 * pow(saturate(.5 - .5*lobe), 3)
                    - .17 * saturate(12*lobe - 11);
                clip(edge - r);
                half3 tint = i.color.rgb * lerp(half3(.62,.23,.45), 1, smoothstep(.08,.68,r));
                if (r < .109) tint = i.color.rgb * half3(1,.72,.47);
                return half4(tint, 1);
            }
            ENDHLSL
        }
    }
}
