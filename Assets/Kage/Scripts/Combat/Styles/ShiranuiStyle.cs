namespace Kage
{
    /// <summary>
    /// Shiranui, the twinblade staff (docs/weapon-moves/shiranui.md). Spin flow: a blow that lands goes on into a quick one from the other end without a pause (<see cref="ShiranuiMoves"/>),
    /// and as long as the staff keeps turning it turns faster and wider (Fighter.Shiranui.cs). It runs down when he stops.
    /// </summary>
    public static class ShiranuiStyle
    {
        /// <summary>
        /// Metres on the shaft from the skeleton's guard point, which lies .243 before the middle: the front point, and behind it where the rear half begins to strike and the point of the
        /// rear blade. Both points are .80 from the middle.
        /// </summary>
        const float FrontTip = 0.557f, RearHand = 0.42f, RearTip = 1.043f;

        public static WeaponStyle Build() => new()
        {
            weaponId = "shiranui", name = "Spin Flow",
            summary = "The staff never stops: every blow that lands goes on into a quick one from the other end. Tap or hold Weapon to turn it faster and wider.",
            bladeLength = FrontTip, rearFrom = RearHand, rearTo = RearTip,
            tempoPerHit = 0.04f, tempoMax = 0.24f, tempoHoldFrames = 45, tempoCall = null, parryTempo = 3,
            spinFlow = true, spinWidth = 0.12f,
            look = new WeaponLook("#1fae94", "#c8ffd9", "#062a26"),      // the green of the flames, their pale heart, the dark of the blades
            buildMoves = spear => new ShiranuiMoves((SpearMoves)spear),
        };
    }
}
