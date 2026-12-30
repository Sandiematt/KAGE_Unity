using System.Collections.Generic;
using UnityEngine;
using static Kage.Silhouettes;
using static Kage.BackdropLayer;
using static Kage.KMath;

namespace Kage
{
    // Stage-specific views of the City, chosen by StageBackdrop. The location's default night
    // painter is only for callers that name the location and no stage.
    static class SpringBackdrop
    {
        static readonly Color Wine = Hex("#64213e"), Ink = Hex("#38152e"), Gold = Hex("#ffcc91"),
            Paper = Hex("#ffe7d2"), Rose = Hex("#f37998");

        /// <summary>The spring look of an Act II road or sub-boss court, or null for a stage that has none.</summary>
        public static Transform Build(Transform root, CameraRig cam, string stage, float start, float end,
            IReadOnlyList<CityOfEchoesProp> props = null)
        {
            // The district grows darker as the road climbs. Each arena breaks the
            // skyline differently, so place the disc in the space between landmarks.
            (string zenith, string sky, string mist, float sunX) light = stage switch
            {
                "act2.stretch1" => ("#b64a76", "#ff99ae", "#ffdec2", 2.7f),
                "act2.sub1"     => ("#ab365e", "#fa7e8f", "#ffd7a9", .65f),
                "act2.stretch2" => ("#952352", "#ef5379", "#ffbc92", .9f),
                "act2.sub2"     => ("#852046", "#dd4265", "#ffa27d", -1.65f),
                "act2.stretch3" => ("#732557", "#da669c", "#ffc6cb", 1.8f),
                "act2.sub3"     => ("#591c50", "#c34b84", "#ffc2cd", 0f),
                "act2.stretch4" => ("#55173a", "#ab345e", "#ff9eac", 3.1f),
                "act2.sub4"     => ("#3e1334", "#972250", "#ff8097", 1.28f),
                _ => default
            };
            if (light.sky == null) return null;

            var top = new GameObject("Backdrop_CityOfEchoes").transform;
            top.SetParent(root, false);
            int seed = 17;
            foreach (char ch in stage) seed = (seed * 31 + ch) & 0x7fff;
            var c = new BackdropCanvas(top, cam, start, end, seed);
            var pulse = EchoPulseFx.Make(top, "SpringLight");
            Color mist = Hex(light.mist);
            bool river = stage == "act2.sub3" || stage == "act2.stretch3";
            Horizon(c, pulse, Hex(light.zenith), Hex(light.sky), mist, light.sunX, river);
            Village(c, mist, river);
            if (props != null) Street(c, stage, props);
            else SpringCourts.Paint(c, stage, pulse);
            // A low veil of reflected light separates the silhouettes of the fighters
            // from the scenery. Signs and checkpoint barriers stay crisp above it.
            c.Band(Near, "SpringMist", c.From(Near), c.To(Near), 0f, 2.45f,
                Rose.WithA(.41f), Rose.WithA(0f), 18);
            Ground(c, pulse, river);
            return top;
        }

        static void Horizon(BackdropCanvas c, EchoPulseFx pulse, Color zenith, Color sky, Color mist,
            float sunX, bool river)
        {
            c.Sky(new[] { -6f, 1.24f, 2.58f, 3.98f, 8f }, new[] { mist, mist, sky, zenith, Ink });
            var at = new Vector2(sunX, river ? 2.35f : 2.61f);
            float r = river ? .89f : .63f;
            var glow = c.Glow(FarWeather, "PearlHalo", at, r * 2.6f, Gold.WithA(.52f));
            pulse.AddWave(glow, .49f, .92f, .69f, .32f);
            c.Poly(FarWeather, "PearlDisc", Ellipse(at, r, r, 80), Paper, 1);
            var wisps = new List<(Vector2[], Color)>();
            for (int i = 0; i < 16; i++)
            {
                float x = Mathf.Lerp(-10, 12, c.H(i)), y = 1.75f + 2.75f * c.H(30 + i);
                float w = .5f + 2.1f * c.H(60 + i);
                wisps.Add((CloudBank(new(x,y), w, .14f, 25 + i), mist.WithA(.31f)));
                wisps.Add((Ellipse(new(x + .25f, y - .07f), w * 1.12f, .012f), mist.WithA(.55f)));
            }
            c.Multi(FarWeather, "SilkClouds", wisps, 2);
            for (int i = 0; i < 3; i++)
            {
                float y = 1.5f - i * .33f;
                c.Poly(Far, "Foothills", Range(c.From(Far), c.To(Far), y, .92f - i * .11f,
                    .12f, 11 + i + c.Seed % 79), Color.Lerp(sky, Wine, .23f + i * .21f), i * 2);
                c.Band(Far, "ValleyFog", c.From(Far), c.To(Far), y - .42f, y + .85f,
                    mist.WithA(.9f), mist.WithA(0), i * 2 + 1);
            }
        }

        static void Village(BackdropCanvas c, Color mist, bool river)
        {
            var skyline = new List<(Vector2[], Color)>();
            int n = 0;
            for (float x = c.From(Mid); x < c.To(Mid) + 1; n++)
            {
                float w = .44f + .49f * c.H(110 + n);
                float y = (river ? .82f : .72f) + c.H(220 + n) * .48f;
                var wall = Color.Lerp(Wine, Rose, .16f + .24f * c.H(280 + n));
                int tiers = n % 6 == 1 ? 4 : 1;
                skyline.Add((Rect(x-w*.75f, -1f, x+w*.75f, y), wall));
                for (int i = 0; i < tiers; i++)
                {
                    float h = y + i * .34f, e = w * (1f - i * .13f);
                    if (i > 0) skyline.Add((Rect(x-e*.58f, h-.29f, x+e*.58f, h), wall));
                    for (int j = -2; j <= 2; j++)
                    {
                        float wx = x + j * e * .2f;
                        skyline.Add((Rect(wx-.027f, h-.14f, wx+.027f, h-.064f), Gold.WithA(.68f)));
                    }
                    Eaves(skyline, x, h, e, .28f, Wine);
                }
                if (tiers > 1)
                {
                    float peak = y + 1.29f;
                    skyline.Add((Rect(x-.014f, peak, x+.014f, peak+.33f), Wine));
                    for (int i = 0; i < 4; i++)
                        skyline.Add((Ellipse(new(x,peak+.055f*i), .066f-.01f*i, .018f, 8), Wine));
                }
                x += w * 1.68f;
            }
            c.Multi(Mid, "Village", skyline);
            for (int i = 0; i < 10; i++)
            {
                float x = c.From(Mid) + (c.To(Mid) - c.From(Mid)) * (i + c.H(310+i)) / 10;
                SpringCherry.Plant(c, Mid, x, river ? .54f : 0f, .27f + c.H(350+i) * .19f, i%2, i%3==0, 1);
            }
            c.Band(Mid, "VillageHaze", c.From(Mid), c.To(Mid), .12f, 2.35f, mist.WithA(.87f), mist.WithA(0), 2);
            if (river) River(c, mist);
        }

        internal static void Eaves(List<(Vector2[], Color)> art, float x, float y, float w, float h, Color tile)
        {
            Vector2 P(float u, float v) => new(x + u*w, y + v*h);
            art.Add((new[] { P(-1,.3f), P(-.72f,.36f), P(-.48f,.62f), P(-.26f,1), P(.26f,1),
                P(.48f,.62f), P(.72f,.36f), P(1,.3f), P(.8f,0), P(-.8f,0) }, tile));
            art.Add((Line(P(-.32f,1), P(.32f,1), .034f), tile));
            art.Add((Line(P(-.81f,.05f), P(.81f,.05f), .012f), Rose.WithA(.58f)));
        }

        static void River(BackdropCanvas c, Color mist)
        {
            float a = c.From(Mid), b = c.To(Mid);
            c.Band(Mid, "Canal", a, b, -.12f, .8f, Wine, mist, 3);
            var ripples = new List<(Vector2[], Color)>();
            for (int i = 0; i < 210; i++)
            {
                float x = Mathf.Lerp(a,b,c.H(400+i)), y = .8f*c.H(650+i);
                ripples.Add((Ellipse(new(x,y), .04f+.53f*c.H(880+i), .009f, 8), Paper.WithA(.48f)));
            }
            c.Multi(Mid, "Reflections", ripples, 4);
            var rail = new List<(Vector2[], Color)>();
            for (float x = c.From(Near); x < c.To(Near); x += 1.4f)
            {
                rail.Add((Rect(x-.04f,0,x+.04f,.6f), Wine));
                rail.Add((Ellipse(new(x,.62f),.056f,.075f), Gold));
                rail.Add((Rect(x,.18f,x+1.4f,.21f), Wine));
                rail.Add((Rect(x,.45f,x+1.4f,.51f), Wine));
                rail.Add((Rect(x,.5f,x+1.4f,.514f), Rose));
            }
            c.Multi(Near, "BridgeRail", rail, -6);
        }

        static void Street(BackdropCanvas c, string stage, IReadOnlyList<CityOfEchoesProp> props)
        {
            // Alternate the trees through the gaps between the houses of each repeated block.
            float[] trees = stage switch
            {
                "act2.stretch1" => new[] { .9f, 9.96f, 14.62f, 23.84f, 29.1f, 37.87f, 43.16f },
                "act2.stretch2" => new[] { 1.35f, 8.96f, 15.79f, 22.86f, 29.7f, 36.74f, 44.6f },
                "act2.stretch3" => new[] { .68f, 11.21f, 16.48f, 25.92f, 31.3f, 40.8f, 47.4f },
                _ => new[] { .45f, 7.1f, 13.82f, 22.8f, 29.49f, 38.33f, 46.5f }
            };
            for (int i = 0; i < trees.Length; i++)
                SpringCherry.Plant(c, Near, trees[i], 0, .81f + c.H(1200+i)*.29f, i%2, i%3==1, -5);
            foreach (var prop in props)
            {
                bool house = prop.Kind == CityOfEchoesPropKind.EchoHouse || prop.Kind == CityOfEchoesPropKind.EchoHouseAlt ||
                    prop.Kind == CityOfEchoesPropKind.EchoHouseUnfinished;
                var t = CityOfEchoesProps.Place(c, prop, house ? 0 : 10);
                if (prop.Kind == CityOfEchoesPropKind.Sign)
                {
                    // Keep the sign above head level, clear of its neighbouring lantern.
                    t.localScale = new Vector3(.83f, 1.14f, 1);
                    t.localPosition = new Vector3(prop.X * .17f, 0);
                }
                if (!house) continue;
                const float scale = .75f;
                t.localScale = new Vector3(scale,scale,1);
                t.localPosition = new Vector3(prop.X * (1-scale),0);
            }
            c.Band(Near, "RosePlaster", c.From(Near), c.To(Near), 0, 3.3f, Rose.WithA(.27f), Rose.WithA(0), 8);
            c.Band(Near, "RoseLight", c.From(Near), c.To(Near), 0, 4.2f, Rose.WithA(.17f), Rose.WithA(0), 16);
            if (stage == "act2.stretch2") SpringCourts.Lanterns(c);
        }

        static void Ground(BackdropCanvas c, EchoPulseFx pulse, bool bridge)
        {
            float a = c.From(Floor), b = c.To(Floor);
            c.Band(Floor, "Foundation", a, b, -9f, 0f, Ink, Wine);
            var shapes = SceneryInk.Pavers(c, a, b, bridge ? 1.65f : .82f, Wine, Ink);
            shapes.Add((Rect(a,-.035f,b,0), Rose));
            c.Multi(Floor, "Pavers", shapes, 1);
            c.Band(Floor, "Footlights", a, b, -.88f, 0, Hex("#160c20"), Ink.WithA(.06f), 2);
            c.Band(Floor, "Underfoot", a, b, -9f, -.88f, Hex("#160c20"), Hex("#160c20"), 2);
            var tiles = new List<(Vector2[], Color)>();
            const float pitch = CityOfEchoesBackdrop.TilePitch;
            for (float x = a; x < b; x += pitch)
                tiles.Add((Rect(x,-.035f,x+pitch*.72f,-.017f), Paper));
            pulse.AddWave(c.Multi(Floor, "MemoryTiles", tiles, 3), .12f, .6f, 1.1f, .7f);
            var grass = new List<(Vector2[], Color)>();
            for (float x = c.From(Foreground); x < c.To(Foreground); x += 6.8f)
                grass.Add((Tufts(x, x+2.1f, -.81f, .23f, 41, .17f), Hex("#150b1a")));
            c.Multi(Foreground, "BankGrass", grass);
        }
    }
}
