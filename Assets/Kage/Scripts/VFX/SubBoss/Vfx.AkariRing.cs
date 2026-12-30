using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari's rings as they attack (docs/act2-sprite-moves/akari.md, "Two layers, never mixed"). This file has the door they all come through, the ring that warns, strikes and snaps, and the contacts. What flies,
    /// hangs or lies there is in Vfx.AkariRingFlight.cs, her set pieces are in Vfx.AkariSetPieces.cs. Each picture is a painter of <see cref="AkariStage"/>; rings move by <see cref="AkariBeads"/>.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>How large her rings are in the air, metres, and on an arm.</summary>
        internal const float AkariRingSize = 0.27f, AkariWorn = 0.16f;

        /// <summary>A moment of one of Akari's rings, in the tone of what it does (<see cref="AkariRings"/>).</summary>
        public void AkariRing(RingCue cue, RingTone tone, Vector2 at, in CueArgs a)
        {
            var s = AkariStage.Of(this);
            float scale = a.scale > 0f ? a.scale : 1f, wide = a.size.x > 0f ? a.size.x : 0f, seconds = a.seconds;
            // what leaves her hand or comes home to it lights her aura up, and a red one's warning turns it white-hot. A blow of her own does it by itself (AkariAura.Read)
            if (cue is RingCue.Tell && tone == RingTone.Crimson) AkariAura.Light(a.owner, 1f);
            else if (cue is RingCue.Tell or RingCue.Snap or RingCue.Flight or RingCue.Chain or RingCue.Saw or RingCue.Wave or RingCue.Release or RingCue.Burst or RingCue.Catch) AkariAura.Light(a.owner, 0.3f);
            switch (cue)
            {
                case RingCue.Tell: Limbed(s.Add(PaintTell, a.owner, at, seconds > 0f ? seconds + 3f / 60f : 0.28f, AkariHold.Move), tone, a, scale); return;
                case RingCue.Strike: 
                {
                    var x = Limbed(s.Add(PaintStrike, a.owner, at, Mathf.Clamp(seconds > 0f ? seconds : 4f / 60f, 2f / 60f, 0.2f) + 9f / 60f, AkariHold.Struck), tone, a, scale);
                    // a blow with a snap, a chain or a shock ring of its own has its ring already
                    x.spare = s.Fresh(PaintSnap, a.owner) || s.Fresh(PaintChain, a.owner) || s.Fresh(PaintBurst, a.owner);
                    return;
                }
                case RingCue.Snap:
                {
                    // size.x is how far ahead of her feet it gets, seconds the whole way out and home
                    float whole = seconds > 0f ? seconds : 10f / 60f;
                    var x = Limbed(s.Add(PaintSnap, a.owner, at, whole * 1.4f, AkariHold.Struck), tone, a, scale);
                    x.size.x = Mathf.Max(0.5f, (wide > 0f ? wide : 1.8f) - (a.owner != null ? Mathf.Abs(at.x - a.owner.Pos.x) : 0f));
                    x.a = 10f / 60f / whole;
                    return;
                }
                case RingCue.Flight:
                {
                    var x = Toned(s.Add(PaintFlight, a.owner, at, seconds > 0f && a.follow == null ? seconds : 12f, a.follow != null ? AkariHold.Follow : AkariHold.None), tone, a, scale);
                    x.beads[0].Put(at);
                    x.c = Ringed(wide) * scale;
                    return;
                }
                case RingCue.Turn:
                    if (s.Riding(PaintSaw, a.follow)) return;           // the wheel shows its grinding itself
                    Toned(s.Add(PaintTurn, a.owner, at, seconds > 0f ? seconds : 12f / 60f, AkariHold.None), tone, a, scale); return;
                case RingCue.Catch: Limbed(s.Add(PaintCatch, a.owner, at, 14f / 60f), tone, a, scale); return;
                case RingCue.End: Toned(s.Add(PaintEnd, a.owner, at, 20f / 60f), tone, a, scale); return;
                case RingCue.Chain:
                {
                    // size.x is its length from the fist, size.y the angle it begins at, dir the way it ends in
                    var x = Limbed(s.Add(PaintChain, a.owner, at, seconds > 0f ? seconds + 3f / 60f : 18f / 60f, AkariHold.Struck), tone, a, scale);
                    x.size.x = wide > 0f ? wide : 3.4f;
                    x.n = a.owner != null && a.owner.move != null && a.owner.move.id.Contains("goldWhip") ? 4 : 5;
                    x.a = Mathf.Max(2f, x.life * 60f - 15f);           // frames it stands at its full length
                    x.b = a.size.y;
                    // the beads that were behind her hand run on from where they are
                    if (s.Find(PaintString, a.owner) is { begun: true } held) { for (int i = 0; i < x.n; i++) x.beads[i] = held.beads[i]; x.heavy = true; }
                    else x.heavy = false;
                    return;
                }
                case RingCue.Saw: Toned(s.Add(PaintSaw, a.owner, at, a.follow != null ? 12f : Mathf.Max(0.3f, seconds), a.follow != null ? AkariHold.Follow : AkariHold.None), tone, a, scale).from = at; return;
                case RingCue.Wave: Toned(s.Add(PaintWave, a.owner, at, a.follow != null ? 12f : Mathf.Max(0.3f, seconds), a.follow != null ? AkariHold.Follow : AkariHold.None), tone, a, scale); return;
                case RingCue.Plant:
                {
                    var x = Toned(s.Add(PaintPlant, a.owner, at, seconds > 0f ? seconds : 26f / 60f, a.follow != null ? AkariHold.Follow : AkariHold.None), tone, a, scale);
                    // one that is left at an end of the cage is that end: the whole of it lights up with its lock
                    if (s.Find(PaintCage, a.owner) is { } cage && Mathf.Abs(Mathf.Abs(at.x - cage.from.x) - cage.size.x * 0.5f) < 0.2f) (cage.n, cage.a) = (at.x < cage.from.x ? 0 : 1, x.life + 6f / 60f);
                    return;
                }
                case RingCue.Release: Toned(s.Add(PaintRelease, a.owner, at, (a.follow != null ? 24f : 13f) / 60f, a.follow != null ? AkariHold.Follow : AkariHold.None), tone, a, scale).size.x = 1.3f; return;
                case RingCue.Burst:
                {
                    // one that is wider than she is strikes the deck
                    if (wide >= 2.4f) { Toned(s.Add(PaintFall, a.owner, at, 46f / 60f), tone, a, scale); return; }
                    var x = Toned(s.Add(PaintBurst, a.owner, at, 22f / 60f), tone, a, scale);
                    x.size.x = (wide > 0f ? wide : 1.3f) * scale;
                    return;
                }
                case RingCue.Step: Toned(s.Add(PaintStep, a.owner, at, 22f / 60f), tone, a, scale); return;
                case RingCue.Mark: Toned(s.Add(PaintMark, a.owner, at, seconds > 0f ? seconds : 0.6f, a.follow != null ? AkariHold.Follow : AkariHold.None), tone, a, scale).size.x = wide > 0f ? wide : 2f; return;
                case RingCue.Floor: Toned(s.Add(PaintFloor, a.owner, at, seconds > 0f ? seconds : 1.4f, a.follow != null ? AkariHold.Follow : AkariHold.None), tone, a, scale).size.x = wide > 0f ? wide : 1.8f; return;
                case RingCue.Hit: AkariContact(at, a.dir, tone, 0.8f * scale, a.owner, struck: true); return;
                case RingCue.Guard: AkariContact(at, a.dir, tone, 0.75f * scale, a.owner, struck: false); return;
                case RingCue.Parry: AkariClash(at, a.dir, 1f * scale, a.owner, tone); return;
            }
        }

        /// <summary>How large a ring is drawn whose blow is <paramref name="wide"/> metres across: a small one no smaller than one can see, the tenth as large as it is.</summary>
        static float Ringed(float wide) => wide <= 0f ? 1f : Mathf.Clamp(wide / (2f * AkariRingSize), 0.92f, 2.4f);

        static RingFx Toned(RingFx x, RingTone tone, in CueArgs a, float scale)
        {
            x.tone = tone;
            x.follow = a.follow;
            x.size = new Vector2(a.size.x, a.size.y);
            x.c = scale;
            if (a.dir.sqrMagnitude > 1e-4f) x.dir = a.dir.normalized;
            x.heavy = a.window != null && (a.window.heavy || a.window.launch || a.window.knockdown);
            return x;
        }

        /// <summary>The same for what sits on a fist or a heel: the one its window strikes with, else the one the blow to come does, else the one that is nearest to where it was asked for.</summary>
        static RingFx Limbed(RingFx x, RingTone tone, in CueArgs a, float scale)
        {
            Toned(x, tone, a, scale);
            var w = a.window ?? AkariBody.Next(x.f);
            x.heavy = w != null && (w.heavy || w.launch || w.knockdown);
            if (AkariBody.Strikes(w, out x.limb, out x.both))
            {
                if (!x.both) x.limb = AkariBody.Really(x.f, w, x.limb);
                return x;
            }
            if (x.f == null || x.f.rig == null) return x;
            if (a.seconds > 0f && AkariBody.Sends(x.f, a.seconds, out x.limb)) return x;
            float least = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                float d = (AkariBody.At(x.f, (AkariLimb)i) - x.at).sqrMagnitude;
                if (d < least) (least, x.limb) = (d, (AkariLimb)i);
            }
            return x;
        }

        /// <summary>What a ring that goes round an arm or flies along <paramref name="way"/> turns about: that line, leaned towards us so that one sees through it.</summary>
        static Vector3 AkariAlong(Vector2 way, float lean) => new(way.x, way.y, lean);

        /// <summary>Gives a ring the shape its colour has, so that nobody has to tell pink from red (docs, the table of the five).</summary>
        static void AkariDress(AkariStage s, in RingPose p, AkariLayer far, AkariLayer near, float t, float seed, float strength)
        {
            switch (p.tone)
            {
                case RingTone.Gold:
                {
                    // the light catches the band every quarter of a second, at another place of it
                    float beat = Mathf.Repeat(t * 3.6f + seed, 1f), at = (Mathf.Floor(t * 3.6f + seed) * 137f + 40f) * Mathf.Deg2Rad;
                    float size = beat < 0.42f ? Mathf.Sin(beat / 0.42f * Mathf.PI) : 0f;
                    AkariDraw.Glint(near, p.at + new Hoop(p.axis).On(Mathf.Repeat(at, Mathf.PI)) * p.r, p.r * 0.95f * size * strength, 90f - 14f * Mathf.Sin(seed * 9f), p.tone);
                    return;
                }
                case RingTone.Crimson: AkariDraw.Torn(far, near, p, p.r * 0.85f * strength, t, seed); return;
                case RingTone.Purple: AkariDraw.Circle(far, near, p.at, p.axis, p.r * (1.42f + 0.07f * Mathf.Sin(t * 9f + seed)), 0.009f, p.tone, 0.8f * strength * p.alpha); return;
            }
        }

        // ================================================================================================ before the blow

        static readonly AkariPainter PaintTell = (s, x) =>
        {
            AkariTell(s, x, x.limb);
            if (x.both) AkariTell(s, x, AkariLimb.RearFist);
        };

        /// <summary>Rings run down the arm onto the fist, tighten, and catch the light: the last three frames are the glint. A Crimson one swells instead, and tears.</summary>
        static void AkariTell(AkariStage s, RingFx x, AkariLimb limb)
        {
            var hands = s.Hands(x.f);
            Vector2 fist = x.f != null ? hands.Now(limb) : x.at, along = x.f != null ? hands.Along(limb) : x.dir, joint = x.f != null ? hands.Joint(limb) : x.at - x.dir * 0.4f;
            float u = Mathf.Clamp01(x.t / Mathf.Max(0.02f, x.life - 3f / 60f)), pull = KMath.Apply(Ease.InOutQuad, u), scale = x.c * (x.heavy ? 1.16f : 1f);
            // energy winds in from a wide circle
            for (int arm = 0; arm < 2; arm++)
            {
                const int N = 7;
                for (int i = 0; i < N; i++)
                {
                    float q = i / (N - 1f), r = Mathf.Lerp(0.62f, 0.05f, KMath.Apply(Ease.OutQuad, Mathf.Clamp01(q * 0.75f + pull * 0.55f))) * scale;
                    AkariDraw.P[i] = fist + KMath.Dir(arm * 180f + x.seed * 40f + x.Side * (q * 150f + pull * 260f)) * new Vector2(r, r * 0.8f);
                    AkariDraw.Z[i] = 1f;
                }
                AkariDraw.Energy(s.front, null, N, x.tone, 0.011f * scale, x.on * Mathf.Sin(u * Mathf.PI * 0.85f) * 0.8f, s.time, x.seed + arm, 0.1f);
            }
            if (x.tone == RingTone.Crimson)
            {
                float swell = Mathf.Lerp(0.16f, 0.36f, pull) * scale * (1f + 0.07f * Mathf.Sin(x.t * 50f));
                var red = new RingPose(fist, swell, AkariAlong(along, 1.1f), x.t * 260f * x.Side, x.tone, 0f, x.on);
                AkariDraw.Torn(s.about, s.front, red, 0.34f * pull * scale, s.time, x.seed, 0.5f);
                s.Shock(red, s.about, s.front, u);
                return;
            }
            // two circles of light run down the limb, over the rings she wears there, and close on what will strike
            for (int i = 1; i >= 0; i--)
            {
                float q = Mathf.Clamp01(u * 1.25f - 0.22f * i), slide = KMath.Apply(Ease.OutBack, q);
                if (q <= 0f) continue;
                Vector2 at = Vector2.LerpUnclamped(joint, fist, 0.2f + 0.84f * slide - 0.4f * i);
                float r = Mathf.Lerp(0.4f, i == 0 ? 0.2f : 0.15f, KMath.Apply(Ease.OutCubic, q)) * scale;
                var p = new RingPose(at, r, AkariAlong(along, 0.55f), x.t * 200f * x.Side, x.tone, 0f, x.on * Mathf.Clamp01(q * 4f));
                // solid and engraved, as those on her arms: they are what will hit him
                s.Ring(new RingPose(at, r, p.axis, p.spin, x.tone, 0.6f + 0.9f * u, p.alpha), s.about, s.front, 0.4f + 0.5f * u);
                if (i == 0 && x.tone == RingTone.Purple) AkariDraw.Lock(s.about, s.front, p, Mathf.Lerp(2.6f, 1.15f, u), 0.9f);
                if (i == 0 && x.tone == RingTone.Pink)
                    for (int k = 0; k < 5; k++) AkariDraw.Petal(s.front, at + KMath.Dir(72f * k + 300f * u) * (r + 0.1f), 72f * k + 300f * u + 90f, 0.13f * q, x.t * 7f + k, PetalLit, PetalDeep, x.on);
            }
            float ready = Mathf.Clamp01((u - 0.72f) / 0.28f);
            if (ready > 0f) AkariDraw.Glint(s.front, fist + along * 0.05f, 0.44f * scale * KMath.Apply(Ease.OutBack, ready) * x.on, 84f - 10f * x.Side, x.tone);
        }

        // ================================================================================================ the blow

        static readonly AkariPainter PaintStrike = (s, x) =>
        {
            AkariStreak(s, x, x.limb);
            if (x.both) AkariStreak(s, x, AkariLimb.RearFist);
        };

        /// <summary>The way the fist or the heel took, ink and colour with a white edge, and off its end a ring that opens in the way of the blow.</summary>
        static void AkariStreak(AkariStage s, RingFx x, AkariLimb limb)
        {
            if (x.f == null || x.f.rig == null) return;
            var hands = s.Hands(x.f);
            float swing = Mathf.Max(0f, x.life * 60f - 9f), over = Mathf.Clamp01((x.F - swing) / 9f), gone = KMath.Apply(Ease.InQuad, over), wide = (x.heavy ? 0.095f : 0.066f) * x.c * x.on;
            float newest = Mathf.Max(0f, x.F - swing);        // once the blow is over its streak stays where it was
            float reach = 0f, most = x.spare ? 0.9f : x.heavy ? 2.1f : 1.6f;
            int places = AkariArc(hands, limb, newest, most, AkariBody.Fist(limb) || limb is AkariLimb.FrontElbow or AkariLimb.RearElbow ? AkariBody.Chest(x.f) : AkariBody.Hips(x.f), out reach);
            if (x.spare) wide *= 0.6f;
            if (!x.begun) x.a = Vector2.Dot(places > 3 ? AkariDraw.P[0] - AkariDraw.P[3] : x.dir, x.dir) >= 0f ? 1f : -1f;
            if (places > 2 && reach > 0.12f)
            {
                // it is eaten from its beginning
                int end = Mathf.Max(2, Mathf.CeilToInt((places - 1) * (1f - 0.8f * gone)));
                float w = wide * (1f - gone);
                Color body = AkariDraw.Body(x.tone), lit = AkariDraw.Lit(x.tone);
                AkariDraw.Hard(s.front.under, AkariDraw.P, 0, end, w + 0.014f, 0.004f, AkariDraw.Ink.WithA(0.85f), AkariDraw.Ink.WithA(0.3f));
                AkariDraw.Hard(s.front.under, AkariDraw.P, 0, end, w, 0.002f, body, AkariDraw.Deep(x.tone).WithA(0.6f));
                AkariDraw.Hard(s.front.light, AkariDraw.P, 0, Mathf.Max(2, end * 2 / 3), w * 0.45f, 0.001f, lit, body.WithA(0f));
                AkariDraw.Soft(s.front.glow, AkariDraw.P, 0, end, w * 3f, w, body.WithA(0.4f * (1f - gone)), body.WithA(0f));
                if (x.tone == RingTone.Crimson)
                    for (int i = 1; i < end - 1; i += 2)
                    {
                        Vector2 way = (AkariDraw.P[i - 1] - AkariDraw.P[i + 1]).normalized, side = new Vector2(-way.y, way.x) * (i % 4 == 1 ? 1f : -1f);
                        float tall = w * (1.6f + 1.4f * AkariDraw.Hash(i, x.seed)) * (1f - i / (float)end);
                        AkariDraw.Needle(s.front.under, AkariDraw.P[i] + side * w * 0.6f, AkariDraw.P[i] + side * (w + tall) - way * tall * 1.2f, w * 0.4f, body, 0.1f);
                    }
            }
            // the ring that comes off the blow
            float u = Mathf.Clamp01(x.F / 11f);
            if (u >= 1f || x.spare) return;
            Vector2 fist = !x.begun || x.F < 3f ? x.from = hands.Now(limb) : x.from;
            Vector2 to = !AkariBody.Fist(limb) && limb is not (AkariLimb.FrontElbow or AkariLimb.RearElbow or AkariLimb.RearKnee) || x.heavy ? hands.Along(limb) : x.dir;
            if (Vector2.Dot(to, x.dir) < 0.25f) to = (to + x.dir).normalized;
            float open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u * 1.15f)), size = Mathf.Lerp(0.12f, x.heavy ? 0.5f : 0.34f, open) * x.c;
            var p = new RingPose(fist + to * (0.1f + 0.34f * open), size, AkariAlong(to, 0.42f), 0f, x.tone, 1.6f * (1f - u), x.on * (1f - KMath.Apply(Ease.InCubic, u))) { band = Mathf.Lerp(0.5f, 0.08f, open) };
            if (x.tone != RingTone.Crimson) s.Ring(new RingPose(p.at, size, p.axis, x.t * 420f * x.Side, x.tone, 2f * (1f - u), p.alpha), s.front, s.front, 0.9f * (1f - u));
            s.Shock(p, s.front, s.front, 0.9f * (1f - u));
            if (x.tone == RingTone.Crimson) AkariDraw.Torn(s.front, s.front, p, 0.24f * x.c, s.time, x.seed, 0f);
            AkariDraw.Core(s.front, fist + to * 0.06f, 0.13f * x.c * (1f - Mathf.Clamp01(x.F / 5f)), AkariDraw.Body(x.tone), 1f - Mathf.Clamp01(x.F / 5f));
        }

        static readonly Vector2[] AkariWas = new Vector2[10];

        /// <summary>
        /// Lays the way a limb has swung into <see cref="AkariDraw.P"/>, the newest place first. Between two drawings it goes round the shoulder or the hip it hangs on, as a limb does, and not straight across. It ends
        /// where the limb turned back, which was the drawing back and not the blow.
        /// </summary>
        static int AkariArc(AkariHands hands, AkariLimb limb, float newest, float most, Vector2 joint, out float reach)
        {
            int kept = 0, places = 0;
            for (int k = 0; k < hands.Count && kept < AkariWas.Length; k++)
            {
                Vector2 at = hands.Past(limb, newest + k);
                if (kept > 0 && (at - AkariWas[kept - 1]).sqrMagnitude < 0.0012f) { if (k > 14) break; continue; }
                if (kept > 1 && Vector2.Dot((at - AkariWas[kept - 1]).normalized, (AkariWas[kept - 1] - AkariWas[kept - 2]).normalized) < -0.1f) break;
                AkariWas[kept++] = at;
            }
            reach = 0f;
            if (kept < 2) return 0;
            AkariDraw.P[places++] = AkariWas[0];
            for (int i = 0; i + 1 < kept && reach < most; i++)
            {
                Vector2 a = AkariWas[i] - joint, b = AkariWas[i + 1] - joint;
                float ra = a.magnitude, rb = b.magnitude, from = KMath.Ang(a), turn = Mathf.DeltaAngle(from, KMath.Ang(b));
                bool round = ra > 0.2f && rb > 0.2f && Mathf.Abs(turn) < 170f;
                int steps = Mathf.Clamp(Mathf.CeilToInt((b - a).magnitude / 0.1f), 1, 9);
                for (int q = 1; q <= steps && places < 46 && reach < most; q++)
                {
                    float u = q / (float)steps;
                    Vector2 at = joint + (round ? KMath.Dir(from + turn * u) * Mathf.Lerp(ra, rb, u) : Vector2.Lerp(a, b, u));
                    reach += (at - AkariDraw.P[places - 1]).magnitude;
                    AkariDraw.P[places++] = at;
                }
            }
            return places;
        }

        /// <summary>A ring jumps off the fist and is home ten frames later: out over the line, back under it, a thread of light between the two.</summary>
        static readonly AkariPainter PaintSnap = (s, x) =>
        {
            AkariSnap(s, x, x.limb, 0f);
            if (x.both) AkariSnap(s, x, AkariLimb.RearFist, 1f);
        };

        static float AkariOut(float frames) => frames <= 0f ? 0f : frames < 4f ? KMath.Apply(Ease.OutCubic, frames / 4f) * 1.04f : frames < 5.5f ? 1.04f - 0.04f * (frames - 4f) / 1.5f : 1f - KMath.Apply(Ease.InOutQuad, (frames - 5.5f) / 4.5f);

        static void AkariSnap(AkariStage s, RingFx x, AkariLimb limb, float late)
        {
            Vector2 fist = x.f != null ? s.Hands(x.f).Now(limb) : x.at, up = new(0f, 1f);
            float f = x.F * x.a - late, far = AkariOut(f);
            Vector2 At(float g) { float k = AkariOut(g); return fist + x.dir * (k * x.size.x) + up * ((g < 5f ? 0.17f : -0.13f) * Mathf.Sin(k * Mathf.PI)); }
            Vector2 at = At(f), before = At(f - 1f);
            if (f < 10.5f)
            {
                const int N = 6;
                for (int i = 0; i < N; i++)
                {
                    float q = i / (N - 1f);
                    AkariDraw.P[i] = Vector2.Lerp(fist, at, q) + up * ((f < 5f ? 0.13f : -0.1f) * Mathf.Sin(q * Mathf.PI) * far);
                    AkariDraw.Z[i] = 1f;
                }
                AkariDraw.Energy(s.front, null, N, x.tone, 0.016f, x.on * Mathf.Clamp01(far * 2f), s.time, x.seed, 0.4f);
                Vector2 way = at - before;
                AkariDraw.Wake(s.front, at, at - way * 2.2f, AkariRingSize * 0.62f, AkariDraw.Body(x.tone), x.on * Mathf.Clamp01(way.magnitude * 5f));
                var p = new RingPose(at, AkariRingSize * x.c * (0.62f + 0.38f * Mathf.Clamp01(far * 2f)), AkariAlong(KMath.Rot(x.dir, 24f * Mathf.Sin(f * 0.5f)), 0.75f), f * 34f * x.Side, x.tone, 0.8f, x.on);
                s.Ring(p, s.front, s.front, 0.85f);
                if (x.tone == RingTone.Crimson) AkariDress(s, p, s.front, s.front, s.time, x.seed, 1f);
                float peak = 1f - Mathf.Abs(f - 4.6f) / 3f;
                if (peak > 0f) AkariDraw.Glint(s.front, at + x.dir * 0.12f, 0.55f * peak * x.c, 90f - 12f * x.Side, x.tone, x.on);
                AkariDraw.DeckGlow(s.deck, new Vector2(at.x, AkariBody.Floor(x.f)), 0.6f, AkariDraw.Body(x.tone), 0.35f * far * x.on);
            }
            else AkariHome(s, fist, x.dir, (f - 10.5f) / 3.5f, x.tone, x.on);
        }

        /// <summary>A ring slips back over a wrist: a small circle that opens off it, once.</summary>
        static void AkariHome(AkariStage s, Vector2 at, Vector2 way, float u, RingTone tone, float strength)
        {
            u = Mathf.Clamp01(u);
            AkariDraw.Circle(s.about, s.front, at, AkariAlong(way, 0.5f), Mathf.Lerp(0.14f, 0.36f, KMath.Apply(Ease.OutQuad, u)), 0.013f * (1f - u) + 0.002f, tone, strength * (1f - u));
        }

        // ================================================================================================ contacts

        /// <summary>The fight's cues for a parry come here, whoever parried: one white flash and a ring of light on the deck.</summary>
        internal void AkariClash(Vector2 at, Vector2 dir, float size, Fighter f, RingTone tone)
        {
            var x = AkariStage.Of(this).Add(PaintClash, f, at, 20f / 60f, AkariHold.None, real: true);
            (x.tone, x.a, x.b) = (tone, size, f != null && f.rig != null ? AkariBody.Floor(f) : at.y - 1.2f);
            if (dir.sqrMagnitude > 1e-4f) x.dir = dir.normalized;
        }

        /// <summary>A blow of hers met somebody. <paramref name="struck"/>: it went home; else it was stopped, which is a clash and a small one.</summary>
        internal void AkariContact(Vector2 at, Vector2 dir, RingTone tone, float size, Fighter f, bool struck)
        {
            if (!struck) { AkariClash(at, dir, size * 0.72f, f, tone); return; }
            var x = AkariStage.Of(this).Add(PaintHit, f, at, 17f / 60f, AkariHold.None, real: true);
            (x.tone, x.a, x.b) = (tone, size, f != null && f.rig != null ? AkariBody.Floor(f) : at.y - 1.2f);
            if (dir.sqrMagnitude > 1e-4f) x.dir = dir.normalized;
        }

        static readonly AkariPainter PaintClash = (s, x) =>
        {
            float f = x.F, flash = Mathf.Clamp01(1f - (f - 2f) / 5f), u = x.U, go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(f / 13f));
            AkariDraw.Core(s.front, x.at, x.a * (f < 2f ? 0.34f : 0.34f * flash + 0.05f), AkariDraw.Body(x.tone), flash);
            // the flash is drawn out along the line the two met on
            Vector2 cross = new(-x.dir.y, x.dir.x);
            float len = x.a * Mathf.Lerp(0.5f, 1.05f, go);
            for (int side = -1; side <= 1; side += 2)
            {
                AkariDraw.Needle(s.front.under, x.at, x.at + cross * (side * len), 0.05f * x.a * flash + 0.008f, AkariDraw.Body(x.tone).WithA(flash), 0.08f);
                AkariDraw.Needle(s.front.light, x.at, x.at + cross * (side * len * 0.9f), 0.036f * x.a * flash, Color.white.WithA(flash * AkariDraw.Flash), 0.08f);
                AkariDraw.Needle(s.front.light, x.at, x.at + x.dir * (side * len * 0.42f), 0.03f * x.a * flash, Color.white.WithA(0.8f * flash * AkariDraw.Flash), 0.08f);
            }
            AkariDraw.Circle(s.front, s.front, x.at, AkariAlong(x.dir, 0.5f), x.a * Mathf.Lerp(0.12f, 0.6f, go), 0.02f * x.a * (1f - u) + 0.001f, x.tone, 1f - u);
            // and lights the floor
            Vector2 floor = new(x.at.x, x.b + 0.02f);
            float near = Mathf.Clamp01(1.25f - 0.3f * (x.at.y - x.b));
            AkariDraw.DeckRing(s.deck, floor, x.a * Mathf.Lerp(0.25f, 1.7f, go), 0.075f * (1f - u) + 0.006f, Color.Lerp(AkariDraw.Body(x.tone), Color.white, 0.4f), near * (1f - u * u));
            AkariDraw.DeckGlow(s.deck, floor, x.a * 1.9f, Color.Lerp(AkariDraw.Body(x.tone), Color.white, 0.5f), 0.7f * near * flash * AkariDraw.Flash);
        };

        static readonly AkariPainter PaintHit = (s, x) =>
        {
            float f = x.F, u = x.U, flash = Mathf.Clamp01(1f - (f - 1f) / 5f), go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(f / 11f));
            AkariDraw.Core(s.front, x.at, 0.25f * x.a * flash + 0.02f, AkariDraw.Body(x.tone), flash);
            var p = new RingPose(x.at + x.dir * (0.18f * go * x.a), x.a * Mathf.Lerp(0.14f, 0.52f, go), AkariAlong(x.dir, 0.55f), 0f, x.tone, 1.8f * (1f - u), 1f - KMath.Apply(Ease.InCubic, u)) { band = Mathf.Lerp(0.5f, 0.07f, go) };
            s.Shock(p, s.front, s.front, 0.8f * (1f - u));
            if (x.tone == RingTone.Crimson) AkariDraw.Torn(s.front, s.front, p, 0.3f * x.a * (1f - u), s.realTime, x.seed, 0f);
            else if (f < 8f) AkariDraw.Glint(s.front, x.at, x.a * 0.85f * Mathf.Sin(Mathf.Clamp01((f + 2f) / 10f) * Mathf.PI), KMath.Ang(x.dir) + 45f, x.tone);
            // splinters of light thrown on along the blow, then hanging
            for (int i = 0; i < 7; i++)
            {
                float a = KMath.Ang(x.dir) + (AkariDraw.Hash(i, x.seed) * 2f - 1f) * 52f, far = x.a * (0.45f + 0.75f * AkariDraw.Hash(i + 9, x.seed)) * go, len = x.a * 0.42f * (1f - u) * (0.5f + AkariDraw.Hash(i + 20, x.seed));
                Vector2 d = KMath.Dir(a), at = x.at + d * far + Vector2.down * (0.25f * u * u);
                AkariDraw.Needle(s.front.under, at - d * len, at + d * 0.03f, 0.02f * (1f - u), AkariDraw.Body(x.tone), 0.8f);
                AkariDraw.Needle(s.front.light, at - d * (len * 0.8f), at, 0.011f * (1f - u), AkariDraw.Lit(x.tone), 0.8f);
            }
            AkariDraw.DeckGlow(s.deck, new Vector2(x.at.x, x.b + 0.02f), x.a * 1.3f, AkariDraw.Body(x.tone), 0.45f * flash);
        };
    }
}
