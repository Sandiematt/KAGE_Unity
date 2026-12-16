Shader "Kage/Tenrin"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Cast-local metres, mirrored by the parent. All motion follows combat time.
            CBUFFER_START(UnityPerMaterial)
            float4 _Wheel;    // centre xy, radii xy
            float4 _Spin;     // resolved grip xy, clockwise radians, distance from grip to tip
            float4 _Beat;     // frame, opening, lock, visibility
            float4 _Impact;   // elapsed, beam, fade, forward pass
            CBUFFER_END

            struct Varying { float4 position : SV_POSITION; float2 p : TEXCOORD0; };
            Varying vert(float4 v : POSITION)
            {
                Varying o;
                o.position = TransformObjectToHClip(v.xyz);
                o.p = v.xy + float2(2, 2);
                return o;
            }

            float hash(float x)
            {
                x = frac(x * .1031);
                x *= x + 33.33;
                return frac(x * (x + x));
            }

            float filament(float d, float w, float px)
            {
                return saturate(.5 + (w - abs(d)) / px) * saturate(2*w/px);
            }

            // Narrow ivory filament, gold shoulder and a broad, lower-value amber penumbra.
            float3 fire(float d, float w, float px)
            {
                float halo = rcp(1 + d*d / max(w*w*18, .000001));
                return float3(1,.83,.38)*filament(d,w,px)
                     + float3(1,.38,.008)*filament(d,w*1.85,px)
                     + float3(.79,.155,.003)*halo + float3(.05,.009,.0004)*sqrt(halo);
            }

            // Staggered, scythe-shaped streaks, each cut to a different length in polar space.
            float cuts(float r, float turn, float time, float density, float px)
            {
                float row = r*density;
                float id = floor(row);
                float h = hash(id);
                float a = frac(turn * (2 + floor(4*h)) + time*(.65+h) + 17*h);
                float weight = saturate(1.23 - 1.72*a) * saturate(16*a);
                float curve = frac(row)-.24 - .46 * weight * weight;
                float w = weight * (.035 + .20*h);
                return filament(curve,w,px*density) * weight * (h+.22);
            }

            float4 frag(Varying i) : SV_Target
            {
                float2 p = i.p;
                float2 q = (p-_Wheel.xy)/_Wheel.zw;
                float r = max(.0001, length(q));
                float a = atan2(q.y, q.x + .00001);
                float turn = a * .15915494;
                float t = _Beat.x, open = _Beat.y, locked = _Beat.z;
                float age = _Impact.x, beam = _Impact.y, fade = _Impact.z;
                float pixel = max(.0005,abs(ddx(p.x)));
                float px = pixel/_Wheel.w;
                float gap = r - 1;
                // The blade paints the dial clockwise. Before its first turn is complete
                // only angles it has crossed are visible. Each later pass lights them again.
                float wind = a + _Spin.z;
                float turns = _Spin.z * .15915494;
                float arc = frac(-turn);
                float past = turns - arc + .18*clamp(gap,-.28,.14);
                float stroke = smoothstep(-.04,.04,past) * smoothstep(-.01,.14,arc);
                stroke = lerp(stroke,1,smoothstep(.72,1,turns));
                float painted = lerp(smoothstep(.06,.83,turns), stroke, smoothstep(.72,.96,r));
                float behind = frac(turn + turns);
                float head = (1-smoothstep(.015,.265,behind)) * smoothstep(0,.014,behind);
                float flow = turns * 19;
                float serration = sin(5*wind + 2*r) + .55*sin(9*a + flow*.62) + .33*sin(23*a + flow*1.2);
                float d = gap + .009*serration;
                float bristle = sin(31*a+flow*1.7 + r*76)*sin(13*a+flow*.69 - r*131);
                float thickness = .019 + .006*sin(7*wind) + .006*sin(12*a+flow*.47) + .005*locked + .004*bristle + .012*head;

                // A dark stage with a pool of amber bounced light inside the rim.
                float3 col = float3(.003,.0023,.0023);
                float inside = saturate((1.08-r)*8);
                float blaze = .7 + .3*sin(31*a+flow*.7)*sin(23*a+flow*.25);
                float3 light = float3(.036,.011,.001) * inside * blaze;
                light += fire(d,thickness,px);
                light += float3(1,.94,.47)*filament(d+.005*bristle,.011+locked*.003,px);
                float flick = frac(turn*9 + flow*.094 + sin(5*wind)*.16);
                float fringe = gap - .078*flick + .012*serration;
                light += fire(fringe, .012*(1-flick),px) * (1-flick);
                light += float3(2.3,.97,.18)*cuts(r+serration*.012,turn,flow*.056,32,px)*saturate(1-abs(gap)*10);
                light += fire(gap+.055+.013*sin(5*wind),.0037,px)*.71;
                light += fire(gap-.071+.021*sin(3*a+flow*.23),.0023,px)*saturate(.48+.69*sin(4*a+flow*.32));
                float flecks = cuts(r,turn,flow*.045,46,px);
                float blades = cuts(r + .042*sin(3*a+flow*.25), turn,flow*.036,20,px);
                light += float3(2.7,1.17,.18) * (flecks*1.3+blades*1.9) * saturate(1.32-abs(gap)*6.4);
                light += float3(1,.37,.026)*flecks*saturate(1.1-abs(gap)*2.24);

                light *= .68 + .32*locked + head*.8;
                light += fire(gap-.045*behind,.009 + .014*head,px) * head;

                // The inner curl takes its origin and pitch from the hand and blade.
                float2 v = (p-lerp(_Spin.xy, _Wheel.xy, locked)) / lerp(_Spin.ww, _Wheel.zw, open);
                v.y *= lerp(1.1 + .12*sin(_Spin.z),1,locked);
                float vr = length(v);
                float vt = atan2(v.y,v.x+.00001)*.15915494;
                float scroll = vr * 3.2 - (vt + turns) * 2;
                float swirl = frac(scroll)-.5;
                float spiral = saturate((.99 - vr)*2.5) * (1-locked) * .77;
                light += (fire(swirl,.037,px*6)*(.55+.45*sin(12*vr+_Spin.z)) +
                        float3(1,.37,.03)*cuts(vr,vt,-turns,38,px)) * spiral;
                float iris = lerp(.68 + .04*sin(_Spin.z), .747, locked);
                light += fire(r-iris,.0045,px)*(.29+.67*locked);
                light += fire(r-iris-.021,.0019,px)*(.2+.51*locked);
                light += fire(r-.398,.009,px)*locked;
                light += (fire(r-.42,.0021,px) + fire(r-.356,.0025,px)
                        + fire(r-.51,.0019,px) + fire(r-.633,.0017,px)) * .62*locked;
                float spoke = abs(sin(6*a))*r;
                light += float3(.92,.4,.05) * rcp(1+spoke*spoke*31) *
                         inside * saturate((r-.15)*3) * (.2+.35*locked+.2*_Impact.w+.42*head);
                // An inner band races out to the rim with each new turn.
                float progress = frac(turns);
                float wave = r - lerp(.31,.99,smoothstep(.04,1,progress));
                float charge = smoothstep(.85,1.15,turns) * sin(progress*3.14159265);
                light += (fire(wave,.0055,px) + fire(wave+.031,.0025,px)*.42) * charge * .63;
                light *= painted;

                // Horizontal streaks skim the silhouette and the ground catches the bottom of the wheel.
                float lane = floor(p.y*31);
                float speed = hash(lane);
                float trail = frac(flow*.033*(1+speed)+p.x*.086+speed*19);
                float lines = filament(frac(p.y*31)-.5,.08*speed,pixel*31) * saturate((speed-.58)*5)
                            * saturate(4-9*trail) * saturate(abs(p.x-1.7)*.62-1);
                light += float3(2.65,1.03,.12)*lines;
                float floorY = p.y + .006*sin(p.x*11+flow*.37);
                light += fire(floorY,.009,pixel)*saturate(2-abs(p.x-1.9)*.36)*(.44+.38*blaze);
                light *= smoothstep(-.07,.018,p.y);
                // A short intake before contact leaves contrast for the burst.
                float intake = smoothstep(153,159,t) * (1-step(0,age));
                light *= fade * (1-.62*intake);
                light *= lerp(1,.29+.46*smoothstep(.88,.99,r),beam);
                if (beam > 0)
                {
                    // From the same hub as the dial, a dense central shaft breaks up
                    // into long, tapering streaks and a lower, much wider spray.
                    float2 delta = p - float2(_Wheel.x, 0);
                    float height = max(0,delta.y);
                    float distance = length(delta);
                    float angle = atan2(delta.y,delta.x+.00001);
                    float hot = 1-.78*smoothstep(0,2.5,age);
                    float width = .072 + .17*beam + .018*sin(height*3-age*.47) + .24*exp(-height*2);
                    float x = delta.x / (1+.055*height);
                    float column = abs(x) / width;
                    float3 sun = float3(1,.64,.09) * saturate(2.7-1.5*column);
                    sun += float3(1,.97,.63) * saturate(3-3.8*column);
                    sun += fire(abs(x)-width*.8,.014,pixel);
                    // Several thin jets start on a slant. The near-white centre
                    // clears first, leaving the amber filaments hanging in the air.
                    float row = (delta.x-.04*sin(3*x)) / (1+.28*height) * 49;
                    float seed = hash(floor(row));
                    float reach = .5 + 4.8*seed*seed;
                    float cells = filament(frac(row)-.5,.05+.16*seed,pixel*49/(1+.28*height));
                    float shafts = saturate(1.3-abs(row)/27) * saturate(1.25-height/reach);
                    float pulse = .65+.35*sin(11*height+23*seed-1.53*age);
                    sun += float3(1.7,.7,.05)*shafts*(4*cells*pulse + .62*seed*seed);
                    sun += float3(1.6,.92,.36)*cells*saturate(2.2-column);
                    sun *= hot;
                    sun += float3(.155,.035,.003) / (.35+delta.x*delta.x);
                    float ray = hash(floor(angle*71));
                    float fan = saturate(1.12-distance/(.45+ray*ray*4)) * saturate((ray-.48)*2.2);
                    float jets = saturate(1.2-distance*.54) * (.65+.35*sin(158*angle+age*.22));
                    sun += float3(2.4,.94,.045)*(fan + jets)*hot;
                    sun += float3(3,1.64,.44)*saturate(1.34-distance*1.85);
                    sun += fire(p.y,.023,pixel)*1.2;
                    light += sun*beam*smoothstep(-.08,.035,p.y);
                    light += float3(2,.64,.023)*hot*beam*exp(-abs(p.y)*12)*saturate(1.5-abs(delta.x)*.41);
                }
                float dim = _Beat.w;
                float floorShade = lerp(.53,.982,smoothstep(-.07,.14,p.y));
                return float4((col + light * open)*dim, floorShade * dim);
            }
            ENDHLSL
        }
    }
}
