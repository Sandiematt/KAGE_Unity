// Iwakudaki's thrown stones (IwakudakiBasalt.fbx): basalt in four flat tones, and the light only inside its cracks. The veins are cut in model space, so
// they turn with the stone. The ink round it is IwakudakiInk.shader, the renderer's first material. Vfx.IwakudakiShapes.cs paints its columns in the same tones.
Shader "Kage/Weapons/IwakudakiStone"
{
    Properties { _Fault ("Heat, phase, floor", Vector) = (1,0,-0.025,0) }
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

            // The solid cut by two broken planes: a crack stays on the same facets as the stone tumbles, across its silhouette too.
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
                clip(i.height - _Fault.z);
                float3 n = normalize(i.normalVS);
                float key = dot(n, float3(-.45,.76,.47));
                // linear: #29242C, #4A434D, #7C737A, #C2B7B0
                half3 rock = lerp(half3(.0222,.0176,.0252), half3(.0685,.0561,.0742), step(.07, key));
                rock = lerp(rock, half3(.2016,.1714,.1946), step(.5, key));
                rock = lerp(rock, half3(.5395,.4735,.4342), step(.86, key));
                float heat = saturate(_Fault.x);
                float d = vein(i.stone);
                float aa = clamp(fwidth(d), .006, .05);
                half3 scorched = half3(.013,.006,0);
                half3 gold = half3(1,.4621,.0137), hot = half3(1,.8796,.5209);
                half3 light = heat > .6 ? lerp(gold, hot, (heat - .6) / .4) : lerp(scorched, gold, heat / .6);
                rock = lerp(rock, scorched, 1 - smoothstep(.03, .03 + aa, d));
                rock = lerp(rock, light * (1 + 1.6*heat), 1 - smoothstep(.012, .012 + aa, d));
                return half4(rock, 1);
            }
            ENDHLSL
        }
    }
}
