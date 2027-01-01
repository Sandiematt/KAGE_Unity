namespace Kage
{
    /// <summary>
    /// Yamaneko, the wildcat claws (docs/weapon-moves/yamaneko.md). It wins by never letting go: every blow steps in, any button follows any blow that landed, a dash takes him out of it, and
    /// whoever is thrown up is followed into the air for up to three strikes (<see cref="YamanekoMoves.MostStrikes"/>), the last of which slams him down or hurls him at the wall.
    /// <para>
    /// The strikes in the air cut each other short once they have landed (<see cref="CancelWhen.Landed"/>); which one a button is, and how many are left, the move set knows. One that misses may
    /// still be followed by another (<see cref="WeaponStyle.airStrikeAfter"/>). The presses that wait for the leap out of a launcher are listed here so that they are not forgotten meanwhile.
    /// </para>
    /// </summary>
    public static class YamanekoStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "yamaneko", name = "Wildcat Leap", summary = "Relentless: every claw blow steps in, a dash cancels any that lands, and a launched foe is followed for up to three strikes in the air.",
            bladeLength = YamanekoMoves.BladeLength,
            moveMul = 1.12f, dashMul = 1.12f,
            look = new WeaponLook("#9a3cf0", "#efd8ff", "#180c24"),       // the violet light along the claws
            dashCancelOnHit = true,
            airStrikeAfter = new[] { YamanekoMoves.RiseId, YamanekoMoves.FrenzyId },
            pulls = new[] { new HookPull { moveId = "yamaneko.gut", window = -1, metres = 0.55f, frames = 9, stopAt = 0.78f } },
            cancels = Any((YamanekoMoves.RiseId, 12), (YamanekoMoves.FrenzyId, 28), (YamanekoMoves.ChaseId, 9), (YamanekoMoves.MaulId, 9), (YamanekoMoves.SwatId, 9), (YamanekoMoves.AirKickId, 10)),
            buildMoves = twin => new YamanekoMoves((TwinMoves)twin),
        };

        /// <summary>Out of each of these, once it has landed, any blow button from its frame on.</summary>
        static StyleCancel[] Any(params (string id, int from)[] moves)
        {
            var found = new StyleCancel[moves.Length * 3];
            for (int i = 0; i < moves.Length; i++)
                for (int k = 0; k < 3; k++)
                    found[i * 3 + k] = new StyleCancel { moveId = moves[i].id, from = moves[i].from, button = k == 0 ? Btn.S : k == 1 ? Btn.P : Btn.K };
            return found;
        }
    }
}
