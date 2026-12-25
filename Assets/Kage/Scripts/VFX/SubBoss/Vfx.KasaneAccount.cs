using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The two moments of Kasane's fight that are to be remembered: the change into "Balanced Accounts" (his coil falls off him, the weight wheels once, two pans hang from his iron and dip
    /// until they are level, and four weights come down round him as they are), and "The Account Is Closed" (each cast strikes a page out of the ledger, and his seal comes down on the
    /// floor), with "Paid in Full" for whoever a cast has caught.
    /// <para>
    /// The street stays the street (the owner's rule, 2026-12-25): it changes only where a blow lands, and only for half a second. Nothing much over a metre stands still behind the fighters. What is
    /// bigger comes with the blow and is falling from its first frame. Lines and marks that warn of a blow are no scenery and stay until it comes.
    /// </para>
    /// </summary>
    public partial class Vfx
    {
        // =========================================================================================== the phase change

        /// <summary>
        /// Balanced Accounts begins: scraps fly up out of the closed book round him. The change itself is his move <c>kasane.balance</c>, shot by shot, from its cues. For a phase that has no such
        /// move the weights and the pans come here, on their own clock.
        /// </summary>
        public void KasanePhaseBurst(Fighter f)
        {
            if (f == null || f.rig == null) return;
            Vector2 feet = KasaneAnchors.Feet(f);
            BrokenRing(feet, 1.5f, KasaneWeightGlow, 0.34f);
            KasaneScraps(feet + Vector2.up * 0.9f, 12, 4.4f, 11f, 0.9f, f);
            if (f.Phases?.Current?.enterMove != null) return;
            KasaneVault(f, false);
            KasaneBalanceBeam(f);
        }

        /// <summary>Frame 12: he shakes his arm out. Turn after turn of links falls off it, and the weight meets the deck beside his foot.</summary>
        void KasaneUncoil(Fighter f)
        {
            const int Count = 11;
            float from = f.MoveTime, seed = Random.value, ground = KasaneAnchors.Ground(f) + 0.04f, face = f.facing;
            bool landed = false;
            var left_ = new Vector2[Count];
            var gone = new bool[Count];
            KasaneRide("KasaneUncoil", MeshKit.Alpha, Order + 42, f, from, from + 56f, (rib, t) =>
            {
                Vector2 arm = KasaneAnchors.ChainFist(f);
                for (int i = 0; i < Count; i++)
                {
                    float age = (t - from - i * 1.1f) / 60f;
                    if (age < 0f) continue;
                    if (!gone[i]) (gone[i], left_[i]) = (true, arm + new Vector2((Hash(i, seed) - 0.7f) * 0.3f * face, 0.06f));      // it falls from where the arm was then
                    Vector2 p = Thrown(left_[i], new Vector2((Hash(i + 5, seed) - 0.4f) * 2.6f * face, 0.5f + 1.1f * Hash(i + 11, seed)), age, 0.6f, 19f, ground);
                    float left = 1f - KMath.Smooth01((age - 0.6f) / 0.18f), turn = p.y > ground ? age * 700f * (Hash(i, seed) - 0.5f) + 60f * i : 12f * i;
                    Vector2 d = KMath.Dir(turn) * (0.075f * left);
                    if (left > 0.05f) KasaneLinks(rib, p - d, p + d, 0.15f * left);
                }
            });
            KasaneRide("KasaneUncoilThud", MeshKit.Alpha, Order + 43, f, from + 14f, from + 18f, (rib, t) =>
            {
                if (landed) return;
                landed = true;
                Vector2 at = KasaneAnchors.Weight(f, out _, out var weight) ? weight : KasaneAnchors.Feet(f) + new Vector2(face * 0.5f, 0f);
                KasaneDent(new Vector2(at.x, KasaneAnchors.Ground(f)), face, 0.8f, f);
            });
        }

        /// <summary>The band behind his weight or his sickle in a move that strikes nobody: the one slow wheel of the phase change.</summary>
        void KasaneBand(Fighter f, KasaneAnchors.Part part, float from, float to, float width)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                bool hot = pass == 1;
                KasaneRide(hot ? "KasaneBandHot" : "KasaneBand", hot ? AddHDR(1.9f) : MeshKit.Alpha, Order + 54 + pass, f, from, to + 8f, (rib, t) =>
                {
                    if (!KasaneTraced(f, part, Mathf.Max(from, t - 11f), Mathf.Min(t, to), 3f)) return;
                    KasaneCutArt(hot ? null : rib, hot ? rib : null, t / 60f, 0.19f, width, part == KasaneAnchors.Part.Weight, false, 0.3f, Mathf.Clamp01((t - to) / 5f), 0f, 1.36f);
                });
            }
        }

        /// <summary>
        /// Four weights are put down on his side as the scale comes level: they drop out of the sky one after another, one between his feet and three behind him, dent the deck, rock once and are gone a quarter of a second later. With
        /// <paramref name="ride"/> on the move's clock from its cue, so that the first meets the deck on the frame of <c>.level</c>; without, on its own.
        /// </summary>
        void KasaneVault(Fighter f, bool ride)
        {
            Vector2 c = KasaneAnchors.Feet(f);
            float seed = Random.Range(0f, 40f), face = f.facing >= 0f ? 1f : -1f;
            float fore = Mathf.Max((KasaneAnchors.Body(f, SpritePoint.FootL, B.FootF).x - c.x) * face, (KasaneAnchors.Body(f, SpritePoint.FootR, B.FootN).x - c.x) * face);
            const float Shot = 40f;
            if (!ride)
            {
                Dyn("KasaneVault", MeshKit.Alpha, KasaneFloorOrder + 2, Shot / 60f, false, (rib, u) => KasaneVaultArt(rib, c, face, fore, u * Shot, seed));
                return;
            }
            float from = f.MoveTime;
            KasaneRide("KasaneVault", MeshKit.Alpha, KasaneFloorOrder + 2, f, from, from + Shot, (rib, t) => KasaneVaultArt(rib, c, face, fore, t - from, seed));
        }

        // They stand on his own side: the first behind his front foot, the others in a row at his back. One before him would look like a blow at Kage.
        static void KasaneVaultArt(Ribbon rib, Vector2 c, float face, float fore, float t, float seed)
        {
            for (int i = 0; i < 4; i++)
            {
                float lands = 16f + 2f * i, air = (t - lands + 11f) / 11f, after = t - lands, size = i == 1 ? 0.5f : i == 2 ? 0.44f : 0.38f;
                if (air <= 0f || after > 17f) continue;
                Vector2 deck = c + new Vector2(face * (i == 0 ? Mathf.Clamp(fore - 0.42f, 0f, 0.6f) : -0.7f - 0.58f * i), 0f);
                if (after < 0f)
                {
                    KasaneBlock(rib, deck + Vector2.up * (size + 5.2f * (1f - air * air)), -90f, size);
                    continue;
                }
                float left = 1f - KMath.Smooth01((after - 8f) / 9f), hop = 0.13f * Mathf.Abs(Mathf.Sin(after * 0.4f)) * Mathf.Exp(-after * 0.2f);
                KasaneCracksArt(rib, deck, i % 2 == 0 ? 1f : -1f, 0.5f, after / 17f, seed + 7f * i, 3);
                KasaneBlock(rib, deck + Vector2.up * (size * left + hop), -90f + (i % 2 == 0 ? 6f : -6f) * Mathf.Sin(after * 0.5f), size * left);
            }
        }

        /// <summary>
        /// He is the beam of a scale: a pan hangs from the hook of his sickle with his coins in it, another holds up the weight at the end of his chain. They dip by turns, less each time, and are
        /// level when they go. Without the move they hang from his fists.
        /// </summary>
        public void KasaneBalanceBeam(Fighter f)
        {
            if (f == null || f.rig == null) return;
            const float Shot = 21f;
            float from = f.MoveTime;
            void Pans(Ribbon rib, float t)
            {
                float open = KMath.Apply(Ease.OutBack, Mathf.Clamp01((t + 1f) / 5f)) * (1f - KMath.Smooth01((t - Shot + 4f) / 4f)), dip = 0.2f * Mathf.Exp(-0.13f * t) * Mathf.Cos(0.62f * t);
                if (!KasaneAnchors.Sickle(f, out _, out var hook)) hook = KasaneAnchors.SickleFist(f);
                if (!KasaneAnchors.Weight(f, out var fist, out var weight)) (fist, weight) = (KasaneAnchors.ChainFist(f), KasaneAnchors.ChainFist(f) + Vector2.down * 0.5f);
                KasanePanArt(rib, hook, hook + Vector2.down * (0.6f + dip), open, true);
                KasanePanArt(rib, fist, weight + Vector2.down * (0.12f - dip * 0.5f), open, false);
            }
            if (f.IsAttacking && f.move != null && f.move.id == KasaneAbilities.Settle)
                KasaneRide("KasaneBalanceBeam", MeshKit.Alpha, Order + 41, f, from, from + Shot, (rib, t) => Pans(rib, t - from));
            else
                Dyn("KasaneBalanceBeam", MeshKit.Alpha, Order + 41, Shot / 60f, false, (rib, u) => { if (f != null && f.rig != null) Pans(rib, u * Shot); });
        }

        // One pan on two cords, open wide; with coins, or empty for the weight that lies in it.
        static void KasanePanArt(Ribbon rib, Vector2 from, Vector2 dish, float open, bool coins)
        {
            if (open < 0.05f) return;
            float half = 0.3f * open;
            for (int k = -1; k <= 1; k += 2)
            {
                KasaneBar(rib, from, dish + new Vector2(k * half, 0f), 0.014f, KasaneInk);
                KasaneBar(rib, from, dish + new Vector2(k * half, 0f), 0.006f, KasaneCoinRim);
            }
            if (coins) for (int c = 0; c < 4; c++) KasaneMonFlat(rib, dish + new Vector2((c % 3 - 1) * 0.4f * half, 0.03f + 0.045f * (c / 3)), 0.09f * open);
            for (int layer = 0; layer < 2; layer++)
            {
                float e = layer == 0 ? 0.013f : 0f;
                Color col = layer == 0 ? KasaneInk : KasaneWeightGlow;
                rib.Break();
                for (int i = 0; i <= 10; i++)
                {
                    float x = i / 5f - 1f, deep = 0.13f * open * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x));
                    rib.Add(dish + new Vector2(x * (half + e), e), dish + new Vector2(x * (half + e), -deep - e), col, col);
                }
                rib.Break();
            }
            KasaneBar(rib, dish + new Vector2(-half, 0f), dish + new Vector2(half, 0f), 0.011f, KasaneCoinRim);
        }

        /// <summary>Frame 72, "Balanced.": a level line runs out through his fists to both sides, no further than a hand past them, and is gone as it goes (longer, it crossed Kage's face and looked like the warning of a cast), the rim of a mon flies open round him, and the coins jump out of the pan.</summary>
        void KasaneLevelled(Fighter f)
        {
            Vector2 c = (KasaneAnchors.ChainFist(f) + KasaneAnchors.SickleFist(f)) * 0.5f;
            Dyn("KasaneLevelled", MeshKit.Alpha, KasaneFloorOrder + 3, 17f / 60f, false, (rib, u) =>
            {
                float head = 1.1f * KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u * 1.15f)), tail = 1.1f * KMath.Apply(Ease.InOutQuad, u), w = 0.024f * (1f - u);
                for (int s = -1; s <= 1; s += 2)
                    for (int k = 0; k < 2; k++)
                        KasaneRuleArt(rib, c + new Vector2(s * (0.2f + tail), -0.085f * k), c + new Vector2(s * (0.25f + head) * (1f - 0.2f * k), -0.085f * k), 1f, k == 0 ? w : w * 0.45f, KasaneCoinRim, false);
                float go = KMath.Apply(Ease.OutExpo, u);
                for (int i = 0; i < 4; i++) KasaneRimPiece(rib, c, 0.5f + 0.7f * go, 45f + 90f * i + 30f * go, 44f * (1f - 0.5f * u), 0.17f * (1f - u));
            });
            Dyn("KasaneLevelledHot", AddHDR(2f), Order + 62, 12f / 60f, false, (rib, u) => KasaneGlintArt(rib, c, 0.75f * (1f - u * u), 0f, KasaneWeightCore, true));
            BrokenRing(KasaneAnchors.Feet(f), 2.1f, KasaneWeightGlow, 0.4f);
            Vector2 pan = KasaneAnchors.Sickle(f, out _, out var hook) ? hook + Vector2.down * 0.55f : KasaneAnchors.SickleFist(f);
            KasaneCoinSpill(pan, Vector2.up, 4, KasaneAnchors.Ground(f), f);
            GameFeel.Shake(0.12f);          // nobody is hit: the camera feels it, the picture keeps its light
        }

        /// <summary>He is ready: the weight drops into its turn. Dust off the deck, a light on the iron.</summary>
        void KasaneSettled(Fighter f)
        {
            Vector2 feet = KasaneAnchors.Feet(f);
            KasaneWisps("KasaneDust", f, feet, 0.8f, 0f, 6, KasaneDust, 0.22f);
            if (!KasaneAnchors.Weight(f, out _, out var weight)) return;
            KasaneRide("KasaneSettled", MeshKit.Alpha, Order + 63, f, f.MoveTime, f.MoveTime + 12f, (rib, t) =>
            {
                if (KasaneAnchors.Weight(f, out _, out var now)) KasaneGlintArt(rib, now, 0.36f * Mathf.Sin(Mathf.Clamp01((f.move.total - t) / 14f) * Mathf.PI), 20f, KasaneCoinRim, false);
            });
        }

        // =========================================================================================== paper

        /// <summary>Scraps of a page thrown from <paramref name="p"/>, <paramref name="up"/> m/s upwards and <paramref name="wide"/> across: they flip over as they sink, and are gone in <paramref name="life"/> seconds.</summary>
        void KasaneScraps(Vector2 p, int n, float up, float wide = 5f, float life = 0.9f, Fighter owner = null)
        {
            float seed = Random.Range(0f, 30f);
            KasaneLoose("KasaneScraps", MeshKit.Alpha, KasaneFloorOrder + 5, owner, life, (rib, u, held) =>
            {
                for (int i = 0; i < n; i++)
                {
                    float t = u * life, drift = Mathf.Sin(t * 6f + i * 1.9f);
                    Vector2 at = Thrown(p, new Vector2((Hash(i, seed) - 0.5f) * wide, up * (0.55f + 0.6f * Hash(i + 3, seed))), t, 2.6f, 2.2f, -99f) + new Vector2(0.12f * drift, 0f);
                    float s = (0.07f + 0.06f * Hash(i + 8, seed)) * held * (1f - KMath.Smooth01((u - 0.7f) / 0.3f)), flip = Mathf.Cos(t * (7f + 5f * Hash(i + 2, seed)) + i), rot = 40f * drift + 70f * i;
                    if (s < 0.01f) continue;
                    Vector2 a = KMath.Dir(rot) * s, b = KMath.Dir(rot + 90f) * (s * 0.7f * Mathf.Max(0.12f, Mathf.Abs(flip)));
                    Color c = flip > 0f ? KasanePaper : KasanePaperShade;
                    KasanePlate(rib, at - a - b, at + a - b, at + a + b, at - a + b * 0.6f, c, 0.009f);
                    if (Mathf.Abs(flip) > 0.4f) KasaneBar(rib, at - a * 0.6f, at + a * 0.5f, 0.006f, KasaneInk);
                }
            });
        }

        // =========================================================================================== The Account Is Closed

        /// <summary>
        /// One entry of the ultimate is made: as a cast lands on Kage, and never for one that misses or meets his guard (the owner: the scene changes only on a hit), a page of the ledger stands behind the place, struck through corner to corner, and is falling already. It
        /// folds, sheds a few scraps and is gone in 0.4 s. Nothing hangs there before the cast or between two of them.
        /// </summary>
        public void KasaneStruckOut(Vector2 place, float face)
        {
            float seed = Random.Range(0f, 40f), side = Random.value < 0.5f ? 1f : -1f;
            Vector2 top = new Vector2(place.x - face * 0.25f, Mathf.Clamp(place.y + 1.3f, 2.5f, 3.1f));
            const float Life = 0.4f;
            Dyn("KasaneStruckOut", MeshKit.Alpha, KasaneFloorOrder - 2, Life, false, (rib, u) => KasaneLeafArt(rib, top, side * 4f, 1f, 0.35f + u * Life * 20f, u, seed, side));
            KasaneScraps(top + Vector2.down * 0.9f, 6, 2.2f, 6f, 0.42f);
        }

        static void KasaneLeafArt(Ribbon rib, Vector2 top, float lean, float open, float struck, float fall, float seed, float side)
        {
            float drop = fall * (0.45f + 0.55f * fall), shut = Mathf.Max(1f - KMath.Apply(Ease.OutCubic, open), 0.55f * drop);
            Vector2 at = top + new Vector2(side * 0.6f * drop, -2.3f * drop);
            float tilt = lean + side * 62f * drop, wide = Mathf.Lerp(1f, 0.04f, KMath.Smooth01((fall - 0.25f) / 0.75f));
            KasanePage(rib, at, 1.3f, 2.1f, wide, tilt, side * 0.5f * drop, seed, 1f, shut, 0.2f);
            if (struck <= 0f || drop > 0.6f) return;
            // struck through, corner to corner, with one stroke and a second under it
            Vector2 P(float x, float y) => at + KMath.Rot(new Vector2(x * wide, y), tilt);
            for (int k = 0; k < 2; k++)
                KasaneRuleArt(rib, P(-0.62f, (-0.35f - 0.18f * k) * (1f - shut)), P(0.62f, (-1.7f - 0.18f * k) * (1f - shut)), KMath.Apply(Ease.OutExpo, Mathf.Clamp01(struck - 0.35f * k)), 0.035f - 0.016f * k, KasaneCoinRim, false);
        }

        /// <summary>
        /// The seal under Kage, the one thing of his that no guard stops and so the one that is red: the ground it will strike is boxed and fills, his seal reddens on it, and as the count runs out the
        /// stamp itself, as wide as the ground it is meant for, comes down out of the sky in one movement and meets the deck on the frame it strikes.
        /// </summary>
        void KasaneSealMark(Vector2 p, in CueArgs a)
        {
            var follow = a.follow;
            float half = Mathf.Max(0.3f, a.size.x * 0.5f), span = Mathf.Max(0.1f, a.seconds), life = span + 0.5f;
            Track("KasaneSealMark", MeshKit.Alpha, KasaneFloorOrder, life, (rib, u) =>
            {
                float t = KasaneWarned(follow, u * life / span);
                if (t < 0f) return false;
                Vector2 c = new Vector2(follow.position.x, p.y);
                KasaneMarkArt(rib, c, half, t, UnguardableRed, KasaneLedgerRed, Color.Lerp(KasaneLedgerRed, KasaneInk, 0.5f));
                KasaneSeal(rib, c + new Vector2(0f, 0.09f), half * 0.62f * KMath.Apply(Ease.OutBack, Mathf.Clamp01(t * 5f)), 0f, UnguardableRed, 0f, 0.2f);
                return true;
            });
            Track("KasaneSealStamp", MeshKit.Alpha, KasaneFloorOrder + 4, life, (rib, u) =>
            {
                float t = KasaneWarned(follow, u * life / span);
                if (t < 0f) return false;
                float fall = (t - 0.58f) / 0.42f;
                if (fall <= 0f) return true;
                float y = Mathf.Lerp(5.6f, 0.1f, fall * fall);
                KasaneStampBlockArt(rib, new Vector2(follow.position.x, p.y + y), half * 0.92f, t);
                return true;
            });
        }

        // The stamp: a gold knob, an iron block with his mon let into it, and the red face under it.
        static void KasaneStampBlockArt(Ribbon rib, Vector2 c, float half, float heat)
        {
            float h = half * 0.82f;
            KasaneDisc(rib, c + new Vector2(0f, h * 1.42f), half * 0.27f + 0.02f, half * 0.24f + 0.02f, KasaneInk);
            KasanePlate(rib, c + new Vector2(-half * 0.2f, h * 0.9f), c + new Vector2(half * 0.2f, h * 0.9f), c + new Vector2(half * 0.14f, h * 1.35f), c + new Vector2(-half * 0.14f, h * 1.35f), KasaneGoldShade, 0.018f);
            KasaneDisc(rib, c + new Vector2(0f, h * 1.42f), half * 0.27f, half * 0.24f, KasaneWeightGlow);
            KasaneDisc(rib, c + new Vector2(-half * 0.06f, h * 1.48f), half * 0.15f, half * 0.12f, KasaneCoinRim);
            KasanePlate(rib, c + new Vector2(-half, 0f), c + new Vector2(half, 0f), c + new Vector2(half * 0.8f, h), c + new Vector2(-half * 0.8f, h), KasaneLink, 0.02f);
            KasaneQuad(rib, c + new Vector2(-half * 0.82f, h * 0.93f), c + new Vector2(half * 0.82f, h * 0.93f), c + new Vector2(half * 0.8f, h), c + new Vector2(-half * 0.8f, h), KasaneLinkLit);
            KasaneQuad(rib, c + new Vector2(-half, 0.06f), c + new Vector2(half, 0.06f), c + new Vector2(half * 0.97f, 0.15f), c + new Vector2(-half * 0.97f, 0.15f), KasaneWeightGlow);
            KasaneQuad(rib, c + new Vector2(-half * 0.98f, 0f), c + new Vector2(half * 0.98f, 0f), c + new Vector2(half * 0.98f, 0.06f), c + new Vector2(-half * 0.98f, 0.06f), Color.Lerp(KasaneLedgerRed, UnguardableRed, heat));
            KasaneMon(rib, c + new Vector2(0f, h * 0.56f), half * 0.3f, 0f, 0f);
        }

        // The seal struck into the deck, half a second long: hot, then cooling, and it closes from its edges.
        void KasanePrint(Vector2 p, float half, Color hot, Color cold)
        {
            Dyn("KasaneSealPrint", MeshKit.Alpha, KasaneFloorOrder + 3, 0.5f, false, (rib, u) =>
            {
                float left = 1f - KMath.Smooth01((u - 0.55f) / 0.45f);
                if (left > 0.03f) KasaneSeal(rib, p + new Vector2(0f, 0.1f), half * Mathf.Lerp(1.18f, 1f, Mathf.Clamp01(u * 8f)) * (0.55f + 0.45f * left), 0f, Color.Lerp(hot, cold, Mathf.Clamp01(u / 0.5f)), 0f, 0.24f);
            });
        }

        /// <summary>
        /// The heel comes down and the stamp with it. The block flies to pieces and his seal stands small in the deck. Kage was not under it, for all this knows yet: what the blow does when he was is
        /// <see cref="KasaneSealed"/>.
        /// </summary>
        void KasaneSealSlam(Fighter f, Vector2 p, float width)
        {
            float half = Mathf.Max(0.5f, width * 0.5f), seed = Random.Range(0f, 40f);
            KasaneDent(p, f != null ? f.facing : 1f, 0.42f);
            KasanePrint(p, 0.44f, UnguardableRed, KasaneLedgerRed);
            Dyn("KasaneBlockBroken", MeshKit.Alpha, KasaneFloorOrder + 6, 0.5f, false, (rib, u) =>
            {
                if (u < 0.1f) { KasaneStampBlockArt(rib, p, half * 0.92f, 1f); return; }
                float t = (u - 0.1f) * 0.6f;
                for (int i = 0; i < 9; i++)
                {
                    float k = (i % 3 - 1f) * 0.62f, row = i / 3;
                    Vector2 at = Thrown(p + new Vector2(k * half, 0.12f + 0.24f * row), new Vector2(k * 5.5f + (Hash(i, seed) - 0.5f) * 2f, 2.4f + 1.6f * row), t, 1.2f, 12f, p.y + 0.04f);
                    float s = half * (0.2f + 0.08f * Hash(i + 4, seed)) * (1f - KMath.Smooth01((u - 0.55f) / 0.45f)), rot = 500f * t * (Hash(i + 6, seed) - 0.5f) + 20f * i;
                    if (s < 0.015f) continue;
                    Vector2 x = KMath.Dir(rot) * s, y = KMath.Dir(rot + 90f) * (s * 0.75f);
                    KasanePlate(rib, at - x - y, at + x - y * 0.7f, at + x * 0.8f + y, at - x + y * 0.8f, i % 4 == 0 ? KasaneWeightGlow : i % 3 == 0 ? KasaneLinkLit : KasaneLink, 0.014f);
                }
            });
            Burst("KasaneSealBurst", p + Vector2.up * 0.1f, KasaneFan(7, 1.05f), UnguardableRed, 8f / 60f, false, 0.6f, Order + 40);
            KasaneScraps(p + Vector2.up * 0.4f, 6, 3.6f, 5f, 0.5f);
            GameFeel.Shake(0.22f);
        }

        /// <summary>The seal has struck Kage: the deck breaks under him, the seal stands in it as wide as it was marked, red shards shoot out flat to both sides, and the picture jumps.</summary>
        internal void KasaneSealed(Fighter f, Vector2 at)
        {
            var p = new Vector2(at.x, KasaneAnchors.Ground(f));
            KasaneCrater(p, f.facing, 1.45f);
            KasanePrint(p, 0.68f, UnguardableRed, KasaneLedgerRed);
            Burst("KasaneSealBurst", p + Vector2.up * 0.1f, KasaneFan(9, 2.1f), UnguardableRed, 11f / 60f, true, 0.7f, Order + 40);
            GameFeel.Kick(Vector2.down, 0.17f);
            GameFeel.Punch(0.07f);
        }

        // Shards in a low fan off the deck, the flat ones longest.
        static Shard[] KasaneFan(int n, float reach)
        {
            var shards = new Shard[n];
            for (int i = 0; i < n; i++)
            {
                float a = 8f + 164f * i / (n - 1f), flat = Mathf.Abs(a - 90f) / 90f;
                shards[i] = new Shard { angle = a + Random.Range(-6f, 6f), reach = reach * Mathf.Lerp(0.38f, 1f, flat) * Random.Range(0.8f, 1.05f), half = reach * Random.Range(0.024f, 0.04f) };
            }
            return shards;
        }

        // =========================================================================================== Paid in Full

        /// <summary>
        /// What Kage owes is called in while everything he has waits over his crest: small mon come up off the deck round Kage one after another and fly into the hook. They are the count of the time there
        /// is left: the last is in as the sickle glints.
        /// </summary>
        void KasaneCalledIn(Fighter f)
        {
            var m = f.move;
            var target = f.opponent;
            var last = m.hits[m.hits.Count - 1];
            const int Count = 7;
            float from = f.MoveTime, span = Mathf.Max(6f, last.from - 6f - from), seed = Random.Range(0f, 40f), ground = KasaneAnchors.Ground(f) + 0.1f;
            KasaneRide("KasaneCalledIn", MeshKit.Alpha, Order + 46, f, from, last.from - 1f, (rib, t) =>
            {
                if (!KasaneAnchors.Sickle(f, out _, out var hook)) return;
                float x = target != null && target.rig != null ? target.Pos.x : KasaneAnchors.Feet(f).x + f.facing;
                for (int i = 0; i < Count; i++)
                {
                    float q = Mathf.Clamp01((t - from - span * 0.6f * i / Count) / (span * 0.4f));
                    if (q <= 0f || q >= 1f) continue;
                    Vector2 a = new Vector2(x + (Hash(i, seed) - 0.5f) * 1.5f, ground), way = a + new Vector2(f.facing * (0.5f + 0.5f * Hash(i + 4, seed)), 1.6f);
                    float go = q * q * (3f - 2f * q);
                    Vector2 p = Vector2.Lerp(Vector2.Lerp(a, way, go), Vector2.Lerp(way, hook, go), go);
                    KasaneMon(rib, p, 0.095f * Mathf.Min(1f, 6f * q) * Mathf.Min(1f, 5f * (1f - q)), t * 0.45f + i, 40f * i, 1f, false);
                }
            });
        }

        /// <summary>
        /// The last entry falls: as the sickle goes through, and only then, the great mon Kage owed stands behind the cut, already in two. Its halves slip apart along the way the sickle went, tip over and
        /// are gone in under half a second.
        /// </summary>
        public void KasaneSplitMon(Fighter f)
        {
            float face = f.facing;
            Vector2 c = KasaneAnchors.Feet(f) + new Vector2(face * 0.75f, 1.6f);
            Dyn("KasaneSplitMon", MeshKit.Alpha, KasaneFloorOrder - 1, 0.44f, false, (rib, u) =>
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    float go = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(0.12f + u * 1.4f)), fall = u * (0.3f + 0.7f * u);
                    KasaneHalfMon(rib, c + new Vector2(face * s * 0.42f * go, s * 0.16f * go - 1.5f * fall), 1.15f * (1f - 0.8f * KMath.Smooth01((u - 0.3f) / 0.7f)), 90f + face * 32f, s * face, -s * face * 40f * fall);
                }
            });
        }

        // One half of a mon, cut along cut degrees; side picks the half, tip turns it as it falls.
        static void KasaneHalfMon(Ribbon rib, Vector2 c, float r, float cut, float side, float tip)
        {
            if (r < 0.05f) return;
            const int seg = 22;
            float start = cut + tip + (side > 0f ? -180f : 0f);
            void Half(float radius, Color col)
            {
                Vector2 last = c + KMath.Dir(start) * radius;
                for (int i = 1; i <= seg; i++)
                {
                    Vector2 p = c + KMath.Dir(start + 180f * i / seg) * radius;
                    rib.AddTriangle(c, last, p, col, col, col);
                    last = p;
                }
            }
            Half(r + 0.022f, KasaneInk);
            Half(r, Color.Lerp(KasaneCoinRim, KasaneDusk, 0.2f));
            Half(r * 0.84f, Color.Lerp(KasaneGoldShade, KasaneDusk, 0.2f));
            Half(r * 0.78f, Color.Lerp(KasaneWeightGlow, KasaneDusk, 0.2f));
            Vector2 e = KMath.Dir(start) * r, n = new Vector2(-e.y, e.x);
            // half of the square hole, and the mark beside it
            KasaneQuad(rib, c - e * 0.44f, c + e * 0.44f, c + (e + n) * 0.44f, c + (n - e) * 0.44f, Color.Lerp(KasaneCoinRim, KasaneDusk, 0.2f));
            KasaneQuad(rib, c - e * 0.34f, c + e * 0.34f, c + (e + n) * 0.34f, c + (n - e) * 0.34f, KasaneInk);
            Color mark = Color.Lerp(KasaneGoldShade, KasaneDusk, 0.2f);
            KasaneQuad(rib, c + n * 0.50f - e * 0.17f, c + n * 0.50f + e * 0.17f, c + n * 0.57f + e * 0.17f, c + n * 0.57f - e * 0.17f, mark);
            KasaneQuad(rib, c + n * 0.57f - e * 0.035f, c + n * 0.57f + e * 0.035f, c + n * 0.72f + e * 0.035f, c + n * 0.72f - e * 0.035f, mark);
            KasaneBar(rib, c - e, c + e, 0.03f, KasaneInk);
            KasaneBar(rib, c - e * 0.97f, c + e * 0.97f, 0.014f, KasaneWeightCore);
        }

        /// <summary>The sickle has gone through to the deck, Through Kage: the crater, beside the red seal that lies there since the blow (<see cref="KasanePaid"/>). Past him: a flat mark, his seal small in dull gold.</summary>
        void KasaneSettledFor(Fighter f)
        {
            Vector2 tip = KasaneAnchors.Sickle(f, out _, out var point) ? point : KasaneAnchors.SickleFist(f);
            var p = new Vector2(tip.x, KasaneAnchors.Ground(f));
            bool landed = KasaneHasLanded(f);
            KasaneGround(f, p, 1.3f);
            if (!landed) { KasanePrint(p, 0.42f, KasaneCoinRim, KasaneGoldShade); return; }
            KasaneScraps(p + Vector2.up * 0.4f, 8, 4f, 5f, 0.5f);
            GameFeel.Kick(Vector2.down, 0.16f);
        }
    }
}
