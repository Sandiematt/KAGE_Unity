using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kagetsu, the rare katana (docs/weapon-vfx/kagetsu.md): a crimson moon laid down with a brush. Every blow shows a phase of it. A cut is a crescent on
    /// the circle its point runs, a thrust the moon from its edge, a fist or a boot its dark face, the Kage Counter the half moon, and the Iai Counter and
    /// the last blow of the blade's finisher the full one, which splits along the cut. The shapes are <see cref="Vfx.KagetsuStroke"/> and its neighbours.
    /// </summary>
    public sealed class KagetsuFx : WeaponFx
    {
        public override string WeaponId => "kagetsu";

        const string KageCounter = "counterSlash", Moonfall = "VFX_Kage_Kagetsu_Moonfall", Spill = "VFX_Kage_Kagetsu_Spill";
        /// <summary>Move frames the moon at the point takes to fill, up to the blow.</summary>
        const int Tell = 9, HeavyTell = 18;
        /// <summary>Under him and over everybody behind him: his own stroke never covers him. The moon stands under both.</summary>
        const int UnderHim = 6, UnderBoth = 40;

        // Three blows of a clip may be on the screen at once, and the next move starts before they are out.
        readonly Vfx.KagetsuStroke[] _strokes = new Vfx.KagetsuStroke[4];
        Vfx.KagetsuStroke _next;            // read from the clip, waiting for its blade
        SpriteClip _of;                     // the clip _next is out of
        int _entry = -1, _count, _slot;     // the state entry the strikes are counted in, how many have begun, the place for the next
        Vfx.KagetsuStreak _dash;
        bool _dashed;
        float _ready, _seed = 1f, _mirrorFacing;
        bool _stance;
        Vector2 _mirror;

        float Seed => _seed = Mathf.Repeat(_seed + 13.7f, 997f);
        int Under => Kage.rig.baseOrder - UnderHim;
        int Behind => Mathf.Min(Kage.rig.baseOrder, FightBuilder.FoeSortOrder) - UnderBoth;
        float Deck => Kage.rig.groundY + .015f;
        static bool Heavy(HitWindow w) => w != null && (w.heavy || w.launch || w.knockdown);

        /// <summary>Every blow of his has its stroke here, the kicks and fists too.</summary>
        public override bool OwnStroke(MoveDef move) => true;
        public override bool OwnFinisherStroke(string finisherId) => true;

        public override void Unequip()
        {
            Leave();
            _dash?.End();
            (_dash, _next, _of, _entry, _ready, _stance) = (null, null, null, -1, 0f, false);
        }

        // =====================================================================================
        //  A MOVE
        // =====================================================================================
        public override void MoveStart(MoveDef move)
        {
            if (move == null || Kage.Sprites == null) return;
            bool caught = _stance && move.id == KageCounter;
            _stance = move.counterFrom >= 0;
            if (caught) V.KagetsuParry(_mirror, new Vector2(_mirrorFacing, 0f), new Vector2(_mirrorFacing * .35f, 1f), true, Under, Seed);     // the empty moon takes the blow where he stood
            if (_stance)
            {
                V.KagetsuStance(Kage, move, Seed);
                return;
            }
            int free = 0;
            foreach (var w in move.hits)
            {
                bool heavy = Heavy(w);
                int from = Mathf.Max(free, w.from - (heavy ? HeavyTell : Tell));
                if (w.sword && w.from - from >= 5) V.KagetsuPhase(Kage, move, from, w.from, heavy);
                free = w.to + 1;
            }
        }

        public override void MoveEnd(MoveDef move, bool cut) => Leave();

        public override bool MoveFx(FxKind kind, MoveDef move, int frame, Vector2 at) => kind is FxKind.Glint or FxKind.SlashLine;

        // =====================================================================================
        //  THE STROKES
        // =====================================================================================
        public override void Swing(in SwingFx s)
        {
            if (Kage.Sprites == null) return;
            // The blow is settled before this frame is drawn, and its hit-stop holds what the frame shows: the stroke has to be there.
            var (clip, exposure) = Kage.Sprites.Shows(s.move);
            Strokes(clip, exposure);
        }

        public override void Tick(float dt, float real)
        {
            if (Kage.Sprites == null) return;
            if (_stance && Kage.IsAttacking && Kage.move.counterFrom >= 0) (_mirror, _mirrorFacing) = (Vfx.KagetsuBefore(Kage), Kage.Sprites.Facing);
            else if (_stance && !Kage.IsAttacking) _stance = false;
            Strokes(Kage.Sprites.Clip, Kage.Sprites.Exposure);
            if (_ready > 0f) _ready = Kage.RiposteReady ? _ready - dt : 0f;
            if (_dash != null && !_dashed && Kage.state != FState.Dash) { _dash.End(); _dash = null; }
            _dashed = false;
        }

        /// <summary>
        /// Begins the stroke of each strike the clip comes to in this move, as soon as the blade swings into it, and lets those that follow the blade follow
        /// it. A finisher's move has no hit windows, and its drawing strikes all the same.
        /// </summary>
        void Strokes(SpriteClip clip, float exposure)
        {
            if (_entry != Kage.StateEntries)
            {
                Leave();
                (_entry, _count, _next, _of) = (Kage.StateEntries, 0, null, null);
            }
            var move = Kage.move;
            if (clip == null || move == null || !Kage.IsAttacking) { Leave(); return; }
            foreach (var stroke in _strokes)
                if (stroke is { Following: true })
                    if (stroke.Clip == clip) stroke.Follow(exposure, Kage.Sprites.Stands);
                    else stroke.Leave();
            // a palm drawn for a throw or a kunai strikes nothing
            bool finisher = Finishers.IsFinisher(move.id);
            if (clip.strikes == null || (clip.Unarmed && (move.isThrow || (move.hits.Count == 0 && !finisher)))) return;
            while (_count < clip.strikes.Length)
            {
                if (_next == null || _of != clip) (_next, _of) = (Read(clip, move, _count, finisher), clip);
                if (exposure < Mathf.Min(_next.From, _next.Strike)) return;
                _strokes[_slot] = _next;
                _slot = (_slot + 1) % _strokes.Length;
                _next.Begin(V, Kage.Sprites.Stands, Kage.Sprites.Facing, Deck, Under);
                _next.Follow(exposure, Kage.Sprites.Stands);
                _next = null;
                _count++;
            }
        }

        Vfx.KagetsuStroke Read(SpriteClip clip, MoveDef move, int which, bool finisher)
        {
            int strike = clip.strikes[which];
            var w = move.hits.Count > 0 ? move.hits[Mathf.Min(which, move.hits.Count - 1)] : null;
            bool heavy = finisher ? which == clip.strikes.Length - 1 : Heavy(w), limb = clip.Unarmed || clip.ByLimb(strike) || (w != null && !w.sword);
            var kind = limb ? (Boot(clip, strike) ? Vfx.KagetsuKind.Kick : Vfx.KagetsuKind.Fist)
                : clip.TypeAt(strike) == "thrust" ? Vfx.KagetsuKind.Thrust
                : w != null && w.launch ? Vfx.KagetsuKind.Rise : Vfx.KagetsuKind.Cut;
            return new Vfx.KagetsuStroke(clip, strike, kind, heavy, Kage.Sprites.Scale, Seed);
        }

        /// <summary>The strike lands with a boot or a knee, not a hand.</summary>
        static bool Boot(SpriteClip clip, int strike)
        {
            if (clip.attackType == "kick") return true;
            if (clip.Unarmed) return false;
            // the finisher with the blade strikes with fists and boots too: a boot reaches further from his hip than a fist does
            var image = clip.images[clip.At(strike)];
            Vector2 hip = SpriteFighterView.Anchor(clip, image.pivot, default, 1f), end = SpriteFighterView.Anchor(clip, image.contact, default, 1f);
            if (image.Point(SpritePoint.FootR, out var right, out _) && image.Point(SpritePoint.FootL, out var left, out _) &&
                image.Point(SpritePoint.HandR, out var handR, out _) && image.Point(SpritePoint.HandL, out var handL, out _))
            {
                Vector2 at = new(image.contact[0], image.contact[1]);
                return Mathf.Min((right - at).sqrMagnitude, (left - at).sqrMagnitude) < Mathf.Min((handR - at).sqrMagnitude, (handL - at).sqrMagnitude);
            }
            return (end - hip).magnitude > 1.3f;
        }

        void Leave()
        {
            foreach (var stroke in _strokes) stroke?.Leave();
        }

        // =====================================================================================
        //  CONTACTS
        // =====================================================================================
        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            string move = Kage.move?.id;
            if (move == WeaponStyles.KagetsuCounterId)
            {
                // the whole of it, for the one cut that is worth it
                float angle = Slant(dir, 18f);
                V.KagetsuMoon(at + new Vector2(-Facing * .05f, .12f), 1.2f, angle, at, Deck, Behind, Under - 2, Seed);
                V.KagetsuSplash(at, KMath.Dir(angle), true, Deck, Seed, false);
                Accent(Moonfall, at, angle, 1f);
                return true;
            }
            if (move == KageCounter)
            {
                float angle = Slant(dir, -8f);
                V.KagetsuMoon(at + new Vector2(0f, .04f), .92f, angle, at, Deck, Behind, Under - 2, Seed, true);
                V.KagetsuSplash(at, KMath.Dir(angle), true, Deck, Seed, false);
                return true;
            }
            bool body = info.w != null && !info.w.sword;
            Vector2 way = body ? dir : Along(dir);
            V.KagetsuSplash(at, way, strong, Deck, Seed, !body, body);
            if (strong && !body) Accent(Spill, at, KMath.Ang(way), 1f);
            return true;
        }

        /// <summary>An Effekseer accent along a way in the world, degrees. Without its build there is none, and nothing is missing.</summary>
        static void Accent(string id, Vector2 at, float angle, float size)
        {
            Vector2 d = KMath.Dir(angle);
            float facing = d.x < 0f ? -1f : 1f;
            WeaponAccents.Play(id, at, size, facing, turn: Mathf.Atan2(d.y, Mathf.Abs(d.x)) * Mathf.Rad2Deg, real: true);
        }

        /// <summary>The way of the stroke that is on the blade now, so the wound runs on out of its horn; <paramref name="dir"/> without one.</summary>
        Vector2 Along(Vector2 dir)
        {
            foreach (var stroke in _strokes)
                if (stroke is { Following: true } && Vector2.Dot(stroke.Heading, dir) > .1f) return (stroke.Heading + dir.normalized * .5f).normalized;
            return dir;
        }

        /// <summary>The way of a cut in the world, degrees, never steeper than reads as one line through a moon; <paramref name="otherwise"/> it falls by so much.</summary>
        float Slant(Vector2 dir, float otherwise)
        {
            float x = Mathf.Abs(dir.x) < .05f ? 0f : Mathf.Atan2(dir.y, Mathf.Abs(dir.x)) * Mathf.Rad2Deg;
            if (Mathf.Abs(x) < 6f || Mathf.Abs(x) > 50f) x = -otherwise;
            return Facing >= 0f ? x : 180f - x;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            foreach (var stroke in _strokes) if (stroke is { Following: true }) stroke.Break();
            V.KagetsuGuarded(at, dir, Heavy(info.w), Seed);
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            V.KagetsuParry(at, toward, Weapon(1f) - Weapon(0f), perfect, Under, Seed);
            return true;
        }

        // =====================================================================================
        //  THE IAI COUNTER, AND THE DECK
        // =====================================================================================
        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            switch (trait)
            {
                case "ready":
                    // one gleam for the whole window; a new guard opens a new one
                    float left = amount * Kage.Style.riposteFrames / 60f;
                    if (left > _ready + .06f)
                    {
                        _ready = left;
                        V.KagetsuReady(Kage, left);
                    }
                    return true;
                case "riposte":
                    _ready = 0f;
                    V.KagetsuDraw(Kage);
                    return true;
                case "quake":
                    V.KagetsuFoot(new Vector2(at.x, Deck), 1f, Seed);
                    return true;
                default:
                    return false;
            }
        }

        // =====================================================================================
        //  FEET
        // =====================================================================================
        public override bool Dash(int frame, float dir, bool grounded)
        {
            // where his trailing heel is, a little off the deck when he dashes through the air
            Vector2 heel = new((Kage.Sprites != null ? Kage.Sprites.X : Kage.Pos.x) - dir * .22f, grounded ? Deck : Kage.Pos.y + .1f);
            if (_dash == null || frame == 0)
            {
                _dash?.End();
                _dash = new Vfx.KagetsuStreak();
                _dash.Begin(V, heel, Seed, Under);
            }
            else _dash.Go(heel);
            _dashed = true;
            return true;
        }

        public override void Step(Vector2 at, float weight) => V.KagetsuFoot(new Vector2(at.x, Mathf.Max(at.y, Deck)), weight, Seed);

        // =====================================================================================
        //  THE FINISHERS
        // =====================================================================================
        public override bool Finisher(string finisherId, int blow, bool last, Vector2 at, Vector2 dir)
        {
            bool blade = finisherId == SpriteClips.FinisherBladeCut;
            if (blade && last)
            {
                // the blade clicks home, and what it did a second ago opens: the drawn moon, along the way he went through
                float angle = Facing >= 0f ? 14f : 166f;
                var moon = new Vector2(at.x, Deck + 1.5f);
                V.KagetsuMoon(moon, 1.6f, angle, new Vector2(at.x, Mathf.Max(at.y, Deck + 1.25f)), Deck, Behind, Under - 2, Seed);
                V.KagetsuSplash(at, KMath.Dir(angle), true, Deck, Seed, false);
                V.KagetsuSplash(at, KMath.Dir(Facing >= 0f ? 58f : 122f), false, Deck, Seed, false);
                Accent(Moonfall, at, angle, 1.35f);
                return true;
            }
            if (blade && !last && blow == 7)
            {
                V.KagetsuSplash(at, new Vector2(Facing, .3f), true, Deck, Seed);
                return true;
            }
            // his body's blows: each heavier than the one before, and the last of them has the moon's dark face behind it
            bool strong = last || blow >= 3;
            if (last) V.KagetsuMoon(new Vector2(at.x, Mathf.Max(at.y, Deck + .95f)), 1.05f, dir.x >= 0f ? 24f : 156f, at, Deck, Behind, Under - 2, Seed, false, true);
            V.KagetsuSplash(at, dir, strong, Deck, Seed, false, true);
            return true;
        }

        public override bool FinisherBeat(string finisherId, int beat, FinisherCue cues, Vector2 at)
        {
            if ((cues & FinisherCue.Severed) != 0) return true;         // its cut is the moon's
            // low, his thumb on the guard: a hand's breadth of the steel shows, and it is lit
            if (finisherId == SpriteClips.FinisherBladeCut && (cues & FinisherCue.SlowMo) != 0) V.KagetsuDraw(Kage, .22f, .3f);
            return false;
        }
    }
}
