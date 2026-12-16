using System.Collections.Generic;
using UnityEngine;
using static Kage.Silhouettes;
using static Kage.BackdropLayer;
using static Kage.KMath;

namespace Kage
{
    // Landmarks live in the middle distance so they stay in shot during close fights.
    static class SpringCourts
    {
        static readonly Color Wood = Hex("#762344"), Shade = Hex("#4b1935"), Silk = Hex("#c62b56"),
            Coral = Hex("#ff6881"), Brass = Hex("#ed976d"), Ivory = Hex("#ffdfb1");

        public static void Paint(BackdropCanvas c, string stage, EchoPulseFx pulse)
        {
            switch (stage)
            {
                case "act2.sub1":
                    CourierStation(c, pulse);
                    SpringCherry.Plant(c, Near, 3.78f, 0, 1.02f, 1, false, 0);
                    SpringCherry.Plant(c, Near, -4.18f, 0, 1.1f, 0, true, 0);
                    break;
                case "act2.sub2":
                    DrillYard(c);
                    Lanterns(c);
                    break;
                case "act2.sub3":
                    TwinMasks(c);
                    break;
                case "act2.sub4":
                    RecordHall(c, pulse);
                    SpringCherry.Plant(c, Near, 4.78f, 0, 1.17f, 0, false, 0);
                    break;
            }
            for (int i = -2; i <= 2; i++)
                if (i != 0) CityOfEchoesProps.Place(c, CityOfEchoesProp.LanternPost(i * 5.75f));
        }

        static void Cord(List<(Vector2[], Color)> art, float start, float width, float y, float sag,
            int count, System.Action<float,float,int> hang)
        {
            Vector2 At(float t) => new(start + t * width, y - sag * 4*t*(1-t));
            for (int i = 0; i < count*2; i++)
                art.Add((Line(At(i/(count*2f)), At((i+1)/(count*2f)), .014f), Shade));
            for (int i = 0; i < count; i++)
            {
                var p = At((i+.5f)/count);
                hang(p.x, p.y, i);
            }
        }

        public static void Lanterns(BackdropCanvas c)
        {
            var art = new List<(Vector2[], Color)>();
            for (float a = -15; a < c.To(Mid); a += 6)
            {
                art.Add((Rect(a-.035f,0,a+.035f,3.64f), Wood));
                Cord(art, a, 6f, 3.58f, .64f, 8, (x,y,i) =>
                {
                    float h = y - (i%2==0 ? .21f : .34f);
                    art.Add((Rect(x-.008f,h,x+.008f,y), Shade));
                    art.Add((Ellipse(new(x,h), .111f,.153f), Silk));
                    art.Add((Ellipse(new(x,h), .082f,.147f), i%2==0 ? Coral : Ivory));
                    for (int j=-2; j<=2; j++)
                        art.Add((Rect(x-.094f,h+j*.043f,x+.094f,h+j*.043f+.009f), Wood.WithA(.56f)));
                    foreach (float dy in new[] { -.16f,.132f })
                        art.Add((Rect(x-.067f,h+dy,x+.067f,h+dy+.029f), Shade));
                    art.Add((Rect(x-.012f,h-.23f,x+.012f,h-.16f), Silk));
                });
            }
            c.Multi(Mid, "FestivalLanterns", art, 10);
        }

        static void CourierStation(BackdropCanvas c, EchoPulseFx pulse)
        {
            var frame = new List<(Vector2[], Color)>();
            var glass = new List<(Vector2[], Color)>();
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side*2.95f;
                frame.Add((Rect(x-.078f,0,x+.078f,3.42f), Wood));
                frame.Add((Rect(x-.12f,3.16f,x+.12f,3.37f), Brass));
                SpringBackdrop.Eaves(frame,x,3.39f,.47f,.31f,Shade);
            }
            // One empty cord at the bottom of the arc, for the courier's own memory.
            Cord(frame,-2.95f,5.9f,3.34f,.39f,13,(x,y,i) =>
            {
                float h = y - (i%2==0 ? .41f : .22f);
                frame.Add((Rect(x-.007f,h,x+.007f,y), Wood));
                frame.Add((Rect(x-.044f,h-.065f,x+.044f,h), Brass));
                if (i==6) return;
                frame.Add((Rect(x-.032f,h-.13f,x+.032f,h-.05f),Shade));
                frame.Add((Rect(x-.019f,h-.13f,x+.019f,h-.065f),Ivory));
                h -= .19f;
                frame.Add((Rect(x-.069f,h-.112f,x+.069f,h+.099f),Shade));
                frame.Add((Rect(x-.055f,h-.09f,x+.055f,h+.084f),i%3==0 ? Silk : Coral));
                glass.Add((Rect(x-.046f,h-.078f,x+.046f,h+.011f), Ivory));
                frame.Add((Rect(x-.044f,h+.02f,x-.024f,h+.069f), Color.white));
                frame.Add((Rect(x-.076f,h+.068f,x+.076f,h+.092f),Brass));
                frame.Add((Rect(x-.076f,h-.115f,x+.076f,h-.092f),Brass));
            });
            c.Multi(Mid,"CourierVials",frame,8);
            pulse.AddWave(c.Multi(Mid,"StoredLight",glass,9),.42f,1f,1.6f,1f);
        }

        static void DrillYard(BackdropCanvas c)
        {
            var art = new List<(Vector2[], Color)>();
            for (int i = -4; i <= 4; i++)
            {
                if (i == 0) continue;
                float x = Mathf.Sign(i) * (1.04f + Mathf.Abs(i)*1.22f);
                bool flag = i%2==0;
                float h = flag ? 2.68f : 1.72f;
                art.Add((Rect(x-.036f,0,x+.036f,h), Shade));
                if (flag)
                {
                    art.Add((Rect(x-.41f,h-.05f,x+.41f,h), Brass));
                    art.Add((new Vector2[] { new(x-.33f,h-.05f), new(x+.33f,h-.05f),
                        new(x+.33f,h-1.5f),new(x,h-1.26f),new(x-.33f,h-1.5f) },Silk));
                    for (int j = -1; j<=1; j+=2)
                        art.Add((Rect(x+j*.28f,h-1.4f,x+j*.28f+.014f,h-.1f),Brass));
                    art.Add((Ellipse(new(x,h-.53f),.197f,.197f,28),Ivory));
                    art.Add((Ellipse(new(x+.065f,h-.49f),.164f,.164f,28),Silk));
                    continue;
                }
                for (int j = 0; j < 6; j++)
                {
                    float r = .43f - .075f*j;
                    Color col = j==5 ? Silk : j%2==0 ? Wood : Brass;
                    art.Add((Ellipse(new(x,h),r,r,40),col));
                }
                art.Add((Line(new(x-.18f,h-.17f),new(x+.22f,h+.28f),.022f), Shade));
            }
            c.Multi(Mid,"PracticeTargets",art,7);
        }

        static void TwinMasks(BackdropCanvas c)
        {
            foreach (int side in new[] { -1,1 })
            {
                var art = new List<(Vector2[], Color)>();
                Vector2 P(float u, float v) => new(side*(2.45f+u), 2.12f+v);
                art.Add((Rect(side*2.45f-.07f,0,side*2.45f+.07f,2.96f), Shade));
                SpringBackdrop.Eaves(art,side*2.45f,2.91f,1.03f,.44f,Wood);
                for (int j = -1; j <= 1; j+=2)
                {
                    art.Add((Line(P(j*.59f,.83f),P(j*.41f,.02f),.027f),Brass));
                    art.Add((Line(P(j*.46f,.12f),P(j*.63f,-.71f),.054f),Silk));
                    art.Add((Line(P(j*.46f,.12f),P(j*.54f,-.57f),.024f),Brass));
                }
                Color face = side<0 ? Ivory : Shade, mark = side<0 ? Shade : Ivory;
                art.Add((new[] { P(-.46f,.3f), P(-.32f,.52f),P(0,.61f),P(.32f,.52f), P(.46f,.3f),
                    P(.41f,-.13f),P(.22f,-.45f),P(0,-.56f),P(-.22f,-.45f),P(-.41f,-.13f) },face));
                for (int j = -1; j<=1; j+=2)
                {
                    art.Add((new[] { P(j*.06f,.04f),P(j*.17f,.13f),P(j*.36f,.18f),P(j*.26f,.04f),P(j*.16f,.005f) },mark));
                    art.Add((new[] { P(j*.38f,.01f),P(j*.28f,-.08f),P(j*.15f,-.13f),P(j*.29f,-.13f) },Silk));
                    art.Add((Line(P(j*.1f,.21f),P(j*.29f,.32f),.028f),mark));
                }
                art.Add((new[] { P(-.17f,-.25f),P(0,-.295f),P(.17f,-.25f),P(0,-.38f) },Coral));
                art.Add((new[] { P(0,.48f),P(.071f,.35f),P(0,.19f),P(-.071f,.35f) },Silk));
                c.Multi(Mid,side<0 ? "BorrowedFace" : "HollowFace",art,9);
            }
        }

        static void RecordHall(BackdropCanvas c, EchoPulseFx pulse)
        {
            var art = new List<(Vector2[], Color)>();
            var entries = new List<(Vector2[], Color)>();
            foreach (int side in new[] { -1,1 })
            {
                float x = side*3.58f;
                art.Add((Rect(x-1.24f,0,x+1.24f,2.6f),Shade));
                for (int row=0; row<6; row++)
                {
                    float y = row*.42f;
                    for (int j=0; j<8; j++)
                    {
                        float a = x-1.16f+j*.294f;
                        art.Add((Rect(a,y+.02f,a+.28f,y+.4f),Wood));
                        art.Add((Rect(a+.055f,y+.18f,a+.225f,y+.24f),Brass));
                        if ((j+3*row)%7==0) entries.Add((Rect(a+.055f,y+.18f,a+.225f,y+.24f),Ivory));
                    }
                }
                SpringBackdrop.Eaves(art,x,2.53f,1.77f,.66f,Shade);
            }
            art.Add((Rect(-3,3.21f,3,3.31f),Shade));
            for (int i=-3; i<=3; i++)
            {
                float x = i*.56f;
                float end = i==0 ? 1.94f : 2.17f+c.H(1600+i)*.55f;
                art.Add((Rect(x-.167f,end,x+.167f,3.21f),Color.Lerp(Ivory,Coral,.29f)));
                art.Add((Rect(x-.2f,end-.041f,x+.2f,end+.026f),Brass));
                for (int j=0; j<2; j++)
                    for (float y=3.12f; y>end+.21f; y-=.076f)
                    {
                        float a = x-.12f+j*.13f;
                        art.Add((Rect(a,y,a+.035f+.078f*c.H((int)(y*700)+i+j),y+.019f),Wood));
                    }
                entries.Add((Rect(x+.026f,end+.066f,x+.121f,end+.161f),Silk));
            }
            c.Multi(Mid,"LedgerArchive",art,8);
            pulse.AddWave(c.Multi(Mid,"LedgerSeals",entries,9),.32f,1f,1.22f,1.7f);
        }
    }
}
