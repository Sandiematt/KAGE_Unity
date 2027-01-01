using UnityEngine;

namespace Kage
{
    /// <summary>The lotus the lanterns come to: twelve petals of ghost flame, one for each. It opens in real time, through the hit-stop, and the art snuffs them one by one.</summary>
    internal sealed class ShiranuiLotus
    {
        internal const int Petals = 12;
        internal readonly float[] snuffed = new float[Petals];
        internal Vector2 root;
        internal float size = 1f, now, left = -1f;
        internal ShiranuiLotus() { for (int i = 0; i < Petals; i++) snuffed[i] = -1f; }
        internal void Snuff(int i) { if (snuffed[i] < 0f) snuffed[i] = now; }
        internal void Leave() { if (left < 0f) left = now; }
    }

    public partial class Vfx
    {
        // Degrees up from the right, and metres: five behind, four between them, three in front of whoever stands there. They go out in this order.
        static readonly (float angle, float length)[] ShiranuiPetals =
        {
            (10f, 1.62f), (170f, 1.62f), (48f, 1.95f), (132f, 1.95f), (90f, 2.20f),
            (29f, 1.42f), (151f, 1.42f), (69f, 1.74f), (111f, 1.74f),
            (58f, 1.02f), (122f, 1.02f), (90f, 1.20f),
        };
        const int ShiranuiNear = 9;                 // from this petal on they are in front

        /// <summary>It bursts open at <paramref name="root"/>, white first, then jade with a pale edge.</summary>
        internal ShiranuiLotus ShiranuiBlooms(Fighter f, Vector2 root, float size)
        {
            const float Most = 8f, Flash = 18f / 60f;
            var lotus = new ShiranuiLotus { root = root, size = size };
            OwnedByNobody(() =>
            {
                Layer("ShiranuiLotus", BehindBoth(f, 28), 0, ShiranuiNear);
                Layer("ShiranuiLotusNear", Order + 32, ShiranuiNear, ShiranuiLotus.Petals);
            });
            Dyn("ShiranuiLotusLight", AddHDR(1.5f), BehindBoth(f, 27), Flash, true, (rib, u) =>
            {
                Color c = ShiranuiHot.WithA(.5f * ShiranuiGlow * (1f - u));
                for (int i = 0; i < ShiranuiNear; i++)
                {
                    var (angle, length) = ShiranuiPetals[i];
                    Vector2 d = KMath.Dir(Mathf.Lerp(90f, angle, ShiranuiOut((u * 18f + 3f) / 12f))) * (length * size);
                    ShiranuiTaper(rib, root + d * .16f, root + d * (.7f + .5f * u), 0f, .05f * size * (1f - u), c, 8);
                }
            });
            // small flames thrown out of it
            float seed = Random.value * 30f;
            Dyn("ShiranuiLotusFlecks", MeshKit.Alpha, Order + 34, 38f / 60f, true, (rib, u) =>
            {
                for (int i = 0; i < 9; i++)
                {
                    float angle = 14f + 19f * i + 10f * (Hash(i, seed) - .5f), mine = u / (.7f + .3f * Hash(i + 20, seed));
                    if (mine >= 1f) continue;
                    Vector2 p = root + KMath.Dir(angle) * (size * (.5f + (1.5f + .8f * Hash(i + 9, seed)) * ShiranuiOut(mine))) + Vector2.up * (.25f * mine * mine);
                    float left = 1f - mine * mine;
                    ShiranuiTongue(rib, p, angle, .30f * size * left, .042f * size * left, i % 2 == 0 ? .8f : -.8f);
                }
            });
            return lotus;

            void Layer(string name, int order, int from, int to)
            {
                DynFx fx = null;
                fx = Dyn(name, MeshKit.Alpha, order, Most, true, (rib, u) =>
                {
                    lotus.now = u * Most;
                    if (!ShiranuiLotusDraw(rib, lotus, from, to) && fx != null) fx.life = Mathf.Min(fx.life, fx.t);
                });
            }
        }

        static bool ShiranuiLotusDraw(Ribbon rib, ShiranuiLotus l, int from, int to)
        {
            const float Snuffs = 12f;
            float t = l.now * 60f, keep = l.left < 0f ? 1f : 1f - (l.now - l.left) * 60f / 7f;
            if (keep <= 0f) return false;
            bool any = false;
            for (int i = from; i < to; i++)
            {
                float gone = l.snuffed[i] < 0f ? 0f : (l.now - l.snuffed[i]) * 60f / Snuffs;
                if (gone >= 1f) continue;
                any = true;
                var (angle, length) = ShiranuiPetals[i];
                float late = i < 5 ? 0f : i < ShiranuiNear ? 1.2f : 2.4f, open = KMath.Apply(Ease.OutBack, .36f + Mathf.Max(0f, t - late) / 13f), side = angle > 91f ? 1f : angle < 89f ? -1f : .25f;
                float shrink = (1f - gone * gone) * keep, grown = length * l.size * open * shrink * (1f + .018f * Mathf.Sin(t * .19f + i * 1.3f));
                float lean = Mathf.Lerp(90f, angle, ShiranuiOut((t + 3f) / 14f)) + 1.6f * Mathf.Sin(t * .11f + i);
                ShiranuiPetal(rib, l.root + Vector2.up * (.35f * gone), lean, grown, .145f * length * l.size * open * shrink * (1f - .5f * gone), side * (.34f + .6f * gone), Mathf.Clamp01(1f - (t - 2f) / 10f) * ShiranuiGlow);
            }
            return any;
        }

        // A flame as broad as a petal: dark where it comes out of the flower, pale along both edges. white: how much of it is still the flash it came from.
        static void ShiranuiPetal(Ribbon rib, Vector2 root, float angle, float length, float half, float hook, float white)
        {
            if (length < .04f || half < .005f) return;
            ShiranuiSpine(root, angle, length, hook);
            Color body = Color.Lerp(ShiranuiBody, ShiranuiHot, white * .9f), tip = Color.Lerp(ShiranuiJade, ShiranuiHot, .25f + .75f * white);
            ShiranuiShell(rib, half, .014f, 0f, 1f, 0f, true, ShiranuiHeart, ShiranuiHeart);
            ShiranuiShell(rib, half * .95f, 0f, .01f, .985f, 0f, true, body, tip);
            ShiranuiShell(rib, half * .56f, 0f, 0f, .62f, 0f, true, Color.Lerp(ShiranuiHeart, body, white), body);
            ShiranuiShell(rib, half * .075f, 0f, .02f, .98f, half * .86f, true, ShiranuiHot, ShiranuiHot);
            ShiranuiShell(rib, half * .075f, 0f, .02f, .98f, half * -.86f, true, ShiranuiHot, ShiranuiHot);
        }

        /// <summary>All that is left of a hundred lanterns: one spark that drifts up and goes out within <paramref name="seconds"/>.</summary>
        internal void ShiranuiLastSpark(Vector2 from, float way, float seconds)
        {
            Dyn("ShiranuiLastSpark", MeshKit.Alpha, Order + 38, seconds, false, (rib, u) =>
            {
                float size = Mathf.Min(1f, u * 8f) * (1f - Ramp(.6f, 1f, u));
                Vector2 p = from + new Vector2(way * (.34f * u + .07f * Mathf.Sin(u * 9f)), .85f * ShiranuiOut(u));
                ShiranuiTongue(rib, p, 90f - way * 18f * Mathf.Cos(u * 9f), .17f * size, .030f * size, way * .8f);
            });
        }
    }
}
