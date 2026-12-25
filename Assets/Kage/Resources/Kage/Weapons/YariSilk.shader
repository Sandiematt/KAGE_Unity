// The Yari's halo: the Tripo braid (YariThread.fbx: X from 0 to 1, radius .052) bent round the rim of the sun wheel (Vfx.NichirinHalo.cs), in the look
// of the sprites. Flat gold with a lit and a shaded band and ink in the creases. The same mesh, pushed out along its normals with its front culled, is
// the ink contour (_Hull, _Cull). It stands behind the Z=0 plane of the drawings, so its depth never cuts one.
Shader "Kage/YariSilk"
{
    Properties
    {
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _Hull ("Contour, metres (0: the gold itself)", Float) = 0
        _Ink ("Ink", Color) = (.098, .055, .043, 1)
        _Shade ("Shade", Color) = (.706, .314, .055, 1)
        _Gold ("Gold", Color) = (1, .675, .098, 1)
        _Hot ("Light", Color) = (1, .969, .792, 1)
        _Ring ("Hub x and y, radius, thickness: metres", Vector) = (0, 0, 1, .06)
        _Seg ("Degrees along the rim: start, share, turn; mirror", Vector) = (0, 60, 0, 1)
        _Burn ("Rim from and to, degrees; heat; depth", Vector) = (0, 361, 0, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull [_Cull]
        ZWrite On
        ZTest LEqual
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Ink, _Shade, _Gold, _Hot;
                float4 _Ring, _Seg, _Burn;
                float _Cull, _Hull;
            CBUFFER_END

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 n : TEXCOORD0;
                float width : TEXCOORD1;
            };

            Varyings vert(float3 p : POSITION, float3 n : NORMAL)
            {
                // Degrees from the spoke at the top, clockwise. The rim narrows to a point where it is burning away.
                float rel = _Seg.x + saturate(p.x) * _Seg.y;
                float width = _Ring.w;
                if (_Burn.x > 0) width *= saturate((rel - _Burn.x) / 25);
                if (_Burn.y < 360) width *= saturate((_Burn.y - rel) / 25);

                float a = radians(90 + _Seg.z - rel);
                float2 up = float2(cos(a), sin(a)), along = float2(up.y, -up.x);
                n = normalize(n);
                float hull = width > .0015 ? _Hull : 0;
                float2 xy = up * (_Ring.z + p.y / .052 * width + n.y * hull);
                float z = p.z / .052 * width + n.z * hull;
                float3 normal = float3(along * n.x + up * n.y, n.z);

                // Facing left: half a turn about the upright, which keeps the faces the right way out.
                xy.x *= _Seg.w;
                z *= _Seg.w;
                normal.xz *= _Seg.w;

                Varyings o;
                o.pos = TransformWorldToHClip(float3(_Ring.xy + xy, _Burn.w + z));
                o.n = normal;
                o.width = width;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                clip(i.width - .0015);
                if (_Hull > 0) return half4(_Ink.rgb, 1);
                float key = dot(SafeNormalize(i.n), float3(-.4617, .6123, -.6424));
                float soft = clamp(fwidth(key), .01, .2) * .5;
                float3 c = lerp(_Ink.rgb, _Shade.rgb, smoothstep(-.12 - soft, -.12 + soft, key));
                c = lerp(c, _Gold.rgb, smoothstep(.22 - soft, .22 + soft, key));
                c = lerp(c, _Hot.rgb, smoothstep(.80 - soft, .80 + soft, key));
                // white-hot as the wheel closes
                c = lerp(c, _Hot.rgb * 1.7, saturate(_Burn.z));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
