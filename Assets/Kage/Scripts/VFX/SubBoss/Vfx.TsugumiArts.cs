using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The set pieces of Tsugumi's single techniques (docs/act2-sprite-moves/tsugumi.md): the wax seal she stamps, the vial she holds out, the two halves of Glass Scissor, the knives that hang
    /// and come home, and the leaps from which she falls. Each is started by its cue and ends with the move it belongs to.
    /// </summary>
    public partial class Vfx
    {
        // =========================================================================================== Wax Seal

        /// <summary>
        /// Wax Seal, from its tell: a rose-gold seal grows between the points of both raised knives, sways and is pressed together just before the blow. How high it hangs is how the
        /// blow comes: from above.
        /// </summary>
        public void TsugumiSealRaise(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null || m.hits.Count == 0) return;
            float start = f.MoveTime, blow = m.hits[0].from;
            TsugumiGather(f, () => TsugumiSealPlace(f), start + 1f, blow - 5f, 7, 0.75f, 0.26f);
            GlassTrack("TsugumiSeal", Order + 56, (m.total + 6) / 60f, (rib, hot, u) =>
            {
                if (!TsugumiPlaces.Playing(f, m) || f.MoveTime >= blow) return false;
                float q = Mathf.Clamp01((f.MoveTime - start) / Mathf.Max(1f, blow - 4f - start)), press = Mathf.Clamp01((f.MoveTime - blow + 4f) / 4f);
                // the glint of every overhead of hers, on the seal
                float glint = Mathf.Clamp01((f.MoveTime - blow + 16f) / 12f) * (1f - press);
                DiamondGlint(rib, hot, TsugumiSealPlace(f), 0.62f * KMath.Apply(Ease.OutQuad, glint), 45f + 45f * glint, glint);
                LetterSeal(rib, hot, TsugumiSealPlace(f), 0.34f * KMath.Apply(Ease.OutBack, q) * (1f - 0.25f * press), 7f * Mathf.Sin(f.MoveTime * 0.3f) * (1f - q), 0.1f * (1f - q), q);
                return true;
            });
        }

        static Vector2 TsugumiSealPlace(Fighter f) =>
            (TsugumiPlaces.On(f, TsugumiPlaces.Knife.Far, 0.9f) + TsugumiPlaces.On(f, TsugumiPlaces.Knife.Near, 0.9f)) * 0.5f + Vector2.up * 0.14f;

        /// <summary>The seal is stamped: it stands whole for three frames where both knives strike, bursts across its middle, and what it was pressed on gives. On the deck, the deck splits.</summary>
        public void TsugumiSealStamp(Fighter f)
        {
            if (f == null || f.rig == null) return;
            TsugumiPlaces.Now(f);
            Vector2 p = (TsugumiPlaces.On(f, TsugumiPlaces.Knife.Far, 0.8f) + TsugumiPlaces.On(f, TsugumiPlaces.Knife.Near, 0.8f)) * 0.5f;
            float face = f.facing, floor = TsugumiPlaces.Floor(f), seed = Random.Range(0f, 50f);
            Glass("TsugumiSealStamp", Order + 56, 22f / 60f, false, (rib, hot, u) =>
            {
                float split = Mathf.Clamp01((u - 0.16f) / 0.84f), left = 1f - split * split;
                BrokenHex(rib, hot, p, Mathf.Lerp(0.26f, 0.5f, KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.15f + u))), 4, 45f, 0.05f * (1f - u), 0.12f + 0.5f * u, 0.12f * u, seed);
                LetterSeal(rib, hot, p, 0.31f * left, -10f * face + 34f * face * split, 0.34f * KMath.Apply(Ease.OutCubic, split));
            });
            TsugumiCut(f, 0.8f);
            if (f.Pos.y < floor + 0.25f) TsugumiFloorBreak(new Vector2(p.x, floor), face, 0.6f);
        }

        // =========================================================================================== Undelivered

        /// <summary>
        /// Undelivered: a soul vial stands on her open hand. It is dull while she offers it. While a blow would break it and be answered it burns, a ring of six pieces turns round it and closes, and that
        /// ring is how long it still lasts. Then its light goes out and it sinks away.
        /// </summary>
        public void TsugumiVialOffer(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null || m.counterFrom < 0) return;
            float start = f.MoveTime, from = m.counterFrom, to = m.counterTo, seed = Random.Range(0f, 50f);
            GlassTrack("TsugumiVialOffer", Order + 46, (m.total + 6) / 60f, (rib, hot, u) =>
            {
                if (TsugumiPlaces.Caught(f, m))
                {
                    // he struck it: it stands where it was, cracked, for as long as the fight holds still
                    SoulVial(rib, hot, _vialAt, Vector2.up, 0.52f, 1f);
                    Cracks(rib, hot, _vialAt, 0.24f, seed);
                    if (rib != null) _vialSeen = TsugumiClock;
                    return true;
                }
                if (!TsugumiPlaces.Playing(f, m)) return false;
                float t = f.MoveTime;
                if (t > to + 12f) return false;
                float up = KMath.Apply(Ease.OutBack, Mathf.Clamp01((t - start) / 9f)), down = Mathf.Clamp01((t - to) / 12f), burn = t < from ? 0.2f * up : t <= to ? 0.85f + 0.15f * Mathf.Sin(t * 0.7f) : 0f;
                Vector2 c = TsugumiVialPlace(f) - Vector2.up * (0.3f * down);
                if (rib != null) (_vialAt, _vialSeen) = (c, TsugumiClock);
                SoulVial(rib, hot, c, KMath.Dir(90f + 4f * Mathf.Sin(t * 0.2f)), 0.52f * up * (1f - down * down), burn);
                if (t < from || t > to) return true;
                float q = (t - from) / Mathf.Max(1f, to - from), pop = KMath.Apply(Ease.OutExpo, Mathf.Clamp01((t - from + 1f) / 5f));
                BrokenHex(rib, hot, c, Mathf.Lerp(0.46f, 0.32f, q) * pop, 6, t * 2.2f, 0.036f, 0.16f + 0.3f * q, 0.03f, seed);
                return true;
            });
        }

        // where the vial was last seen: the answer begins with another drawing, in which her hand is somewhere else
        Vector2 _vialAt;
        float _vialSeen = -10f;

        static Vector2 TsugumiVialPlace(Fighter f) => TsugumiPlaces.Hand(f, TsugumiPlaces.Knife.Near) + new Vector2(f.facing * 0.06f, 0.3f);

        /// <summary>The window opens in which a blow would be answered: one flash of her diamond on the vial, or on the shut wings.</summary>
        public void TsugumiLive(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null) return;
            bool wings = m.id == TsugumiAbilities.FalseAddressId;
            Vector2 at = wings ? TsugumiPlaces.Chest(f) + new Vector2(f.facing * 0.5f, 0f) : TsugumiVialPlace(f);
            Glass("TsugumiLive", Order + 63, 12f / 60f, false, (rib, hot, u) => DiamondGlint(rib, hot, at, 0.5f * Mathf.Sin(Mathf.Pow(u, 0.5f) * Mathf.PI), 45f * u, 1f - u), 2.6f);
        }

        /// <summary>He struck the vial: it breaks where she held it out, its memory gets out, and she is a copy of glass that comes apart while she gathers herself to go through him.</summary>
        public void TsugumiVialShatter(Fighter f)
        {
            if (f == null || f.rig == null) return;
            Vector2 p = TsugumiClock - _vialSeen < 0.1f && Mathf.Abs(_vialAt.x - f.Pos.x) < 1f ? _vialAt : TsugumiVialPlace(f);
            _vialSeen = -10f;
            GlassStar("TsugumiVialShatter", p, new Vector2(f.facing, 0.3f), 1f, 9, 14f / 60f, 90f, Order + 58, false);
            TsugumiVialBurst(p, new Vector2(f.facing, 0.4f), TsugumiPlaces.Floor(f), 1f);
            TsugumiCopy(f, 0.34f, 0.95f, new Vector2(-f.facing * 0.4f, 0f));
            GameFeel.Punch(0.08f);
        }

        // =========================================================================================== Glass Scissor

        /// <summary>
        /// Glass Scissor. The first cut leaves one blade of glass, as long as her own, standing in the air before him. The second brings the other: both turn about the place where they cross, shut within four
        /// frames, and break. If the second never comes the first one goes out.
        /// </summary>
        public void TsugumiScissor(Fighter f)
        {
            var m = f != null ? f.move : null;
            var w = Opening(f);
            if (m == null || w == null || f.rig == null) return;
            TsugumiCut(f, 0.8f);
            if (m.hits.Count < 2 || w != m.hits[0]) return;
            float second = m.hits[1].from, face = f.facing >= 0f ? 1f : -1f, floor = TsugumiPlaces.Floor(f), shut = -1f, start = f.MoveTime;
            Vector2 cross = TsugumiPlaces.Strikes(f, m, w).At(f) + new Vector2(face * 0.12f, 0.1f);
            float life = (m.total + 6) / 60f;
            int born = _breaks;
            GlassTrack("TsugumiScissor", Order + 47, life, (rib, hot, u) =>
            {
                float now = u * life;
                if (shut < 0f)
                {
                    if (!TsugumiPlaces.Playing(f, m)) return false;
                    if (f.MoveTime >= second)
                    {
                        shut = now;
                        // it shuts where the knives are now: she has stepped in since
                        cross = Vector2.Lerp(TsugumiPlaces.On(f, TsugumiPlaces.Knife.Far, 0.85f), TsugumiPlaces.On(f, TsugumiPlaces.Knife.Near, 0.85f), 0.5f) + new Vector2(face * 0.1f, 0f);
                    }
                }
                float t = f != null ? f.MoveTime : 0f, q = shut < 0f ? 0f : Mathf.Lerp((now - shut) / (13f / 60f), 1f, Cleared(born));
                if (q >= 1f) return false;
                float grown = KMath.Apply(Ease.OutExpo, Mathf.Clamp01((t - start + 1f) / 5f)), angle = shut < 0f ? 40f - 6f * Mathf.Clamp01((t - start) / 14f) : Mathf.Lerp(44f, 5f, KMath.Apply(Ease.OutExpo, Mathf.Clamp01(q * 3f)));
                float thin = 1f - Mathf.Clamp01((q - 0.35f) / 0.65f), len = 0.55f * grown;
                ScissorBlade(rib, hot, cross, angle, face, len, 0.05f * thin, q);
                if (shut >= 0f) ScissorBlade(rib, hot, cross, -angle, face, 0.55f, 0.05f * thin, q);
                return true;
            });
        }

        static void ScissorBlade(Ribbon rib, Ribbon hot, Vector2 c, float angle, float face, float len, float half, float broken)
        {
            Vector2 d = Side(angle, face), slip = d * (0.2f * Mathf.Clamp01((broken - 0.3f) / 0.7f));
            Splinter(rib, hot, c - d * (len * 0.75f) - slip, c + slip * 0.2f, half * 0.8f, -0.7f, GlassEdge, 0.4f, 0.5f);
            Splinter(rib, hot, c + slip, c + d * len + slip, half, 0.9f, GlassEdge, 0.2f, 1f);
        }

        // =========================================================================================== knives that hang and come home

        /// <summary>
        /// A knife that hangs in the air and will come back (Return Post, Dead Letters). A broken ring closes round it for as long as it still hangs, and three points ahead of it, at its height, light one
        /// after the other: that is the way it will take. Under a low one they lie on the deck. When the ring has shut and the knife flashes, it flies.
        /// </summary>
        public void TsugumiHangingKnife(Vector2 pos, in CueArgs a)
        {
            var follow = a.follow;
            var f = a.owner;
            if (follow == null || f == null || f.rig == null) return;
            const float Hangs = 28f / 60f;
            float seed = Random.Range(0f, 50f), life = Mathf.Max(Hangs, a.seconds), floor = TsugumiPlaces.Floor(f) + 0.02f;
            bool low = pos.y < floor + 0.6f;
            GlassSpray("TsugumiHangGlass", pos, Vector2.up, 5, 170f, 0.8f, 2f, 0.05f, 0.5f, floor, false, 0.3f);
            GlassTrack("TsugumiHangingKnife", Order + 29, life, (rib, hot, u) =>
            {
                if (follow == null || f == null || f.rig == null) return false;
                float q = Mathf.Clamp01(u * life / Hangs), way = f.Pos.x >= pos.x ? 1f : -1f, y = low ? floor : pos.y;
                BrokenHex(rib, hot, pos, Mathf.Lerp(0.33f, 0.16f, KMath.Apply(Ease.InQuad, q)), 6, 30f + 90f * q * way, 0.034f + 0.012f * q, 0.12f, 0.03f * (1f - q), seed);
                // a flash on the knife itself says that it is about to go
                if (q > 0.62f) DiamondGlint(rib, hot, pos, 0.5f * KMath.Apply(Ease.InQuad, (q - 0.62f) / 0.38f), 45f, 1f);
                for (int i = 0; i < 3; i++)
                {
                    float on = Mathf.Clamp01((q - 0.12f - 0.22f * i) * 7f);
                    if (on <= 0f) continue;
                    Vector2 p = new(pos.x + way * (0.5f + 0.24f * i), y);
                    Splinter(rib, hot, p - new Vector2(way * 0.09f * on, 0f), p + new Vector2(way * 0.13f * on, 0f), 0.042f * on, i % 2 == 0 ? 0.8f : -0.8f, 0.013f, 0.3f, on * q);
                }
                return true;
            });
        }

        /// <summary>A knife comes home to her hand: the two halves of the seal shut on it.</summary>
        public void TsugumiCatch(Vector2 p, float way)
        {
            Glass("TsugumiCatch", Order + 57, 12f / 60f, false, (rib, hot, u) =>
            {
                float shut = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u / 0.45f)), left = 1f - KMath.Apply(Ease.InCubic, Mathf.Clamp01((u - 0.5f) / 0.5f));
                LetterSeal(rib, hot, p, 0.17f * left, 20f * (1f - shut) * way, 0.16f * (1f - shut));
                if (u > 0.4f) DiamondGlint(rib, hot, p, 0.3f * left, 45f, 1f);
            });
        }

        // =========================================================================================== small marks of single techniques

        /// <summary>A launcher is loaded low: splinters are drawn in round what will strike, though the blow itself is not a heavy one.</summary>
        void TsugumiGatherFor(Fighter f, float blow)
        {
            var w = f != null && f.move != null && f.move.hits.Count > 0 ? f.move.hits[0] : null;
            if (w == null || f.rig == null || w.heavy) return;
            TsugumiGatherAt(f, TsugumiPlaces.Strikes(f, f.move, w), f.MoveTime, blow - 2f);
        }

        /// <summary>A launcher has landed: five splinters stand up out of the deck under him one after the other, the furthest last, and shoot off upwards.</summary>
        public void TsugumiUpdraught(Fighter f)
        {
            if (f == null || f.rig == null) return;
            float face = f.facing >= 0f ? 1f : -1f, seed = Random.Range(0f, 50f);
            Vector2 p = new(f.Pos.x + face * 0.35f, TsugumiPlaces.Floor(f));
            Fleeting("TsugumiUpdraught", MeshKit.Alpha, Order + 26, 20f / 60f, false, (rib, u) =>
            {
                for (int i = 0; i < 5; i++)
                {
                    float q = Mathf.Clamp01((u - 0.07f * i) / 0.68f);
                    if (q <= 0f || q >= 1f) continue;
                    Vector2 root = p + new Vector2(face * 0.2f * i, 0f), d = KMath.Dir(90f - face * (4f * i + 6f * (Hash(i, seed) - 0.5f)));
                    float tall = 0.75f + 0.5f * Hash(i * 3, seed), head = tall * (KMath.Apply(Ease.OutExpo, q) + 0.8f * q), tail = tall * 1.8f * q * q;
                    Splinter(rib, rib, root + d * tail, root + d * Mathf.Max(tail, head), 0.055f * (1f - q * q), i % 2 == 0 ? 0.85f : -0.85f, GlassEdge, 0.3f);
                }
            });
        }

        /// <summary>Returned Unopened: the seal is stamped on him with her heel, unbroken, and sails off with him.</summary>
        void TsugumiReturned(Fighter f)
        {
            var w = Opening(f);
            if (w == null) return;
            float face = f.facing >= 0f ? 1f : -1f;
            Vector2 p = TsugumiPlaces.Strikes(f, f.move, w).At(f) + new Vector2(face * 0.12f, 0.02f);
            Glass("TsugumiReturned", Order + 54, 20f / 60f, false, (rib, hot, u) =>
            {
                float go = KMath.Apply(Ease.OutCubic, u), left = 1f - KMath.Apply(Ease.InCubic, u);
                LetterSeal(rib, hot, p + new Vector2(face * 0.55f * go, 0.12f * go), 0.24f * left * KMath.Apply(Ease.OutBack, Mathf.Clamp01(0.4f + u * 4f)), -50f * face * go, 0f);
            });
        }

        /// <summary>
        /// Overflight: her mantle is tipped with glass while she is over him, until she comes down behind his back.
        /// </summary>
        void TsugumiOverflight(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null || m.vaultTo <= m.vaultFrom) return;
            float up = m.vaultFrom, down = m.vaultTo;
            TsugumiEdge(f, up - 4f, down, 4.8f);
        }

        // =========================================================================================== leaps

        /// <summary>She leaves the deck: chips and smoke.</summary>
        public void TsugumiLeap(Fighter f)
        {
            if (f == null || f.rig == null || f.move == null) return;
            Vector2 p = new(f.Pos.x, TsugumiPlaces.Floor(f));
            WineSmoke(p, -f.facing, 1f, 4);
            GlassSpray("TsugumiLeapChips", p + Vector2.up * 0.05f, new Vector2(-f.facing * 0.7f, 0.8f), 5, 30f, 1.8f, 3.6f, 0.05f, 0.5f, p.y);
        }

        /// <summary>
        /// Stoop: she hangs over him for as long as it takes to look up, glass on every feather of her mantle, brighter until <paramref name="blow"/>.
        /// </summary>
        public void TsugumiHover(Fighter f, float blow, float height)
        {
            if (f == null || f.rig == null || f.move == null) return;
            TsugumiEdge(f, f.MoveTime, blow, height);
        }

        /// <summary>She falls: splinters of air stand over her points, and copies of her crack behind her once she has struck.</summary>
        public void TsugumiFall(Fighter f, float until)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null) return;
            TsugumiDashCopies(f, f.MoveTime, until);
            Track("TsugumiFall", MeshKit.Alpha, Order + 27, (m.total + 6) / 60f, (rib, u) =>
            {
                if (!TsugumiPlaces.Playing(f, m) || f.MoveTime > until) return false;
                Vector2 way = f.rb != null && f.rb.linearVelocity.sqrMagnitude > 1f ? f.rb.linearVelocity.normalized : new Vector2(f.facing * 0.35f, -0.94f), n = new(-way.y, way.x), c = TsugumiPlaces.Chest(f);
                for (int i = 0; i < 5; i++)
                {
                    float k = i / 4f * 2f - 1f, jump = Mathf.Repeat(f.MoveTime * 0.31f + i * 0.37f, 1f);
                    Vector2 root = c + n * (k * 0.55f) - way * (0.2f + 0.3f * jump);
                    RazorLine(rib, rib, root - way * (0.5f + 0.25f * Hash(i, 3.1f)), root, 0.018f * (1f - 0.5f * jump), 0.8f, 0.45f);
                }
                return true;
            });
        }

        /// <summary>
        /// The blow she has in the air, out of her own jump. Her sheet has no beat for its wings (<paramref name="wings"/>) or for its landing, so both are taken from the move and from her feet: her
        /// mantle is tipped with glass until the blow, and the deck breaks on the frame she touches it.
        /// </summary>
        void TsugumiAirDrop(Fighter f, bool wings)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null || m.hits.Count == 0) return;
            float t = f.MoveTime, blow = m.hits[0].from;
            if (wings) TsugumiEdge(f, t + 3f, blow);
            bool down = false;
            Track("TsugumiAirDrop", MeshKit.Alpha, Order, (m.total + 6) / 60f, (rib, u) =>
            {
                if (down || !TsugumiPlaces.Playing(f, m)) return false;
                if (f.MoveTime < blow || !f.Grounded) return true;
                down = true;
                TsugumiLand(f, 0.9f, 0.08f);
                return false;
            });
        }

        /// <summary>She lands on her points: the deck breaks under her, and it is felt.</summary>
        public void TsugumiLand(Fighter f, float size, float shake)
        {
            if (f == null || f.rig == null) return;
            TsugumiPlaces.Now(f);
            Vector2 p = new(Mathf.Lerp(f.Pos.x, TsugumiPlaces.On(f, TsugumiPlaces.Knife.Far, 1f).x, 0.6f), TsugumiPlaces.Floor(f));
            TsugumiFloorBreak(p, f.facing, size);
            GameFeel.Shake(shake);
        }
    }
}
