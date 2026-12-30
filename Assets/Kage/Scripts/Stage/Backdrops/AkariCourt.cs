using System.Collections.Generic;
using UnityEngine;
using static Kage.BackdropLayer;
using static Kage.Silhouettes;
using static Kage.KMath;

namespace Kage
{
    // A quiet stretch of water separates the finale from the crowded streets.
    static class AkariCourt
    {
        static readonly Color Ink = Hex("#631831"), Mist = Hex("#ff97b3"), Lamp = Hex("#ffe1e4");

        public static Transform Build(Transform root, CameraRig cam, float start, float end)
        {
            var top = new GameObject("Backdrop_CityOfEchoes").transform;
            top.SetParent(root, false);
            var c = new BackdropCanvas(top, cam, start, end, 418);
            var pulse = EchoPulseFx.Make(top, "CityPulse");
            var clouds = RoseSky(c);
            Shore(c);
            CityOfEchoesBackdrop.Street(c, pulse, rose:true);

            // Keep the tree in view on a corner push. The paving itself stays in world space.
            var tree = AkariCherry.Plant(c.Layer(Mid), BackdropCanvas.OrderOf(Mid) + 3);
            Bank(c);
            c.Band(Mid, "ReflectedLight", c.From(Mid), c.To(Mid), 0, 2.25f,
                Mist.WithA(.34f), Mist.WithA(0), 6);
            SakuraFall.Create(c.Layer(Mid), BackdropCanvas.OrderOf(Mid) + 7, tree, clouds);
            return top;
        }

        static Transform RoseSky(BackdropCanvas c)
        {
            c.Sky(new[] { -6f, .9f, 1.8f, 2.9f, 4.25f, 10f },
                new[] { Mist, Mist, Hex("#ee648a"), Hex("#b72d5b"), Hex("#720f38"), Hex("#480a26") });
            Vector2 moon = new(3.18f, 2.95f);
            c.Glow(FarWeather, "MoonHaloOuter", moon, 1.91f, Mist.WithA(.36f));
            c.Glow(FarWeather, "MoonHalo", moon, .92f, Lamp.WithA(.58f), sub:1);
            c.Poly(FarWeather, "Moon", Ellipse(moon,.52f,.52f,80), Hex("#ffc7d5"), 2);
            c.Glow(FarWeather, "Moonlight", moon, .5f, Lamp.WithA(.42f), sub:3);

            // Repeat the same silhouettes beyond both edges of the widest view.
            // The whole bank can then travel indefinitely without a visible wrap.
            var clouds = new List<(Vector2[], Color)>();
            const float period = SakuraFall.CloudPeriod;
            for (int tile=-2; tile<=1; tile++)
            {
                for (int i=0; i<17; i++)
                {
                    float x = tile*period + (i+.35f*c.H(i+400))*period/17;
                    float y = 2.35f + 2.65f*c.H(i+425);
                    float w = .61f + 1.26f*c.H(i+450);
                    clouds.Add((CloudBank(new(x,y),w,.084f*w,76+i), Mist.WithA(.28f)));
                    clouds.Add((Ellipse(new(x-.19f,y-.058f*w),w*.81f,.009f), Lamp.WithA(.23f)));
                }
                float offset = tile*period;
                clouds.Add((CloudBank(new(offset+3.96f,2.71f),1.04f,.085f,28), Mist.WithA(.63f)));
                clouds.Add((CloudBank(new(offset-.26f,3.13f),1.62f,.12f,31), Mist.WithA(.52f)));
            }
            return c.Multi(FarWeather, "NightClouds", clouds, 4).transform;
        }

        static void Shore(BackdropCanvas c)
        {
            float a = c.From(Far), b = c.To(Far);
            c.Band(Far, "LastLight", a, b, .6f, 2.62f, Mist, Mist.WithA(0));
            for (int i = 0; i < 2; i++)
                c.Poly(Far, "Ridge", Range(a,b,1.59f-.26f*i,.69f,.14f,33+i),
                    Color.Lerp(Ink,Mist,.52f-.24f*i), i+1);

            var city = new List<(Vector2[], Color)>();
            int n = 0;
            for (float x = a; x < b; n++)
            {
                float w = .21f + .39f*c.H(n);
                float y = .76f + .44f*c.H(100+n);
                int tiers = n%7 == 3 ? 4 : 1;
                for (int j = 0; j < tiers; j++)
                {
                    float h = y + j*.235f;
                    float e = w*(1f-.11f*j);
                    city.Add((Rect(x-e*.72f, j==0 ? .49f : h-.18f, x+e*.72f,h), Ink));
                    SpringBackdrop.Eaves(city, x, h, e, .21f, Ink);
                    for (int k = -2; k <= 2; k++)
                    {
                        float u = x + k*e*.22f;
                        city.Add((Rect(u-.014f,h-.083f,u+.014f,h-.042f), Lamp.WithA(.75f)));
                    }
                    if (j == 3) city.Add((Rect(x-.009f,h,x+.009f,h+.39f),Ink));
                }
                x += w*1.57f;
            }
            c.Multi(Far,"DistantWard",city,3);
            c.Band(Far,"LakeMist",a,b,.65f,2.01f,Mist.WithA(.84f),Mist.WithA(0),4);

            a = c.From(Mid);
            b = c.To(Mid);
            c.Band(Mid,"StillWater",a,b,-1f,.68f,Ink,Hex("#df6589"));
            var light = new List<(Vector2[], Color)>();
            for (int i=0; i<480; i++)
            {
                float x = Mathf.Lerp(a,b,c.H(210+i)), y = .68f*c.H(750+i);
                light.Add((Ellipse(new(x,y),.022f+.22f*c.H(1300+i),.005f,6),
                    (i%3==0 ? Ink : Lamp).WithA(.36f)));
            }
            c.Multi(Mid,"Reflections",light,1);
        }

        static void Bank(BackdropCanvas c)
        {
            var bank = new List<(Vector2[], Color)>();
            bank.Add((Range(-16,16,.08f,.095f,.08f,53), Ink));
            for (int i=-4;i<=4;i++)
            {
                float x = i*1.87f;
                bank.Add((Tufts(x,x+1.87f,.12f,.11f,71+i,.14f),Ink));
            }
            c.Multi(Mid,"GrassyBank",bank,4);
            var drift = new List<(Vector2[], Color)>();
            for (int i=0;i<750;i++)
            {
                float x = 16f*(c.H(1900+i)-.5f);
                float y = .1f+.048f*Mathf.Sin(x*4)+.051f*c.H(2800+i);
                float r = .009f+.028f*c.H(3700+i);
                drift.Add((Ellipse(new(x,y),r,r*.38f,6), i%5==0 ? Lamp : Mist.WithA(.72f)));
            }
            c.Multi(Mid,"FallenBlossoms",drift,5);
            var paving = new List<(Vector2[], Color)>();
            for (int i=0;i<280;i++)
            {
                float x = 20*(c.H(4600+i)-.5f);
                float t = c.H(4900+i);
                float y = -.04f-.55f*t*t;
                float r = .014f+.029f*c.H(5200+i);
                paving.Add((Ellipse(new(x,y),r,r*.34f,7), Mist.WithA(.62f-.37f*t)));
            }
            c.Multi(Floor,"ScatteredPetals",paving,5);
        }
    }
}
