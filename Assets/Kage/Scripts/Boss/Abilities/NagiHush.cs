using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The hush of Nagi's second phase, and how Nagi listens in it (docs/act3-sprite-moves/nagi.md, "How Nagi listens"). All its numbers are <see cref="NagiTuning"/>.
    /// <list type="bullet">
    /// <item><b>The hush</b> is a stretch of the deck in which nothing is heard. It lies for a while, lifts for a while, and is laid again by <see cref="NagiAbilities.Listen"/>. It hurts nobody.</item>
    /// <item><b>The noise he makes</b> is one number from 0 to 100. Loud, he is found and Nagi strikes where he is. Quiet, he is lost, and Nagi strikes where the last noise was
    /// (<see cref="Mark"/>). Outside the hush he is always heard.</item>
    /// <item><b>For the player</b>: inside it a held walk stays a walk (<see cref="Fighter.walksSoftly"/>), and the sounds go out in the mix (<see cref="KageAudio.Hush"/>). Everything Nagi hears is
    /// drawn (<see cref="NagiHushView"/>).</item>
    /// </list>
    /// One for each fighter, made when it is first asked for.
    /// </summary>
    sealed class NagiHush : ILateTick
    {
        readonly Fighter _f;
        readonly List<CombatEvent> _heard = new();
        Fighter _kage;
        FState _was;
        bool _wasUp, _whole;
        int _phase, _quiet, _liftsAt, _layAgain, _forbidden, _deafUntil, _lostAt = -9999, _foundAt = -9999, _aloudUntil;
        NagiHushView _view;

        static NagiTuning T => Tuning.Get<NagiTuning>();

        NagiHush(Fighter f)
        {
            _f = f;
            f.ctx.LateTicks.Add(this);
            f.ctx.Events.Published += Listen;
        }

        /// <summary>Nagi's, or null outside a fight.</summary>
        internal static NagiHush Of(Fighter f)
        {
            if (f?.ctx == null) return null;
            foreach (var t in f.ctx.LateTicks) if (t is NagiHush h && h._f == f) return h;
            return new NagiHush(f);
        }

        int Now => _f.ctx.Clock.Frame;

        // ---------------------------------------------------------------- what there is to see of it
        /// <summary>It lies there, its middle, and half its width.</summary>
        internal bool Lies { get; private set; }
        internal float Middle { get; private set; }
        internal float Half { get; private set; }
        /// <summary>It is about to lift.</summary>
        internal bool Flickers => Lies && !_whole && _liftsAt - Now <= T.hushFlickers;
        /// <summary>0 to 100.</summary>
        internal float Noise { get; private set; }
        /// <summary>Nagi does not know where he is.</summary>
        internal bool Lost { get; private set; }
        internal bool Deaf => Now < _deafUntil;
        /// <summary>Where the last noise was, metres along the road.</summary>
        internal float Mark { get; private set; }
        /// <summary>Frames since Nagi lost him, and since Nagi found him again.</summary>
        internal int LostFor => Now - _lostAt;
        internal int FoundFor => Now - _foundAt;
        internal Fighter Kage => _kage;
        internal Fighter Nagi => _f;
        /// <summary>Kage stands in it.</summary>
        internal bool KageInside => Lies && _kage != null && Mathf.Abs(_kage.Pos.x - Middle) <= Half;

        /// <summary>For the paper slip: he stands in the hush of somebody in this fight.</summary>
        internal static bool HoldsKage(FightContext ctx)
        {
            if (ctx == null) return false;
            foreach (var t in ctx.LateTicks) if (t is NagiHush { KageInside: true }) return true;
            return false;
        }

        // ---------------------------------------------------------------- laying it, and lifting it
        /// <summary>It is lifted, has been for long enough, and nothing forbids it.</summary>
        internal bool MayLay => _phase > 0 && !Lies && Now >= _layAgain && Now >= _forbidden;

        /// <summary>Lays it round Nagi, moved in from the end of the arena if it has to be.</summary>
        internal void Lay()
        {
            if (Now < _forbidden) return;
            float half = T.hushWide * 0.5f, low = _f.StageLeft + T.hushFromWall + half, high = _f.StageRight - T.hushFromWall - half;
            Open(low > high ? (low + high) * 0.5f : Mathf.Clamp(_f.Pos.x, low, high), half, false);
            _liftsAt = Now + T.hushLies;
            // he is heard as it falls, and has to go quiet first
            (Noise, _quiet) = (Mathf.Max(Noise, T.atFirst), 0);
        }

        /// <summary>The One Note: over the whole arena, until <see cref="Lift"/>.</summary>
        internal void LayWhole()
        {
            Open((_f.StageLeft + _f.StageRight) * 0.5f, (_f.StageRight - _f.StageLeft) * 0.5f + 1f, true);
            _liftsAt = int.MaxValue;
        }

        void Open(float middle, float half, bool whole)
        {
            bool first = !Lies;
            (Lies, Middle, Half, _whole) = (true, middle, half, whole);
            if (first && _kage != null) Mark = _kage.Pos.x;
            EffectCues.Play(NagiCues.HushLaid, new Vector2(middle, _f.Pos.y), new CueArgs { owner = _f, scale = 1f, size = new Vector2(half * 2f, 0f) });
            if (_view == null && Vfx.I != null) _view = NagiHushView.Make(this, _f.transform.parent);
        }

        internal void Lift()
        {
            if (!Lies) return;
            Lies = _whole = false;
            _layAgain = Now + T.hushLifted;
            EffectCues.Play(NagiCues.HushLifted, new Vector2(Middle, _f.Pos.y), new CueArgs { owner = _f, scale = 1f });
        }

        /// <summary>Lifts it, and there is none for <paramref name="frames"/>.</summary>
        internal void Forbid(int frames)
        {
            Lift();
            _forbidden = Now + frames;
        }

        /// <summary>A silent ring has been turned aside, and rings: Nagi hears nothing else for so long.</summary>
        internal void Deafen(int frames)
        {
            _deafUntil = Now + frames;
            EffectCues.Play(NagiCues.Deafened, _f.Pos + Vector2.up * 1.5f, new CueArgs { owner = _f, scale = 1f });
        }

        /// <summary>Something is heard in the middle of it: the sounds are back for a moment.</summary>
        internal void RingsAloud()
        {
            _aloudUntil = Now + 24;
            _f.CombatAudio?.BreakHush();
        }

        /// <summary>As if there had never been one: a phase opens, a round, or somebody has won.</summary>
        internal void Clear()
        {
            Lies = Lost = _whole = false;
            _heard.Clear();
            (Noise, _quiet, _layAgain, _forbidden, _deafUntil, _aloudUntil, _lostAt, _foundAt) = (T.atFirst, 0, 0, 0, 0, 0, -9999, -9999);
            _f.believesFoeAt = null;
            if (_kage != null) _kage.walksSoftly = false;
        }

        // ---------------------------------------------------------------- listening
        void Listen(CombatEvent e)
        {
            if (_phase > 0 && e.Type is CombatEventType.MoveStarted or CombatEventType.Hit or CombatEventType.Blocked) _heard.Add(e);
        }

        void Hear(float much)
        {
            if (much <= 0f) return;
            Noise = Mathf.Min(100f, Noise + much);
            _quiet = 0;
            if (_kage != null) Mark = _kage.Pos.x;
        }

        /// <summary>What a move of his sounds like as it begins.</summary>
        float LoudnessOf(string id)
        {
            var t = T;
            var m = _kage.move != null && _kage.move.id == id ? _kage.move : null;
            if (id == _kage.moves?.roll?.id || id == _kage.moves?.backflip?.id) return t.dashes;
            if (m == null || Fighter.IsLightAttack(m)) return t.lightBlow;
            return m.hits.Count > 0 || m.HasProjectile || m.isThrow ? t.heavyBlow : 0f;
        }

        void HearHim()
        {
            var t = T;
            foreach (var e in _heard)
                switch (e.Type)
                {
                    case CombatEventType.MoveStarted when e.Source == _kage: Hear(LoudnessOf(e.MoveId)); break;
                    case CombatEventType.Blocked when e.Target == _kage: Hear(t.guards); break;
                    case CombatEventType.Hit when e.Target == _kage && e.MoveId == NagiAbilities.BeStill: Hear(t.shovedOff); break;      // the noise of it is his
                    case CombatEventType.Hit when e.Target == _f && e.Source == _kage && e.MoveId is not (NagiRings.BackId or NagiRings.NoteBackId):
                        if (Lost && e.Posture > 0f)
                        {
                            _f.AddPosture(e.Posture * (t.lostPosture - 1f), _kage, e.MoveId);
                            _f.FlushGuardBreak();
                        }
                        Hear(t.strikesNagi);
                        break;
                }
            _heard.Clear();
            if (_kage.state == FState.Run) Hear(t.runs);
            if (_kage.state == FState.Dash && _was != FState.Dash) Hear(t.dashes);
            if (_kage.Grounded && _wasUp) Hear(t.lands);
            (_was, _wasUp) = (_kage.state, !_kage.Grounded);
            if (++_quiet > t.quietFor) Noise = Mathf.Max(0f, Noise - t.fades);
        }

        public void LateTick()
        {
            if (_f == null || _f.ctx == null) return;
            _kage = _f.opponent;
            int phase = _f.Phases != null ? _f.Phases.Index : 0;
            if (phase != _phase) { _phase = phase; Clear(); }
            if (_phase == 0 || _kage == null) { _heard.Clear(); return; }
            // somebody has won: the world comes back
            if (_f.state == FState.KO || _kage.state == FState.KO) { Clear(); return; }

            // the One Note was broken off: its hush is not left lying
            if (_whole && !(_f.IsAttacking && _f.move != null && _f.move.id.StartsWith(NagiAbilities.OneNote, System.StringComparison.Ordinal))) Lift();
            if (Lies && Now >= _liftsAt) Lift();
            HearHim();
            bool inside = KageInside;
            if (!inside) Mark = _kage.Pos.x;            // out there every step is heard
            Decide(inside);
            _f.believesFoeAt = Lost ? Mark : null;
            if (Noise > T.found && _f.IsAttacking && _f.move?.id == NagiAbilities.Listen && _f.moveFrame is > NagiAbilities.LaysAt and < 56) _f.StartMove(NagiAbilities.Up);
            _kage.walksSoftly = inside && T.walkStaysWalk;
            if (inside && Now >= _aloudUntil) _f.CombatAudio?.Hush(T.soundInHush, T.musicInHush);
        }

        void Decide(bool inside)
        {
            bool lost = Lost;
            if (Deaf) lost = true;
            else if (!inside) lost = false;
            else if (Noise > T.found && (!Lost || LostFor >= T.lostAtLeast)) lost = false;
            else if (Noise < T.lost) lost = true;
            if (lost == Lost) return;
            Lost = lost;
            if (lost) _lostAt = Now; else _foundAt = Now;
            if (!_f.Busy && NagiMoves.Settled(_f)) _f.StartMove(lost ? NagiAbilities.Loses : NagiAbilities.Finds);
            EffectCues.Play(lost ? NagiCues.LostHim : NagiCues.FoundHim, _f.Pos + Vector2.up * 1.6f, new CueArgs { owner = _f, scale = 1f, dir = new Vector2(_f.facing, 0f) });
        }
    }
}
