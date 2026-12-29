using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The silent cuts of <see cref="SilentMoonArt"/> on a foe that has not felt them yet: each blooms, ink first, and narrows to a hair that stays. They open all at once
    /// (<see cref="Vfx.ShizukaOpen"/>).
    /// </summary>
    internal sealed class ShizukaWounds
    {
        internal struct Wound { public Vector2 at; public float lean, reach, half, born; }
        internal readonly Wound[] all = new Wound[12];
        internal int n;
        internal float now, left = -1f;

        internal void Leave() { if (left < 0f) left = now; }
    }

    /// <summary>
    /// Silent Moon in pictures (docs/weapon-vfx/shizuka.md): the same hairs, slits and still petals as his moves have, only longer and fewer. Nothing in it is round but the hush, and
    /// nothing moves between the click and the draw.
    /// </summary>
    public partial class Vfx
    {
        // Made here, let go of by who made it: the art's own let-go would hurry its clock.
        void OwnedByNobody(System.Action make)
        {
            var maker = _maker;
            _maker = null;
            try { make(); }
            finally { _maker = maker; }
        }

        /// <summary>
        /// He is gone from there before anybody saw it: his outline as it is now, <paramref name="off"/> metres from where he stands, that does not move for <paramref name="still"/> frames
        /// and folds into an upright hair.
        /// </summary>
        internal void ShizukaPassing(FighterRig rig, float off, float still)
        {
            if (rig == null) return;
            var root = rig.Snapshot(ShizukaShade, rig.baseOrder - 40, silhouette: true);
            root.transform.SetParent(transform, true);
            var rs = root.GetComponentsInChildren<MeshRenderer>();
            if (rs.Length == 0) { MeshKit.DestroySafe(root); return; }
            var fx = new ShizukaPassed { go = root, rs = rs, x = rig.transform.position.x, off = off, still = still, life = (still + ShizukaPassed.Folds) * ShizukaFrame, maker = _maker };
            _live.Add(fx);
            fx.Tick(0f);
            float x = fx.x + off, foot = rig.transform.position.y, frames = still + ShizukaPassed.Folds + 7f, from = still + ShizukaPassed.Folds - 2f;
            Vector2 a = new(x, foot + 1.35f), b = new(x, foot + .05f);
            Dyn("ShizukaPassedLine", MeshKit.Alpha, rig.baseOrder - 39, frames * ShizukaFrame, false, (rib, u) =>
            {
                float t = u * frames - from;
                if (t < 0f) return;
                float eaten = ShizukaEats(t / 9f, .15f, 1f), w = .011f * (1f - .5f * t / 9f);
                ShizukaHair(rib, a, b, eaten, 1f, w, .5f, ShizukaInk, .008f);
                ShizukaHair(rib, a, b, eaten, 1f, w, .5f, t < 3f ? ShizukaCore : ShizukaBody);
            });
        }

        sealed class ShizukaPassed : Fx
        {
            internal const float Folds = 5f;
            public MeshRenderer[] rs;
            public float x, off, still;
            readonly MaterialPropertyBlock _mpb = new();

            public override void Tick(float u)
            {
                float wide = 1f - KMath.Apply(Ease.InQuad, Mathf.InverseLerp(still, still + Folds, u * (still + Folds))) * .97f;
                go.transform.localScale = new Vector3(wide, 1f, 1f);
                go.transform.position = new Vector3(x + off - x * wide, 0f, 0f);
                foreach (var r in rs)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetVector(MeshKit.PropColor, new Vector4(1f, 1f, 1f, .62f));
                    _mpb.SetColor(MeshKit.PropFlashColor, Color.Lerp(ShizukaBody, ShizukaShade, wide));
                    _mpb.SetFloat(MeshKit.PropFlash, 1f);
                    r.SetPropertyBlock(_mpb);
                }
            }
        }

        /// <summary>The cuts nobody felt, empty yet (<see cref="ShizukaCut"/>).</summary>
        internal ShizukaWounds ShizukaUnfelt()
        {
            const float Most = 9f;
            var set = new ShizukaWounds();
            OwnedByNobody(() => Track("ShizukaUnfelt", MeshKit.Alpha, Order + 50, Most, (rib, u) =>
            {
                set.now = u * Most;
                float keep = set.left < 0f ? 1f : 1f - (set.now - set.left) / (6f * ShizukaFrame);
                if (keep <= 0f) return false;
                for (int i = 0; i < set.n; i++) ShizukaUnfelt(rib, set.all[i], (set.now - set.all[i].born) * 60f, keep);
                return true;
            }));
            return set;
        }

        static void ShizukaUnfelt(Ribbon rib, in ShizukaWounds.Wound w, float t, float keep)
        {
            const float Blooms = 13f, Hair = .0085f;
            Vector2 d = KMath.Dir(w.lean) * w.reach, a = w.at - d, b = w.at + d;
            bool ink = t < 1.99f;                                   // two frames of nothing but ink: the light comes after it
            float open = ink ? 1.3f : Mathf.Lerp(1f, 0f, KMath.Apply(Ease.OutQuad, Mathf.InverseLerp(4f, Blooms, t))), half = Mathf.Max(Hair, w.half * open) * keep;
            ShizukaSlit(rib, a, b, 0f, half + .015f * keep, ShizukaInk);
            ShizukaSlit(rib, a, b, 0f, half + .005f, ink ? ShizukaBody : ShizukaShade);
            ShizukaSlit(rib, a, b, 0f, half, ink ? ShizukaInk : ShizukaBody);
            if (!ink) ShizukaSlit(rib, a, b, 0f, half * (t < Blooms ? .45f : .3f), ShizukaCore);
        }

        /// <summary>One more of them.</summary>
        internal void ShizukaCut(ShizukaWounds set, Vector2 at, float lean, float reach, float half)
        {
            if (set == null || set.n >= set.all.Length) return;
            set.all[set.n++] = new ShizukaWounds.Wound { at = at, lean = lean, reach = reach, half = half, born = set.now };
        }

        /// <summary>All of them come open on one frame, through the hit-stop, and shut again as thin as they were.</summary>
        internal void ShizukaOpen(ShizukaWounds set, float wider)
        {
            if (set == null) return;
            for (int i = 0; i < set.n; i++)
            {
                ref var w = ref set.all[i];
                ShizukaLens(w.at, w.lean, w.reach * wider, w.half * 1.9f, 0f, 30f + 2f * (i % 4), true);
                ShizukaSlivers(w.at, w.lean, 4, 7f, w.reach * wider * 1.1f, 20f * ShizukaFrame, true, ShizukaFrame);
            }
            set.Leave();
        }

        /// <summary>
        /// Petals that come to rest between <paramref name="left"/> and <paramref name="right"/>, metres along the deck, out of <paramref name="from"/> and stay there without moving until
        /// they are let go. None hangs over a face.
        /// </summary>
        internal ShizukaPetals ShizukaStill(Fighter f, Vector2 from, float left, float right, float deck, float gather, float most)
        {
            const int N = 12;
            var all = new ShizukaPetals.Petal[N];
            float seed = Random.value * 30f;
            for (int i = 0; i < N; i++)
            {
                float x = Mathf.Lerp(left, right, (i + .2f + .6f * Hash(i, seed)) / N), y = i % 3 == 0 ? 2.05f + .5f * Hash(i + 9, seed) : i % 3 == 1 ? .42f + .4f * Hash(i + 9, seed) : 1.15f + .7f * Hash(i + 9, seed);
                all[i] = new ShizukaPetals.Petal
                {
                    from = from + (new Vector2(x, deck + y) - from) * .25f, rest = new Vector2(x, deck + y), size = .13f + .09f * Hash(i + 21, seed), turn = 360f * Hash(i + 33, seed),
                    fold = .45f + .5f * Hash(i + 47, seed), behind = i % 3 == 2,
                };
            }
            return ShizukaHang(new ShizukaPetals { all = all, deck = deck, gather = gather, most = most }, f);
        }
    }
}
