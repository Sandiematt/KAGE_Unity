using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Iwakudaki in Kage's hands (docs/weapon-vfx/iwakudaki.md): matter first, light second. Each blow's direction picks its stone: a blow down breaks the deck, a
    /// blow up pushes a column under the foe, a level one drives the air before it, a low one flips the plates it catches. The shapes are in Vfx.Iwakudaki*.cs.
    /// </summary>
    public sealed class IwakudakiFx : WeaponFx
    {
        public override string WeaponId => "iwakudaki";

        /// <summary>Half the width of the drawn head, metres.</summary>
        const float Head = 0.19f;
        const string ArtClip = "Earthsplitter";

        static IwakudakiFx _held;

        Vfx.IwaAir _air = new();
        readonly List<Vfx.IwaAir> _cut = new();             // broken-off moves that are still going out of the air
        readonly Vfx.IwaWake _wake = new();
        readonly Vector2[] _shaken = new Vector2[2];
        bool _swinging, _slammed, _free;                    // a hit window is live; this move has been on the deck; the wake follows the drawn hammer
        int _still, _whirl;
        Vector2 _haft;                                      // from the grip to the crown, in the last picture
        Vector2 _head;                                      // the drawn head in the blow that is live
        float _grit;

        /// <summary>What the move he is in has in the air, for the cues his moves play by name; null when another holds the hammer.</summary>
        internal static Vfx.IwaAir AirOf(Fighter owner) => _held != null && owner != null && _held.Kage == owner ? _held._air : null;

        public override void Equip() => _held = this;

        public override void Unequip()
        {
            Cut();
            _swinging = _free = false;
            if (_held == this) _held = null;
        }

        void Cut()
        {
            _air.cut = true;
            _cut.Add(_air);
            _air = new Vfx.IwaAir();
        }

        // =========================================================================================== a move
        static bool Hammered(MoveDef move)
        {
            foreach (var w in move.hits) if (w.sword) return true;
            return false;
        }

        // These bring the deck in by name (IwakudakiCues), at the frame and the place the move knows best.
        static bool ByName(MoveDef move) => move.id is HammerMoves.TremorDragId or HammerMoves.MeteorVaultId or HammerMoves.PiledriverId;

        // The style shakes the floor for these, and says where (Trait "quake").
        static bool Quakes(MoveDef move)
        {
            var quakes = WeaponStyles.Of("iwakudaki")?.quakes;
            if (quakes != null) foreach (var q in quakes) if (q.moveId == move.id) return true;
            return false;
        }

        public override bool OwnStroke(MoveDef move) => Hammered(move);
        public override bool SwingsExecutions => true;

        public override void MoveStart(MoveDef move)
        {
            _air = new Vfx.IwaAir();
            _swinging = _slammed = _free = false;
            _grit = 0f;
        }

        public override void MoveEnd(MoveDef move, bool cut)
        {
            _swinging = false;
            if (cut) Cut();
        }

        public override void Swing(in SwingFx s)
        {
            if (s.Body) return;
            _swinging = true;
            if (ByName(s.move) && !(s.move.id == HammerMoves.PiledriverId && s.index == 0)) return;
            float size = s.heavy ? 0.9f : 0.6f;
            switch (s.window.strikeVector)
            {
                case StrikeVector.Upward:
                    if (!ByName(s.move) && s.heavy) V.IwakudakiRise(new Vector2(Ahead(s, 1.15f), Deck), Facing, 1.15f, _air);
                    V.IwakudakiFront(s.tip, new Vector2(Facing * 0.35f, 1f), size, 3, _air);
                    break;
                case StrikeVector.Low:
                    V.IwakudakiRake(new Vector2(Kage.Pos.x + Facing * 0.25f, Deck), new Vector2(Ahead(s, 1.45f), Deck), _air);
                    break;
                case StrikeVector.HighOverhead:
                    break;                              // the deck answers this one
                default:
                    V.IwakudakiFront(s.tip, new Vector2(Facing, 0.05f), size, s.heavy ? 3 : 2, _air);
                    if (s.heavy) V.IwaDustDome(new Vector2(Kage.Pos.x + Facing * 0.5f, Deck - 0.05f), 0.8f, 0.17f, 0.42f, 0.8f * Facing, _air);
                    break;
            }
        }

        // The floor he stands on.
        float Deck => Kage.Floor;

        // The furthest the blow is drawn ahead of him, at the least so many metres.
        float Ahead(in SwingFx s, float least) => Kage.Pos.x + Facing * Mathf.Max(least, (s.tip.x - Kage.Pos.x) * Facing);

        public override void SwingFrame(in SwingFx s)
        {
            if (s.Body) return;
            _head = Vector2.Lerp(s.grip, s.tip, 0.9f);
            // the head comes down on the deck in a move that has no quake of its own: a shorter slam
            if (_slammed || s.window.strikeVector != StrikeVector.HighOverhead || s.tip.y - Deck > 0.36f || !Kage.Grounded || ByName(s.move) || Quakes(s.move)) return;
            _slammed = true;
            V.IwakudakiSlam(new Vector2(s.tip.x, Deck), Facing, s.heavy ? 0.85f : 0.6f, _air);
        }

        public override void SwingEnd(in SwingFx s, bool landed) => _swinging = false;

        // =========================================================================================== contacts
        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            bool head = info.w != null && info.w.sword, down = head && info.w.strikeVector == StrikeVector.HighOverhead;
            // a blow that lands under his hips meets the foe where the head is drawn: the plunge of the piledriver counts it at his own chest
            if (head && _swinging && _head.y < Kage.Pos.y + 0.8f) at = new Vector2(_head.x, Mathf.Max(_head.y, Kage.Pos.y + 0.2f));
            // a blow that also breaks the deck leaves the greater part of it to the deck
            V.IwakudakiImpact(at, dir, !head ? 0.5f : info.crit ? 1.2f : strong ? (down ? 0.8f : 1f) : 0.6f, !down, head);
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            V.IwakudakiGuarded(at, dir, info.w != null && info.w.heavy ? 1f : 0.7f);
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            Vector2 chest = At(SpritePoint.Chest, Kage.Pos + new Vector2(0f, 1.3f));
            _shaken[0] = chest + new Vector2(-Facing * 0.18f, 0f);
            _shaken[1] = At(SpritePoint.ElbowL, chest + new Vector2(-Facing * 0.1f, -0.15f));
            V.IwakudakiParry(at, toward, perfect, Kage.Pos, _shaken);
            return true;
        }

        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            if (trait != "quake") return false;
            if (_slammed) return true;
            _slammed = true;
            // a wide tremor is the meteor, a middling one the smash, a short one a stamp
            V.IwakudakiSlam(new Vector2(at.x, Deck), Facing, Kage.move != null && Kage.move.id == HammerMoves.MeteorSunderId ? 1.3f : amount >= 2f ? 1f : 0.7f, _air);
            return true;
        }

        public override bool MoveFx(FxKind kind, MoveDef move, int frame, Vector2 at)
        {
            if (kind == FxKind.Glint)
            {
                // Anvil Guard: the haft is up, and he is the anvil. A small square of light on the iron, and his heels bite
                V.IwakudakiSign(Weapon(0.5f), Kage.Pos, Facing, _air);
                return true;
            }
            // stone leaves no ghosts, and its blows bring their own dust
            return kind is FxKind.AfterImage or FxKind.SlashLine || (kind == FxKind.Dust && Hammered(move));
        }

        public override bool Cue(string id, Vector2 at, in CueArgs args)
        {
            if (id == HammerMoves.FissureCue)
            {
                V.IwakudakiFissure(args.follow, args.dir.x < 0f ? -1f : 1f);
                return true;
            }
            if (id != HammerMoves.FissureHitCue) return false;
            V.IwakudakiRise(new Vector2(at.x, Deck), args.dir.x < 0f ? -1f : 1f, 0.6f);
            return true;
        }

        // =========================================================================================== his feet
        Vfx.IwaAir _dash = new();

        public override bool Dash(int frame, float dir, bool grounded)
        {
            if (frame == 0) _dash = new Vfx.IwaAir();
            if (!grounded) return true;                     // nothing to plough up there, and stone leaves no ghost
            V.IwakudakiPlough(frame, Kage.Pos, dir, _dash);
            return true;
        }

        public override bool OwnSteps => true;
        public override void Step(Vector2 at, float weight) => V.IwakudakiStep(at, weight < 0.5f ? weight * 0.75f : weight);

        // =========================================================================================== the finisher: Mountain-Splitter Meteor
        static bool Mine(string finisher) => finisher == SpriteClips.FinisherHammerShatter;

        public override bool OwnFinisherStroke(string finisherId) => Mine(finisherId);

        public override bool Finisher(string finisherId, int blow, bool last, Vector2 at, Vector2 dir)
        {
            if (!Mine(finisherId)) return false;
            Vector2 under = new(at.x, Deck);
            if (last)
            {
                V.IwakudakiCrown(under, Facing, 3.6f, null);
                V.IwakudakiRipple(under, 3.6f, 0.2f);
                V.IwakudakiImpact(at, Vector2.down, 1.35f, false, true);
                return true;
            }
            switch (blow)
            {
                case 0:                                                                 // the haft's butt, with the stamp of his foot
                    V.IwakudakiSlam(new Vector2(Mathf.Lerp(Kage.Pos.x, at.x, 0.5f), Deck), Facing, 0.7f);
                    V.IwakudakiImpact(at, dir, 0.6f, false, true);
                    break;
                case 1:                                                                 // the golf swing
                    V.IwakudakiRise(under, Facing, 1.45f);
                    V.IwakudakiImpact(at, dir, 1f, true, true);
                    break;
                case 2:                                                                 // the home run
                    V.IwakudakiImpact(at, dir, 1.25f, true, true);
                    V.IwaDustDome(new Vector2(Kage.Pos.x, Deck - 0.05f), 1f, 0.2f, 0.46f, 0.8f * Facing, null);
                    break;
                default:                                                                // the skull-crusher
                    V.IwakudakiImpact(at, Vector2.down, 0.95f, false, true);
                    V.IwakudakiSlam(under, Facing, 1f);
                    break;
            }
            return true;
        }

        public override bool FinisherBeat(string finisherId, int beat, FinisherCue cues, Vector2 at)
        {
            if (!Mine(finisherId) || (cues & (FinisherCue.Leap | FinisherCue.Dust | FinisherCue.Land)) == 0) return false;
            bool leap = (cues & FinisherCue.Leap) != 0;
            V.IwakudakiStep(Kage.Pos, leap ? 1f : 0.7f);
            if (leap) V.IwakudakiRipple(Kage.Pos, 1.4f, 0.12f);
            return true;
        }

        // =========================================================================================== every frame
        public override void Tick(float dt, float real)
        {
            for (int i = _cut.Count - 1; i >= 0; i--)
            {
                _cut[i].Tick(real);
                if (_cut[i].k <= 0f) _cut.RemoveAt(i);
            }
            _wake.Tick(dt > 0f ? dt : real * 0.5f);         // a hitstop holds it for a moment, not for all of its length
            var shown = Kage.Sprites;
            if (shown == null || dt <= 0f) return;
            Vector2 grip = Weapon(0f), tip = Weapon(1f);
            bool art = Kage.state == FState.Ultimate && shown.Clip.id == ArtClip, finisher = Kage.IsAttacking && Mine(Kage.move?.id);
            bool swings = Kage.IsAttacking && Kage.move != null && Kage.move.hits.Count > 0 && Hammered(Kage.move);
            if ((art || finisher || swings) && Striking(shown)) Follow(grip, tip, dt, art || finisher ? null : _air);
            else _free = false;
            _haft = tip - grip;
            if (art) Whirl(shown.Exposure);
            else if (swings && !_swinging && !_slammed) Grit(tip, dt);
        }

        // Only what the drawing calls a strike leaves a trail: from the picture before it to the end of it. He also lifts, carries and shoulders the hammer.
        static bool Striking(SpriteBridge shown)
        {
            if (shown.Clip.strikes == null) return false;
            foreach (int s in shown.Clip.strikes)
                if (shown.Exposure >= s - 1.4f && shown.Exposure < s + 1.9f) return true;
            return false;
        }

        // The head's own way round him, without his: a run or a fall with the hammer held still is no swing.
        void Follow(Vector2 grip, Vector2 tip, float dt, Vfx.IwaAir air)
        {
            float speed = (tip - grip - _haft).magnitude / dt;
            if (!_free)
            {
                if (speed < 7f) return;
                _free = true;
                _still = 0;
                _wake.Begin(Head, air);
                _wake.Feed(grip, grip + _haft);
                // under his own drawing, over the foe: the hammer is never covered by its trail
                V.IwakudakiWake(_wake, Kage.rig.baseOrder - 6, () => _free);
            }
            _wake.Feed(grip, tip);
            // his drawings change 45 times a second: one frame in four shows the same one again
            _still = speed < 4f ? _still + 1 : 0;
            if (_still > 2) _free = false;
        }

        // The hammer goes round over his head, and the dust of the broken deck goes round with it.
        void Whirl(float exposure)
        {
            if (exposure < 54f || exposure >= 63f) { _whirl = 0; return; }
            if (_whirl++ % 9 != 0) return;
            float side = (_whirl / 9) % 2 == 0 ? 1f : -1f;
            V.IwaDustDome(new Vector2(Kage.Pos.x + side * Facing * 0.45f, -0.06f), 0.85f, 0.2f, 0.5f, 0.85f * side * Facing, null);
        }

        // The sign of a heavy blow on its way: while the head is held high, grit of the last stone it broke runs off it.
        void Grit(Vector2 tip, float dt)
        {
            if (tip.y < Kage.Pos.y + 1.35f) return;
            _grit += dt;
            if (_grit < 0.075f) return;
            _grit = 0f;
            V.IwaStones(tip + new Vector2(Random.Range(-0.12f, 0.12f), -0.12f), Vector2.down, 40f, 1, 0.3f, 0.028f, Vfx.Order - 30, _air);
        }
    }

    /// <summary>
    /// The effects his moves and his rage art ask for by name (docs/legendary-arts.md, "Cues for the effects"): the place on the deck, the way he faces, and a scale that
    /// is hauls, metres or a width, as that table says.
    /// </summary>
    public static class IwakudakiCues
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            EffectCues.Register(HammerMoves.FurrowCue, (Vector2 at, in CueArgs a) => Vfx.I.IwakudakiFurrow(at, Way(a), a.scale, IwakudakiFx.AirOf(a.owner)));
            EffectCues.Register(HammerMoves.TremorCue, (Vector2 at, in CueArgs a) => Vfx.I.IwakudakiTremor(at, a.scale, IwakudakiFx.AirOf(a.owner)));
            EffectCues.Register(HammerMoves.DragSwingCue, (Vector2 at, in CueArgs a) => Vfx.I.IwakudakiDragSwing(at, Way(a), a.scale, IwakudakiFx.AirOf(a.owner)));
            EffectCues.Register(HammerMoves.CraterCue, (Vector2 at, in CueArgs a) => Vfx.I.IwakudakiCrater(at, Way(a), a.scale, IwakudakiFx.AirOf(a.owner)));
            EffectCues.Register(HammerMoves.ColumnCue, (Vector2 at, in CueArgs a) => Vfx.I.IwakudakiRise(at, Way(a), Mathf.Clamp(a.scale, 0.6f, 2.2f), IwakudakiFx.AirOf(a.owner)));
            EffectCues.Register(HammerMoves.CrownCue, (Vector2 at, in CueArgs a) => Vfx.I.IwakudakiCrown(at, Way(a), a.scale, IwakudakiFx.AirOf(a.owner)));
            EffectCues.Register(EarthsplitterArt.WakeCue, (Vector2 at, in CueArgs a) => Vfx.I.EarthsplitterWake(at, Way(a)));
            EffectCues.Register(EarthsplitterArt.SlabCue, (Vector2 at, in CueArgs a) => Vfx.I.EarthsplitterSlab(at, a.scale, a.seconds));
            EffectCues.Register(EarthsplitterArt.LeapCue, (Vector2 at, in CueArgs a) => Vfx.I.EarthsplitterLeap(at, Way(a)));
            EffectCues.Register(EarthsplitterArt.SlamCue, (Vector2 at, in CueArgs a) => Vfx.I.EarthsplitterSlam(at, Way(a), a.scale));
            EffectCues.Register(EarthsplitterArt.WaveCue, (Vector2 at, in CueArgs a) => Vfx.I.EarthsplitterWave(at, a.scale));
            EffectCues.Register(EarthsplitterArt.FinalCue, (Vector2 at, in CueArgs a) => Vfx.I.EarthsplitterFinal(at, Way(a)));
            EffectCues.Register(EarthsplitterArt.ClearCue, (Vector2 at, in CueArgs a) => Vfx.I.EarthsplitterClear(a.scale > 0.5f));
        }

        static float Way(in CueArgs a) => a.dir.x < 0f ? -1f : 1f;
    }
}
