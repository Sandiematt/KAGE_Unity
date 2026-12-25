using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Places on Kasane's drawing: the sickle, the weight at the end of his chain, his fists, chest and feet. His hidden rig answers while he has no sprite set, or for a
    /// point the set does not name.
    /// <para>
    /// The chain is part of the drawing. <see cref="ChainLine"/> shows nothing for a sprite fighter, and where it last was means nothing, so nothing here asks it then. The weight is
    /// the off-hand weapon's point (<c>Off_Tip</c>). A set without one is asked for its weapon's point in a clip where the weight strikes: hilt and tip are then the left
    /// fist and the weight (kasane_parts.py, <c>whip</c>), which shows in the hilt lying nearer the left hand than the right.
    /// </para>
    /// </summary>
    internal static class KasaneAnchors
    {
        internal enum Part { Sickle, Weight }

        // Move cues and hit windows run before LateUpdate: the drawing of this very frame first, its strike slide with it.
        internal static SpriteBridge Now(Fighter f) => RaikonAnchors.Now(f);

        static SpriteExposure Image(SpriteBridge s) => s.Clip.images[s.Clip.At(s.Exposure)];
        static readonly float[] Uv = new float[2];
        static float[] Left(float[] hands) { (Uv[0], Uv[1]) = (hands[3], hands[4]); return Uv; }
        static bool Has(float[] uv) => uv is { Length: >= 2 };
        static Vector2 World(SpriteBridge s, SpriteClip clip, float[] uv, Vector2 feet) => SpriteFighterView.Anchor(clip, uv, feet, s.Facing, s.Scale);

        static bool Whips(SpriteExposure image)
        {
            if (image.hands is not { Length: >= 6 } h || !Has(image.Blade_Hilt)) return false;
            var hilt = new Vector2(image.Blade_Hilt[0], image.Blade_Hilt[1]);
            return (hilt - new Vector2(h[3], h[4])).sqrMagnitude < 0.5f * (hilt - new Vector2(h[0], h[1])).sqrMagnitude;
        }

        static bool Drawn(SpriteBridge s, SpriteClip clip, SpriteExposure image, Part part, Vector2 feet, out Vector2 hold, out Vector2 end)
        {
            hold = end = default;
            bool whips = Whips(image);
            if (part == Part.Sickle)
            {
                if (whips || !Has(image.Blade_Tip)) return false;
                hold = World(s, clip, image.Blade_Hilt, feet);
                end = World(s, clip, image.Blade_Tip, feet);
                return true;
            }
            if (Has(image.Off_Tip)) end = World(s, clip, image.Off_Tip, feet);
            else if (whips) end = World(s, clip, image.Blade_Tip, feet);
            else return false;
            hold = image.hands is { Length: >= 6 } h ? World(s, clip, Left(h), feet) : Has(image.Off_Hilt) ? World(s, clip, image.Off_Hilt, feet) : end;
            return true;
        }

        /// <summary>The sickle, from his hand to its point. False while the drawing does not say where it is.</summary>
        internal static bool Sickle(Fighter f, out Vector2 grip, out Vector2 tip)
        {
            grip = tip = default;
            if (f == null || f.rig == null) return false;
            if (Now(f) is { } s) return Drawn(s, s.Clip, Image(s), Part.Sickle, s.Stands, out grip, out tip);
            grip = f.rig.World(B.Sword, f.BladeBaseLocal);
            tip = f.rig.World(B.Sword, f.BladeTipLocal - f.BladeDirLocal * f.BladeExtension);       // the sickle, not the chain that runs out of the hit line
            return true;
        }

        /// <summary>The weight and the fist it runs out of. False while the chain is wound up and the drawing does not say.</summary>
        internal static bool Weight(Fighter f, out Vector2 fist, out Vector2 weight)
        {
            fist = weight = default;
            if (f == null || f.rig == null) return false;
            if (Now(f) is { } s) return Drawn(s, s.Clip, Image(s), Part.Weight, s.Stands, out fist, out weight);
            if (f.TryChainWhipWorld(0f, out fist, out weight, out _, out float ext) && ext > 0.02f) return true;
            var line = ChainVisual.LineOf(f.rig);
            if (line == null) return false;
            fist = f.rig.World(B.HandN, f.rig.def.fistLocal);
            weight = line.WeightWorld;
            return true;
        }

        internal static bool Of(Fighter f, Part part, out Vector2 hold, out Vector2 end) => part == Part.Sickle ? Sickle(f, out hold, out end) : Weight(f, out hold, out end);

        /// <summary>
        /// The same on another <paramref name="frame"/> of the move he is playing, as if he stood at <paramref name="feet"/>, or where he stands now. False outside the move, or where that drawing
        /// does not say.
        /// </summary>
        internal static bool On(Fighter f, Part part, float frame, out Vector2 hold, out Vector2 end, Vector2? feet = null)
        {
            hold = end = default;
            if (f == null || f.rig == null || !f.IsAttacking || f.move == null || frame < 0f) return false;
            if (Now(f) is { } s)
            {
                var clip = s.Clip;
                return Drawn(s, clip, clip.images[clip.At(clip.Exposure(f.move, frame))], part, feet ?? s.Stands, out hold, out end);
            }
            if (part == Part.Weight)
            {
                // his fist is taken from where it is now, as the chain was always drawn
                var root = RootFrame.Of(f.rig.transform);
                if (!root.Valid || !f.move.ChainAt(frame, out float metres, out float ang, out _, out float spin)) return false;
                hold = f.rig.World(B.HandN, f.rig.def.fistLocal);
                end = root.ToWorld(root.ToRoot(hold) + KMath.Dir(ang + spin) * (metres * f.Weapon.reach));
                end.y = Mathf.Max(end.y, f.rig.groundY + 0.05f);
                return true;
            }
            float back = (f.MoveTime - frame) / Mathf.Max(0.05f, f.PlaybackRate);
            if (!f.TryPastStrikeSegment(HitPoint.Blade, null, back, out hold, out end)) return false;
            if (f.BladeExtension > 0f) end = hold + Vector2.ClampMagnitude(end - hold, f.BladeReach * Mathf.Abs(f.transform.localScale.x));
            return true;
        }

        internal static Vector2 Body(Fighter f, SpritePoint point, B bone, Vector2 local = default)
        {
            if (f == null || f.rig == null) return default;
            return Now(f) is { } s && s.Point(point, out var at, out _) ? at : f.rig.World(bone, local);
        }

        /// <summary>
        /// The chest of whoever he has caught. Kage is a sprite fighter too, and his drawing may stand a little ahead of his skeleton. It is only read: what he shows is his own business.
        /// </summary>
        internal static Vector2 Held(Fighter target)
        {
            Vector2 chest = target.rig.World(B.Chest, Vector2.zero);
            return target.Sprites != null ? new Vector2(target.SeenHips.x, chest.y) : chest;
        }

        /// <summary>The fist the chain runs through: his left.</summary>
        internal static Vector2 ChainFist(Fighter f) => Body(f, SpritePoint.HandL, B.HandN);
        internal static Vector2 SickleFist(Fighter f) => Body(f, SpritePoint.HandR, B.HandF);
        internal static Vector2 Chest(Fighter f) => Body(f, SpritePoint.Chest, B.Chest);
        internal static Vector2 Head(Fighter f) => Body(f, SpritePoint.Eyes, B.Head);
        internal static float Ground(Fighter f) => f.rig != null ? f.rig.groundY : 0f;
        /// <summary>The deck under him: under the drawing, which may have slid ahead of the skeleton.</summary>
        internal static Vector2 Feet(Fighter f) => new(Now(f) is { } s ? s.Stands.x : f.Pos.x, Ground(f));

        /// <summary>What a frame of the drawing is placed from: its feet, wherever they are, in the air too.</summary>
        internal static Vector2 Stands(Fighter f) => Now(f) is { } s ? s.Stands : f.Pos;

        /// <summary>The limb a blow lands with, from its joint to its end.</summary>
        internal static void Limb(Fighter f, HitWindow w, out Vector2 joint, out Vector2 end)
        {
            var kind = w.points.Length > 0 ? w.points[0] : HitPoint.Fist;
            (joint, end) = kind switch
            {
                HitPoint.Fist => (Body(f, SpritePoint.ElbowL, B.ArmNL), Body(f, SpritePoint.HandL, B.HandN)),
                HitPoint.FistF or HitPoint.Hilt => (Body(f, SpritePoint.ElbowR, B.ArmFL), Body(f, SpritePoint.HandR, B.HandF)),
                HitPoint.KneeN => (Body(f, SpritePoint.Hips, B.LegNU), Body(f, SpritePoint.KneeR, B.LegNL)),
                HitPoint.Head => (Chest(f), Head(f)),
                HitPoint.FootF or HitPoint.ShinF => (Body(f, SpritePoint.KneeL, B.LegFL), Body(f, SpritePoint.FootL, B.FootF)),
                _ => (Body(f, SpritePoint.KneeR, B.LegNL), Body(f, SpritePoint.FootR, B.FootN)),
            };
            // the drawing knows best where its own blow lands: either leg, or an elbow
            if (Now(f) is not { } s) return;
            if (s.Clip.Live((int)s.Exposure)) end = s.Contact;
            else if (Strikes(f, s, w) is { } point && s.Point(point, out var at, out _)) end = at;
        }

        static readonly SpritePoint[] Limbs =
        {
            SpritePoint.HandR, SpritePoint.HandL, SpritePoint.FootR, SpritePoint.FootL, SpritePoint.KneeR, SpritePoint.KneeL, SpritePoint.ElbowR, SpritePoint.ElbowL, SpritePoint.Eyes,
        };

        // Which limb the drawing will strike with in this window: the one nearest its point of contact there. The skeleton may strike with the other leg.
        static SpritePoint? Strikes(Fighter f, SpriteBridge s, HitWindow w)
        {
            if (!f.IsAttacking || f.move == null || f.MoveTime > w.to) return null;
            var clip = s.Clip;
            var image = clip.images[clip.At(clip.Exposure(f.move, w.from + 0.5f))];
            if (!Has(image.contact)) return null;
            Vector2 lands = World(s, clip, image.contact, default);
            SpritePoint? best = null;
            float near = 0.45f;
            foreach (var point in Limbs)
            {
                if (!image.Point(point, out var uv, out _)) continue;
                (Uv[0], Uv[1]) = (uv.x, uv.y);
                float gap = (World(s, clip, Uv, default) - lands).magnitude;
                if (gap < near) (near, best) = (gap, point);
            }
            return best;
        }
    }
}
