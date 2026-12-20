using UnityEngine;

namespace Kage
{
    /// <summary>Hand targets in arm reaches from the shoulder. The fan angle is measured from forward.</summary>
    internal readonly struct AkariFanHold
    {
        public readonly Vector2 at;
        public readonly float angle, open, roll;
        public AkariFanHold(float x, float y, float angle, float open, float roll = 1f)
        {
            at = new Vector2(x, y);
            this.angle = angle;
            this.open = open;
            this.roll = roll;
        }
    }

    /// <summary>The opening salute, travelling poses, and guards Akari recovers into after each kind of cut.</summary>
    internal sealed class AkariStances
    {
        internal sealed class Stance
        {
            public readonly float width;
            public readonly AkariFanHold far, near;
            public Stance(float width, AkariFanHold far, AkariFanHold near)
            {
                this.width = width;
                this.far = far;
                this.near = near;
            }
        }

        // Pre-combat / neutral / victory stance: tall, serene upright posture with both arms relaxed at her hips
        // and blades folded shut (near blade angled sleekly down-forward, far blade tucked shut behind her skirt).
        static readonly Stance Opening = new(0f, new(-.06f, -.74f, -56f, .02f), new(.22f, -.78f, -46f, .18f));
        // Standalone paintings show the full fan silhouette without waiting for a combat transition.
        static readonly Stance Portrait = new(1f, new(-.96f, -.28f, -154f, .9f), new(.91f, .41f, 36f, .96f));
        // Active combat stances (once combat begins): both war fans snap wide open in front of Akari.
        static readonly Stance Middle = new(.66f, new(.76f, -.36f, -40f, .82f), new(.72f, .21f, 39f, .88f));
        static readonly Stance Low = new(.72f, new(.76f, -.36f, -34f, .76f), new(.54f, -.04f, 18f, .84f));
        static readonly Stance High = new(.45f, new(.74f, -.04f, -4f, .76f), new(.50f, .50f, 64f, .90f));
        internal static AkariFanHold RaisedLead => High.near;
        static readonly Stance Cast = new(.48f, new(.76f, -.16f, -14f, .76f), new(.54f, .26f, 58f, .82f));
        static readonly Stance Advance = new(.30f, new(.80f, -.22f, -20f, .76f), new(.60f, .16f, 42f, .84f));
        static readonly Stance Run = new(0f, new(-.82f, -.40f, 166f, .45f, .95f), new(-.48f, -.46f, -160f, .45f, .95f));
        static readonly Stance Brake = new(.38f, new(.54f, -.26f, -32f, .64f), new(.60f, .14f, 22f, .70f));
        static readonly Stance Air = new(0f, new(.72f, -.16f, -18f, .76f), new(.54f, .34f, 48f, .82f));
        static readonly Stance Guard = new(.62f, new(.72f, -.16f, -24f, 1f), new(.54f, .24f, 50f, 1f));
        static readonly Stance Hurt = new(.20f, new(.24f, -.24f, -68f, .35f, .6f), new(-.08f, -.56f, -104f, .35f, .6f));

        static bool Uses(HitWindow w, bool near)
        {
            if (w.points == null) return false;
            foreach (var p in w.points)
                if (p == (near ? HitPoint.BladeN : HitPoint.Blade)) return true;
            return false;
        }

        // Gather for this hand's next strike and return it to guard as the other hand takes over.
        internal static float CutWeight(Fighter f, bool near)
        {
            if (f == null || !f.IsAttacking) return 1f;
            bool fanMove = false;
            float weight = 0f;
            foreach (var hit in f.move.hits)
            {
                if (Uses(hit, near))
                {
                    int distance = Mathf.Max(hit.from - f.moveFrame, f.moveFrame - hit.to);
                    weight = Mathf.Max(weight, Mathf.InverseLerp(7f, 2f, distance));
                    fanMove = true;
                }
                else if (Uses(hit, !near)) fanMove = true;
            }
            return fanMove ? weight : 1f;
        }

        internal static bool Trailing(Fighter f, bool near, bool now = true)
        {
            bool any = false;
            foreach (var e in f.move.fx)
            {
                if (e.kind is not (FxKind.TrailBlade or FxKind.TrailBladeN)) continue;
                any = true;
                if ((e.kind == FxKind.TrailBladeN) != near) continue;
                if (!now || f.moveFrame >= e.from - 2 && f.moveFrame <= e.to + 2) return true;
            }
            return !any && !now;
        }

        internal static float BlowOpen(Fighter f, bool near, out float roll)
        {
            roll = 1f;
            if (f == null) return .8f;
            if (f.state == FState.Ultimate) return 1f;
            if (f.IsAttacking && f.move == AkariFight.Requiem)
            {
                if (!near)
                {
                    float spread = AkariFight.RearFanSpread(f.moveFrame);
                    roll = Mathf.Lerp(.55f, 1f, spread);
                    return Mathf.Lerp(.08f, .98f, spread);
                }
                // The lead fan folds edge-on between the first burst and the second lift.
                float fold = Mathf.InverseLerp(220, 228, f.moveFrame) * Mathf.InverseLerp(244, 233, f.moveFrame);
                roll = 1f - .55f * fold;
                return .98f - .85f * fold;
            }
            if (!f.IsAttacking || f.move.hits.Count == 0) { roll = .7f; return .22f; }
            int frame = f.moveFrame, first = int.MaxValue;
            bool laterCut = false;
            bool any = false, cuts = Trailing(f, near, false);
            foreach (var w in f.move.hits)
            {
                if (!cuts || !Uses(w, near)) continue;
                any = true;
                laterCut |= frame < w.from - 2;
                first = Mathf.Min(first, w.from);
                if (frame >= w.from - 2 && frame <= w.to + 3) return 1f;
            }
            if (!any) { roll = .8f; return .5f; }
            if (frame < first - 2) { roll = .42f; return first >= 4 ? .16f : .6f; }
            // Fold the returning fan into the chamber while the other hand takes its cut.
            if (laterCut) { roll = .58f; return .38f; }
            return .88f;
        }

        Stance recovery = Middle;

        public Stance Select(Fighter fighter, FState state, Vector2 velocity)
        {
            if (fighter == null) return Portrait;
            if (state == FState.Intro)
            {
                recovery = Middle;
                return Opening;
            }
            if (fighter.IsAttacking)
            {
                var move = fighter.move;
                recovery = move.id switch
                {
                    AkariFight.AshibariId or AkariFight.Fan2DiagDownId or AkariFight.FanAirId
                        or AkariFight.AerialDiveId or AkariAbilities.PetalWaltzId => Low,
                    AkariFight.Fan3Id or AkariFight.Fan3UpId or AkariFight.Fan4DiagUpId
                        or AkariFight.RisingBloomId or AkariFight.Fan4Id => High,
                    _ => move.hits.Count == 0 ? Cast : Middle,
                };
                return recovery;
            }
            if (fighter.IsGuarding || state == FState.Blockstun) return Guard;
            return state switch
            {
                FState.Run or FState.Dash => Run,
                FState.Walk => Advance,
                FState.Air or FState.Launched or FState.Thrown or FState.KO or FState.Down => Air,
                FState.Land or FState.Crouch => Low,
                FState.Skid => Brake,
                FState.Hitstun => Hurt,
                FState.Victory => Opening,
                FState.Idle when Mathf.Abs(velocity.x) > .4f => Advance,
                _ => recovery,
            };
        }
    }
}
