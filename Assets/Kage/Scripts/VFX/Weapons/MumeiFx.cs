using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Mumei, the common katana (docs/weapon-vfx/mumei.md): honest steel, drawn by a calligrapher. The blade writes a line, the body presses a dot, and
    /// everything else is left out. Ink, steel and white; nothing glows and nothing is coloured. Its shapes are <see cref="Vfx.MumeiCut"/> and its neighbours.
    /// </summary>
    public sealed class MumeiFx : WeaponFx
    {
        public override string WeaponId => "mumei";

        const string Counter = "counterSlash";
        /// <summary>Move frames the glint takes from guard to point, up to the blow.</summary>
        const int Tell = 7, HeavyTell = 12;
        /// <summary>Between him and everybody behind him: his own stroke never covers him.</summary>
        const int BehindHim = 6;
        // Dash frames at which a wisp is torn off his heels.
        static readonly int[] Wisps = { 0, 2, 5 };

        // A quick chain starts a stroke before the last has gone, and Crown Wheel's second beat writes two.
        readonly Vfx.MumeiStroke[] _strokes = new Vfx.MumeiStroke[5];
        int _stroke, _entry = -1, _next, _seed = 7, _dash = int.MaxValue, _wisp;
        Vector2 _slant, _mirror, _drawn;
        float _mirrorFacing, _mirrorX, _drawnWay;
        bool _stance, _broke;
        int _tears, _drawnIn = -1;

        int Seed => _seed = (_seed * 31 + 17) & 0xffff;
        int Under => Kage.rig.baseOrder - BehindHim;

        /// <summary>Every blow of his has its stroke here, the kicks and fists too, and those of his finisher.</summary>
        public override bool OwnStroke(MoveDef move) => true;
        public override bool OwnFinisherStroke(string finisherId) => true;

        public override void Unequip()
        {
            Leave();
            if (V != null) V.MumeiHurry();
        }

        // =====================================================================================
        //  A MOVE
        // =====================================================================================
        public override void MoveStart(MoveDef move)
        {
            if (V == null || move == null) return;
            if (_stance && !_broke && move.id == Counter) Break();
            _stance = move.counterFrom >= 0;
            _broke = false;
            _tears = 0;
            if (_stance)
            {
                Mirror();
                V.MumeiMirror(Kage, move);
                return;
            }
            int free = 0;
            foreach (var w in move.hits)
            {
                bool heavy = Heavy(w);
                int from = Mathf.Max(free, w.from - (heavy ? HeavyTell : Tell));
                if (w.sword && w.from - from >= 3) V.MumeiGlint(Kage, move, from, w.from, heavy);
                free = w.to + 1;
            }
        }

        public override void MoveEnd(MoveDef move, bool cut)
        {
            Leave();
            if (V == null) return;
            // Caught, he is behind his attacker before the counter's first frame, and the hit-stop holds until then: the mirror breaks now, where he stood.
            if (_stance && !cut && Mathf.Abs(Kage.Pos.x - _mirrorX) > .25f) Break();
            if (cut) V.MumeiHurry();
        }

        void Break()
        {
            _broke = true;
            V.MumeiParry(_mirror, new Vector2(_mirrorFacing, 0f), true, Seed);
        }

        /// <summary>
        /// The small effects written on a move's frames. The glint is his windup's own. The step through shadow tears two wisps off his heels, where the
        /// others leave red ghosts, and before the Crescent the brush is loaded. A foot that pushes off leaves a tick.
        /// </summary>
        public override bool MoveFx(FxKind kind, MoveDef move, int frame, Vector2 at)
        {
            if (V == null) return false;
            switch (kind)
            {
                case FxKind.AfterImage:
                    if (_tears < 2) V.MumeiWisp(Kage.Pos, Kage.rb.linearVelocity.x != 0f ? Kage.rb.linearVelocity.x : Facing, _tears++, Under, Seed);
                    return true;
                case FxKind.ChargeDark:
                    if (_tears++ == 0) V.MumeiGlint(Kage, move, frame, frame + HeavyTell, true);
                    return true;
                case FxKind.Dust: V.MumeiStep(at, .4f, Facing, Under, Seed); return true;
                case FxKind.Glint or FxKind.SlashLine: return true;
                default: return false;
            }
        }

        static bool Heavy(HitWindow w) => w != null && (w.heavy || w.launch || w.knockdown);

        // =====================================================================================
        //  THE STROKES
        // =====================================================================================
        public override void Swing(in SwingFx s)
        {
            if (V == null || Kage.Sprites == null) return;
            // The blow is settled before this frame is drawn, and its hit-stop holds what the frame shows: the stroke has to be there.
            var (clip, exposure) = Kage.Sprites.Shows(s.move);
            Write(clip, exposure);
        }

        public override void Tick(float dt, float real)
        {
            if (V == null || Kage.Sprites == null) return;
            if (_stance && Kage.IsAttacking && Kage.move.counterFrom >= 0) Mirror();
            Write(Kage.Sprites.Clip, Kage.Sprites.Exposure);
        }

        void Mirror()
        {
            _mirror = Weapon(.55f);
            _mirrorFacing = Facing;
            _mirrorX = Kage.Pos.x;
        }

        /// <summary>
        /// Starts the stroke of each strike the clip has reached in this move, and carries on those the drawing still lays. A finisher's move has no hit
        /// windows, and its drawing strikes all the same.
        /// </summary>
        void Write(SpriteClip clip, float exposure)
        {
            if (clip == null) return;
            if (_entry != Kage.StateEntries)
            {
                (_entry, _next) = (Kage.StateEntries, 0);
                Leave();
            }
            var move = Kage.move;
            if (!Kage.IsAttacking || move == null) { Leave(); return; }
            // a palm drawn for a throw or a kunai strikes nothing
            bool finisher = Finishers.IsFinisher(move.id);
            if (clip.Unarmed && (move.isThrow || (move.hits.Count == 0 && !finisher))) return;
            for (; clip.strikes != null && _next < clip.strikes.Length && exposure >= clip.strikes[_next]; _next++) Begin(clip, move, _next, finisher);
            int slot = clip.Slot(exposure);
            foreach (var stroke in _strokes)
                if (stroke?.Clip != null)
                    if (stroke.Clip == clip) stroke.Lay(slot, Kage.Sprites.Stands, Kage.rb.linearVelocity.x);
                    else stroke.Leave();
        }

        void Begin(SpriteClip clip, MoveDef move, int which, bool finisher)
        {
            int strike = clip.strikes[which];
            var w = move.hits.Count > 0 ? move.hits[Mathf.Min(which, move.hits.Count - 1)] : null;
            bool limb = clip.Unarmed || clip.ByLimb(strike) || (w != null && !w.sword);
            bool heavy = finisher ? which == clip.strikes.Length - 1 : Heavy(w);
            var stroke = _strokes[_stroke] ??= new Vfx.MumeiStroke();
            _stroke = (_stroke + 1) % _strokes.Length;
            stroke.Begin(V, clip, strike, limb, w != null && w.launch && !limb, heavy, Kage.Sprites.Facing, Kage.Sprites.Scale, Under, Seed);
            _slant = stroke.Slant;
        }

        void Leave()
        {
            foreach (var stroke in _strokes) stroke?.Leave();
        }

        // =====================================================================================
        //  CONTACT
        // =====================================================================================
        /// <summary>The blade's own slant where it struck, or the way of the blow when no stroke says.</summary>
        Vector2 Slant(Vector2 dir) => _entry == Kage.StateEntries && _next > 0 && _slant.sqrMagnitude > .5f ? _slant : dir;

        // a kunai and the Crescent are not the blade: they keep their own
        static bool Melee(in HitInfo info) => info.origin == HitOrigin.Melee && info.w != null;

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            if (V == null || !Melee(info)) return false;
            if (info.w.sword) V.MumeiCut(at, Slant(dir), strong, 1f, Seed);
            else V.MumeiDot(at, dir, strong, 1f, Seed);
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            if (V == null || !Melee(info)) return false;
            if (info.w.sword) V.MumeiStopped(at, Slant(dir), new Vector2(-Facing, .35f), Seed);
            else V.MumeiDot(at, dir, false, .8f, Seed);
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            if (V == null) return false;
            V.MumeiParry(at, toward, perfect, Seed);
            return true;
        }

        /// <summary>Plain Steel has no trait. What is left is the light on its edge around a riposte, and a blow that meets the deck.</summary>
        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            if (V == null) return false;
            switch (trait)
            {
                case "riposte" or "ready": V.MumeiGlint(Kage, .7f); return true;
                case "quake": V.MumeiStep(at, 1f, Facing, Under, Seed, 1.5f); return true;
                default: return false;
            }
        }

        // =====================================================================================
        //  FOOTWORK
        // =====================================================================================
        public override bool Dash(int frame, float dir, bool grounded)
        {
            if (V == null) return false;
            if (frame <= _dash) _wisp = 0;
            _dash = frame;
            for (; _wisp < Wisps.Length && frame >= Wisps[_wisp]; _wisp++)
                V.MumeiWisp(Kage.Pos + (grounded ? Vector2.zero : Vector2.up * .35f), dir, _wisp, Under, Seed);
            return true;
        }

        public override bool OwnSteps => true;

        public override void Step(Vector2 at, float weight)
        {
            if (V != null) V.MumeiStep(at, weight, Facing, Under, Seed);
        }

        // =====================================================================================
        //  THE FINISHER
        // =====================================================================================
        /// <summary>
        /// The body's blows are dots, each a little larger than the one before it. The draw is one long cut that shuts to a thread and stays on the foe;
        /// when the blade is home and it falls, the cut opens and is written out behind them both. Where no blade was drawn the last blow is the largest dot.
        /// </summary>
        public override bool Finisher(string finisherId, int blow, bool last, Vector2 at, Vector2 dir)
        {
            if (V == null) return false;
            float grows = .85f + .07f * blow;
            bool blade = finisherId == SpriteClips.FinisherBladeCut;
            if (blade && !last && Kage.Finisher is { } def)
            {
                var landed = def.Blow(blow);
                blade = !landed.kick && !landed.fist;
            }
            if (!blade) V.MumeiDot(at, dir, true, last ? 1.9f : grows, Seed);
            else if (!last)
            {
                (_drawn, _drawnIn, _drawnWay) = (at, Kage.StateEntries, dir.x != 0f ? Mathf.Sign(dir.x) : Facing);
                V.MumeiCut(at, new Vector2(_drawnWay, .07f), true, 1.5f, Seed);
                V.MumeiThread(Kage, at, _drawnWay);
            }
            else
            {
                float way = dir.x != 0f ? Mathf.Sign(dir.x) : Facing;
                if (_drawnIn == Kage.StateEntries) (at.y, way) = (_drawn.y, _drawnWay);      // as it was cut: by now he kneels on the far side
                V.MumeiOne(at, way, Seed);
                WeaponAccents.Play("VFX_Kage_Mumei_One", at + new Vector2(way * 1.45f, .22f), facing: way, owner: Kage, real: true);
            }
            return true;
        }

        /// <summary>The flourishes that would be red or gold are left out: the cut that opens as the blade clicks home is the last blow's own.</summary>
        public override bool FinisherBeat(string finisherId, int beat, FinisherCue cues, Vector2 at)
        {
            const FinisherCue own = FinisherCue.Land | FinisherCue.WindTrail | FinisherCue.Severed | FinisherCue.SlashLine | FinisherCue.InkSmear | FinisherCue.Sparks | FinisherCue.ImpactBurst;
            if (V == null || (cues & own) == 0) return false;
            if ((cues & FinisherCue.Land) != 0) V.MumeiStep(new Vector2(Kage.Pos.x, Kage.Floor), 1f, Facing, Under, Seed, 1.3f);
            return true;
        }
    }
}
