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

            float4 _Color, _FlashColor;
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
                half4 c = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, i.uv, 0);
                half3 at = sqrt(saturate(c.rgb));
                float3 cell = at * ((Cells - 1) / Cells) + .5 / Cells;
                half3 two = SAMPLE_TEXTURE3D_LOD(_PaintTwo, sampler_PaintTwo, cell, 0).rgb;
                half3 three = SAMPLE_TEXTURE3D_LOD(_PaintThree, sampler_PaintTwo, cell, 0).rgb;
                half3 shown = lerp(lerp(at, two, saturate(_Paint)), three, saturate(_Paint - 1));
                c.rgb = shown * shown;
                c *= i.color;
                c.rgb = lerp(c.rgb, _FlashColor.rgb, _Flash);
                return c * _Color;
            }
            ENDHLSL
        }
    }
}
