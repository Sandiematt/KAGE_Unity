using UnityEngine;
using static Kage.ActOnePlaces;

namespace Kage
{
    /// <summary>Measured bolts on the deck. Each side of a shock is the other's reflection. The wave is a flying spearhead with two cut-back wings.</summary>
    public partial class Vfx
    {
        internal void ShidenMark(Vector2 p, in CueArgs a)
        {
            var follow = a.follow;
            if (follow == null) return;
            var h = follow.GetComponent<Hazard>();
            float duration = Mathf.Max(a.seconds, 1f / 60f), half = a.size.x * .5f;
            Color col = a.window?.level == HitLevel.Unblockable ? UnguardableRed : ShidenViolet;
            Track("ShidenMeasure", MeshKit.Alpha, Order + 10, duration + 5f, (r, u) =>
            {
                if (follow == null || h != null && h.Phase != HazardPhase.Telegraph) return false;
                float time = h != null ? h.Age / 60f : u * (duration + 5f);
                if (h == null && time >= duration) return false;
                float t = Mathf.Clamp01(time / duration);
                Vector2 c = (Vector2)follow.position + Vector2.up * .047f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 ray = Vector2.right * side, end = c + ray * half;
                    ShidenPoint(r, c, end, .038f + .019f * t, col);
                    ShidenPoint(r, end - ray * .056f + Vector2.down * .04f, end - ray * .056f + Vector2.up * .14f, .046f, col);
                    // The pair of small points meet where the spear will hit.
                    Vector2 tip = c + ray * (.84f * half * (1f - t)) + Vector2.up * .07f;
                    ShidenPoint(r, tip + ray * .11f, tip - ray * .08f, .035f, col);
                }
                ShidenPoint(r, c + Vector2.up * (.23f - .1f * t), c - Vector2.up * .04f, .068f, col);
                return true;
            });
        }

        void ShidenShock(Vector2 p, in CueArgs a)
        {
            var f = a.owner;
            Hazard h = null;
            if (f != null && f.ctx != null)
                foreach (var candidate in f.ctx.Hazards)
                    if (candidate.Owner == f && candidate.Struck && candidate.Def.hit == a.window) { h = candidate; break; }
            float half = a.size.x * .5f, high = a.size.y;
            bool sky = a.window != null && a.window == ShidenAbilities.SkyfallShock?.hit;
            int order = f != null && f.rig != null ? BehindBoth(f, 8) : FightBuilder.FoeSortOrder - 8;
            // The strike ends with its hit box. The last three points carry on breaking up for a few frames.
            float stopped = -1f;
            Track(sky ? "ShidenSkyfall" : "ShidenVanguard", MeshKit.Alpha, order, 6f, (r, u) =>
            {
                float now = u * 360f;
                bool live = h != null && h.Alive;
                if (!live && stopped < 0f) stopped = ReferenceEquals(h, null) ? 5f : now;
                float frame = live ? h.Age - h.TelegraphFrames - 1f : now;
                float q = live ? 0f : Mathf.Clamp01((now - stopped) / 6f);
                if (q >= 1f) return false;
                float width = (1f - q) * ((int)frame % 9 < 3 ? 1f : .74f);
                float t = KMath.Apply(Ease.OutCubic, Mathf.Clamp01((frame + 1f) / 3f));
                Vector2 centre = p + Vector2.up * .047f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 step = Vector2.right * (half * side);
                    Vector2 end = centre + step;
                    ShidenPoint(r, centre + step * q, end, .067f * width, ShidenViolet);
                    float bend = .23f + ((int)(frame / 3f) % 3) * .105f;
                    ShidenBolt(r, centre, end, side * high * .46f * t, .047f * width, bend);
                    Vector2 tip = centre + step * .79f;
                    ShidenPoint(r, tip, tip + Vector2.up * (high * .84f * t), .064f * width, ShidenViolet);
                }
                float rise = (sky ? 1.34f : 1.05f) * t * (1f - .54f * Mathf.Clamp01(frame / 10f));
                ShidenPoint(r, centre, centre + Vector2.up * rise, .118f * width, ShidenViolet);
                return true;
            });
        }

        // In local metres, with the nose and both wing tips exactly on the .25 m circle. Mirrored by Projectile.
        static readonly (Vector2[], Color)[] ShidenHead =
        {
            (new Vector2[] { new(-.25f, 0f), new(-.15f, .20f), new(.08f, .16f), new(.25f, 0f), new(.08f, -.16f), new(-.15f, -.20f) }, ShidenPalette.ClothFar),
            (new Vector2[] { new(-.16f, 0f), new(0f, .25f), new(.14f, 0f), new(0f, -.25f) }, ShidenPalette.ClothFar),
            (new Vector2[] { new(-.17f, 0f), new(-.11f, .164f), new(.066f, .134f), new(.21f, 0f), new(.066f, -.134f), new(-.11f, -.164f) }, ShidenPalette.Accent),
            (new Vector2[] { new(-.18f, 0f), new(0f, .21f), new(.08f, 0f), new(0f, -.21f) }, ShidenPalette.AccentDeep),
            (new Vector2[] { new(-.25f, 0f), new(-.025f, .094f), new(.19f, 0f), new(-.025f, -.094f) }, ShidenPalette.ClothFar),
            (new Vector2[] { new(-.19f, 0f), new(-.026f, .051f), new(.18f, 0f), new(-.026f, -.051f) }, ShidenPalette.SilverHi),
            (new Vector2[] { new(-.055f, 0f), new(0f, .17f), new(.017f, 0f), new(0f, -.17f) }, ShidenPalette.SilverHi),
        };

        internal static Mesh ShidenWaveBody() => MeshKit.PolyMultiShared(ShidenHead, Vector2.zero, "ShidenRaijinWave");

        void ShidenFlight(Vector2 p, in CueArgs a)
        {
            var follow = a.follow;
            if (follow == null) return;
            var shot = follow.GetComponent<Projectile>();
            var f = a.owner;
            Vector2 d = a.dir.x < 0f ? Vector2.left : Vector2.right;
            float seconds = Mathf.Max(a.seconds, .1f);
            if (f != null && f.rig != null)
            {
                Now(f);
                Vector2 point = Weapon(f, 1f);
                Dyn("ShidenLaunch", MeshKit.Alpha, Order + 39, .12f, false, (r, u) =>
                {
                    ShidenPoint(r, point, p, .074f * (1f - u), ShidenViolet);
                    ShidenBolt(r, point - d * .37f, point + d * .14f, .12f * d.x, .043f * (1f - u));
                });
            }
            // There is only a flight cue. On a hit the look draws the contact. On expiry these rails snap apart at the last position.
            float spent = -1f;
            Track("ShidenWaveWake", MeshKit.Alpha, Order + 29, seconds + 6f, (r, u) =>
            {
                float now = u * (seconds + 6f);
                if (follow == null || shot != null && !shot.Alive)
                {
                    // Only managed fields are read after Unity releases the projectile's transform.
                    if (ReferenceEquals(shot, null) || shot.HitsLanded > 0) return false;
                    if (spent < 0f) spent = now;
                    float q = (now - spent) / .14f;
                    if (q >= 1f) return false;
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Vector2 at = shot.Position + Vector2.up * (i * (.06f + q * .16f));
                        ShidenPoint(r, at - d * (.41f * (1f - q)), at + d * (.2f * q), .04f * (1f - q), ShidenViolet);
                    }
                    return true;
                }
                Vector2 head = follow.position;
                float frame = shot != null ? shot.Age : now * 60f;
                float t = Mathf.Repeat(frame / 9f, 1f);
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector2 root = head + Vector2.up * (i * .116f);
                    float length = i > 0 ? .71f : .91f;
                    ShidenBolt(r, root - d * length, root, d.x * i * .086f, .033f, .2f + .34f * t);
                }
                ShidenPoint(r, head - d * (.94f - .24f * t), head, .056f, ShidenViolet);
                return true;
            });
        }
    }
}
