using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari's Crimson Blossom fan kit (docs/akari-fans-combat.md, the VFX brief): procedural, on the effekseer-vfx craft rules. Every family has its
    /// time structure (a tell or gather, a contact flash, a body that changes shape, a secondary of petals or mist, a fade), its three values (a hot
    /// pink-white core, the phase's saturated body, a dark wine rim or residue), and differs from its neighbours in shape, motion and rhythm:
    /// <list type="bullet">
    /// <item>fan cuts: crescents that race open and erode toward the rim (arc, fast-out);</item>
    /// <item>darts and seals: small bright shapes in flight with a tail (point, linear);</item>
    /// <item>the lotus: petal glyphs that close and open (radial, slow-in);</item>
    /// <item>storms and the tornado: columns of spiralling petals (vertical, looping);</item>
    /// <item>mist and traps: low jade-green poison (ground, drifting);</item>
    /// <item>blinks and copies: thin silhouette smears and petal imprints (vertical slit, instant).</item>
    /// </list>
    /// Phase-specific Effekseer cuts accent heavy strikes and the marked lanes of Folding Sky.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>Poison only (the spec: a restrained jade-green centre inside a dark pink rim; ordinary cuts stay magenta).</summary>
        public static readonly Color AkariPoison = KMath.Hex("#46D69B");
        public static readonly Color AkariPoisonDeep = KMath.Hex("#0D3B2B");
        /// <summary>Safe ground in the Requiem (pale ivory, never pink).</summary>
        public static readonly Color AkariIvory = KMath.Hex("#FFF4E2");
        /// <summary>The red-pink of a tell that cannot be guarded (the lotus seal, the low sweep).</summary>
        public static readonly Color AkariUnguardable = KMath.Hex("#FF2D55");

        struct APal { public Color main, hi, dark, eye; public int phase; }

        static APal AkariPal(in CueArgs a)
        {
            int p = a.owner != null ? Mathf.Clamp(AkariFight.PhaseOf(a.owner), 0, 3) : 0;
            var pal = new APal { phase = p, main = AkariFight.PhaseBase[p], hi = AkariFight.PhaseHigh[p], dark = AkariFight.PhaseDark[p], eye = AkariFight.PhaseEye[p] };
            if (a.tint is Color t) pal.main = t;
            return pal;
        }

        static float AFace(in CueArgs a) => a.dir.x < 0f ? -1f : 1f;
        static float AScale(in CueArgs a) => a.scale > 0f ? a.scale : 1f;
        static float ABody(Fighter f) => f != null && f.Character != null ? Mathf.Max(0.6f, f.Character.bodyScale) / 1.4f : 1f;

        /// <summary>Her chest (the centre a fan's crescent turns about); else a point under the hand.</summary>
        static Vector2 AChest(in CueArgs a, Vector2 hand) => a.owner != null ? a.owner.Pos + Vector2.up * (1.3f * ABody(a.owner)) : hand + Vector2.down * 0.2f;

        /// <summary>
        /// A timed ribbon effect that rides <paramref name="follow"/> and ends the frame it is destroyed (a projectile spent, a hazard over), so
        /// nothing hangs in the air after the thing it draws is gone.
        /// </summary>
        DynFx AkariRide(string name, Material mat, int order, float life, Transform follow, Vector2 at, System.Action<Ribbon, float, Vector2> build,
            System.Action<Vector2> gone = null)
        {
            bool had = follow != null;
            Vector2 last = had ? (Vector2)follow.position : at;
            DynFx fx = null;
            fx = Dyn(name, mat, order, Mathf.Max(0.05f, life), false, (rib, u) =>
            {
                if (had && follow == null)
                {
                    if (fx != null && fx.t < fx.life) { fx.t = fx.life; gone?.Invoke(last); }
                    return;
                }
                if (had) last = follow.position;
                build(rib, u, last);
            });
            return fx;
        }

        // =========================================================================================
        //  shared shapes
        // =========================================================================================
        /// <summary>
        /// A crescent strip about <paramref name="c"/>: its head races from <paramref name="a0"/> to a0 + <paramref name="sweep"/> (degrees, as she
        /// faces), its tail follows; thick in the middle, sharp at both ends; the inner edge closes toward the rim as it ages.
        /// </summary>
        static void ArcStrip(Ribbon rib, float u, Vector2 c, float face, float a0, float sweep, float r, float w, Color col, bool hotRim)
        {
            float head = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / 0.32f));
            float tail = KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.12f) / 0.88f));
            if (head - tail < 0.004f) return;
            const int seg = 22;
            float erode = KMath.Apply(Ease.InQuad, u);
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                float s = Mathf.Lerp(tail, head, i / (float)seg);
                float prof = Mathf.Sin(Mathf.Clamp01((s - tail) / (head - tail)) * Mathf.PI);
                float ang = (a0 + sweep * s) * Mathf.Deg2Rad;
                Vector2 d = new(Mathf.Cos(ang) * face, Mathf.Sin(ang));
                float ww = w * prof * (1f - 0.65f * erode);
                Color cc = col.WithA(col.a * (1f - 0.55f * u));
                Vector2 outer = c + d * (r + ww * (hotRim ? 0.15f : 0.5f));
                Vector2 inner = c + d * Mathf.Max(0f, r - ww * (hotRim ? 0.85f : 0.5f));
                rib.Add(outer, inner, cc, cc.WithA(0f));
            }
        }

        /// <summary>A fan crescent in three values: a wine backing, the phase's body (additive) and a hot rim that goes first.</summary>
        void AkariArc(Vector2 c, float face, float a0, float a1, float r, float w, float life, APal pal, bool heavy)
        {
            float sweep = a1 - a0;
            Dyn("AkariArcBack", MeshKit.Alpha, Order + 16, life * 1.15f, false, (rib, u) => ArcStrip(rib, u, c, face, a0, sweep, r, w * 1.6f, pal.dark.WithA(0.55f), false));
            Dyn("AkariArcBody", AddHDR(heavy ? 2.2f : 1.8f), Order + 22, life, false, (rib, u) => ArcStrip(rib, u, c, face, a0, sweep, r, w, pal.main.WithA(0.95f), false));
            Dyn("AkariArcRim", AddHDR(3f), Order + 24, life * 0.7f, false, (rib, u) => ArcStrip(rib, u, c, face, a0, sweep, r * 1.01f, w * 0.38f, pal.hi, true));
        }

        /// <summary>Petals shed along an arc's path (the secondary), thrown outward and slowed by the air.</summary>
        void ArcPetals(Vector2 c, float face, float a0, float a1, float r, int n, float speed)
        {
            for (int i = 0; i < n; i++)
            {
                float ang = Mathf.Lerp(a0, a1, (i + Random.value) / n) * Mathf.Deg2Rad;
                Vector2 d = new(Mathf.Cos(ang) * face, Mathf.Sin(ang));
                Petal(c + d * r, d * (speed * Random.Range(0.5f, 1f)) + Vector2.up * 0.3f);
            }
        }

        /// <summary>
        /// A lotus glyph: <paramref name="n"/> lens petals round <paramref name="c"/>, each from the centre out to <paramref name="R"/>·open, bright at
        /// the rim and dark at the heart; <paramref name="sy"/> squashes it onto the floor.
        /// </summary>
        static void LotusGlyph(Ribbon rib, Vector2 c, float R, float rotDeg, int n, float open, float sy, Color rim, Color heart, float width = 0.32f)
        {
            if (open <= 0.01f || R <= 0f) return;
            for (int k = 0; k < n; k++)
            {
                float a = (rotDeg + k * 360f / n) * Mathf.Deg2Rad;
                Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a) * sy);
                Vector2 nrm = new(-Mathf.Sin(a), Mathf.Cos(a) * sy);
                const int seg = 7;
                for (int half = 0; half < 2; half++)
                {
                    rib.Break();
                    for (int i = 0; i <= seg; i++)
                    {
                        float s = i / (float)seg;
                        float len = R * open;
                        float hw = Mathf.Sin(s * Mathf.PI) * width * len * (0.6f + 0.4f * s);
                        Vector2 p = c + d * (len * s);
                        Color e = Color.Lerp(heart, rim, s);
                        if (half == 0) rib.Add(p + nrm * hw, p, e, heart.WithA(heart.a * 0.4f));
                        else rib.Add(p, p - nrm * hw, heart.WithA(heart.a * 0.4f), e);
                    }
                }
            }
        }

        /// <summary>A flat ellipse band on the floor.</summary>
        static void FloorBand(Ribbon rib, Vector2 c, float rx, float ry, float w, Color outer, Color inner, float a0 = 0f, float a1 = 360f)
        {
            const int seg = 36;
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)seg) * Mathf.Deg2Rad;
                Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a));
                rib.Add(c + new Vector2(d.x * (rx + w * 0.5f), d.y * (ry + w * 0.25f)), c + new Vector2(d.x * Mathf.Max(0f, rx - w * 0.5f), d.y * Mathf.Max(0f, ry - w * 0.25f)), outer, inner);
            }
        }

        /// <summary>A small 4-point glint (a gem's tell, an exit's eye glint).</summary>
        void AkariGlintAt(Vector2 p, float size, Color core, Color main, float life) => Star(p, size, core, main, life, 4, false, Order + 62, 0.7f);

        // =========================================================================================
        //  fan normals and the style's cuts (at the far hand; dir = facing)
        // =========================================================================================
        /// <summary>The gem tell: the fan's jewel catches the light, a thin ring gathering in (anticipation).</summary>
        public void AkariGem(Vector2 hand, in CueArgs a, bool near)
        {
            var pal = AkariPal(a);
            Vector2 p = near ? hand - new Vector2(AFace(a) * 0.22f, 0.04f) : hand;
            AkariGlintAt(p, 0.34f * AScale(a), pal.hi, pal.main, 0.2f);
            Ring(p, 0.34f, 0.06f, 0.03f, pal.main.WithA(0.85f), 0.2f, false, 1f, 2.2f);
        }

        public enum ArcKind { Light, Rise, Cross, Fall, Heavy, Wind, Down, Low, High, Sweep, Ground, CloneCut }

        /// <summary>
        /// One crescent family, by the shape of the blow. On her posed rig in a move, each fan the window strikes with draws its own ink crescent
        /// along its painted rim (<see cref="AkariRimCut"/>: the correct hand, its real sweep), plus the family's extra (wind needles, a floor streak,
        /// dust); without one (a copy's cut, a cue played outside a move) the crescent turns about her chest as before.
        /// </summary>
        public void AkariCut(Vector2 hand, in CueArgs a, ArcKind kind)
        {
            var pal = AkariPal(a);
            float face = AFace(a), s = AScale(a) * (a.owner != null ? ABody(a.owner) : 1f);
            if (!WheelCombo(a.owner) && kind is ArcKind.Wind or ArcKind.Low or ArcKind.High or ArcKind.Heavy or ArcKind.Sweep)
            {
                float lift = kind == ArcKind.Low ? -.32f : kind == ArcKind.High ? .38f : 0;
                AkariCrescent(hand, new Vector2(face, lift), .76f * s, pal.phase);
            }
            if (kind != ArcKind.CloneCut && a.owner != null && AkariRimFamily(hand, a, kind)) return;
            Vector2 c = AChest(a, hand);
            float r = Mathf.Clamp(Vector2.Distance(c, hand), 0.45f * s, 1.05f * s) + 0.12f * s;
            switch (kind)
            {
                case ArcKind.Light:
                    AkariArc(c, face, 55f, -35f, r, 0.16f * s, 0.16f, pal, false);
                    ArcPetals(c, face, 40f, -30f, r, 3, 1.8f);
                    break;
                case ArcKind.Rise:
                    AkariArc(c, face, -60f, 75f, r, 0.17f * s, 0.18f, pal, false);
                    ArcPetals(c, face, -20f, 70f, r, 4, 2.2f);
                    break;
                case ArcKind.Cross:
                    AkariArc(c, face, 60f, -40f, r, 0.15f * s, 0.18f, pal, false);
                    AkariArc(c + Vector2.up * 0.08f, face, -45f, 55f, r * 0.94f, 0.15f * s, 0.2f, pal, false);
                    Star(c + new Vector2(face * r * 0.9f, 0.05f), 0.3f * s, pal.hi, pal.main, 0.12f, 4, true, Order + 60);
                    ArcPetals(c, face, -40f, 60f, r, 5, 2f);
                    break;
                case ArcKind.Fall:
                    AkariArc(c, face, 115f, -40f, r * 1.1f, 0.2f * s, 0.22f, pal, true);
                    ArcPetals(c, face, 80f, -40f, r * 1.1f, 6, 2.4f);
                    break;
                case ArcKind.Heavy:
                    AkariArc(c, face, 70f, -50f, r * 1.12f, 0.24f * s, 0.24f, pal, true);
                    OrientedRing(c + new Vector2(face * r, 0f), new Vector2(face, 0f), 0.05f, 0.5f * s, 0.06f, pal.main.WithA(0.85f), 0.24f, 0.35f, 0.2f);
                    ArcPetals(c, face, 60f, -50f, r * 1.1f, 7, 2.8f);
                    break;
                case ArcKind.Wind:
                    AkariArc(c, face, 25f, -18f, r * 1.25f, 0.13f * s, 0.2f, pal, false);
                    for (int i = 0; i < 3; i++)
                    {
                        float y = c.y + (i - 1) * 0.16f * s;
                        Needle(new Vector2(c.x + face * r * 0.9f, y), new Vector2(c.x + face * (r * 0.9f + (1.1f - 0.2f * i) * s), y - 0.02f), 0.018f * s, pal.main, pal.hi, 0.2f + 0.04f * i);
                    }
                    break;
                case ArcKind.Down:
                    AkariArc(c, face, 50f, -80f, r, 0.18f * s, 0.18f, pal, false);
                    ArcPetals(c, face, 0f, -80f, r, 4, 2f);
                    break;
                case ArcKind.Low:
                    AkariArc(c + Vector2.down * 0.5f * s, face, -10f, -120f, r * 1.25f, 0.2f * s, 0.24f, pal, true);
                    Dust(a.owner != null ? a.owner.Pos + new Vector2(face * 0.8f, 0f) : hand, 0.8f, face);
                    break;
                case ArcKind.High:
                    AkariArc(c + Vector2.up * 0.2f * s, face, -20f, 150f, r * 1.3f, 0.2f * s, 0.26f, pal, true);
                    ArcPetals(c, face, 20f, 150f, r * 1.3f, 7, 2.2f);
                    break;
                case ArcKind.Sweep:
                    AkariArc(c, face, 160f, -25f, r * 1.4f, 0.26f * s, 0.3f, pal, true);
                    AkariArc(c + Vector2.down * 0.06f, face, 150f, -15f, r * 1.25f, 0.16f * s, 0.32f, pal, false);
                    ArcPetals(c, face, 140f, -20f, r * 1.4f, 9, 2.6f);
                    break;
                case ArcKind.Ground:
                {
                    Vector2 feet = a.owner != null ? a.owner.Pos : hand + Vector2.down;
                    Needle(feet + new Vector2(-face * 0.2f, 0.12f), feet + new Vector2(face * 1.5f * s, 0.1f), 0.05f * s, AkariUnguardable, pal.hi, 0.22f);
                    Dust(feet + new Vector2(face * 0.9f, 0f), 0.9f, face);
                    for (int i = 0; i < 4; i++) Petal(feet + new Vector2(face * Random.Range(0.2f, 1.4f), 0.1f), new Vector2(face * Random.Range(0.5f, 2f), Random.Range(0.4f, 1.4f)));
                    break;
                }
                case ArcKind.CloneCut:
                    // The cue is the centre of the shade's hit box. Its fan sweeps through there.
                    AkariArc(hand - Vector2.right * (face * 0.48f), face, 74f, -58f, 0.55f, 0.17f, 0.19f,
                        new APal { main = Color.Lerp(pal.dark, pal.main, 0.54f), hi = pal.hi, dark = AkariInk.Ink }, false);
                    AkariShardBurst(hand, a.dir, 3, 2.1f, 28f, pal);
                    break;
            }
        }

        /// <summary>
        /// The rim-following family: each fan of the window that opens now draws its crescent along its painted rim, thick and petal-count by the
        /// blow's weight, and the family's extra goes on top. False when no fan can be followed (the caller draws the chest crescent).
        /// </summary>
        bool AkariRimFamily(Vector2 hand, in CueArgs a, ArcKind kind)
        {
            var f = a.owner;
            var w = a.window ?? AkariWindow(f);
            AkariHands(w, out bool far, out bool near);
            if (kind == ArcKind.Sweep || kind == ArcKind.Cross) far = near = true;
            bool farOk = far && AkariCanRim(f, false), nearOk = near && AkariCanRim(f, true);
            if (!farOk && !nearOk) return false;
            var pal = AkariPal(a);
            float face = AFace(a), s = AScale(a) * ABody(f);
            bool heavy = kind is ArcKind.Heavy or ArcKind.Fall or ArcKind.High or ArcKind.Low or ArcKind.Sweep || (w != null && (w.heavy || w.knockdown));
            // the crescent's depth in metres (the painted fan's leaf is about 0.4 m from its inner end to the rim)
            float thick = s * kind switch
            {
                ArcKind.Wind => 0.12f, ArcKind.Light or ArcKind.Cross => 0.16f, ArcKind.Rise or ArcKind.Down => 0.17f,
                ArcKind.Sweep => 0.27f, _ => heavy ? 0.23f : 0.17f,
            };
            int shards = kind switch { ArcKind.Sweep => 7, ArcKind.Heavy or ArcKind.High => 6, ArcKind.Fall or ArcKind.Low => 5, ArcKind.Wind => 2, _ => 3 };
            thick *= 1f + 0.16f * pal.phase;
            shards += pal.phase;
            float fade = (heavy ? 0.24f : 0.18f) + 0.022f * pal.phase;
            if (farOk) AkariRimCut(f, false, thick, fade, shards, pal, heavy);
            if (nearOk) AkariRimCut(f, true, thick, fade, farOk ? Mathf.Max(1, shards - 2) : shards, pal, heavy);
            Vector2 feet = f.Pos;
            switch (kind)
            {
                case ArcKind.Wind:
                {
                    // a narrow wind wave beyond the rim: three razor lines racing ahead of the fan
                    Vector2 tip = FanTipOf(f, near && !far);
                    for (int i = 0; i < 3; i++)
                    {
                        float y = tip.y + (i - 1) * 0.12f * s;
                        Needle(new Vector2(tip.x + face * 0.1f, y), new Vector2(tip.x + face * (0.1f + (0.95f - 0.2f * i) * s), y - 0.02f), 0.014f * s, pal.main, pal.hi,
                            0.18f + 0.04f * i);
                    }
                    break;
                }
                case ArcKind.Low:
                {
                    // Blossom Arc's reach: the wind visible beyond the rim, a thin ink arc that outruns the fan, and the dust it lifts
                    Vector2 c = AChest(a, hand) + Vector2.down * 0.5f * s;
                    float r = Mathf.Clamp(Vector2.Distance(c, hand), 0.45f * s, 1.05f * s) + 0.12f * s;
                    AkariArc(c, face, -10f, -110f, r * 1.45f, 0.09f * s, 0.22f, new APal { main = pal.main, hi = pal.main, dark = AkariInk.Ink, eye = pal.eye }, false);
                    Dust(feet + new Vector2(face * 0.8f, 0f), 0.7f, face);
                    break;
                }
                case ArcKind.Ground:
                    // Ashibari: unguardable, so the floor streak is the red-pink of a tell that cannot be blocked
                    Needle(feet + new Vector2(-face * 0.2f, 0.1f), feet + new Vector2(face * 1.5f * s, 0.08f), 0.04f * s, AkariUnguardable, pal.hi, 0.22f);
                    Dust(feet + new Vector2(face * 0.9f, 0f), 0.8f, face);
                    break;
                case ArcKind.Sweep:
                    // Thousand Cuts' finisher: the largest flash of the string, where both rims cross in front of her
                    AkariFlash((FanTipOf(f, false) + FanTipOf(f, true)) * 0.5f, 0.62f * s, pal, 0.14f);
                    AkariShardBurst(feet + Vector2.up * 1.1f * s + Vector2.right * face * 0.8f * s, new Vector2(face, 0.15f), 6, 3.2f, 50f, pal);
                    break;
            }
            return true;
        }

        static Vector2 FanTipOf(Fighter f, bool near) => AkariFight.FanTip(f, near);
        static Vector2 FanGripOf(Fighter f, bool near) => AkariFight.FanGrip(f, near);

        /// <summary>
        /// The wind-up (the director plays it a few frames before each window, from the move's authored frames): a small glint at the pivot of the
        /// fan that will cut, the gem of its ribs catching the light, and a thin ring gathering in.
        /// </summary>
        public void AkariWindup(Vector2 pivot, in CueArgs a)
        {
            var pal = AkariPal(a);
            float life = Mathf.Clamp(a.seconds > 0f ? a.seconds : 0.1f, 0.06f, 0.2f);
            float k = AScale(a);
            var f = a.owner;
            if (f != null && AkariFans(f) != null)
            {
                bool near = (FanGripOf(f, true) - pivot).sqrMagnitude < (FanGripOf(f, false) - pivot).sqrMagnitude;
                AkariFanStar(f, near, false, 0.13f * k, life + 0.04f, pal, 0.36f);
            }
            else Star(pivot, 0.2f * k, Color.white, pal.hi, life, 4, false, Order + 62, 0.5f);
            Ring(pivot, 0.22f * k, 0.04f, 0.018f, pal.main.WithA(0.8f), life, false, 1f, 2f);
            // the hanafubuki pass: petals spiral into the pivot round a glowing bud (Vfx.AkariHanafubuki.cs)
            bool heavyBlow = a.window != null && (a.window.heavy || a.window.knockdown);
            AkariHanaGather(pivot, pal, life, heavyBlow, f != null ? ABody(f) : 1f);
        }

        /// <summary>
        /// The release (the director plays it on each window's first frame): a compact pink-white flash at the fan's edge as it snaps open, and a
        /// short magenta nick across the rim.
        /// </summary>
        public void AkariRelease(Vector2 edge, in CueArgs a)
        {
            var pal = AkariPal(a);
            float k = AScale(a);
            bool heavy = a.window != null && (a.window.heavy || a.window.knockdown);
            var f = a.owner;
            if (WheelCombo(f))
            {
                AkariFlash(edge, .16f * k, pal, .09f, false);
                return;
            }
            AkariAuraStroke(edge, a, pal, heavy);
            if (f != null && AkariFans(f) != null)
            {
                // the flash rides the fan's edge as it snaps through the first frames of the cut
                bool near = (FanTipOf(f, true) - edge).sqrMagnitude < (FanTipOf(f, false) - edge).sqrMagnitude;
                AkariFanStar(f, near, true, (heavy ? 0.24f : 0.17f) * k, heavy ? 0.13f : 0.1f, pal);
                if (heavy) Ring(edge, 0.04f, 0.3f * k, 0.03f, pal.main.WithA(0.8f), 0.18f, true, 1f, 2.2f);
                // the hanafubuki pass: a wide crescent of petals along this fan's real sweep (Vfx.AkariHanafubuki.cs)
                AkariHanaEdge(f, near, pal, heavy, a.window);
            }
            else AkariFlash(edge, (heavy ? 0.34f : 0.24f) * k, pal, heavy ? 0.11f : 0.08f, heavy);
            AkariHanaPop(edge, a.dir, pal, heavy, (f != null ? ABody(f) : 1f) * (!heavy && HanaRapid(f, a.window) ? 0.7f : 1f));
        }

        /// <summary>A parry with her (either way round): a crisp white spark, a thin cross of light and a few hard sparks, no petals.</summary>
        public void AkariParry(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            Star(at, 0.44f, Color.white, pal.hi, 0.1f, 4, true, Order + 64, 0.32f);
            Star(at, 0.26f, Color.white, Color.white, 0.07f, 4, true, Order + 65, 0.32f);
            Ring(at, 0.06f, 0.36f, 0.025f, Color.white.WithA(0.9f), 0.12f, true, 1f, 2.6f);
            Vector2 d = a.dir.sqrMagnitude > 1e-6f ? a.dir.normalized : Vector2.right;
            for (int i = 0; i < 9; i++)
                Spark(at, KMath.Rot(i % 2 == 0 ? d : -d, Random.Range(-55f, 55f)) * Random.Range(3.5f, 7f), i % 3 == 0 ? pal.hi : Color.white, 0.026f, Random.Range(0.12f, 0.22f));
        }

        /// <summary>Petal Cross's tell (pending): two thin dashed lines draw an X ahead of her and hold, brightening toward the cut.</summary>
        public void AkariCrossTell(Vector2 hand, in CueArgs a)
        {
            var pal = AkariPal(a);
            float face = AFace(a), s = a.owner != null ? ABody(a.owner) : 1f;
            Vector2 c = AkariCrossCentre(a.owner, hand, face, s);
            float L = 0.85f * s;
            AkariOwned("AkariCrossTell", AddHDR(1.8f), Order + 30, 0.45f, a.owner, (rib, u) =>
            {
                float draw = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u / 0.4f));
                float build = Mathf.Lerp(0.4f, 1f, u);
                Color cl = pal.main.WithA(0.8f * build * (1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.88f) / 0.12f))));
                for (int k = 0; k < 2; k++)
                {
                    Vector2 d = new Vector2(face, k == 0 ? 1f : -1f).normalized;
                    Vector2 p0 = c - d * L;
                    AkariInk.DashedLine(rib, p0, p0 + d * (2f * L * draw), 0.012f * s, cl, 0.1f * s, 0.06f * s, -u * 0.3f);
                }
            });
        }

        /// <summary>
        /// Petal Cross's slash: the two strokes of the X, each its own ink trail (the second .1 s after the first, as the second blow comes), and
        /// the peak flash concentrated where they cross, the moment the second stroke passes through it.
        /// </summary>
        public void AkariCrossSlash(Vector2 hand, in CueArgs a)
        {
            var pal = AkariPal(a);
            var owner = a.owner;
            float face = AFace(a), s = owner != null ? ABody(owner) : 1f;
            Vector2 c = AkariCrossCentre(owner, hand, face, s);
            float L = 0.8f * s;
            Vector2 d1 = new Vector2(face, -1f).normalized, d2 = new Vector2(face, 1f).normalized;
            AkariInkSlash(c - d1 * L, c + d1 * L, 0.1f * s, 0.28f, pal, false);
            string root = owner != null && owner.IsAttacking ? AkariRootId(owner.move.id) : null;
            After(0.1f, () =>
            {
                if (owner != null && root != null && (!owner.IsAttacking || AkariRootId(owner.move.id) != root)) return;      // cut short: no second stroke
                AkariInkSlash(c - d2 * L, c + d2 * L, 0.11f * s, 0.32f, pal, true);
                After(0.04f, () =>
                {
                    // the peak flash, concentrated where the strokes cross: a hard star and a tight ring, no wider than the cross itself
                    AkariFlash(c, 0.46f * s, pal, 0.12f, false);
                    Ring(c, 0.05f, 0.32f * s, 0.04f, pal.hi.WithA(0.9f), 0.16f, true, 1f, 2.6f);
                    AkariShardBurst(c, new Vector2(face, 0.1f), 7, 3f, 70f, pal, 0.12f, 0.6f);
                });
            });
        }

        /// <summary>
        /// Where Petal Cross's X stands: on the chest of the one she dashes through (Kage, within her dash's reach ahead of her), else 1.5 m ahead
        /// at chest height. Never on her own body: she dashes into the X, and the ink would vanish against her dark dress.
        /// </summary>
        static Vector2 AkariCrossCentre(Fighter f, Vector2 hand, float face, float s)
        {
            if (f == null) return hand + new Vector2(face * 1.5f * s, 0f);
            var foe = f.opponent;
            if (foe != null)
            {
                float ahead = (foe.Pos.x - f.Pos.x) * face;
                if (ahead > 0.3f && ahead < 3.2f) return foe.Pos + Vector2.up * (1.0f * (foe.Character != null ? foe.Character.bodyScale : 1f));
            }
            return f.Pos + new Vector2(face * 1.5f * s, 1.1f * s);
        }

        /// <summary>
        /// One ink stroke from <paramref name="a"/> to <paramref name="b"/>: the head races out, the tail catches it; a dark wine body with a narrow
        /// phase edge on its leading side and a hot line while fresh.
        /// </summary>
        void AkariInkSlash(Vector2 a, Vector2 b, float width, float life, APal pal, bool heavy)
        {
            Vector2 d = b - a;
            Vector2 n = d.sqrMagnitude > 1e-8f ? new Vector2(-d.y, d.x).normalized : Vector2.up;
            void Body(Ribbon rib, float u, int layer)
            {
                float head = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / 0.28f));
                float tail = KMath.Apply(Ease.InCubic, Mathf.Clamp01((u - 0.12f) / 0.88f));
                if (head - tail < 0.004f) return;
                const int seg = 18;
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float sv = Mathf.Lerp(tail, head, i / (float)seg);
                    float prof = Mathf.Pow(SinPos(Mathf.Clamp01((sv - tail) / (head - tail)) * Mathf.PI), 0.6f);
                    Vector2 p = a + d * sv + n * (Mathf.Sin(sv * Mathf.PI) * 0.05f);
                    float w = width * prof * (1f - 0.5f * u);
                    if (layer == 0)
                    {
                        Color ink = Color.Lerp(AkariInk.Ink, pal.dark, 0.5f).WithA((heavy ? 0.9f : 0.82f) * (1f - u * 0.7f));
                        rib.Add(p + n * w, p - n * w, ink, ink.WithA(ink.a * 0.3f));
                    }
                    else if (layer == 1)
                    {
                        Color e = pal.main.WithA(0.95f * (1f - u));
                        rib.Add(p + n * (w * 1.08f), p + n * (w * 0.55f), e, e.WithA(0f));
                    }
                    else
                    {
                        Color h = Color.Lerp(pal.hi, Color.white, 0.4f).WithA(Mathf.Clamp01(1f - u / 0.45f));
                        rib.Add(p + n * (w * 0.95f), p + n * (w * 0.78f), h, h.WithA(0f));
                    }
                }
            }
            Dyn("AkariInkSlash", MeshKit.Alpha, Order + 48, life * 1.15f, true, (rib, u) => Body(rib, u, 0));
            Dyn("AkariInkSlashEdge", AddHDR(heavy ? 2.6f : 2.2f), Order + 50, life, true, (rib, u) => Body(rib, u, 1));
            Dyn("AkariInkSlashHot", AddHDR(3f), Order + 51, life, true, (rib, u) => Body(rib, u, 2));
        }

        // =========================================================================================
        //  movement: veils, blinks, leaps, the dive, the flip
        // =========================================================================================
        /// <summary>
        /// She vanishes: her aura is drawn into her silhouette (<see cref="AkariAura.Collapse"/>); where she stood a hollow sleeve afterimage hangs (a
        /// magenta outline of her pose with its middle cut out in dark), a thin slit of light closes sideways inside it, and a few petals fall out.
        /// </summary>
        public void AkariVanish(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            var f = a.owner;
            float s = f != null ? ABody(f) : 1f;
            AkariAura.Collapse(f);
            if (f != null && f.rig != null && !f.Vanished) AkariHollow(f.rig, pal, 0.34f);
            Vector2 c = at + Vector2.up * 1.2f * s;
            Dyn("AkariVanish", AddHDR(2f), Order + 28, 0.2f, false, (rib, u) =>
            {
                float w = 0.12f * s * (1f - KMath.Apply(Ease.OutExpo, u));
                float h = 1.2f * s * (1f + 0.2f * u);
                Color cl = pal.main.WithA(0.85f * (1f - u));
                rib.Break();
                rib.Add(c + new Vector2(-w, -h), c + new Vector2(w, -h), cl.WithA(0f), cl.WithA(0f));
                rib.Add(c + new Vector2(-w, 0f), c + new Vector2(w, 0f), cl, cl);
                rib.Add(c + new Vector2(-w, h), c + new Vector2(w, h), cl.WithA(0f), cl.WithA(0f));
            });
            for (int i = 0; i < 4; i++) Petal(c + new Vector2(Random.Range(-0.15f, 0.15f), Random.Range(-1f, 1f) * s), new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(-0.4f, 0.1f)));
        }

        /// <summary>
        /// The hollow sleeve afterimage: two frozen snapshots of her pose, a phase-magenta one drawn behind and a dark one over it, so only a thin rim
        /// of her silhouette (sleeves, hem, hair) shows; it rises a little and fades in <paramref name="life"/> seconds.
        /// </summary>
        void AkariHollow(FighterRig rig, APal pal, float life)
        {
            Vector2 c = rig.World(B.Chest, Vector2.zero);
            for (int k = 0; k < 2; k++)
            {
                bool rim = k == 0;
                Color tint = rim ? pal.main : Color.Lerp(AkariInk.Ink, pal.dark, 0.4f);
                var root = rig.Snapshot(tint, rig.baseOrder - (rim ? 44 : 40));
                root.transform.SetParent(transform, true);
                if (rim)
                {
                    // scaled out about her chest: only a thin rim of the magenta copy shows past the dark one
                    root.transform.localScale = Vector3.one * 1.05f;
                    root.transform.position = (Vector3)(c * (1f - 1.05f));
                }
                var fx = new GhostFx { go = root, rs = root.GetComponentsInChildren<MeshRenderer>(), tint = tint, life = rim ? life : life * 0.85f };
                _live.Add(fx);
                fx.Tick(0f);
            }
        }

        /// <summary>An arrival: a short ring at her feet and the eye's glint; her aura grows back from her silhouette by itself.</summary>
        public void AkariArrive(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            float s = a.owner != null ? ABody(a.owner) : 1f;
            Ring(at + Vector2.up * 0.04f, 0.8f * s, 0.12f, 0.04f, pal.main.WithA(0.75f), 0.18f, false, 0.22f, 2f, AkariInk.FloorOrder + 2);
            for (int i = 0; i < 4; i++)
            {
                Vector2 from = at + new Vector2(Random.Range(-0.7f, 0.7f), Random.Range(0.3f, 1.8f)) * s;
                Petal(from, (at + Vector2.up * s - from) * 2.2f, 0.04f, 0.35f);
            }
            AkariGlintAt(at + Vector2.up * 1.55f * s, 0.22f, pal.eye, pal.main, 0.14f);
            AkariHanaPop(at + Vector2.up * 1.1f * s, Vector2.up, pal, false, s);
            HanaSpray(at + Vector2.up * 0.9f * s, Vector2.up, 10 + 4 * pal.phase, 3f, 120f, pal.phase, 0.4f * s);
        }

        /// <summary>Smoke Step's veil: a low burst of dark plum petal smoke that hangs and sinks round her crouch (her aura pulls in to her).</summary>
        public void AkariVeil(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            Vector2 feet = a.owner != null ? a.owner.Pos : at;
            float s = a.owner != null ? ABody(a.owner) : 1f;
            AkariAura.Pulse(a.owner, 0.5f);
            for (int i = 0; i < 9; i++)
                MistPuff(feet + new Vector2(Random.Range(-0.45f, 0.45f), Random.Range(0.15f, 1.5f)) * s, new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(-0.25f, 0.1f)),
                    Color.Lerp(AkariInk.Plum, pal.dark, Random.Range(0f, 0.5f)).WithA(0.72f), Random.Range(0.5f, 0.85f) * s, Random.Range(0.55f, 0.8f));
            PetalBurst(feet + Vector2.up * s, Vector2.up, 5, 1.4f);
        }

        /// <summary>
        /// A thin petal imprint where a blink will land, drawn before she arrives: a dashed floor ring (pending) and a lotus of thin petal outlines
        /// that opens and holds until she is there. In the Requiem each of the three destinations pulses its own beat (one, two, three rings).
        /// </summary>
        public void AkariImprint(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            var f = a.owner;
            float life = a.seconds > 0f ? a.seconds : 0.5f;
            int beat = AkariBeatOf(f, at);
            bool requiem = f != null && f.IsAttacking && f.move.id == AkariFight.RequiemId;
            AkariOwned("AkariImprint", AddHDR(1.7f), AkariInk.FloorOrder + 4, life, f, (rib, u) =>
            {
                float open = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u / 0.35f));
                float fade = 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.8f) / 0.2f));
                Vector2 c = at + Vector2.up * 0.03f;
                LotusGlyph(rib, c, 0.5f, 90f, 6, open, 0.2f, pal.hi.WithA(0.75f * fade), pal.main.WithA(0f), 0.16f);
                AkariInk.DashedRing(rib, c, 0.62f * open, 0.62f * open * 0.2f, 0.025f, pal.main.WithA(0.8f * fade), 14, 0.55f, u * 40f);
                if (!requiem) return;
                // the beat: k + 1 rings pulse out from the mark in turn, so the three destinations read apart
                for (int k = 0; k <= beat; k++)
                {
                    float q = Mathf.Repeat(u * 2.4f - k * 0.18f, 1f);
                    float r = Mathf.Lerp(0.2f, 0.85f, KMath.Apply(Ease.OutCubic, q));
                    AkariInk.Ring(rib, c, r, r * 0.2f, 0.03f, pal.hi.WithA(0.9f * (1f - q) * fade), pal.main.WithA(0f));
                }
            });
        }

        /// <summary>Which of the director's marked destinations <paramref name="at"/> is (0..3), for the Requiem's beats.</summary>
        static int AkariBeatOf(Fighter f, Vector2 at)
        {
            var d = AkariDirector.Peek(f);
            if (d == null) return 0;
            for (int k = 0; k < d.Dest.Length; k++)
                if ((d.Dest[k] - at).sqrMagnitude < 0.01f) return k;
            return 0;
        }

        /// <summary>The Utsusemi glide's wake: one petal and a faint low streak per frame.</summary>
        public void AkariWake(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            float s = a.owner != null ? ABody(a.owner) : 1f;
            Petal(at + new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.3f, 1.6f) * s), new Vector2(Random.Range(-0.5f, 0.5f), 0.2f), 0.035f, 0.5f);
            if (Random.value < 0.5f) Spark(at + Vector2.up * Random.Range(0.4f, 1.4f) * s, Vector2.zero, pal.main, 0.03f, 0.18f);
        }

        /// <summary>An exit glint: the eye catches the light once (timed by seconds).</summary>
        public void AkariGlint(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            float s = a.owner != null ? ABody(a.owner) : 1f;
            Vector2 eye = a.owner != null ? a.owner.Pos + new Vector2(a.owner.facing * 0.1f, 1.62f) * s : at;
            float life = Mathf.Clamp(a.seconds > 0f ? a.seconds : 0.2f, 0.12f, 0.5f);
            AkariGlintAt(eye, 0.4f * AScale(a), Color.white, pal.eye, life);
        }

        /// <summary>A leap: a petal fountain and dust from her feet, two up-streaks.</summary>
        public void AkariLeap(Vector2 hand, in CueArgs a)
        {
            var pal = AkariPal(a);
            Vector2 feet = a.owner != null ? a.owner.Pos : hand + Vector2.down;
            Dust(feet, 0.9f, 0f);
            for (int i = 0; i < 2; i++)
            {
                float x = feet.x + (i == 0 ? -0.18f : 0.18f);
                Needle(new Vector2(x, feet.y + 0.2f), new Vector2(x, feet.y + 1.6f), 0.02f, pal.main, pal.hi, 0.2f);
            }
            for (int i = 0; i < 6; i++) Petal(feet + Vector2.up * 0.1f, new Vector2(Random.Range(-1.4f, 1.4f), Random.Range(0.6f, 2.2f)));
        }

        /// <summary>
        /// Falling Petal's lock (seconds = the lock's time, until the dive): a dashed landing ring that tightens on the spot as the dive nears, a solid
        /// inner ring the size of the landing blast, and a small cross at its heart. It holds on the floor through the fall and goes with the landing.
        /// </summary>
        public void AkariDiveMark(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            float life = (a.seconds > 0f ? a.seconds : 0.4f) + 0.45f;
            float lock_ = a.seconds > 0f ? a.seconds : 0.4f;
            float blast = AkariFight.DiveRing != null ? AkariFight.DiveRing.size.x * 0.5f : 1.3f;
            AkariOwned("AkariDiveMark", AddHDR(1.8f), AkariInk.FloorOrder + 4, life, a.owner, (rib, u) =>
            {
                float t = u * life, k = Mathf.Clamp01(t / lock_);
                Vector2 c = at + Vector2.up * 0.03f;
                float r = Mathf.Lerp(blast * 1.25f, blast * 0.55f, KMath.Apply(Ease.OutCubic, k));
                Color cl = pal.main.WithA(0.85f * (0.65f + 0.35f * Mathf.Sin(t * Mathf.Lerp(14f, 40f, k))));
                AkariInk.DashedRing(rib, c, r, r * 0.2f, 0.05f, cl, 16, 0.55f, t * 90f);
                AkariInk.Ring(rib, c, 0.32f, 0.32f * 0.2f, 0.03f, pal.hi.WithA(0.75f * k), pal.hi.WithA(0f));
                AkariInk.Segment(rib, c + new Vector2(-0.12f, 0f), c + new Vector2(0.12f, 0f), 0.012f, pal.hi.WithA(0.8f), pal.hi.WithA(0.8f));
            });
        }

        /// <summary>The dive itself: a falling streak from her body.</summary>
        public void AkariDive(Vector2 hand, in CueArgs a)
        {
            var pal = AkariPal(a);
            Vector2 c = a.owner != null ? a.owner.Pos + Vector2.up * 1.2f : hand;
            Needle(c + Vector2.up * 0.9f, c - Vector2.up * 0.4f, 0.05f, pal.main, pal.hi, 0.24f);
            for (int i = 0; i < 4; i++) Petal(c + Random.insideUnitCircle * 0.3f, new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(1f, 2f)));
        }

        /// <summary>
        /// The dive's landing, kept at floor level: a flat pink-white flash on the stones, a solid ring racing out to the blast's width, an ink splash
        /// of the opened fans flat on the floor, petal shards skimming low both ways and dust (contact → body → secondary).
        /// </summary>
        public void AkariDiveLand(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            float blast = AkariFight.DiveRing != null ? AkariFight.DiveRing.size.x * 0.5f : 1.3f;
            Star(at + Vector2.up * 0.08f, 0.7f, Color.white, pal.hi, 0.1f, 4, true, Order + 62, 0.22f);
            Ring(at + Vector2.up * 0.04f, 0.2f, blast, 0.1f, pal.main.WithA(0.9f), 0.3f, false, 0.2f, 2.4f, AkariInk.FloorOrder + 6);
            Dyn("AkariDiveSplash", MeshKit.Alpha, AkariInk.FloorOrder + 5, 0.5f, false, (rib, u) =>
            {
                float open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / 0.2f));
                float fade = 1f - KMath.Apply(Ease.InQuad, u);
                LotusGlyph(rib, at + Vector2.up * 0.03f, blast * 0.85f, 90f + u * 18f, 8, open, 0.18f, pal.dark.WithA(0.85f * fade), AkariInk.Ink.WithA(0.9f * fade), 0.34f);
            });
            for (int side = -1; side <= 1; side += 2)
                AkariShardBurst(at + new Vector2(side * 0.2f, 0.06f), new Vector2(side, 0.08f), 4, 3.4f, 12f, pal, 0.11f, 0.45f);
            Dust(at, 1.1f, 0f);
            AkariHanaSetPiece(a.owner, at + Vector2.up * 0.4f, pal, 1.2f, 0f, false);
        }

        /// <summary>Shadow Flip: a back-arched ghost of her and an arc of wind over it.</summary>
        public void AkariFlip(Vector2 hand, in CueArgs a)
        {
            var pal = AkariPal(a);
            float face = AFace(a);
            if (a.owner != null && a.owner.rig != null) Ghost(a.owner.rig, pal.main, 0.3f);
            Vector2 c = a.owner != null ? a.owner.Pos + Vector2.up * 1.1f : hand;
            AkariArc(c, -face, -40f, 160f, 0.9f, 0.12f, 0.26f, pal, false);
        }

        // =========================================================================================
        //  petal darts, the wind blade, the seal
        // =========================================================================================
        /// <summary>The flick at the fan's rim as darts leave: three short needles fanned along the aim, a puff of petals.</summary>
        public void AkariPetalFlick(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            AkariAuraStroke(at, a, pal, false);
            Vector2 d = a.dir.sqrMagnitude > 1e-4f ? a.dir.normalized : Vector2.right;
            AkariAttackEffects.Gust(at, d, .65f, pal.phase);
            for (int i = -1; i <= 1; i++)
            {
                Vector2 dd = KMath.Rot(d, i * 14f);
                Needle(at, at + dd * 0.55f, 0.018f, pal.main, pal.hi, 0.12f);
            }
            AkariGlintAt(at, 0.24f, pal.hi, pal.main, 0.1f);
            for (int i = 0; i < 3; i++) Petal(at, KMath.Rot(d, Random.Range(-30f, 30f)) * Random.Range(1f, 2.4f));
        }

        /// <summary>A poison dart in flight: a hard petal blade pointing along its path, a jade drip trail behind it.</summary>
        public void AkariDartFlight(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            Transform follow = a.follow;
            float life = a.seconds > 0f ? a.seconds + 0.1f : 1.3f;
            Vector2 prev = at, dir = a.dir.sqrMagnitude > 1e-4f ? a.dir.normalized : Vector2.right;
            int frame = 0;
            var proj = follow != null ? follow.GetComponent<Projectile>() : null;
            bool requiem = proj != null && proj.Def != null && proj.Def.id == AkariFight.RequiemDart?.id;
            AkariKunai(at, dir, requiem ? .37f : .32f, life, pal.phase, follow);
            Color rim = Color.Lerp(pal.dark, pal.main, 0.45f);
            // the petal: an alpha dark-pink rim round a small additive jade core (poison reads by shape and colour both; jade means poison only)
            AkariRide("AkariDartRim", MeshKit.Alpha, Order + 33, life, follow, at, (rib, u, p) =>
            {
                Vector2 v = p - prev;
                if (v.sqrMagnitude > 1e-6f) dir = v.normalized;
                prev = p;
                float len = requiem ? 0.3f : 0.24f;
                AkariInk.Shard(rib, p, dir, len, len * 0.42f, pal.hi, rim, pal.dark.WithA(0.9f));
                if (requiem)
                {
                    // the Requiem's aerial rain: each dart a long thin streak, so the eight read as clearly spaced lines
                    Vector2 n = new(-dir.y, dir.x);
                    rib.Break();
                    rib.Add(p - dir * 0.1f + n * 0.016f, p - dir * 0.1f - n * 0.016f, rim.WithA(0.85f), rim.WithA(0.85f));
                    rib.Add(p - dir * 0.85f, p - dir * 0.85f, rim.WithA(0f), rim.WithA(0f));
                }
            });
            AkariRide("AkariDart", AddHDR(2.2f), Order + 34, life, follow, at, (rib, u, p) =>
            {
                Vector2 n = new(-dir.y, dir.x);
                AkariInk.Shard(rib, p + dir * 0.01f, dir, 0.1f, 0.035f, AkariPoison, AkariPoison.WithA(0.95f), AkariPoisonDeep.WithA(0.6f));
                // the tail: a thin streak of poison light
                rib.Break();
                rib.Add(p - dir * 0.06f + n * 0.01f, p - dir * 0.06f - n * 0.01f, AkariPoison.WithA(0.6f), AkariPoison.WithA(0.6f));
                rib.Add(p - dir * (requiem ? 0.55f : 0.36f), p - dir * (requiem ? 0.55f : 0.36f), AkariPoison.WithA(0f), AkariPoison.WithA(0f));
                if (++frame % 6 == 0) Drop(p - dir * 0.1f, -dir * 0.4f + Vector2.down * 0.3f, AkariPoison.WithA(0.7f), 0.03f, 0.3f);
            });
        }

        /// <summary>A dart's hit: a small jade splash and a crack of the petal.</summary>
        public void AkariDartHit(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            Ring(at, 0.05f, 0.35f, 0.04f, AkariPoison.WithA(0.85f), 0.16f, true, 1f, 2.2f);
            AkariGlintAt(at, 0.22f, pal.hi, pal.main, 0.08f);
            for (int i = 0; i < 5; i++) Drop(at, Random.insideUnitCircle * 1.6f + Vector2.up * 0.6f, AkariPoison.WithA(0.85f), 0.04f, 0.35f);
            HanaSpray(at, a.dir, 6 + 2 * pal.phase, 3f, 80f, pal.phase);
        }

        /// <summary>A dart spent in the air: it withers into two drifting petals.</summary>
        public void AkariDartEnd(Vector2 at, in CueArgs a)
        {
            Petal(at, new Vector2(Random.Range(-0.4f, 0.4f), -0.2f), 0.04f, 0.8f);
            Petal(at, new Vector2(Random.Range(-0.4f, 0.4f), 0.1f), 0.035f, 0.8f);
        }

        /// <summary>Poison taking its tick: a jade bubble rises off the chest and pops.</summary>
        public void AkariPoisonTick(Vector2 at, in CueArgs a)
        {
            Vector2 c = at + new Vector2(Random.Range(-0.15f, 0.15f), 0.1f);
            Dyn("AkariPoisonBubble", AddHDR(1.6f), Order + 36, 0.4f, false, (rib, u) =>
            {
                Vector2 p = c + Vector2.up * (0.35f * KMath.Apply(Ease.OutQuad, u));
                float r = 0.05f + 0.05f * u;
                Color cl = AkariPoison.WithA(0.85f * (1f - KMath.Apply(Ease.InCubic, u)));
                const int seg = 14;
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float t = i / (float)seg * Mathf.PI * 2f;
                    Vector2 d = new(Mathf.Cos(t), Mathf.Sin(t));
                    rib.Add(p + d * r, p + d * (r * 0.6f), cl, AkariPoisonDeep.WithA(0f));
                }
            });
            Drop(c, new Vector2(Random.Range(-0.3f, 0.3f), -0.4f), AkariPoison.WithA(0.7f), 0.03f, 0.3f);
        }

        /// <summary>Returning Bloom's cast: the fan snaps open and a spiral of wind gathers at its rim.</summary>
        public void AkariBloomCast(Vector2 hand, in CueArgs a)
        {
            var pal = AkariPal(a);
            AkariAuraStroke(hand, a, pal, true);
            Ring(hand, 0.6f, 0.08f, 0.04f, pal.main.WithA(0.85f), 0.22f, false, 1f, 2.2f);
            AkariGlintAt(hand, 0.36f, pal.hi, pal.main, 0.16f);
            for (int i = 0; i < 5; i++)
            {
                Vector2 from = hand + Random.insideUnitCircle.normalized * 0.6f;
                Petal(from, (hand - from) * 3f, 0.035f, 0.25f);
            }
        }

        /// <summary>The wind blade's state, shared by its layers: where it is, its turn, how far it has unravelled on the way home.</summary>
        sealed class BloomBlade : Fx
        {
            public Vector2 prev;
            public float spin, unravel;
            public Transform follow;
            public Projectile proj;
            public Vfx owner;
            public MeshRenderer leaf;
            float last;
            int frame;
            readonly MaterialPropertyBlock tint = new();

            public override void Tick(float u)
            {
                if (!follow)
                {
                    t = life;
                    leaf.enabled = false;
                    return;
                }
                Vector2 p = follow.position, v = p - prev;
                float dt = t - last;
                last = t;
                prev = p;
                bool home = proj != null && proj.Harmless;
                spin += (home ? 13f : 26f) * 60f * dt;
                if (home) unravel = Mathf.Min(1f, unravel + dt / .45f);
                if (++frame % (home ? 1 : 3) == 0 && v.sqrMagnitude > 1e-6f)
                    owner.Petal(p - v.normalized * .2f + Random.insideUnitCircle * .12f,
                        -v.normalized * (home ? .4f : .8f) + Random.insideUnitCircle * .5f, .04f, home ? .9f : .6f);

                // Tilt the actual blade into the same ellipse as the wind trail.
                float r = .76f * (1 - .25f * unravel);
                leaf.transform.localScale = Vector3.one * r;
                leaf.transform.SetPositionAndRotation(new Vector3(p.x, p.y, .37f),
                    Quaternion.AngleAxis(53f, Vector3.right) * Quaternion.AngleAxis(spin - 76f, Vector3.forward));
                tint.SetVector(MeshKit.PropColor, new Vector4(1, 1, 1, 1 - .68f * unravel));
                leaf.SetPropertyBlock(tint);
            }
        }

        /// <summary>
        /// The wind blade: outbound, one sharpened fan-shaped crescent spinning edge-first, a dark wine body with razor tips, a narrow phase edge and
        /// a hot core; harmless on the way home (<see cref="Projectile.Harmless"/>), it unravels: the crescent shortens and thins, its edge goes
        /// out, and it sheds petals all the way into the fan that catches it.
        /// </summary>
        public void AkariBloomFlight(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            Transform follow = a.follow;
            float life = a.seconds > 0f ? a.seconds + 0.1f : 5f;
            var lib = AkariAttackEffects.Library;
            if (!lib || !lib.openFan || !lib.nearFan) return;
            var leaf = MeshKit.MakeRenderer("Akari_BloomFlight", transform, lib.openFan, lib.nearFan, Order + 33);
            var st = new BloomBlade
            {
                owner = this, life = life, prev = at, go = leaf.gameObject, leaf = leaf,
                follow = follow ? follow : leaf.transform, proj = follow ? follow.GetComponent<Projectile>() : null
            };
            leaf.transform.position = at;
            st.Tick(0f);
            _live.Add(st);
            void Blade(Ribbon rib, Vector2 p, int layer)
            {
                float un = st.unravel;
                float sweep = 210f * (1f - 0.65f * un), r = 0.4f * (1f - 0.25f * un), w0 = 0.15f * (1f - 0.7f * un);
                const int seg = 16;
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float s = i / (float)seg;
                    float ang = (st.spin - sweep * s) * Mathf.Deg2Rad;
                    Vector2 d = new(Mathf.Cos(ang), Mathf.Sin(ang) * 0.6f);
                    float prof = Mathf.Pow(SinPos(Mathf.PI * s), 0.55f) * (1f - 0.55f * s);      // a razor head, a thick shoulder, a fine tail
                    float w = w0 * prof;
                    if (layer == 0)
                    {
                        Color ink = Color.Lerp(AkariInk.Ink, pal.dark, 0.5f).WithA(0.9f * (1f - 0.6f * un));
                        rib.Add(p + d * (r + 0.02f), p + d * Mathf.Max(0f, r - w), ink, ink.WithA(ink.a * 0.3f));
                    }
                    else
                    {
                        Color e = Color.Lerp(pal.hi, pal.main, s).WithA((1f - 0.6f * s) * (1f - 0.85f * un));
                        rib.Add(p + d * (r + 0.025f), p + d * Mathf.Max(0f, r - w * 0.3f), e, e.WithA(0f));
                    }
                }
            }
            AkariRide("AkariBloomInk", MeshKit.Alpha, Order + 32, life, follow, at, (rib, u, p) => Blade(rib, p, 0));
            AkariRide("AkariBloomEdge", MeshKit.Alpha, Order + 34, life, follow, at, (rib, u, p) => Blade(rib, p, 1));
            // the hot core: a small hard disc that pulses while it is dangerous
            AkariRide("AkariBloomCore", MeshKit.Alpha, Order + 35, life, follow, at, (rib, u, p) =>
            {
                if (st.unravel >= 1f) return;
                float r = (0.07f + 0.015f * Mathf.Sin(u * 90f)) * (1f - st.unravel);
                const int seg = 12;
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float t = i / (float)seg * Mathf.PI * 2f;
                    Vector2 d = new(Mathf.Cos(t), Mathf.Sin(t) * 0.6f);
                    rib.Add(p + d * r, p, pal.hi.WithA(0f), pal.hi);
                }
            });
        }

        /// <summary>The blade spent before it got home: it unwinds into petals and a few shards.</summary>
        public void AkariBloomEnd(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            PetalBurst(at, Vector2.up, 8, 1.8f);
            AkariShardBurst(at, Vector2.up, 3, 1.6f, 120f, pal);
            AkariHanaPop(at, Vector2.up, pal, false, 1f);
        }

        /// <summary>The blade caught: its last petals spiral into the fan's pivot and the pivot clicks with a tight flash.</summary>
        public void AkariBloomCatch(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            AkariFlash(at, 0.22f, pal, 0.08f, false);
            Ring(at, 0.32f, 0.04f, 0.03f, pal.main.WithA(0.85f), 0.12f, false, 1f, 2.2f);
            for (int i = 0; i < 6; i++)
            {
                Vector2 from = at + KMath.Dir(i * 60f + Random.Range(0f, 30f)) * Random.Range(0.35f, 0.55f);
                Vector2 to = at - from;
                Petal(from, to * 3.2f + new Vector2(-to.y, to.x) * 1.6f, 0.035f, 0.28f);
            }
            AkariHanaPop(at, Vector2.up, pal, false, 0.8f);
        }

        /// <summary>Lotus Prison's tell: a lotus seal draws itself in front of her fans, petal by petal.</summary>
        public void AkariSealTell(Vector2 hand, in CueArgs a)
        {
            var pal = AkariPal(a);
            float face = AFace(a);
            Vector2 c = (a.owner != null ? a.owner.Pos + Vector2.up * 1.25f * ABody(a.owner) : hand) + new Vector2(face * 0.75f, 0f);
            AkariAura.Pulse(a.owner);
            // the seal closes petal by petal, red-pink (it cannot be guarded), each petal drawn in turn round a dark heart
            AkariOwned("AkariSealTell", AddHDR(2f), Order + 30, 0.5f, a.owner, (rib, u) =>
            {
                float fade = 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.88f) / 0.12f));
                const int n = 8;
                for (int k = 0; k < n; k++)
                {
                    float open = KMath.Apply(Ease.OutBack, Mathf.Clamp01((u - k * 0.075f) / 0.18f));
                    if (open <= 0f) continue;
                    LotusGlyph(rib, c, 0.45f, 90f - k * 360f / n - 20f * u, 1, open, 1f, AkariUnguardable.WithA(fade), pal.dark.WithA(0.6f * fade), 0.3f);
                }
            });
            AkariGlintAt(c, 0.26f, Color.white, AkariUnguardable, 0.4f);
        }

        /// <summary>The seal in flight: a turning lotus disc, edge-on to its path, with a petal tail.</summary>
        public void AkariSealFlight(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            Transform follow = a.follow;
            float life = a.seconds > 0f ? a.seconds + 0.1f : 0.6f;
            int frame = 0;
            float face = AFace(a);
            AkariRide("AkariSeal", AddHDR(2.3f), Order + 34, life, follow, at, (rib, u, p) =>
            {
                LotusGlyph(rib, p, 0.32f, 90f + frame * 14f * face, 8, 1f, 1f, pal.hi, pal.main.WithA(0.6f), 0.32f);
                if (++frame % 2 == 0) Petal(p - new Vector2(face * 0.3f, 0f), new Vector2(-face * 0.6f, Random.Range(-0.3f, 0.3f)), 0.035f, 0.4f);
            });
        }

        /// <summary>The seal spent: it breaks into a ring of petals.</summary>
        public void AkariSealEnd(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            Ring(at, 0.1f, 0.5f, 0.04f, pal.main.WithA(0.7f), 0.2f, false);
            PetalBurst(at, Vector2.up, 8, 1.6f);
        }

        // =========================================================================================
        //  the lotus: the cage, its end, the burst's great lotus
        // =========================================================================================
        /// <summary>
        /// The lotus cage round a bound Kage (seconds = the hold): petals swirl in and stand as a closing ring of lens petals about him, rising and
        /// tightening as the hold runs out; it rides him.
        /// </summary>
        public void AkariLotusCage(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            Transform follow = a.follow;
            float life = a.seconds > 0f ? a.seconds : 2.4f;
            int frame = 0;
            float secs = life;
            AkariLotus(at, pal.phase, 1.65f, life, follow, Vector2.up * .23f, true);
            AkariRide("AkariCage", AddHDR(1.9f), Order + 32, life, follow, at, (rib, u, p) =>
            {
                Vector2 c = p + Vector2.up * 0.9f;
                float t0 = u * secs;
                float close = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(t0 / 0.4f));
                float tighten = KMath.Apply(Ease.InQuad, u);
                float rx = Mathf.Lerp(1.3f, 0.55f, close * 0.6f + tighten * 0.4f);
                float pulse = 0.75f + 0.25f * Mathf.Sin(t0 * 14f);
                // the standing petals: eight red-pink blades close round him one after another, leaning in, then tighten as the hold runs out
                const int n = 8;
                for (int k = 0; k < n; k++)
                {
                    float shown = KMath.Apply(Ease.OutBack, Mathf.Clamp01((t0 - k * 0.045f) / 0.12f));
                    if (shown <= 0f) continue;
                    float th = (k / (float)n + u * 0.35f) * Mathf.PI * 2f;
                    float x = Mathf.Cos(th) * rx;
                    float front = Mathf.Sin(th);                  // >0 in front of him (brighter)
                    Vector2 b = new(c.x + x, c.y - 0.85f);
                    Vector2 t = new(c.x + x * 0.45f, c.y - 0.85f + (1.75f + 0.3f * tighten) * shown);
                    float w = 0.06f * (0.6f + 0.4f * Mathf.Abs(Mathf.Cos(th)));
                    Color col = Color.Lerp(pal.dark, AkariUnguardable, 0.5f + 0.5f * front).WithA(pulse * (0.3f + 0.35f * front));
                    rib.Break();
                    rib.Add(b + Vector2.right * w, b - Vector2.right * w, col.WithA(0f), col.WithA(0f));
                    rib.Add(Vector2.Lerp(b, t, 0.5f) + Vector2.right * w, Vector2.Lerp(b, t, 0.5f) - Vector2.right * w, col, col);
                    rib.Add(t, t, AkariUnguardable.WithA(col.a), AkariUnguardable.WithA(col.a));
                }
                // the floor ring: solid, the seal is closed
                FloorBand(rib, p + Vector2.up * 0.03f, rx * 1.05f, rx * 0.22f, 0.06f, AkariUnguardable.WithA(0.8f * close), AkariUnguardable.WithA(0f));
                if (++frame % 4 == 0) Petal(c + new Vector2(Random.Range(-rx, rx), Random.Range(-0.8f, 1f)), new Vector2(Random.Range(-0.4f, 0.4f), 0.4f), 0.035f, 0.6f);
            });
        }

        /// <summary>The cage contracts and closes on him: an inward ring, a flash, then the petals burst outward.</summary>
        public void AkariLotusConverge(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            Ring(at, 1.1f, 0.1f, 0.08f, pal.main.WithA(0.9f), 0.14f, true, 1f, 2.6f);
            Star(at, 1.1f, pal.hi, pal.main, 0.16f, 8, true, Order + 62);
            PetalBurst(at, Vector2.up, 18, 3.4f);
            GameFeel.Shake(0.18f);
        }

        /// <summary>The cage broken (an escape): its eight red-pink blades fly outward as shards from where they stood, a crisp ring widening after them.</summary>
        public void AkariLotusScatter(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            var red = new APal { main = AkariUnguardable, hi = pal.hi, dark = pal.dark, eye = pal.eye };
            Ring(at, 0.3f, 1.6f, 0.05f, Color.white.WithA(0.85f), 0.24f, true, 1f, 2.2f);
            var from = new Vector2[8];
            var vel = new Vector2[8];
            for (int k = 0; k < 8; k++)
            {
                Vector2 d = KMath.Dir(k * 45f + 22.5f);
                from[k] = at + d * 0.5f;
                vel[k] = d * Random.Range(3.2f, 4.6f) + Vector2.up * 0.4f;
            }
            AkariShards(from, vel, 0.16f, 0.55f, red);
            for (int i = 0; i < 8; i++)
            {
                Vector2 d = Random.insideUnitCircle.normalized;
                Petal(at + d * 0.5f, d * Random.Range(2f, 3.6f) + Vector2.up * 0.4f);
            }
        }

        /// <summary>The burst's great lotus over a bound Kage (seconds = until it collapses): a huge glyph closing its petals above him, its shadow on him.</summary>
        public void AkariLotusForm(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            Transform follow = a.follow;
            float life = a.seconds > 0f ? a.seconds : 0.95f;
            Vector2 off = follow != null ? at - (Vector2)follow.position : Vector2.up * 3f;
            AkariLotus(at, pal.phase, 2.2f, life, follow, off, false);
            AkariRide("AkariLotusForm", AddHDR(2f), Order + 30, life, follow, at, (rib, u, p) =>
            {
                Vector2 c = p + off;
                float open = Mathf.Lerp(1f, 0.55f, KMath.Apply(Ease.InCubic, u));
                float grow = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u / 0.3f));
                LotusGlyph(rib, c, 1.4f * grow, -90f + 15f * Mathf.Sin(u * 6f), 10, open, 0.5f, pal.hi, pal.dark.WithA(0.7f), 0.36f);
                FloorBand(rib, p + Vector2.up * 0.03f, 1.0f * grow, 0.2f * grow, 0.1f, pal.dark.WithA(0.7f), pal.dark.WithA(0f));
            });
        }

        /// <summary>The great lotus slams down on him: streaks fall, a floor ring, the screen shakes.</summary>
        public void AkariLotusCollapse(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            for (int i = -2; i <= 2; i++) Needle(at + new Vector2(i * 0.25f, 2.4f), at + new Vector2(i * 0.18f, -0.9f), 0.05f, pal.main, pal.hi, 0.2f + 0.02f * Mathf.Abs(i));
            Ring(at + Vector2.down * 1.1f, 0.2f, 1.8f, 0.12f, pal.main.WithA(0.9f), 0.34f, false, 0.25f, 2.4f);
            Star(at, 1.2f, pal.hi, pal.main, 0.16f, 8, true, Order + 62);
            PetalBurst(at, Vector2.up, 20, 3.6f);
            GameFeel.Shake(0.3f);
            AkariHanaSetPiece(a.owner, at, pal, 1.6f, 2.4f, true);
        }

        // =========================================================================================
        //  the Petal Burst
        // =========================================================================================
        /// <summary>The conduct: fans high, a spiral of light gathers above her (anticipation for storms, bursts, the Requiem).</summary>
        public void AkariConduct(Vector2 hand, in CueArgs a)
        {
            var pal = AkariPal(a);
            AkariAura.Pulse(a.owner);
            float s = a.owner != null ? ABody(a.owner) : 1f;
            Vector2 c = (a.owner != null ? a.owner.Pos : hand) + Vector2.up * 2.3f * s;
            Ring(c, 0.9f, 0.1f, 0.05f, pal.main.WithA(0.9f), 0.35f, false, 0.5f, 2.2f);
            for (int i = 0; i < 8; i++)
            {
                Vector2 from = c + Random.insideUnitCircle.normalized * 1.1f;
                Petal(from, (c - from) * 2.6f, 0.04f, 0.35f);
            }
        }

        /// <summary>The bloom opens: six great petals unfold round her and fade (the burst's anticipation into its body).</summary>
        public void AkariBurstBloom(Vector2 hand, in CueArgs a)
        {
            var pal = AkariPal(a);
            AkariAuraStroke(hand, a, pal, true);
            float s = a.owner != null ? ABody(a.owner) : 1f;
            Vector2 c = (a.owner != null ? a.owner.Pos : hand) + Vector2.up * 1.2f * s;
            Dyn("AkariBurstBloom", AddHDR(1.9f), Order + 14, 0.8f, false, (rib, u) =>
            {
                float open = KMath.Apply(Ease.OutBack, Mathf.Clamp01(u / 0.45f));
                float fade = 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.5f) / 0.5f));
                LotusGlyph(rib, c, 1.6f * s, 90f + 20f * u, 6, open, 0.8f, pal.hi.WithA(fade), pal.dark.WithA(0.5f * fade), 0.42f);
            });
            Star(c, 0.8f * s, pal.hi, pal.main, 0.14f, 6, true, Order + 62);
            AkariAttackEffects.Gust(hand, Vector2.right * (a.owner != null ? a.owner.facing : 1f), s, pal.phase);
            AkariAura.Pulse(a.owner);
        }

        /// <summary>A blade petal leaving the fan: a quick spark of light.</summary>
        public void AkariPetalLaunch(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            AkariGlintAt(at, 0.2f, pal.hi, pal.main, 0.08f);
            Spark(at, (a.dir.sqrMagnitude > 1e-4f ? a.dir.normalized : Vector2.up) * 2f, pal.main, 0.04f, 0.2f);
        }

        /// <summary>A blade petal's flight, shared by its layers: the last positions, its speed and whether it is being recalled.</summary>
        sealed class BladePetal { public readonly Vector2[] trail = new Vector2[7]; public Vector2 dir = Vector2.right; public float speed, last = -1f; public Projectile proj; public bool home; }

        /// <summary>
        /// A blade petal on its lap: a distinct hard petal (dark wine body, phase edge, hot tip) turned along its path with a thin ribbon of light
        /// behind it. Recalled, it visibly accelerates toward the fans: it stretches with its speed and its streak lengthens; caught, the fan's
        /// pivot clicks with a tight flash.
        /// </summary>
        public void AkariPetalFlight(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            var owner = a.owner;
            Transform follow = a.follow;
            float life = a.seconds > 0f ? a.seconds : 15f;
            var st = new BladePetal { proj = follow != null ? follow.GetComponent<Projectile>() : null };
            for (int i = 0; i < st.trail.Length; i++) st.trail[i] = at;
            void Advance(float now, Vector2 p)
            {
                if (now <= st.last) return;
                float dt = st.last < 0f ? 1f / 60f : now - st.last;
                st.last = now;
                for (int i = st.trail.Length - 1; i > 0; i--) st.trail[i] = st.trail[i - 1];
                st.trail[0] = p;
                Vector2 v = st.trail[0] - st.trail[1];
                if (v.sqrMagnitude > 1e-8f) st.dir = v.normalized;
                st.speed = Mathf.Lerp(st.speed, v.magnitude / Mathf.Max(1e-3f, dt), 0.5f);
                st.home = st.proj != null && st.proj.Harmless;          // read while it lives: a destroyed projectile compares equal to null
            }
            float Stretch() => 1f + Mathf.Clamp(st.speed / 9f, 0f, 1.4f) * (st.home ? 1f : 0.35f);
            AkariRide("AkariBladePetalInk", MeshKit.Alpha, Order + 33, life, follow, at, (rib, u, p) =>
            {
                Advance(u * life, p);
                float len = 0.26f * Stretch();
                AkariInk.Shard(rib, p, st.dir, len, 0.1f, pal.hi, Color.Lerp(AkariInk.Ink, pal.dark, 0.5f).WithA(0.95f), AkariInk.Ink.WithA(0.9f));
            }, last =>
            {
                // caught at the fan: a tight flash at its pivot (a petal that simply ran out makes none)
                if (owner == null || !st.home) return;
                Vector2 g0 = FanGripOf(owner, false), g1 = FanGripOf(owner, true);
                Vector2 g = (last - g0).sqrMagnitude < (last - g1).sqrMagnitude ? g0 : g1;
                if ((last - g).sqrMagnitude > 0.8f * 0.8f) return;
                AkariFlash(g, 0.16f, pal, 0.07f, false);
                Ring(g, 0.2f, 0.03f, 0.02f, pal.main.WithA(0.8f), 0.08f, false, 1f, 2.2f);
            });
            AkariRide("AkariBladePetal", AddHDR(2.2f), Order + 34, life, follow, at, (rib, u, p) =>
            {
                Advance(u * life, p);
                float k0 = Stretch();
                Vector2 dir = st.dir, n = new(-dir.y, dir.x);
                // the edge: a narrow phase line down the petal's spine to its hot tip
                AkariInk.Segment(rib, p - dir * (0.08f * k0), p + dir * (0.15f * k0), 0.012f, pal.main.WithA(0.7f), Color.Lerp(pal.hi, Color.white, 0.4f));
                // the streak: longer and brighter the faster it flies
                rib.Break();
                int m = st.trail.Length;
                float bright = Mathf.Clamp01(0.45f + st.speed / 14f);
                for (int i = 0; i < m; i++)
                {
                    float k = 1f - i / (float)(m - 1);
                    Vector2 q = Vector2.LerpUnclamped(p, st.trail[i], k0);
                    rib.Add(q + n * 0.022f * k, q - n * 0.022f * k, pal.main.WithA(bright * k), pal.main.WithA(bright * k));
                }
            });
        }

        /// <summary>The petals home with no bind left: a floral ring round her, petals thrown out across the floor.</summary>
        public void AkariBurstHome(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            float blast = AkariFight.HomeBurst != null ? AkariFight.HomeBurst.size.x * 0.5f : 2.1f;
            Dyn("AkariHomeRing", AddHDR(2f), AkariInk.FloorOrder + 6, 0.5f, false, (rib, u) =>
            {
                float open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / 0.3f));
                float fade = 1f - KMath.Apply(Ease.InQuad, u);
                LotusGlyph(rib, at + Vector2.up * 0.04f, blast, 90f + 30f * u, 12, open, 0.2f, pal.hi.WithA(fade), pal.dark.WithA(0.6f * fade), 0.3f);
                AkariInk.Ring(rib, at + Vector2.up * 0.04f, blast * open, blast * 0.2f * open, 0.05f, pal.main.WithA(0.9f * fade), pal.main.WithA(0f));
            });
            AkariFlash(at + Vector2.up * 0.9f, 0.5f, pal, 0.12f);
            PetalBurst(at + Vector2.up * 0.5f, Vector2.up, 10, 3f);
            AkariShardBurst(at + Vector2.up * 0.6f, Vector2.up, 8, 3.4f, 80f, pal);
            GameFeel.Shake(0.15f);
            AkariHanaSetPiece(a.owner, at + Vector2.up * 1.2f, pal, 1.2f, blast * 1.1f, false);
        }

        /// <summary>
        /// The opening: the fans drop, a few petals fall slowly off them, a dim ring at her feet. After the Requiem it is the ritual's end: the halo
        /// collapses into falling petals and the aura dims through the punish window (<see cref="AkariAura.Requiem"/>).
        /// </summary>
        public void AkariOpening(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            if (AkariInRequiem(a.owner)) AkariAura.Requiem(a.owner, false);
            Ring(at + Vector2.up * 0.04f, 0.3f, 0.9f, 0.04f, pal.dark.WithA(0.7f), 0.5f, false, 0.22f, 1.4f, AkariInk.FloorOrder + 4);
            for (int i = 0; i < 5; i++) Petal(at + new Vector2(Random.Range(-0.5f, 0.5f), Random.Range(0.8f, 1.6f)), new Vector2(Random.Range(-0.2f, 0.2f), -0.3f), 0.04f, 1.4f);
        }

        // =========================================================================================
        //  storms, mist, traps, the tornado
        // =========================================================================================
        /// <summary>The two needles meet at the floor on the strike. Use fight frames so hit-stop holds the countdown.</summary>
        public void AkariSkyLane(Vector2 at, in CueArgs a, bool strike)
        {
            var pal = AkariPal(a);
            float half = a.size.x * .5f, height = a.size.y;
            var follow = a.follow;
            var hazard = follow != null ? follow.GetComponent<Hazard>() : null;
            if (strike)
                AkariAttackEffects.PhaseCut(at + Vector2.up * height * .5f, pal.phase, 1f, a.owner != null ? a.owner.facing : 1f);

            // The hazard's destruction ends the ribbon. A wall-clock timeout could expire during hit-stop.
            AkariRide("AkariSkyLane", AddHDR(1.8f), AkariInk.FloorOrder + 8,
                hazard != null ? float.PositiveInfinity : a.seconds, follow, at, (rib, u, p) =>
            {
                if (hazard != null)
                {
                    if (!hazard.Alive || hazard.Struck != strike) return;
                    u = strike ? (hazard.Age - hazard.TelegraphFrames - 1f) / hazard.Def.strikeFrames
                               : hazard.Age / (float)hazard.TelegraphFrames;
                }
                Vector2 floor = p + Vector2.up * .04f;
                if (strike)
                {
                    AkariInk.Ring(rib, floor, half, half * .19f, .08f, pal.hi, pal.main);
                    float width = half * (1f - u);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var end = Vector2.right * (side * width);
                        AkariInk.Segment(rib, floor - end, floor + end + Vector2.up * height, .058f, pal.main, pal.hi.WithA(.4f));
                    }
                    return;
                }
                AkariInk.DashedRing(rib, floor, half, half * .19f, .052f, pal.main, 16, .58f, u * 100f);
                float remaining = 1f - u;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 outer = floor + Vector2.right * (side * half);
                    var tip = floor + new Vector2(side * half * remaining, .1f + remaining * .64f);
                    AkariInk.Segment(rib, outer, outer + Vector2.up * (.25f + .65f * u), .028f, pal.main, pal.main.WithA(0f));
                    AkariInk.Segment(rib, outer, tip, .028f, pal.main.WithA(.25f), pal.hi);
                    AkariInk.Segment(rib, tip, tip + new Vector2(side * .09f, .13f), .05f, pal.hi, pal.main);
                }
            });
        }

        /// <summary>
        /// A storm's mark (pending; seconds = its warning, size = its floor box): a dashed floor ring exactly as wide as the column's box, short posts at
        /// both edges so the bound reads, pulsing faster to the strike; a few petals stir inside it, never outside.
        /// </summary>
        public void AkariStormMark(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            Transform follow = a.follow;
            float life = a.seconds > 0f ? a.seconds : 0.75f;
            float hw = a.size.x > 0f ? a.size.x * 0.5f : 1f;
            int frame = 0;
            AkariRide("AkariStormMark", AddHDR(1.7f), AkariInk.FloorOrder + 6, life, follow, at, (rib, u, p) =>
            {
                float t = u * life;
                float pulse = 0.6f + 0.4f * Mathf.Sin(t * Mathf.Lerp(8f, 30f, u));
                float grow = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u / 0.25f));
                Vector2 c = p + Vector2.up * 0.03f;
                AkariInk.DashedRing(rib, c, hw * grow, hw * 0.2f * grow, 0.06f, pal.main.WithA(0.9f * pulse), 18, 0.55f, t * 60f);
                AkariInk.DashedRing(rib, c, hw * 0.55f * grow, hw * 0.11f * grow, 0.03f, pal.hi.WithA(0.5f * pulse), 12, 0.45f, -t * 80f);
                for (int side = -1; side <= 1; side += 2)
                    AkariInk.Segment(rib, c + new Vector2(side * hw, -0.05f), c + new Vector2(side * hw, 0.16f * grow), 0.014f, pal.main.WithA(0.85f * pulse), pal.main.WithA(0f));
                if (++frame % 4 == 0) Petal(p + new Vector2(Random.Range(-hw, hw) * 0.75f, 0.05f), new Vector2(Random.Range(-0.25f, 0.25f), Random.Range(0.3f, 0.8f)), 0.035f, 0.45f);
            });
        }

        /// <summary>Whether <paramref name="f"/> is in the Requiem (its storm field draws pillars, and keeps everything off the safe strip).</summary>
        static bool AkariInRequiem(Fighter f) => f != null && f.IsAttacking && f.move.id == AkariFight.RequiemId;

        /// <summary>
        /// A storm column (active; seconds = its strike, size = its box). Petal Storm: two dark, thorn-edged spirals twist up inside the box, each
        /// with a bright leading edge, over a solid floor ring at the box's exact width; sharp petals fly off inside the bound, so the walkable gaps
        /// between columns stay clear. The Requiem's: a cluster of jagged ink spikes that erupts bright and dims to a steady glow, one spiral round it,
        /// and petals thrown only away from the safe strip.
        /// </summary>
        public void AkariStormColumn(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            var owner = a.owner;
            Transform follow = a.follow;
            float life = a.seconds > 0f ? a.seconds : 1.4f;
            float hw = a.size.x > 0f ? a.size.x * 0.5f : 1f, h = a.size.y > 0f ? a.size.y : 2.6f;
            bool requiem = AkariInRequiem(owner);
            bool spike = requiem || (follow != null && follow.TryGetComponent<Hazard>(out var hazard) && hazard.Def == AkariFight.RequiemStorm);
            float safeX = requiem && AkariDirector.Peek(owner) is { } dir ? dir.RequiemSafeX : float.NaN;
            // contact: the floor flashes inside the bound as the column lands
            Star(at + Vector2.up * 0.06f, hw * 0.9f, Color.white, pal.hi, 0.09f, 4, true, Order + 60, 0.18f);
            Ring(at + Vector2.up * 0.04f, 0.2f, hw * 0.95f, 0.08f, pal.hi.WithA(0.9f), 0.2f, false, 0.2f, 2.4f, AkariInk.FloorOrder + 8);
            // the hanafubuki pass: a blossom bursts at the column's foot and a fountain of petals climbs it
            AkariHanaPop(at + Vector2.up * 0.5f, Vector2.up, pal, true, Mathf.Clamp(hw, 0.6f, 1.4f));
            for (int i = 0; i < 18 + 8 * pal.phase; i++)
                HanaEmit(Random.value < 0.5f, at + new Vector2(Random.Range(-hw, hw) * 0.8f, Random.Range(0.05f, 0.4f)),
                    new Vector2(Random.Range(-1.2f, 1.2f), Random.Range(3f, 7.5f)), Random.Range(0.07f, 0.12f), Random.Range(1.1f, 1.9f), HanaPetalColor(pal.phase));
            // the solid floor ring, held for the whole strike
            AkariRide("AkariStormFloor", AddHDR(1.8f), AkariInk.FloorOrder + 6, life, follow, at, (rib, u, p) =>
            {
                Vector2 c = p + Vector2.up * 0.03f;
                float fade = 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.85f) / 0.15f));
                AkariInk.Ring(rib, c, hw, hw * 0.2f, 0.07f, pal.main.WithA(0.95f * fade), pal.main.WithA(0.4f * fade));
                AkariInk.Disc(rib, c, hw * 0.92f, hw * 0.18f, pal.main.WithA(0.12f * fade), pal.main.WithA(0f));
            });
            int frame = 0;
            float erupt(float t) => 1f + 2.2f * (1f - Mathf.Clamp01(t / 0.25f));
            if (spike)
            {
                AkariSpike(at, hw, h, life, pal.phase, follow);
                AkariAttackEffects.Fracture(at, hw, pal.phase, follow);
                // the Requiem's pillar: jagged ink spikes, edged in the phase colour, bright on eruption
                var spikes = new (float x, float h, float w, float lean)[6];
                for (int i = 0; i < spikes.Length; i++)
                    spikes[i] = (Mathf.Lerp(-0.55f, 0.55f, i / (spikes.Length - 1f)) * hw + Random.Range(-0.06f, 0.06f), h * Random.Range(0.42f, 0.95f) * (i == 2 || i == 3 ? 1.08f : 1f),
                        Random.Range(0.1f, 0.19f), Random.Range(-0.08f, 0.08f));
                void Spikes(Ribbon rib, float u, Vector2 p, int layer)
                {
                    float t = u * life;
                    float rise = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(t / 0.16f));
                    float fade = 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.8f) / 0.2f));
                    float bright = erupt(t);
                    foreach (var sp in spikes)
                    {
                        float top = sp.h * rise * fade;
                        Vector2 b0 = p + new Vector2(sp.x - sp.w, 0f), b1 = p + new Vector2(sp.x + sp.w, 0f);
                        Vector2 tip = p + new Vector2(sp.x + sp.lean * top, top);
                        Vector2 notch = Vector2.Lerp(b1, tip, 0.55f) + new Vector2(sp.w * 0.35f, 0f);
                        if (layer == 0)
                        {
                            Color ink = Color.Lerp(AkariInk.Ink, pal.dark, 0.55f).WithA(0.92f * fade);
                            rib.AddTriangle(b0, b1, tip, ink, ink, Color.Lerp(ink, pal.dark, 0.5f));
                            rib.AddTriangle(b1, notch, tip, ink, ink, ink);
                        }
                        else
                        {
                            Color e = pal.main.WithA(Mathf.Clamp01(0.55f * bright) * fade);
                            AkariInk.Segment(rib, b0, tip, 0.012f, e, Color.Lerp(pal.main, pal.hi, 0.6f).WithA(e.a));
                            AkariInk.Segment(rib, notch, tip, 0.01f, e, e);
                        }
                    }
                }
                // Behind the fighters, above the aura. Keep the solid floor boundary visible
                // even when the whole pillar is directly in front of Akari.
                AkariRide("AkariPillarInk", MeshKit.Alpha, AkariInk.FloorOrder + 4, life, follow, at, (rib, u, p) => Spikes(rib, u, p, 0));
                AkariRide("AkariPillarEdge", AddHDR(2.2f), AkariInk.FloorOrder + 5, life, follow, at, (rib, u, p) =>
                {
                    Spikes(rib, u, p, 1);
                    if (++frame % 3 == 0)
                    {
                        float away = float.IsNaN(safeX) ? (Random.value < 0.5f ? -1f : 1f) : Mathf.Sign(p.x - safeX);
                        Petal(p + new Vector2(Random.Range(-hw, hw) * 0.6f, Random.Range(0.2f, h * 0.8f)), new Vector2(away * Random.Range(0.1f, 0.9f), Random.Range(0.4f, 1.2f)), 0.04f, 0.6f);
                    }
                });
            }
            // the spirals: two broad dark bands twisting up (one round the Requiem's pillar), thorn-edged, each with a bright leading edge
            int strands = spike ? 1 : 2;
            void Spiral(Ribbon rib, float u, Vector2 p, int layer)
            {
                float t = u * life;
                float rise = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / 0.18f));
                float fray = KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.72f) / 0.28f));
                float top = h * rise * (spike ? .88f : 1f);
                const int seg = 22;
                for (int k = 0; k < strands; k++)
                {
                    rib.Break();
                    for (int i = 0; i <= seg; i++)
                    {
                        float y = top * i / seg, q = y / Mathf.Max(0.01f, h);
                        float th = t * 5.5f + k * Mathf.PI + y * 2.1f;
                        float rx = hw * (0.42f + 0.4f * q) * (1f + 0.15f * fray);
                        float x = Mathf.Sin(th) * rx, depth = Mathf.Cos(th);
                        float w = (0.1f + 0.04f * q) * (1f - 0.7f * fray) * (0.65f + 0.35f * Mathf.Max(0f, depth));
                        if (spike) w *= .52f;
                        Vector2 c = p + new Vector2(x, y);
                        if (layer == 0)
                        {
                            Color ink = Color.Lerp(AkariInk.Ink, pal.dark, depth > 0f ? 0.7f : 0.3f).WithA((0.6f + 0.3f * depth) * (1f - fray));
                            rib.Add(c + Vector2.up * w, c - Vector2.up * w, ink, ink.WithA(ink.a * 0.55f));
                        }
                        else
                        {
                            float lead = Mathf.Max(0f, depth);
                            Color e = Color.Lerp(pal.main, pal.hi, lead * 0.6f).WithA((0.2f + 0.8f * lead) * (1f - fray) * Mathf.Min(1.4f, erupt(t) * 0.7f));
                            rib.Add(c + Vector2.up * (w + 0.018f), c + Vector2.up * (w * 0.55f), e, e.WithA(0f));
                        }
                    }
                    // thorns on the front of the band: small hard hooks pointing out of the turn
                    if (layer == 0)
                        for (int i = 2; i < seg; i += 3)
                        {
                            float y = top * i / seg, q = y / Mathf.Max(0.01f, h);
                            float th = t * 5.5f + k * Mathf.PI + y * 2.1f;
                            if (Mathf.Cos(th) < 0.2f) continue;
                            float rx = hw * (0.42f + 0.4f * q);
                            Vector2 c = p + new Vector2(Mathf.Sin(th) * rx, y);
                            float side = Mathf.Sign(Mathf.Cos(th + 0.3f) * Mathf.Sin(th) + 1e-3f);
                            Color ink = Color.Lerp(AkariInk.Ink, pal.dark, 0.6f).WithA(0.9f * (1f - fray));
                            float hook = Mathf.Min(.13f, Mathf.Max(0f, hw - Mathf.Abs(c.x - p.x)));
                            rib.AddTriangle(c + Vector2.up * 0.06f, c - Vector2.up * 0.02f, c + new Vector2(side * hook, 0.1f), ink, ink, pal.main.WithA(ink.a));
                        }
                }
                if (layer == 1 && !spike && ++frame % 3 == 0)
                {
                    // sharp petals fly off the turn, inside the column's bound
                    float y = Random.Range(0.2f, top);
                    Vector2 from = p + new Vector2(Random.Range(-hw, hw) * 0.7f, y);
                    float dx = Mathf.Clamp((p.x - from.x) * 0.5f + Random.Range(-0.6f, 0.6f), -0.8f, 0.8f);
                    AkariShards(new[] { from }, new[] { new Vector2(dx, Random.Range(0.3f, 1.4f)) }, 0.1f, 0.45f, pal);
                }
            }
            AkariRide("AkariStormInk", MeshKit.Alpha, Order + 12, life, follow, at, (rib, u, p) => Spiral(rib, u, p, 0));
            AkariRide("AkariStorm", AddHDR(2f), Order + 13, life, follow, at, (rib, u, p) => Spiral(rib, u, p, 1));
        }

        /// <summary>
        /// A pool of poison mist (seconds = its life, size = its width): a jade stain on the floor under the fighters and low jade puffs with a
        /// pink cast breathing out along it, kept below knee height (they never rise).
        /// </summary>
        public void AkariMist(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            Transform follow = a.follow;
            float life = a.seconds > 0f ? a.seconds : 3f;
            float hw = a.size.x > 0f ? a.size.x * 0.5f : 1f;
            float acc = 0f, last = 0f;
            AkariRide("AkariMist", MeshKit.Alpha, AkariInk.FloorOrder + 2, life, follow, at, (rib, u, p) =>
            {
                float now = u * life, dt = Mathf.Max(0f, now - last);
                last = now;
                float fade = 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.75f) / 0.25f));
                float on = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(now / 0.3f));
                AkariInk.Disc(rib, p + Vector2.up * 0.02f, hw * on, hw * 0.16f * on, AkariPoisonDeep.WithA(0.55f * fade), AkariPoisonDeep.WithA(0f));
                AkariInk.Ring(rib, p + Vector2.up * 0.02f, hw * on, hw * 0.16f * on, 0.03f, AkariPoison.WithA(0.35f * fade), AkariPoison.WithA(0f));
                acc += dt * 10f * fade;
                while (acc >= 1f)
                {
                    acc -= 1f;
                    Color c = Color.Lerp(AkariPoison, pal.main, Random.Range(0f, 0.2f)).WithA(0.3f);
                    MistPuff(p + new Vector2(Random.Range(-hw, hw) * 0.9f, Random.Range(0.03f, 0.13f)), new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(-0.02f, 0.02f)),
                        c, Random.Range(0.18f, 0.28f), Random.Range(0.9f, 1.3f));
                }
            });
        }

        /// <summary>
        /// A trap's seal, flat on the pavement: a small jade lotus of five petals draws itself inside a dashed ring through the .5 s warning
        /// (pending), then the ring goes solid and the seal stays faintly lit, armed, until it springs or withers.
        /// </summary>
        public void AkariTrapSeal(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            Transform follow = a.follow;
            float warn = a.seconds > 0f ? a.seconds : 0.5f;
            const float span = 12f;
            AkariLotus(at, pal.phase, .78f, span, follow, Vector2.up * .105f, true, jade: true);
            AkariRide("AkariTrapSeal", AddHDR(1.6f), AkariInk.FloorOrder + 4, span, follow, at, (rib, u, p) =>
            {
                float age = u * span;
                float open = KMath.Apply(Ease.OutBack, Mathf.Clamp01(age / warn));
                bool armed = age >= warn;
                float lit = armed ? 0.5f + 0.15f * Mathf.Sin(age * 5f) : 1f;
                Vector2 c = p + Vector2.up * 0.02f;
                LotusGlyph(rib, c, 0.38f, 90f, 5, open, 0.15f, AkariPoison.WithA(0.85f * lit), pal.dark.WithA(0.6f * lit), 0.42f);
                if (armed) AkariInk.Ring(rib, c, 0.44f, 0.44f * 0.15f, 0.02f, AkariPoison.WithA(0.6f * lit), AkariPoison.WithA(0f));
                else AkariInk.DashedRing(rib, c, 0.44f, 0.44f * 0.15f, 0.025f, AkariPoison.WithA(0.85f), 10, 0.5f, age * 120f);
            });
        }

        /// <summary>A trap springs: thorns of light snap up out of the seal, a spray of poison.</summary>
        public void AkariTrapSpring(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            float h = a.size.y > 0f ? a.size.y : 1.4f;
            for (int i = -2; i <= 2; i++)
            {
                float x = at.x + i * 0.14f;
                Needle(new Vector2(x, at.y), new Vector2(x + i * 0.08f, at.y + h * (1f - 0.15f * Mathf.Abs(i))), 0.035f, i == 0 ? pal.main : AkariPoison, pal.hi, 0.22f);
            }
            Ring(at + Vector2.up * 0.04f, 0.1f, 0.7f, 0.06f, AkariPoison.WithA(0.85f), 0.24f, false, 0.25f, 2.2f);
            for (int i = 0; i < 8; i++) Drop(at + Vector2.up * 0.3f, new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(1.5f, 3.5f)), AkariPoison.WithA(0.85f), 0.045f, 0.5f);
        }

        // the Petal Tornado and its spin-up: Vfx.AkariDemon.cs (a full funnel, not stacked rings)

        /// <summary>Traps cast: the fan points at the floor and seeds of jade light fly out ahead.</summary>
        public void AkariTrapCast(Vector2 hand, in CueArgs a)
        {
            var pal = AkariPal(a);
            float face = AFace(a);
            AkariGlintAt(hand, 0.22f, pal.hi, AkariPoison, 0.12f);
            for (int i = 0; i < 5; i++) Spark(hand, new Vector2(face * Random.Range(1.5f, 4f), Random.Range(-1.2f, 0.6f)), AkariPoison, 0.035f, 0.35f);
        }

        // =========================================================================================
        //  the Phantom Dash, the copies, the shades
        // =========================================================================================
        /// <summary>
        /// The dash's route (pending; size.x = its length, seconds = the warning): a thin dashed line along the floor from her through Kage to where
        /// she will stop, with a small mark at its end, marching toward that end.
        /// </summary>
        public void AkariDashMark(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            var f = a.owner;
            float hw = Mathf.Max(0.3f, a.size.x * 0.5f);
            float life = a.seconds > 0f ? a.seconds : 0.22f;
            float dir = f != null ? Mathf.Sign(at.x - f.Pos.x) : 1f;
            if (dir == 0f) dir = 1f;
            AkariOwned("AkariDashMark", AddHDR(1.9f), AkariInk.FloorOrder + 6, life + 0.05f, f, (rib, u) =>
            {
                float draw = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / 0.35f));
                Vector2 from = at + new Vector2(-dir * hw, 0.05f), to = from + new Vector2(dir * 2f * hw * draw, 0f);
                Color cl = pal.main.WithA(0.9f * (0.7f + 0.3f * Mathf.Sin(u * 40f)));
                AkariInk.DashedLine(rib, from, to, 0.011f, cl, 0.14f, 0.08f, -u * 0.8f * dir);
                if (draw > 0.95f)
                {
                    Vector2 end = at + new Vector2(dir * hw, 0.05f);
                    AkariInk.Segment(rib, end + new Vector2(0f, -0.06f), end + new Vector2(0f, 0.12f), 0.014f, pal.hi.WithA(0.9f), pal.hi.WithA(0f));
                }
            });
        }

        /// <summary>
        /// The dash itself: a short aftertrail along the path (a dark wine smear and a thin phase line that the tail eats quickly), its brightest
        /// edge where it strikes (the leading end): a compact flash and a hot vertical edge.
        /// </summary>
        public void AkariDashTrail(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            float hw = Mathf.Max(0.3f, a.size.x * 0.5f), h = a.size.y > 0f ? a.size.y : 1.8f;
            float dir = a.dir.x < 0f ? -1f : 1f;
            Vector2 c = at + Vector2.up * (h * 0.55f);
            Dyn("AkariDashBack", MeshKit.Alpha, Order + 10, 0.26f, false, (rib, u) =>
            {
                float tail = KMath.Apply(Ease.InQuad, Mathf.Clamp01(u * 1.3f));
                float w = h * 0.2f * (1f - 0.6f * u);
                float x0 = Mathf.Lerp(-hw, hw, tail) * dir, x1 = hw * dir;
                Color ink = Color.Lerp(AkariInk.Ink, pal.dark, 0.5f);
                rib.Break();
                rib.Add(c + new Vector2(x0, w * 0.3f), c + new Vector2(x0, -w * 0.3f), ink.WithA(0f), ink.WithA(0f));
                rib.Add(c + new Vector2(x1, w), c + new Vector2(x1, -w), ink.WithA(0.7f * (1f - u)), ink.WithA(0.7f * (1f - u)));
            });
            Dyn("AkariDashBody", AddHDR(2.2f), Order + 12, 0.2f, false, (rib, u) =>
            {
                float tail = KMath.Apply(Ease.InQuad, Mathf.Clamp01(u * 1.2f));
                float x0 = Mathf.Lerp(-hw, hw, tail) * dir, x1 = hw * dir;
                rib.Break();
                rib.Add(c + new Vector2(x0, 0.012f), c + new Vector2(x0, -0.012f), pal.main.WithA(0f), pal.main.WithA(0f));
                rib.Add(c + new Vector2(x1, 0.016f), c + new Vector2(x1, -0.016f), pal.main.WithA(1f - u), pal.main.WithA(1f - u));
                // the strike edge: a hot vertical line at the leading end
                float eh = h * 0.42f * (1f - 0.5f * u);
                Color hot = Color.Lerp(pal.hi, Color.white, 0.4f).WithA(1f - u);
                rib.Break();
                rib.Add(c + new Vector2(x1 - dir * 0.02f, eh), c + new Vector2(x1 + dir * 0.025f, eh), hot.WithA(0f), hot.WithA(0f));
                rib.Add(c + new Vector2(x1 - dir * 0.02f, 0f), c + new Vector2(x1 + dir * 0.025f, 0f), hot, hot);
                rib.Add(c + new Vector2(x1 - dir * 0.02f, -eh), c + new Vector2(x1 + dir * 0.025f, -eh), hot.WithA(0f), hot.WithA(0f));
            });
            AkariFlash(c + new Vector2(hw * dir, 0f), 0.3f, pal, 0.08f, false);
            for (int i = 0; i < 4; i++) Petal(c + new Vector2(Random.Range(-hw, hw), Random.Range(-h * 0.3f, h * 0.3f)), new Vector2(dir * Random.Range(0.3f, 1f), Random.Range(-0.2f, 0.3f)));
        }

        /// <summary>A copy steps out of her: a dark split, a slit of light closing, a dim ring where the copy stands (copies stay dark).</summary>
        public void AkariCloneSplit(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            float s = a.owner != null ? ABody(a.owner) : 1f;
            Vector2 c = at + Vector2.up * 1.2f * s;
            Dyn("AkariCloneSplit", AddHDR(2f), Order + 28, 0.2f, false, (rib, u) =>
            {
                float w = 0.1f * s * (1f - KMath.Apply(Ease.OutExpo, u));
                float hh = 1.2f * s;
                Color cl = pal.main.WithA(0.8f * (1f - u));
                rib.Break();
                rib.Add(c + new Vector2(-w, -hh), c + new Vector2(w, -hh), cl.WithA(0f), cl.WithA(0f));
                rib.Add(c + new Vector2(-w, 0f), c + new Vector2(w, 0f), cl, cl);
                rib.Add(c + new Vector2(-w, hh), c + new Vector2(w, hh), cl.WithA(0f), cl.WithA(0f));
            });
            for (int i = 0; i < 8; i++)
                MistPuff(at + new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.2f, 1.8f)) * s, new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(-0.1f, 0.2f)),
                    AkariInk.Ink.WithA(0.6f), Random.Range(0.4f, 0.6f) * s, Random.Range(0.4f, 0.6f));
            Ring(at + Vector2.up * 0.04f, 0.1f, 0.7f, 0.04f, pal.dark.WithA(0.9f), 0.28f, false, 0.22f, 1.6f, AkariInk.FloorOrder + 4);
        }

        /// <summary>
        /// The attacking copy's wind-up (seconds = its glint): only its fan's edge lights, a thin phase-coloured arc along the frozen fan's rim
        /// (pos = the rim, dir = from the fan's pivot to it) and a small glint at the tip; the copy itself stays dark.
        /// </summary>
        public void AkariCopyEdge(Vector2 rimAt, in CueArgs a)
        {
            var pal = AkariPal(a);
            float life = Mathf.Clamp(a.seconds > 0f ? a.seconds : 0.23f, 0.1f, 0.4f);
            Vector2 d = a.dir.sqrMagnitude > 1e-6f ? a.dir : new Vector2(AFace(a) * 0.5f, 0.1f);
            float R = Mathf.Clamp(d.magnitude, 0.2f, 0.8f);
            Vector2 pivot = rimAt - d.normalized * R;
            float mid = KMath.Ang(d);
            // a plain timed effect: the copy acts on its own clock, whatever move the real Akari is in
            Dyn("AkariCopyEdge", AddHDR(2.4f), Order + 40, life, false, (rib, u) =>
            {
                float on = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u / 0.35f)) * (1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.8f) / 0.2f)));
                const int seg = 14;
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float q = i / (float)seg;
                    Vector2 dd = KMath.Dir(mid - 55f + 110f * q);
                    float k = Mathf.Sin(q * Mathf.PI);
                    Color c = Color.Lerp(pal.main, pal.hi, k).WithA(on * (0.4f + 0.6f * k));
                    rib.Add(pivot + dd * (R * 1.03f), pivot + dd * (R * 0.9f), c, c.WithA(0f));
                }
            });
            Star(rimAt, 0.26f, Color.white, pal.hi, life, 4, false, Order + 62, 0.45f);
        }

        /// <summary>A shade broken: it shatters into hard petal shards and soft petals, a flash where it was struck.</summary>
        public void AkariShadeBreak(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            AkariFlash(at, 0.4f, pal, 0.1f);
            for (int i = 0; i < 10; i++)
                Chip(at + Random.insideUnitCircle * 0.5f, Random.insideUnitCircle * 3f + Vector2.up * 1.2f, Color.Lerp(pal.main, pal.dark, Random.Range(0f, 0.5f)), Random.Range(0.06f, 0.1f), Random.Range(0.4f, 0.7f));
            PetalBurst(at, Vector2.up, 10, 2.4f);
        }

        /// <summary>
        /// A copy defeated: it breaks into dark fragments, hard ink chips and dark shards thrown out and falling, only a thin flash at the point of
        /// the blow (the copies never bloom pink).
        /// </summary>
        public void AkariCopyBreak(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            var dark = new APal { main = Color.Lerp(AkariInk.Ink, pal.dark, 0.6f), hi = pal.main, dark = AkariInk.Ink, eye = pal.eye };
            Star(at, 0.32f, Color.white, pal.main, 0.07f, 4, true, Order + 62, 0.4f);
            for (int i = 0; i < 14; i++)
                Chip(at + Random.insideUnitCircle * 0.55f + Vector2.up * Random.Range(-0.5f, 0.6f), Random.insideUnitCircle * 2.6f + Vector2.up * 1.4f,
                    Color.Lerp(AkariInk.Ink, pal.dark, Random.Range(0.2f, 0.8f)), Random.Range(0.07f, 0.13f), Random.Range(0.45f, 0.8f));
            AkariShardBurst(at, Vector2.up, 8, 2.8f, 160f, dark, 0.13f, 0.6f);
            for (int i = 0; i < 5; i++)
                MistPuff(at + Random.insideUnitCircle * 0.4f, Random.insideUnitCircle * 0.6f, AkariInk.Ink.WithA(0.55f), Random.Range(0.35f, 0.55f), Random.Range(0.35f, 0.55f));
        }

        /// <summary>A shade fading out by itself: petals lift off and drift up.</summary>
        public void AkariShadeFade(Vector2 at, in CueArgs a)
        {
            for (int i = 0; i < 6; i++) Petal(at + new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.2f, 1.9f)), new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.4f, 0.9f)), 0.04f, 1.2f);
        }

        // =========================================================================================
        //  the phase shifts and the Requiem
        // =========================================================================================
        /// <summary>
        /// The Crimson Petal shift: her plum veil is pulled into a narrow crimson pillar behind her, then unfurls into two ribbons behind her shoulders
        /// (<see cref="AkariAura.Shift"/> draws the transition on the aura itself); a thin ring and a few petals mark the floor.
        /// </summary>
        public void AkariShiftPillar(Vector2 hand, in CueArgs a)
        {
            var pal = AkariPal(a);
            var f = a.owner;
            Vector2 feet = f != null ? f.Pos : hand + Vector2.down;
            float s = f != null ? ABody(f) : 1f;
            AkariAura.Shift(f, Mathf.Max(1, AkariFight.PhaseOf(f)));
            AkariDread(f, feet, s, pal, 1);
            Ring(feet + Vector2.up * 0.04f, 0.3f, 1.8f * s, 0.08f, pal.main.WithA(0.85f), 0.5f, false, 0.22f, 2.2f, AkariInk.FloorOrder + 6);
            Star(feet + Vector2.up * 1.4f * s, 0.9f * s, Color.white, pal.main, 0.12f, 4, true, Order + 62, 0.16f);
            for (int i = 0; i < 10; i++) Petal(feet + new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(0f, 3f)) * s, new Vector2(Random.Range(-0.9f, 0.9f), Random.Range(0.4f, 1.8f)), 0.05f, 1.4f);
            AkariHanaSetPiece(f, feet + Vector2.up * 1.5f * s, pal, 1.4f, 2.8f * s, true);
        }

        /// <summary>
        /// The Demon of Petals shift: the ribbons are drawn in and two jagged fan-shaped ink flares open behind her (<see cref="AkariAura.Shift"/>);
        /// her body flashes the new phase colour and a dark ring opens on the floor.
        /// </summary>
        public void AkariShiftHalo(Vector2 hand, in CueArgs a)
        {
            var pal = AkariPal(a);
            var f = a.owner;
            float s = f != null ? ABody(f) : 1f;
            Vector2 feet = f != null ? f.Pos : hand + Vector2.down;
            AkariAura.Shift(f, Mathf.Max(2, AkariFight.PhaseOf(f)));
            AkariDread(f, feet, s, pal, 2);
            Ring(feet + Vector2.up * 0.04f, 0.3f, 2f * s, 0.1f, pal.main.WithA(0.85f), 0.5f, false, 0.22f, 2.2f, AkariInk.FloorOrder + 6);
            Dyn("AkariShiftInk", MeshKit.Alpha, AkariInk.FloorOrder + 5, 0.8f, false, (rib, u) =>
            {
                float open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / 0.3f)), fade = 1f - KMath.Apply(Ease.InQuad, u);
                AkariInk.Disc(rib, feet + Vector2.up * 0.03f, 1.6f * s * open, 0.3f * s * open, AkariInk.Ink.WithA(0.8f * fade), AkariInk.Ink.WithA(0f));
            });
            if (f != null && f.rig != null) f.rig.Flash(pal.main, 0.5f, 8f);
            AkariHanaSetPiece(f, feet + Vector2.up * 1.5f * s, pal, 1.6f, 3.1f * s, true);
        }

        /// <summary>A shift's push: a horizontal pressure wave both ways along the floor, petals blown out.</summary>
        public void AkariShiftWave(Vector2 at, in CueArgs a)
        {
            var pal = AkariPal(a);
            OrientedRing(at + Vector2.up * 1.1f, Vector2.right, 0.2f, 3.4f, 0.12f, pal.main.WithA(0.9f), 0.4f, 0.25f);
            Ring(at + Vector2.up * 0.05f, 0.4f, 3.4f, 0.1f, pal.hi.WithA(0.85f), 0.4f, false, 0.22f, 2.4f, AkariInk.FloorOrder + 6);
            for (int i = 0; i < 12; i++)
            {
                float d = i % 2 == 0 ? 1f : -1f;
                Petal(at + new Vector2(d * Random.Range(0.2f, 0.8f), Random.Range(0.2f, 2f)), new Vector2(d * Random.Range(3f, 6f), Random.Range(0f, 1f)));
            }
        }

        /// <summary>
        /// The Requiem's tell, at the ritual pose: her aura is pulled in, then the black spider-lily halo unfolds behind her (<see cref="AkariAura.Requiem"/>);
        /// her eyes and fans flare and petals rise off the floor everywhere.
        /// </summary>
        public void AkariRequiemTell(Vector2 hand, in CueArgs a)
        {
            var pal = AkariPal(a);
            var f = a.owner;
            float s = f != null ? ABody(f) : 1f;
            AkariAura.Requiem(f, true);
            if (f != null)
            {
                AkariGlintAt(f.Pos + new Vector2(f.facing * 0.1f, 1.62f) * s, 0.5f, Color.white, pal.eye, 0.5f);
                AkariFlash(FanTipOf(f, false), 0.3f, pal, 0.12f, false);
                AkariFlash(FanTipOf(f, true), 0.3f, pal, 0.12f, false);
                AkariDread(f, f.Pos, s, pal, 3);
            }
            Vector2 c = (f != null ? f.Pos : hand) + Vector2.up * 1.4f * s;
            for (int i = 0; i < 18; i++) Petal(c + new Vector2(Random.Range(-6f, 6f), Random.Range(-1.4f, -1.2f)), new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.8f, 2f)), 0.05f, 1.6f);
            GameFeel.Shake(0.2f);
            AkariHanaSetPiece(f, c, pal, 1.8f, 3.4f * s, true);
        }

        /// <summary>
        /// The Requiem's safe span (size.x = its width, the computed gap; seconds = while the storms stand): a steady pale ivory strip lying on the floor
        /// under the fighters, with short [ ] brackets at both edges. It never pulses and is alpha-blended (no bloom), and the storms keep their petals
        /// off it.
        /// </summary>
        public void AkariSafeMark(Vector2 at, in CueArgs a)
        {
            float hw = Mathf.Max(0.4f, a.size.x * 0.5f);
            float life = a.seconds > 0f ? a.seconds : 2.4f;
            AkariOwned("AkariSafe", MeshKit.Alpha, AkariInk.FloorOrder + 9, life, a.owner, (rib, u) =>
            {
                float on = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(u * life / 0.25f)) * (1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.94f) / 0.06f)));
                Vector2 c = at + Vector2.up * 0.02f;
                AkariInk.FloorStrip(rib, c, hw, 0.1f, AkariIvory.WithA(0.62f * on));
                AkariInk.FloorStrip(rib, c + Vector2.up * 0.055f, hw, 0.012f, AkariIvory.WithA(0.9f * on));
                AkariInk.Brackets(rib, c + Vector2.up * 0.02f, hw, 0.22f, 0.1f, 0.013f, AkariIvory.WithA(0.95f * on));
            });
        }
    }
}
