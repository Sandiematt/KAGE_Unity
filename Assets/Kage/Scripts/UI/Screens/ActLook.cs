using UnityEngine;

namespace Kage
{
    /// <summary>One palette per campaign landscape. Chapters sharing it keep their sky when the road changes.</summary>
    public sealed class ActLook
    {
        public readonly Color SkyTop, SkyMid, SkyLow, Moon, Ground, PetalLight, PetalDeep;
        public readonly Color Accent, Edge, Banner, Light, Turn;

        ActLook(Color top, Color mid, Color low, Color moon, Color ground, Color petalLight, Color petalDeep,
            Color accent, Color edge, Color banner, Color light, Color turn)
        {
            (SkyTop, SkyMid, SkyLow, Moon, Ground) = (top, mid, low, moon, ground);
            (PetalLight, PetalDeep) = (petalLight, petalDeep);
            (Accent, Edge, Banner, Light, Turn) = (accent, edge, banner, light, turn);
        }

        public static readonly ActLook Night = new ActLook(
            Ui.Sky1, Ui.Sky2, Ui.Sky3, Ui.A(Ui.Deep, .55f), Ui.Ground, Color.clear, Color.clear,
            Ui.Acc, Ui.Hot, Ui.Gold, Ui.A(Ui.Hex("#f0483c"), .85f), Ui.A(Ui.Hex("#7c1a20"), .9f));

        // Reuse the paints of the existing landscape, which SakuraArt draws behind and inside the panel.
        public static readonly ActLook Sakura = new ActLook(
            SakuraArt.SkyTop, SakuraArt.SkyMid, SakuraArt.SkyLow, SakuraArt.Moon, SakuraArt.NearHill,
            Ui.Hex("#ffd9e3"), Ui.Hex("#ef8aa9"), SakuraArt.Lacquer, SakuraArt.LacquerEdge, Ui.Gold,
            Ui.A(Ui.Hex("#ff9dba"), .95f), Ui.A(Ui.Hex("#c84f78"), .9f));

        public static readonly ActLook Fortress = FortressLook();

        static ActLook FortressLook()
        {
            Color mid = Ui.Hex("#d9be72"), moon = Ui.Hex("#fff6d8"), light = Ui.Hex("#fff1c2"), deep = Ui.Hex("#e8c766");
            return new ActLook(Ui.Hex("#a8883a"), mid, Ui.Hex("#f4e6b0"), moon, Ui.Hex("#4a3a14"), light, deep,
                deep, light, light, Ui.A(moon, .95f), Ui.A(mid, .9f));
        }

        public static ActLook For(string chapter)
        {
            switch (chapter)
            {
                case "act2": return Sakura;
                case "interlude2":
                case "act3": return Fortress;
                default: return Night;
            }
        }
    }
}
