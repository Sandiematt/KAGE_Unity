// The scene of Reaper's Requiem (Stage/ArtScenes/RequiemScene.cs): flat vertex colours seen through an eye. _Lid holds the eye in the world, its middle
// and half its width and height; nothing outside the lids is drawn. No LightMode tag, as Kage/Unlit has none.
Shader "Kage/Weapons/YamigamaScene"
{
    Properties
    {
        [HDR] _Color ("Tint", Color) = (1,1,1,1)
        _Lid ("Eye: middle x, y, half width, half height", Vector) = (0,0,99,99)
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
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

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 at : TEXCOORD0; };

            CBUFFER_START(UnityPerMaterial)
                float4 _Color, _Lid;
                float _SrcBlend, _DstBlend;
            CBUFFER_END

            Varyings vert (Attributes v)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.color = v.color;
                o.at = (world.xy - _Lid.xy) / max(_Lid.zw, 1e-3);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float lid = pow(saturate(1 - i.at.x * i.at.x), .8) - abs(i.at.y);        // above 0 between the lids
                half4 c = i.color * _Color;
                c.a *= saturate(lid / max(fwidth(lid), 1e-5) + .5) * step(abs(i.at.x), 1);
                return c;
            }
            ENDHLSL
        }
    }
}
