namespace Kage
{
    /// <summary>
    /// Kurokiba, the bearded masakari (docs/weapon-moves/kurokiba.md): it comes and gets you. The inside of the beard, on its way home, drags whoever the head met to arm's length, where the
    /// next blow is sure to land (<see cref="KurokibaMoves.hook"/>), and Weapon out of it is the slowest and hardest of them, the Execution. Who is too heavy or too armoured to come brings Kage to him,
    /// and nothing stops him on the way. Few blows, each of them committed: a shallow cut is not in this weapon.
    /// </summary>
    public static class KurokibaStyle
    {
        public static WeaponStyle Build()
        {
            var style = Rules();
            style.buildMoves = cleaver =>
            {
                var moves = new KurokibaMoves((CleaverMoves)cleaver);
                // whom the hook has: Weapon is the Execution, unless a direction asks for another
                style.cancels = new[]
                {
                    new StyleCancel { moveId = KurokibaMoves.HookId, button = Btn.S, from = KurokibaMoves.HookOpens, when = CancelWhen.LandedStraight, into = moves.cleave },
                    After(KurokibaMoves.HookId, Btn.P, KurokibaMoves.HookOpens), After(KurokibaMoves.HookId, Btn.S, KurokibaMoves.HookOpens),
                    After(KurokibaMoves.HookId, Btn.K, KurokibaMoves.HookOpens), After(KurokibaMoves.HookId, Btn.X, KurokibaMoves.HookOpens),
                };
                return moves;
            };
            return style;
        }

        static WeaponStyle Rules() => new()
        {
            weaponId = "kurokiba", name = "Bearded Hook", summary = "Slow and sure of it: the hook chops, bites, and drags a foe in under the Execution. One too heavy to drag pulls you in, and nothing stops you on the way.",
            grip = GripPose.HeavyTwoHand, bladeLength = KurokibaMoves.BladeLength,
            moveMul = 0.84f, dashMul = 0.86f, footwork = Footwork.Earth, heavyStep = true,
            postureMul = 1.3f, guardCrushChip = 0.15f,
            parryPosture = 1.2f, parryStagger = 8, parryPush = 0.8f,
            levelSpeed = 0.2f, committed = true,
            look = new WeaponLook("#e8602a", "#ffe6bd", "#1f1a20"),
            pulls = new[]
            {
                new HookPull
                {
                    moveId = KurokibaMoves.HookId, window = KurokibaMoves.HookWindow, metres = KurokibaMoves.PullMetres, frames = KurokibaMoves.PullFrames, stopAt = KurokibaMoves.PullStop,
                },
            },
            // the two that come straight down may be held up there
            holds = new[]
            {
                new HoldBlow { moveId = KurokibaMoves.HewId, at = 15, most = 34, stop = 3, damage = 1.5f, posture = 1.7f },
                new HoldBlow { moveId = KurokibaMoves.CleaveId, at = 14, most = 20, stop = 3, damage = 1.35f, posture = 1.5f },
            },
        };

        /// <summary>Only out of a blow that landed: what the button plays with the direction held, at once.</summary>
        static StyleCancel After(string move, Btn button, int from) => new() { moveId = move, button = button, from = from, when = CancelWhen.Landed };
    }
}
