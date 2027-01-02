// Kage/Unlit for Akari's drawing. Her sheets are drawn in the paints of phase I, and two tables turn them into those of II and III (AkariPaint.cs, Tools/kage_combat/akari_paint.py).
// _Paint is 0 in phase I, 1 in II and 2 in III, and runs between them while a shift changes her.
Shader "Kage/Repaint"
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
        _Paint ("Phase", Range(0,2)) = 0
        [NoScaleOffset] _PaintTwo ("Phase II", 3D) = "" {}
        [NoScaleOffset] _PaintThree ("Phase III", 3D) = "" {}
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
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE3D(_PaintTwo);
            TEXTURE3D(_PaintThree);
            SAMPLER(sampler_PaintTwo);

            float4 _MainTex_TexelSize, _Color, _FlashColor;
            float _Flash, _Paint;

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            // A table asks and answers in the square root of the light. Its first and last colours lie in the middle of its first and last cells.
            static const half Cells = 24;

            half4 frag (Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                uv.x += HollowTear(uv.y * _MainTex_TexelSize.w) * _MainTex_TexelSize.x;
                half4 c = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0);
                half3 at = sqrt(saturate(c.rgb));
                float3 cell = at * ((Cells - 1) / Cells) + .5 / Cells;
                half3 two = SAMPLE_TEXTURE3D_LOD(_PaintTwo, sampler_PaintTwo, cell, 0).rgb;
                half3 three = SAMPLE_TEXTURE3D_LOD(_PaintThree, sampler_PaintTwo, cell, 0).rgb;
                half3 shown = lerp(lerp(at, two, saturate(_Paint)), three, saturate(_Paint - 1));
                c.rgb = shown * shown;
                if (_HollowAmount > 0) c.rgb = HollowInk(c.rgb);        // her echo: each phase's paints by their brightness
                c *= i.color;
                c.rgb = lerp(c.rgb, _FlashColor.rgb, _Flash);
                return c * _Color;
            }
            ENDHLSL
        }
    }
}
