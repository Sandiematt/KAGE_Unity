// Kage/Unlit for the drawing of a fighter who breathes (IdleBreath.cs): Kage without gear, and young Kage. Dressed, Kage/Dressed does the same.
// With _BreathAt.w at 0 it draws like Kage/Unlit. Otherwise the four corners are pushed out, so that what rises is not cut off at the drawing's edge,
// and the bend is worked out for every pixel.
Shader "Kage/Breath"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        [HDR] _Color ("Tint", Color) = (1,1,1,1)
        [HDR] _FlashColor ("Flash Colour", Color) = (1,1,1,1)
        _Flash ("Flash Amount", Range(0,1)) = 0
        _HollowAmount ("How much of an echo's violet (Hollow.hlsl)", Range(0,1)) = 0
        _HollowDark ("Its ramp, sRGB", Vector) = (0.1059,0.0627,0.1804,1)
        _HollowMid ("", Vector) = (0.4824,0.2745,0.8314,1)
        _HollowLight ("", Vector) = (0.7804,0.6078,1,1)
        _HollowRim ("", Vector) = (0.9451,0.8706,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" "PreviewType"="Plane" }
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
            #include "Breath.hlsl"
            #include "Hollow.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 at : TEXCOORD1;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            float4 _MainTex_TexelSize, _Color, _FlashColor;
            float _Flash;
            float4 _Cell;           // the drawing's cell in the world: the corner of its uv minimum, then of its maximum (x runs backwards when he faces left)
            float4 _CellUv;         // the same corners on the sheet

            Varyings vert (Attributes v)
            {
                Varyings o;
                float3 at = TransformObjectToWorld(v.positionOS.xyz);
                o.uv = v.uv;
                if (_BreathAt.w > 0)
                {
                    // which corner of the cell this is, and the same corner a margin further out
                    float2 k = step(.5, (v.uv - _CellUv.xy) / (_CellUv.zw - _CellUv.xy));
                    at.xy = lerp(_Cell.xy, _Cell.zw, k) + (k * 2 - 1) * .1 * sign(_Cell.zw - _Cell.xy);
                }
                o.at = at.xy;
                o.color = v.color;
                o.positionCS = TransformWorldToHClip(at);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float seen = 1;
                if (_BreathAt.w > 0)
                {
                    float2 cell = (i.at - Breathe(i.at) - _Cell.xy) / (_Cell.zw - _Cell.xy);
                    uv = lerp(_CellUv.xy, _CellUv.zw, cell);
                    seen = all(cell == saturate(cell));         // the neighbour on the sheet is not his
                }
                uv.x += HollowTear(uv.y * _MainTex_TexelSize.w) * _MainTex_TexelSize.x;
                // no mipmaps on his sheets, so the level is plain
                half4 c = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0);
                if (_HollowAmount > 0) c.rgb = HollowInk(c.rgb);
                c *= i.color;
                c.a *= seen;
                c.rgb = lerp(c.rgb, _FlashColor.rgb, _Flash);
                return c * _Color;
            }
            ENDHLSL
        }
    }
}
