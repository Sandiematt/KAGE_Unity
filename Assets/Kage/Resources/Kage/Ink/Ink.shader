Shader "Kage/CombatLab/Ink"
{
    Properties
    {
        _Bristles ("Bristles", 2D) = "white" {}
        _Age ("Age", Float) = 0
        _Shape ("Shape", Float) = 0
        _Palette ("Palette", Float) = 0
        _Hold ("Hold", Float) = .053
        _Life ("Life", Float) = .255
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #define INK 1
            #include "Stroke.hlsl"
            ENDHLSL
        }
    }
}
