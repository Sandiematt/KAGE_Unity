using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;
using A = Kage.RemAbilities;
using C = Kage.RemCues;

namespace Kage
{
    /// <summary>
    /// His last phase (docs/act4-design.md): ink that does not fall to the deck any more but hangs round him, a mask of violet light over the face the pictures give him, the crescent that runs along the deck,
    /// the deck torn open, and the push.
    /// </summary>
    public partial class Vfx
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterRemHollow()
        {
            RmOn(C.WispsBreak, "phase3_wisps", (v, f, _, _) => v.RemWispsBreak(f));
            RmOn(C.MaskCloses, "phase3_mask", (v, f, _, _) => { Vector2 p = RmFace(f); v.RemRound(p, .85f, .16f, .034f, .24f, RmLight); v.RemSpark(p, .50f, 14f, RmPale, 0f); });
            RmOn(C.HollowRoars, "phase3_roar", (v, f, _, _) => v.RemRoar(f));
            RmOn(C.HollowHangs, "phase3_hang", (v, f, _, _) => v.RemDeckRing(f, f.Pos.x, 1.7f, .5f));
            RmOn(C.RiftLeaves, "rift_leaves", (v, f, _, _) => { float x = f.Pos.x + f.facing * 1.2f; v.RemDeckRing(f, x, 1.1f, .3f); v.RemDeckBurst(f, x, .5f, .45f, RmLight); });
            RmOn(C.RiftRuns, "rift_runs", (v, f, at, a) => v.RemRiftRuns(f, a.follow, a.dir.x));
            RmOn(C.RiftMeets, "rift_hit", (v, f, at, a) => { v.RemSpark(at, .6f, 11f, RmPale, 30f); v.RemFlecks(at, Vector2.up, 9, .2f, 83, .08f, 1.3f, RmLight); });
            RmOn(C.RiftSpent, null, (v, f, at, a) => v.RemDeckBurst(f, at.x, .35f, .40f, RmMid));
            RmOn(C.PredationFalls, "predation_falls", (v, f, _, _) => { v.RemDeckRing(f, f.Pos.x, 1.8f, .5f); v.RemBloom(f, Hips(f), 1.4f, 11, 57, .40f); GameFeel.Shake(.3f); });
            RmOn(C.CrushLeaps, "crush_leaps", (v, f, _, _) => { v.RemDeckRing(f, f.Pos.x, 1.2f, .34f); v.RemFallMark(f, 36f, .9f, 1.1f); });
            RmOn(C.CrushLands, "crush_lands", (v, f, _, _) =>
            {
                float x = f.Pos.x + f.facing * .9f;
                v.RemDeckBurst(f, x, 1.2f, 1.45f, RmClaw);
                v.RemDeckRing(f, x, 2.3f, .5f);
                v.RemFlecks(new Vector2(x, Floor(f) + .2f), Vector2.right, 16, .8f, 29, .11f, 1.6f, RmLight);
                GameFeel.Shake(.42f);
            });
            RmOn(C.RiftFloor, "rift_floor", (v, f, at, a) => v.RemRiftFloor(f, a.follow != null ? a.follow.GetComponent<Hazard>() : null));
            RmOn(C.RiftBurns, "rift_burns", (v, f, at, _) => v.RemDeckBurst(f, at.x, .35f, .8f, RmClaw));
            RmOn(C.VoidPush, "void_push", (v, f, _, _) => v.RemPushes(f, true));
            RmOn(C.ShellCloses, "shell", (v, f, _, _) => v.RemRound(Chest(f), 1.35f, .80f, .026f, .30f, RmLight));
        }

        /// <summary>The middle of his face.</summary>
        static Vector2 RmFace(Fighter f) => Eyes(f) + new Vector2(0f, -.05f);

        // =====================================================================================  the change
        /// <summary>The three break, each where it was, and what was in them goes up in ink.</summary>
        internal void RemWispsBreak(Fighter f)
        {
            Vector2 c = new(f.Pos.x, Mathf.Lerp(Hips(f).y, Chest(f).y, .55f));
            for (int i = 0; i < 3; i++)
            {
                Vector2 p = c + new Vector2(.86f * Mathf.Cos(i * 2.1f + .4f), .22f * (i - 1));
                RemSpark(p, .62f, 14f, RmPale, 25f * i);
                RemRound(p, .06f, .60f, .030f, .28f, RmLight);
                RemFlecks(p, KMath.Dir(40f * i), 9, .1f, 91 + i * 13, .09f, 1.5f, RmMid, .56f);
            }
            GameFeel.Shake(.18f);
        }

        /// <summary>The roar: three rings in the air, blades of ink to every side and cracks in the deck.</summary>
        internal void RemRoar(Fighter f)
        {
            Vector2 c = Chest(f);
            RemBloom(f, c, 2.7f, 19, 41, .62f);
            RemDeckRing(f, f.Pos.x, 4.4f, .9f);
            RemCracks(f, f.Pos.x, 2.4f, 1.4f);
            Dyn("RemRoar", MeshKit.Alpha, Order + 48, .55f, false, (r, u) =>
            {
                for (int i = 0; i < 3; i++)
                {
                    float t = Mathf.Clamp01(u * 1.5f - .22f * i);
                    if (t <= 0f || t >= 1f) continue;
                    // not round: a shout has corners
                    float rad = Mathf.Lerp(.3f, 2.9f - .4f * i, TkQuick(t)), w = .075f * (1f - t);
                    for (int pass = 0; pass < 2; pass++)
                    {
                        r.Break();
                        for (int k = 0; k <= 36; k++)
                        {
                            Vector2 d = KMath.Dir(k * 10f);
                            float at = rad * (1f + .085f * (k % 2 == 0 ? 1f : -1f) * TkDie(k % 36 + i * 50)), half = w + (pass == 0 ? .016f : 0f);
                            Color col = pass == 0 ? RmInk : i == 0 ? RmPale : RmLight;
                            r.Add(c + d * (at + half), c + d * Mathf.Max(0f, at - half), col, col);
                        }
                        r.Break();
                    }
                }
            });
            RemFlecks(c, Vector2.right, 20, .8f, 17, .12f, 2.4f, RmLight, .6f);
            GameFeel.Shake(.5f);
        }

        // =====================================================================================  what hangs round him, and the mask
        sealed partial class RemPresence
        {
            float _haze, _mask, _shell;
            /// <summary>Frames of the change on which the mask begins to close, and on which the ink has begun to hang.</summary>
            const float MaskFrom = 36f, MaskTakes = 14f, HangsFrom = 58f;

            /// <summary>He is in his last phase and as far in the change as <paramref name="frame"/>.</summary>
            bool Hollowed(float frame)
            {
                if (RemLook.Phase(_f) != A.Singularity) return false;
                float t = At(A.HollowEntry);
                return t < 0f || t >= frame;
            }

            /// <summary>
            /// Violet ink that hangs in the air round him: long drops that rise from the deck behind his back, sway and thin out, a ring on the deck that he does not touch, and the plates of the Corruption
            /// Shell when nobody has hurt him for some time.
            /// </summary>
            void Haze(bool there)
            {
                _haze = Mathf.MoveTowards(_haze, there && Hollowed(HangsFrom) ? RemAbilities.InMaskFalls(_f) ? .45f : 1f : 0f, _dt * (there ? 1.8f : 6f));
                bool shell = there && RemSingularity.Peek(_f) is { ShellShut: true };
                _shell = Mathf.MoveTowards(_shell, shell ? 1f : 0f, _dt * (shell ? 2.5f : 8f));
                if (_haze <= .02f) return;
                Vector2 hips = Hips(_f);
                float floor = Floor(_f), face = _f.facing;
                Cloak(hips, floor, face);
                for (int i = 0; i < 12; i++)
                {
                    // each on its own clock, so that there is never a beat in it
                    float whole = 1.7f + .8f * TkDie(i * 7), t = Mathf.Repeat(_time / whole + TkDie(i * 3 + 1), 1f);
                    int turn = Mathf.FloorToInt(_time / whole + TkDie(i * 3 + 1)) * 13 + i * 29;
                    float side = TkDie(turn) * 2f - 1f, x = hips.x - face * .12f + side * (.80f + .28f * t), y = floor + .10f + (1.2f + 1.0f * TkDie(turn + 1)) * t;
                    float grown = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)) * _haze, len = (.46f + .42f * TkDie(turn + 2)) * grown, w = (.024f + .022f * TkDie(turn + 3)) * grown, sway = _time * 2.6f + i * 1.7f;
                    Vector2 foot = new(x + .06f * Mathf.Sin(_time * 2.1f + i), y), way = new Vector2(-side * .22f - face * .16f, 1f).normalized;
                    RmStrand(_behind, foot, way, len, .20f, sway, w + .012f * grown, RmInk);
                    RmStrand(_behind, foot, way, len * .96f, .20f, sway, w * .62f, i % 3 == 0 ? RmLight : RmMid);
                }
                // a drop or two that has let go
                for (int i = 0; i < 4; i++)
                {
                    float t = Mathf.Repeat(_time * (.42f + .11f * i) + .27f * i, 1f);
                    int turn = Mathf.FloorToInt(_time * (.42f + .11f * i) + .27f * i) * 17 + i * 5;
                    Vector2 p = new(hips.x + (TkDie(turn) * 2f - 1f) * 1.05f, floor + .25f + 1.9f * t);
                    float s = .045f * Mathf.Sin(Mathf.PI * t) * _haze;
                    Brush.Drop(_behind, p, Vector2.down, s + .014f * _haze * Mathf.Sin(Mathf.PI * t), RmInk);
                    Brush.Drop(_behind, p, Vector2.down, s, i % 2 == 0 ? RmLight : RmMid);
                }
                Vector2 deck = new(hips.x, floor + .015f);
                float pulse = .5f + .5f * Mathf.Sin(_time * 2.4f);
                RmHoop(_behind, deck, .56f + .05f * pulse, .014f * _haze, RmLight, .16f);
                TkHoop(_behind, deck, .82f - .05f * pulse, .008f * _haze, RmMid, .16f);
                if (_shell <= .02f) return;
                // six plates that turn round him slowly, and draw in
                Vector2 c = Vector2.Lerp(hips, Chest(_f), .5f);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60f + _time * 24f, rad = Mathf.Lerp(1.45f, 1.06f, _shell);
                    TkHoop(_behind, c, rad, .050f * _shell, RmInk, 1f, a, a + 44f);
                    TkHoop(_behind, c, rad, .034f * _shell, i % 2 == 0 ? RmLight : RmMid, 1f, a + 2f, a + 42f);
                    TkHoop(_behind, c, rad + .016f, .009f * _shell, RmPale, 1f, a + 5f, a + 39f);
                }
            }

            /// <summary>What his sash and the hem of his coat have become: seven long strands of ink that wind up from his back and away from Kage, and never lie still.</summary>
            void Cloak(Vector2 hips, float floor, float face)
            {
                for (int i = 0; i < 7; i++)
                {
                    float k = i / 6f, sway = _time * (2.1f + .17f * (i % 3)) + i * 1.9f, length = (1.45f - .75f * k + .12f * Mathf.Sin(_time * 1.7f + i)) * _haze, wide = (.078f - .028f * k) * _haze;
                    Vector2 root = new(hips.x - face * (.04f + .05f * i), Mathf.Lerp(hips.y + .40f, floor + .16f, k)), way = KMath.Dir(Mathf.Lerp(70f, 20f, k) + 5f * Mathf.Sin(_time * 1.1f + i));
                    way.x *= -face;
                    RmStrand(_behind, root - way * .04f, way, length + .05f, .17f, sway, wide + .017f * _haze, RmInk);
                    RmStrand(_behind, root, way, length, .17f, sway, wide * .66f, RmMid);
                    RmStrand(_behind, root, way, length, .17f, sway, wide * .22f, i % 2 == 0 ? RmPale : RmLight, .06f, .74f);
                }
            }

            /// <summary>
            /// The mask of violet light: two plates, one from his brow down to the cheek with a horn that goes back from it, one along his jaw, and between them the slit his white eye looks through. It comes
            /// together from five sides in the change and stays until Kage has broken it (<see cref="RemSingularity.MaskBroken"/>). Every now and then a slice of it is out of place.
            /// </summary>
            void Mask(bool there)
            {
                if (_f.Vanished) return;                // it is on his face again on the frame he is
                bool on = there && Hollowed(MaskFrom) && RemSingularity.Peek(_f) is not { MaskBroken: true };
                _mask = Mathf.MoveTowards(_mask, on ? 1f : 0f, _dt * (on ? 60f / MaskTakes : 30f));
                if (_mask <= .01f) return;
                Vector2 eye = Eyes(_f), up = Vector2.up;
                // the lean of his head, where the drawing says it
                if (_f.Sprites?.Head is { } head && (head.crown - head.skull).sqrMagnitude > 1e-4f) up = (head.crown - head.skull).normalized;
                float face = _f.Sprites != null ? _f.Sprites.Facing : _f.facing;
                Vector2 ahead = new(up.y * face, -up.x * face);
                int beat = (int)(_time * 11f);
                float slip = TkDie(beat * 7) > .88f ? .035f * (TkDie(beat * 7 + 1) - .5f) * 2f : 0f, apart = 1f - TkQuick(_mask), glow = .5f + .5f * Mathf.Sin(_time * 3.1f);
                Vector2 P(float x, float y, int piece)
                {
                    // each piece from its own side
                    Vector2 off = KMath.Dir(70f + piece * 140f) * (.55f * apart);
                    return eye + ahead * (x + (piece == 1 ? slip : 0f)) + up * y + off;
                }
                var r = _front;
                // the brow: a wedge that comes down over his nose and goes up to the temple, so the slit under it is an angry one
                Vector2 a = P(.092f, .004f, 0), b = P(.052f, .104f, 0), c = P(-.100f, .140f, 0), d = P(-.140f, .060f, 0);
                // the jaw: under the eye, to a point before his chin, and back to the ear
                Vector2 e = P(.088f, -.040f, 1), g = P(.040f, -.205f, 1), h = P(-.050f, -.140f, 1), k = P(-.134f, .020f, 1);
                Outline(r, a, b, c, d);
                Outline(r, e, g, h, k);
                // two horns, the near one longer, that go back from his brow
                for (int i = 1; i >= 0; i--)
                {
                    Vector2 root = P(.018f - .058f * i, .104f + .018f * i, 2), tip = P(-.10f - .13f * i, .285f + .055f * i + .012f * glow, 2);
                    Brush.Splinter(r, root - up * .02f, tip, .050f * face, .046f, .20f, RmInk);
                    Brush.Splinter(r, root, Vector2.Lerp(root, tip, .93f), .050f * face, .028f, .20f, i == 0 ? RmPale : RmLight);
                }
                RmPlate(r, RmMid, a, b, c, d);
                RmPlate(r, RmMid, e, g, h, k);
                // the light lies on its front edges, broken off slanting
                r.AddTriangle(a, b, Vector2.Lerp(d, c, .45f), RmLight, RmLight, RmLight);
                r.AddTriangle(e, g, Vector2.Lerp(e, k, .44f), RmLight, RmLight, RmLight);
                Brush.Splinter(r, a, b, 0f, .012f, .5f, RmPale);
                Brush.Splinter(r, e, g, 0f, .012f, .5f, RmPale);
                // a mouth with two teeth in it
                Vector2 m = P(.072f, -.112f, 1), n = P(-.072f, -.070f, 1);
                Brush.Splinter(r, m, n, .012f * face, .018f, .30f, RmInk);
                for (int i = 0; i < 2; i++)
                {
                    Vector2 at = Vector2.Lerp(m, n, .16f + .28f * i);
                    r.AddTriangle(at + ahead * .013f, at - ahead * .013f, at - up * (.040f - .010f * i), RmPale, RmPale, RmPale);
                }
                // the slit, and the eye in it, longer than the one he was drawn with
                Brush.Splinter(r, P(.104f, -.022f, 1), P(-.140f, .044f, 0), 0f, .021f, .35f, RmInk);
                Brush.Splinter(r, P(.082f, -.014f, 1), P(-.070f - .05f * glow, .026f, 0), 0f, .012f, .35f, RmPale);
            }

            static void Outline(Ribbon r, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
            {
                Vector2 m = (a + b + c + d) * .25f;
                const float g = .016f;
                RmPlate(r, RmInk, a + (a - m).normalized * g, b + (b - m).normalized * g, c + (c - m).normalized * g, d + (d - m).normalized * g);
            }
        }

        // =====================================================================================  his blows
        /// <summary>
        /// The crescent along the deck: a blade of lavender-white that stands on its point and leans the way it goes, with ink behind it, and a furrow in the deck that closes after it. It is low and can be
        /// guarded, parried or jumped.
        /// </summary>
        internal void RemRiftRuns(Fighter f, Transform rides, float way)
        {
            if (rides == null) return;
            way = way < 0f ? -1f : 1f;
            float floor = Floor(f), from = rides.position.x;
            Track("RemRiftRuns", MeshKit.Alpha, Order + 33, 6f, (r, u) =>
            {
                if (rides == null) return false;
                float t = u * 6f, x = rides.position.x, came = TkQuick(t * 7f), high = .86f * came;
                int beat = (int)(t * 20f);
                // three crescents, one behind the other, each lower
                for (int i = 2; i >= 0; i--)
                {
                    float back = .30f * i * came, h = high * (1f - .26f * i);
                    for (int pass = 0; pass < 3; pass++)
                    {
                        float fat = (.215f - .05f * i) * (pass == 0 ? 1.28f : pass == 1 ? 1f : .36f);
                        if (pass == 2 && i == 2) continue;
                        r.Break();
                        for (int k = 0; k <= 14; k++)
                        {
                            float s = k / 14f, bend = 4f * s * (1f - s), w = fat * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(s, .015f, .985f)), .8f);
                            // its belly goes ahead, its two points stay back
                            float cx = x + way * (.16f * bend - back - .20f * s * s), y = floor + .01f + h * s + (pass == 0 ? (s - .5f) * .04f : 0f);
                            float front = w * .30f, rear = w * .70f;
                            if (pass == 2) { front = w * .5f + fat * .18f; rear = -fat * .02f; }
                            Color c = pass == 0 ? RmInk : pass == 1 ? (i == 0 ? RmLight : RmMid) : RmPale;
                            r.Add(new Vector2(cx + way * front, y), new Vector2(cx - way * rear, y), c, c);
                        }
                        r.Break();
                    }
                }
                // what it throws up, and the furrow
                for (int i = 0; i < 5; i++)
                {
                    float k = TkDie(beat * 3 + i * 7), sx = x - way * (.15f + .20f * i + .1f * k), h = (.34f - .045f * i) * (.5f + .8f * k) * came;
                    RmTalon(r, new Vector2(sx, floor), new Vector2(sx - way * h * .8f, floor + h + .03f), .040f, 0f, beat + i, .3f, RmInk);
                    RmTalon(r, new Vector2(sx, floor), new Vector2(sx - way * h * .8f, floor + h), .022f, 0f, beat + i, .3f, i % 2 == 0 ? RmPale : RmLight);
                }
                float end = way > 0f ? Mathf.Max(from, x - 1.9f) : Mathf.Min(from, x + 1.9f);
                Brush.Splinter(r, new Vector2(end, floor + .015f), new Vector2(x + way * .12f, floor + .015f), 0f, .034f, .85f, RmInk);
                Brush.Splinter(r, new Vector2(end, floor + .015f), new Vector2(x + way * .10f, floor + .015f), 0f, .014f, .85f, RmPale);
                return true;
            });
        }

        /// <summary>Where he will come down, on the deck before him: a magenta ring that closes until <paramref name="until"/>. It goes with him.</summary>
        internal void RemFallMark(Fighter f, float until, float ahead, float half, bool hard = true)
        {
            var m = f.move;
            float start = f.MoveTime;
            Color c = hard ? RmClaw : RmPale;
            Track("RemFallMark", MeshKit.Alpha, UnderThem(f, 7), 2f, (r, _) =>
            {
                if (!Playing(f, m) || f.MoveTime >= until) return false;
                float u = Mathf.Clamp01((f.MoveTime - start) / Mathf.Max(1f, until - start));
                Vector2 at = new(f.Pos.x + f.facing * ahead, Floor(f) + .02f);
                RmHoop(r, at, half, .018f + .012f * u, c, .15f);
                RmHoop(r, at, Mathf.Lerp(half * 2.3f, half, u), .014f, c, .15f);
                return true;
            });
        }

        /// <summary>
        /// The rift: the deck torn open as wide as it burns, black in the middle, with the magenta of the claw along its edges for as long as it hurts, and flames of ink and violet that stand out of it. In its
        /// last half second it draws shut from both ends, and then it is harmless and gone.
        /// </summary>
        internal void RemRiftFloor(Fighter f, Hazard h)
        {
            if (h == null) return;
            float half = h.Def.size.x * .5f;
            int seed = Mathf.RoundToInt(h.Centre.x * 31f), whole = Mathf.Max(1, h.Def.strikeFrames);
            Track("RemRiftDeck", MeshKit.Alpha, UnderThem(f, 6), 8f, (r, v) =>
            {
                if (h == null || !h.Alive) return false;
                float came = TkQuick(h.Age / 7f), left = Mathf.Clamp01((whole - h.Age) / 26f), open = came * left;
                Vector2 c = new(h.Centre.x, h.transform.position.y + .01f);
                // the mouth: a torn leaf lying on the deck
                for (int pass = 0; pass < 4; pass++)
                {
                    float grow = pass == 0 ? .038f : pass == 1 ? .018f : pass == 2 ? 0f : -.030f, wide = half * (pass == 3 ? .86f : 1f) * Mathf.Lerp(.25f, 1f, open);
                    Color col = pass == 0 ? RmInk : pass == 1 ? RmClaw : pass == 2 ? RmClawInk : RmInk;
                    r.Break();
                    for (int k = 0; k <= 26; k++)
                    {
                        float s = k / 13f - 1f, deep = Mathf.Sqrt(Mathf.Max(0f, 1f - s * s)), up = (.085f * deep * (.7f + .6f * TkDie(seed + k)) + grow) * Mathf.Min(1f, open * 1.3f), low = (.115f * deep * (.7f + .6f * TkDie(seed + k + 40)) + grow) * Mathf.Min(1f, open * 1.3f);
                        r.Add(c + new Vector2(s * wide, Mathf.Max(.002f, up)), c + new Vector2(s * wide, -Mathf.Max(.002f, low)), col, col);
                    }
                    r.Break();
                }
                // veins that run on from it into the deck
                for (int i = 0; i < 8; i++)
                {
                    float side = i % 2 == 0 ? 1f : -1f;
                    Vector2 a = c + new Vector2(side * half * (.55f + .4f * TkDie(seed + i * 9)) * open, (TkDie(seed + i) - .5f) * .12f), b = a + new Vector2(side * (.25f + .35f * TkDie(seed + i * 3)), (TkDie(seed + i * 5) - .5f) * .16f) * open;
                    RmVein(r, a, b, seed + i * 7, .03f, .018f * open, RmInk, 6);
                    RmVein(r, a, b, seed + i * 7, .03f, .008f * open, RmLight, 6);
                }
                return true;
            });
            Track("RemRiftFlames", MeshKit.Alpha, Order + 28, 8f, (r, v) =>
            {
                if (h == null || !h.Alive) return false;
                float t = v * 8f, open = TkQuick(h.Age / 9f) * Mathf.Clamp01((whole - h.Age) / 26f);
                Vector2 c = new(h.Centre.x, h.transform.position.y - .02f);
                for (int i = 0; i < 11; i++)
                {
                    float s = (i - 5f) / 5f, flick = .5f + .5f * Mathf.Sin(t * (7f + 3f * TkDie(seed + i)) + i * 1.9f), high = (.50f - .26f * Mathf.Abs(s)) * (.45f + .75f * flick) * open, w = (.060f + .035f * TkDie(seed + i * 3)) * Mathf.Sqrt(open);
                    if (high < .05f) continue;
                    Vector2 a = c + new Vector2(s * half * .88f * open, 0f), b = a + new Vector2(.09f * Mathf.Sin(t * 4f + i), high);
                    float bow = .05f * Mathf.Sin(t * 5f + i * 2.3f);
                    Brush.Splinter(r, a, b + Vector2.up * .035f, bow, w + .016f, .25f, RmInk);
                    Brush.Splinter(r, a, b, bow, w, .25f, i % 3 == 0 ? RmClaw : RmMid);
                    Brush.Splinter(r, a, Vector2.Lerp(a, b, .62f), bow * .6f, w * .46f, .25f, i % 3 == 0 ? RmPale : RmLight);
                }
                return true;
            });
        }

        /// <summary>He makes room. In the second phase a burst of broken lines off his palm; in the last everything draws in to his knee and goes out again in two bent walls.</summary>
        internal void RemPushes(Fighter f, bool hollow)
        {
            Now(f);
            float face = f.facing;
            Vector2 at = f.Pos + new Vector2(face * .75f, hollow ? 1.10f : 1.25f);
            int seed = Mathf.RoundToInt(at.x * 59f);
            Dyn("RemPushes", MeshKit.Alpha, Order + 38, .32f, false, (r, u) =>
            {
                float mid = face > 0f ? 0f : 180f;
                for (int i = 0; i < (hollow ? 3 : 2); i++)
                {
                    float t = Mathf.Clamp01(u * 1.35f - .18f * i);
                    if (t <= 0f) continue;
                    Vector2 c = at + new Vector2(face * ((hollow ? 1.5f : 1.15f) * TkQuick(t) - .60f), 0f);
                    float rad = (hollow ? .84f : .62f) - .13f * i, w = ((hollow ? .085f : .065f) - .02f * i) * (1f - t);
                    RmHoop(r, c, rad, w, i == 0 ? RmPale : i == 1 ? RmLight : RmMid, 1f, mid - 64f, mid + 64f);
                }
                // flat dashes that are thrown ahead of them
                int beat = (int)(u * 10f);
                for (int i = 0; i < 9; i++)
                {
                    float k = TkDie(seed + i * 5 + beat), y = at.y + (i - 4f) * .17f, x = at.x + face * (.1f + 1.9f * TkQuick(u * 1.4f) * (.5f + .6f * TkDie(seed + i))), len = (.14f + .30f * k) * (1f - u);
                    TkBar(r, new Vector2(x - len, y), new Vector2(x + len, y), .026f * (1f - u), RmInk);
                    TkBar(r, new Vector2(x - len * .9f, y), new Vector2(x + len * .9f, y), .013f * (1f - u), i % 3 == 0 ? RmPale : RmLight);
                }
            });
            if (hollow) RemDeckRing(f, f.Pos.x + face * .4f, 2.0f, .4f);
            GameFeel.Shake(hollow ? .22f : .14f);
        }
    }
}
