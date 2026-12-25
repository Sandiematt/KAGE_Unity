Shader "Kage/MizuchiCurrent"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings vert(float3 p : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(p);
                o.uv = uv;
                o.color = color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // U travels in metres along the spine. Sweep a comb of fins
                // backwards on one side and break the belly stripe into foam.
                float x = i.uv.x;
                float y = (.5 - i.uv.y) * 2.9;
                float ripple = sin(6*x + 2*y) + .45*sin(15*x - 3*y);
                float fin = frac(2.65*x + .47*y + .08*ripple);
                float tip = saturate(1 - abs(fin - .55)*2.4);
                float edge = .96 + .05*ripple - abs(y);
                float outline = edge + (y < 0 ? .43 * tip * tip : 0);
                float aa = max(.018, fwidth(y));
                clip(outline);

                half3 water = i.color.rgb;
                half3 foam = lerp(water, half3(.79, .97, 1.3), .84);
                half3 ink = water * half3(.025, .06, .12);
                half3 c = lerp(ink, water, .12 + .85*saturate(.47 - y*.63 + .23*ripple));
                float band = abs(y - .17*ripple + .08*sin(x*10 + y*4));
                c = lerp(c, foam, .78*smoothstep(.06, .15, .21 - band + .07*sin(12*x)));
                float curl = abs(abs(y + .13*ripple) - .7 + .11*sin(17*x + y*3));
                c = lerp(c, foam, .85*(1 - smoothstep(.012, .052 + aa, curl)));
                c = lerp(c, foam, smoothstep(.78, 1.19, -y + .22*tip));
                c = lerp(ink, c, smoothstep(.10, .10 + aa, outline));
                return half4(c, i.color.a * saturate(outline / aa));
            }
            ENDHLSL
        }
    }
}
