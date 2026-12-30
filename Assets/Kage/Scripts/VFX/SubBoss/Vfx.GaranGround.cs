using UnityEngine;
using static Kage.ActOnePlaces;

namespace Kage
{
    /// <summary>The deck under Garan. A thin fault shows both limits, then the upper lip breaks free in slabs.</summary>
    public partial class Vfx
    {
        internal void GaranMark(Vector2 p, in CueArgs a)
        {
            var follow = a.follow;
            if (follow == null) return;
            var hazard = follow.GetComponent<Hazard>();
            float width = a.size.x, duration = Mathf.Max(a.seconds, 1f / 60f);
            Color lip = a.window?.level == HitLevel.Unblockable ? UnguardableRed : GaranEmber;
            Track("GaranFaultMark", MeshKit.Alpha, Order + 10, duration + 5f, (r, u) =>
            {
                if (follow == null || hazard != null && hazard.Phase != HazardPhase.Telegraph) return false;
                float time = hazard != null ? hazard.Age / 60f : u * (duration + 5f);
                float t = Mathf.Clamp01(time / duration);
                if (hazard == null && t >= 1f) return false;
                float pulse = .5f + .5f * Mathf.Cos(9f * t + 16f * t * t);
                GaranFault(r, follow.position, width, .044f + t * .036f + pulse * .018f, lip, t);
                return true;
            });
        }

        // Only vertical offsets at either end. Even in the first drawing, the width is the full danger box.
        static void GaranFault(Ribbon r, Vector2 p, float width, float height, Color lip, float heat)
        {
            int pieces = Mathf.Max(5, Mathf.RoundToInt(width * 4.4f));
            for (int i = 0; i < pieces; i++)
            {
                float x = i / (float)pieces;
                Vector2 a = p + new Vector2((x - .5f) * width, .028f + .027f * Hash(i, 5f));
                Vector2 b = p + new Vector2((x + 1f / pieces - .5f) * width, .028f + .027f * Hash(i + 1, 5f));
                Vector2 kink = Vector2.Lerp(a, b, .28f + .38f * Hash(i, 3f));
                Vector2 h = Vector2.up * (height * (.63f + .6f * Hash(i, 1f)));
                Vector2 tooth = kink + h;
                r.AddTriangle(a, tooth, b, GaranIron, GaranIron, GaranIron);
                r.AddTriangle(a, kink - h * .42f, b, GaranIron, GaranIron, GaranIron);
                r.AddTriangle(a, kink + h * .61f, b, lip, lip, lip);
                if (Mathf.Abs(2f * x - 1f) < heat + .05f)
                    r.AddTriangle(a, kink + h * .23f, b, GaranHeat, GaranHeat, GaranHeat);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 end = p + Vector2.right * (side * width * .5f), up = Vector2.up * (height + .07f);
                Vector2 foot = end - Vector2.right * (side * .14f);
                r.AddTriangle(end, end + up, foot, GaranIron, GaranIron, GaranIron);
                r.AddTriangle(end, end + up * .71f, Vector2.Lerp(end, foot, .63f), lip, lip, lip);
            }
        }

        void GaranBreak(Vector2 p, in CueArgs a, bool shock)
        {
            var f = a.owner;
            Hazard h = null;
            // The strike cue has no follow. Recover the live clock from the very window that fired, including a slowed world.
            if (f != null && f.ctx != null)
                foreach (var candidate in f.ctx.Hazards)
                    if (candidate.Owner == f && candidate.Def.hit == a.window && candidate.Struck) { h = candidate; break; }
            float width = a.size.x, span = h != null ? h.Def.strikeFrames : 6f;
            bool quake = a.window != null && a.window == GaranAbilities.QuakeShock?.hit;
            bool fault = a.window == GaranMoves.Faultline.hit;
            string name = shock ? quake ? "GaranQuake" : "GaranStormFist" : fault ? "GaranFaultline" : "GaranShikoLine";
            float face = f != null ? f.facing : 1f;
            int order = f != null && f.rig != null ? BehindBoth(f, 8) : FightBuilder.FoeSortOrder - 8;
            float end = -1f;
            Track(name, MeshKit.Alpha, order, 6f, (r, u) =>
            {
                float now = u * 360f;
                if (h != null && h.Alive)
                {
                    float frame = h.Age - h.TelegraphFrames - 1f;
                    GaranRupture(r, p, width, frame, span, face, quake, shock || fault);
                    return true;
                }
                if (end < 0f) end = ReferenceEquals(h, null) ? span : now;
                float after = now - end;
                if (after >= 8f) return false;
                GaranRupture(r, p, width, span + after, span, face, quake, shock || fault);
                return true;
            });
        }

        static void GaranRupture(Ribbon r, Vector2 p, float width, float frame, float span, float face, bool quake, bool heavy)
        {
            float left = Mathf.Clamp01((span + 8f - frame) / 8f);
            float pop = KMath.Apply(Ease.OutCubic, Mathf.Clamp01((frame + 1f) * .31f));
            GaranFault(r, p, width, (.12f + .1f * pop) * left, GaranEmber, left);
            int count = Mathf.Max(5, Mathf.RoundToInt(width * 3.1f));
            float pitch = width / count;
            for (int i = 0; i < count; i++)
            {
                float x = (i + .5f + .67f * (Hash(i, 4f) - .5f)) / count, side = x * 2f - 1f;
                float distance = quake ? Mathf.Abs(side) : x;
                // The first drawing is held in hit-stop. Start already broken, then lift the far end a beat later.
                float t = Mathf.Clamp01(frame / (span + 7f));
                float height = (.62f + .38f * Mathf.Clamp01((frame - 2f * distance) / 2f)) * (1f - t * t);
                float away = face * (quake ? Mathf.Sign(side) : 1f);
                float tilt = away * (.06f + .53f * distance + .45f * Hash(i, 8f));
                float k = (1.15f - .69f * distance) * (.72f + .5f * Hash(i, 7f)) * (quake ? 1.29f : heavy ? 1.15f : .74f);
                Vector2 root = p + Vector2.right * (width * .5f * face * side);
                Vector2 rise = new Vector2(tilt, 1f).normalized;
                float len = k * height, broad = .13f + .63f * Hash(i, 3f);
                GaranChip(r, root + rise * (.48f * len), rise, len, pitch * broad * height, GaranEmber);
                Vector2 drift = rise * (len * (.9f + .2f * Hash(i, 9f))) + new Vector2(tilt * t, k * 1.6f * t * (1f - t));
                GaranChip(r, root + drift, KMath.Dir(190f * t + 73f * i), .17f * height, .067f * height, GaranHeat);
            }
        }

        // The fist, blade or captive has actually landed. These shapes are behind both bodies, clear of the small flash at contact.
        internal void GaranLanding(Fighter f, Vector2 p)
        {
            if (f.rig == null) return;
            string id = f.move.id;
            float face = f.facing;
            int order = BehindBoth(f, 12);
            if (id == GaranAbilities.BrokenPalmId)
            {
                // The Static Palm's broken thunderclap. Two pressure fronts with splintered bolts caught between them.
                Dyn("GaranStaticPalm", MeshKit.Alpha, order, .36f, false, (r, u) =>
                {
                    float t = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u * 1.6f)), left = 1f - u;
                    Vector2 d = Vector2.right * face;
                    Vector2 front = p + d * (.5f + t * .71f);
                    GaranBow(r, front, d, .83f + t * .38f, .24f * left, GaranEmber);
                    GaranBow(r, front - d * .46f, d, .59f + t * .25f, .12f * left, GaranHeat);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector2 n = Vector2.up * s;
                        Vector2 a = p + d * (.29f + .55f * t) + n * .34f;
                        Vector2 b = a - d * .25f + n * .12f, c = b + d * .58f + n * (.42f + t * .16f);
                        GaranShard(r, p + d * t * .4f, a, .091f * left);
                        GaranShard(r, a, b, .069f * left);
                        GaranShard(r, b, c, .067f * left);
                    }
                });
                return;
            }
            bool gate = id == GaranAbilities.FallingGateId, slam = id == GaranAbilities.ClinchId;
            if (!gate && !slam && id != "garan.stormFist" && id != GaranAbilities.QuakeId) return;
            Vector2 at = new(p.x, Floor(f));
            Dyn(gate ? "GaranGateSplit" : slam ? "GaranClinchCrater" : "GaranThunder", MeshKit.Alpha, order, .4f, false, (r, u) =>
            {
                float t = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u * 1.7f)), left = 1f - u * u;
                if (gate) GaranShard(r, at, at + new Vector2(-face * .47f, 2.4f * left), .22f * left);
                else GaranBow(r, at + Vector2.up * (.52f + t * .3f), Vector2.up, .94f + t * .43f, .2f * left, GaranEmber);
                for (int i = 0; i < 7; i++)
                {
                    float angle = 11f + 26f * i + Hash(i, 3f) * 8f;
                    Vector2 d = KMath.Dir(angle);
                    float l = (.94f + .65f * Hash(i, 2f)) * (slam ? .86f : 1f);
                    if (slam) d.y *= .53f;
                    GaranShard(r, at + d * (l * t), at + d * (l * (1f + .33f * t)), .13f * left);
                }
            });
        }

        static void GaranShard(Ribbon r, Vector2 a, Vector2 b, float half)
        {
            Vector2 d = (b - a).normalized, n = new Vector2(-d.y, d.x) * half;
            r.AddTriangle(a - n, a + n, b, GaranIron, GaranIron, GaranIron);
            r.AddTriangle(a - n * .61f, a + n * .76f, b, GaranEmber, GaranEmber, GaranEmber);
            r.AddTriangle(a, a + n * .52f, Vector2.Lerp(a, b, .76f), GaranHeat, GaranHeat, GaranHeat);
        }

        internal void GaranSplinters(Vector2 ground, float face, float scale)
        {
            Dyn("GaranDeck", MeshKit.Alpha, Order + 14, .26f, false, (r, u) =>
            {
                GaranFault(r, ground, .94f * scale, .14f * (1f - u), GaranEmber, 1f - u);
                for (int i = 0; i < 5; i++)
                {
                    float t = Mathf.Clamp01(u + .04f);
                    Vector2 travel = new(face * (i - 2) * .26f * t, (1.2f + Hash(i, 11f)) * t * (1f - t));
                    GaranChip(r, ground + travel * scale, KMath.Dir(i * 43f + t * 160f), .22f * scale * (1f - u), .064f * (1f - u), GaranEmber);
                }
            });
        }
    }
}
