using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Yamaneko, the wildcat claws (docs/weapon-vfx/yamaneko.md): whatever a glove or a boot does leaves the way it really went, three claws side by side for a glove and one stroke for a
    /// boot, dark at the rim, violet, and hot along one thin line. When it is drawn and by which hand is read from the move's own windows, so the picture follows the table. The eyes on both
    /// gauntlets are alight for as long as he may strike in the air (<see cref="YamanekoMoves.StrikesLeft"/>).
    /// </summary>
    public sealed partial class YamanekoFx : Vfx.RareWeaponFx
    {
        public override string WeaponId => "yamaneko";
        /// <summary>Frames of a move a stroke is drawn before its window opens, and after it has shut.</summary>
        const int Lead = 3, Trail = 4;
        int _ready;

        public override void Equip() => _ready = 0;

        public override void Unequip()
        {
            _ready = 0;
            base.Unequip();
        }

        protected override void Draw(Ribbon r, MoveDef move, int frame)
        {
            bool paired = OffWeapon(0f, out var leadGrip);
            Vector2 leadTip = leadGrip;
            if (paired) OffWeapon(1f, out leadTip);
            Vector2 rearGrip = Weapon(0f), rearTip = Weapon(1f);

            Eyes(r, rearGrip, rearTip, leadGrip, leadTip, paired);
            if (move == null)
            {
                if (!Kage.InGuardStance) return;
                GuardEdge(r, rearGrip, rearTip);
                if (paired) GuardEdge(r, leadGrip, leadTip);
                return;
            }

            NotePivot(move, frame);
            // the window he is in, or on his way into, or has just left; of two in reach the later one
            HitWindow at = null;
            foreach (var w in move.hits) if (frame >= w.from - Lead && frame <= w.to + Trail) at = w;
            if (at == null) return;
            float strength = at.knockdown || at.launch ? 1.4f : at.heavy ? 1.22f : 1f;
            // it swells to the contact, stands while the blow does, and is gone four frames after
            float life = frame < at.from ? .55f + .45f * (frame - at.from + Lead) / Lead : frame <= at.to ? 1f : 1f - (frame - at.to) / (Trail + 1f);
            if (!at.sword) { BootStroke(r, at.from - Lead - 1, strength, life); return; }
            foreach (var p in at.points)
            {
                if (p == HitPoint.Blade) Claws(r, false, at.from - Lead - 1, strength, life, 1f);
                else if (p == HitPoint.BladeN && paired) Claws(r, true, at.from - Lead - 1, strength, life, at.points.Length > 1 ? -1f : 1f);
            }
            // they pass through each other: a spark where they meet, for the ender alone
            if (at.points.Length > 1 && at.knockdown && paired && frame >= at.from && frame <= at.from + 2)
                ScissorFlash(r, (rearTip + leadTip) * .5f, 1f - (frame - at.from) * .3f);
        }

        /// <summary>The sign of the rave: lit the moment a launcher lands, and a little less with every strike he spends.</summary>
        void Eyes(Ribbon r, Vector2 rearGrip, Vector2 rearTip, Vector2 leadGrip, Vector2 leadTip, bool paired)
        {
            int left = Kage.moves is YamanekoMoves set ? set.StrikesLeft : 0;
            if (left > 0)
            {
                float size = .8f + .14f * left;
                Vector2 rear = Axis(rearTip - rearGrip), plate = rearGrip - rear * .035f;
                CatEye(r, plate, rear, size, left > 1);
                if (left > _ready) EyeFlare(plate, rear);
                if (paired)
                {
                    Vector2 lead = Axis(leadTip - leadGrip);
                    CatEye(r, leadGrip - lead * .035f, lead, size, left > 1);
                }
            }
            _ready = left;
        }

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            bool ender = info.w.knockdown || info.w.launch;
            // into the middle of the foe, not where the points first touched him: that is an arm's length nearer, over Kage's own hands
            if (Kage.opponent is { } foe && foe.isActiveAndEnabled && (foe.SeenHips - at).sqrMagnitude < 1.4f) at = Vector2.Lerp(at, foe.SeenHips + Vector2.up * .12f, .5f);
            if (!info.w.sword)
            {
                KickBurst(at, dir, ender ? 1.35f : strong ? 1.05f : .85f);
                return true;
            }
            if (ender && info.w.points is { Length: > 1 })
            {
                Rend(at, KMath.Rot(dir, 30f), 1.3f, 3);
                Rend(at, KMath.Rot(dir, -30f), 1.3f, 3);
                return true;
            }
            Rend(at, dir, ender ? 1.35f : strong ? 1.12f : .9f, ender ? 4 : 3);
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            GuardDeflect(at, dir, info.w.heavy ? 1.04f : .86f);
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            ParryCross(at, toward, perfect ? 1.12f : .90f, perfect);
            return true;
        }

        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            switch (trait)
            {
                case "leap": Scuff(at, -Facing, 1.1f); return true;
                case "pull": DragLines(at, dir); return true;
                case "wall": WallBurst(at, dir); return true;
            }
            return false;
        }

        public override bool MoveFx(FxKind kind, MoveDef move, int frame, Vector2 at)
        {
            if (kind == FxKind.AfterImage)
            {
                // two of them, four frames apart, in the violet of the claws
                foreach (var e in move.fx)
                    if (e.kind == kind && frame >= e.from && frame <= e.to && frame - e.from is 0 or 4) After(.42f);
                return true;
            }
            return base.MoveFx(kind, move, frame, at);
        }

        public override bool Dash(int frame, float dir, bool grounded)
        {
            if (frame is 0 or 5) After(frame == 0 ? .42f : .28f);
            if (frame == 0) DashScrape(Weapon(1f), dir, .95f);
            return true;
        }

        void After(float opacity) => V.Ghost(Kage.rig, Mid, 8f / 60f, default, opacity, .4f * Hot);
    }
}
