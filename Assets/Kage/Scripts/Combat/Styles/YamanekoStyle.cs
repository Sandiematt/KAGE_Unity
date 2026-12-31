namespace Kage
{
    /// <summary>
    /// Yamaneko, the wildcat claws (docs/weapon-moves/yamaneko.md). It wins by chasing a launch: a rising rake that lands clean allows one strike in the air more than any other weapon
    /// has before he comes down. A guarded one, or one that armour holds, allows none, and then there is no jump out of it either.
    /// <para>
    /// The extra strike follows the first when that is over, or cuts it short once it has landed (<see cref="CancelWhen.AirStrike"/>), so rake, jump, Weapon, Weapon is the chase and the
    /// dive. The fighter counts it (Fighter.Style.Hooks.cs): it is used up once and gone as soon as he stands on the ground. Punch leads into Weapon in the air as with every weapon, so
    /// the most he can do in that jump is three strikes, one more than in any other (<see cref="YamanekoMoves.MostStrikes"/>).
    /// </para>
    /// </summary>
    public static class YamanekoStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "yamaneko", name = "Wildcat Leap", summary = "Air chase: the shortest reach and fastest hands; a clean rising rake buys an extra air strike before landing.",
            bladeLength = YamanekoMoves.BladeLength,
            moveMul = 1.08f, dashMul = 1.1f,
            look = new WeaponLook("#9a3cf0", "#efd8ff", "#180c24"),       // the violet light along the claws
            airStrikeAfter = new[] { YamanekoMoves.RiseId },
            cancels = new[]
            {
                Again(YamanekoMoves.ChaseId, Btn.P, 10), Again(YamanekoMoves.ChaseId, Btn.K, 10), Again(YamanekoMoves.ChaseId, Btn.S, 10),
                Again(YamanekoMoves.SwatId, Btn.K, 9),                 // Weapon out of the swat is every weapon's own link and costs nothing
                Again(YamanekoMoves.AirKickId, Btn.P, 12), Again(YamanekoMoves.AirKickId, Btn.S, 12),
                Again(YamanekoMoves.DiveId, Btn.P, 14), Again(YamanekoMoves.DiveId, Btn.K, 14),
            },
            buildMoves = twin => new YamanekoMoves((TwinMoves)twin),
        };

        /// <summary>The first strike in the air has landed: from frame <paramref name="from"/> the extra one may take over, whatever <paramref name="button"/> plays in the air.</summary>
        static StyleCancel Again(string moveId, Btn button, int from) => new() { moveId = moveId, button = button, from = from, when = CancelWhen.AirStrike };
    }
}
