// A drawing of the sprite Kage laid over his gear by the depth of its sheet (KageDresser). No camera draws it.
// The colour is the sheet's own texel. The depth is found again for each of a pixel's samples, so an arm in front of a breastplate has a smooth edge.
// Under an armour that is a whole outfit his old dress is left out: Undress(), the twin of undress() in Tools/armor_art/gear/undress.py, sum for sum.
Shader "Kage/Body"
{
    Properties
    {
        _MainTex ("Sheet", 2D) = "black" {}
        _DepthTex ("Depth", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_DepthTex);
            float4 _BodyRect;       // where he lies in the picture: x, y, width, height in pixels
            float4 _BodySheet;      // the corner of the drawing on its sheet, pixels; sheet pixels in a pixel of the picture
            float4 _GearSize;       // 2 / width, 2 / height

            float4 _Dress;          // 1 when the old dress comes off, when the scarf and when the boots have colours; how near the scabbard is at its mouth, mm
            float4 _Scarf[4];       // light, middle, shade, deep: sRGB, 0 to 255
            float4 _Boots;
            float4 _Cloth[28];      // where the old dress was drawn: 14 volumes of two rows, from y, z to y, z; radius, nearest and farthest x. mm
            float4 _Keep[16];       // and what stays: both boots, both gloves, the head, the neck, the grip and the blade
            float4 _Hip;            // y, z, the way ahead of the hips
            float4 _Neck;           // y, z, how near the obi and how near its tails were drawn
            float4 _Saya;           // the mouth of the scabbard y, z, and its way
            float4 _Foot;           // the foot pivot on the sheet, pixels; mm in a pixel; the depth of his neck

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 middle : TEXCOORD0;              // on the sheet, pixels, at the middle of the pixel
                sample float2 at : TEXCOORD1;           // the same at each of its samples
            };

            Varyings vert(float3 corner : POSITION)
            {
                Varyings o;
                float2 at = (_BodyRect.xy + corner.xy * _BodyRect.zw) * _GearSize.xy - 1;
                #if UNITY_UV_STARTS_AT_TOP
                at.y = -at.y;
                #endif
                o.positionCS = float4(at, UNITY_NEAR_CLIP_VALUE, 1);
                o.middle = o.at = _BodySheet.xy + corner.xy * _BodyRect.zw * _BodySheet.z;
                return o;
            }

            // The depth sheet is half as large, counts from the same corner and holds 0 where he is not. Four of its texels lie round a sample. Where they are of
            // one surface their depth is blended. Where a near and a far one meet, the sample is on the one that has more of it: that gives the edge its line, and
            // no depth between the two that nothing has. Block compression may leave a little where nothing was, so the first few steps count as nothing too.
            float Depth(float2 sheet)
            {
                float2 t = sheet * .5 - .5;
                int2 i = (int2)floor(t);
                float2 f = t - i;
                float4 v = 255 * float4(LOAD_TEXTURE2D(_DepthTex, i).r, LOAD_TEXTURE2D(_DepthTex, i + int2(1, 0)).r,
                                        LOAD_TEXTURE2D(_DepthTex, i + int2(0, 1)).r, LOAD_TEXTURE2D(_DepthTex, i + int2(1, 1)).r);
                float4 w = float4((1 - f.x) * (1 - f.y), f.x * (1 - f.y), (1 - f.x) * f.y, f.x * f.y) + 1e-4;
                w *= v > 4.5;
                float whole = dot(w, 1);
                if (whole <= 0) return max(max(v.x, v.y), max(v.z, v.w)) > .5 ? 1 : 255;
                float low = min(min(w.x > 0 ? v.x : 999, w.y > 0 ? v.y : 999), min(w.z > 0 ? v.z : 999, w.w > 0 ? v.w : 999));
                float high = max(max(w.x > 0 ? v.x : 0, w.y > 0 ? v.y : 0), max(w.z > 0 ? v.z : 0, w.w > 0 ? v.w : 0));
                if (high - low > 7)     // 2.5 mm
                {
                    float4 nearer = w * (v < (low + high) * .5);
                    float share = dot(nearer, 1);
                    w = share * 2 >= whole ? nearer : w - nearer;
                }
                return dot(w, v) / dot(w, 1);
            }

            // ---- the old dress. Colours are sRGB, 0 to 255, places mm: x the depth, y, z.
            float3 Bytes(float3 c)
            {
                #ifdef UNITY_COLORSPACE_GAMMA
                return c * 255;
                #else
                return (c <= .0031308 ? c * 12.92 : 1.055 * pow(max(c, 1e-6), 1 / 2.4) - .055) * 255;
                #endif
            }

            float3 Light(float3 c)
            {
                c = saturate(c / 255);
                #ifdef UNITY_COLORSPACE_GAMMA
                return c;
                #else
                return c <= .04045 ? c / 12.92 : pow(max((c + .055) / 1.055, 0), 2.4);
                #endif
            }

            bool Inside(float4 ends, float4 size, float3 p)
            {
                float2 way = ends.zw - ends.xy, off = p.yz - ends.xy;
                off -= way * saturate(dot(off, way) / max(1e-6, dot(way, way)));
                return dot(off, off) < size.x * size.x && p.x > size.y && p.x < size.z;
            }

            // The leg above the ankle, which goes into the boot: it lies on a plane of its own, and it is no boot.
            bool BareShin(float4 ends, float4 size, float3 p)
            {
                float2 way = ends.zw - ends.xy, off = p.yz - ends.xy;
                float n = max(1e-3, length(way));
                return dot(off, way) / n < n - 1.2 && abs(off.x * way.y - off.y * way.x) / n < 3.2 && abs(p.x - (size.y + size.z) * .5 - .1) < .75;
            }

            bool Red(float3 c) { float cool = max(c.g, c.b); return c.r > 1.6 * cool + 9 && cool < 62; }

            // Black cloth, or black cloth on its way to red at the edge of a lace.
            bool Dark(float3 c)
            {
                float cool = max(c.g, c.b), top = max(c.r, cool), low = min(c.r, min(c.g, c.b));
                return !Red(c) && ((top < 62 && top - low < 12) || (cool < 62 && c.r >= cool && abs(c.g - c.b) < 6));
            }

            // A colour that nothing of his clothes has: a blade, brass, a wooden haft.
            bool Steel(float3 c)
            {
                float cool = max(c.g, c.b), top = max(c.r, cool), low = min(c.r, min(c.g, c.b));
                return !Red(c) && !Dark(c) && (cool > 70 || (top - low > 14 && top > 36));
            }

            // Is there red, or steel, three pixels away? The ink there is the contour of the scarf or of the weapon.
            void Beside(int2 at, out bool red, out bool steel)
            {
                static const int2 around[8] = { int2(3, 0), int2(-3, 0), int2(0, 3), int2(0, -3), int2(2, 2), int2(-2, 2), int2(2, -2), int2(-2, -2) };
                red = steel = false;
                int2 low = (int2)round(_BodySheet.xy), high = low + (int2)round(_BodyRect.zw * _BodySheet.z);
                for (int k = 0; k < 8; k++)
                {
                    int2 there = at + around[k];
                    if (any(there < low) || any(there >= high)) continue;
                    float4 c = LOAD_TEXTURE2D(_MainTex, there);
                    if (c.a <= .5) continue;
                    float3 b = Bytes(c.rgb);
                    red = red || (Red(b) && b.r > 90);
                    steel = steel || Steel(b);
                }
            }

            // The scarf's own reds, by how red they are, as the colours of the armour.
            float3 Dyed(float r)
            {
                if (r < 82) return lerp(float3(4, 3, 3), _Scarf[3].rgb, saturate((r - 4) / 78));
                if (r < 122) return lerp(_Scarf[3].rgb, _Scarf[2].rgb, (r - 82) / 40);
                if (r < 176) return lerp(_Scarf[2].rgb, _Scarf[1].rgb, (r - 122) / 54);
                return lerp(_Scarf[1].rgb, _Scarf[0].rgb, saturate((r - 176) / 28));
            }

            // Where in space the drawing is at a place on its sheet.
            float3 Place(float2 sheet)
            {
                return float3(saturate((Depth(sheet) - 1) / 254) * 90 - 45, (_Foot.x - sheet.x) * _Foot.z, (sheet.y - _Foot.y) * _Foot.z);
            }

            // The tails of the scarf were drawn on one plane of the cell, its wrap at one distance before the neck.
            bool Scarf(float3 p)
            {
                return abs(p.x + 5.65) < .8 || (length(p.yz - _Neck.xy) < 9.5 && p.x > _Foot.w - 10.8 && p.x < _Foot.w - 7.4);
            }

            bool Scabbard(float3 p)
            {
                float2 off = p.yz - _Saya.xy;
                float d = dot(off, _Saya.zw), beyond = max(d, 0);
                float aside = (off.y * _Saya.z - off.x * _Saya.w) * (_Saya.z > 0 ? 1 : -1) - .0022 * beyond * beyond, lacquer = _Dress.w - .3 * beyond;
                return abs(aside) < 2.1 && d > -14 && d < 33.5 && p.x > lacquer - 1.1 && p.x < lacquer + .4;
            }

            // The colour (linear, straight alpha) of the drawing at a place on its sheet without the old dress. Its alpha is 0 where the dress was.
            float4 Undress(float4 colour, float2 sheet)
            {
                float3 c = Bytes(colour.rgb);
                bool red = Red(c), dark = Dark(c);
                if (!red && !dark) return colour;
                float2 middle = floor(sheet) + .5;
                float3 p = Place(middle);
                bool redNear, steelNear;
                Beside((int2)floor(sheet), redNear, steelNear);

                // ahead of his hips and up from them: up is ahead, turned a quarter
                float2 off = p.yz - _Hip.xy;
                float f = dot(off, _Hip.zw), h = off.x * _Hip.w - off.y * _Hip.z;
                bool atBelt = abs(f) < 9.6 && h > -3.4 && h < 6.4;
                bool obi = atBelt && ((p.x > _Neck.z - 2.2 && p.x < _Neck.z + 1) || (red && steelNear));
                float far = length(float2(f - 3.4, h - .3)), down = off.y - (3.4 * _Hip.w - .3 * _Hip.z);
                bool tail = far < 23 && (down < 2.5 || far < 13) && p.x > _Neck.w - 1 && p.x < _Neck.w + 1.6 && far < length(p.yz - _Neck.xy) + 4;
                bool old = obi || tail;
                int k;
                for (k = 0; k < 4; k++) old = old || Inside(_Cloth[2 * k], _Cloth[2 * k + 1], p);
                // broad: a cleaver, and a wrapped grip
                bool blade = Inside(_Keep[14], _Keep[15], p), broad = Inside(_Keep[14], float4(_Keep[15].x * 2.7, _Keep[15].yzw), p) || Inside(_Keep[12], _Keep[13], p);

                if (red)
                {
                    if (old && !(broad && (c.g > 29 || c.g > c.b))) return 0;         // his own red is never so warm: this is wrapping or enamel
                    bool scarf = Scarf(p);
                    // Any other red is his weapon's, but for the edge of a blade that crosses the scarf: two pixels from the scarf it is still the scarf's.
                    for (k = 0; k < 4 && !scarf; k++)
                    {
                        float2 there = middle + (k < 2 ? float2(k * 4 - 2, 0) : float2(0, k * 4 - 10));
                        float4 beside = LOAD_TEXTURE2D(_MainTex, (int2)floor(there));
                        scarf = beside.a > .5 && Red(Bytes(beside.rgb)) && Scarf(Place(there));
                    }
                    // the scabbard has no red: that is the edge of what lay behind it
                    if (!scarf && Scabbard(p)) colour.rgb = Light(float3(4, 3, 3));
                    if (scarf && _Dress.y > .5) colour.rgb = Light(Dyed(c.r));
                    return colour;
                }

                bool boot = (Inside(_Keep[0], _Keep[1], p) && !BareShin(_Cloth[0], _Cloth[1], p)) || (Inside(_Keep[2], _Keep[3], p) && !BareShin(_Cloth[2], _Cloth[3], p));
                bool keep = boot || blade;
                for (k = 2; k < 7; k++) keep = keep || Inside(_Keep[2 * k], _Keep[2 * k + 1], p);
                keep = keep || Scabbard(p);
                keep = keep || (broad && p.x < _Cloth[25].y + 1.2);
                float most = max(c.r, max(c.g, c.b));
                keep = keep || (most < 17 && (steelNear || (redNear && !old)));
                if (!keep)
                {
                    bool cloth = old;
                    for (k = 4; k < 14; k++) cloth = cloth || Inside(_Cloth[2 * k], _Cloth[2 * k + 1], p);
                    if (cloth) return 0;
                }
                if (boot && _Dress.z > .5)
                {
                    float t = clamp((most - 6) / 20, 0, 1.3);
                    colour.rgb = Light(float3(4, 3, 3) * (1 - min(t, 1)) + _Boots.rgb * t);
                }
                return colour;
            }

            float4 frag(Varyings i, out float depth : SV_Depth) : SV_Target
            {
                float4 c;
                if (_BodySheet.z > .99) c = LOAD_TEXTURE2D(_MainTex, (int2)floor(i.middle));
                else
                {
                    float2 size;
                    _MainTex.GetDimensions(size.x, size.y);
                    c = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, i.middle / size, 0);
                }
                if (_Dress.x > .5) c = Undress(c, i.middle);
                clip(c.a - .001);
                // the sheet holds 1 + 254 parts of 90 mm
                float d = saturate((Depth(i.at) - 1) / 254);
                #if UNITY_REVERSED_Z
                depth = 1 - d;
                #else
                depth = d;
                #endif
                return float4(c.rgb * c.a, c.a);
            }
            ENDHLSL
        }
    }
}
