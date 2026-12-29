// Raikon's drawings with the wind in his cloth and hair (RaikonCloth.cs). His sheets can't be drawn again, so the wind bends the picture itself:
// what lies away from his body (cloak, coat tails, plume, tassels) is carried along by waves that run out from him, and what lies on it (limbs, armour, face, blade) stands still.
// _Outline 0 is his sprite. Its four corners are pushed out so bent cloth is not cut off at the cell's edge, and the bend is worked out for every pixel.
// _Outline 1 is the grid of shifted copies that RaikonAura's line and glow are made of: the same bend, worked out for every corner of the grid.
// What it lacks, his bones, the clip's cell and the wind, comes from the script every frame. Without them (_Cloth 0) it draws like Kage/Unlit.
Shader "Kage/RaikonCloth"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        [HDR] _Color ("Tint", Color) = (1,1,1,1)
        [HDR] _FlashColor ("Flash Colour", Color) = (1,1,1,1)
        _Flash ("Flash Amount", Range(0,1)) = 0
        _Cloth ("Wind in the cloth", Float) = 0
        _Outline ("Shifted copies", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite Off
        ZTest LEqual
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define BONES 13

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 way : TEXCOORD1;         // of a copy: which way it is shifted
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 at : TEXCOORD1;          // the place in the world, or in the cell (0 to 1) of a copy; z: the height in the world
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            float4 _Color, _FlashColor, _MainTex_ST;
            float _Flash, _Cloth, _Outline;
            float4 _Cell;           // the drawing's cell in the world: the corner of its uv minimum, then of its maximum (x runs backwards when he faces left)
            float4 _CellUv;         // the same corners on the sheet
            float4 _Bone[BONES];    // a, b of each piece of him that stands still
            float4 _Girth[BONES];   // x: how thick it is, y: over how many metres the cloth beside it comes loose
            float4 _Middle;         // xy: his chest, where the waves run out from
            float4 _Gust;           // x: which way it blows, y: how far it leans the cloth, m, z: the height of the waves, m, w: the deck
            float4 _Wave;           // the clocks of the three waves; w: the lift of a gust, m
            float _Width, _Deck;    // of the copies: how far they are shifted, and where they are cut off

            float Apart(float2 p, float2 a, float2 b)
            {
                float2 ab = b - a, ap = p - a;
                return length(ap - ab * saturate(dot(ap, ab) / max(dot(ab, ab), 1e-6)));
            }

            // How loose the picture is at a place (x): 0 on him, 1 out where only cloth and hair are. And how far off the nearest piece of him is (y), metres.
            float2 Loose(float2 p)
            {
                float loose = 1, clear_ = 9;
                [unroll] for (int i = 0; i < BONES; i++)
                {
                    float off = max(0, Apart(p, _Bone[i].xy, _Bone[i].zw) - _Girth[i].x);
                    clear_ = min(clear_, off);
                    loose = min(loose, smoothstep(0, 1, saturate(off / _Girth[i].y)));
                }
                return float2(loose * smoothstep(.04, .42, p.y - _Gust.w), clear_);         // hems by the deck hang with his boots
            }

            // Where the wind has carried what is seen at p. The waves run away from his middle, so a crest is born at the shoulder and leaves by the hem.
            float2 Bend(float2 p)
            {
                float2 loose = Loose(p);
                float2 out_ = p - _Middle.xy;
                float run = length(out_ * float2(1, .8));
                float a = sin(run * 7.4 - _Wave.x + p.y * 1.9);
                float b = sin(run * 11.7 - _Wave.y - p.y * 3.1);
                float c = sin(out_.y * 6.3 - _Wave.z + run * 2.7);
                float2 along = out_ / max(run, .05), across = float2(-along.y, along.x);
                float2 by = across * (_Gust.z * (a + .45 * b)) + along * (_Gust.z * .5 * c);
                by += float2(_Gust.x * _Gust.y, _Wave.w);
                by *= loose.x * saturate(run * 1.6);
                // never as far as to the next limb or the blade, or a second one would show beside it
                return by * min(1, .55 * loose.y / max(length(by), 1e-4));
            }

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.color = v.color;
                if (_Outline > .5)
                {
                    float2 cell = v.positionOS.xy;          // 0 to 1 over the cell, and a margin round it
                    float2 p = lerp(_Cell.xy, _Cell.zw, cell);
                    float2 from = p - Bend(p) * _Cloth;
                    float2 q = (from - _Cell.xy) / (_Cell.zw - _Cell.xy);
                    float3 world = float3(p + v.way * _Width, TransformObjectToWorld(float3(0, 0, 0)).z);
                    o.positionCS = TransformWorldToHClip(world);
                    o.uv = lerp(_CellUv.xy, _CellUv.zw, q);
                    o.at = float3(q, world.y);
                    return o;
                }
                float3 at = TransformObjectToWorld(v.positionOS.xyz);
                o.uv = v.uv;
                if (_Cloth > 0)
                {
                    // which corner of the cell this is, and the same corner a margin further out
                    float2 k = step(.5, (v.uv - _CellUv.xy) / (_CellUv.zw - _CellUv.xy));
                    float2 edge = (k * 2 - 1) * .14 * sign(_Cell.zw - _Cell.xy);
                    at.xy = lerp(_Cell.xy, _Cell.zw, k) + edge;
                    o.uv = lerp(_CellUv.xy, _CellUv.zw, (at.xy - _Cell.xy) / (_Cell.zw - _Cell.xy));
                }
                o.at = at.xyy;
                o.positionCS = TransformWorldToHClip(at);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float2 uv = i.uv, cell = i.at.xy;
                if (_Outline < .5 && _Cloth > 0)
                {
                    cell = (i.at.xy - Bend(i.at.xy) * _Cloth - _Cell.xy) / (_Cell.zw - _Cell.xy);
                    uv = lerp(_CellUv.xy, _CellUv.zw, cell);
                }
                // no mipmaps on his sheets, so the level is plain
                half4 c = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0) * i.color;
                if (_Outline > .5 || _Cloth > 0) c.a *= all(cell == saturate(cell));         // the neighbour on the sheet is not his
                if (_Outline > .5) c.a *= i.at.z >= _Deck;
                c.rgb = lerp(c.rgb, _FlashColor.rgb, _Flash);
                return c * _Color;
            }
            ENDHLSL
        }
    }
}
