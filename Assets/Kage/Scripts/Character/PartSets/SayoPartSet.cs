using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>The JS operative vest's lacquer strips and message slips, and the hood pinned over the kasumi veil.</summary>
    public sealed class SayoPartSet : IPartSet
    {
        public string Id => Sayo.Id;

        public RigDef Build(CharacterDef c)
        {
            var hood = Paint("08070B", "121118", "26232F");
            var gauze = Paint("16141D", "2A2734", "4B4560");
            var lacquer = Paint("100F15", "27232C", "514C58");
            var a = new SubBossDrawing("SAYO", 0.82f, SayoPalette.Mist, SayoPalette.Silver, gauze, lacquer);
            a.Figure();
            a.Face(SayoPalette.Silver, 845, 172, 45, HollowAnimeBody.Profile.Gaunt);
            a.Piece("PinnedHood", B.Head, Slot.HeadTop,
                Curve(797,155,805,126,832,111,870,111,898,134,907,173,892,215,856,227,835,202,859,175,847,147), hood,
                Stroke(SayoPalette.Silver, 3, 800,153,835,137,886,153),
                Stroke(SayoPalette.Mist, 4, 866,119,883,137,901,158));
            a.Piece("KasumiVeil", B.Head, Slot.HeadTop + 1,
                Curve(796,179,815,175,844,182,880,169,882,199,861,217,822,209,802,198), gauze,
                Stroke(SayoPalette.Mist, 3, 805,189,827,195,860,187));
            a.Piece("OperativeVest", B.Chest, Slot.Torso,
                Curve(822,245,843,215,882,217,925,248,936,285,916,386,901,415,822,409,810,307), lacquer,
                Stroke(lacquer.lit, 4, 817,282,869,302,929,284),
                Stroke(lacquer.lit, 4, 820,313,871,333,923,314),
                Stroke(lacquer.lit, 4, 823,347,870,365,918,346),
                Stroke(SayoPalette.Hood, 14, 907,235,870,315,832,391),
                Mark(SayoPalette.Silver, Curve(883,265,893,269,884,284,876,279)),
                Mark(SayoPalette.Silver, Curve(868,301,878,305,870,321,862,316)),
                Mark(SayoPalette.Silver, Curve(852,339,862,343,855,360,846,354)));
            a.Piece("WrappedCollar", B.Chest, Slot.Torso + 1,
                Curve(829,214,854,220,890,207,902,234,880,255,841,245), gauze,
                Stroke(gauze.lit, 3, 837,231,860,243,892,224));
            a.Piece("QuietSaya", B.Hips, Slot.Pelvis + 1,
                Curve(825,389,840,388,956,482,954,491,940,487,822,404), lacquer,
                Stroke(SayoPalette.Mist, 3, 832,393,838,398,841,402));
            a.Piece("Obi", B.Hips, Slot.Belt,
                Curve(820,386,865,399,916,385,919,405,875,424,820,412), gauze,
                Stroke(SayoPalette.Mist, 3, 825,405,864,418,914,398));
            return a.rig;
        }
    }
}
