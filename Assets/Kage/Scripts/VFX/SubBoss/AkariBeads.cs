using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>What Akari strikes with. Front is her left side, ahead of her and further from us, rear her right side, nearer to us.</summary>
    internal enum AkariLimb { FrontFist, RearFist, FrontHeel, RearHeel, FrontElbow, RearElbow, FrontKnee, RearKnee }

    /// <summary>Where Akari's places are as she is seen: on her drawing, or on the rig while she has none.</summary>
    internal static class AkariBody
    {
        internal static float Facing(Fighter f) => f == null ? 1f : (f.Sprites != null ? f.Sprites.Facing : f.facing) < 0f ? -1f : 1f;
        internal static float Floor(Fighter f) => f != null && f.rig != null ? f.rig.groundY : 0f;
        internal static bool Playing(Fighter f, MoveDef m) => TsugumiPlaces.Playing(f, m);
        internal static bool Reels(Fighter f) => TsugumiPlaces.Reels(f);

        static bool Point(Fighter f, SpritePoint point, out Vector2 at)
        {
            at = default;
            return f.Sprites != null && f.Sprites.Point(point, out at, out _);
        }

        /// <summary>The fist or the heel.</summary>
        internal static Vector2 At(Fighter f, AkariLimb limb)
        {
            if (f == null || f.rig == null) return default;
            var point = limb switch
            {
                AkariLimb.FrontFist => SpritePoint.HandL, AkariLimb.RearFist => SpritePoint.HandR, AkariLimb.FrontHeel => SpritePoint.FootL, AkariLimb.RearHeel => SpritePoint.FootR,
                AkariLimb.FrontElbow => SpritePoint.ElbowL, AkariLimb.RearElbow => SpritePoint.ElbowR, AkariLimb.FrontKnee => SpritePoint.KneeL, _ => SpritePoint.KneeR,
            };
            if (Point(f, point, out var at)) return at;
            var bone = limb switch
            {
                AkariLimb.FrontFist => B.HandF, AkariLimb.RearFist => B.HandN, AkariLimb.FrontHeel => B.FootF, AkariLimb.RearHeel => B.FootN,
                AkariLimb.FrontElbow => B.ArmFL, AkariLimb.RearElbow => B.ArmNL, AkariLimb.FrontKnee => B.LegFL, _ => B.LegNL,
            };
            return f.rig.World(bone, Vector2.zero);
        }

        /// <summary>The joint that belongs to it: the elbow behind a fist, and the fist behind an elbow that strikes.</summary>
        internal static AkariLimb Other(AkariLimb limb) => (AkariLimb)(((int)limb + 4) % 8);

        internal static bool Fist(AkariLimb limb) => limb is AkariLimb.FrontFist or AkariLimb.RearFist;

        /// <summary>
        /// An elbow and a knee have their fist and their heel for a name in the fight. The drawing knows better: whichever of the two lies nearer to where it lands is what strikes.
        /// </summary>
        internal static AkariLimb Really(Fighter f, HitWindow w, AkariLimb limb)
        {
            if (w == null || f == null || !f.IsAttacking || f.move == null || !f.move.hits.Contains(w)) return limb;
            foreach (var p in w.points) if (p == HitPoint.KneeN) return AkariLimb.RearKnee;
            var s = f.Sprites;
            if (s == null) return limb;
            var (clip, _) = s.Shows(f.move);
            if (clip?.images == null) return limb;
            var image = clip.images[clip.At(clip.Exposure(f.move, w.from + 1))];
            static SpritePoint Place(AkariLimb l) => l switch
            {
                AkariLimb.FrontFist => SpritePoint.HandL, AkariLimb.RearFist => SpritePoint.HandR, AkariLimb.FrontHeel => SpritePoint.FootL, AkariLimb.RearHeel => SpritePoint.FootR,
                AkariLimb.FrontElbow => SpritePoint.ElbowL, AkariLimb.RearElbow => SpritePoint.ElbowR, AkariLimb.FrontKnee => SpritePoint.KneeL, _ => SpritePoint.KneeR,
            };
            if (image.contact is not { Length: 2 } || !image.Point(Place(limb), out var end, out _) || !image.Point(Place(Other(limb)), out var joint, out _)) return limb;
            Vector2 lands = new(image.contact[0], image.contact[1]);
            return (joint - lands).sqrMagnitude < (end - lands).sqrMagnitude * 0.8f ? Other(limb) : limb;
        }

        /// <summary>What she sends a ring off with, <paramref name="seconds"/> from now, in a move that strikes with nothing: the hand that is then furthest ahead in the drawing, or the heel for the wave of a kick.</summary>
        internal static bool Sends(Fighter f, float seconds, out AkariLimb limb)
        {
            limb = AkariLimb.FrontFist;
            var s = f != null ? f.Sprites : null;
            if (s == null || !f.IsAttacking || f.move == null) return false;
            var (clip, _) = s.Shows(f.move);
            if (clip?.images == null) return false;
            var image = clip.images[clip.At(clip.Exposure(f.move, f.moveFrame + seconds * 60f * Mathf.Max(0.1f, f.PlaybackRate)))];
            bool kick = f.move.id.Contains("crimsonWave");
            if (!image.Point(kick ? SpritePoint.FootL : SpritePoint.HandL, out var front, out _) || !image.Point(kick ? SpritePoint.FootR : SpritePoint.HandR, out var rear, out _)) return false;
            limb = front.x >= rear.x ? kick ? AkariLimb.FrontHeel : AkariLimb.FrontFist : kick ? AkariLimb.RearHeel : AkariLimb.RearFist;
            return true;
        }

        internal static Vector2 Chest(Fighter f)
        {
            if (f == null || f.rig == null) return default;
            return Point(f, SpritePoint.Chest, out var at) ? at : f.Sprites != null ? f.Sprites.Stands + Vector2.up * 1.5f : f.rig.World(B.Chest, Vector2.zero);
        }

        internal static Vector2 Hips(Fighter f)
        {
            if (f == null || f.rig == null) return default;
            return Point(f, SpritePoint.Hips, out var at) ? at : f.Sprites != null ? f.Sprites.Stands + Vector2.up * 1.1f : f.rig.World(B.Hips, Vector2.zero);
        }

        internal static Vector2 Eyes(Fighter f)
        {
            if (f == null || f.rig == null) return default;
            return Point(f, SpritePoint.Eyes, out var at) ? at : f.Sprites != null ? f.Sprites.Stands + new Vector2(f.Sprites.Facing * 0.14f, 2f) : f.rig.World(B.Head, new Vector2(0.06f, 0.06f));
        }

        /// <summary>The deck under the middle of her two boots.</summary>
        internal static Vector2 Deck(Fighter f)
        {
            if (f == null) return default;
            float x = Point(f, SpritePoint.FootR, out var r) && Point(f, SpritePoint.FootL, out var l) ? (r.x + l.x) * 0.5f : f.Pos.x;
            return new Vector2(x, Floor(f));
        }

        /// <summary>What a blow strikes with. The elbow has no name of its own and counts as its fist. False when it strikes with neither fist nor heel.</summary>
        internal static bool Strikes(HitWindow w, out AkariLimb limb, out bool both)
        {
            limb = AkariLimb.FrontFist;
            both = false;
            if (w?.points == null) return false;
            bool any = false, front = false, rear = false;
            foreach (var p in w.points)
            {
                AkariLimb? is_ = p switch
                {
                    HitPoint.FistF or HitPoint.Blade or HitPoint.Hilt => AkariLimb.FrontFist,
                    HitPoint.Fist or HitPoint.BladeN => AkariLimb.RearFist,
                    HitPoint.FootF or HitPoint.ShinF => AkariLimb.FrontHeel,
                    HitPoint.FootN or HitPoint.ShinN or HitPoint.KneeN => AkariLimb.RearHeel,
                    _ => null,
                };
                if (is_ is not { } found) continue;
                front |= found == AkariLimb.FrontFist;
                rear |= found == AkariLimb.RearFist;
                if (!any) limb = found;
                any = true;
            }
            both = front && rear;
            return any;
        }

        /// <summary>The next blow of the move she is in, or the one that is open.</summary>
        internal static HitWindow Next(Fighter f)
        {
            if (f == null || !f.IsAttacking || f.move == null) return null;
            HitWindow next = null;
            foreach (var w in f.move.hits) if (w.to >= f.moveFrame && (next == null || w.from < next.from)) next = w;
            return next;
        }
    }

    // ================================================================================================ how her rings move

    /// <summary>
    /// A bead on an invisible string. It comes after what it follows by a few frames, swings past it and settles: a weight on a spring whose lag is given in frames of a sixtieth.
    /// </summary>
    internal struct Bead
    {
        /// <summary>How far it swings past. 1 would stop dead, 0 would never stop.</summary>
        const float Damping = 0.56f, Finest = 1f / 240f;

        public Vector2 at, way;

        public void Put(Vector2 p) => (at, way) = (p, Vector2.zero);

        public void Follow(Vector2 goal, float lagFrames, float dt)
        {
            if (dt <= 0f) return;
            float w = 2f * Damping / (Mathf.Max(0.5f, lagFrames) / 60f);
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt / Finest), 1, 16);
            float h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                way += (w * w * (goal - at) - 2f * Damping * w * way) * h;
                at += way * h;
            }
        }
    }

    /// <summary>The four ways her rings move, one for all of her effects.</summary>
    internal static class AkariBeads
    {
        /// <summary>Frames a string is behind the hand that leads it: its first bead and its last.</summary>
        internal const float FirstLag = 5f, LastLag = 7f;

        internal static float Lag(int i, int n) => n < 2 ? FirstLag : Mathf.Lerp(FirstLag, LastLag, i / (n - 1f));

        /// <summary>A place on a circle about a body, tilted by <paramref name="tilt"/> degrees and seen from a little above. Its z is above 0 on the half that is before the body.</summary>
        internal static Vector3 Round(Vector2 middle, float deg, float r, float tilt, float open = 0.3f)
        {
            float a = deg * Mathf.Deg2Rad, s = Mathf.Sin(a);
            Vector2 p = KMath.Rot(new Vector2(Mathf.Cos(a) * r, -s * r * open), tilt);
            return new Vector3(middle.x + p.x, middle.y + p.y, s);
        }

        /// <summary>What a ring on that circle turns about, so that it lies along its way as a bead does.</summary>
        internal static Vector3 RoundAxis(float deg, float tilt, float open = 0.3f)
        {
            float a = deg * Mathf.Deg2Rad;
            Vector2 p = KMath.Rot(new Vector2(-Mathf.Sin(a), -Mathf.Cos(a) * open), tilt);
            return new Vector3(p.x, p.y, Mathf.Cos(a) * 0.95f);
        }

        /// <summary>
        /// Rings that are called together: from <paramref name="from"/> to <paramref name="to"/>, first a little away from it, then in a narrowing turn of <paramref name="turn"/> degrees, <paramref name="u"/> 0 to 1,
        /// past the middle at the end and back.
        /// </summary>
        internal static Vector2 Gather(Vector2 from, Vector2 to, float turn, float u)
        {
            u = Mathf.Clamp01(u);
            float near = u < 0.18f ? 1f + 0.12f * Mathf.Sin(u / 0.18f * Mathf.PI * 0.5f) : Mathf.Lerp(1.12f, 0f, KMath.Apply(Ease.InQuad, (u - 0.18f) / 0.66f));
            if (u > 0.84f) near = -0.1f * Mathf.Sin((u - 0.84f) / 0.16f * Mathf.PI);
            return to + KMath.Rot(from - to, turn * u * u) * near;
        }

        /// <summary>A lash: how much of its length bead <paramref name="i"/> has gone, <paramref name="t"/> frames after it left the hand. The nearest is out first, all of them go a little too far, hang and come home.</summary>
        internal static float Lash(int i, int n, float t, float outFrames, float hold, float homeFrames)
        {
            float late = (t - 1.1f * i) / outFrames;
            if (late <= 0f) return 0f;
            if (late < 1f) return 1.06f * KMath.Apply(Ease.OutCubic, late);
            float back = (t - outFrames - hold - 0.6f * (n - 1 - i)) / homeFrames;
            if (back <= 0f) return 1f + 0.06f * Mathf.Exp(-(late - 1f) * outFrames / 1.5f);
            return 1f - KMath.Apply(Ease.InOutQuad, back);
        }
    }

    /// <summary>Where her fists and heels were over the last frames, which is all a string needs to know of her. A blow's streak and every ring that follows a hand read it.</summary>
    internal sealed class AkariHands
    {
        const int Kept = 24, Limbs = 8;
        readonly Vector2[,] _was = new Vector2[Limbs, Kept];
        int _head, _count;
        float _facing;
        internal readonly Fighter f;

        internal AkariHands(Fighter f) => this.f = f;

        internal void Step(float dt)
        {
            if (f == null || f.rig == null) return;
            float face = AkariBody.Facing(f);
            Vector2 now = AkariBody.At(f, AkariLimb.RearFist);
            // she turned, or is somewhere else: no path joins the two
            if (_count > 0 && (_facing * face < 0f || (now - _was[(int)AkariLimb.RearFist, _head]).sqrMagnitude > 2.2f)) _count = 0;
            _facing = face;
            if (dt > 0f || _count == 0) { _head = (_head + 1) % Kept; _count = Mathf.Min(Kept, _count + 1); }
            for (int i = 0; i < Limbs; i++) _was[i, _head] = AkariBody.At(f, (AkariLimb)i);
        }

        internal int Count => _count;
        internal Vector2 Now(AkariLimb limb) => _was[(int)limb, _head];
        internal Vector2 Joint(AkariLimb limb) => Now(AkariBody.Other(limb));

        /// <summary>From the elbow to the fist, or from the knee to the heel: length 1.</summary>
        internal Vector2 Along(AkariLimb limb)
        {
            Vector2 d = Now(limb) - Joint(limb);
            return d.sqrMagnitude > 1e-6f ? d.normalized : new Vector2(_facing, 0f);
        }

        /// <summary>Where it was that many frames ago.</summary>
        internal Vector2 Past(AkariLimb limb, float frames)
        {
            frames = Mathf.Clamp(frames, 0f, Mathf.Max(0, _count - 1));
            int a = (int)frames, b = Mathf.Min(a + 1, Mathf.Max(0, _count - 1));
            return Vector2.Lerp(_was[(int)limb, (_head - a + Kept) % Kept], _was[(int)limb, (_head - b + Kept) % Kept], frames - a);
        }
    }
}
