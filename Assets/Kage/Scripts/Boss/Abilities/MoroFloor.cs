using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The deck Moro has charged (docs/act3-sprite-moves/moro.md, "The charged floor"), and what it does to him when he strikes it. Each stretch is a <see cref="Hazard"/> as any other of the game: it warns for
    /// as long as its telegraph, lies live for as long as its strike, and bites whoever stands in it.
    /// <list type="bullet">
    /// <item><b>There is always a way.</b> Two stretches at most, never nearer than <see cref="Edge"/> to an end of the arena, <see cref="Gap"/> between two of them, and never two of them between him
    /// and Kage: the older one goes out.</item>
    /// <item><b>It bites</b> low and lightly, and again every <see cref="Again"/> frames for whoever stays. A roll goes through it, a jump over it, a low guard stops it.</item>
    /// <item><b>It is his weakness.</b> He stands on porcelain, so it does nothing to his feet. But a line of his that comes down on it brings the current home (<see cref="Ground"/>).</item>
    /// </list>
    /// One for each fighter, made when it is first asked for.
    /// </summary>
    sealed class MoroFloor : ILateTick
    {
        /// <summary>Frames of the fight: from the line going home to the first bite, how long it lies live, how long whoever stays in it has between two bites, and what the current costs him before he can
        /// charge the deck again.</summary>
        internal const int Warns = 36, Live = 180, Again = 45, Dead = 360;
        /// <summary>The last of its live frames, in which it stutters.</summary>
        internal const int Dies = 30;
        /// <summary>Metres: how near a stretch comes to the end of the arena, and the ground left free between two of them.</summary>
        internal const float Edge = 1.4f, Gap = 1.0f;
        const float High = 0.2f;
        /// <summary>Frames the current holds him, and how much more he takes meanwhile.</summary>
        const int Holds = 120;
        const float Bare = 0.25f;

        sealed class Stretch { public Hazard hazard; public MoveDef of; public bool laid; }

        readonly Fighter _f;
        readonly List<Stretch> _all = new();
        int _deadUntil, _bareUntil, _phase;

        MoroFloor(Fighter f)
        {
            _f = f;
            f.ctx.LateTicks.Add(this);
        }

        /// <summary>His, or null outside a fight.</summary>
        internal static MoroFloor Of(Fighter f)
        {
            if (f?.ctx == null) return null;
            foreach (var t in f.ctx.LateTicks) if (t is MoroFloor m && m._f == f) return m;
            return new MoroFloor(f);
        }

        int Now => _f.ctx.Clock.Frame;

        /// <summary>He may charge the deck: not while a stretch lies there, and not for a while after the current has gone home.</summary>
        internal static bool MayLay(Fighter f) => Of(f) is { } floor && floor.Now >= floor._deadUntil && floor._all.Count == 0;

        /// <summary>A live stretch lies between him and Kage, and a line of his would come down across it.</summary>
        internal bool Between(Fighter kage)
        {
            if (kage == null) return false;
            float far = (kage.Pos.x - _f.Pos.x) * _f.facing;
            foreach (var s in _all)
                if (s.hazard != null && s.hazard.Struck && s.hazard.Alive && Ahead(s.hazard) is { } at && at.from > 0.4f && at.to < far + 0.2f) return true;
            return false;
        }

        (float from, float to) Ahead(Hazard h)
        {
            float middle = (h.Centre.x - _f.Pos.x) * _f.facing, half = h.Def.size.x * 0.5f;
            return (middle - half, middle + half);
        }

        // ---------------------------------------------------------------- laying it
        /// <summary>
        /// Marks a stretch, metres ahead of him. It goes live <see cref="Warns"/> frames after his move's frame <paramref name="home"/>, and not at all if he is knocked out of the move before that frame.
        /// Pushed back from the end of the arena if it has to be.
        /// </summary>
        internal void Mark(float near, float far, int home)
        {
            float half = (far - near) * 0.5f, x = _f.Pos.x + _f.facing * (near + far) * 0.5f;
            float low = _f.StageLeft + Edge + half, high = _f.StageRight - Edge - half;
            if (low > high) return;
            x = Mathf.Clamp(x, low, high);
            foreach (var s in _all)
                if (s.hazard != null && s.hazard.Alive && Mathf.Abs(s.hazard.Centre.x - x) < half + s.hazard.Def.size.x * 0.5f + Gap - 0.01f && s.of == _f.move) return;     // no room beside the one just laid
            // Kage is beyond it already, and one lies on the way to him: that would shut the road
            if (_f.opponent != null && _f.move != null)
                for (int i = _all.Count - 1; i >= 0; i--)
                {
                    var s = _all[i];
                    if (s.hazard == null || !s.hazard.Alive || !OnTheWay(s.hazard.Centre.x) || !OnTheWay(x)) continue;
                    if (s.of == _f.move) return;
                    s.hazard.Kill();
                    _all.RemoveAt(i);
                }
            while (_all.Count >= 2) { _all[0].hazard?.Kill(); _all.RemoveAt(0); }

            float rate = Mathf.Max(0.05f, _f.PlaybackRate);
            int warns = Mathf.CeilToInt(Mathf.Max(0f, home - _f.MoveTime) / rate) + Warns;
            var def = new HazardDef
            {
                id = MoroAbilities.LiveDeck, telegraphFrames = warns, strikeFrames = Live, size = new Vector2(half * 2f, High), noHit = true, touch = Bite, hit = BiteWindow,
                telegraphCue = MoroCues.DeckMark, strikeCue = MoroCues.DeckLive,
            };
            _all.Add(new Stretch { hazard = Hazard.Spawn(_f.ctx, _f, def, new Vector2(x, _f.Pos.y)), of = _f.move });
        }

        bool OnTheWay(float x) => (x - _f.Pos.x) * (_f.opponent.Pos.x - x) > 0f;

        /// <summary>The line has gone home: from here on the stretch goes live whatever becomes of him.</summary>
        internal void Laid()
        {
            foreach (var s in _all) if (s.of == _f.move) s.laid = true;
        }

        /// <summary>Everything that lies there goes out: a phase opens, or a round.</summary>
        internal void Clear()
        {
            foreach (var s in _all) if (s.hazard != null) s.hazard.Kill();
            _all.Clear();
        }

        // ---------------------------------------------------------------- the bite
        static readonly HitWindow BiteWindow = new()
        {
            dmg = 4, level = HitLevel.Low, kb = new Vector2(0.7f, 1.4f), stun = 18, hitstop = 5, shake = 0.12f, postureMul = 0.6f,
        };

        /// <summary>Every live frame for everybody whose feet are in it. Who has been bitten waits <see cref="Again"/> frames for the next one.</summary>
        static void Bite(Hazard h, Fighter who)
        {
            var next = h.Tag as Dictionary<Fighter, int> ?? new Dictionary<Fighter, int>();
            h.Tag = next;
            int now = h.Ctx.Clock.Frame;
            if (next.TryGetValue(who, out int at) && now < at || h.Owner == null) return;
            var w = h.Def.hit;
            // out of it on the nearer side
            float away = who.Pos.x >= h.Centre.x ? 1f : -1f;
            var info = new HitInfo
            {
                attacker = h.Owner, w = w, dmg = DamageCalc.For(h.Owner, who, w.dmg, false, false), kb = new Vector2(w.kb.x * away, w.kb.y), zone = HitZone.Body,
                contact = new Vector2(who.Pos.x, h.Centre.y), moveId = h.Def.id, window = -1, origin = HitOrigin.Hazard,
            };
            if (ExternalHit.Deliver(h.Owner, who, info, out _) != ExternalHit.Outcome.Missed) next[who] = now + Again;
        }

        // ---------------------------------------------------------------- the current comes home
        /// <summary>His line comes down between these places, metres ahead of him. On a live stretch it goes no further: the stretch is spent and he hangs in his own current.</summary>
        internal void Ground(float near, float far)
        {
            foreach (var s in _all)
            {
                if (s.hazard == null || !s.hazard.Alive || !s.hazard.Struck) continue;
                var (from, to) = Ahead(s.hazard);
                if (to < near || from > far) continue;
                Clear();
                Hang();
                return;
            }
        }

        /// <summary>The ultimate ends in it, whatever lies on the deck.</summary>
        internal void Hang()
        {
            _deadUntil = Now + Dead;
            _bareUntil = Now + Mathf.CeilToInt(Holds / Mathf.Max(0.05f, _f.PlaybackRate));
            _f.StartMove(_f.Phases != null && _f.Phases.Index > 0 ? MoroAbilities.GroundedInCircuit : MoroAbilities.Grounded);
        }

        public void LateTick()
        {
            if (_f == null || _f.ctx == null) return;
            int phase = _f.Phases != null ? _f.Phases.Index : 0;
            if (phase != _phase) { _phase = phase; Clear(); }
            for (int i = _all.Count - 1; i >= 0; i--)
            {
                var s = _all[i];
                if (s.hazard != null && s.hazard.Alive && !s.laid && (!_f.IsAttacking || _f.move != s.of)) s.hazard.Kill();
                if (s.hazard == null || !s.hazard.Alive) _all.RemoveAt(i);
            }
            if (_f.Character == null) return;
            float own = _f.Character.defense;
            _f.Defense = Now < _bareUntil ? own - Bare * (1f - own) : own;
        }
    }
}
