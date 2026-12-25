// Kage's own picture in ink (Vfx.YamigamaShade.cs, docs/weapon-vfx/yamigama.md): black, a violet line round it, his eye and the edge of the scythe lit.
// It cuts him off at the deck, eats him from the edges or from the top down, and lets ink stream off him. No LightMode tag, as Kage/Unlit has none.
// uv runs 0 to 1 over the picture and beyond it over the margin; _Rect is where the picture lies in its texture.
Shader "Kage/Weapons/YamigamaInk"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "black" {}
        [HDR] _Color ("Tint", Color) = (1,1,1,1)
        _Rect ("Picture in the texture", Vector) = (0,0,1,1)
        _Size ("Metres wide, high, deck line, front", Vector) = (1,1,-9,9)
        [HDR] _Rim ("Line", Color) = (0.55,0.08,1.7,0.95)
        [HDR] _Glow ("Blade", Color) = (0.42,0.06,1.3,0.9)
        _Eye ("Eye: place, radius, light", Vector) = (0,0,0,0)
        _Ink ("Line metres, eaten, seed, scarf", Vector) = (0.01,0,1,1)
        _Way ("Streams off x, y; from the top; edges alone", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest LEqual
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _Color, _Rect, _Size, _Rim, _Glow, _Eye, _Ink, _Way;
            CBUFFER_END

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            float4 Picture(float2 t) { return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, lerp(_Rect.xy, _Rect.zw, saturate(t)), 0); }

            // his outline, cut off at the deck and at the reach of his arm
            float At(float2 t)
            {
                float2 inside = step(0, t) * step(t, 1);
                return inside.x * inside.y * step(_Size.z, t.y) * step(t.x, _Size.w) * Picture(t).a;
            }

            float InkHash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float InkNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(InkHash(i), InkHash(i + float2(1,0)), f.x), lerp(InkHash(i + float2(0,1)), InkHash(i + float2(1,1)), f.x), f.y);
            }

            static const float2 Round[8] = { float2(1,0), float2(.7071,.7071), float2(0,1), float2(-.7071,.7071), float2(-1,0), float2(-.7071,-.7071), float2(0,-1), float2(.7071,-.7071) };

            half4 frag (Varyings i) : SV_Target
            {
                float2 t = i.uv, size = _Size.xy, metres = t * size;
                float line_ = _Ink.x, eaten = _Ink.y, seed = _Ink.z, fromTop = _Way.z;
                float n = InkNoise(metres * 9 + seed) * .62 + InkNoise(metres * 23 + seed * 3) * .38;
                float a = At(t), near = 1, far = 0;
                for (int k = 0; k < 8; k++)
                {
                    float2 d = Round[k] * line_ / size;
                    near = min(near, At(t + d));
                    far += At(t + d * 4);
                }
                float depth = lerp(n, far / 8, .45);                                 // the edges go first
                float gone = smoothstep(0, 1, (t.y - (1 - eaten * 1.5)) * 2.2 + n * .9 + eaten * .35 - .45) * step(.001, eaten);
                float keep = fromTop > .5 ? step(gone, .5) : step(eaten, depth + .001);
                float body = a * keep;

                // ink that streams off him: his outline again and again along the way, some lanes of it further than others
                float tail = 0;
                float2 way = _Way.xy;
                float run = dot(way, way);
                [branch] if (run > 1e-6)
                {
                    float2 across = normalize(float2(-way.y, way.x)), stepOff = way / size;
                    float lane = dot(metres, across);
                    float reach = smoothstep(.25, .8, InkNoise(float2(lane * 9 + seed, seed)) * .7 + InkNoise(float2(lane * 27 + seed * 2, 3)) * .3);
                    for (int s = 1; s <= 14; s++)
                    {
                        float q = s / 14.0;
                        tail = max(tail, step(q, reach) * At(t - stepOff * q));
                    }
                    tail *= 1 - a;
                }

                float3 seen = Picture(t).rgb * a;
                float violet = smoothstep(.1, .35, seen.b - seen.g) * step(seen.r, seen.b), red = smoothstep(.12, .4, seen.r - max(seen.g, seen.b));
                float3 c = float3(.0019, .0007, .0037) + float3(.03, .008, .062) * red * _Ink.w;
                float edge = body * (1 - near);
                c = lerp(c, _Rim.rgb, saturate(edge * _Rim.a));
                c = lerp(c, _Glow.rgb, violet * _Glow.a);
                float eye = step(length((t - _Eye.xy) * size), _Eye.z) * step(.45, min(seen.r, min(seen.g, seen.b))) * _Eye.w;
                c = lerp(c, float3(3.4, 2.2, 4.0), eye);
                float torn = fromTop > .5 ? smoothstep(.36, .5, gone) * body * .85 : body * (1 - smoothstep(0, .07, depth - eaten)) * step(.001, eaten) * .8;
                c = lerp(c, _Rim.rgb, torn);

                float alpha = max(body * (1 - _Way.w * step(eaten * 1.35, depth)), tail);
                return half4(c * _Color.rgb, alpha * _Color.a);
            }
            ENDHLSL
        }
    }
}
