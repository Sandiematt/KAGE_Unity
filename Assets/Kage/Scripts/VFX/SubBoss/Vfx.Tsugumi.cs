using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Tsugumi, the Memory Courier (Act II sub-boss I): <b>sealed glass</b> (docs/act2-subbosses-vfx.md). She carries stored memories sealed in glass, and has delivered ten
    /// thousand lives and kept none. Her light is the light of the soul vials on her hat. What gathers is glass, what cuts is a razor with teeth, and what is hit breaks.
    /// This file: her colours, the tell and the opening of a blow, Courier's Fan, contacts and guards, and what hangs about her between moves. The flat pieces are in
    /// Vfx.TsugumiShapes.cs, the cuts of her knives in Vfx.TsugumiKnives.cs. Everything stands on her drawing (<see cref="TsugumiPlaces"/>) and runs on her move's clock.
    /// </summary>
    public partial class Vfx
    {
        public static readonly Color TsugumiGlintCore = TsugumiPalette.Hot;      // porcelain, the glass's hot core
        public static readonly Color TsugumiGlint = TsugumiPalette.Eye;          // soul-vial pink, lit
        public static readonly Color TsugumiGlintDeep = TsugumiPalette.Accent;   // soul-vial pink
        public static readonly Color TsugumiSpark = TsugumiPalette.RoseGold;     // her rose-gold filigree (sparks burn at 2.6: drawn at under half alpha)
        public static readonly Color TsugumiSmoke = KMath.Hex("#7A4A5C").WithA(0.45f); // wine silk gone to ash: mid-value, so it reads on dark and light stages
        /// <summary>Her rose-gold filigree at mid value, so it stays rose-gold when added (the pale #D4A188 burns white at HDR strength).</summary>
        public static readonly Color TsugumiRoseGlow = KMath.Hex("#C98E6E");

        const float KunaiTrailLength = 1.15f;    // stays below the 1.8 m spacing of the closest throws

        // =========================================================================================== the tell of a blow

        /// <summary>
        /// The tell of a move: her cut diamond opens on whatever strikes next, a knife, a knee, a heel, turns, and goes out three frames before the blow. Every later blow of the move
        /// gets its own, at most 14 frames ahead. The height is told too: over an <see cref="HitLevel.Overhead"/> the diamond is half as large again and stands above the
        /// knives, and for a <see cref="HitLevel.Low"/> blow a line is scored along the deck in front of her. A heavy blow draws splinters in round the place
        /// that strikes (<see cref="TsugumiGather"/>). All of it comes from the move's own windows, so it can't say anything the move doesn't do.
        /// </summary>
        public void TsugumiTell(Fighter f, float size = 0.26f, bool gather = true)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null) return;
            float now = f.MoveTime, free = now;
            var blows = new List<Tell>(4);
            foreach (var w in m.hits)
            {
                if (w.from - 3f <= free) continue;
                blows.Add(new Tell { at = TsugumiPlaces.Strikes(f, m, w), from = Mathf.Max(free, w.from - (blows.Count == 0 ? 40f : 14f)), to = w.from - 3f, level = w.level });
                if (gather && w.heavy && w.from - now > 9f) TsugumiGatherAt(f, blows[blows.Count - 1].at, Mathf.Max(now, w.from - 20f), w.from - 2f);
                free = w.to + 1f;
            }
            if (blows.Count == 0) return;
            GlassTrack("TsugumiKnifeGlint", Order + 63, (m.total + 6) / 60f, (rib, hot, u) =>
            {
                if (!TsugumiPlaces.Playing(f, m)) return false;
                float t = f.MoveTime;
                if (t >= blows[blows.Count - 1].to) return false;
                foreach (var blow in blows)
                {
                    if (t < blow.from || t >= blow.to) continue;
                    float q = (t - blow.from) / (blow.to - blow.from), open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(q / 0.3f)), shut = 1f - KMath.Apply(Ease.InCubic, Mathf.Clamp01((q - 0.5f) / 0.5f));
                    bool over = blow.level == HitLevel.Overhead;
                    DiamondGlint(rib, hot, blow.at.At(f), size * (over ? 1.6f : 1f) * open * shut, over ? 45f * q : 12f + 62f * q, shut);
                    if (blow.level != HitLevel.Low) continue;
                    // along the deck, from her foot to as far as a low blow of hers gets
                    Vector2 foot = new(f.Pos.x + f.facing * 0.2f, TsugumiPlaces.Floor(f) + 0.02f);
                    RazorLine(rib, hot, foot, foot + new Vector2(f.facing * 1.1f * KMath.Apply(Ease.OutCubic, q), 0f), 0.02f * (0.5f + 0.5f * q), 0.8f, 0.45f * q);
                }
                return true;
            }, 2.6f);
        }

        void TsugumiGatherAt(Fighter f, TsugumiPlaces.Spot spot, float from, float to) => TsugumiGather(f, () => spot.At(f), from, to, 8, 0.8f, 0.28f);

        struct Tell { public TsugumiPlaces.Spot at; public float from, to; public HitLevel level; }

        /// <summary>The tell of a knife move (<see cref="TsugumiTell"/>), larger for a <paramref name="heavy"/> one.</summary>
        public void TsugumiKnifeGlint(Fighter f, Vector2 pos, bool heavy) => TsugumiTell(f, heavy ? 0.36f : 0.28f);

        /// <summary>The diamond alone, on <paramref name="which"/> knife between two frames of her move.</summary>
        void TsugumiGlintOn(Fighter f, TsugumiPlaces.Knife which, float from, float to, float size)
        {
            var m = f.move;
            GlassTrack("TsugumiKnifeGlint", Order + 63, (m.total + 6) / 60f, (rib, hot, u) =>
            {
                if (!TsugumiPlaces.Playing(f, m)) return false;
                float q = (f.MoveTime - from) / (to - from);
                if (q >= 1f) return false;
                if (q > 0f) DiamondGlint(rib, hot, TsugumiPlaces.On(f, which, 0.86f), size * Mathf.Sin(Mathf.Pow(q, 0.6f) * Mathf.PI), 12f + 62f * q, 1f - q);
                return true;
            }, 2.6f);
        }

        /// <summary>The window of her move that has just opened or is open, or null.</summary>
        static HitWindow Opening(Fighter f)
        {
            if (f == null || f.move == null) return null;
            HitWindow found = null;
            foreach (var w in f.move.hits) if (f.moveFrame >= w.from - 1 && f.moveFrame <= w.to) found = w;
            return found;
        }

        /// <summary>
        /// A blow opens. A knife leaves a break in the air where it strikes (<see cref="TsugumiPrismCut"/>), both of them one each. A knee, a heel, an elbow pushes broken glass
        /// ahead of it (<see cref="TsugumiShove"/>). A low one scores the deck.
        /// </summary>
        public void TsugumiCut(Fighter f, float size = 1f)
        {
            var w = Opening(f);
            if (w == null || f.rig == null) return;
            TsugumiPlaces.Now(f);
            if (w.heavy) size *= 1.25f;
            TsugumiPlaces.Knives(f, f.move, w, out bool far, out bool near);
            if (far) TsugumiPrismCut(f, w, TsugumiPlaces.Knife.Far, size * (near ? 0.8f : 1f));
            if (near) TsugumiPrismCut(f, w, TsugumiPlaces.Knife.Near, size * (far ? 0.8f : 1f));
            if (!far && !near)
            {
                Vector2 way = w.launch ? new Vector2(f.facing * 0.35f, 1f) : w.strikeVector == StrikeVector.Low ? new Vector2(f.facing, -0.35f) : new Vector2(f.facing, 0.05f);
                TsugumiShove(TsugumiPlaces.Strikes(f, f.move, w).At(f), way, 0.85f * size, TsugumiPlaces.Floor(f));
            }
            if (w.level == HitLevel.Low) TsugumiScore(f, size);
        }

        /// <summary>
        /// Splinters come out of the air round a place on her and close on it, points first, slow and then all at once: a blow is being loaded. They reach it on frame <paramref name="to"/>
        /// and are gone; when the move is cut short they go out where they are.
        /// </summary>
        void TsugumiGather(Fighter f, System.Func<Vector2> at, float from, float to, int n, float radius, float size, string name = "TsugumiGather")
        {
            var m = f.move;
            float seed = Random.Range(0f, 50f), floor = TsugumiPlaces.Floor(f) + 0.03f;
            Track(name, MeshKit.Alpha, Order + 58, (m.total + 6) / 60f, (rib, u) =>
            {
                if (!TsugumiPlaces.Playing(f, m)) return false;
                float t = f.MoveTime;
                if (t >= to) return false;
                Vector2 c = at();
                for (int i = 0; i < n; i++)
                {
                    float late = 0.35f * Hash(i, seed), q = Mathf.Clamp01(((t - from) / Mathf.Max(1f, to - from) - late) / (1f - late));
                    if (q <= 0f) continue;
                    float e = KMath.Apply(Ease.InCubic, q), turn = i % 2 == 0 ? 1f : -1f;
                    float a = i * 360f / n + 40f * Hash(i * 3, seed) + turn * 95f * e, r = radius * (0.7f + 0.5f * Hash(i * 5, seed)) * (1f - e);
                    Vector2 p = c + KMath.Dir(a) * r, way = KMath.Dir(a + turn * Mathf.Lerp(70f, 12f, e));
                    float len = size * Mathf.Lerp(0.4f, 1.25f, q) * Mathf.Clamp01(q * 6f) * Mathf.Clamp01((1f - q) * 7f);
                    Vector2 tail = p + way * len;
                    if (p.y <= floor && tail.y <= floor) continue;
                    Splinter(rib, rib, TsugumiPlaces.OnDeck(tail, p, floor), TsugumiPlaces.OnDeck(p, tail, floor), size * 0.16f * Mathf.Clamp01(q * 6f), Mathf.Sin(t * 0.35f + i * 1.9f), GlassEdge, 0.5f);
                }
                return true;
            });
        }

        // =========================================================================================== Courier's Fan

        /// <summary>
        /// Courier's Fan, from its tell: as many glass letters as she has knives to throw open like a hand of cards over the hand that throws. The next one swings
        /// down to where it will fly and a cut diamond builds in the hand; on the release frame it is gone and the kunai flies. How many are left can be counted, and the hand's
        /// height is the throw's. The releases come from the move (<see cref="MoveDef.projectileFrame"/>, <see cref="MoveDef.extraThrows"/>).
        /// </summary>
        public void TsugumiFanGlint(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null) return;
            var releases = new List<Vector3>(4);            // the frame, and where the knife leaves
            if (m.projectile != null && m.projectileFrame > f.MoveTime) releases.Add(new Vector3(m.projectileFrame, m.projectileFrom.x, m.projectileFrom.y));
            foreach (var t in m.extraThrows) if (!t.back && t.frame > f.MoveTime) releases.Add(new Vector3(t.frame, t.from.x, t.from.y));
            if (releases.Count == 0) return;
            releases.Sort((a, b) => a.x < b.x ? -1 : a.x > b.x ? 1 : 0);
            var hands = new TsugumiPlaces.Knife[releases.Count];
            for (int i = 0; i < hands.Length; i++) hands[i] = TsugumiPlaces.Throws(f, m, (int)releases[i].x, new Vector2(releases[i].y, releases[i].z));
            float start = f.MoveTime, life = (m.total + 6) / 60f;
            int Next(float t)
            {
                int i = 0;
                while (i < releases.Count && t >= releases[i].x) i++;
                return i;
            }
            // how far the next throw has come, 0 to 1
            float Ripe(int i, float t)
            {
                float from = i == 0 ? start : Mathf.Max(releases[i - 1].x + 1f, releases[i].x - 13f);
                return Mathf.Clamp01((t - from) / Mathf.Max(1f, releases[i].x - 1f - from));
            }
            Track("TsugumiFanCards", MeshKit.Alpha, Order + 60, life, (rib, u) =>
            {
                if (!TsugumiPlaces.Playing(f, m)) return false;
                float t = f.MoveTime;
                int next = Next(t);
                if (next >= releases.Count) return false;
                float ripe = Ripe(next, t), open = KMath.Apply(Ease.OutBack, Mathf.Clamp01((t - start) / 9f));
                Vector2 hand = TsugumiPlaces.Hand(f, hands[next]);
                for (int i = releases.Count - 1; i >= next; i--)
                {
                    int place = i - next;
                    float angle = 62f + 24f * place * open - 62f * KMath.Apply(Ease.InCubic, ripe) * (place == 0 ? 1f : 0.16f);
                    Vector2 d = KMath.Dir(angle);
                    d.x *= f.facing;
                    float len = (place == 0 ? 0.52f + 0.1f * ripe : 0.44f) * open;
                    Splinter(rib, rib, hand + d * 0.1f, hand + d * (0.1f + len), 0.04f, place == 0 ? 0.9f : -0.4f + 0.3f * place, 0.014f, 0.42f);
                }
                return true;
            });
            GlassTrack("TsugumiFanGlint", Order + 63, life, (rib, hot, u) =>
            {
                if (!TsugumiPlaces.Playing(f, m)) return false;
                float t = f.MoveTime;
                int next = Next(t);
                if (next >= releases.Count) return false;
                float ripe = Ripe(next, t), k = ripe * ripe;
                if (k > 0.02f) DiamondGlint(rib, hot, TsugumiPlaces.Hand(f, hands[next]), Mathf.Lerp(0.08f, 0.3f, k), 14f + 50f * k, k);
                return true;
            }, 2.6f);
        }

        /// <summary>
        /// A thrown kunai's trail: a razor line behind the grip, never longer than the way flown, with teeth of glass along its lower side that break off and drop behind. A
        /// <see cref="HitLevel.Low"/> kunai also scores the deck under it. It follows the knife whichever way it flies, and once the knife is gone it is eaten in five frames.
        /// </summary>
        public void TsugumiKunaiTrail(Vector2 pos, in CueArgs a)
        {
            var follow = a.follow;
            if (follow == null) return;
            var proj = follow.GetComponent<Projectile>();
            bool low = proj != null && proj.Def != null && proj.Def.hit != null && proj.Def.hit.level == HitLevel.Low;
            float travel = a.dir.x < 0f ? -1f : 1f;
            float floor = (a.owner != null && a.owner.rig != null ? a.owner.rig.groundY : 0f) + 0.02f;
            float life = Mathf.Max(0.25f, a.seconds) + 0.3f, seed = Random.Range(0f, 50f);
            Vector2 head = pos, way = new(travel, 0f);
            float flown = 0f, lost = -1f;
            const float Eaten = 5f / 60f;
            GlassTrack("TsugumiKunaiTrail", Order + 28, life, (rib, hot, u) =>
            {
                float now = u * life;
                if (follow != null)
                {
                    Vector2 p = follow.position;
                    if (rib != null)
                    {
                        Vector2 step = p - head;
                        flown += step.magnitude;
                        if (step.sqrMagnitude > 1e-5f) way = step.normalized;
                        head = p;
                    }
                }
                else if (lost < 0f) lost = now;
                float gone = lost < 0f ? 0f : (now - lost) / Eaten;
                if (gone >= 1f) return false;
                Vector2 grip = head - way * 0.15f, down = new Vector2(way.y, -way.x) * (way.x < 0f ? -1f : 1f);
                float len = Mathf.Min(KunaiTrailLength, flown);
                if (len < 0.05f) return true;
                Vector2 tail = grip - way * len, front = Vector2.Lerp(grip, tail, gone);
                RazorLine(rib, hot, tail, front, 0.028f, 0.86f, 0.5f);
                if (rib != null)
                {
                    // teeth at fixed places along the flight, so they stay where they were cut and the knife leaves them behind
                    const float Pitch = 0.13f;
                    int newest = Mathf.FloorToInt((flown - 0.1f) / Pitch);
                    for (int i = 0; i < 8; i++)
                    {
                        int k = newest - i;
                        float back = flown - k * Pitch;
                        if (k < 0 || back > len) break;
                        float age = Mathf.Clamp01(back / KunaiTrailLength + gone), tall = (0.045f + 0.05f * Hash(k, seed)) * (1f - age * age);
                        Vector2 root = grip - way * back + down * (0.012f + 0.16f * age * age);
                        Splinter(rib, rib, root + way * (0.05f * (1f - age)), root - way * (0.12f * (1f - 0.6f * age)) + down * tall, 0.022f * (1f - age), k % 2 == 0 ? 0.8f : -0.8f, 0.011f, 0.35f);
                    }
                }
                if (low) RazorLine(rib, hot, new Vector2(tail.x - way.x * len * 0.3f, floor), new Vector2(front.x + way.x * 0.2f, floor), 0.016f, 0.9f, 0.4f);
                return true;
            });
        }

        // =========================================================================================== contact & guard

        /// <summary>
        /// A burst of splinters from <paramref name="p"/>: one long on along <paramref name="dir"/>, one short back, the rest across at uneven angles. Each shoots out in two frames and then
        /// its root runs after its point, so the burst opens from the middle and flies apart. On real time, so it blooms through the hit-stop.
        /// </summary>
        void GlassStar(string name, Vector2 p, Vector2 dir, float size, int n, float life, float wide = 72f, int order = Order + 58, bool unscaled = true, float floor = -1000f)
        {
            p.y = Mathf.Max(p.y, floor + 0.06f);
            float a = dir.sqrMagnitude > 1e-6f ? KMath.Ang(dir) : 0f;
            var ang = new float[n]; var reach = new float[n]; var half = new float[n]; var turn = new float[n];
            for (int i = 0; i < n; i++)
            {
                bool lead = i == 0, back = i == 1 || i % 5 == 4;
                ang[i] = lead ? a : i == 1 ? a + 180f : a + (i % 2 == 0 ? 1f : -1f) * Random.Range(wide * 0.3f, wide) + (back ? 180f : 0f);
                reach[i] = size * (lead ? 1f : i == 1 ? 0.42f : back ? Random.Range(0.25f, 0.4f) : Random.Range(0.38f, 0.68f));
                half[i] = size * (lead ? 0.085f : Random.Range(0.045f, 0.07f));
                // one that points at the deck ends on it
                float down = -KMath.Dir(ang[i]).y;
                if (down > 0.05f) reach[i] = Mathf.Min(reach[i], (p.y - floor) / down);
                turn[i] = Random.Range(0.35f, 1f) * (i % 2 == 0 ? 1f : -1f);
            }
            Glass(name, order, life, unscaled, (rib, hot, u) =>
            {
                float head = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.4f + u / 0.4f)), root = 0.05f + 0.95f * Mathf.Pow(Mathf.Clamp01((u - 0.14f) / 0.86f), 1.5f), thin = 1f - u * u;
                for (int i = 0; i < n; i++)
                {
                    Vector2 d = KMath.Dir(ang[i]);
                    Splinter(rib, hot, p + d * (reach[i] * root), p + d * (reach[i] * Mathf.Max(root, head)), half[i] * thin, turn[i], GlassEdge, 0.28f, 1f - u);
                }
                // the flash: her diamond, three frames
                if (u < 0.34f) DiamondGlint(rib, hot, p, size * 0.4f * (1f - u / 0.34f), a + 45f, 1f);
            }, 2.6f);
        }

        /// <summary>
        /// A kunai, knife or heel landed: a small burst of splinters along the blow and rose-gold sparks. A heavy hit is half as large again and breaks a vial on the
        /// target (<see cref="TsugumiVialBurst"/>), its shards falling to <paramref name="floorY"/> (by default a body's height below the contact).
        /// </summary>
        public void TsugumiNick(Vector2 p, Vector2 dir, bool heavy, float floorY = float.NaN)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            float floor = float.IsNaN(floorY) ? p.y - 1.1f : floorY;
            GlassStar("TsugumiNick", p, d, heavy ? 0.76f : 0.5f, heavy ? 9 : 6, heavy ? 13f / 60f : 9f / 60f, 72f, Order + 58, true, floor);
            float ang = KMath.Ang(d);
            for (int i = 0; i < (heavy ? 8 : 4); i++)
                Spark(p, KMath.Dir(ang + Random.Range(-32f, 32f)) * Random.Range(3f, heavy ? 8f : 6f), TsugumiSpark.WithA(0.5f), 0.024f, Random.Range(0.16f, 0.26f));
            if (heavy) TsugumiVialBurst(p, d, floor);
            else GlassSpray("TsugumiNickChips", p, d, 3, 40f, 1.4f, 2.6f, 0.05f, 0.42f, floor, true);
        }

        /// <summary>A kunai or knife was guarded: two splinters run out along the guard, a short one comes back, and rose-gold sparks with them. Nothing breaks.</summary>
        public void TsugumiGuardFlick(Vector2 p, Vector2 dir)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right, n = new(-d.y, d.x);
            float tilt = Random.Range(-9f, 9f);
            Glass("TsugumiGuardFlick", Order + 58, 8f / 60f, true, (rib, hot, u) =>
            {
                float head = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.4f + u / 0.4f)), root = 0.06f + 0.94f * Mathf.Pow(u, 1.6f), thin = 1f - u * u;
                Vector2 up = KMath.Rot(n, tilt), down = KMath.Rot(-n, -tilt * 0.6f), back = KMath.Rot(-d, tilt * 2f);
                Splinter(rib, hot, p + up * (0.5f * root), p + up * (0.5f * Mathf.Max(root, head)), 0.036f * thin, 0.8f, GlassEdge, 0.3f, 1f - u);
                Splinter(rib, hot, p + down * (0.4f * root), p + down * (0.4f * Mathf.Max(root, head)), 0.032f * thin, -0.8f, GlassEdge, 0.3f, 1f - u);
                Splinter(rib, hot, p + back * (0.26f * root), p + back * (0.26f * Mathf.Max(root, head)), 0.028f * thin, 0.5f, GlassEdge, 0.3f, 1f - u);
            }, 2.6f);
            float a = KMath.Ang(-d);
            for (int i = 0; i < 6; i++)
                Spark(p, KMath.Dir(a + Random.Range(-64f, 64f)) * Random.Range(2.5f, 5.5f), TsugumiSpark.WithA(0.55f), 0.022f, Random.Range(0.14f, 0.24f));
        }

        // =========================================================================================== presence

        /// <summary>
        /// Between moves: nothing in Delivery. In Return to Sender the cracked vials on her hat lose a splinter now and then, which drifts up and turns once in the light,
        /// or one of them flares.
        /// </summary>
        public void TsugumiAura(Fighter f, int level)
        {
            if (level < 1 || f == null || f.rig == null || f.Vanished || TsugumiPlaces.Reels(f) || Random.value > 0.5f) return;
            TsugumiPlaces.Vials(f, out var front, out var back);
            Vector2 vial = Random.value < 0.5f ? front : back;
            if (Random.value < 0.35f)
            {
                Fleeting("TsugumiVialFlare", MeshKit.Alpha, Order + 40, 0.2f, false, (rib, u) => DiamondGlint(rib, null, vial, 0.15f * Mathf.Sin(u * Mathf.PI), 14f + 40f * u, 0f));
                return;
            }
            Vector2 v = new(-f.facing * Random.Range(0.1f, 0.3f), Random.Range(0.35f, 0.6f));
            var shape = RandomFacet();
            float rot = Random.Range(0f, 360f), size = Random.Range(0.035f, 0.055f);
            Fleeting("TsugumiLooseGlass", MeshKit.Alpha, Order + 40, 0.75f, false, (rib, u) =>
                Fragment(rib, rib, vial + v * (0.75f * KMath.Apply(Ease.OutQuad, u)), rot + 140f * u, 1.2f + 5f * u, size * Mathf.Sin(Mathf.Pow(u, 0.6f) * Mathf.PI), shape, 0.012f));
        }
    }

    /// <summary>
    /// Tsugumi's combat look: the cuts of both knives and the smear of a limb along the way they were drawn (<see cref="TsugumiKnifeTrail"/>), splinters where a blow lands or is
    /// guarded, and a broken vial under a heavy one.
    /// </summary>
    public sealed class TsugumiLook : CombatLook
    {
        sealed class Quiet : WeaponTrail
        {
            public override void Tick(bool emit, Vector2 inner, Vector2 outer) { }
            public override void Dispose() { }
        }

        public override bool SpriteTrail => true;

        /// <summary>One trail draws all that strikes, so the other slots stay quiet.</summary>
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) =>
            slot == TrailSlot.Blade ? new TsugumiKnifeTrail(parent, order, f) : new Quiet();

        public override bool Hit(Fighter a, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            var v = Vfx.I;
            if (v == null) return false;
            bool heavy = w.heavy || w.knockdown || w.launch || crit;
            p = TsugumiPlaces.Lands(a, w, p);
            v.TsugumiNick(p, dir, heavy, a != null && a.rig != null ? a.rig.groundY : float.NaN);
            // What is larger than she is belongs to the blow that lands, and to no other moment.
            v.TsugumiWingsLand(a, w);
            if (a != null && a.IsAttacking && w.launch) v.TsugumiUpdraught(a);
            if (a != null && a.IsAttacking && a.move.id == "tsugumi.lunge") v.TsugumiReturnLine(p, dir.x);
            return true;
        }

        public override bool Block(Fighter a, Vector2 p, Vector2 dir, HitWindow w)
        {
            var v = Vfx.I;
            if (v == null) return false;
            v.TsugumiGuardFlick(TsugumiPlaces.Lands(a, w, p), dir);
            v.TsugumiWingsLand(a, w);
            return true;
        }

        public override bool Quake(Fighter f, Vector2 ground)
        {
            var v = Vfx.I;
            if (v == null || f == null) return false;
            v.TsugumiFloorBreak(ground, f.facing, 0.8f);
            return true;
        }

        /// <summary>A move of hers marks an overhead or a stance this way. Its own cue draws that already (<see cref="Vfx.TsugumiTell"/>), so the shared glint stays away.</summary>
        public override bool Glint(Fighter f) => true;
    }
}
