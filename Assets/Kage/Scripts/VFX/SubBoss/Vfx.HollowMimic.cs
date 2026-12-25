using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>What a blow of the Hollow Mimic is made with, by the drawing: its left crescent, its right one, both, the ring in its left hand, its right boot.</summary>
    internal enum MimicPart { Left, Right, Both, Ring, Boot }

    /// <summary>
    /// The Hollow Mimic: <b>the cracked mirror</b> (docs/act2-sprite-moves/hollow_mimic.md). An echo of Kage's own throw, so all it leaves in the air is a
    /// reflection, and every reflection is cut by the same slanted cracks (<see cref="Faults"/>). The slats sliding <b>together</b> is its warning: over a
    /// crescent, into the mirror it holds up. Sliding <b>apart</b> is the blow over: a cut, a contact, a mirror nobody touched. Its lie is a picture that never
    /// closes, in ash.
    /// <para>A warning is no bigger than the weapon it is on, or lies flat on the deck. Only a blow that lands may show something as large as a man (Kage's own shape,
    /// <see cref="MimicReflect"/>), and that is gone within a third of a second.</para>
    /// <para>Flat, as it is drawn: a violet body in a dark outline with a pale edge, alpha and not added light, because the roads of Act II are pink and
    /// bright and light added to them is white. Pieces get thinner as they go, not paler.</para>
    /// <para>It fights in groups: <see cref="MimicMost"/> pieces and <see cref="MimicSparksMost"/> sparks at a time for one of them, and nothing at all while it only stands there.</para>
    /// </summary>
    public partial class Vfx
    {
        static readonly Color MimicInk = KMath.Hex("#150E26"), MimicDeep = KMath.Hex("#5B3FC4"), MimicBody = KMath.Hex("#8F6BFF"), MimicLit = KMath.Hex("#C3B2FF"),
            MimicPale = KMath.Hex("#F6F1FF"), MimicHot = new(1.35f, 1.3f, 1.5f, 1f), MimicAshLit = KMath.Hex("#A79FC0"), MimicAshDark = KMath.Hex("#4A4459");

        const int MimicMost = 6, MimicSparksMost = 12;
        /// <summary>The front of a fighter's effects, and what stands behind the Mimic itself.</summary>
        const int MimicFront = Order + 46;
        const float MimicOutline = 0.014f;
        /// <summary>A gathering lies on a violet figure: it has a pale rim inside its dark outline.</summary>
        const float MimicRimLight = 0.01f;

        // ---------------------------------------------------------------------------------------------- how much there is of it

        sealed class MimicMarks
        {
            internal readonly List<(Fx fx, int rank)> live = new(8);
            internal readonly Queue<float> sparks = new();
            /// <summary>The flash of a blow that has touched nothing yet: a contact takes its place.</summary>
            internal Fx snap;
            internal CrackedImage image;
            /// <summary>His own blow has come back to him.</summary>
            internal bool returned;
            /// <summary>The middle of the mirror it holds up, or held up last.</summary>
            internal Vector2 mirror;
            internal Transform moon;
            /// <summary>The thrown crescent was spent on its way, and where.</summary>
            internal bool moonGone;
            internal Vector2 moonAt;
            /// <summary>What was left of it is on its way home, or came home (<see cref="MimicMoonRemains"/>).</summary>
            internal bool moonFlew;
            /// <summary>The frame something it threw last touched somebody.</summary>
            internal int touched = -1;
        }

        static readonly ConditionalWeakTable<Fighter, MimicMarks> MimicAll = new();

        static MimicMarks Marks(Fighter f) => MimicAll.GetValue(f, _ => new MimicMarks());

        static void MimicStop(Fx fx) { if (fx != null) fx.life = Mathf.Min(fx.life, fx.t); }

        /// <summary>Makes room for one more piece: the least and oldest one gives way. False when all that is there matters more.</summary>
        static bool MimicRoom(Fighter f, int rank)
        {
            var live = Marks(f).live;
            live.RemoveAll(p => p.fx.t >= p.fx.life);
            if (live.Count < MimicMost) return true;
            int least = 0;
            for (int i = 1; i < live.Count; i++) if (live[i].rank < live[least].rank) least = i;
            if (live[least].rank > rank) return false;
            MimicStop(live[least].fx);
            live.RemoveAt(least);
            return true;
        }

        /// <summary>
        /// One piece of <paramref name="f"/>'s, built anew every frame from its age in seconds until <paramref name="build"/> says false. The higher its
        /// <paramref name="rank"/>, the longer it keeps its place.
        /// </summary>
        DynFx MimicPiece(Fighter f, string name, int order, float life, bool unscaled, int rank, System.Func<Ribbon, float, bool> build)
        {
            if (!MimicRoom(f, rank)) return null;
            DynFx fx = null;
            bool over = false;
            fx = Dyn(name, MeshKit.Alpha, order, life, unscaled, (rib, u) =>
            {
                if (over || build(rib, u * life)) return;
                over = true;
                MimicStop(fx);
            });
            if (over) MimicStop(fx);
            Marks(f).live.Add((fx, rank));
            return fx;
        }

        void MimicSparks(Fighter f, Vector2 p, Vector2 way, int n, float spread, float speed = 6f)
        {
            var alive = Marks(f).sparks;
            float now = Time.unscaledTime, angle = KMath.Ang(way);
            while (alive.Count > 0 && alive.Peek() <= now) alive.Dequeue();
            for (int i = 0; i < n && alive.Count < MimicSparksMost; i++)
            {
                const float life = 0.24f;
                Spark(p, KMath.Dir(angle + Random.Range(-spread, spread)) * Random.Range(0.45f, 1f) * speed, i % 2 == 0 ? MimicPale : MimicBody, 0.024f, life * Random.Range(0.6f, 1f));
                alive.Enqueue(now + life);
            }
        }

        // ---------------------------------------------------------------------------------------------- where its weapons are

        static bool MimicPlaying(Fighter f, MoveDef m, int entry) => f != null && f.rig != null && f.state == FState.Attack && f.move == m && f.StateEntries == entry;

        /// <summary>The grip and the point of what strikes in one drawing: a crescent from hand to tip, the ring from elbow to hand, the boot from knee to sole.</summary>
        static bool MimicDrawn(SpriteBridge s, SpriteExposure image, MimicPart part, out Vector2 grip, out Vector2 tip)
        {
            grip = tip = default;
            switch (part)
            {
                case MimicPart.Ring: return s.Point(image, SpritePoint.ElbowL, out grip, out _) && s.Point(image, SpritePoint.HandL, out tip, out _);
                case MimicPart.Boot: return s.Point(image, SpritePoint.KneeR, out grip, out _) && s.Point(image, SpritePoint.FootR, out tip, out _);
            }
            var (hilt, point) = part == MimicPart.Left && image.Off_Tip is { Length: 2 } ? (image.Off_Hilt, image.Off_Tip) : (image.Blade_Hilt, image.Blade_Tip);
            if (hilt is not { Length: 2 } || point is not { Length: 2 }) return false;
            grip = SpriteFighterView.Anchor(s.Clip, hilt, s.Stands, s.Facing, s.Scale);
            tip = SpriteFighterView.Anchor(s.Clip, point, s.Stands, s.Facing, s.Scale);
            return true;
        }

        /// <summary>The same on the drawing now on show, or on the skeleton of a Mimic that has none.</summary>
        static void MimicPlace(Fighter f, MimicPart part, out Vector2 grip, out Vector2 tip)
        {
            if (f.Sprites is { } s && MimicDrawn(s, s.Clip.images[s.Clip.At(s.Exposure)], part, out grip, out tip)) return;
            (grip, tip) = part switch
            {
                MimicPart.Left => (f.rig.World(B.HandN, f.NearBladeBaseLocal), f.rig.World(B.HandN, f.NearBladeTipLocal)),
                MimicPart.Ring => (f.rig.World(B.ArmNL, Vector2.zero), f.rig.World(B.HandN, f.def.fistLocal)),
                MimicPart.Boot => (f.rig.World(B.LegNL, Vector2.zero), f.rig.World(B.FootN, f.def.footTipLocal)),
                _ => (f.rig.World(B.Sword, f.BladeBaseLocal), f.rig.World(B.Sword, f.BladeTipLocal)),
            };
        }

        /// <summary>Cues play before the frame's drawing is up. Shows the one that belongs to them, without moving its clock.</summary>
        static void MimicNow(Fighter f) => RaikonAnchors.Now(f);

        static Vector2 MimicHand(Fighter f, bool left) =>
            f.Sprites is { } s && s.Point(left ? SpritePoint.HandL : SpritePoint.HandR, out var at, out _) ? at
                : left ? f.rig.World(B.HandN, f.def.fistLocal) : f.rig.World(B.HandF, Vector2.zero);

        /// <summary>The blow of <paramref name="m"/> that is live at <paramref name="time"/> or comes next, or null.</summary>
        static HitWindow MimicBlow(MoveDef m, float time)
        {
            HitWindow next = null;
            foreach (var w in m.hits) if (w.to + 1 > time && (next == null || w.from < next.from)) next = w;
            return next;
        }

        /// <summary>A cue names the hand. Whether it holds a crescent out or hits with the ring is up to the blow.</summary>
        static MimicPart MimicStrikes(HitWindow w, MimicPart hand) => w?.points == null || w.points.Length == 0 ? hand : w.points[0] switch
        {
            HitPoint.Fist or HitPoint.FistF => MimicPart.Ring,
            HitPoint.FootN or HitPoint.FootF or HitPoint.KneeN => MimicPart.Boot,
            _ => hand,
        };

        /// <summary>The way a blow goes: the contact solver's directions, ahead of him.</summary>
        internal static Vector2 MimicWay(HitWindow w, float facing)
        {
            Vector2 d = KMath.Dir(w?.strikeVector switch { StrikeVector.HighOverhead => -65f, StrikeVector.Upward => 58f, StrikeVector.Low => -8f, _ => -14f });
            return new Vector2(d.x * facing, d.y);
        }

        // ---------------------------------------------------------------------------------------------- the tell

        /// <summary>
        /// The tell: broken pieces of a crescent hang round the one that is about to strike and slide together on it. For a moment it is whole and pale. Then only its
        /// edge stays lit until the crescent comes away (<see cref="MimicCut"/>). A boot gathers one short sliver under its sole.
        /// </summary>
        internal void MimicTell(Fighter f, MimicPart hand)
        {
            var m = f.move;
            if (m == null) return;
            int entry = f.StateEntries;
            float from = f.MoveTime, loose = MimicLoose(m, from), whole = Mathf.Clamp(loose - from - 2f, 3f, 9f);
            // the step and the chase crack the deck as they set off; the lie has just gone in under its own arm
            float leaves = f.moves is not HollowMimicMoves set || m.motions.Count == 0 ? -1f : m == set.step || m == set.chase ? m.motions[0].from : m == set.lie ? from : -1f;
            bool rolled = MimicRolled(MimicBlow(m, from), hand);
            var faults = new Faults(f.Pos, f.facing, hand == MimicPart.Boot ? 0.07f : 0.1f);
            // what his body covers is drawn behind him: one of the two layers has it at a time
            for (int layer = 0; layer < 2; layer++)
            {
                bool under = layer == 1;
                if (under && f.Sprites == null) break;
                MimicPiece(f, under ? "MimicTellUnder" : "MimicTell", under ? f.rig.baseOrder - 4 : MimicFront + 4, m.total / 60f, false, under ? 1 : 2, (rib, now) =>
                {
                    if (!MimicPlaying(f, m, entry)) return false;
                    float t = f.MoveTime;
                    if (leaves >= 0f && t >= leaves)
                    {
                        leaves = -1f;
                        MimicLeave(f);
                    }
                    if (t >= loose) return false;
                    MimicFocus(rib, faults, f, hand == MimicPart.Both ? MimicPart.Right : hand, t - from, whole, false, rolled, under);
                    if (hand == MimicPart.Both) MimicFocus(rib, faults, f, MimicPart.Left, t - from, whole, false, rolled, under);
                    return true;
                });
            }
        }

        /// <summary>
        /// Whether the crescent is drawn back with its edge up (the clips' <c>roll</c>): the right one before a level or a low cut, the left one before a low one. The manifest has only the
        /// grip and the point, and from those two the edge looks forward and down.
        /// </summary>
        static bool MimicRolled(HitWindow w, MimicPart hand) => w != null && (hand == MimicPart.Right && w.strikeVector is StrikeVector.Mid or StrikeVector.Low || hand == MimicPart.Left && w.strikeVector == StrikeVector.Low);

        static bool MimicHidden(Fighter f, MimicPart part) =>
            f.Sprites is { } s && s.Point(part switch { MimicPart.Boot => SpritePoint.FootR, MimicPart.Right => SpritePoint.HandR, _ => SpritePoint.HandL }, out _, out bool hidden) && hidden;

        /// <summary>The frame a weapon comes away on: the next of the move's cues for it, or a little ahead of the next blow.</summary>
        static float MimicLoose(MoveDef m, float after)
        {
            float loose = float.MaxValue;
            foreach (var c in m.cues)
                if (c.frame > after && c.frame < loose && c.cue is HollowMimicMoves.LooseNearCue or HollowMimicMoves.LooseFarCue or HollowMimicMoves.LooseBothCue or HollowMimicMoves.LooseFootCue)
                    loose = c.frame;
            if (loose < float.MaxValue) return loose;
            var w = MimicBlow(m, after);
            return w != null ? w.from - 3 : after + 10;
        }

        /// <summary>
        /// <paramref name="t"/> frames into a gathering that is whole after <paramref name="whole"/>, on one of its weapons. <paramref name="under"/>: only while that hand is behind his
        /// body, else only while it is not. Of a crescent behind his head the point still catches the light, over everything: the windup must not go unseen.
        /// </summary>
        static void MimicFocus(Ribbon rib, Faults faults, Fighter f, MimicPart part, float t, float whole, bool ash, bool rolled = false, bool under = false)
        {
            float q = Mathf.Clamp01(t / whole);
            bool hidden = MimicHidden(f, part);
            float over = t - whole;
            if (q < 0.12f || under && !hidden) return;
            MimicPlace(f, part, out var grip, out var tip);
            faults.slip = 0.3f * (1f - q) * (1f - q);
            faults.gap = 0.035f * (1f - q);
            if (hidden && !under)
            {
                float gleam = Faults.Smooth(-4f, 0f, over) * (1f - Faults.Smooth(3f, 7f, over));
                if (gleam <= 0f || part == MimicPart.Boot) return;
                Vector2 ray = faults.along;
                faults.MoveTo(tip);
                for (int i = 0; i < 2; i++)
                {
                    float reach = (i == 0 ? 0.2f : 0.11f) * gleam;
                    faults.Sliver(rib, tip, ray, reach, reach, 0.024f * gleam, MimicInk, 0f, 0.012f, 0.5f);
                    faults.Sliver(rib, tip, ray, reach, reach, 0.024f * gleam, MimicHot, 0f, 0f, 0.5f);
                    ray = new Vector2(-ray.y, ray.x);
                }
                return;
            }
            Color body = ash ? Color.Lerp(MimicAshDark, MimicBody, q * q) : MimicBody, lit = ash ? Color.Lerp(MimicAshLit, MimicLit, q) : MimicLit;
            if (part == MimicPart.Boot)
            {
                Vector2 way = (tip - grip).normalized;
                Vector2 at = tip + way * 0.05f, d = new(-way.y, way.x);
                faults.MoveTo(at);
                float half = over < 3f ? 0.05f : 0.022f;
                faults.Sliver(rib, at, d, 0.17f, 0.17f, half, MimicInk, -0.01f, MimicOutline + MimicRimLight, 0.5f);
                faults.Sliver(rib, at, d, 0.17f, 0.17f, half, MimicPale, 0f, MimicRimLight, 0.5f);
                faults.Sliver(rib, at, d, 0.17f, 0.17f, half, body, 0.006f, 0f, 0.5f);
                faults.Sliver(rib, at, d, 0.13f, 0.13f, half * (over is >= 0f and < 3f ? 0.9f : 0.45f), over is >= 0f and < 3f ? MimicHot : lit, 0.006f, 0f, 0.5f);
                return;
            }
            faults.MoveTo(Vector2.Lerp(grip, tip, 0.4f));
            float face = f.Sprites != null ? f.Sprites.Facing : f.facing;
            if (rolled && (tip.x - grip.x) * face < -0.3f * (tip - grip).magnitude) face = -face;
            if (over < 0f)
            {
                faults.Crescent(rib, grip, tip, face, MimicInk, -0.01f, MimicOutline + MimicRimLight);
                faults.Crescent(rib, grip, tip, face, ash ? MimicAshLit : MimicPale, 0f, MimicRimLight);
                faults.Crescent(rib, grip, tip, face, body, 0.006f);
                faults.Crescent(rib, grip, tip, face, q > 0.75f ? MimicPale : lit, 0.006f, 0f, 0.6f);
            }
            else if (over < 3f)
            {
                faults.Crescent(rib, grip, tip, face, body, 0f, 0.024f);
                faults.Crescent(rib, grip, tip, face, MimicHot, 0f, 0.008f);
            }
            else faults.Crescent(rib, grip, tip, face, MimicPale, 0f, 0.006f, 0.62f);
        }

        // ---------------------------------------------------------------------------------------------- the cut

        /// <summary>
        /// The blow itself, from the frame the weapon comes away. A pale blade that isn't there closes on it from the other side and meets it on the frame that hits,
        /// so the two shut like the jaws of its stance. Behind the point runs the cut (<see cref="Faults.Stroke"/>), whole at first and then cracking from its tail.
        /// Until the blow is live it belongs to the move and goes with it. After that it fades where it is, within ten frames: it lies across Kage. Where the arm goes on
        /// to after the hit is no part of it.
        /// </summary>
        internal void MimicCut(Fighter f, MimicPart hand)
        {
            var m = f.move;
            var w = m != null ? MimicBlow(m, f.MoveTime) : null;
            if (w == null) return;
            hand = MimicStrikes(w, hand);
            bool both = hand == MimicPart.Both, blade = hand is MimicPart.Left or MimicPart.Right or MimicPart.Both;
            MimicPart first = both ? MimicPart.Right : hand;
            int entry = f.StateEntries;
            float loose = f.MoveTime, width = !blade ? 0.075f : w.heavy ? 0.16f : 0.13f, life = w.heavy ? 0.17f : 0.13f, follows = w.from + (w.heavy ? 3.5f : 2f);
            Way one = new(), two = both ? new Way() : null;
            Faults cracks = new(f.Pos, f.facing, 0.26f), others = both ? new Faults(f.Pos, f.facing, 0.24f) : null, jaws = blade ? new Faults(f.Pos, f.facing, 0.25f) : null;
            SpriteClip clip = null;
            int slot = 0;
            Vector2 stood = default;
            float last = 0f, struck = -1f, onto = 0f;
            bool crossed = both && w.strikeVector == StrikeVector.Mid;
            Vector2 metGrip = default, metTip = default;

            void Follow(float now)
            {
                if (f.Sprites is not { } s)
                {
                    MimicPlace(f, first, out var grip, out var tip);
                    one.Add(grip, tip, now, struck >= 0f, default);
                    if (both) { MimicPlace(f, MimicPart.Left, out grip, out tip); two.Add(grip, tip, now, struck >= 0f, default); }
                    return;
                }
                // every drawing since the last frame, each where the Mimic stood then
                int at = s.Clip.Slot(s.Exposure), begin = s.Clip == clip && at > slot ? Mathf.Max(slot + 1, at - 6) : at;
                float since = Mathf.Max(last, now - 1f / 30f);
                Vector2 step = s.Clip == clip ? (s.Stands - stood) / (at - begin + 1f) : default;
                for (int i = begin; i <= at; i++)
                {
                    float k = (i - begin + 1f) / (at - begin + 1f), time = Mathf.Lerp(since, now, k);
                    Vector2 back = s.Clip == clip ? (stood - s.Stands) * (1f - k) : default;
                    var image = s.Clip.images[s.Clip.drawings[i]];
                    if (MimicDrawn(s, image, first, out var grip, out var tip)) one.Add(grip + back, tip + back, time, struck >= 0f, step);
                    if (both && MimicDrawn(s, image, MimicPart.Left, out grip, out tip)) two.Add(grip + back, tip + back, time, struck >= 0f, step);
                }
                (clip, slot, stood) = (s.Clip, at, s.Stands);
            }

            MimicPiece(f, "MimicCut", MimicFront, (m.total + 6) / 60f + life, false, 4, (rib, now) =>
            {
                bool playing = MimicPlaying(f, m, entry);
                float t = playing ? f.MoveTime : float.MaxValue;
                if (!playing && struck < 0f) return false;
                if (playing && t <= follows) Follow(now);
                last = now;
                if (struck < 0f && t >= w.from)
                {
                    struck = now;
                    if (crossed) onto = MimicOnto(f, one, two);
                }
                // the two arcs of Yours leave the blades and cross on him, also while the hit-stop holds them
                if (crossed && struck >= 0f) cracks.push = others.push = new Vector2(f.facing * (onto + 0.16f * KMath.Apply(Ease.OutExpo, Mathf.Clamp01((now - struck) * 10f))), 0f);
                float shut = struck < 0f ? Mathf.Clamp01((t - loose) / Mathf.Max(1f, w.from - loose)) : 1f;
                if (blade)
                {
                    float gone = struck < 0f ? 0f : (now - struck) * 12f;
                    if (gone < 1f)
                    {
                        if (struck < 0f || gone == 0f) MimicMeets(f, m, w, first, shut, out metGrip, out metTip);
                        jaws.MoveTo(Vector2.Lerp(metGrip, metTip, 0.4f));
                        jaws.slip = struck < 0f ? 0.03f + 0.03f * (1f - shut) : 0.03f + 0.12f * KMath.Apply(Ease.OutExpo, gone);
                        jaws.gap = 0.012f + 0.15f * gone * gone;
                        float face = f.Sprites != null ? f.Sprites.Facing : f.facing;
                        // the other way round: a reflection has its edge on the wrong side
                        jaws.Crescent(rib, metGrip, metTip, -face, MimicDeep, -0.006f, 0.014f);
                        jaws.Crescent(rib, metGrip, metTip, -face, MimicLit.WithA(0.9f), 0.004f);
                        jaws.Crescent(rib, metGrip, metTip, -face, MimicPale, 0.004f, 0f, 0.62f);
                    }
                }
                // short and thin until it hits: what the weapon does before that is still half drawing back, and with it the path would have a corner
                float wide = width * Faults.Smooth(0.35f, 1f, shut), longest = Mathf.Lerp(0.6f, 2.2f, Mathf.InverseLerp(0.6f, 1f, shut));
                if (both) others.Stroke(rib, two, now, wide * 0.8f, life, longest, MimicInk, MimicDeep, MimicBody, MimicLit);
                cracks.Stroke(rib, one, now, wide, life, longest, MimicInk, MimicBody, MimicLit, struck >= 0f && now - struck < 0.05f ? MimicHot : MimicPale);
                return playing && t <= follows || now - Mathf.Max(one.Last, both ? two.Last : 0f) < life;
            });
        }

        /// <summary>Metres from where the two points have met to the middle of him, or a hand's breadth when nobody stands there.</summary>
        static float MimicOnto(Fighter f, Way one, Way two)
        {
            const float Least = 0.22f, Most = 0.5f;
            if (f.opponent == null) return Least;
            float gap = (f.opponent.Pos.x - 0.5f * (one.Point.x + two.Point.x)) * f.facing;
            return gap > 1f ? Least : Mathf.Clamp(gap, Least, Most);
        }

        /// <summary>
        /// Where the blade that isn't there is while the real one comes: mirrored on the line both will meet on, <paramref name="shut"/> of the way.
        /// </summary>
        static void MimicMeets(Fighter f, MoveDef m, HitWindow w, MimicPart part, float shut, out Vector2 grip, out Vector2 tip)
        {
            MimicPlace(f, part, out grip, out tip);
            Vector2 way = tip - grip, metGrip = grip, met = KMath.Dir(w.strikeVector switch { StrikeVector.HighOverhead => -18f, StrikeVector.Upward => 40f, StrikeVector.Low => -14f, _ => 2f });
            met.x *= f.facing;
            float length = way.magnitude;
            if (f.Sprites is { } s && s.Shows(m).Item1 is { } clip && clip == s.Clip && MimicDrawn(s, clip.images[clip.At(clip.Exposure(m, w.from))], part, out var g, out var p))
                (metGrip, met, length) = (g, (p - g).normalized, Mathf.Max(length, (p - g).magnitude));
            float line = KMath.Ang(met), off = Mathf.Clamp(Mathf.DeltaAngle(line, KMath.Ang(way)), -80f, 80f) * (1f - shut);
            float under = off * f.facing >= 0f ? -1f : 1f;
            grip = Vector2.Lerp(grip, metGrip, shut) + new Vector2(0f, under * 0.12f * (1f - shut));
            tip = grip + KMath.Dir(line - off) * length;
        }

        // ---------------------------------------------------------------------------------------------- contacts

        /// <summary>The frame a blow is live: a small flash where the two blades met, or the push of the ring or the boot. It stands for a miss too. A contact takes its place.</summary>
        internal void MimicSnap(Fighter f, MimicPart hand)
        {
            var m = f.move;
            var w = m != null ? MimicBlow(m, f.MoveTime) : null;
            hand = MimicStrikes(w, hand);
            bool blunt = hand is MimicPart.Ring or MimicPart.Boot, set = false;
            float face = f.facing, size = hand == MimicPart.Boot ? 0.95f : hand == MimicPart.Ring ? 0.7f : hand == MimicPart.Both ? 0.72f : 0.55f;
            Vector2 at = default, way = default;
            Faults cracks = null;
            MimicNow(f);
            Marks(f).snap = MimicPiece(f, "MimicSnap", MimicFront + 8, 9f / 60f, false, 1, (rib, now) =>
            {
                if (!set)
                {
                    // the drawing of this frame is up by now, slid to its blow
                    set = true;
                    MimicPlace(f, hand == MimicPart.Both ? MimicPart.Right : hand, out var grip, out at);
                    way = blunt ? new Vector2(face, 0f) : (at - grip).normalized;
                    if (hand == MimicPart.Both) { MimicPlace(f, MimicPart.Left, out _, out var other); at = (at + other) * 0.5f; }
                    cracks = new Faults(at, face, 0.13f * size, blunt ? 75f : 62f);
                }
                return blunt ? MimicPush(rib, cracks, at, way, size, now * 60f) : MimicBurst(rib, cracks, at, way, size, now * 60f, 7f);
            });
        }

        /// <summary>A blow of its own met him or his guard: with Yours, his shape comes along.</summary>
        internal void MimicLanded(Fighter f)
        {
            if (f.moves is HollowMimicMoves set && f.move == set.yours) MimicReturn(f);
        }

        /// <summary>
        /// A crescent, the knife or the thrown moon touched him: one long white sliver along the blow and a shorter one that comes the wrong way, whole for two frames.
        /// Then both break along the cracks and the slats fly past each other. On real time, so it opens in the hit-stop.
        /// </summary>
        internal void MimicImpact(Fighter f, Vector2 p, Vector2 dir, float size, bool strong)
        {
            var marks = Marks(f);
            MimicStop(marks.snap);
            marks.touched = Time.frameCount;
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : new Vector2(f.facing, 0f);
            var cracks = new Faults(p, d.x >= 0f ? 1f : -1f, 0.13f * size);
            MimicPiece(f, "MimicImpact", Order + 58, (strong ? 12f : 9f) / 60f, true, 5, (rib, now) => MimicBurst(rib, cracks, p, d, size, now * 60f, strong ? 12f : 9f));
            MimicSparks(f, p, d, strong || size > 1.1f ? 6 : 4, 34f, strong || size > 1.1f ? 7f : 5.5f);
        }

        /// <summary>The ring or the boot landed: no edge in it, only three bows of cracked air pushed on ahead.</summary>
        internal void MimicThud(Fighter f, Vector2 p, Vector2 dir, float size)
        {
            var marks = Marks(f);
            MimicStop(marks.snap);
            Vector2 d = new(dir.x >= 0f ? 1f : -1f, 0f);
            var cracks = new Faults(p, d.x, 0.13f * size, 75f);
            MimicPiece(f, "MimicThud", Order + 58, 9f / 60f, true, 5, (rib, now) => MimicPush(rib, cracks, p - d * 0.06f, d, size, now * 60f));
            MimicSparks(f, p, d, 3, 50f, 4.5f);
        }

        /// <summary>His guard held: a pale sliver runs along it and splits in two. Nothing goes through.</summary>
        internal void MimicGuarded(Fighter f, Vector2 p, Vector2 dir)
        {
            var marks = Marks(f);
            MimicStop(marks.snap);
            marks.touched = Time.frameCount;
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : new Vector2(f.facing, 0f), along = new(-d.y, d.x);
            if (along.y < 0f) along = -along;
            var cracks = new Faults(p, d.x >= 0f ? 1f : -1f, 0.16f, 20f);
            MimicPiece(f, "MimicGuarded", Order + 58, 8f / 60f, true, 5, (rib, now) =>
            {
                float t = now * 60f, u = t / 8f, half = 0.03f * (1f - u * u);
                cracks.slip = 0.1f * KMath.Apply(Ease.OutExpo, Mathf.Clamp01((t - 1f) / 5f));
                cracks.gap = 0.05f * Faults.Smooth(1f, 6f, t);
                float reach = 0.3f * KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.4f + u));
                cracks.Sliver(rib, p, along, reach, reach, half, MimicInk, -0.01f, MimicOutline, 0.5f);
                cracks.Sliver(rib, p, along, reach, reach, half, t < 2f ? MimicHot : MimicLit, 0.006f, 0f, 0.5f);
                return true;
            });
            MimicSparks(f, p, -d, 3, 55f, 4.5f);
        }

        static bool MimicBurst(Ribbon rib, Faults cracks, Vector2 p, Vector2 d, float size, float t, float life)
        {
            float u = t / life;
            if (u >= 1f) return false;
            cracks.slip = 0.12f * size * KMath.Apply(Ease.OutExpo, Mathf.Clamp01((t - 1f) / 5f));
            cracks.gap = 0.03f * size * Faults.Smooth(1f, 7f, t);
            // the wrong way: the blow in the mirror of the cracks
            Vector2 wrong = cracks.along * (2f * Vector2.Dot(d, cracks.along)) - d;
            float thin = 1f - Mathf.Pow(u, 1.6f), grow = t < 1f ? 0.8f : 1f, eaten = 0.24f * u * u;
            bool open = t > 1f;
            for (int i = 0; i < 2; i++)
            {
                float k = size * (i == 0 ? 0.55f : 1f) * grow, half = 0.058f * k * thin;
                Vector2 way = i == 0 ? wrong : d;
                cracks.Sliver(rib, p, way, (0.36f - eaten) * k, 0.66f * k, half, MimicInk, open ? -0.012f : 0f, 0.016f, 0.36f);
                cracks.Sliver(rib, p, way, (0.36f - eaten) * k, 0.66f * k, half, i == 0 ? MimicDeep : MimicBody, open ? 0.01f : 0f, 0f, 0.36f);
                cracks.Sliver(rib, p, way, (0.33f - eaten) * k, 0.6f * k, half * (t < 2f ? 0.88f : 0.46f), t < 3f ? MimicHot : MimicPale, open ? 0.01f : 0f, 0f, 0.36f);
            }
            return true;
        }

        static readonly Vector3[] MimicBows = { new(0.02f, 0.2f, 0.06f), new(0.15f, 0.15f, 0.04f), new(0.26f, 0.09f, 0.026f) };      // ahead, half its length, half its width

        static bool MimicPush(Ribbon rib, Faults cracks, Vector2 p, Vector2 d, float size, float t)
        {
            float u = t / 8f;
            if (u >= 1f) return false;
            Vector2 across = new(-d.y, d.x);
            cracks.slip = 0.1f * size * KMath.Apply(Ease.OutExpo, Mathf.Clamp01((t - 1f) / 5f));
            cracks.gap = 0.03f * size * Faults.Smooth(1f, 6f, t);
            float go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.3f + u)), thin = 1f - Mathf.Pow(u, 1.5f);
            bool open = t > 1f;
            foreach (var b in MimicBows)
            {
                Vector2 at = p + d * (b.x * size * go);
                float half = b.z * size * thin, reach = b.y * size;
                cracks.Sliver(rib, at, across, reach, reach, half, MimicInk, open ? -0.012f : 0f, MimicOutline, 0.5f, -0.1f * size);
                cracks.Sliver(rib, at, across, reach, reach, half, MimicBody, open ? 0.008f : 0f, 0f, 0.5f, -0.1f * size);
                cracks.Sliver(rib, at, across, reach * 0.9f, reach * 0.9f, half * 0.5f, t < 2f ? MimicHot : MimicPale, open ? 0.008f : 0f, 0f, 0.5f, -0.1f * size);
            }
            return true;
        }
    }

    /// <summary>
    /// The Hollow Mimic's combat look: its contacts, in place of the shared burst. Its cuts are drawn from the cues of its moves, so it has no weapon trails, not on a rig either.
    /// <see cref="CombatLook"/> has to list it.
    /// </summary>
    public sealed class HollowMimicLook : CombatLook
    {
        sealed class NoTrail : WeaponTrail
        {
            public override void Tick(bool emit, Vector2 inner, Vector2 outer) { }
            public override void Dispose() { }
        }

        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) => new NoTrail();

        /// <summary>The held crescents are lit already, and the shared flash ahead of a blow plays as well.</summary>
        public override bool Glint(Fighter f) => true;

        /// <summary>
        /// The way the drawn blow goes. The fight's own direction is the hidden blade's in that one frame, and that turns about its grip: a level cut came out upright.
        /// </summary>
        static Vector2 Along(Fighter a, HitWindow w, Vector2 dir) => w.points is { Length: > 0 } ? Vfx.MimicWay(w, a.facing) : dir;

        public override bool Hit(Fighter a, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            var v = Vfx.I;
            if (v == null || a == null) return false;
            bool strong = w.heavy || w.launch || crit;
            v.MimicLanded(a);
            dir = Along(a, w, dir);
            if (w.points is { Length: > 0 } && w.points[0] is HitPoint.Fist or HitPoint.FootN) v.MimicThud(a, p, dir, w.points[0] == HitPoint.Fist ? 0.95f : 1.25f);
            else v.MimicImpact(a, p, dir, w.points == null ? 1.15f : strong ? 1.18f : 1f, strong);
            return true;
        }

        public override bool Block(Fighter a, Vector2 p, Vector2 dir, HitWindow w)
        {
            var v = Vfx.I;
            if (v == null || a == null) return false;
            v.MimicLanded(a);
            v.MimicGuarded(a, p, Along(a, w, dir));
            return true;
        }
    }
}
