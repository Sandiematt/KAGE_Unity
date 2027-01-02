// A fighter's drawing in Hollow violet (SpriteFighterView.SetHollow): Act IV's echoes, and Corrupted Rem's ghosts. Kage/Unlit but for that: the same tint, and the white flash goes over the violet.
// _GlitchAmp tears the picture sideways by that many pixels of its sheet (1 to 3) in bands that _GlitchSeed picks: give it a new one every few frames.
// Who has a shader of his own (Akari's paints, Raikon's cloth, a breath) is violet by the same lines in there (Hollow.hlsl).
// It lies in Resources because nothing but code asks for it: a build would leave it out otherwise, as it would KageFlame.
Shader "Kage/SpriteHollow"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        [HDR] _Color ("Tint", Color) = (1,1,1,1)
        [HDR] _FlashColor ("Flash Colour", Color) = (1,1,1,1)
        _Flash ("Flash Amount", Range(0,1)) = 0
        _HollowAmount ("How much of an echo's violet (Hollow.hlsl)", Range(0,1)) = 1
        _HollowDark ("Its ramp, sRGB", Vector) = (0.1059,0.0627,0.1804,1)
        _HollowMid ("", Vector) = (0.4824,0.2745,0.8314,1)
        _HollowLight ("", Vector) = (0.7804,0.6078,1,1)
        _HollowRim ("", Vector) = (0.9451,0.8706,1,1)
        _GlitchAmp ("Torn sideways, pixels", Range(0,3)) = 0
        _GlitchSeed ("Which bands", Float) = 0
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
            float4 _MainTex_TexelSize, _Color, _FlashColor;
            float _Flash;

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                uv.x += HollowTear(uv.y * _MainTex_TexelSize.w) * _MainTex_TexelSize.x;
                half4 c = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0);       // no mipmaps on a sheet
                c.rgb = HollowInk(c.rgb);
                c *= i.color;
                c.rgb = lerp(c.rgb, _FlashColor.rgb, _Flash);
                return c * _Color;
            }
            ENDHLSL
        }
    }
}
