namespace Kage
{
    /// <summary>
    /// Kurokiba, the bearded masakari (docs/weapon-moves/kurokiba.md): it wins by breaking a retreat. The inside of the beard, on its way home, pulls a foe that backs away one short step into
    /// Punch range (<see cref="KurokibaMoves.hook"/>). The outer edge only chops, and a hook that catches nobody is slow to come back.
    /// </summary>
    public static class KurokibaStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "kurokiba", name = "Bearded Hook", summary = "Break a retreat: the outer edge chops, while the inside beard pulls a backing foe into punch range.",
            grip = GripPose.HeavyTwoHand, bladeLength = KurokibaMoves.BladeLength,
            moveMul = 0.92f, dashMul = 0.92f, footwork = Footwork.Earth, heavyStep = true,
            postureMul = 1.15f,
            look = new WeaponLook("#e8602a", "#ffe6bd", "#1f1a20"),
            pulls = new[]
            {
                new HookPull
                {
                    moveId = KurokibaMoves.HookId, window = KurokibaMoves.HookWindow, metres = KurokibaMoves.PullMetres, frames = KurokibaMoves.PullFrames, stopAt = KurokibaMoves.PullStop,
                    retreatingOnly = true,
                },
            },
            cancels = new[] { After(Btn.P), After(Btn.S), After(Btn.K) },
            buildMoves = cleaver => new KurokibaMoves((CleaverMoves)cleaver),
        };

        /// <summary>Only a hook that landed: what the button plays, at once.</summary>
        static StyleCancel After(Btn button) => new() { moveId = KurokibaMoves.HookId, button = button, from = KurokibaMoves.HookOpens, when = CancelWhen.Landed };
    }
}
