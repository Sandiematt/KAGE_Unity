using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Bare hands in a fight (docs/weapon-vfx/fists.md): when each shape of <c>Vfx.Fists.cs</c> is drawn. Also for a weapon that is broken or left in a foe.
    /// Everything a move puts into the air hangs on one <see cref="Vfx.FistsBreath"/>, so breaking the move off takes it away in 8 frames.
    /// </summary>
    public sealed class FistsFx : WeaponFx
    {
        public override string WeaponId => "fists";

        /// <summary>What a blow is made of: it decides the shape that leaves him, and how large.</summary>
        enum Blow { Fist, Palm, Kick, Stomp }

        Vfx.FistsBreath _air, _before;      // of the move he is in, and of the one before it
        MoveDef _move;
        float _clock;                       // the move's time at the last frame, for the beats no hook tells of
        int _wave;                          // the frame of a long window that sent the last small plate
        Vector2 _way;                       // of the last swing, for its contact: the drawing's, zero before a move's first

        Vfx.FistsBreath Air => _air ??= Fresh();
        Vfx.FistsBreath Fresh() => new() { Floor = Floor };
        static bool Is(MoveDef m, string id) => m != null && m.id == id;
        /// <summary>A stance that takes blows on crossed arms.</summary>
        static bool Guards(MoveDef m) => m != null && m.id is "fists.ironGuard" or "counterStance";

        // =====================================================================================
        //  WHAT KIND OF BLOW
        // =====================================================================================
        static (Blow blow, float size) Of(MoveDef move, HitWindow w, int index)
        {
            bool heavy = w != null && (w.heavy || w.launch || w.knockdown);
            switch (move?.id)
            {
                case "fists.quake": return (Blow.Stomp, 1.1f);
                case "groundPound": return (Blow.Stomp, 0.9f);
                case "kage.risingKnee": return index == 0 ? (Blow.Fist, 0.95f) : (Blow.Stomp, 1f);
                case "fists.shadowPalm": return (Blow.Palm, 1.3f);
                case "fists.risingPalm": return (Blow.Palm, 1.05f);
                case "push": return (Blow.Palm, 0.9f);              // the sole of his boot: as flat as a hand
                case "kage.turningKick": return (Blow.Palm, 1.2f);
                case "fists.haymaker": case "kage.bearClaw": return (Blow.Fist, 1.2f);
                case "kage.hookPunch": return (Blow.Fist, 0.92f);
                case "airKick": case "sweep": return (Blow.Kick, 0.9f);
            }
            if (Finishers.Kicks(w)) return (Blow.Kick, heavy ? 1.15f : 0.92f);
            return (Blow.Fist, heavy ? 1.12f : 0.74f);
        }

        /// <summary>He steps into it: the dust goes forward from his lead foot.</summary>
        static bool Lunges(MoveDef m, int index) => m != null && (m.id is "lunge" or "fists.lowHook" or "fists.haymaker" or "fists.fallingHammer" or "fists.shadowPalm" or
            "kage.hookPunch" or "kage.bearClaw" or "kage.turningKick" || m.id == "kage.quadFist" && index is 0 or 3);

        /// <summary>The floor under him: a jump's height is not in it.</summary>
        float Floor => Kage.Grounded || Kage.rig == null ? Kage.Pos.y : Kage.rig.groundY;

        /// <summary>Where he stands in the picture: a blow may slide the drawing off his body.</summary>
        float X => Kage.Sprites != null ? Kage.Sprites.X : Kage.Pos.x;

        /// <summary>His foot ahead or behind on the floor, by the drawing where it says.</summary>
        Vector2 Foot(bool ahead)
        {
            Vector2 plain = new(X + Facing * (ahead ? 0.38f : -0.34f), Floor);
            Vector2 r = At(SpritePoint.FootR, plain), l = At(SpritePoint.FootL, plain);
            float x = (r.x - l.x) * Facing > 0f == ahead ? r.x : l.x;
            return new Vector2(x, Floor);
        }

        // =====================================================================================
        //  THE MOVE
        // =====================================================================================
        public override bool OwnStroke(MoveDef move) => true;       // plates, not ink, for every blow of his body
        public override bool OwnFinisherStroke(string finisherId) => true;
        public override bool SwingsExecutions => true;

        public override void Equip() => Forget();
        public override void Unequip() => Forget();

        void Forget()
        {
            _air?.Clear();
            _before?.Clear();
            _air = _before = null;
            _move = null;
        }

        public override void MoveStart(MoveDef move)
        {
            Next(false);
            _move = move;
            _clock = 0f;
            _wave = 0;
            _way = Vector2.zero;
            if (move == null) return;
            var air = Air;
            if (Finishers.IsFinisher(move.id)) { DrawIn(move, air); return; }
            for (int i = 0; i < move.hits.Count; i++)
            {
                var w = move.hits[i];
                var (blow, size) = Of(move, w, i);
                bool heavy = (w.heavy || w.launch || blow == Blow.Stomp) && !Finishers.Kicks(w);        // the points close on a hand, not on a boot on the floor
                // a string's later blows have only the moment since the last one
                float since = i > 0 ? w.from - move.hits[i - 1].to : w.from;
                V.FistsDraw(Kage, air, () => Kage.IsAttacking && Kage.move == move ? w.from - Kage.MoveTime : 0f, 0.34f * Mathf.Lerp(0.8f, 1.25f, Mathf.InverseLerp(0.7f, 1.2f, size)), heavy, since);
            }
            if (!Kage.Grounded) return;
            // the rear foot takes his weight
            if (move.hits.Count > 0 && (move.hits[0].heavy || move.hits[0].launch)) V.FistsDust(Kage, Foot(false), -Facing, 0.38f, 3, 13f, air);
        }

        /// <summary>The ring that shuts on his limb before each blow of a finisher, timed by the drawing: its move has no hit windows.</summary>
        void DrawIn(MoveDef move, Vfx.FistsBreath air)
        {
            var sprites = Kage.Sprites;
            if (sprites == null || !sprites.Set.Clips.TryGetValue(move.id, out var clip) || clip.strikes == null) return;
            foreach (int strike in clip.strikes)
                V.FistsDraw(Kage, air, () => Kage.IsAttacking && Kage.move == move && Kage.Sprites is { } now ? (strike - now.Exposure) * 4f : 0f, 0.42f, false, 4f);
        }

        /// <summary>What comes now hangs on a breath of its own: one that was cut takes nothing new with it.</summary>
        void Next(bool cut)
        {
            if (_air == null) return;
            if (cut) _air.Cut(); else _air.End();
            _before?.Drop();
            _before = _air;
            _air = null;
        }

        public override void MoveEnd(MoveDef move, bool cut)
        {
            Next(cut);
            _move = null;
        }

        /// <summary>
        /// The dust a move is written with where no blow of it lands: a push off, the end of a slide. At a blow its swing has drawn it. The dark that gathers in the
        /// Shadow Palm is air drawn in: a ring that shuts on his hand again and again, tighter each time.
        /// </summary>
        public override bool MoveFx(FxKind kind, MoveDef move, int frame, Vector2 at)
        {
            if (kind == FxKind.ChargeDark)
            {
                if (frame % 3 == 1) V.FistsGather(Kage, Mathf.Lerp(0.5f, 0.3f, frame / 10f), 5f, Air);
                return true;
            }
            if (kind != FxKind.Dust) return false;
            if (move.isThrow || !Kage.Grounded) return true;
            foreach (var w in move.hits) if (frame >= w.from - 3 && frame <= w.to + 2) return true;
            bool back = move.id is "backflip";
            V.FistsDust(Kage, Foot(back), back ? Facing : -Facing, frame < 8 ? 0.6f : 0.42f, frame < 8 ? 5 : 3, 14f, Air);
            return true;
        }

        // =====================================================================================
        //  THE SWING
        // =====================================================================================
        public override void Swing(in SwingFx s)
        {
            var (blow, size) = Of(s.move, s.window, s.index);
            var dir = s.dir.sqrMagnitude > 1e-4f ? s.dir : new Vector2(s.facing, 0f);
            // a boot rises on its way in: its push goes more ahead than its path does, a flying kick's most of all
            if (Finishers.Kicks(s.window)) dir = (dir + new Vector2(s.facing * (s.move.airborne ? 1.6f : 0.7f), 0f)).normalized;
            _way = dir;
            bool level = Kage.Grounded;
            _wave = (int)Kage.MoveTime;
            switch (blow)
            {
                case Blow.Stomp:
                    V.FistsStomp(Kage, new Vector2(s.tip.x, Floor), size, Air);
                    return;
                case Blow.Palm:
                    V.FistsCone(s.tip, dir, s.facing, size * 1.15f, 2, s.heavy ? 18f : 13f, Air, 1.35f, s.heavy ? 1.2f : 1f);
                    break;
                case Blow.Kick:
                    // the horn lies along the shin, from the boot toward his knee
                    V.FistsShin(s.tip, dir, s.facing, size, Vector2.Dot(s.grip - s.tip, new Vector2(-dir.y, dir.x) * s.facing) > 0f ? 1f : -1f, s.heavy ? 15f : 11f, Air);
                    break;
                default:
                    V.FistsCone(s.tip, dir, s.facing, size, 3, s.heavy ? 17f : 9f, Air, 1f, s.heavy ? 1.35f : 1f);
                    break;
            }
            if (!level) return;
            if (Lunges(s.move, s.index)) V.FistsDust(Kage, Foot(true), s.facing, s.heavy ? 0.85f : 0.55f, s.heavy ? 6 : 4, s.heavy ? 20f : 14f, Air);
            else if (Is(s.move, "sweep")) V.FistsDust(Kage, new Vector2(s.tip.x, Floor), s.facing, 0.7f, 6, 16f, Air);
            else if (blow == Blow.Kick) V.FistsDust(Kage, new Vector2(X, Floor), 0f, 0.36f, 4, 14f, Air);
            else if (s.heavy) V.FistsDust(Kage, Foot(true), 0f, 0.5f, 4, 16f, Air);
        }

        /// <summary>A dive that stays live for half a second sheds a small plate now and then, so it doesn't fall silent.</summary>
        public override void SwingFrame(in SwingFx s)
        {
            if (s.window == null || s.window.to - s.window.from < 12 || Kage.Grounded) return;
            int now = (int)Kage.MoveTime;
            if (now - _wave < 6 || now >= s.window.to - 2) return;
            _wave = now;
            var dir = s.dir.sqrMagnitude > 1e-4f ? s.dir : new Vector2(s.facing, -0.5f);
            V.FistsCone(s.tip, dir, s.facing, 0.42f, 2, 8f, Air);
        }

        // =====================================================================================
        //  THE CONTACT
        // =====================================================================================
        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            if (info.origin != HitOrigin.Melee || info.w == null) return false;         // a kunai keeps its own
            var way = Along(info, dir);
            var (blow, size) = Of(_move ?? Kage.move, info.w, Mathf.Max(0, info.window));
            bool heavy = info.w.heavy || info.w.launch;
            var air = Air;
            // few and large on a heavy blow: its three stout plates, one star, one crack, the far half of the ring. A stomp has drawn its own star and cracks
            if (blow != Blow.Stomp)
            {
                V.FistsStar(at, way, Facing, blow == Blow.Palm ? 0.3f : heavy ? 0.42f : strong ? 0.36f : 0.3f, air);
                V.FistsRing(Kage, at, way, heavy ? 1f : strong ? 0.7f : 0.56f, heavy ? 12f : 8f, air, !heavy && !strong);
                if (strong) V.FistsCracks(at, way, Facing, heavy ? 1.05f : 0.6f, info.crit ? 2 : 1, 11f, air);
            }
            V.FistsChips(at, way, Facing, heavy ? 4 : 2, heavy ? 7.5f : 5f, heavy ? 26f : 15f, Floor, air);
            if (heavy) Grit(at, way, 0.85f);
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            if (info.origin != HitOrigin.Melee || info.w == null) return false;
            var way = Along(info, dir);
            bool heavy = info.w.heavy || info.w.launch;
            V.FistsSlap(at, way, Facing, heavy ? 0.9f : 0.66f, heavy ? 13f : 9f, Air);
            if (heavy) V.FistsCracks(at, way, Facing, 0.6f, 1, 9f, Air);
            return true;
        }

        /// <summary>The way of the swing that landed, as it was drawn; else the way the limb was travelling when it touched, else the blow's own.</summary>
        Vector2 Along(in HitInfo info, Vector2 dir)
        {
            if (_way != Vector2.zero) return _way;
            var way = info.hasStrikeGeometry && info.swingDir.sqrMagnitude > 0.25f ? info.swingDir : dir;
            return way.sqrMagnitude > 1e-4f ? way.normalized : new Vector2(Facing, 0f);
        }

        // =====================================================================================
        //  THE DEFENCE
        // =====================================================================================
        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            // the crossing lies on his own body and its normal may point anywhere: the clap is before his hands, toward the attacker
            float side = Mathf.Abs(toward.x) > 0.5f ? Mathf.Sign(toward.x) : Facing;
            Vector2 palm = new(X + side * 0.62f, Kage.Pos.y + Mathf.Clamp(at.y - Kage.Pos.y, 0.95f, 1.15f)), ahead = new(side, 0f);
            var air = Fresh();            // no move of his: nothing breaks it off
            V.FistsClap(palm, side, perfect ? 1.3f : 1f, perfect ? 3 : 2, perfect ? 16f : 12f, air);
            if (Kage.Grounded) V.FistsDust(Kage, Foot(false), -Facing, perfect ? 0.7f : 0.45f, perfect ? 6 : 4, perfect ? 18f : 14f, air);
            if (!perfect) return true;
            V.FistsEdgeLight(palm + ahead * 0.1f, ahead, side, 1f);
            V.FistsCracks(palm + ahead * 0.2f, ahead, side, 0.8f, 2, 12f, air);
            return true;
        }

        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            switch (trait)
            {
                case "quake":
                    // a fist driven into the floor has drawn it with its swing. Under any other blow the floor only answers: a disc, and dust to both sides
                    var move = _move ?? Kage.move;
                    for (int i = 0; move != null && i < move.hits.Count; i++)
                        if (Of(move, move.hits[i], i).blow == Blow.Stomp && Kage.MoveTime >= move.hits[i].from - 1f) return true;
                    if (move != null && move.isThrow) return true;
                    float wide = Mathf.Clamp(amount, 0.7f, 1.3f);
                    V.FistsFloorDisc(Kage, new Vector2(at.x, Floor), wide * 0.6f, 13f, Air, true);
                    V.FistsDust(Kage, new Vector2(at.x, Floor), 0f, wide * 0.8f, 6, 18f, Air);
                    return true;
                case "crush":
                    V.FistsSlap(at, dir, Facing, 1.05f, 13f, Air);
                    return true;
                case "riposte":
                    V.FistsBrace(Vfx.FistsLimb(Kage), Facing, 0.4f, 10f, Air);
                    return true;
            }
            return false;
        }

        // =====================================================================================
        //  THE FEET
        // =====================================================================================
        public override bool Dash(int frame, float dir, bool grounded)
        {
            float way = Mathf.Abs(dir) > 0.01f ? Mathf.Sign(dir) : Facing;
            if (frame == 0 && grounded) V.FistsDust(Kage, new Vector2(X - way * 0.2f, Floor), -way, 0.8f, 6, 16f);
            // plates of the air he has gone through, each smaller than the last
            if (frame % 3 == 1 && frame <= 7)
                V.FistsWake(Kage, new Vector2(X - way * 0.16f, Kage.Pos.y + 0.98f), way, frame == 1 ? 0.62f : frame == 4 ? 0.47f : 0.34f, 9f, null);
            return true;
        }

        /// <summary>The dust of every step and landing is drawn here.</summary>
        public override bool OwnSteps => true;

        public override void Step(Vector2 at, float weight)
        {
            float vx = Kage.rb != null ? Kage.rb.linearVelocity.x : 0f, back = Mathf.Abs(vx) > 0.2f ? -Mathf.Sign(vx) : -Facing;
            if (weight < 0.5f)
            {
                V.FistsDust(Kage, at, back, Mathf.Lerp(0.26f, 0.4f, weight * 2f), 3, 12f);
                return;
            }
            float hard = Mathf.InverseLerp(0.5f, 1f, weight);
            V.FistsDust(Kage, at, 0f, Mathf.Lerp(0.55f, 1f, hard), hard > 0.5f ? 8 : 6, Mathf.Lerp(14f, 18f, hard));
            if (weight >= 0.75f) V.FistsFloorDisc(Kage, at, Mathf.Lerp(0.5f, 0.8f, hard), 11f, null);
        }

        // =====================================================================================
        //  THE FINISHERS
        // =====================================================================================
        public override bool Finisher(string finisherId, int blow, bool last, Vector2 at, Vector2 dir)
        {
            float side = Mathf.Abs(dir.x) > 0.05f ? Mathf.Sign(dir.x) : Facing;
            Vector2 ahead = new(side, 0f);
            Vector2 Way(float up) => new Vector2(side, up).normalized;
            Vector2 under = new(at.x, Floor), limb = Vfx.FistsLimb(Kage);
            var air = Air;
            switch (finisherId)
            {
                case SpriteClips.FinisherPunchBarrage when !last:
                {
                    // a little larger each time, leaning up and down by turns
                    float size = 0.85f + 0.08f * blow;
                    var way = Way(blow % 2 == 0 ? 0.16f : -0.2f);
                    V.FistsCone(limb, way, side, size, 3, 11f, air);
                    Struck(at, way, 0.34f + 0.03f * blow, 0.62f + 0.05f * blow, 0, 4, air);
                    return true;
                }
                case SpriteClips.FinisherPunchBarrage:
                {
                    var up = new Vector2(side * 0.22f, 1f).normalized;
                    V.FistsGreatPlate(Kage, new Vector2(at.x, Floor + 0.6f), Vector2.up, 1.5f, air, 0.26f);
                    V.FistsCone(at + Vector2.down * 0.35f, up, side, 1.55f, 3, 21f, air);
                    Struck(at, up, 0.7f, 0.95f, 2, 6, air);
                    V.FistsFloorDisc(Kage, under, 1.1f, 15f, air);
                    V.FistsDust(Kage, under, 0f, 1.5f, 12, 26f, air);
                    return true;
                }
                case SpriteClips.FinisherLegCombo when blow == 0:
                    V.FistsShin(limb, Way(0.05f), side, 0.95f, 1f, 13f, air);
                    V.FistsDust(Kage, new Vector2(limb.x, Floor), side, 0.8f, 6, 18f, air);
                    Struck(limb, ahead, 0.34f, 0.55f, 0, 3, air);
                    return true;
                case SpriteClips.FinisherLegCombo when blow == 1:
                {
                    var up = new Vector2(side * 0.3f, 1f).normalized;
                    V.FistsCone(limb, up, side, 1.05f, 3, 14f, air);
                    Struck(at, up, 0.42f, 0.7f, 0, 4, air);
                    return true;
                }
                case SpriteClips.FinisherLegCombo when !last:
                    V.FistsShin(limb, Way(0.1f), side, 1.2f, -1f, 14f, air);
                    Struck(at, ahead, 0.48f, 0.85f, 1, 4, air);
                    return true;
                case SpriteClips.FinisherLegCombo:
                {
                    var down = new Vector2(side * 0.62f, -1f).normalized;
                    V.FistsGreatPlate(Kage, at, Way(-0.35f), 1.35f, air);
                    V.FistsShin(limb, down, side, 1.5f, 1f, 18f, air);
                    Struck(at, down, 0.7f, 1.2f, 2, 6, air);
                    V.FistsFloorDisc(Kage, under, 1f, 15f, air, false, 3f);
                    V.FistsDust(Kage, under, 0f, 1.4f, 12, 26f, air, 3f);
                    return true;
                }
                case SpriteClips.FinisherSpinKick:
                    V.FistsGreatPlate(Kage, at, ahead, 1.35f, air);
                    V.FistsShin(limb, Way(0.12f), side, 1.5f, -1f, 18f, air);
                    Struck(at, ahead, 0.7f, 1.2f, 2, 6, air);
                    V.FistsDust(Kage, new Vector2(X, Floor), 0f, 0.9f, 8, 22f, air);
                    return true;
                default:
                    // the knockout cross, and whatever else his empty hands end a fight with
                    if (last) V.FistsGreatPlate(Kage, at, ahead, 1.35f, air);
                    V.FistsCone(limb, Way(0.06f), side, last ? 1.6f : 0.95f, 3, last ? 21f : 12f, air, 1f, last ? 1.2f : 1f);
                    Struck(at, ahead, last ? 0.7f : 0.4f, last ? 1.2f : 0.7f, last ? 2 : 0, last ? 6 : 4, air);
                    if (last) V.FistsDust(Kage, Foot(true), side, 1.2f, 8, 24f, air);
                    return true;
            }
        }

        /// <summary>Between the blows: he leaves the floor, comes down on it, or plants a foot.</summary>
        public override bool FinisherBeat(string finisherId, int beat, FinisherCue cues, Vector2 at)
        {
            Vector2 feet = new(X, Floor);
            if ((cues & FinisherCue.Land) != 0)
            {
                V.FistsDust(Kage, feet, 0f, 1f, 8, 20f, Air);
                V.FistsFloorDisc(Kage, feet, 0.85f, 13f, Air);
            }
            else if ((cues & FinisherCue.Leap) != 0) V.FistsDust(Kage, feet, 0f, 0.8f, 7, 17f, Air);
            else if ((cues & FinisherCue.Dust) != 0) V.FistsDust(Kage, feet, 0f, 0.5f, 5, 15f, Air);
            return true;
        }

        void Struck(Vector2 at, Vector2 way, float star, float ring, int cracks, int chips, Vfx.FistsBreath air)
        {
            V.FistsStar(at, way, Facing, star, air);
            V.FistsRing(Kage, at, way, ring, cracks > 0 ? 14f : 9f, air, cracks == 0);
            if (cracks > 0) V.FistsCracks(at, way, Facing, ring * 0.95f, cracks, 13f, air);
            if (cracks > 0) Grit(at, way, cracks > 1 ? 1.2f : 0.9f);
            if (cracks > 1) WeaponAccents.Play("VFX_Kage_Fists_Upheave", new Vector2(at.x, Floor), 1f, Facing, owner: Kage, real: true);
            V.FistsChips(at, way, Facing, chips, cracks > 0 ? 8.5f : 5.5f, cracks > 0 ? 28f : 16f, Floor, air);
        }

        /// <summary>The Effekseer accent of a heavy blow, along it. The picture is whole without it.</summary>
        void Grit(Vector2 at, Vector2 way, float size) =>
            WeaponAccents.Play("VFX_Kage_Fists_Crack", at, size, Facing, turn: KMath.Ang(new Vector2(way.x * Facing, way.y)), owner: Kage, real: true);

        // =====================================================================================
        //  EVERY FRAME
        // =====================================================================================
        public override void Tick(float dt, float real)
        {
            _air?.Step(real);
            _before?.Step(real);
            var move = Kage.IsAttacking ? Kage.move : null;
            if (move == null || move != _move) return;
            float now = Kage.MoveTime, was = _clock;
            _clock = now;
            bool Reached(int frame) => frame >= 0 && was < frame && now >= frame;
            if (Guards(move) && Reached(5))
            {
                // the arms lock before his chest
                V.FistsBrace(new Vector2(X + Facing * 0.42f, Kage.Pos.y + 1.02f), Facing, 0.85f, 13f, Air);
                if (Kage.Grounded) V.FistsDust(Kage, new Vector2(X, Floor), 0f, 0.55f, 4, 14f, Air);
            }
            if (!move.isThrow) return;
            // the hands clap shut on the foe, and the floor takes it where it is thrown
            if (Reached(move.grabFrame)) V.FistsSlap(Vfx.FistsLimb(Kage), new Vector2(Facing, 0f), Facing, 0.7f, 9f, Air);
            if (Reached(move.releaseFrame)) V.FistsStomp(Kage, new Vector2(Kage.Pos.x + Facing * move.carryTo, Floor), 1f, Air, false);
        }
    }
}
