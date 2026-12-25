using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Places on Tsugumi as she is seen: on her drawing, or on the rig while she has no sprite set. The hidden skeleton is not where the drawing is, so nothing of
    /// hers asks it for anything while there is a drawing.
    /// </summary>
    internal static class TsugumiPlaces
    {
        /// <summary>
        /// Which of her knives. Far is the one in her left hand, away from the camera: the rig's Sword, <see cref="HitPoint.Blade"/>, and the drawing's second weapon
        /// (<see cref="SpriteBridge.OffWeapon"/>). Near is the one in her right hand: the rig's HandN, <see cref="HitPoint.BladeN"/>, and the drawing's first weapon.
        /// </summary>
        internal enum Knife { Far, Near }

        /// <summary>
        /// Her drawing, on the frame the fight has reached. A move's cues play before the frame is drawn, so it is shown first, without moving its clock on.
        /// </summary>
        internal static SpriteBridge Now(Fighter f)
        {
            var s = f != null ? f.Sprites : null;
            if (s != null && f.IsAttacking && !f.rig.PaintingHeld)
            {
                var (clip, exposure) = s.Shows(f.move);
                if (clip != s.Clip || exposure != s.Exposure) s.Draw(0f);
            }
            return s;
        }

        static Vector2 At(SpriteBridge s, SpriteClip clip, float[] uv) => SpriteFighterView.Anchor(clip, uv, s.Stands, s.Facing, s.Scale);

        /// <summary>A knife from its grip to its point. False when the drawing has none in that hand; the other one is given then.</summary>
        internal static bool Blade(Fighter f, Knife which, out Vector2 grip, out Vector2 tip)
        {
            var s = f.Sprites;
            if (s != null)
            {
                if (which == Knife.Far && s.OffWeapon(0f, out grip) && s.OffWeapon(1f, out tip)) return true;
                grip = s.Weapon(0f);
                tip = s.Weapon(1f);
                return which == Knife.Near;
            }
            if (which == Knife.Near)
            {
                grip = f.rig.World(B.HandN, f.NearBladeBaseLocal);
                tip = f.rig.World(B.HandN, f.NearBladeTipLocal);
                return true;
            }
            grip = f.rig.World(B.Sword, f.BladeBaseLocal);
            tip = f.rig.World(B.Sword, f.BladeTipLocal);
            return true;
        }

        /// <summary>A place along a knife, 0 at its grip to 1 at its point.</summary>
        internal static Vector2 On(Fighter f, Knife which, float along)
        {
            Blade(f, which, out var grip, out var tip);
            return Vector2.LerpUnclamped(grip, tip, along);
        }

        internal static Vector2 Hand(Fighter f, Knife which)
        {
            if (f.Sprites == null) return f.rig.World(which == Knife.Near ? B.HandN : B.HandF, Vector2.zero);
            return Point(f, which == Knife.Near ? SpritePoint.HandR : SpritePoint.HandL, On(f, which, 0f));
        }

        static Vector2 Point(Fighter f, SpritePoint point, Vector2 without) => f.Sprites != null && f.Sprites.Point(point, out var at, out _) ? at : without;

        internal static Vector2 Eyes(Fighter f) => f.Sprites != null ? Point(f, SpritePoint.Eyes, f.Pos + new Vector2(f.facing * 0.14f, 2.0f)) : f.rig.World(B.Head, new Vector2(0.06f, 0.06f));

        internal static Vector2 Chest(Fighter f) => f.Sprites != null ? Point(f, SpritePoint.Chest, f.Pos + Vector2.up * 1.45f) : f.rig.World(B.Chest, Vector2.zero);

        internal static Vector2 Hips(Fighter f) => f.Sprites != null ? Point(f, SpritePoint.Hips, f.Pos + Vector2.up * 1.05f) : f.rig.World(B.Hips, Vector2.zero);

        /// <summary>The floor she stands on or is above.</summary>
        internal static float Floor(Fighter f) => f.rig != null ? f.rig.groundY : 0f;

        /// <summary>The deck under the lower of her feet.</summary>
        internal static Vector2 Feet(Fighter f)
        {
            Vector2 r = Point(f, SpritePoint.FootR, f.Pos), l = Point(f, SpritePoint.FootL, f.Pos);
            return new Vector2(r.y <= l.y ? r.x : l.x, Floor(f));
        }

        /// <summary>The part that strikes in the drawing on show, and the joint it swings from: a knee, an elbow, a heel, a brow.</summary>
        internal static void Limb(Fighter f, HitWindow w, out Vector2 joint, out Vector2 end)
        {
            var kind = w != null && w.points != null && w.points.Length > 0 ? w.points[0] : HitPoint.FootN;
            if (f.Sprites != null)
            {
                end = f.Sprites.Contact;
                joint = Point(f, kind is HitPoint.Fist or HitPoint.FistF or HitPoint.Hilt or HitPoint.Head ? SpritePoint.Chest : SpritePoint.Hips, f.Pos + Vector2.up);
                return;
            }
            var (mid, last) = kind switch
            {
                HitPoint.Fist => (B.ArmNL, B.HandN),
                HitPoint.FistF or HitPoint.Hilt => (B.ArmFL, B.HandF),
                HitPoint.FootF or HitPoint.ShinF => (B.LegFL, B.FootF),
                HitPoint.KneeN => (B.LegNU, B.LegNL),
                HitPoint.Head => (B.Chest, B.Head),
                _ => (B.LegNL, B.FootN),
            };
            joint = f.rig.World(mid, Vector2.zero);
            end = f.rig.World(last, Vector2.zero);
        }

        /// <summary>A place on her that an effect rides: one of her knives near its point, or a joint of her body.</summary>
        internal readonly struct Spot
        {
            readonly int _kind;                 // 0 the far knife, 1 the near one, 2 a joint
            readonly SpritePoint _point;
            readonly B _bone;

            internal Spot(Knife knife) { _kind = knife == Knife.Near ? 1 : 0; _point = SpritePoint.HandR; _bone = B.Sword; }
            internal Spot(SpritePoint point, B bone) { _kind = 2; _point = point; _bone = bone; }

            internal bool Limb => _kind == 2;
            /// <summary>The knife it is on; the far one for a joint.</summary>
            internal Knife Which => _kind == 1 ? Knife.Near : Knife.Far;
            internal Vector2 At(Fighter f) => _kind == 1 ? On(f, Knife.Near, 0.86f) : _kind == 0 ? On(f, Knife.Far, 0.86f)
                : f.Sprites != null ? Point(f, _point, f.Sprites.Contact) : f.rig.World(_bone, Vector2.zero);
        }

        static bool Same(float[] a, float[] b) => a != null && b != null && a.Length == 2 && b.Length == 2 && Mathf.Abs(a[0] - b[0]) + Mathf.Abs(a[1] - b[1]) < 1e-4f;

        /// <summary>Whether a window strikes with a knife at all, and with which. Her drawing has the last word: a take may cut with the other hand.</summary>
        internal static void Knives(Fighter f, MoveDef m, HitWindow w, out bool far, out bool near)
        {
            far = near = false;
            if (w.points == null) return;
            foreach (var p in w.points) { far |= p == HitPoint.Blade; near |= p == HitPoint.BladeN; }
            if (far == near || f.Sprites == null) return;
            var image = Strike(f, m, w);
            if (Same(image.contact, image.Off_Tip)) (far, near) = (true, false);
            else if (Same(image.contact, image.Blade_Tip)) (far, near) = (false, true);
        }

        /// <summary>The drawing on which a window opens.</summary>
        static SpriteDrawing Strike(Fighter f, MoveDef m, HitWindow w)
        {
            var (clip, _) = f.Sprites.Shows(m);
            return clip.images[clip.At(clip.Exposure(m, w.from))];
        }

        /// <summary>What a window strikes with: a knife, or the joint of hers that is nearest to the drawn contact.</summary>
        internal static Spot Strikes(Fighter f, MoveDef m, HitWindow w)
        {
            Knives(f, m, w, out bool far, out bool near);
            if (far || near) return new Spot(far ? Knife.Far : Knife.Near);
            var kind = w.points != null && w.points.Length > 0 ? w.points[0] : HitPoint.FootN;
            bool foot = kind is HitPoint.FootN or HitPoint.FootF or HitPoint.ShinN or HitPoint.ShinF, knee = kind == HitPoint.KneeN;
            var bone = foot ? kind is HitPoint.FootF or HitPoint.ShinF ? B.FootF : B.FootN : knee ? B.LegNL : kind == HitPoint.Head ? B.Head : kind == HitPoint.Fist ? B.HandN : B.HandF;
            var best = foot ? SpritePoint.FootR : knee ? SpritePoint.KneeR : kind == HitPoint.Head ? SpritePoint.Eyes : SpritePoint.HandL;
            if (f.Sprites == null || kind == HitPoint.Head) return new Spot(best, bone);
            var image = Strike(f, m, w);
            float least = float.MaxValue;
            foreach (var point in foot ? Feet2 : knee ? Knees : Arms)
            {
                if (image.contact == null || !image.Point(point, out var at, out _)) continue;
                float d = (at - new Vector2(image.contact[0], image.contact[1])).sqrMagnitude;
                if (d < least) (least, best) = (d, point);
            }
            return new Spot(best, bone);
        }
        static readonly SpritePoint[] Feet2 = { SpritePoint.FootR, SpritePoint.FootL }, Knees = { SpritePoint.KneeR, SpritePoint.KneeL },
            Arms = { SpritePoint.HandL, SpritePoint.HandR, SpritePoint.ElbowL, SpritePoint.ElbowR };

        /// <summary>The two soul vials on the brim of her hat, before her face and behind her head.</summary>
        internal static void Vials(Fighter f, out Vector2 front, out Vector2 back)
        {
            if (f.Sprites != null)
            {
                Vector2 eyes = Eyes(f);
                front = eyes + new Vector2(f.facing * 0.34f, -0.04f);
                back = eyes + new Vector2(-f.facing * 0.42f, -0.07f);
                return;
            }
            Vector2 head = f.rig.World(B.Head, Vector2.zero);
            front = head + new Vector2(f.facing * 0.3f, 0.04f);
            back = head + new Vector2(-f.facing * 0.3f, 0.04f);
        }

        /// <summary>
        /// The hand that lets a knife go on <paramref name="frame"/>: the one that is nearer to <paramref name="from"/> (metres ahead of her and up) in the drawing of that frame.
        /// On the rig it is always the near one.
        /// </summary>
        internal static Knife Throws(Fighter f, MoveDef m, int frame, Vector2 from)
        {
            var s = Now(f);
            if (s == null) return Knife.Near;
            var (clip, _) = s.Shows(m);
            var image = clip.images[clip.At(clip.Exposure(m, frame))];
            if (!image.Point(SpritePoint.HandR, out var r, out _) || !image.Point(SpritePoint.HandL, out var l, out _)) return Knife.Near;
            Vector2 at = f.Pos + new Vector2(f.facing * from.x, from.y);
            float right = (At(s, clip, new[] { r.x, r.y }) - at).sqrMagnitude, left = (At(s, clip, new[] { l.x, l.y }) - at).sqrMagnitude;
            return right <= left ? Knife.Near : Knife.Far;
        }

        /// <summary>Whether she still plays <paramref name="m"/>: what rides a move ends with it, however it ends.</summary>
        internal static bool Playing(Fighter f, MoveDef m) => f != null && f.rig != null && f.state == FState.Attack && f.move == m;

        /// <summary>Whether she has been struck and has no say in what she does.</summary>
        internal static bool Reels(Fighter f) => f.state is FState.Hitstun or FState.Blockstun or FState.Launched or FState.Down or FState.Thrown or FState.KO;

        /// <summary>He has just struck what <paramref name="m"/> held out: her answer has begun, but the fight still holds its breath on its first frame.</summary>
        internal static bool Caught(Fighter f, MoveDef m) => m.counterAnswer != null && Playing(f, m.counterAnswer) && f.MoveTime < 0.5f;

        /// <summary><paramref name="p"/>, or where the line from it to <paramref name="other"/> comes up through the deck: nothing of hers is seen below it.</summary>
        internal static Vector2 OnDeck(Vector2 p, Vector2 other, float floor)
        {
            if (p.y >= floor) return p;
            if (other.y <= floor) return new Vector2(p.x, floor);
            return Vector2.Lerp(p, other, (floor - p.y) / (other.y - p.y));
        }

        /// <summary>
        /// Where a blow of hers is shown to land. The fight measures it on the skeleton; when that is more than a hand's breadth from the knife or limb she is drawn with, it is brought to within
        /// that of it. A knife she has let go lands where it is.
        /// </summary>
        internal static Vector2 Lands(Fighter f, HitWindow w, Vector2 p)
        {
            if (f == null || f.rig == null || w == null || !f.IsAttacking || !f.move.hits.Contains(w)) return p;
            f.Sprites?.Draw(0f);        // not Now: in a fast step one picture stays for several ticks, and this asks where it is by now
            var spot = Strikes(f, f.move, w);
            Vector2 near;
            if (spot.Limb) near = spot.At(f);
            else
            {
                Blade(f, spot.Which, out var grip, out var tip);
                Vector2 along = tip - grip;
                near = grip + along * Mathf.Clamp01(Vector2.Dot(p - grip, along) / Mathf.Max(1e-4f, along.sqrMagnitude));
            }
            Vector2 off = p - near;
            const float Hand = 0.24f;
            return off.sqrMagnitude > Hand * Hand ? near + off.normalized * Hand : p;
        }
    }
}
