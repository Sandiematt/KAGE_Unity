using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The blows of Utsushi that are said again: the outline of a heavy cut that repeats behind it, the cut of a boot, a knee or a fist, and the echoes of its second phase, which
    /// hang in the air where the blade was and strike there a beat later.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>
        /// The first frame of a blow, landed or not. An ordinary cut has its trail and nothing more. A heavy one, or one of its arts, is said again by itself: the outline of the same
        /// cut, 2 frames after it, that widens and falls back as it goes. Taken from the drawn swing itself.
        /// </summary>
        public void UtsushiBlow(Fighter f)
        {
            var m = f != null ? f.move : null;
            int k = m != null ? UtsushiBlowAt(m, f.MoveTime) : -1;
            if (k < 0 || f.rig == null) return;
            var w = m.hits[k];
            bool blade = w.points[0] == HitPoint.Blade || w.points[0] == HitPoint.BladeN;
            bool strong = w.heavy || w.knockdown || w.launch, art = m.id.StartsWith(UtsushiAbilities.Fang) || m.id.StartsWith(UtsushiAbilities.Blink) || m.id.StartsWith(UtsushiAbilities.Crescent) || m.id.StartsWith("utsushi.mask");
            if (!blade) { if (strong) UtsushiPush(UtsushiSeen.Striking(f, w.points[0]), f.facing, w.level == HitLevel.Overhead ? -70f : 0f); return; }
            if (!strong && !art) return;
            UtsushiCutAgain(f, w, w.points[0] == HitPoint.BladeN);
        }

        /// <summary>The way one blade went on a blow: its middle, half its chord, how far it bulges. A thrust is a straight line along the blade.</summary>
        struct UtsushiArc { public Vector2 c, span, bow; }

        static UtsushiArc UtsushiSwingOf(Fighter f, HitWindow w, bool left)
        {
            float face = f.facing;
            Vector2 tip = UtsushiSeen.Blade(f, left, 0.95f), hilt = UtsushiSeen.Blade(f, left, 0f);
            if (w.strikeVector == StrikeVector.Thrust)
            {
                Vector2 d = (tip - hilt).sqrMagnitude > 0.01f ? (tip - hilt).normalized : new Vector2(face, 0f);
                return new UtsushiArc { c = tip - d * 0.1f, span = d * 0.95f, bow = new Vector2(-d.y, d.x) * 0.01f };
            }
            Vector2? before = UtsushiSeen.PointOn(f, left, w.from - 3f), after = UtsushiSeen.PointOn(f, left, w.from + 2f);
            if (before.HasValue && after.HasValue && (after.Value - before.Value).magnitude > 0.55f)
            {
                Vector2 a = before.Value, b = after.Value;
                Vector2 mid = (a + b) * 0.5f, out_ = tip - mid;
                // the swing passes between two drawings: never flatter than an arm's turn
                Vector2 n = new Vector2(a.y - b.y, b.x - a.x).normalized;
                if (Vector2.Dot(n, tip - hilt) < 0f) n = -n;
                float bulge = Mathf.Clamp(Vector2.Dot(out_, n), 0.16f, 0.6f);
                return new UtsushiArc { c = mid + n * bulge, span = (b - a) * 0.56f, bow = n * bulge };
            }
            bool down = w.strikeVector == StrikeVector.HighOverhead, up = w.strikeVector == StrikeVector.Upward, low = w.level == HitLevel.Low;
            if (low) return new UtsushiArc { c = tip, span = new Vector2(face * 0.72f, -0.05f), bow = new Vector2(face * 0.1f, -0.14f) };
            float s = down ? -1f : up ? 1f : left ? -1f : 1f;
            return new UtsushiArc { c = tip, span = new Vector2(face * (down || up ? 0.42f : 0.3f), 0.78f * s), bow = new Vector2(face * 0.46f, down ? 0.26f : up ? -0.26f : 0.05f) };
        }

        void UtsushiCutAgain(Fighter f, HitWindow w, bool left)
        {
            float face = f.facing;
            if (UtsushiSeen.PointOn(f, left, w.from).HasValue)
            {
                // the way the blade is drawn into the blow, from drawing to drawing
                var cut = new UtsushiSwing();
                for (int i = -10; i <= 3; i++)
                {
                    Vector2 grip = UtsushiSeen.GripOn(f, left, w.from + 0.5f * i).Value, tip = UtsushiSeen.PointOn(f, left, w.from + 0.5f * i).Value;
                    if (cut.Add(grip, tip, i / 120f)) continue;
                    cut.Clear();                                                // it turned back: the blow is what comes after
                    cut.Add(grip, tip, i / 120f);
                }
                cut.End(3 / 120f);
                const float whole = 0.24f, late = 0.03f;
                float floor = f.rig.groundY + 0.03f;
                UtsushiDyn(f, "UtsushiMirrorCut", MeshKit.Alpha, Order + 52, whole, false, (rib, u) =>
                {
                    float q = KMath.Apply(Ease.OutCubic, u);
                    cut.DrawEcho(rib, u * whole + 3 / 120f, late, new Vector2(-face * (0.08f + 0.2f * q), 0.03f * q), 0.2f, whole - late, 1.6f, floor, 0.2f, 0.75f);
                });
                return;
            }
            var s = UtsushiSwingOf(f, w, left);
            const float life = 0.26f, first = 0.03f;
            // no longer than the cut it repeats
            float reach = s.span.magnitude;
            if (reach > 0.8f) { s.span *= 0.8f / reach; s.bow *= 0.8f / reach; }
            bool thrust = w.strikeVector == StrikeVector.Thrust;
            float width = thrust ? 0.17f : 0.24f;
            UtsushiDyn(f, "UtsushiMirrorCut", MeshKit.Alpha, Order + 52, life, false, (rib, u) =>
            {
                float t = u * life;
                float q = (t - first) / (life - first), wide = 1f + 0.15f * KMath.Apply(Ease.OutCubic, Mathf.Clamp01(q));
                Vector2 on = thrust ? new Vector2(face * 0.3f * q, 0f) : Vector2.zero;
                UtsushiEchoCut(rib, s.c + on + new Vector2(-face * (0.05f + 0.12f * q), 0.02f), s.span * (1.02f * wide), s.bow * wide, width * wide, q, true, 0.75f);
            });
        }

        /// <summary>A blunt blow pushes the air: two bent strokes that run ahead of it, the second an outline. <paramref name="lean"/> tips it down for a blow from above.</summary>
        void UtsushiPush(Vector2 at, float face, float lean)
        {
            const float life = 0.26f;
            Vector2 d = KMath.Rot(new Vector2(face, 0f), lean * face), n = new(-d.y, d.x);
            Dyn("UtsushiPush", MeshKit.Alpha, Order + 20, life, false, (rib, u) =>
            {
                float q2 = (u - 0.3f) / 0.7f;
                if (q2 > 0f) UtsushiEchoCut(rib, at + d * (0.1f + 0.3f * KMath.Apply(Ease.OutCubic, q2)), n * 0.36f, d * 0.16f, 0.08f, q2, true, 0.55f);
                UtsushiEchoCut(rib, at + d * (0.12f + 0.34f * KMath.Apply(Ease.OutCubic, u)), n * 0.3f, d * 0.14f, 0.09f, u);
            });
        }

        /// <summary>
        /// The cut of a boot, a knee, a fist or the brow, let go three frames before it lands: painted along the drawn limb's own path as the blades' cuts are, slimmer, with its outline
        /// behind it. Ends with the blow, or at once when the move is broken off.
        /// </summary>
        public void UtsushiLimb(Fighter f)
        {
            var m = f != null ? f.move : null;
            int k = m != null ? UtsushiNextBlow(m, f.MoveTime - 1f) : -1;
            if (k < 0 || f.rig == null) return;
            var w = m.hits[k];
            var point = w.points[0];
            if (point == HitPoint.Blade || point == HitPoint.BladeN) return;
            float life = UtsushiLasting(m), face = f.facing, floor = f.rig.groundY + 0.03f;
            var cut = new UtsushiSwing();
            UtsushiTrack(f, 0.13f + UtsushiEchoDelay, "UtsushiLimbCut", MeshKit.Alpha, Order + 40, life, (rib, u) =>
            {
                float now = u * life;
                bool on = f != null && f.rig != null && f.state == FState.Attack && f.move == m && f.MoveTime <= w.to + 1f;
                if (on) cut.Add(UtsushiSeen.Joint(f, point), UtsushiSeen.Strung(f, point), now);
                else cut.End(now);
                cut.DrawEcho(rib, now, UtsushiEchoDelay, new Vector2(-face * UtsushiEchoSetBack, 0f), 0.12f, 0.13f, 1.6f, floor, 0.1f, 0.45f);
                cut.Draw(rib, rib, now, 0.12f, 0.13f, 1.6f, floor, 0.1f, 0f);
                return on || cut.Count > 1 && now - cut.LastTime < 0.13f + UtsushiEchoDelay;
            });
        }

        // =========================================================================================== the echoes that strike

        /// <summary>The live hazard of <paramref name="f"/> that a cue at <paramref name="at"/> belongs to.</summary>
        static Hazard UtsushiEchoAt(Fighter f, Vector2 at)
        {
            if (f == null || f.ctx == null) return null;
            Hazard best = null;
            foreach (var h in f.ctx.Hazards)
                if (h != null && h.Owner == f && h.Alive && (best == null || Mathf.Abs(h.Centre.x - at.x) < Mathf.Abs(best.Centre.x - at.x))) best = h;
            return best;
        }

        /// <summary>How an echo lies in its box: level through it, along the floor, or down from overhead. It fills the box it hits.</summary>
        static UtsushiArc UtsushiEchoShape(int kind, Vector2 ground, Vector2 size, float face)
        {
            Vector2 c = ground + Vector2.up * (size.y * 0.5f);
            float w = size.x, h = size.y;
            if (kind == 1) return new UtsushiArc { c = ground + new Vector2(face * 0.04f, 0.07f), span = new Vector2(face * w * 0.5f, 0.05f), bow = new Vector2(0f, -0.2f) };
            if (kind == 2) return new UtsushiArc { c = c + new Vector2(face * w * 0.45f, h * 0.17f), span = new Vector2(face * w * 0.36f, -h * 0.47f), bow = new Vector2(face * w * 0.5f, h * 0.17f) };
            return new UtsushiArc { c = c + new Vector2(face * w * 0.46f, 0f), span = new Vector2(-face * w * 0.12f, h * 0.47f), bow = new Vector2(face * w * 0.72f, 0f) };
        }

        /// <summary>
        /// An echo hangs where the blade was: a small outline of the cut at the height where it will strike, which fills from the tail to the head while the beat runs out, and flat on the
        /// floor a line as wide as the blow, which closes from both ends in the same time. All on the hazard's own clock: full and closed is the moment to be gone. The low echo has only the
        /// floor. When its owner is struck out of the move it falls apart into threads.
        /// </summary>
        void UtsushiEchoMark(Fighter f, Vector2 at, int kind)
        {
            var h = UtsushiEchoAt(f, at);
            if (h == null) return;
            Vector2 size = h.Def.size, ground = new(h.Centre.x, h.Centre.y - size.y * 0.5f);
            float face = f.facing, life = h.TelegraphFrames / 60f * 3f + 1.2f, brokeAt = -1f, was = 0f;
            var s = UtsushiEchoShape(kind, ground, size, face);
            float width = kind == 1 ? 0.1f : 0.13f, seed = Random.value;
            if (kind != 1)
            {
                // two fifths of the cut that will come, in the middle of the blow
                Vector2 middle = ground + Vector2.up * (kind == 2 ? 1.35f : 1.05f);
                s = new UtsushiArc { c = middle + new Vector2(face * 0.16f, 0f), span = s.span * 0.42f, bow = s.bow * 0.36f };
            }
            UtsushiTrack(f, 0.3f, "UtsushiEchoHangs", MeshKit.Alpha, Order + 6, life, (rib, u) =>
            {
                float now = u * life;
                if (brokeAt < 0f)
                {
                    bool up = h != null && h.Alive && h.Phase == HazardPhase.Telegraph && !UtsushiStruck(f);
                    if (up) was = Mathf.Clamp01(h.Age / (float)Mathf.Max(1, h.TelegraphFrames));
                    else if (h != null && h.Struck || was > 0.94f) return false;       // it has struck: the strike's own cue draws that
                    else brokeAt = now;
                }
                if (brokeAt >= 0f)
                {
                    float q = (now - brokeAt) / 0.3f;
                    if (q >= 1f) return false;
                    UtsushiEchoRest(rib, s, q, seed, ground.y);
                    return true;
                }
                UtsushiBlowLine(rib, ground, size.x * 0.5f, was);
                UtsushiHungCut(rib, s, width, was, now, kind != 1);
                return true;
            });
        }

        /// <summary>How wide a blow will be, flat on the floor: an end mark to each side, and a line between them that closes from both ends as <paramref name="q"/> runs to 1.</summary>
        static void UtsushiBlowLine(Ribbon rib, Vector2 ground, float half, float q)
        {
            float shown = Mathf.Clamp01(q * 8f), y = ground.y + 0.03f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 end = new(ground.x + s * half * shown, y), inner = new(ground.x + s * half * (1f - q) * shown, y);
                Kite(rib, end, new Vector2(-s, 0f), -0.05f, 0.16f, 0.024f, UtsushiVoid, 0.012f);
                Kite(rib, end, new Vector2(-s, 0f), -0.05f, 0.16f, 0.024f, UtsushiEcho);
                UtsushiCord(rib, end, inner, 0.008f, q > 0.8f ? UtsushiPearl : UtsushiEchoDeep);
            }
        }

        /// <summary>The hanging echo at <paramref name="q"/> of its beat: outline, the part that has filled, a pearl edge at the front of it, and two short threads that hold it up.</summary>
        static void UtsushiHungCut(Ribbon rib, in UtsushiArc s, float width, float q, float now, bool held)
        {
            float shown = Mathf.Clamp01(q * 7f), breathe = 0.006f * Mathf.Sin(now * 9f), full = q > 0.8f ? (q - 0.8f) / 0.2f : 0f;
            const int seg = 30;
            float filled = KMath.Apply(Ease.InQuad, q);
            Vector2 c = s.c, span = s.span, bow = s.bow;
            Vector2 At(float t) { float k = t * 2f - 1f; return c + span * k - bow * (k * k); }
            Vector2 In(float t)
            {
                Vector2 way = span - bow * (2f * (t * 2f - 1f)), n = new Vector2(-way.y, way.x).normalized;
                return Vector2.Dot(n, bow) > 0f ? -n : n;
            }
            float W(float t) => width * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI)), 0.8f) + breathe;
            for (int k = 0; k < 2 && held; k++)
            {
                Vector2 tied = At(0.3f + 0.4f * k);
                UtsushiHungCord(rib, tied + new Vector2(0.05f * (k * 2 - 1), 0.42f), tied + new Vector2(0.03f * Mathf.Sin(now * 5f + k), 0.2f), tied, 1f - shown, 1f, 0.006f, UtsushiEchoDeep, 0f);
            }
            // the dark of it, so it reads on any stage
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                float t = shown * i / seg;
                Vector2 n = In(t), p = At(t);
                rib.Add(p - n * 0.014f, p + n * (W(t) + 0.016f), UtsushiVoid.WithA(0.62f), UtsushiVoid.WithA(0.62f));
            }
            rib.Break();
            // filled so far
            if (filled > 0.02f)
            {
                for (int layer = 0; layer < 2; layer++)
                {
                    rib.Break();
                    for (int i = 0; i <= seg; i++)
                    {
                        float t = shown * filled * i / seg;
                        Vector2 n = In(t), p = At(t);
                        float w = W(t);
                        Color col = layer == 0 ? Color.Lerp(UtsushiEchoDeep, UtsushiEcho, full) : UtsushiVelvet;
                        rib.Add(p + n * (layer == 0 ? 0f : 0.62f * w), p + n * w, col, col);
                    }
                    rib.Break();
                }
                Vector2 front = At(shown * filled), across = In(shown * filled);
                float wide = W(shown * filled);
                UtsushiCord(rib, front - across * 0.03f, front + across * (wide + 0.03f), 0.008f, UtsushiPearl);
            }
            // both edges
            for (int side = 0; side < 2; side++)
            {
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float t = shown * i / seg, half = Mathf.Min(0.007f + 0.004f * full, W(t) * 0.5f);
                    Vector2 n = In(t), p = At(t) + n * (side * W(t));
                    Color col = side == 0 && full > 0f ? UtsushiPearl : UtsushiEcho;
                    rib.Add(p + n * half, p - n * half, col, col);
                }
                rib.Break();
            }
        }

        /// <summary>An echo that never came: its outline drops as six threads.</summary>
        static void UtsushiEchoRest(Ribbon rib, in UtsushiArc s, float q, float seed, float floor)
        {
            for (int k = 0; k < 6; k++)
            {
                float t = (k + 0.5f) / 6f * 2f - 1f, r = Hash(k, seed);
                Vector2 p = s.c + s.span * t - s.bow * (t * t) + Vector2.down * (1.1f * q * q * (0.7f + 0.6f * r));
                if (p.y < floor + 0.02f) p.y = floor + 0.02f;
                Vector2 d = KMath.Rot((s.span - s.bow * (2f * t)).normalized, 70f * q * (r - 0.5f)) * (s.span.magnitude * 0.15f * (1f - q));
                UtsushiHungCord(rib, p - d, p + new Vector2(-d.y, d.x) * (0.8f * q), p + d, 0f, 1f, 0.006f * (1f - 0.7f * q), UtsushiEchoDeep);
            }
        }

        /// <summary>The echo strikes: the outline is a cut for a moment, whole, with a pearl edge, over the very box it hits, and once more as an outline after it.</summary>
        void UtsushiEchoStrike(Fighter f, Vector2 at, int kind)
        {
            var h = UtsushiEchoAt(f, at);
            Vector2 size = h != null ? h.Def.size : kind == 1 ? new Vector2(1.7f, 0.4f) : new Vector2(1.3f, 1.5f), ground = h != null ? new Vector2(h.Centre.x, h.Centre.y - size.y * 0.5f) : at;
            float face = f.facing, width = kind == 1 ? 0.17f : 0.34f;
            var s = UtsushiEchoShape(kind, ground, size, face);
            const float life = 0.34f;
            UtsushiDyn(f, "UtsushiEchoStrikes", MeshKit.Alpha, Order + 48, life, false, (rib, u) =>
            {
                float t = u * life;
                UtsushiEchoCut(rib, s.c + new Vector2(-face * 0.16f, 0.02f), s.span * 1.12f, s.bow * 1.1f, width, (t - UtsushiEchoDelay) / (life - UtsushiEchoDelay), true, 0.5f);
                UtsushiEchoCut(rib, s.c, s.span, s.bow, width, t / 0.24f);
            });
            Vector2 edge = s.c;
            MotifGlint(edge, 0.3f, UtsushiEchoDeep.WithA(0.9f), UtsushiPearl, 0.09f, 1.9f, kind == 1 ? 0f : 78f);
            for (int i = 0; i < 4; i++) Spark(edge, new Vector2(face * Random.Range(2f, 5f), Random.Range(-2f, 2.5f)), UtsushiEchoDeep, 0.022f, 0.2f);
            GameFeel.Shake(0.05f);
        }
    }
}
