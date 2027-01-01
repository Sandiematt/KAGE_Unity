using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Iron closing (docs/weapon-vfx/kannuki.md). A swing is one smear on the way the drawn end really came, widest as it lands. A hit is one hard crack along the
    /// blow, longer for a heavier one. What locks (a guard, a parry, the primed gate) is a pair of iron jaws or a bolt in its keeper. Every cue is read off the move's own windows.
    /// </summary>
    public sealed partial class KannukiFx : Vfx.RareWeaponFx
    {
        public override string WeaponId => "kannuki";
        float _closing, _glint;

        public override void Tick(float dt, float real)
        {
            _closing = Mathf.Max(0f, _closing - real * 60f);
            _glint = Kage.GateOpeningLeft > 0 ? _glint + real * 60f : 0f;
            base.Tick(dt, real);
        }

        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            if (trait == "bind")
            {
                Clack(OffWeapon(.5f, out var near) ? (near + Weapon(.5f)) * .5f : at, dir, 1.04f);
                return true;
            }
            if (trait != "opening") return false;
            _closing = 6f;
            _glint = 0f;
            return true;
        }

        public override void MoveStart(MoveDef move)
        {
            base.MoveStart(move);
            // both keepers spring open as the gate goes
            if (move != KannukiMoves.OpenedGate) return;
            Springs(Weapon(1f), OffWeapon(1f, out var cap) ? cap : Weapon(1f));
        }

        /// <summary>What a blow leaves in the air: the end that strikes, and how heavy it is.</summary>
        enum Trail { None, Rear, Lead, Both, RearBolt, LeadBolt, Limb }

        static (Trail trail, float width) TrailOf(string id, int window) => id switch
        {
            "kannuki.jab" => (Trail.LeadBolt, .075f),
            "kannuki.elbow" => (Trail.Rear, .075f),
            "kannuki.swing" => (Trail.Rear, .125f),
            "kannuki.step" => (Trail.LeadBolt, .11f),
            "kannuki.drive" => (Trail.RearBolt, .1f),
            "kannuki.low" => (Trail.Rear, .105f),
            "kannuki.lift" => (Trail.Rear, .12f),
            "kannuki.answer" => (Trail.Rear, window == 0 ? .07f : .11f),
            "kannuki.drop" => (Trail.Both, .1f),
            "kannuki.breaker" => window == 0 ? (Trail.Limb, .1f) : (Trail.Both, .13f),
            "kannuki.check" or "kannuki.duck" or "kannuki.airCheck" => (Trail.Limb, .055f),
            "kannuki.hook" => (Trail.Limb, .075f),
            "kannuki.pound" => (Trail.Limb, .08f),
            "kannuki.kick" => (Trail.Limb, .16f),
            "kannuki.snap" or "kannuki.sweep" or "kannuki.airKick" => (Trail.Limb, .08f),
            "kannuki.turn" or "kannuki.shove" or "kannuki.knee" => (Trail.Limb, .1f),
            _ => (Trail.None, 0f),
        };

        const int Before = 3, After = 5;        // frames of a smear ahead of the window and behind it

        protected override void Draw(Ribbon r, MoveDef move, int frame)
        {
            Locks(r, move, frame);
            if (move == null) return;
            for (int i = move.hits.Count - 1; i >= 0; i--)          // of two blows close together the coming one
            {
                var w = move.hits[i];
                if (frame < w.from - Before || frame > w.to + After) continue;
                var (trail, width) = TrailOf(move.id, i);
                if (trail == Trail.None) return;
                // grows into the contact, full while it is live, and gone in five frames
                float full = frame < w.from ? .35f + .65f * (frame - w.from + Before) / Before : frame <= w.to ? 1f : 1f - (frame - w.to) / (After + 1f);
                Smear(r, trail, width * full, w.from - Before - 1, frame, w);
                if (move == KannukiMoves.OpenedGate && frame >= w.from) Open(r, At(SpritePoint.Hips, Kage.SeenHips), path[0].contact, Mathf.Clamp01((frame - w.from) / (w.to + After - w.from + 1f)));
                return;
            }
        }

        /// <summary>The lock on the bars: bolts in their keepers while the gate waits for its kick, and a steady edge while the cross guard is up.</summary>
        void Locks(Ribbon r, MoveDef move, int frame)
        {
            int left = Kage.GateOpeningLeft;
            bool cross = move is { counterFrom: >= 0 } && frame >= move.counterFrom && frame <= move.counterTo;
            if (left <= 0 && !cross) return;
            bool paired = OffWeapon(0f, out var collar);
            float shut = Out(1f - _closing / 6f);
            // the last third of a second it winks: now or never
            float size = left > 0 ? (left < 20 && left / 3 % 2 == 0 ? .74f : 1f) : .62f;
            Latch(r, Weapon(0f), Weapon(1f), shut, size, left > 0);
            if (!paired || !OffWeapon(1f, out var end)) return;
            Latch(r, collar, end, shut, size, left > 0);
            if (cross && frame <= move.counterFrom + 4) Block(r, (Vector2.Lerp(collar, end, .5f) + Weapon(.5f)) * .5f, Vector2.right, .16f, .16f);
        }

        public override bool MoveFx(FxKind kind, MoveDef move, int frame, Vector2 at)
        {
            // one picture of him behind a leap, never a row
            if (kind == FxKind.AfterImage)
            {
                int first = 99;
                foreach (var e in move.fx) if (e.kind == FxKind.AfterImage) first = Mathf.Min(first, e.from);
                if (frame == first + 2) V.Ghost(Kage.rig, Look.deep, .13f, default, .4f, 0f);
                return true;
            }
            return base.MoveFx(kind, move, frame, at);
        }

        /// <summary>
        /// The crack of each blow: how far it runs, in metres (a jab chips him, the gate goes right through), and which way, in degrees up from straight ahead. The way is the blow's own: what
        /// the point of contact happened to do on that one frame sends it anywhere.
        /// </summary>
        static (float length, float up) CrackOf(in HitInfo info) => info.moveId switch
        {
            "kannuki.kick" => (1.15f, 8f),
            "kannuki.breaker" => info.window == 1 ? (.95f, -58f) : (.54f, 48f),
            "kannuki.drop" => (.8f, -52f),
            KannukiMoves.SwingId => (.72f, -6f),
            "kannuki.lift" => (.7f, 55f),
            KannukiMoves.ElbowId => (.54f, 14f),
            "kannuki.step" => (.56f, 2f),
            "kannuki.low" => (.54f, -24f),
            "kannuki.knee" => (.54f, 40f),
            "kannuki.answer" => info.window == 1 ? (.6f, -10f) : (.46f, 34f),
            "kannuki.drive" => (.48f, 0f),
            "kannuki.turn" => (.5f, 22f),
            "kannuki.shove" => (.48f, 6f),
            "kannuki.pound" => (.5f, -70f),
            "kannuki.hook" => (.42f, 48f),
            "kannuki.snap" or "kannuki.sweep" => (.42f, -8f),
            _ => (.4f, 0f),
        };

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            var (length, up) = CrackOf(info);
            Vector2 way = KMath.Dir(up);
            Crack(at, new Vector2(way.x * Facing, way.y), length * (info.crit ? 1.15f : 1f));
            if (info.moveId == KannukiMoves.SwingId && Kage.GateOpeningLeft > 0) Clack(at, dir, 1.15f);     // the third of the string: the lock falls shut on him
            return true;
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            Clack(at, -dir, info.w is { heavy: true } ? .95f : .74f);
            return true;
        }

        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            Clack(at, toward, perfect ? .9f : .72f);       // it is in front of his chest: his eyes stay free
            return true;
        }

        public override bool Dash(int frame, float dir, bool grounded)
        {
            if (frame % 5 != 0) return true;
            Skip(Weapon(1f), dir);
            if (OffWeapon(1f, out var tip)) Skip(tip, dir);
            return true;
        }
    }
}
