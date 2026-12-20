Shader "InkDuel/Pigment"
{
    Properties { _Font ("Type", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZTest Always ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"

            sampler2D _Font;
            struct V { float4 vertex:POSITION; float4 uv:TEXCOORD0; float4 pigment:COLOR; };
            struct F { float4 vertex:SV_POSITION; float4 uv:TEXCOORD0; float4 pigment:COLOR; float2 fibre:TEXCOORD1; };

            float hash(float2 p)
            {
                float3 x=frac(p.xyx*float3(.1031,.1030,.0973));
                x+=dot(x,x.yzx+33.33);
                return frac((x.x+x.y)*x.z);
            }
            float noise(float2 p)
            {
                float2 a=floor(p), t=frac(p);
                t=t*t*(3-2*t);
                return lerp(lerp(hash(a),hash(a+float2(1,0)),t.x),
                            lerp(hash(a+float2(0,1)),hash(a+1),t.x),t.y);
            }
            F vert(V v)
            {
                F f;
                f.vertex=UnityObjectToClipPos(v.vertex);
                f.fibre=v.vertex.xy*100;
                f.uv=v.uv;
                f.pigment=v.pigment;
                return f;
            }
            half4 frag(F f):SV_Target
            {
                float4 c=f.pigment;
                if (f.uv.z>1.5) c.a*=tex2D(_Font,f.uv.xy).a;
                else
                {
                    float2 p=f.fibre;
                    float grit=hash(floor(p*2.6))-.5;
                    float grain=noise(p*.52)-.5;
                    float wash=noise(float2(p.x*.18+p.y*.057,p.y*.055))-.5;
                    if(f.uv.z>.5)
                    {
                        float r = saturate(1-dot(f.uv.xy,f.uv.xy));
                        c.a*=r*r;
                    }
                    c.rgb+= (grit*.021+grain*.032+wash*.056)*(.34+min(.82,2.3*c.g));
                    // Reserve the darkest contour lines when a hit bleaches the wash.
                    float contour=smoothstep(.052,.12,max(c.r,max(c.g,c.b)));
                    c.rgb=lerp(c.rgb, float3(.94,.993,1), f.uv.w*(.16+.84*contour));
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                c.rgb=GammaToLinearSpace(saturate(c.rgb));
                #endif
                return c;
            }
            ENDCG
        }
    }
}
