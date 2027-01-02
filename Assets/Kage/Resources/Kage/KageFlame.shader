// The game's fire (Flames.cs). The texture is no picture but heat: a loop of 32 frames that were rendered in Blender out of Tripo's flames (Tools/flame_art), a slice of a 3D texture for each. The slices are
// blended, which moves the edge of a tongue instead of fading one drawing into the next, and only then is the heat cut into four flat tones with hard edges: so it burns at 60 frames a second, stays sharp at
// any size, and costs one read of one 4 MB texture. The colours come out premultiplied: the rim covers what is behind it, and the light of the two hottest tones may go over 1 for the bloom.
Shader "Kage/Flame"
{
    Properties
    {
        [NoScaleOffset] _Heat ("Heat", 3D) = "black" {}
        [HDR] _Rim ("Rim", Color) = (0.2,0.01,0.01,1)
        [HDR] _Body ("Body", Color) = (1,0.14,0.01,1)
        [HDR] _Bright ("Bright", Color) = (1,0.46,0.02,1)
        [HDR] _Core ("Core", Color) = (1,0.9,0.54,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE3D(_Heat); SAMPLER(sampler_Heat);
            CBUFFER_START(UnityPerMaterial)
                half4 _Rim, _Body, _Bright, _Core;
            CBUFFER_END

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 how : TEXCOORD1;         // hour of the loop, how much of it is eaten away, how much hotter it is, alpha
            };

            Varyings vert(float4 pos : POSITION, float2 uv : TEXCOORD0, float4 how : COLOR)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(pos.xyz);
                o.uv = uv;
                o.how = how;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float h = SAMPLE_TEXTURE3D(_Heat, sampler_Heat, float3(i.uv, i.how.x + 1.0 / 64.0)).r;
                h = h * (1 + i.how.z) - i.how.y * 1.05;
                float soft = clamp(fwidth(h) * 1.5, 0.006, 0.2);      // never so soft that no heat at all shows at the seam of two strips
                half4 k = saturate((h - float4(0.13, 0.30, 0.50, 0.74)) / soft + 0.5);
                half3 c = lerp(lerp(lerp(_Rim.rgb, _Body.rgb, k.y), _Bright.rgb, k.z), _Core.rgb, k.w);
                half a = k.x * i.how.w;
                return half4(c * a, a);
            }
            ENDHLSL
        }
    }
}
