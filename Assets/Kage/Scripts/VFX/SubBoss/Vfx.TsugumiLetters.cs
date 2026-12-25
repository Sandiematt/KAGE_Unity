using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The two great pictures of Tsugumi's fight. <b>The change</b>: the light runs out of the vials on her hat and into her, the seal she has kept is broken, and she opens as wings of glass.
    /// <b>Dead Letters</b>, her ultimate: glass gathers on her mantle, she is gone from sight in a handful of glass, falls on a mark three times, and then every letter comes back to her.
    /// The stage stays what it is through both. What is large comes with a blow that lands, her wings, and is in pieces within half a second. What warns is small: on a knife, near her, or flat on the deck. Only where
    /// a blow lands does glass stand up out of the deck, and it is gone in half a second.
    /// </summary>
    public partial class Vfx
    {
        // =========================================================================================== the change

        /// <summary>The vials are cracked: their light runs out of both of them in threads, down into her chest, until the wings come.</summary>
        public void TsugumiUnsealLight(Fighter f, float until)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null) return;
            float start = f.MoveTime, seed = Random.Range(0f, 50f);
            GlassTrack("TsugumiUnsealLight", Order + 44, (m.total + 6) / 60f, (rib, hot, u) =>
            {
                if (!TsugumiPlaces.Playing(f, m) || f.MoveTime >= until) return false;
                float t = f.MoveTime, q = Mathf.Clamp01((t - start) / (until - start));
                TsugumiPlaces.Vials(f, out var front, out var back);
                Vector2 chest = TsugumiPlaces.Chest(f);
                for (int side = 0; side < 2; side++)
                {
                    Vector2 a = side == 0 ? front : back, out_ = new Vector2(a.x - chest.x, 0f).normalized * 0.34f;
                    // drops of light, one behind the other, on a bow from the vial to her chest
                    for (int i = 0; i < 6; i++)
                    {
                        float k = Mathf.Repeat(i / 6f + t * 0.035f + 0.3f * Hash(side, seed), 1f);
                        if (k > q * 5f) continue;
                        float e = k * k * (3f - 2f * k);
                        Vector2 p = Vector2.Lerp(a, chest, e) + out_ * Mathf.Sin(e * Mathf.PI), ahead = Vector2.Lerp(a, chest, e + 0.08f) + out_ * Mathf.Sin((e + 0.08f) * Mathf.PI);
                        float size = Mathf.Sin(k * Mathf.PI);
                        Splinter(rib, hot, p, p + (ahead - p).normalized * (0.2f * size), 0.03f * size, i % 2 == 0 ? 0.8f : -0.8f, 0.013f, 0.5f, size);
                    }
                    DiamondGlint(rib, hot, a, (0.16f + 0.05f * Mathf.Sin(t * 0.9f + side)) * (1f - 0.7f * q), 20f + t * 3f, 1f - q);
                }
                // and what has gathered in her
                DiamondGlint(rib, hot, chest, 0.42f * q * q, 45f + t * 2f, q);
                return true;
            });
        }

        /// <summary>The seal on her sash goes: it stands out whole, cracks along its middle, and its halves fall to the deck, while glass rises from the whole deck round her and closes in.</summary>
        public void TsugumiUnsealSeal(Fighter f, float until)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null) return;
            float start = f.MoveTime;
            GlassTrack("TsugumiUnsealSeal", Order + 45, (m.total + 6) / 60f, (rib, hot, u) =>
            {
                if (!TsugumiPlaces.Playing(f, m)) return false;
                float q = (f.MoveTime - start) / 20f;
                if (q >= 1f) return false;
                float split = Mathf.Clamp01((q - 0.4f) / 0.6f);
                LetterSeal(rib, hot, TsugumiPlaces.Hips(f) + new Vector2(f.facing * 0.16f, 0.08f - 0.85f * split * split), 0.29f * KMath.Apply(Ease.OutBack, Mathf.Clamp01(q / 0.22f)) * (1f - 0.8f * split * split), 62f * split, 0.27f * KMath.Apply(Ease.OutCubic, split));
                return true;
            });
            TsugumiRising(f, start, until);
            WineSmoke(TsugumiPlaces.Feet(f), 0f, 1.3f, 8, 0.4f);
        }

        /// <summary>Ten splinters lift off the deck beside her feet, stand, turn their points to her and shoot in, all of them there on <paramref name="until"/>.</summary>
        void TsugumiRising(Fighter f, float from, float until)
        {
            var m = f.move;
            float seed = Random.Range(0f, 50f);
            const int n = 10;
            Fleeting("TsugumiRising", MeshKit.Alpha, BehindBoth(f, 10), (m.total + 6) / 60f, false, (rib, u) =>
            {
                if (!TsugumiPlaces.Playing(f, m) || f.MoveTime >= until || f.MoveTime < from) return;
                Vector2 c = TsugumiPlaces.Chest(f);
                float floor = TsugumiPlaces.Floor(f), whole = (f.MoveTime - from) / (until - from);
                for (int i = 0; i < n; i++)
                {
                    float side = i % 2 == 0 ? 1f : -1f, late = 0.25f * Hash(i, seed), q = Mathf.Clamp01((whole - late) / (1f - late));
                    if (q <= 0f) continue;
                    float x = side * (0.42f + 0.55f * (i / (float)n)), high = 0.3f + 1.2f * Hash(i * 3, seed);
                    float rise = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(q / 0.6f)), go = KMath.Apply(Ease.InCubic, Mathf.Clamp01((q - 0.55f) / 0.45f));
                    Vector2 stands = new(c.x + x, floor + high * rise), p = Vector2.Lerp(stands, c, go), aim = (c - stands).normalized;
                    Vector2 d = Vector2.Lerp(Vector2.up, aim, Mathf.Clamp01((q - 0.35f) / 0.25f)).normalized;
                    float len = (0.18f + 0.12f * Hash(i * 5, seed)) * Mathf.Clamp01(q * 6f) * (1f + 0.8f * go) * Mathf.Clamp01((1f - go) * 5f);
                    Splinter(rib, rib, p - d * (len * 0.5f), p + d * (len * 0.5f), 0.036f * Mathf.Clamp01(q * 6f), Mathf.Sin(f.MoveTime * 0.2f + i), GlassEdge, 0.4f);
                }
            });
        }

        /// <summary>
        /// She opens: her own mantle spreads, and every feather of it is tipped with glass that will not go out again before she strikes. What has gathered in her is let go on the thrust that follows: with it
        /// her wings burst out of her, larger than at any other time (<see cref="TsugumiWingsLand"/>). The stage takes no part in it.
        /// </summary>
        public void TsugumiUnsealWings(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null) return;
            float t = f.MoveTime;
            _changed = _edgeLit = TsugumiClock;
            TsugumiEdge(f, t, m.total + 1f);
            GlassSpray("TsugumiUnsealGlass", TsugumiPlaces.Chest(f), Vector2.up, 10, 120f, 1.6f, 3.6f, 0.08f, 0.8f, TsugumiPlaces.Floor(f), false, 0.9f, BehindBoth(f, 8));
            WineSmoke(TsugumiPlaces.Feet(f), 0f, 1.2f, 6);
        }

        /// <summary>Both knives are turned back along her forearms: a glint on each.</summary>
        public void TsugumiUnsealGrip(Fighter f)
        {
            if (f == null || f.rig == null || f.move == null) return;
            float t = f.MoveTime;
            TsugumiGlintOn(f, TsugumiPlaces.Knife.Far, t, t + 14f, 0.36f);
            TsugumiGlintOn(f, TsugumiPlaces.Knife.Near, t + 5f, t + 19f, 0.36f);
        }

        // =========================================================================================== Dead Letters

        /// <summary>Whether she still plays a part of her ultimate: what belongs to all of it lasts as long as this.</summary>
        static bool TsugumiFlying(Fighter f) => f != null && f.rig != null && f.state == FState.Attack && f.move != null &&
            (f.move == TsugumiAbilities.DeadLetters || f.move == TsugumiAbilities.DeadDive1 || f.move == TsugumiAbilities.DeadDive2 || f.move == TsugumiAbilities.DeadDive3 || f.move == TsugumiAbilities.DeadRecall);

        /// <summary>Dead Letters begins: glass closes in on her from close by, and her diamond grows over her breast (<see cref="TsugumiDiamondAt"/>).</summary>
        public void TsugumiLettersTell(Fighter f, float until)
        {
            if (f == null || f.rig == null || f.move == null) return;
            TsugumiGather(f, () => TsugumiPlaces.Chest(f), f.MoveTime, until, 12, 0.62f, 0.22f, "TsugumiLettersGather");
            TsugumiDiamondAt(f, f.MoveTime, until);
        }

        /// <summary>The warning of the whole ultimate: her diamond, larger than on any knife, over her breast.</summary>
        void TsugumiDiamondAt(Fighter f, float from, float to)
        {
            var m = f.move;
            GlassTrack("TsugumiLettersGlint", Order + 63, (m.total + 6) / 60f, (rib, hot, u) =>
            {
                if (!TsugumiPlaces.Playing(f, m) || f.MoveTime >= to) return false;
                float q = (f.MoveTime - from) / (to - from);
                DiamondGlint(rib, hot, TsugumiPlaces.Chest(f), 0.6f * KMath.Apply(Ease.InQuad, q), 45f + 90f * q, q);
                return true;
            }, 2.6f);
        }

        /// <summary>Her mantle spreads, tipped with glass, while she looks for him, until she is <paramref name="gone"/>. The wings come with each dive that lands.</summary>
        public void TsugumiLettersWings(Fighter f, float gone)
        {
            if (f == null || f.rig == null || f.move == null) return;
            _edgeLit = TsugumiClock;
            TsugumiEdge(f, f.MoveTime, gone);
            WineSmoke(TsugumiPlaces.Feet(f), 0f, 1.2f, 6);
        }

        /// <summary>She is gone: a handful of glass where she was, some of it thrown up after her, and three short lines that say where to.</summary>
        public void TsugumiLettersGone(Fighter f)
        {
            if (f == null || f.rig == null) return;
            Vector2 c = TsugumiPlaces.Chest(f);
            GlassSpray("TsugumiGoneGlass", c, Vector2.up, 14, 110f, 1.6f, 4.6f, 0.095f, 0.75f, TsugumiPlaces.Floor(f), false, 0.8f);
            Fleeting("TsugumiGoneLine", MeshKit.Alpha, Order + 40, 14f / 60f, false, (rib, u) =>
            {
                float head = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.3f + u / 0.25f)), tail = KMath.Apply(Ease.InQuad, u);
                for (int i = -1; i <= 1; i++)
                    RazorLine(rib, rib, c + new Vector2(0.2f * i, 0.95f * tail), c + new Vector2(0.2f * i, 0.95f * head - 0.2f * Mathf.Abs(i)), (i == 0 ? 0.034f : 0.02f) * (1f - u), 0.3f, 0.5f);
            });
        }

        int _dives;         // counts marks and locks: a mark goes out when its spot locks

        /// <summary>
        /// The mark of a dive while it still follows him: a ring of six pieces flat on the deck under his feet that closes, as wide as she strikes. It lies over the floor and under both fighters.
        /// </summary>
        public void TsugumiDiveMark(Vector2 p, in CueArgs a)
        {
            _dives = _dives + 1;
            int mark = _dives;
            var follow = a.follow;
            var f = a.owner;
            if (f == null || f.rig == null) return;
            float ground = p.y + 0.03f, life = Mathf.Max(0.05f, a.seconds), seed = Random.Range(0f, 50f), x = p.x;
            GlassTrack("TsugumiDiveMark", BehindBoth(f, 60), life + 0.05f, (rib, hot, u) =>
            {
                if (!TsugumiFlying(f) || _dives != mark) return false;
                if (follow != null) x = follow.position.x;
                float q = Mathf.Clamp01(u);
                DiveRing(rib, hot, new Vector2(x, ground), Mathf.Lerp(1.2f, 0.85f, KMath.Apply(Ease.OutCubic, q)), 70f * q, 0.05f * KMath.Apply(Ease.OutBack, Mathf.Clamp01(q * 4f)), seed, 0f);
                return true;
            });
        }

        static void DiveRing(Ribbon rib, Ribbon hot, Vector2 c, float r, float rot, float half, float seed, float full)
        {
            if (rib != null && full > 0f)
            {
                // it fills from the middle: when it is full, she is there
                for (int i = 0; i < 6; i++)
                {
                    Vector2 a = KMath.Dir(rot + i * 60f) * (r * full), b = KMath.Dir(rot + i * 60f + 60f) * (r * full);
                    a.y *= 0.2f;
                    b.y *= 0.2f;
                    Color k = i % 2 == 0 ? TsugumiDeep : TsugumiGlint;       // never the accent: it is too near the red of a blow that can't be guarded
                    rib.AddTriangle(c, c + a, c + b, k, k, k);
                }
            }
            BrokenHex(rib, hot, c, r, 6, rot, half, 0.1f, 0.02f, seed, 0.2f);
        }

        /// <summary>
        /// The mark has locked: he can leave it now. The ring stops and fills from the middle until she strikes. Four points on the deck show which way she skims on, to
        /// <paramref name="a"/>'s direction, and light one after the other. All of it lies flat on the deck.
        /// </summary>
        public void TsugumiDiveLock(Vector2 p, in CueArgs a)
        {
            _dives = _dives + 1;
            var f = a.owner;
            if (f == null || f.rig == null) return;
            float way = a.dir.x >= 0f ? 1f : -1f, life = Mathf.Max(0.1f, a.seconds), seed = Random.Range(0f, 50f);
            Vector2 c = p + Vector2.up * 0.03f;
            GlassTrack("TsugumiDiveLock", BehindBoth(f, 59), life, (rib, hot, u) =>
            {
                if (!TsugumiFlying(f)) return false;
                float snap = 1f - KMath.Apply(Ease.OutBack, Mathf.Clamp01(u * 6f)), blink = u > 0.72f ? 0.014f * Mathf.Sin(u * 90f) : 0f;
                DiveRing(rib, hot, c, 0.85f + 0.3f * snap, 0f, 0.062f + blink, seed, u);
                for (int i = 0; i < 4; i++)
                {
                    float k = (i + 1f) / 4f, on = Mathf.Clamp01((u * 1.5f - 0.18f * i) * 5f);
                    if (on <= 0f) continue;
                    Vector2 t = new(c.x + way * (0.98f + 0.28f * i), c.y);
                    Splinter(rib, hot, t - new Vector2(way * 0.11f, 0f) * on, t + new Vector2(way * 0.14f, 0f) * on, 0.038f * on, i % 2 == 0 ? 0.8f : -0.8f, GlassEdge, 0.3f, u > k * 0.8f ? 1f : 0f);
                }
                return true;
            });
        }

        /// <summary>She shows over the mark: glass runs together into her out of the air, her mantle is tipped with it, and she hangs there until she falls.</summary>
        public void TsugumiDiveShow(Fighter f, float blow)
        {
            if (f == null || f.rig == null || f.move == null) return;
            TsugumiPlaces.Now(f);
            Vector2 c = TsugumiPlaces.Chest(f);
            float seed = Random.Range(0f, 50f);
            Glass("TsugumiDiveShow", Order + 42, 14f / 60f, false, (rib, hot, u) =>
            {
                float e = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u / 0.55f));
                for (int i = 0; i < 12 && e < 1f; i++)
                {
                    Vector2 d = KMath.Dir(i * 30f + 20f * Hash(i, seed));
                    float r = (0.5f + 0.2f * Hash(i * 3, seed)) * (1f - e);
                    Splinter(rib, hot, c + d * (r + 0.3f * (1f - e)), c + d * r, 0.04f, i % 2 == 0 ? 0.8f : -0.8f, GlassEdge, 0.5f, 1f);
                }
                if (u > 0.4f) DiamondGlint(rib, hot, c, 0.6f * (1f - (u - 0.4f) / 0.6f), 45f, 1f);
            });
            TsugumiTell(f, 0.28f, false);
            TsugumiHover(f, blow, 5.4f);
        }

        /// <summary>After the first and the second dive she straightens and is gone again: at the end of the move a handful of glass falls where she stood. After the third she stays.</summary>
        void TsugumiDiveGone(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null || m == TsugumiAbilities.DeadDive3) return;
            Track("TsugumiDiveGone", MeshKit.Alpha, Order, (m.total + 6) / 60f, (rib, u) =>
            {
                if (!TsugumiPlaces.Playing(f, m)) return false;
                if (f.MoveTime < m.total - 3f) return true;
                GlassSpray("TsugumiGoneGlass", TsugumiPlaces.Chest(f), Vector2.up, 12, 120f, 1.4f, 4f, 0.09f, 0.7f, TsugumiPlaces.Floor(f), false, 0.8f);
                return false;
            });
        }

        /// <summary>
        /// Every knife she has lost is called: a ring runs out from her open hand, the way a bell is heard. Where it hangs is drawn by the knife itself (<see cref="TsugumiHangingKnife"/>).
        /// </summary>
        public void TsugumiCall(Fighter f)
        {
            if (f == null || f.rig == null) return;
            TsugumiPlaces.Now(f);
            Vector2 c = TsugumiPlaces.Hand(f, TsugumiPlaces.Knife.Far) + Vector2.up * 0.16f;
            float seed = Random.Range(0f, 50f);
            Glass("TsugumiCall", Order + 43, 20f / 60f, false, (rib, hot, u) =>
            {
                BrokenHex(rib, hot, c, Mathf.Lerp(0.12f, 0.5f, KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.06f + u))), 6, 20f * u, 0.045f * (1f - u), 0.1f + 0.6f * u, 0.1f * u, seed);
                DiamondGlint(rib, hot, c, 0.5f * (1f - u), 45f + 40f * u, 1f - u);
            });
        }

        /// <summary>
        /// The letters are called home: glass tips her mantle while the knives hang and fly, and flares with each one that lands. With the last her wings burst out. On <paramref name="spent"/> the light is gone.
        /// </summary>
        public void TsugumiRecall(Fighter f, float spent)
        {
            if (f == null || f.rig == null || f.move == null) return;
            TsugumiEdge(f, f.MoveTime, spent);
        }

        /// <summary>It is over, and she has nothing left: her quills lie round her on the deck, smoke rolls off, and she kneels in it. Now she can be hit.</summary>
        public void TsugumiSpent(Fighter f)
        {
            if (f == null || f.rig == null) return;
            Vector2 p = TsugumiPlaces.Feet(f);
            GlassSpray("TsugumiSpent", TsugumiPlaces.Chest(f) + Vector2.up * 0.5f, Vector2.up, 14, 160f, 1.4f, 3.6f, 0.11f, 1.35f, p.y, false, 0.2f);
            WineSmoke(p, 0f, 1.3f, 8);
        }
    }
}
