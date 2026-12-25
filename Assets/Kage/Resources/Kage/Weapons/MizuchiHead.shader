Shader "Kage/MizuchiWater"
{
    Properties
    {
        _Deep ("Abyss", Color) = (0, .078, .157, 1)
        _Water ("Current", Color) = (.184, .616, 1, 1)
        _Foam ("Foam", Color) = (.831, .945, 1, 1)
        _Flow ("Travel, dissolve, light", Vector) = (0, 0, 1, 0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        // Resolve the sculpt against itself. The whole head is behind the stage's z=0 drawing plane.
        ZWrite On
        Cull Back
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Deep, _Water, _Foam, _Flow;
            CBUFFER_END

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 p : TEXCOORD0;
                half3 normalVS : TEXCOORD1;
            };

            Varyings vert(float3 p : POSITION, float3 n : NORMAL)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(p);
                o.p = p;
                o.normalVS = TransformWorldToViewDir(TransformObjectToWorldNormal(n));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 p = i.p;
                half3 n = SafeNormalize(i.normalVS);
                // Object-space ripples freeze with the art. Break into foam from the snout back.
                float phase = 12*p.x + _Flow.x + 4*abs(p.z);
                float crest = sin(26*p.y + 2*sin(phase) + sin(phase*1.7 + 9*p.y));
                float cut = .76 - .77*p.x + .13*crest - 1.3*_Flow.y;
                clip(cut);

                // Flat steps, as everything he fights with is drawn: shade, water, a light plane, foam on the rim and the mane.
                half light = dot(n, half3(.35, .72, .60));
                half edge = 1 - saturate(n.z);
                half band = .20 + .22*smoothstep(.02, .06, light) + .58*smoothstep(.38, .42, light);
                half3 col = lerp(_Deep.rgb, _Water.rgb, band);
                half foam = .52*smoothstep(.80, .84, light) + .30*smoothstep(.95, .99, crest);
                foam += .80*smoothstep(.62, .80, edge)*smoothstep(.0, .3, light) + .62*smoothstep(.19, .41, p.y);
                col = lerp(col, _Foam.rgb, saturate(foam));
                col *= _Flow.z;

                // Slanted eye sockets on both sides of the muzzle, just below the brow.
                float2 eye = p.xy - float2(.334, .050);
                eye.y += .32*eye.x;
                float lid = abs(eye.x)*.42 + abs(eye.y);
                if (abs(p.z) > .056)
                {
                    col = lerp(col, _Deep.rgb, 1 - smoothstep(.035, .047, lid));
                    col += half3(1.8, 2.8, 3.1)*(1 - smoothstep(.015, .024, lid));
                }
                col += _Foam.rgb * (1 - smoothstep(.01, .08, cut));
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
