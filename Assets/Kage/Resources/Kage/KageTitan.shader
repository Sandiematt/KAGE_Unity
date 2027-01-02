// The pieces of Takashi's Susanoo (TakashiSusanooView.cs): a picture with a tint and a flash, as Kage/Unlit draws it, but nothing of it goes below the deck. Over the last hand's breadth it thins out, so that it
// goes over into the fire it stands in however low it crouches.
Shader "Kage/Titan"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        [HDR] _FlashColor ("Flash Colour", Color) = (1,1,1,1)
        _Flash ("Flash Amount", Range(0,1)) = 0
        _Hollow ("The echo's: violet lacquer, bright edges", Float) = 0
        _Deck ("Height of the deck, and over how much it thins out", Vector) = (-1000,0.35,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Hollow.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST, _FlashColor, _Deck;
                float _Flash, _Hollow;
            CBUFFER_END

            struct Varyings
            {
                float4 pos : SV_POSITION;
                half4 color : COLOR;
                float3 uv : TEXCOORD0;      // and how far over the deck, 1 where it is whole
            };

            Varyings vert(float4 pos : POSITION, half4 color : COLOR, float2 uv : TEXCOORD0)
            {
                Varyings o;
                float3 at = TransformObjectToWorld(pos.xyz);
                o.pos = TransformWorldToHClip(at);
                o.color = color * unity_SpriteColor;        // a sprite renderer hands its tint over here when the SRP batcher draws it
                o.uv = float3(uv, (at.y - _Deck.x) / _Deck.y);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.xy) * i.color;
                if (_Hollow > 0.5)
                {
                    // EchoPalette's Titan and TitanEdge: amber lacquer becomes the one, gold edges the other
                    float v = dot(LinearToSRGB(saturate(c.rgb)), float3(0.299, 0.587, 0.114));
                    c.rgb = SRGBToLinear(HollowRamp(v, float3(0.055, 0.03, 0.11), float3(0.4275, 0.2196, 0.7882), float3(0.8863, 0.7843, 1), float3(0.97, 0.94, 1)));
                }
                c.rgb = lerp(c.rgb, _FlashColor.rgb, _Flash);
                c.a *= saturate(i.uv.z);
                return c;
            }
            ENDHLSL
        }
    }
}
