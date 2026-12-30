using System.Linq;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The poses of Akari's hidden skeleton, and what a blow of hers does. What strikes is written by the place it lands on, in metres of the game ahead of the middle of her feet and up from
    /// it, as the contract's tables say it: <see cref="FrontFist"/> and <see cref="RearFist"/>, <see cref="FrontHeel"/> and <see cref="RearHeel"/>, <see cref="RearKnee"/>. An elbow strikes with
    /// the fist of the folded arm. The body is posed first, in the skeleton's own metres (a 1.40th of the game's), because the arm and the leg are found from where it stands.
    /// </summary>
    public static partial class AkariFight
    {
        // She stands with her left side ahead: the front fist is the far hand (FistF), the rear one the near hand (Fist). Each strikes with the rings on its forearm too and each heel with its
        // shin, so a Kage who stands inside the point is still hit.
        static readonly HitPoint[] FrontRings = { HitPoint.FistF, HitPoint.Ring }, RearRings = { HitPoint.Fist, HitPoint.Ring }, BothRings = { HitPoint.FistF, HitPoint.Fist, HitPoint.Ring },
            FrontBoot = { HitPoint.FootF, HitPoint.ShinF }, RearBoot = { HitPoint.FootN, HitPoint.ShinN }, Knee = { HitPoint.KneeN, HitPoint.ShinN };

        static PoseFK _bones;
        static PoseFK Bones => _bones ??= new PoseFK(KageModel.Skeleton("AKARI"));

        // ---- bodies: hips (forward, up, lean), chest, head, and where the two feet stand
        static Pose Body(float hx, float hy, float lean, float chest, float head, float rearFoot, float frontFoot) =>
            new Pose().Dual().Hip(hx, hy, lean).Chest(chest).Head(head).FootN(rearFoot, 0.13f).FootF(frontFoot, 0.13f);

        /// <summary>Both hands where they are carried: no blow.</summary>
        static Pose Hands(this Pose p, float frontX, float frontY, float rearX, float rearY) => p.HandF(frontX, frontY).Blade(0f).HandN(rearX, rearY).BladeN(0f);

        /// <summary>Her stance in all three phases, the painting's: feet wide, both hands fists, the front one raised ahead of her and the rear one low by the hip.</summary>
        public static Pose Stance() => Body(-0.02f, -0.12f, 2f, -4f, 3f, -0.30f, 0.30f).Hands(0.34f, 1.04f, -0.08f, 0.76f);

        /// <summary>Weight sunk back into the rear leg, the rear fist at the hip.</summary>
        static Pose Drawn(float dip = 0f) => Body(-0.10f, -0.16f - dip, 6f, 12f, -6f, -0.34f, 0.24f).Hands(0.30f, 1.06f, -0.16f, 0.78f);
        /// <summary>A step into it, the trunk behind the blow. The hand that does not strike goes back.</summary>
        static Pose Into(float hip, float drop, float lean) => Body(hip, drop, lean * 0.4f, lean, -lean * 0.7f, -0.28f, hip + 0.28f).Hands(-0.02f, 0.96f, -0.10f, 0.78f);
        /// <summary>One leg carries her: the hips over the planted foot, the hands before her face.</summary>
        static Pose OnRearLeg(float hip, float lift, float lean, float chest) => Body(hip, lift, lean, chest, -chest * 0.5f, hip - 0.10f, 0.2f).Hands(0.26f, 1.10f, 0.02f, 1.02f);
        static Pose OnFrontLeg(float hip, float lift, float lean, float chest) => Body(hip, lift, lean, chest, -chest * 0.5f, 0.2f, hip - 0.04f).Hands(0.26f, 1.10f, 0.02f, 1.02f);
        /// <summary>Low on both legs, the hands together before her.</summary>
        static Pose Sunk(float drop, float lean = -8f) => Body(0f, drop, lean * 0.3f, lean, -lean * 0.6f, -0.40f, 0.40f).Hands(0.30f, 0.92f, 0.22f, 0.88f);
        /// <summary>Off the deck, the knees drawn up.</summary>
        static Pose Tucked(float lean) => Body(0f, 0.04f, lean, lean * 0.5f, 0f, -0.08f, 0.14f).LegF(70f, -100f, 0f).LegN(50f, -110f, 0f).Hands(0.26f, 1.16f, 0.06f, 1.06f);

        // ---- what lands
        /// <summary>A stretched arm and a stretched leg, less a breath, in the skeleton's metres.</summary>
        const float ArmReach = 0.440f, LegReach = 0.560f;

        /// <summary>Where a limb can't get to its place from here, the hips go after it, and the foot that carries her with them.</summary>
        static void FollowTo(this Pose p, B joint, Vector2 end, float reach)
        {
            Vector2 way = end - Bones.Solve(p).pos[(int)joint];
            float over = way.magnitude - reach;
            if (over <= 0f) return;
            Vector2 step = way.normalized * over;
            p.hip += step;
            if (joint is B.LegNU or B.LegFU)
            {
                int carries = (int)(joint == B.LegNU ? Limb.LegF : Limb.LegN);
                if (p.ik[carries]) p.target[carries].x += step.x;
            }
            p.MarkDirty();
        }

        /// <summary>The front fist at this place.</summary>
        static Pose FrontFist(this Pose p, float ahead, float up) => p.Fist(false, ahead, up);
        static Pose RearFist(this Pose p, float ahead, float up) => p.Fist(true, ahead, up);

        static Pose Fist(this Pose p, bool rear, float ahead, float up)
        {
            var d = Bones.def;
            Vector2 want = new Vector2(ahead, up) / Akari.BodyScale, wrist = want;
            // the hand turns with the forearm that reaches for it, so the place is found in a few steps
            for (int i = 0; i < 24; i++)
            {
                p = rear ? p.HandN(wrist.x, wrist.y).BladeN(0f) : p.HandF(wrist.x, wrist.y).Blade(0f);
                p.MarkDirty();
                p.FollowTo(rear ? B.ArmNU : B.ArmFU, wrist, ArmReach);
                var solved = Bones.Solve(p);
                wrist += want - (rear ? solved.NearFist : solved.Point(B.HandF, d.BindLocal(B.Sword)));
            }
            p.MarkDirty();
            return p;
        }

        /// <summary>The front boot at this place, its sole turned this way: 0 flat on the deck, 90 the toes straight up and the heel ahead.</summary>
        static Pose FrontHeel(this Pose p, float ahead, float up, float sole) => p.Heel(false, ahead, up, sole);
        static Pose RearHeel(this Pose p, float ahead, float up, float sole) => p.Heel(true, ahead, up, sole);

        static Pose Heel(this Pose p, bool rear, float ahead, float up, float sole)
        {
            var d = Bones.def;
            Vector2 toe = KMath.Rot(d.footTipLocal, sole), heel = KMath.Rot(d.heelLocal, sole), ankle = new Vector2(ahead, up) / Akari.BodyScale - (toe.x > heel.x ? toe : heel);
            p = rear ? p.FootN(ankle.x, ankle.y, sole) : p.FootF(ankle.x, ankle.y, sole);
            p.MarkDirty();
            p.FollowTo(rear ? B.LegNU : B.LegFU, ankle, LegReach);
            return p;
        }

        /// <summary>The rear knee at this place, the shin folded under it: the body goes where the knee takes it.</summary>
        static Pose RearKnee(this Pose p, float ahead, float up)
        {
            p.LegN(88f, -118f, 10f).MarkDirty();
            p.hip += new Vector2(ahead, up) / Akari.BodyScale - Bones.Solve(p).pos[(int)B.LegNL];
            p.MarkDirty();
            return p;
        }

        // ---- blows
        /// <summary>What a blow does to him.</summary>
        enum Weight { Light, Cut, Heavy, Trips, Floors, Launches, Throws }

        /// <summary>A blow, with its fixed damage in the JS numbers of the contract. <paramref name="metres"/>: how far one that throws throws him.</summary>
        static MoveDef Blow(this MoveDef m, int from, int to, HitPoint[] with, HitLevel level, double js, Weight weight, StrikeVector vector, float radius = 0.13f, float metres = 0f)
        {
            m.Hit(from, to, with, 0, level, Vector2.zero, radius: radius).Vector(vector);
            return m.Weigh(js, weight, metres);
        }

        /// <summary>The radius of a blow with a shock ring round it, <paramref name="width"/> metres across, as the hit test counts it: at her size.</summary>
        static float Shock(float width) => width * 0.5f / Akari.BodyScale;

        /// <summary>Metres a second that carry a reeling Kage this far (combat.json, hitstunDecel).</summary>
        static float ThrowSpeed(float metres) => Mathf.Sqrt(2f * 11f * metres);

        /// <summary>
        /// Sets what the last blow added does. The frames he reels are true sixtieths of a second (<see cref="HitWindow.trueStun"/>). <see cref="Keep"/> cuts them short where another
        /// blow of the same move follows, so that a guard can always go up in between.
        /// </summary>
        static MoveDef Weigh(this MoveDef m, double js, Weight weight, float metres = 0f)
        {
            var w = m.hits[m.hits.Count - 1];
            w.dmg = Dmg(js);
            w.fixedDamage = true;
            w.trueStun = true;
            (w.kb, w.stun, w.hitstop, w.shake) = weight switch
            {
                Weight.Light => (new Vector2(0.5f, 0f), 12, 4, 0.08f),
                Weight.Cut => (new Vector2(1.3f, 0.1f), 16, 6, 0.14f),
                Weight.Heavy => (new Vector2(2.4f, 0.4f), 22, 9, 0.28f),
                Weight.Trips => (new Vector2(0.9f, 1.6f), 22, 7, 0.18f),
                Weight.Floors => (new Vector2(2.2f, 0.8f), 26, 10, 0.36f),
                Weight.Launches => (new Vector2(1.0f, 5.4f), 26, 9, 0.30f),
                _ => (new Vector2(ThrowSpeed(metres), 0.5f), 34, 11, 0.40f),
            };
            w.heavy = weight is Weight.Heavy or Weight.Floors or Weight.Throws || w.level == HitLevel.Unblockable;
            w.knockdown = weight is Weight.Floors or Weight.Trips;
            w.launch = weight == Weight.Launches;
            w.postureMul = w.heavy ? 1.3f : 1f;
            return m;
        }

        /// <summary>
        /// How long the blow with this number (0 is the first) leaves him reeling, in true sixtieths: less than it would, because a ring is on its way that he is meant to turn aside, hit or not.
        /// </summary>
        static MoveDef Reels(this MoveDef m, int blow, int frames)
        {
            m.hits[blow].stun = Mathf.Min(m.hits[blow].stun, frames);
            return m;
        }

        /// <summary>What the blows so far cost a guard is this share of the usual: a string that asks to be guarded to its end must not break the guard that does it.</summary>
        static MoveDef Presses(this MoveDef m, float share)
        {
            foreach (var w in m.hits) w.postureMul *= share;
            return m;
        }

        // ---- rings thrown out from the fist as part of the blow
        /// <summary>Frames a snapped ring needs to be at its furthest, and home again after that.</summary>
        public const int SnapOut = 4, SnapHome = 6;

        /// <summary>
        /// The blow just added snaps a Gold ring off the fist: out of (<paramref name="x"/>, <paramref name="y"/>) on its first frame, <paramref name="reach"/> metres ahead of her feet four
        /// frames later, and home six after that. The window stays open until the ring is out. Fist and ring are one window, so whom one of them has met, the other passes.
        /// </summary>
        static MoveDef Snaps(this MoveDef m, float x, float y, float reach = 1.8f)
        {
            var w = m.hits[m.hits.Count - 1];
            int from = w.from;
            w.to = Mathf.Max(w.to, from + SnapOut);
            w.line = t => (new Vector2(x, y), new Vector2(Mathf.Lerp(x, reach, OutFast((t - from) / SnapOut)), y));
            return m.Step(from, f => Ring(f, RingCue.Snap, RingTone.Gold, At(f, new Vector2(x, y)), (SnapOut + SnapHome) / (60f * f.PlaybackRate), new Vector2(reach, 0f), w));
        }

        /// <summary>
        /// The blow just added lashes a chain of rings out from the fist: from (<paramref name="x"/>, <paramref name="y"/>) as far as <paramref name="reach"/> metres ahead of her feet, turning
        /// from one angle to another while the window is open (0 is level, 90 straight up). One blow with one hit log, wherever along it he stands.
        /// </summary>
        static MoveDef Lashes(this MoveDef m, float x, float y, float reach, float angle, float angleTo)
        {
            var w = m.hits[m.hits.Count - 1];
            var (from, to, long_) = (w.from, w.to, reach - x);
            w.line = t =>
            {
                float u = Mathf.InverseLerp(from, to, t);
                Vector2 hand = new(x, y), tip = hand + KMath.Dir(Mathf.Lerp(angle, angleTo, u)) * (long_ * Mathf.Lerp(0.55f, 1f, OutFast(u)));
                return (hand, new Vector2(tip.x, Mathf.Max(0.12f, tip.y)));
            };
            return m.Step(from, f =>
            {
                var (_, tip) = w.line(to);
                Vector2 way = tip - new Vector2(x, y);
                Ring(f, RingCue.Chain, RingTone.Gold, At(f, new Vector2(x, y)), (to - from + 10) / (60f * f.PlaybackRate), new Vector2(reach - x, angle), w, new Vector2(way.x * f.facing, way.y).normalized, f.transform);
            });
        }

        static float OutFast(float u) { u = 1f - Mathf.Clamp01(u); return 1f - u * u; }

        // ---- off the deck
        /// <summary>She is off the deck: her feet follow these heights (metres over the floor, at these frames of the move), and gravity waits. Whatever ends the move lets her fall.</summary>
        static MoveDef Aloft(this MoveDef m, params (int frame, float up)[] arc)
        {
            int from = arc[0].frame, to = arc[arc.Length - 1].frame;
            m.Hang(from, to);
            for (int k = from; k <= to; k++) m.Step(k, f => FlyTo(f, HeightAt(arc, f.MoveTime)));
            return m;
        }

        /// <summary>As a body does it: off the deck at its fastest, slowest at the top, and faster and faster down.</summary>
        static float HeightAt((int frame, float up)[] arc, float t)
        {
            for (int i = 1; i < arc.Length; i++)
                if (t <= arc[i].frame) return Leap(arc[i - 1].up, arc[i].up, Mathf.InverseLerp(arc[i - 1].frame, arc[i].frame, t));
            return arc[arc.Length - 1].up;
        }

        static float Leap(float from, float to, float u) => to > from ? Mathf.Lerp(from, to, OutFast(u)) : Mathf.Lerp(from, to, u * u);

        /// <summary>Gives the body the speed that has it at this height over her floor by the end of the step.</summary>
        static void FlyTo(Fighter f, float up)
        {
            if (f.rb != null) f.rb.linearVelocity = new Vector2(f.rb.linearVelocity.x, (Ground(f) + up - f.rb.position.y) / Time.fixedDeltaTime);
        }

        /// <summary>The same, and to this place along the floor.</summary>
        static void FlyTo(Fighter f, float x, float up)
        {
            FlyTo(f, up);
            if (f.rb != null) f.rb.linearVelocity = new Vector2((Mathf.Clamp(x, f.StageLeft, f.StageRight) - f.rb.position.x) / Time.fixedDeltaTime, f.rb.linearVelocity.y);
        }

        // ---- the finished move
        /// <summary>Frames of warning a blow gets from the ring that gathers for it, and one that no guard stops.</summary>
        const int Tells = 10, TellsRed = 24;

        /// <summary>
        /// Keeps a finished move of a phase: its poses in order, in the list of all of them, and every blow with the ring that gathers for it and the one that opens with it. A tell never begins
        /// before the blow ahead of it is over.
        /// </summary>
        static MoveDef Keep(int phase, MoveDef m)
        {
            var sorted = m.keys.OrderBy(k => k.frame).ToList();
            m.keys.Clear();
            m.keys.AddRange(sorted);
            float rate = m.trueTime ? 1f : PhaseRate[phase];
            for (int i = 0; i < m.hits.Count; i++)
            {
                var w = m.hits[i];
                var tone = w.level == HitLevel.Unblockable ? RingTone.Crimson : RingTone.Gold;
                int over = i > 0 ? m.hits[i - 1].to + 1 : 0, tell = Mathf.Max(over, w.from - (tone == RingTone.Crimson ? TellsRed : Tells));
                m.Step(tell, f => Ring(f, RingCue.Tell, tone, Striker(f, w), f.TicksUntil(w.from) / 60f, default, w, follow: f.transform));
                m.Step(w.from, f => Ring(f, RingCue.Strike, tone, Striker(f, w), Mathf.Max(1, f.TicksUntil(w.to + 1)) / 60f, default, w, follow: f.transform));
                if (i + 1 < m.hits.Count) w.stun = Mathf.Min(w.stun, Mathf.Max(3, Mathf.FloorToInt((m.hits[i + 1].from - w.from) / rate) - 2));
            }
            AllMoves.Add(m);
            return m;
        }

        /// <summary>Where the fist, the knee or the heel of a blow is now.</summary>
        static Vector2 Striker(Fighter f, HitWindow w) => f.rig == null ? f.Pos + Vector2.up : f.rig.World(w.points[0] switch
        {
            HitPoint.FistF => B.HandF, HitPoint.FootF => B.FootF, HitPoint.FootN => B.FootN, HitPoint.KneeN => B.LegNL, _ => B.HandN,
        }, Vector2.zero);
    }
}
