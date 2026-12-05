using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>A tapered indigo operative's coat, sculpted hood and silver-edged veil with flowing split tails.</summary>
    public sealed class SayoPartSet : IPartSet
    {
        public string Id => Sayo.Id;

        public RigDef Build(CharacterDef c)
        {
            var hood = Paint("0D111D", "202938", "404E62");
            var gauze = Paint("292339", "514663", "8C7F9C");
            var lacquer = Paint("151B2D", "303E59", "60738D");
            var a = new SubBossDrawing("SAYO", 0.82f, SayoPalette.Mist, SayoPalette.Silver, gauze, lacquer);
            a.Figure();
            a.Drape("OperativeBackCoat", B.Chest, Slot.Pelvis - 1, 913,250, SoftPresets.Cape,
                Path(887,230).QuadTo(927,218,945,276).CubicTo(933,381,968,467,989,590)
                    .QuadTo(963,583,933,551).QuadTo(921,520,912,489).QuadTo(919,559,925,601)
                    .CubicTo(861,570,886,414,872,303).QuadTo(866,263,887,230).Bind(), lacquer,
                Mark(gauze.mid,Path(925,355).QuadTo(921,476,973,575).QuadTo(937,542,915,458).Bind()),
                Stroke(lacquer.lit,4,934,299,918,439,964,553));
            a.Drape("SplitCoatFront", B.Hips, Slot.FrontPlates, 865,412, SoftPresets.Tails,
                Path(819,397).QuadTo(864,418,916,395).CubicTo(906,465,933,534,950,594)
                    .QuadTo(920,580,895,550).LineTo(872,480).QuadTo(863,555,811,618)
                    .QuadTo(827,542,815,484).QuadTo(808,438,819,397).Bind(), lacquer,
                Stroke(SayoPalette.Silver,2,824,589,854,535,866,451),
                Stroke(lacquer.lit,4,900,433,900,507,934,570));
            a.Piece("TaperedSleeve", B.ArmNU, Slot.NearArm + 1,
                Path(892,248).QuadTo(916,235,934,259).QuadTo(939,296,946,328)
                    .QuadTo(931,345,914,342).QuadTo(888,307,884,278).QuadTo(883,257,892,248).Bind(), lacquer,
                Stroke(lacquer.lit,4,916,259,918,290,935,322));
            a.Face(SayoPalette.Silver, 845, 172, 45, HollowAnimeBody.Profile.Gaunt);
            a.Piece("PinnedHood", B.Head, Slot.HeadTop,
                Path(790,159).CubicTo(794,128,820,105,853,107).QuadTo(885,110,910,136)
                    .CubicTo(911,169,913,206,935,239).QuadTo(901,235,880,213)
                    .QuadTo(878,224,880,235).QuadTo(865,224,861,204).QuadTo(886,180,863,151)
                    .QuadTo(834,137,790,159).Bind(), lacquer,
                Stroke(SayoPalette.Silver, 3, 800,153,835,137,886,153),
                Mark(hood.mid,Path(892,146).QuadTo(909,169,908,199).QuadTo(904,179,888,166).Bind()),
                Stroke(lacquer.lit, 3, 890,180,899,208,922,228));
            a.Piece("KasumiVeil", B.Head, Slot.HeadTop + 1,
                Path(796,179).QuadTo(817,173,839,180).QuadTo(859,182,880,169)
                    .QuadTo(876,202,865,227).QuadTo(851,217,825,211).QuadTo(801,204,796,179).Bind(), gauze,
                Stroke(SayoPalette.Mist, 3, 805,189,827,195,860,187));
            a.Piece("OperativeCoat", B.Chest, Slot.Torso,
                Path(833,225).QuadTo(870,205,911,234).QuadTo(928,254,925,287)
                    .QuadTo(902,350,915,409).QuadTo(864,432,816,408)
                    .QuadTo(829,364,809,304).QuadTo(804,252,833,225).Bind(), lacquer,
                Mark(hood.mid,Path(841,225).QuadTo(854,258,880,274).QuadTo(851,326,824,397)
                    .LineTo(816,378).QuadTo(841,313,862,279).QuadTo(835,254,829,236).Bind()),
                Stroke(SayoPalette.Silver,3,892,231,882,279,835,382),
                Mark(lacquer.shade,Path(908,275).QuadTo(878,326,895,385).QuadTo(863,345,874,313).Bind()));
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
