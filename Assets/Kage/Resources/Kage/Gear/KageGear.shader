// The gear of the sprite Kage: armour, hair and helmets, drawn by KageDresser into its texture with depth. No camera draws it.
// Places are millimetres in the space of Kage's drawings (GearSpace): x is the depth, a smaller one nearer, -y is right in the picture, z is up.
// Passes: 0 contour and 1 fill of what is bound to joints, 2 contour and 3 fill of cloth, whose places come bent.
Shader "Kage/Gear"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend Off
        ZWrite On
        ZTest LEqual
        // The winding a shader sees depends on what is being rendered into. The contour leaves its front faces out by their normal.
        Cull Off

        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        float4 _GearTurn[32];       // quaternion of each joint
        float4 _GearPlace[32];      // its place, less its bind place turned
        float4 _GearDrift[16];      // how far each lock has swung: y, z
        float4 _GearView;           // the foot pivot in the picture, pixels; pixels in a millimetre
        float4 _GearSize;           // 2 / width, 2 / height
        float4 _GearRim;            // sRGB
        float _GearGlow;
        float _Deck;                // the floor, mm: nothing is drawn under it

        struct Bound
        {
            float3 place : POSITION;
            float3 normal : NORMAL;
            float4 colour : COLOR;
            float3 hull : TEXCOORD0;
            float4 flags : TEXCOORD1;       // unlit, rim, glow
            float4 bone : TEXCOORD2;        // numbers over 255
            float4 weight : TEXCOORD3;
            float4 lock : TEXCOORD4;
            float4 lockWeight : TEXCOORD5;
        };

        struct Bent
        {
            float3 place : POSITION;
            float3 normal : NORMAL;
            float4 colour : COLOR;
            float3 hull : TEXCOORD0;
            float4 flags : TEXCOORD1;
        };

        struct Painted
        {
            float4 positionCS : SV_POSITION;
            float3 normal : TEXCOORD0;
            float3 colour : TEXCOORD1;
            float3 flags : TEXCOORD2;
            float solid : TEXCOORD3;
        };

        struct Inked
        {
            float4 positionCS : SV_POSITION;
            float away : TEXCOORD0;
            float solid : TEXCOORD1;
        };

        float3 Turned(float4 q, float3 v)
        {
            float3 t = 2 * cross(q.xyz, v);
            return v + q.w * t + cross(q.xyz, t);
        }

        void Carry(Bound v, out float3 place, out float3 normal, out float3 hull)
        {
            uint4 bone = (uint4)(v.bone * 255 + .5), locks = (uint4)(v.lock * 255 + .5);
            float3 rest = v.place;
            for (int l = 0; l < 4; l++) rest.yz += v.lockWeight[l] * _GearDrift[locks[l] & 15].xy;
            place = normal = hull = 0;
            for (int k = 0; k < 4; k++)
            {
                float w = v.weight[k];
                if (w <= 0) continue;
                float4 q = _GearTurn[bone[k] & 31];
                place += w * (Turned(q, rest) + _GearPlace[bone[k] & 31].xyz);
                normal += w * Turned(q, v.normal);
                hull += w * Turned(q, v.hull);
            }
        }

        float4 Seen(float3 cell)
        {
            float2 at = (_GearView.xy + float2(-cell.y, cell.z) * _GearView.z) * _GearSize.xy - 1;
            #if UNITY_UV_STARTS_AT_TOP
            at.y = -at.y;
            #endif
            return float4(at, lerp(UNITY_NEAR_CLIP_VALUE, UNITY_RAW_FAR_CLIP_VALUE, clamp((cell.x + 45) / 90, .0002, .9998)), 1);
        }

        float3 ToLinear(float3 c) { return c <= .04045 ? c / 12.92 : pow(max((c + .055) / 1.055, 0), 2.4); }

        // How many of the four samples of a pixel a thin cloth covers. A pattern of two by two pixels makes sixteen steps of it, and what lies behind shows
        // through the others, him included.
        uint Cover(float solid, float4 at)
        {
            uint2 p = (uint2)at.xy & 1;
            float off = (p.x ^ p.y) * .5 + p.y * .25 + .125;
            uint n = min(4, (uint)floor(saturate(solid) * 4 + (solid < .999 ? off : .5)));
            return n == 0 ? 0 : n == 1 ? 1 : n == 2 ? 9 : n == 3 ? 11 : 15;
        }

        Inked Ink(float3 place, float3 hull, float away, float solid)
        {
            Inked o;
            // what has no contour here must not fight with its own fill
            place.x += dot(hull, hull) < 1e-8 ? .02 : 0;
            place.z = max(place.z, _Deck + .70);
            place += hull;
            place.z = max(place.z, _Deck + .22);
            o.positionCS = Seen(place);
            o.away = away;
            o.solid = solid;
            return o;
        }

        float4 InkFrag(Inked i, out uint cover : SV_Coverage) : SV_Target
        {
            clip(i.away);
            cover = Cover(i.solid, i.positionCS);
            return float4(ToLinear(float3(4, 3, 3) / 255), 1);
        }

        Painted Paint(float3 place, float3 normal, float4 colour, float4 flags)
        {
            Painted o;
            place.z = max(place.z, _Deck + .70);        // .22 and the width of the contour
            o.positionCS = Seen(place);
            o.normal = normal;
            o.colour = ToLinear(colour.rgb);
            o.flags = flags.xyz;
            o.solid = colour.a;
            return o;
        }

        float4 PaintFrag(Painted i, out uint cover : SV_Coverage) : SV_Target
        {
            float3 n = normalize(i.normal + float3(0, 0, 1e-6));
            float lit = dot(n, normalize(float3(-.3, -.4, .6))) > .332 ? 1 : .55;
            float3 c = i.colour * lerp(lit, 1, i.flags.x);
            float back = dot(n, normalize(float3(-.25, .55, .80))) > .80 ? i.flags.y : 0;
            c = lerp(c, ToLinear(_GearRim.rgb), back);
            c = lerp(c, i.colour * _GearGlow, i.flags.z);
            cover = Cover(i.solid, i.positionCS);
            return float4(c, 1);
        }
        ENDHLSL

        Pass
        {
            Name "Contour"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment InkFrag
            Inked vert(Bound v)
            {
                float3 place, normal, hull;
                Carry(v, place, normal, hull);
                return Ink(place, hull, normal.x, v.colour.a);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Fill"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment PaintFrag
            Painted vert(Bound v)
            {
                float3 place, normal, hull;
                Carry(v, place, normal, hull);
                return Paint(place, normal, v.colour, v.flags);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Cloth Contour"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment InkFrag
            Inked vert(Bent v) { return Ink(v.place, v.hull, 1, v.colour.a); }
            ENDHLSL
        }

        Pass
        {
            Name "Cloth Fill"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment PaintFrag
            Painted vert(Bent v) { return Paint(v.place, v.normal, v.colour, v.flags); }
            ENDHLSL
        }
    }
}
