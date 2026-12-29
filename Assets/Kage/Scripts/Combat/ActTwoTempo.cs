namespace Kage
{
    /// <summary>
    /// What keeps Act II's sub-bosses on Kage (the owner, 2026-12-29: "they rarely fight at all"): their styles ask it how long it has been since the last blow, and have rules that
    /// strike when it has been too long. Measured against a fighting Kage they left holes of up to 3.8 s. One for each fighter, made when its style first asks.
    /// </summary>
    sealed class ActTwoTempo : ILateTick
    {
        readonly Fighter _f;
        int _last;

        ActTwoTempo(Fighter f)
        {
            _f = f;
            _last = f.ctx.Clock.Frame;
            f.ctx.LateTicks.Add(this);
        }

        public void LateTick()
        {
            // a string of his own counts to its end, and nothing is owed to a Kage who lies there
            if (_f != null && (_f.InAttackMove || _f.opponent != null && !Stands(_f.opponent))) _last = _f.ctx.Clock.Frame;
        }

        static bool Stands(Fighter kage) => !kage.IsDown && kage.state is not (FState.Launched or FState.Thrown or FState.KO);

        /// <summary>
        /// He has struck at nothing for <paramref name="frames"/> frames (longer on Easy, <see cref="StyleView.Edge"/>), Kage stands there and has no blow on its way. A Kage who reels
        /// is left to the strings, which wait for him.
        /// </summary>
        internal static bool Late(ref ActTwoTempo tempo, StyleView v, int frames)
        {
            if (v.Self.ctx == null) return false;
            tempo ??= new ActTwoTempo(v.Self);
            if (!Open(v)) return false;
            return v.Self.ctx.Clock.Frame - tempo._last >= frames / UnityEngine.Mathf.Max(.5f, v.Edge);
        }

        /// <summary>Kage stands on his feet, does not reel, and no blow of his is on its way.</summary>
        internal static bool Open(StyleView v) => v.Kage.Grounded && Stands(v.Kage) && v.Kage.state != FState.Hitstun && !v.Kage.InAttackMove;

        /// <summary>Kage's last blow has been stopped by the guard and he is still getting over it: it is his turn no more.</summary>
        internal static bool Guarded(StyleView v) => v.Kage.Grounded && v.Kage.IsAttacking && v.Kage.move.hits.Count > 0 && v.Kage.MoveConnected && !v.Kage.moveHit &&
            v.Kage.moveFrame > Fighter.LastActiveFrame(v.Kage.move) + 2 && v.Kage.TicksUntil(v.Kage.move.total) >= 6;

        /// <summary>He crowds and keeps swinging: two blows or more within a second and a half, and none of them on its way now.</summary>
        internal static bool Crowds(StyleView v) => Open(v) && v.Reader.AttacksWithin(90) >= 2;
    }
}
