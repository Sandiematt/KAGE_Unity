using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Yari's effects (docs/weapon-vfx/nichirin.md): one twelve-spoked wheel of the sun, cut a quarter at a time. Dawn Arc draws the first, Returning
    /// Light the second, and Sun Wheel closes it; Daybreak lets the sun up out of the deck. Every beat falls on a spoke. The Legendary's prism is an accent
    /// on what lands: a few sparks of every colour, more on a heavy blow and on the closed wheel.
    /// </summary>
    public sealed class NichirinFx : WeaponFx
    {
        public override string WeaponId => "nichirin";

        const string Cut = "nichirin.cut", Reverse = "nichirin.reverse", Wheel = "nichirin.wheel", Sweep = "nichirin.orbit", Fall = "nichirin.fall";
        /// <summary>The frame Daybreak's blade is down on the deck in the drawing, and the one its light may come at latest.</summary>
        const float FallsOn = 19f;
        const int Heavy = 12, Light = 3;            // spokes the windup lights

        readonly Vfx.NichirinStroke[] _strokes = new Vfx.NichirinStroke[12];
        readonly Vfx.NichirinThread[] _threads = { new(), new() };
        int _stroke, _thread;
        Vfx.NichirinStroke _wheel;                  // Sun Wheel's rim while it is being drawn
        MoveDef _was;                               // the move before this one, the state entry it began in, and the quarters of the wheel it left
        int _entry, _quarters, _lit;
        bool _split, _landed;
        Vector2 _tip;

        public override void Equip()
        {
            _was = null;
            _lit = 0;
            V.NichirinReady();
        }

        public override void Unequip() => _wheel = null;

        public override bool OwnStroke(MoveDef move) => !move.isThrow;
        public override bool OwnFinisherStroke(string finisherId) => true;

        float Deck => Kage.rig.groundY;

        Vfx.NichirinStroke Next()
        {
            _stroke = (_stroke + 1) % _strokes.Length;
            return _strokes[_stroke] ??= new Vfx.NichirinStroke();
        }

        // =====================================================================================
        //  SWINGS
        // =====================================================================================
        public override void MoveStart(MoveDef move)
        {
            bool strung = _was != null && Kage.StateEntries == _entry + 1;          // straight out of the blow before
            int quarters = move.id == Reverse && strung && _was.id == Cut ? 1 : move.id == Wheel && strung && _was.id == Reverse ? _quarters + 1 : 0;
            (_was, _entry, _quarters) = (move, Kage.StateEntries, quarters);
            _wheel = null;
            _split = _landed = false;
            if (Finishers.IsFinisher(move.id)) { Performance(move); return; }
            if (move.counterAnswer != null && move.counterFrom >= 0) { V.NichirinStance(Kage, move); return; }
            if (move.isThrow || move.hits.Count == 0) return;
            if (IsAnswer(move))
            {
                // the wheel that waited on the shaft turns the caught blow aside before he answers it
                V.NichirinParry(Kage, Weapon(.3f), new Vector2(Facing, 0f), false);
            }
            if (move.id == Wheel)
            {
                _wheel = Next();
                _wheel.Begin(Kage, move, Vfx.NichirinStroke.Kind.Spin, move.hits[0].from, move.hits[^1].to, false, 1f, 6, quarters);
                V.NichirinSwing(_wheel, Kage);
                return;
            }
            foreach (var w in move.hits)
            {
                bool strong = w.heavy || w.launch;
                bool dives = move.airborne && w.to - w.from > 15;                   // point first, all the way down
                var kind = !w.sword ? Vfx.NichirinStroke.Kind.Limb : move.id == Sweep ? Vfx.NichirinStroke.Kind.Level
                    : !dives && Vfx.NichirinStroke.Turns(Kage, move, w.from, w.to, w.strikeVector != StrikeVector.Thrust) ? Vfx.NichirinStroke.Kind.Arc
                    : Vfx.NichirinStroke.Kind.Thrust;
                float weight = kind == Vfx.NichirinStroke.Kind.Thrust ? (strong || move.id == "nichirin.rush" ? 1f : .72f) : strong ? 1.3f : move.id is Cut or Reverse or Sweep ? 1f : .8f;
                int signs = kind == Vfx.NichirinStroke.Kind.Limb || w.from < 6 ? 0 : strong ? Mathf.Min(Heavy, w.from - 4) : Light;
                var stroke = Next();
                stroke.Begin(Kage, move, kind, w.from, w.to, strong, weight, signs, quarters);
                V.NichirinSwing(stroke, Kage);
            }
        }

        bool IsAnswer(MoveDef move) => Kage.moves is NichirinMoves && move.id == "spear.counterThrust";

        // A finisher has no hit windows: its strokes go by the strikes of its drawing.
        void Performance(MoveDef move)
        {
            _lit = 0;
            if (Kage.Sprites is not { } s) return;
            var clip = s.Shows(move).Item1;
            if (clip == null || clip.id != move.id || clip.strikes == null) return;
            foreach (int strike in clip.strikes)
            {
                int at = Mathf.RoundToInt(strike * move.total / (float)clip.frameCount);
                bool limb = clip.Unarmed || clip.ByLimb(strike);
                var stroke = Next();
                stroke.Begin(Kage, move, limb ? Vfx.NichirinStroke.Kind.Limb : Vfx.NichirinStroke.Turns(Kage, move, at, at + 6, true) ? Vfx.NichirinStroke.Kind.Arc
                    : Vfx.NichirinStroke.Kind.Thrust, at, at + 6, false, 1f, 0);
                V.NichirinSwing(stroke, Kage);
            }
        }

        public override void Swing(in SwingFx s) => _tip = s.tip;

        public override void SwingFrame(in SwingFx s)
        {
            _tip = s.tip;
            if (s.move.id == Fall && !_split && Kage.MoveTime >= FallsOn) Split();
        }

        public override void SwingEnd(in SwingFx s, bool landed)
        {
            if (s.move.id == Fall && !_split && Kage.IsAttacking) Split();
        }

        // Daybreak meets the deck, whoever it met on the way.
        void Split()
        {
            _split = true;
            V.NichirinDaybreak(Kage, _tip, Facing, _landed);
            GameFeel.Shake(.12f);
        }

        public override bool MoveFx(FxKind kind, MoveDef move, int frame, Vector2 at) => kind != FxKind.Dust;     // the glints and lines are the wheel's; the deck's dust stays

        // =====================================================================================
        //  CONTACTS
        // =====================================================================================
        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            _landed = true;
            var move = Kage.move;
            if (move != null && move.id == Wheel && _wheel != null && info.w == move.hits[^1])
            {
                _wheel.Close();
                _wheel = null;
                V.NichirinClose(Kage, _tip, Facing);
                V.NichirinHit(at, dir, true, Deck, .8f);
                V.PrismSparks(at, 10, 1f);
                return true;
            }
            V.NichirinHit(at, dir, strong, Deck, info.w.sword ? 1f : .8f);
            if (info.w.sword) V.PrismSparks(at, info.crit ? 7 : strong ? 5 : 2, .7f);
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            V.NichirinGuard(at, dir, info.w.heavy || info.w.launch);
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            V.NichirinParry(Kage, at, toward, perfect);
            if (perfect) V.PrismSparks(at, 6, .8f);
            return true;
        }

        // =====================================================================================
        //  FOOTWORK
        // =====================================================================================
        public override bool Dash(int frame, float dir, bool grounded)
        {
            if (frame == 0)
            {
                _thread = 1 - _thread;
                V.NichirinDash(_threads[_thread], Kage, dir);
            }
            if (frame % 2 == 0)
            {
                float x = Kage.Sprites != null ? Kage.Sprites.X : Kage.Pos.x, foot = grounded ? Deck + .10f : Kage.Pos.y + .30f;
                _threads[_thread].Bead(NichirinPen.In(new Vector2(x - .25f * dir, foot + Mathf.Min(1.3f, .095f * frame)), dir));
            }
            return true;
        }

        public override void Step(Vector2 at, float weight) => V.NichirinStep(at, weight, Facing);

        // =====================================================================================
        //  THE FINISHER
        // =====================================================================================
        public override bool Finisher(string finisherId, int blow, bool last, Vector2 at, Vector2 dir)
        {
            float face = dir.x < 0f ? -1f : 1f;
            if (last)
            {
                V.NichirinNoonday(Kage, at, face);
                V.NichirinHit(at, dir, true, Deck);
                V.PrismSparks(at, 16, 1.3f);
                _lit = 0;
                return true;
            }
            int all = Kage.Finisher?.blows?.Length ?? 8;
            _lit = Mathf.Clamp(Mathf.RoundToInt(12f * (blow + 1) / all), _lit + 1, 11);
            V.NichirinCount(Kage, at, _lit, face);
            V.NichirinHit(at, dir, false, Deck);
            return true;
        }

        public override bool FinisherBeat(string finisherId, int beat, FinisherCue cues, Vector2 at)
        {
            Vector2 foot = new(Kage.Sprites != null ? Kage.Sprites.X : Kage.Pos.x, Deck);
            if ((cues & FinisherCue.WindTrail) != 0) V.NichirinRound(Kage, foot + new Vector2(Facing * .2f, 1.15f), Facing);
            else if ((cues & (FinisherCue.Leap | FinisherCue.Land)) != 0) V.NichirinStep(foot, 1f, Facing);
            else return false;
            return true;
        }
    }
}
