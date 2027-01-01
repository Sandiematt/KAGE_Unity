namespace Kage
{
    /// <summary>
    /// Kannuki, the gatebolt tonfa (docs/weapon-moves/kannuki.md). Gate Lock: any guard, any parry, a blow caught on the Cross Guard or the three blows of the baton string landed in a row prime it for
    /// <see cref="GateFrames"/>. The next Kick or Special on the ground is then the Opened Gate, an armoured kick that no guard holds: at once from the stance, and out of any blow that has landed.
    /// </summary>
    public static class KannukiStyle
    {
        /// <summary>Long enough to come out of a guard, land a blow and still kick; too short to save it for later.</summary>
        public const int GateFrames = 80;

        public static WeaponStyle Build() => new()
        {
            weaponId = "kannuki", name = "Gate Guard",
            summary = "Close iron work that never stops: a guard, a parry or the whole baton string locks the gate, and the next Kick or Special breaks it open.",
            bladeLength = 0.36f,
            look = new WeaponLook("#00989c", "#ffe2b8", "#1c0f0a"),       // the teal of the wrap, copper light, iron
            parryPush = 0.55f,                                          // whoever is parried stays in reach of short bars
            dashCancelOnHit = true,
            lastMomentFrames = GateFrames, anyBlockOpens = true,
            openingString = new[] { KannukiMoves.JabId, KannukiMoves.ElbowId, KannukiMoves.SwingId },
            cancels = Openings(),
            buildMoves = twin => new KannukiMoves((TwinMoves)twin),
        };

        /// <summary>The blows the kick may come out of, and the frame each goes on from (its own <see cref="MoveDef.cancelFrom"/>). Its link on Kick waits while the lock is primed.</summary>
        static readonly (string id, int from)[] Blows =
        {
            (KannukiMoves.JabId, 8), (KannukiMoves.ElbowId, 9), (KannukiMoves.SwingId, 13), ("kannuki.step", 12), ("kannuki.answer", 15), ("kannuki.low", 12), ("kannuki.lift", 13),
            ("kannuki.check", 8), ("kannuki.hook", 9), ("kannuki.duck", 8), ("kannuki.drive", 12), ("kannuki.pound", 12), ("kannuki.snap", 9), ("kannuki.turn", 10), ("kannuki.shove", 12),
            ("kannuki.knee", 12), ("kannuki.sweep", 11), ("kannuki.breaker", 23),
        };

        static StyleCancel[] Openings()
        {
            var all = new StyleCancel[Blows.Length * 2];
            for (int i = 0; i < Blows.Length; i++)
            {
                var c = new StyleCancel { moveId = Blows[i].id, button = Btn.K, from = Blows[i].from, when = CancelWhen.LastMomentBlock, into = KannukiMoves.OpenedGate };
                all[2 * i] = c;
                c.button = Btn.X;
                all[2 * i + 1] = c;
            }
            return all;
        }
    }
}
