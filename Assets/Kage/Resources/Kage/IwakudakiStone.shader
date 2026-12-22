Shader "Kage/IwakudakiStone"
{
    Properties { _Fault ("Heat, phase", Vector) = (1,0,0,0) }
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
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Fault;
            CBUFFER_END
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 stone : TEXCOORD0;
                float3 normalVS : TEXCOORD1;
                float height : TEXCOORD2;
            };

            Varyings vert(float3 p : POSITION, float3 normal : NORMAL)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(p);
                o.normalVS = TransformWorldToViewDir(TransformObjectToWorldNormal(normal));
                o.stone = p;
                o.height = TransformObjectToWorld(p).y;
                return o;
            }

            // Intersect the solid with two broken planes. The veins stay on the
            // same facets as the rock tumbles, including across its silhouette.
            float vein(float3 p)
            {
                float s = _Fault.y;
                float h = p.x + .32*p.z + .12*abs(4*p.y + .32) - .17;
                h += .17*abs(frac(3.4*p.z - 1.3*p.y - s) - .5);
                h += .18*abs(frac(2.7*p.y + .3*p.z + s) - .5);
                float branch = p.y + .38*p.x - .31*abs(p.z + p.x) + .13*s;
                branch += .26*abs(frac(2*p.x - p.z + s) - .5);
                return min(abs(h), max(abs(branch)*1.45, -h));
            }

            half4 frag(Varyings i) : SV_Target
            {
                clip(i.height + .025);
                float3 n = normalize(i.normalVS);
                float key = dot(n, float3(-.45,.76,.47));
                half3 rock = lerp(half3(.013,.009,.022), half3(.075,.046,.051), step(.07, key));
                rock = lerp(rock, half3(.195,.112,.073), step(.52, key));
                rock = lerp(rock, half3(.46,.285,.16), step(.86, key));
                float heat = _Fault.x;
                float d = vein(i.stone);
                float aa = clamp(fwidth(d), .004, .04);
                float core = 1 - smoothstep(.007, .016 + aa, d);
                float edge = smoothstep(.58, .92, 1 - abs(n.z));
                rock += half3(1,.32,.012) * heat * (.38*edge + .46*saturate(1 - d*13));
                rock += half3(2.4,1.04,.14) * core * heat;
                return half4(rock,1);
            }
            ENDHLSL
        }
    }
}
