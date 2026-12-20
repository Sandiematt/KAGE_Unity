using UnityEngine;

namespace Kage
{
    /// <summary>Short oak knock and a fan of chips at the solved crossing. No global flash.</summary>
    static class BokkenImpact
    {
        static readonly Color Oak = KMath.Hex("#e9ae64"), Light = KMath.Hex("#ffe4ac");

        public static void Play(Fighter owner, Vector2 at, Vector2 normal, float weight)
        {
            owner.CombatAudio?.Play("def_bokken", SfxKind.Block, Mathf.Min(1f, weight), weight > 1f ? .9f : 1.06f);
            var v = Vfx.I;
            if (v == null) return;
            v.Star(at, .32f * weight, Light, Oak);
            if (weight > .7f) v.Ring(at, .035f, .38f * weight, .032f, Light, .16f, true);
            float angle = KMath.Ang(normal);
            for (int i = 0; i < Mathf.RoundToInt(9 * weight); i++)
            {
                var ray = KMath.Dir(angle + (i % 2 == 0 ? 0 : 180) + Random.Range(-58f,58f));
                v.Spark(at, ray * Random.Range(1.7f, 5f) * weight, i % 3 == 0 ? Light : Oak,
                    Random.Range(.018f, .035f), Random.Range(.09f, .22f));
            }
            v.Puff(at, Vector2.up * .55f, Oak.WithA(.45f), .14f * weight, .19f);
        }
    }
}
