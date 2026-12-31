namespace Kage
{
    /// <summary>
    /// Shiranui, the twinblade staff (docs/weapon-moves/shiranui.md). It wins by reversing the spin: once its front cut has landed, Weapon turns the staff at once and the other end
    /// strikes (<see cref="ShiranuiMoves.Quick"/>). A cut that was guarded or missed has only its link, the slow reverse, and that one can be punished on block. So he may stop
    /// after the first hit and keep his distance, or commit.
    /// </summary>
    public static class ShiranuiStyle
    {
        /// <summary>The last frame of the cut's hit window: every cut that lands can be reversed, and the blow is seen before it is.</summary>
        public const int ReverseFrom = 13;

        /// <summary>
        /// Metres on the shaft from the skeleton's guard point, which lies .243 before the middle: the front point, and behind it the lily and the point of the rear blade.
        /// Both points are .80 from the middle.
        /// </summary>
        const float FrontTip = 0.557f, RearLily = 0.63f, RearTip = 1.043f;

        public static WeaponStyle Build() => new()
        {
            weaponId = "shiranui", name = "Reverse Spin", summary = "Both ends live: a landed front cut opens a quicker reverse strike, or stop short to keep your distance.",
            bladeLength = FrontTip, rearFrom = RearLily, rearTo = RearTip,
            look = new WeaponLook("#1fae94", "#c8ffd9", "#062a26"),      // the green of the flames, their pale heart, the dark of the blades
            cancels = new[]
            {
                new StyleCancel { moveId = ShiranuiMoves.CutId, button = Btn.S, from = ReverseFrom, when = CancelWhen.Landed, into = ShiranuiMoves.Quick },
            },
            buildMoves = spear => new ShiranuiMoves((SpearMoves)spear),
        };
    }
}
