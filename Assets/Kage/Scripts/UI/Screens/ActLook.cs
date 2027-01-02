using UnityEngine;

namespace Kage
{
    /// <summary>One palette per campaign landscape. Chapters sharing it keep their sky when the road changes.</summary>
    public sealed class ActLook
    {
        /// <summary>Dark ink for text standing on a light sky or bright yellow fill (WCAG >= 8:1 on Act III's sky).</summary>
        public static readonly Color SkyInk = Ui.Hex("#241b0a");

        /// <summary>Softer dark ink for secondary labels on a light yellow sky (WCAG >= 4.66:1 across sky and pale ridges).</summary>
        public static readonly Color SkyInkSoft = Ui.Hex("#4a3a14");

        public readonly Color SkyTop, SkyMid, SkyLow, Moon, Ground, GroundLight, PetalLight, PetalDeep;
        public readonly Color Accent, Edge, Banner, Light, Turn;

        ActLook(Color top, Color mid, Color low, Color moon, Color ground, Color groundLight, Color petalLight, Color petalDeep,
            Color accent, Color edge, Color banner, Color light, Color turn)
        {
            (SkyTop, SkyMid, SkyLow, Moon, Ground, GroundLight) = (top, mid, low, moon, ground, groundLight);
            (PetalLight, PetalDeep) = (petalLight, petalDeep);
            (Accent, Edge, Banner, Light, Turn) = (accent, edge, banner, light, turn);
        }

        public static readonly ActLook Night = new ActLook(
            Ui.Sky1, Ui.Sky2, Ui.Sky3, Ui.A(Ui.Deep, .55f), Ui.Ground, Ui.Ground, Color.clear, Color.clear,
            Ui.Acc, Ui.Hot, Ui.Gold, Ui.A(Ui.Hex("#f0483c"), .85f), Ui.A(Ui.Hex("#7c1a20"), .9f));

        // Reuse the paints of the existing landscape, which SakuraArt draws behind and inside the panel.
        public static readonly ActLook Sakura = new ActLook(
            SakuraArt.SkyTop, SakuraArt.SkyMid, SakuraArt.SkyLow, SakuraArt.Moon, SakuraArt.NearHill, SakuraArt.NearHill,
            Ui.Hex("#ffd9e3"), Ui.Hex("#ef8aa9"), SakuraArt.Lacquer, SakuraArt.LacquerEdge, Ui.Gold,
            Ui.A(Ui.Hex("#ff9dba"), .95f), Ui.A(Ui.Hex("#c84f78"), .9f));

        public static readonly ActLook Fortress = FortressLook();

        public static readonly ActLook HollowPoint = new ActLook(
            Ui.Hex("#ac90db"), Ui.Hex("#d4bfed"), Ui.Hex("#eadcf9"), Ui.Hex("#fff9ff"), Ui.Hex("#372555"), Ui.Hex("#9e80c9"),
            Ui.Hex("#faf2ff"), Ui.Hex("#9d73c7"), Ui.Hex("#d4adff"), Ui.Hex("#ead6ff"), Ui.Hex("#f3deff"),
            Ui.Hex("#f1deff"), Ui.Hex("#9463cf"));

        static ActLook FortressLook()
        {
            Color mid = Ui.Hex("#ebd488"), sun = Ui.Hex("#fffbea"), light = Ui.Hex("#fff1c2"), deep = Ui.Hex("#e8c766");
            return new ActLook(Ui.Hex("#d2ae4f"), mid, Ui.Hex("#f6eab8"), sun, Ui.Hex("#4a3a14"), Ui.Hex("#dcc27a"), light, deep,
                deep, light, light, Ui.A(sun, .95f), Ui.A(mid, .9f));
        }

        public static ActLook For(string chapter)
        {
            switch (chapter)
            {
                case "act2": return Sakura;
                case "act4":
                case "witness": return HollowPoint;
                case "interlude2":
                case "act3": return Fortress;
                default: return Night;
            }
        }
    }
}
