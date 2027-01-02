// Unlit vertex-colour shader used by every procedural mesh in KAGE (character parts, stage, VFX).
// No LightMode tag, so it renders in both the URP 2D Renderer and the Universal Renderer.
// _Color can go above 1 (HDR) so bloom picks up eyes, blade glints and VFX cores.
Shader "Kage/Unlit"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        [HDR] _Color ("Tint", Color) = (1,1,1,1)
        [HDR] _FlashColor ("Flash Colour", Color) = (1,1,1,1)
        _Flash ("Flash Amount", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 10
        _Hollow ("In the violet of an echo (Vfx.HollowOverride.cs)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Blend [_SrcBlend] [_DstBlend]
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
                float3 flow : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Color;
                float4 _FlashColor;
                float _Flash;
                float _SrcBlend;
                float _DstBlend;
                float _Hollow;
                float4 _FlowA;
                float4 _FlowB;
                float4 _FlowC;
            CBUFFER_END

            Varyings vert (Attributes v)
            {
                Varyings o;
                float3 posOS = v.positionOS.xyz;
                if (_FlowC.z > 0.5)
                {
                    float w = v.flow.x;
                    if (w > 0.0005)
                    {
                        float wave = sin(_FlowB.w + v.flow.y) * _FlowB.y + sin(_FlowC.x + v.flow.z) * _FlowB.z;
                        float a = (_FlowB.x + wave) * w;
                        float sn, cs;
                        sincos(a, sn, cs);
                        float2 d = posOS.xy - _FlowA.xy;
                        float w2 = w * w;
                        posOS.xy = _FlowA.xy + float2(d.x * cs - d.y * sn, d.x * sn + d.y * cs) + _FlowA.zw * w2;
                    }
                    float3 posWS = TransformObjectToWorld(posOS);
                    if (posWS.y < _FlowC.y) posWS.y = _FlowC.y;
                    o.positionCS = TransformWorldToHClip(posWS);
                }
                else
                {
                    o.positionCS = TransformObjectToHClip(posOS);
                }
                o.color = v.color;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half4 c = tex * i.color;
                c.rgb = lerp(c.rgb, _FlashColor.rgb, _Flash);
                c *= _Color;
                if (_Hollow > 0.5) c.rgb = HollowFx(c.rgb, _Hollow, _DstBlend < 1.5);
                return c;
            }
            ENDHLSL
        }
    }
}
