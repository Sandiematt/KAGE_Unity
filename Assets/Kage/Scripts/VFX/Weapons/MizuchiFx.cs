using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Mizuchi, the Tide Spear, in a fight (docs/weapon-vfx/mizuchi.md): water under pressure. A thrust is a hydro-jet off the point, a sweep drags a ribbon of water after it that hangs, tears
    /// and falls, and his boot throws a little one. Contacts are told apart by outline: tongues for a blow, a crown with a ring for the sweet spot, a dull slap from inside the shaft, two curls
    /// off a guard, a sheet that shatters for a parry. The dragon comes only with Dragon Piercer and at the end of Serpent's Grave. Everything falls, nothing glows but the light of a contact.
    /// </summary>
    public sealed class MizuchiFx : WeaponFx
    {
        public override string WeaponId => "mizuchi";

        /// <summary>How a move's blows are drawn. A jet has a reach, a sweep has none.</summary>
        readonly struct Stroke
        {
            /// <summary>Metres: half the thickness of the jet and how far it goes past the point, or the ribbon's greatest width.</summary>
            public readonly float jet, reach, ribbon;
            public readonly bool heavy;
            public Stroke(float jet, float reach, float ribbon, bool heavy) => (this.jet, this.reach, this.ribbon, this.heavy) = (jet, reach, ribbon, heavy);
        }

        static Stroke Of(MoveDef move, HitWindow w) => move.id switch
        {
            "spear.jab" => new Stroke(.07f, .60f, 0f, false),
            "spear.poke2" => new Stroke(.075f, .65f, 0f, false),
            "spear.lowPoke" => new Stroke(.07f, .55f, 0f, false),
            "spear.stepPoke" => new Stroke(.085f, .75f, 0f, false),
            "spear.skewer" => new Stroke(.11f, .55f, 0f, false),
            "spear.thrust" => new Stroke(.095f, .85f, 0f, false),
            "spear.twinFang" => new Stroke(.085f, .75f, 0f, false),
            "spear.dashSkewer" => new Stroke(.13f, 1.1f, 0f, true),
            Piercer => new Stroke(.10f, .95f, 0f, true),                // the dragon is its body
            Riposte => new Stroke(.13f, 1.15f, 0f, true),
            "spear.vault" => new Stroke(.09f, .70f, .20f, false),
            "spear.crescentCleave" => new Stroke(0f, 0f, .26f, true),
            "spear.sweep" => new Stroke(0f, 0f, .20f, false),
            "spear.airPoke" => new Stroke(.08f, .60f, 0f, false),
            "spear.airDive" => new Stroke(.08f, .50f, .17f, true),
            "spear.airSweep" => new Stroke(0f, 0f, .20f, false),
            _ when !w.sword => new Stroke(0f, 0f, w.heavy || w.launch || w.knockdown ? .15f : .115f, false),
            _ => new Stroke(0f, 0f, .20f, w.heavy || w.launch || w.knockdown),
        };

        const string Piercer = "spear.lunge", Riposte = "spear.counterThrust", Stance = "spear.counterGuard";
        // Serpent's Grave (Finishers.cs), its blows and beats by their place there.
        const int StompBlow = 0, PierceBlow = 4, DiveBlow = 5;
        const int FlourishBeat = 1, PlantBeat = 2, LeapBeat = 3, LandBeat = 7;

        MizuchiJet _jet;
        bool _held;                     // the jet is still on the point
        Vector2 _shaft;                 // the way the shaft lies in the drawing of this frame, which a contact is ahead of
        MizuchiDragon _dragon;
        MizuchiBow _bow;

        // The ribbon being drawn, and how far along the clip's drawings it has come.
        MizuchiRibbon _ribbon;
        SpriteClip _clip;
        int _strike, _slot;
        float _lead;
        Vector2 _feet;
        bool _fresh, _limb;

        MizuchiRibbon _air;             // the wet of a dash in the air
        int _entry = -1, _painted;      // the finisher's strikes painted so far, in this state entry
        MoveDef _last;                  // the move before this one, to know a caught blow

        float Floor => Kage.rig != null ? Kage.rig.groundY : 0f;

        public override void Equip() => Vfx.MizuchiLoad();

        public override void Unequip()
        {
            _jet = null;
            _dragon = null;
            _bow = null;
            _ribbon = _air = null;
            _clip = null;
            _held = false;
            _last = null;
        }

        public override bool OwnStroke(MoveDef move) => move.hits.Count > 0;
        public override bool OwnFinisherStroke(string finisherId) => true;
        public override bool OwnSteps => true;

        // =====================================================================================
        //  A MOVE
        // =====================================================================================
        public override void MoveStart(MoveDef move)
        {
            (_jet, _held) = (null, false);
            if (move.id == Stance) V.MizuchiTideTurn(Kage, move, move.counterFrom, move.counterTo);
            else if (move.id == Riposte && _last != null && _last.id == Stance)
            {
                // Tide Turn has caught a blow: the turning water stands up as a sheet and breaks at the one who struck
                Vector2 d = new(Facing, 0f), at = Vector2.Lerp(Kage.Pos + Vector2.up * 1.15f, Weapon(.7f), .5f) + d * .35f;
                V.MizuchiFlash(at, Vector2.up, .4f);
                V.MizuchiParry(at, d, .52f, false, Floor);
            }
            else if (move.hits.Count > 0 && move.hits[0].sword && move.hits[0].from >= 5)
            {
                var w = move.hits[0];
                V.MizuchiGather(Kage, move, w.from - 1f, w.heavy || w.launch);
            }
            _last = move;
        }

        public override void MoveEnd(MoveDef move, bool cut)
        {
            _held = false;
            _ribbon?.Close();
        }

        public override void Swing(in SwingFx s)
        {
            var stroke = Of(s.move, s.window);
            _ribbon?.Close();
            _held = false;
            if (stroke.jet > 0f)
            {
                _jet = V.MizuchiThrust(s.grip, s.tip, stroke.jet, stroke.reach, stroke.heavy, Facing, Floor);
                _held = true;
            }
            if (stroke.ribbon > 0f)
            {
                float lead = s.move.id == "spear.airDive" ? .4f : 1f;
                Ribbon(stroke.ribbon, s.index, lead, (s.window.to - s.window.from) / 60f + .75f);
            }
            Vector2 along = (s.tip - s.grip).normalized;
            if (along.sqrMagnitude < .5f) along = new Vector2(Facing, 0f);
            if (s.move.id == Piercer) _dragon = V.MizuchiDragonRun(Kage, s.tip, along, .13f, 2.5f, 13f / 60f, Floor);
            else if (s.move.id == Riposte) _dragon = V.MizuchiDragonRun(Kage, s.tip, along, .06f, 2.3f, 9f / 60f, Floor, headless: true);
        }

        public override void SwingFrame(in SwingFx s) => _shaft = s.tip - s.grip;

        public override void SwingEnd(in SwingFx s, bool landed)
        {
            _held = false;
            _ribbon?.Close();
        }

        public override bool MoveFx(FxKind kind, MoveDef move, int frame, Vector2 at)
        {
            switch (kind)
            {
                case FxKind.Dust:
                    if (Kage.Grounded) V.MizuchiFoot(At(SpritePoint.FootR, Kage.Pos), .4f, Floor);
                    return true;
                case FxKind.AfterImage:         // the water shows where he went
                case FxKind.SlashLine:
                    return true;
                case FxKind.Glint:              // the stance's own water
                    return move.id == Stance;
                default:
                    return false;
            }
        }

        // =====================================================================================
        //  CONTACTS
        // =====================================================================================
        enum Zone { Middle, Tip, Inner }

        /// <summary>Where on the reach the blow landed, by the same line the damage goes by (Fighter.Style.cs, ReachAlongBlade).</summary>
        Zone ZoneOf(in HitInfo info)
        {
            var style = WeaponStyles.Of(WeaponId);
            if (info.w == null || !info.w.sword || style == null || Kage.rig == null) return Zone.Middle;
            Vector2 a = Kage.rig.World(B.Sword, Kage.BladeBaseLocal), d = (Vector2)Kage.rig.World(B.Sword, Kage.BladeTipLocal) - a;
            if (d.sqrMagnitude < 1e-6f) return Zone.Middle;
            float u = Mathf.Clamp01(Vector2.Dot(info.contact - a, d) / d.sqrMagnitude);
            return style.tipZone > 0f && u >= 1f - style.tipZone ? Zone.Tip : style.innerZone > 0f && u <= style.innerZone ? Zone.Inner : Zone.Middle;
        }

        /// <summary>The way the water goes: along the shaft for a thrust, along the blow for the rest.</summary>
        Vector2 Way(Vector2 dir)
        {
            if (_held && _shaft.sqrMagnitude > .01f) return _shaft.normalized;
            return dir.sqrMagnitude > 1e-4f ? dir.normalized : new Vector2(Facing, 0f);
        }

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            Vector2 d = Way(dir);
            var zone = ZoneOf(info);
            _jet?.Rush();
            if (zone == Zone.Inner)
            {
                _jet?.Choke(.4f);
                V.MizuchiDullHit(at, d, strong ? .72f : .58f, Floor);
                return true;
            }
            bool body = !info.w.sword;
            if (_held && _dragon != null && !_dragon.Landed && Kage.move is { id: Piercer }) _dragon.Land(.17f, 3.6f, 15f / 60f);
            V.MizuchiFlash(at, d, body ? .34f : strong ? .75f : .46f);
            // the crown is the sweet spot's own (Trait) and needs nothing beside it
            if (zone != Zone.Tip) V.MizuchiHit(at, d, body ? strong ? .6f : .42f : strong ? .82f : .55f, strong && !body, Floor);
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            _jet?.Rush();
            _jet?.Choke(.25f);
            bool heavy = info.w.heavy || info.w.launch || info.w.knockdown;
            Vector2 d = Way(dir);
            V.MizuchiFlash(at, MizuchiWater.Perp(d), heavy ? .42f : .3f);
            V.MizuchiGuarded(at, d, info.w.sword ? .62f : .45f, heavy, Floor);
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            // it stands nearly upright, whatever way the blades crossed
            Vector2 d = new Vector2(Mathf.Abs(toward.x) > .15f ? Mathf.Sign(toward.x) : Facing, Mathf.Clamp(toward.y, -.3f, .3f)).normalized;
            float size = perfect ? .82f : .62f;
            // between the two of them, clear of his own body: the blades cross close to it
            float ahead = Mathf.Max((at.x - X) * Mathf.Sign(d.x) - size * .14f, .62f);
            Vector2 foot = new(X + Mathf.Sign(d.x) * ahead, at.y);
            foot.y = Mathf.Max(foot.y, Floor + size * .8f);
            V.MizuchiParry(foot, d, size, perfect, Floor);
            V.MizuchiFlash(at, MizuchiWater.Perp(d), perfect ? .72f : .46f);
            if (perfect) V.MizuchiTip(foot + d * (size * .3f), -d, .62f, Floor);         // and a crown on its face, open at the one who struck
            return true;
        }

        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            if (trait != "tip") return false;
            bool dragon = Kage.move is { id: Piercer };         // the dragon comes first there: the crown stands smaller, and behind it
            V.MizuchiTip(at, Way(dir), !dragon && Kage.move is { } m && m.hits.Exists(static w => w.heavy || w.launch) ? .9f : .7f, Floor, dragon);
            return true;
        }

        // =====================================================================================
        //  HIS FEET
        // =====================================================================================
        public override bool Dash(int frame, float dir, bool grounded)
        {
            if (!grounded)
            {
                if (_air == null || _air.Shut || frame == 0) _air = V.MizuchiSweep(.10f, dir, Floor, 1.1f);
                return true;
            }
            if (_bow == null || frame == 0 || _bow.Dir * dir < 0f) _bow = V.MizuchiBowWave(dir, .34f, Floor);
            return true;
        }

        public override void Step(Vector2 at, float weight) => V.MizuchiFoot(at, weight, Floor);

        // =====================================================================================
        //  THE FINISHERS
        // =====================================================================================
        public override bool Finisher(string finisherId, int blow, bool last, Vector2 at, Vector2 dir)
        {
            Vector2 d = dir.sqrMagnitude > 1e-4f ? dir.normalized : new Vector2(Facing, 0f);
            bool grave = finisherId == SpriteClips.FinisherSpearImpale;
            if (last)
            {
                V.MizuchiFlash(at, grave ? Vector2.down : d, 1f);
                V.MizuchiHit(at, grave ? Vector2.down : d, grave ? .7f : 1f, true, Floor);
                if (grave) V.MizuchiGrave(Kage, new Vector2(at.x, Floor), Floor);
                else V.MizuchiTip(at, d, 1.15f, Floor);
                return true;
            }
            if (grave && blow == StompBlow)
            {
                Vector2 foot = new(Kage.Pos.x + Facing * .42f, Floor);
                V.MizuchiFoot(foot, 1.1f, Floor);
                V.MizuchiStomp(foot.x, Floor, .24f);
                V.MizuchiHit(at, d, .5f, false, Floor);
                return true;
            }
            _jet?.Rush();
            bool pierced = grave && blow == PierceBlow;
            V.MizuchiFlash(at, d, grave ? .7f : .46f);
            V.MizuchiHit(at, d, grave ? .82f : .55f, grave, Floor);
            if (pierced) V.MizuchiTip(at, d, 1f, Floor);
            return true;
        }

        public override bool FinisherBeat(string finisherId, int beat, FinisherCue cues, Vector2 at)
        {
            if (finisherId != SpriteClips.FinisherSpearImpale)
            {
                if ((cues & (FinisherCue.Land | FinisherCue.Leap | FinisherCue.Dust)) == 0) return false;
                V.MizuchiFoot(Kage.Pos, .8f, Floor);
                return true;
            }
            switch (beat)
            {
                case FlourishBeat:                      // the spear whipped up overhead
                    Ribbon(.15f, -1, 0f, 1f);
                    return true;
                case PlantBeat:                         // its point goes into the deck
                    V.MizuchiFoot(new Vector2(Weapon(1f).x, Floor), .9f, Floor);
                    return true;
                case LeapBeat:
                case LandBeat:
                    V.MizuchiFoot(Kage.Pos, 1f, Floor);
                    return true;
                default:
                    return false;
            }
        }

        // A finisher has no hit windows: its strokes begin with the strikes of its drawing.
        void PaintFinisher()
        {
            var sprites = Kage.Sprites;
            if (sprites == null || Kage.state != FState.Attack || Kage.move == null || !Finishers.IsFinisher(Kage.move.id)) { _entry = -1; return; }
            if (_entry != Kage.StateEntries) (_entry, _painted) = (Kage.StateEntries, 0);
            var clip = sprites.Clip;
            if (clip.strikes == null) return;
            for (; _painted < clip.strikes.Length && sprites.Exposure >= clip.strikes[_painted]; _painted++)
            {
                bool grave = clip.id == SpriteClips.FinisherSpearImpale;
                _ribbon?.Close();
                _held = false;
                if (grave && _painted == PierceBlow)
                {
                    _jet = V.MizuchiThrust(Weapon(0f), Weapon(1f), .15f, 1.25f, true, Facing, Floor);
                    _shaft = Weapon(1f) - Weapon(0f);
                    _held = true;
                }
                else Ribbon(!grave || _painted == StompBlow ? .12f : _painted == DiveBlow ? .17f : .26f, _painted, 1f, .95f);
            }
            // the jet lets go of the point two drawn frames after its strike
            if (_held && _painted > 0 && sprites.Exposure >= clip.strikes[_painted - 1] + 2) _held = false;
        }

        // =====================================================================================
        //  EACH PICTURE
        // =====================================================================================
        public override void Tick(float dt, float real)
        {
            PaintFinisher();
            _dragon?.Tick(dt, real);
            if (_held) _jet?.Hold(Weapon(0f), Weapon(1f));
            if (_ribbon != null) Follow(dt);
            // the dash moves on in the fight's frames, the wave with every picture of it
            if (_bow != null)
            {
                if (Kage.state == FState.Dash && Kage.Grounded) _bow.Drive(X + _bow.Dir * .5f);
                else _bow = null;
            }
            if (_air != null)
            {
                if (Kage.state == FState.Dash && !Kage.Grounded)
                    _air.Push(Kage.Pos + Vector2.up * 1.1f, At(SpritePoint.FootR, Kage.Pos + Vector2.up * .15f), _air.Clock + dt);
                else { _air.Close(); _air = null; }
            }
        }

        float X => Kage.Sprites != null ? Kage.Sprites.X : Kage.Pos.x;

        /// <summary>
        /// Begins a ribbon with strike <paramref name="strike"/> of the drawing (-1: with the drawing on show), <paramref name="lead"/> exposures ahead of it, so the cut that led up to
        /// the blow is there on its first frame.
        /// </summary>
        void Ribbon(float width, int strike, float lead, float life)
        {
            _ribbon = V.MizuchiSweep(width, Facing, Floor, life / Mathf.Clamp(Kage.PlaybackRate, .5f, 1.5f));
            (_strike, _lead, _fresh) = (strike, lead, true);
        }

        // Gives the ribbon every drawing of the cut since the last picture, however slow the screen is. They are 45 a second.
        void Follow(float dt)
        {
            const float Drawing = 1f / 45f;
            if (_ribbon.Shut) { _ribbon = null; return; }
            float now = _fresh ? 0f : _ribbon.Clock + dt;
            var sprites = Kage.Sprites;
            if (sprites == null)
            {
                _ribbon.Push(Weapon(0f), Weapon(1f), now);
                _fresh = false;
                return;
            }
            var clip = sprites.Clip;
            Vector2 feet = sprites.Stands;
            if (_fresh)
            {
                bool strikes = _strike >= 0 && clip.strikes is { Length: > 0 };
                int strike = strikes ? clip.strikes[Mathf.Min(_strike, clip.strikes.Length - 1)] : (int)sprites.Exposure;
                (_clip, _feet, _fresh) = (clip, feet, false);
                _limb = clip.Unarmed || clip.ByLimb(strike);
                _slot = (strikes ? clip.Slot(Mathf.Max(0f, strike - _lead)) : clip.Slot(sprites.Exposure)) - 1;
            }
            if (clip != _clip) { _ribbon.Close(); return; }
            int end = clip.Slot(sprites.Exposure), first = _slot;
            float facing = sprites.Facing, scale = sprites.Scale;
            for (int slot = first + 1; slot <= end; slot++)
            {
                var image = clip.images[clip.drawings[slot]];
                Vector2 at = end - first <= 1 ? feet : Vector2.Lerp(_feet, feet, (slot - first) / (float)(end - first));
                _ribbon.Push(SpriteFighterView.Anchor(clip, _limb ? image.pivot : image.Blade_Hilt, at, facing, scale),
                    SpriteFighterView.Anchor(clip, _limb ? image.contact : image.Blade_Tip, at, facing, scale), now - (end - slot) * Drawing);
            }
            if (end > _slot) _slot = end;
            _feet = feet;
        }
    }
}
