using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Hibari, the jitte (docs/weapon-vfx/hibari.md): blue steel with two tines. What the rod swings through is one broad stroke with the thin line of the prong beside it, what it thrusts through
    /// is a needle, and wherever either meets somebody the line bends once, sharply, like a lark that turns. When a stroke is drawn and how strong it is comes from the move's own windows. While
    /// the Side Switch waits, a gold eye is open in the fork.
    /// </summary>
    public sealed partial class HibariFx : Vfx.RareWeaponFx
    {
        public override string WeaponId => "hibari";
        /// <summary>Frames of a move a stroke is drawn before its window opens, and after it has shut.</summary>
        const int Lead = 3, Trail = 4;
        bool _ready;

        public override void Equip() => _ready = false;

        public override void Unequip()
        {
            _ready = false;
            base.Unequip();
        }

        protected override void Draw(Ribbon r, MoveDef move, int frame)
        {
            Vector2 fork = Weapon(0f), cap = Weapon(1f), rod = Axis(cap - fork);
            Sign(r, fork, rod);
            if (move == null) return;

            NotePivot(move, frame);
            if (move.counterFrom >= 0)
            {
                if (frame >= move.counterFrom && frame <= move.counterTo) OpenFork(r, fork, rod, 1f - .35f * Mathf.Clamp01((frame - move.counterFrom) / 6f));
                return;
            }
            if (move.id == HibariMoves.BindId)
            {
                if (frame <= 10) Held(r, fork, rod, 1f - frame / 11f);
                return;
            }
            if (move.id == HibariMoves.TurnId && frame >= 1 && frame <= HibariMoves.TurnFrame + 3) Past(r, frame);

            // the window he is in, or on his way into, or has just left; of two in reach the later one
            HitWindow at = null;
            foreach (var w in move.hits) if (frame >= w.from - Lead && frame <= w.to + Trail) at = w;
            if (at == null || at.points.Length == 0) return;
            float strength = Strength(at);
            // it swells to the contact, stands while the blow does, and is gone four frames after
            float life = frame < at.from ? .5f + .5f * (frame - at.from + Lead) / Lead : frame <= at.to ? 1f : 1f - (frame - at.to) / (Trail + 1f);
            int from = at.from - Lead - 1;
            if (at.points[0] != HitPoint.Blade) Shove(r, from, strength, life);
            else if (at.strikeVector == StrikeVector.Thrust) Needle(r, fork, cap, strength, life, frame >= at.from);
            else Sweep(r, from, strength, life);
        }

        static float Strength(HitWindow w) => w.knockdown || w.launch ? 1.4f : w.heavy ? 1.2f : 1f;

        /// <summary>The sign of the Side Switch: a gold eye opens in the fork the moment it waits for him, and shuts when it is spent or too late.</summary>
        void Sign(Ribbon r, Vector2 fork, Vector2 rod)
        {
            bool ready = Kage.moves is HibariMoves set && set.SwitchReady(Kage);
            Vector2 at = fork + rod * .05f;
            if (ready)
            {
                Eye(r, at, rod, 1.25f);
                if (!_ready) Resonance(at, 1f, true);
            }
            _ready = ready;
        }

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            // into the middle of the foe, not where the cap first touched him
            if (Kage.opponent is { } foe && foe.isActiveAndEnabled && (foe.SeenHips - at).sqrMagnitude < 1.4f) at = Vector2.Lerp(at, foe.SeenHips + Vector2.up * .12f, .4f);
            var w = info.w;
            float size = w.knockdown || w.launch ? 1.36f : strong ? 1.14f : .9f;
            if (info.moveId == HibariMoves.BindId) { Clash(at, dir, 1.15f); return true; }
            if (w.points is { Length: > 0 } && w.points[0] != HitPoint.Blade) { Thud(at, dir, size); return true; }
            if (w.strikeVector == StrikeVector.Thrust) Pierce(at, Axis(Weapon(1f) - Weapon(0f)), size);      // the way the rod lies: a thrust sinks as it lands, and its path would point at the deck
            else Turn(at, dir, size, false);
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            Resonance(at, info.w.heavy ? .74f : .6f, false);
            Turn(at, -dir, .62f, true);
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            Resonance(at, perfect ? 1.15f : .9f, perfect);
            Turn(at, toward, perfect ? 1.2f : .95f, true);
            return true;
        }

        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            if (trait != "bind") return false;
            // The clash is now. MoveStart comes only after the catch's stopped frames.
            Resonance(Weapon(0f), 1.35f, true);
            return true;
        }

        public override bool MoveFx(FxKind kind, MoveDef move, int frame, Vector2 at)
        {
            if (kind == FxKind.AfterImage)
            {
                // two of them, four frames apart, in the blue of the rod; the Side Switch leaves one more where he was
                foreach (var e in move.fx)
                    if (e.kind == kind && frame >= e.from && frame <= e.to && (frame - e.from is 0 or 4 || move.id == HibariMoves.TurnId && frame - e.from == 2)) After(.42f);
                return true;
            }
            if (kind == FxKind.Shockwave)
            {
                Deck(new Vector2(Weapon(1f).x, Kage.Pos.y + .02f), 1f);
                return true;
            }
            return base.MoveFx(kind, move, frame, at);
        }

        public override bool Dash(int frame, float dir, bool grounded)
        {
            if (frame is 0 or 5) After(frame == 0 ? .42f : .28f);
            if (frame == 0) Streak(Weapon(1f), dir);
            return true;
        }

        void After(float opacity) => V.Ghost(Kage.rig, Mid, 8f / 60f, default, opacity, .4f * Hot);
    }
}
