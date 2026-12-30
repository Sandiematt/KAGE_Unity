using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Onikiri, the demon's cleaver, in a fight (docs/weapon-vfx/onikiri.md): all weight. The iron in its fuller runs hot as a blow is gathered, the swing is a slab of heat that breaks into
    /// slag, and the deck answers: a downward blow splits it at once, and only where a heavy blow has landed do two or three ember tusks tear out of it, as the hit-stop lets go. The heat
    /// is in the ground and in the edge, never round him.
    /// </summary>
    public sealed class OnikiriFx : WeaponFx
    {
        public override string WeaponId => "onikiri";

        /// <summary>How the blade goes in a move, and how hard the deck is struck by it (0 not at all to 1).</summary>
        readonly struct Way
        {
            public readonly bool rises, level, heavy;
            public readonly float slam, length;
            public Way(bool heavy, float length, float slam = 0f, bool rises = false, bool level = false) => (this.heavy, this.length, this.slam, this.rises, this.level) = (heavy, length, slam, rises, level);
        }

        static bool WayOf(MoveDef move, out Way way)
        {
            switch (move?.id)
            {
                case "cleaver.hack": case "cleaver.stepHack": way = new Way(false, 1.7f, .3f); return true;
                case "cleaver.airChop": way = new Way(false, 1.7f, .3f); return true;
                case "cleaver.hack2": way = new Way(false, 1.7f, rises: true); return true;
                case "cleaver.lowHack": way = new Way(false, 1.5f, level: true); return true;
                case "cleaver.overhead": way = new Way(true, 3f, 1f); return true;
                case "cleaver.airPlunge": way = new Way(true, 2.8f, .9f); return true;
                case "cleaver.hew": way = new Way(true, 2.6f, .75f); return true;
                case "cleaver.counterHack": way = new Way(true, 2.6f, .65f); return true;
                case "cleaver.sweep": way = new Way(true, 2.6f, rises: true); return true;
                case "cleaver.slam": way = new Way(true, 2.9f, rises: true); return true;
                case "cleaver.charge": way = new Way(true, 2.4f, level: true); return true;
            }
            way = default;
            if (move == null || !move.id.StartsWith("cleaver.") || !HasBlade(move, out bool heavy)) return false;
            way = new Way(heavy, heavy ? 2.4f : 1.6f);
            return true;
        }

        static bool HasBlade(MoveDef move, out bool heavy)
        {
            heavy = false;
            bool blade = false;
            foreach (var w in move.hits)
                if (w.sword && w.points != null && System.Array.IndexOf(w.points, HitPoint.Blade) >= 0) { blade = true; heavy |= w.heavy || w.launch || w.knockdown; }
            return blade;
        }

        // Molten spatter out of the split deck, and the chips of a parry. They lie over effects that are whole without them, and play only in the game.
        const string Spatter = "VFX_Kage_Onikiri_Erupt", Curtain = "VFX_Kage_Onikiri_Clang";
        const string Gouge = "cleaver.slam", Wall = "cleaver.counterGuard", Riposte = "cleaver.counterHack";

        Vfx.OnikiriBout _bout;
        OnikiriSlab _slab;
        OnikiriFurrow _furrow, _skid;
        OnikiriEdge _edge;
        MoveDef _move;                  // whose slab it is, and the state it was entered in: the same move twice running is two swings
        int _entry = -1, _slot = -1, _sparked = -1, _dashed = -1;
        bool _split;                    // the deck has been struck in this move
        Vector2 _tip, _blow;            // the drawn point in the live blow, and the way it goes

        float Deck => Kage.Grounded || Kage.rig == null ? Kage.Pos.y : Kage.rig.groundY;

        // =========================================================================================== a move

        public override bool OwnStroke(MoveDef move) => WayOf(move, out _);
        public override bool SwingsExecutions => true;

        public override void MoveStart(MoveDef move)
        {
            Begin(move);
            if (move?.id == Wall)
            {
                // the blade is a wall, and the deck bares its teeth before it
                Vector2 foot = At(SpritePoint.FootR, Kage.Pos + new Vector2(.28f * Facing, 0f)), other = At(SpritePoint.FootL, foot);
                float lead = Mathf.Max(foot.x * Facing, other.x * Facing) * Facing;
                var kage = Kage;
                V.OnikiriFangs(new Vector2(lead, Deck), Facing, () => kage != null && kage.IsAttacking && kage.move == move && kage.moveFrame <= move.counterTo);
            }
            else if (move?.id == Riposte) V.OnikiriThud(new Vector2(Kage.Pos.x - .1f * Facing, Deck), .8f, -.5f * Facing);
        }

        void Begin(MoveDef move)
        {
            if (_move == move && _entry == Kage.StateEntries) return;
            Close();
            (_move, _entry, _slot, _sparked, _split) = (move, Kage.StateEntries, -1, -1, false);
            (_tip, _blow) = (Vector2.zero, Vector2.zero);
            _bout = new Vfx.OnikiriBout();
            if (!WayOf(move, out var way) && move?.id != Wall) return;
            _edge = new OnikiriEdge { kage = Kage, side = (way.rises ? 1f : -1f) * Facing, deck = Deck };
            V.OnikiriGather(_edge);
        }

        void Close()
        {
            if (_slab != null) _slab.closed = true;
            if (_furrow != null) _furrow.closed = true;
            if (_edge != null) _edge.over = true;
            (_slab, _furrow, _edge) = (null, null, null);
        }

        public override void MoveEnd(MoveDef move, bool cut)
        {
            if (cut && _bout != null) _bout.cut = true;
            // a chop out of the air ends as his feet touch, sometimes a frame before the blade does
            if (!cut && !_split && move != null && move.airborne && Kage.Grounded && move.hits.Count > 0 && Kage.moveFrame >= move.hits[0].from && WayOf(move, out var way) && way.slam > 0f)
                Split(Kage.Pos.x + 1.45f * Facing, way);
            Close();
            _move = null;
        }

        public override void Unequip()
        {
            if (_bout != null) _bout.cut = true;
            Close();
            CloseSkid();
            _move = null;
        }

        /// <summary>After his picture is drawn, in a hit-stop too: everything on the blade hangs on that picture.</summary>
        public override void Tick(float dt, float real)
        {
            if (Kage.state != FState.Dash) CloseSkid();
            if (!Kage.IsAttacking) { if (_move != null) { Close(); _move = null; } return; }
            Begin(Kage.move);
            Follow();
        }

        // =========================================================================================== the blade

        /// <summary>Everything that hangs on the drawn blade, up to the drawing the fight has reached: the heat, what runs off it, the slab, the furrow, and the deck it strikes.</summary>
        void Follow()
        {
            var move = Kage.IsAttacking ? Kage.move : null;
            if (move == null || V == null) return;
            Begin(move);
            if (move.id == Wall && _edge != null) { _edge.heat = Mathf.Clamp01(Kage.moveFrame / 6f) * (Kage.moveFrame <= move.counterTo ? 1f : 0f); return; }
            if (!WayOf(move, out var way) || move.hits.Count == 0) return;
            HitWindow blow = null;
            foreach (var w in move.hits) if (w.sword && Kage.moveFrame <= w.to) { blow = w; break; }
            Gather(move, blow);
            if (blow == null) { if (_slab != null) _slab.closed = true; return; }

            var view = Kage.Sprites;
            if (view == null)
            {
                if (Kage.moveFrame >= blow.from - 3) Cut(way, Weapon(0f), Weapon(1f), 0f);
                Struck(way, blow);
                return;
            }
            var (clip, exposure) = view.Shows(move);
            int strike = -1;
            foreach (int s in clip.strikes) if (exposure < s + 2) { strike = s; break; }
            if (strike < 0 || clip.Unarmed) return;
            int first = clip.Slot(Mathf.Max(0f, strike - 1.2f)), slot = clip.Slot(exposure);
            if (slot >= first)
            {
                for (int s = Mathf.Max(first, _slot + 1); s <= slot; s++)
                {
                    var image = clip.images[clip.drawings[s]];
                    if (image.Blade_Hilt is not { Length: 2 } || image.Blade_Tip is not { Length: 2 }) continue;
                    Cut(way, SpriteFighterView.Anchor(clip, image.Blade_Hilt, view.Stands, view.Facing, view.Scale), SpriteFighterView.Anchor(clip, image.Blade_Tip, view.Stands, view.Facing, view.Scale), (slot - s) / 90f);
                }
                _slot = Mathf.Max(_slot, slot);
            }
            Struck(way, blow);
        }

        void Cut(in Way way, Vector2 grip, Vector2 tip, float ago)
        {
            if (_slab == null)
            {
                _slab = new OnikiriSlab(way.heavy, way.length, Deck + .02f, _bout);
                V.OnikiriPaint(_slab);
            }
            _slab.Add(grip, tip, ago);
        }

        /// <summary>The windup: the fuller fills with molten iron from the guard to the point. The uppercut's pours, and tears the deck open.</summary>
        void Gather(MoveDef move, HitWindow blow)
        {
            if (_edge == null) return;
            int frame = Kage.moveFrame, from = blow?.from ?? 0;
            bool gathering = blow != null && frame < from;
            _edge.heat = gathering ? Mathf.Clamp01(frame / Mathf.Max(1f, from * .85f)) : Mathf.MoveTowards(_edge.heat, 0f, .12f);
            _edge.deck = Deck;
            if (move.id == Gouge) Drag(frame, from, gathering);
        }

        // The drawn blade hangs behind him, comes down and passes a hand's breadth over the deck: slag pours from its corner first, then the heat bites and the furrow opens under it.
        void Drag(int frame, int from, bool gathering)
        {
            if (!gathering)
            {
                _edge.pour = _edge.bite = 0f;
                if (_furrow != null) { _furrow.Add(Weapon(1f).x); _furrow.closed = true; _furrow = null; }
                return;
            }
            Vector2 tip = Weapon(1f);
            float near = Mathf.InverseLerp(.72f, .42f, tip.y - Deck);
            _edge.pour = .034f * Vfx.Ramp(8f, 16f, frame) * (1f - near);
            _edge.bite = near * Vfx.Ramp(16f, 20f, frame);
            if (_edge.bite > .3f)
            {
                if (_furrow == null)
                {
                    _furrow = new OnikiriFurrow(Deck, .075f, .8f, _bout);
                    V.OnikiriPaint(_furrow);
                }
                _furrow.Add(tip.x);
            }
            int beat = frame < 20 ? frame / 3 : 20 + frame;
            if (frame < 10 || beat == _sparked) return;
            _sparked = beat;
            Vector2 at = new(tip.x + .04f * Facing, Deck + .03f);
            bool bites = frame >= 20;
            V.OnikiriStreaks(at, bites ? 8 : 5, (bites ? -5.5f : -3.2f) * Facing, bites ? .4f : 1.2f, 3.4f, bites ? .30f : .24f, Deck);
            if (bites) V.OnikiriShards(at, 2, .04f, new Vector2(-2.6f * Facing, 2.6f), .6f, .8f, Deck, .45f, Vector2.zero, _bout, false);
        }

        /// <summary>A falling blade reaches the deck: it splits under the corner, once a move, whether the blow met anybody or not.</summary>
        void Struck(in Way way, HitWindow blow)
        {
            if (_split || way.slam <= 0f || Kage.moveFrame < blow.from) return;
            Vector2 tip = Weapon(1f);
            if (tip.y - Deck <= Touches) Split(tip.x - .06f * Facing, way);
        }

        /// <summary>The drawn point is on the thick end of a broad blade: this far over the deck, its corner is in it.</summary>
        const float Touches = .30f;

        void Split(float x, in Way way)
        {
            _split = true;
            Vector2 at = new(x, Deck);
            float s = way.slam;
            if (!way.heavy)
            {
                V.OnikiriCracks(at, .26f, .14f, .45f, Facing, real: false);
                V.OnikiriShards(at + Vector2.up * .03f, 3, .035f, new Vector2(.4f * Facing, 2.2f), .6f, .8f, Deck, .35f, Vector2.zero, _bout, false);
                return;
            }
            V.OnikiriCracks(at, .95f * Mathf.Lerp(.55f, 1f, s), .5f * Mathf.Lerp(.55f, 1f, s), .7f + .3f * s, Facing, .2f * s);
            V.OnikiriShards(at + Vector2.up * .05f, 5 + Mathf.RoundToInt(4f * s), .07f, new Vector2(1.2f * Facing, 3.4f), 1.6f, 1.4f, Deck, .6f, Vector2.zero, _bout, false);
            V.OnikiriThud(at, .9f + .5f * s, .25f * Facing);
        }

        // The fight tells of a blow before the frame is drawn: only where it is and the way it goes is kept, for the contact. The slab follows the picture (Tick).
        public override void Swing(in SwingFx s) => (_tip, _blow) = (s.tip, s.dir);
        public override void SwingFrame(in SwingFx s) => (_tip, _blow) = (s.tip, s.dir);

        public override void SwingEnd(in SwingFx s, bool landed)
        {
            if (_slab != null) _slab.closed = true;
        }

        /// <summary>The shared dust, ghosts and glint written on his moves: he has his own, and nothing that heavy leaves a ghost.</summary>
        public override bool MoveFx(FxKind kind, MoveDef move, int frame, Vector2 at)
        {
            switch (kind)
            {
                case FxKind.Dust: V.OnikiriThud(new Vector2(at.x, Deck), WayOf(move, out var way) && way.heavy ? .95f : .6f, -.3f * Facing); return true;
                case FxKind.AfterImage: case FxKind.Glint: case FxKind.SlashLine: return WayOf(move, out _) || move?.id == Wall;
            }
            return false;
        }

        /// <summary>The drag's cue: the windup draws it (<see cref="Drag"/>), drawing by drawing.</summary>
        public override bool Cue(string id, Vector2 at, in CueArgs args) => id == WeaponCues.OnikiriSparkDragCue;

        // =========================================================================================== contacts

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            if (info.origin != HitOrigin.Melee || info.w == null) return false;
            bool heavy = info.w.heavy || info.w.launch || info.w.knockdown;
            float big = strong && !heavy ? 1.25f : 1f;
            if (!info.w.sword)
            {
                // a boot or a fist: blunt, and no fire in it but what it knocks off the iron he carries
                V.OnikiriStar(at, heavy ? .30f : .20f * big, .10f);
                V.OnikiriShards(at, heavy ? 6 : 3, heavy ? .05f : .035f, new Vector2(dir.x * 2.2f, 1f), .7f, 1f, Deck, .4f, new Vector2(.08f, .08f), _bout, false);
                if (heavy) V.OnikiriThud(new Vector2(Kage.Pos.x, Deck), 1f, -.4f * Facing);
                return true;
            }
            Vector2 blow = _blow != Vector2.zero ? _blow : dir;
            // the blow is counted somewhere along the blade: the block lies further out on it, in the foe
            if (_tip != Vector2.zero) at.x += Mathf.Clamp((_tip.x - at.x) * Facing * .6f, 0f, .42f) * Facing;
            V.OnikiriCleft(at, blow, heavy ? .86f : .52f * big, heavy ? .17f : .085f * big, heavy ? .26f : .18f);
            V.OnikiriShards(at, heavy ? 9 : Mathf.RoundToInt(4 * big), heavy ? .07f : .045f, new Vector2(blow.x * 2.4f, blow.y * 2f + 1f), 1f, 1.2f, Deck, heavy ? .55f : .4f, Vector2.zero, _bout, false);
            if (heavy && at.y - Deck < 2.3f) Erupt(at.x);
            return true;
        }

        /// <summary>The deck under the foe gives way to a heavy blow, and the tusks come out of it as the hit-stop ends: one after another, in the way the blade went.</summary>
        void Erupt(float x)
        {
            WayOf(Kage.move, out var way);
            float f = Facing;
            Vector2 At(float ahead) => new(x + ahead * f, Deck);
            WeaponAccents.Play(Spatter, At(.1f), way.rises || way.slam > .7f ? 1f : .8f, f, owner: Kage);
            if (way.slam > 0f)
            {
                float s = Mathf.Lerp(.72f, 1f, way.slam);
                if (!_split && _tip != Vector2.zero && _tip.y - Deck <= Touches) Split(_tip.x - .06f * f, way);
                else if (!_split)
                {
                    _split = true;
                    V.OnikiriCracks(At(0f), .62f * s, .34f * s, .8f, f);
                }
                V.OnikiriTusk(At(.12f), 1.45f * s, .165f, .12f * f, .03f, false, _bout);
                V.OnikiriTusk(At(-.27f), 1.0f * s, .125f, -.30f * f, .08f, true, _bout);
                if (way.slam > .7f) V.OnikiriTusk(At(.60f), .85f, .11f, .42f * f, .13f, true, _bout);
                return;
            }
            _split = true;
            V.OnikiriCracks(At(0f), way.rises ? .7f : .62f, way.rises ? .36f : .30f, .85f, f);
            if (way.rises)
            {
                bool full = Kage.move?.id == Gouge;
                V.OnikiriTusk(At(.05f), full ? 1.65f : 1.4f, .165f, .10f * f, .02f, false, _bout);
                V.OnikiriTusk(At(.45f), full ? 1.2f : .95f, .13f, .34f * f, .06f, true, _bout);
                if (full) V.OnikiriTusk(At(-.35f), .9f, .12f, -.28f * f, .10f, true, _bout);
                return;
            }
            V.OnikiriTusk(At(0f), 1.15f, .145f, .30f * f, .02f, false, _bout);
            V.OnikiriTusk(At(.46f), .9f, .12f, .48f * f, .07f, true, _bout);
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            if (info.origin != HitOrigin.Melee || info.w == null) return false;
            bool heavy = info.w.heavy || info.w.launch || info.w.knockdown;
            // the blade's own guarded blow is a crush, whose plates and shards come with the trait
            V.OnikiriStar(at, info.w.sword ? heavy ? .38f : .28f : .20f, .10f);
            if (info.w.sword) return true;
            V.OnikiriGuard(at, new Vector2(Facing, 0f), .30f, false, Deck, .24f);
            V.OnikiriShards(at, 3, .035f, new Vector2(-.8f * Facing, .6f), .6f, .8f, Deck, .4f, new Vector2(.06f, .1f), _bout, true);
            return true;
        }

        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            if (trait == "quake")
            {
                // the uppercut leaves the deck where its furrow ends. Under a foe it has struck the deck is open already
                if (!_split) V.OnikiriCracks(new Vector2(at.x, Deck), .46f, .24f, .6f, Facing, .10f);
                V.OnikiriThud(new Vector2(at.x, Deck), 1.1f, .3f * Facing);
                return _split = true;
            }
            if (trait != "crush") return false;
            var blow = new Vector2(dir.x != 0f ? Mathf.Sign(dir.x) : Facing, 0f);
            V.OnikiriGuard(at, blow, .40f, true, Deck, .42f);
            V.OnikiriShards(at, 12, .075f, blow * 3f + new Vector2(0f, 1.2f), 1.2f, 2.2f, Deck, .6f, new Vector2(.05f, .18f), _bout, true, .03f);
            return true;
        }

        /// <summary>
        /// Iron on iron. He does not give: the blow goes through him into the deck, a breath after the star, and the shards fall straight down. The star stands where the irons meet, before
        /// his blade and on the attacker's side of it, clear of his head.
        /// </summary>
        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            const float Down = .05f;
            float way = Mathf.Abs(toward.x) > .01f ? Mathf.Sign(toward.x) : Facing;
            Vector2 blade = Weapon(.3f);
            float ahead = Mathf.Clamp((blade.x - Kage.Pos.x) * way + .28f, .62f, .85f);
            at = new Vector2(Kage.Pos.x + ahead * way, Mathf.Clamp(at.y, Deck + .95f, Deck + 1.25f));
            WeaponAccents.Play(Curtain, at, perfect ? 1.1f : .9f, way, owner: Kage, real: true);
            var deck = new Vector2(Kage.Pos.x + .28f * way, Deck);
            V.OnikiriStar(at, perfect ? .40f : .30f, perfect ? .18f : .14f, new Vector2(-way, 0f));
            V.OnikiriShards(at, perfect ? 14 : 8, perfect ? .075f : .06f, new Vector2(0f, .4f), .12f, .3f, Deck, perfect ? .75f : .62f, perfect ? new Vector2(.32f, .26f) : new Vector2(.22f, .20f), null, true, .02f);
            if (perfect) V.OnikiriCleft(at, new Vector2(way, 0f), .80f, .10f, .28f);
            V.OnikiriCracks(deck, perfect ? .62f : .34f, perfect ? .36f : .20f, perfect ? .8f : .55f, way, perfect ? .15f : 0f, Down);
            V.OnikiriThud(deck, perfect ? 1.2f : .8f, 0f, Down, true);
            return true;
        }

        // =========================================================================================== his feet

        public override bool Dash(int frame, float dir, bool grounded)
        {
            float way = dir != 0f ? Mathf.Sign(dir) : Facing;
            bool first = _dashed < 0 || frame < _dashed;
            _dashed = frame;
            if (!grounded)
            {
                CloseSkid();
                // nothing to push off from: he kicks slag loose, and it falls where he was
                if (first) V.OnikiriShards(Kage.Pos + new Vector2(-.1f * way, .25f), 4, .05f, new Vector2(-1.2f * way, .2f), .4f, .5f, Kage.rig != null ? Kage.rig.groundY : Deck, .6f, new Vector2(.12f, .2f), null, false);
                return true;
            }
            float x = Kage.Pos.x - .20f * way;
            if (_skid == null)
            {
                _skid = new OnikiriFurrow(Deck, .030f, .42f, null);
                V.OnikiriPaint(_skid);
                V.OnikiriThud(new Vector2(x, Deck), 1.1f, -.6f * way);
                V.OnikiriStreaks(new Vector2(x, Deck + .03f), 5, -3.4f * way, .6f, 2.2f, .24f, Deck);
            }
            _skid.Add(x);
            if (frame > 0 && frame % 7 == 0)
            {
                V.OnikiriThud(new Vector2(x, Deck), .7f, -.5f * way);
                V.OnikiriStreaks(new Vector2(x, Deck + .03f), 2, -2.4f * way, .6f, 1.8f, .2f, Deck);
            }
            return true;
        }

        void CloseSkid()
        {
            _dashed = -1;
            if (_skid == null) return;
            _skid.closed = true;
            _skid = null;
        }

        public override bool OwnSteps => true;

        public override void Step(Vector2 at, float weight)
        {
            weight = Mathf.Clamp01(weight);
            var deck = new Vector2(at.x, Deck);
            V.OnikiriThud(deck, Mathf.Lerp(.55f, 1.35f, weight));
            V.OnikiriStreaks(deck + Vector2.up * .02f, weight > .6f ? 4 : 2, -1.6f * Facing, .8f, 2f, .22f, Deck);
            if (weight > .75f) V.OnikiriCracks(deck, .30f, .16f, .45f, Facing, real: false);
        }

        // =========================================================================================== the finisher

        /// <summary>
        /// He finishes with his hands and boots, and the deck keeps the count: every blow opens the same place a little further, and the last lets out what has gathered under it.
        /// </summary>
        public override bool Finisher(string finisherId, int blow, bool last, Vector2 at, Vector2 dir)
        {
            float way = dir.x != 0f ? Mathf.Sign(dir.x) : Facing, more = Mathf.Min(blow, 5);
            var deck = new Vector2(at.x, Deck);
            if (!last)
            {
                V.OnikiriCleft(at, new Vector2(way, .25f * (blow % 2 == 0 ? 1f : -1f)), .46f + .05f * more, .085f + .01f * more, .20f);
                V.OnikiriShards(at, 4 + (int)more, .045f, new Vector2(1.6f * way, 1.4f), .9f, 1f, Deck, .45f, new Vector2(.05f, .08f), null, false);
                V.OnikiriCracks(deck, .30f + .13f * more, .15f + .06f * more, .75f, way, more > 1f ? .08f + .02f * more : 0f);
                V.OnikiriThud(new Vector2(Kage.Pos.x + .3f * Facing, Deck), .6f + .1f * more, .3f * way);
                return true;
            }
            V.OnikiriCleft(at, new Vector2(way * .5f, 1f), 1.1f, .20f, .32f);
            V.OnikiriStar(at, .46f, .16f);
            V.OnikiriShards(at, 14, .085f, new Vector2(2.4f * way, 3f), 1.4f, 1.8f, Deck, .8f, new Vector2(.08f, .12f), null, false);
            V.OnikiriCracks(deck, 1.15f, .58f, 1.25f, way, .24f);
            V.OnikiriThud(deck, 1.6f, 0f);
            WeaponAccents.Play(Spatter, deck, 1.25f, way, owner: Kage);
            V.OnikiriTusk(deck + new Vector2(.08f * way, 0f), 1.75f, .185f, .12f * way, .02f, false, null);
            V.OnikiriTusk(deck + new Vector2(-.30f * way, 0f), 1.15f, .135f, -.24f * way, .09f, false, null);
            V.OnikiriTusk(deck + new Vector2(.62f * way, 0f), 1.3f, .14f, .40f * way, .15f, true, null);
            return true;
        }

        /// <summary>His boots between the blows: a leap and a step are a thud, and where he comes down the deck gives.</summary>
        public override bool FinisherBeat(string finisherId, int beat, FinisherCue cues, Vector2 at)
        {
            bool lands = (cues & (FinisherCue.Land | FinisherCue.Stomp)) != 0;
            if (!lands && (cues & (FinisherCue.Dust | FinisherCue.Leap)) == 0) return false;
            var deck = new Vector2(Kage.Pos.x + .2f * Facing, Deck);
            V.OnikiriThud(deck, lands ? 1.35f : .85f);
            V.OnikiriStreaks(deck + Vector2.up * .02f, lands ? 4 : 2, -1.6f * Facing, .8f, 2f, .22f, Deck);
            if (lands) V.OnikiriCracks(deck, .34f, .18f, .5f, Facing, real: false);
            return true;
        }
    }
}
