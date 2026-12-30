// A screen's own look (UI/Default) with a round hole in it that grows or closes: Act II's opening on the campaign map (ActOpening.cs).
// The edge is ragged like wet ink, a line of light runs along it, and ahead of it the colours already turn to those that come.
// The numbers are global, so that one step of the opening moves every part of the screen that goes, on whatever canvas it lies. Places are taken from where a point lands on the screen:
// on an overlay canvas, which the game's is, unity_ObjectToWorld is not the canvas's place in the world, and an opening measured with it began beside the screen and ended half way over it.
Shader "Kage/ActOpening"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 mask : TEXCOORD1;
                float2 from : TEXCOORD2;        // how far from the opening's centre, the middle of the screen, px of the stage
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            half4 _Color, _TextureSampleAdd;
            float4 _ClipRect;
            float _UIMaskSoftnessX, _UIMaskSoftnessY;
            int _UIVertexColorAlwaysGammaSpace;

            sampler2D _ActOpenNoise;
            float4 _ActOpenAt;          // xy half the screen's size in px of the stage, w the radius in px
            float4 _ActOpenHow;         // x +1: what is outside stays, -1: what is inside; y how ragged the edge is, z how far ahead of it the colours turn, w how wide its light is, all px
            half4 _ActOpenLight;        // the light along the edge, a how strong
            half4 _ActOpenTurn;         // the colour what goes turns to, a how much

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                float2 pixel = o.vertex.w / abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
                float4 rect = clamp(_ClipRect, -2e10, 2e10);
                o.mask = float4(v.vertex.xy * 2 - rect.xy - rect.zw, .25 / (.25 * half2(_UIMaskSoftnessX, _UIMaskSoftnessY) + abs(pixel)));
                o.from = o.vertex.xy / o.vertex.w * _ActOpenAt.xy;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                if (_UIVertexColorAlwaysGammaSpace && !IsGammaSpace()) v.color.rgb = UIGammaToLinear(v.color.rgb);
                o.color = v.color * _Color;
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                half4 c = i.color * (tex2D(_MainTex, i.uv) + _TextureSampleAdd);
                #ifdef UNITY_UI_CLIP_RECT
                half2 m = saturate((_ClipRect.zw - _ClipRect.xy - abs(i.mask.xy)) * i.mask.zw);
                c.a *= m.x * m.y;
                #endif

                half rough = tex2D(_ActOpenNoise, i.from / 620).r * .68 + tex2D(_ActOpenNoise, i.from / 170 + .37).r * .32 - .5;
                // px from the edge, more than 0 on the side that stays
                float off = (length(i.from) + rough * _ActOpenHow.y - _ActOpenAt.w) * _ActOpenHow.x;
                c.a *= saturate(off / 5 + .5);
                float side = max(off, 0);
                half grey = dot(c.rgb, half3(.3, .55, .15));
                half ahead = saturate(1 - side / _ActOpenHow.z);
                c.rgb = lerp(c.rgb, _ActOpenTurn.rgb * (grey * 1.7 + .34), ahead * ahead * _ActOpenTurn.a);
                c.rgb = lerp(c.rgb, _ActOpenLight.rgb, exp(-side / _ActOpenHow.w) * _ActOpenLight.a);
                c.rgb = lerp(c.rgb, lerp(_ActOpenLight.rgb, 1, .45 + .3 * _ActOpenHow.x), exp(-side / _ActOpenHow.w * 5) * _ActOpenLight.a);     // white only at the very edge
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
