using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>Places on Raikon's drawing. His part set supplies any point the sheet does not name.</summary>
    internal static class RaikonAnchors
    {
        // Move cues run before LateUpdate. Show this move frame, including its strike slide, without advancing the drawing's clock.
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

        internal static Vector2 Blade(Fighter f, float along, Vector2 fallback = default) =>
            Now(f)?.Weapon(along) ?? (f != null && f.rig != null ? f.rig.World(B.Sword, f.BladeTipLocal * along) : fallback);

        internal static Vector2 Hilt(Fighter f) => Now(f)?.Weapon(0f) ?? f.rig.World(B.Sword, f.BladeBaseLocal);

        internal static Vector2 Point(Fighter f, SpritePoint point, Vector2 fallback) =>
            Now(f) is { } s && s.Point(point, out var at, out _) ? at : fallback;

        // The sword is in HandF, his right. LegN is the near kicking leg. A take can strike with either side.
        internal static Vector2 Body(Fighter f, B bone, Vector2 fallback = default)
        {
            if (f == null || f.rig == null) return fallback;
            var point = bone switch
            {
                B.HandF => SpritePoint.HandR, B.HandN => SpritePoint.HandL,
                B.ArmFL => SpritePoint.ElbowR, B.ArmNL => SpritePoint.ElbowL,
                B.FootN => SpritePoint.FootR, B.FootF => SpritePoint.FootL,
                B.LegNL => SpritePoint.KneeR, B.LegFL => SpritePoint.KneeL,
                B.Head => SpritePoint.Eyes,
                B.Neck or B.Chest or B.ArmNU or B.ArmFU => SpritePoint.Chest,
                _ => SpritePoint.Hips,
            };
            return f.Sprites != null && f.Sprites.Point(point, out var at, out _) ? at : f.rig.World(bone, Vector2.zero);
        }

        internal static Vector2 Floor(Fighter f, bool blade = false, SpritePoint? boot = null)
        {
            if (Now(f) is not { } s) return f.Pos;
            float y = f.Grounded ? f.Pos.y : 0f;
            if (blade) return new Vector2(s.Weapon(1f).x, y);
            if (boot.HasValue && s.Point(boot.Value, out var at, out _)) return new Vector2(at.x, y);
            var r = Body(f, B.FootN);
            var l = Body(f, B.FootF);
            return new Vector2(r.y <= l.y ? r.x : l.x, y);
        }

        // A few draws begin in the scabbard before the move asks for a sheathed pose.
        internal static bool InScabbard(SpriteBridge s) =>
            s.Point(SpritePoint.Guard, out var guard, out _) && s.Point(SpritePoint.Scabbard, out var mouth, out _) &&
            (guard - mouth).sqrMagnitude < .012f * .012f;

        static readonly Dictionary<FighterRig, MeshRenderer> Eyes = new();

        internal static Vector2 Eye(Fighter f, Vector2 fallback)
        {
            // The warning must still read when the brim of the hat hides his eyes.
            if (Now(f) is { } s && s.Point(SpritePoint.Eyes, out var at, out _)) return at;
            if (f == null || f.rig == null) return fallback;
            if (!Eyes.TryGetValue(f.rig, out var eye) || eye == null)
            {
                eye = null;
                foreach (var r in f.rig.Renderers) if (r != null && r.name == "Eye") { eye = r; break; }
                if (Eyes.Count > 8) Eyes.Clear();
                Eyes[f.rig] = eye;
            }
            return eye != null && eye.enabled ? (Vector2)eye.bounds.center : f.rig.World(B.Head, new Vector2(.06f, .06f));
        }

        // The same FootN window names either leg in the takes, even both in succession in Tempest Wheel.
        internal static bool LeftKick(Fighter f, HitWindow w = null) => f != null && f.Sprites != null &&
            (f.move == RaikonAscendant.ThunderStep || f.move == RaikonAscendant.HeavensVerdict ||
             f.move == RaikonAscendant.TempestWheel && w != null && f.move.hits[0] == w ||
             f.move?.id is "tachi.kick" or "tachi.pushKick");

        static SpritePoint Joint(Fighter f, HitPoint kind, HitWindow w) => kind switch
        {
            HitPoint.Fist when f.move == RaikonAscendant.AscendantRush || f.move == RaikonAscendant.RaijinCoil => SpritePoint.Chest,
            HitPoint.Fist => SpritePoint.ElbowL,
            HitPoint.Hilt or HitPoint.FistF => SpritePoint.ElbowR,
            HitPoint.FootF or HitPoint.ShinF => SpritePoint.KneeL,
            HitPoint.KneeN => SpritePoint.Hips,
            HitPoint.Head => SpritePoint.Chest,
            _ => LeftKick(f, w) ? SpritePoint.KneeL : SpritePoint.KneeR,
        };

        // The boot of a leg's blow. The drawing's own contact is the sword's point again as soon as the kick is over.
        static SpritePoint? Boot(Fighter f, HitPoint kind, HitWindow w) => kind switch
        {
            HitPoint.FootF or HitPoint.ShinF => SpritePoint.FootL,
            HitPoint.FootN or HitPoint.ShinN => LeftKick(f, w) ? SpritePoint.FootL : SpritePoint.FootR,
            _ => null,
        };

        internal static void Limb(Fighter f, HitPoint kind, HitWindow w, out Vector2 a, out Vector2 b)
        {
            if (f.Sprites != null && Strike(f, kind, w, out a, out b)) return;
            var (mid, end) = kind switch
            {
                HitPoint.Fist => (B.ArmNL, B.HandN),
                HitPoint.FistF or HitPoint.Hilt => (B.ArmFL, B.HandF),
                HitPoint.FootF or HitPoint.ShinF => (B.LegFL, B.FootF),
                _ => (B.LegNL, B.FootN),
            };
            a = Body(f, mid);
            b = Body(f, end);
        }

        internal static bool Strike(Fighter f, HitPoint kind, HitWindow w, out Vector2 a, out Vector2 b, int back = 0)
        {
            a = b = default;
            if (Now(f) is not { } s)
                return back == 0 ? f.TryLiveStrikeSegment(kind, w, out a, out b) : f.TryPastStrikeSegment(kind, w, back, out a, out b);
            bool blade = kind is HitPoint.Blade or HitPoint.BladeN;
            if (f.Vanished || blade && RaikonAscendant.BladeHidden(f)) return false;
            if (back == 0)
            {
                b = blade ? s.Weapon(1f) : Boot(f, kind, w) is { } boot && s.Point(boot, out var toe, out _) ? toe : s.Contact;
                if (blade) a = s.Weapon(0f);
                else if (!s.Point(Joint(f, kind, w), out a, out _)) a = s.Stands + Vector2.up;
                return true;
            }

            float frame = f.MoveTime - back * f.PlaybackRate;
            if (frame < 0 || f.move == null || f.move.Vanished((int)frame) || blade && f.move.Sheathed((int)frame)) return false;
            var clip = s.Clip;
            var image = clip.images[clip.At(clip.Exposure(f.move, frame))];
            Vector2 World(float[] uv) => SpriteFighterView.Anchor(clip, uv, s.Stands, s.Facing, s.Scale);
            if (blade || Boot(f, kind, w) is not { } foot || !s.Point(image, foot, out b, out _)) b = World(blade ? image.Blade_Tip : image.contact);
            if (blade) a = World(image.Blade_Hilt);
            else if (!s.Point(image, Joint(f, kind, w), out a, out _)) a = s.Stands + Vector2.up;
            return true;
        }

        /// <summary>The drawn blade on another frame of the move he is playing, from where he stands now. False without a drawing.</summary>
        internal static bool BladeOn(Fighter f, float frame, out Vector2 hilt, out Vector2 tip)
        {
            hilt = tip = default;
            if (Now(f) is not { } s || !f.IsAttacking) return false;
            var clip = s.Clip;
            var image = clip.images[clip.At(clip.Exposure(f.move, frame))];
            hilt = SpriteFighterView.Anchor(clip, image.Blade_Hilt, s.Stands, s.Facing, s.Scale);
            tip = SpriteFighterView.Anchor(clip, image.Blade_Tip, s.Stands, s.Facing, s.Scale);
            return true;
        }

        internal static bool AuraPart(FighterRig rig, MeshRenderer r, out MeshFilter source, out Mesh silhouette, out FlowField flow)
        {
            source = null;
            silhouette = null;
            flow = null;
            if (r == null || rig.IsEyeRenderer(r) || !r.TryGetComponent(out source) || source.sharedMesh == null) return false;
            silhouette = rig.SilhouetteMeshOf(r);
            flow = rig.FlowOf(r);
            return true;
        }

        internal static FighterRig SnapshotSource(Fighter f)
        {
            Now(f);
            return f != null ? f.rig : null;
        }
    }
}
