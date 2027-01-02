using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;
using A = Kage.RemAbilities;
using C = Kage.RemCues;

namespace Kage
{
    /// <summary>
    /// What the three bosses left in him (docs/act4-design.md, phase II), made of their own effects in his violet: Raikon's stroke of lightning and the mark it falls on (Vfx.Lightning.cs), Akari's rings, which
    /// come to him broken, and Takashi's line that hangs in the air until it tears open (Vfx.TakashiPhases.cs). What can be parried is lavender-white. The bolt can't be: its mark has the magenta of the claw.
    /// </summary>
    public partial class Vfx
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterRemSiphon()
        {
            RmOn(C.SiphonFold, "siphon_fold", (v, f, _, _) => v.RemGathers(f, 22f, 1.7f, RmLight));
            RmOn(C.SiphonWisp, "siphon_wisp", (v, f, _, _) => { v.RemSpark(Chest(f), .55f, 12f, RmPale, 20f); v.RemRound(Chest(f), .55f, .10f, .030f, .18f, RmLight); });
            RmOn(C.SiphonOpens, "siphon_open", (v, f, _, _) => v.RemSecondPhase(f));
            RmOn(C.SiphonOrbs, "siphon_orbs", (v, f, _, _) => v.RemDeckRing(f, f.Pos.x, 1.2f, .4f));
            RmOn(C.SkyfallMark, "scar_mark", (v, f, at, a) => v.RemSkyMark(f, a.follow != null ? a.follow.GetComponent<Hazard>() : null));
            RmOn(C.SkyfallBolt, "scar_bolt", (v, f, at, a) => v.RemSkyBolt(f, at, a.size.x * .5f));
            RmOn(C.ThunderStepFx, "scar_step", (v, f, _, _) => v.RemThunderStep(f));
            RmOn(C.ShardsRise, "scar_shards", (v, f, _, _) => v.RemShardsRise(f));
            RmOn(C.ShardFlies, "scar_shard", (v, f, at, a) => v.RemShardFlies(f, a.follow, a.dir.x), RemAbilities.ShardNote);
            RmOn(C.ShardMeets, "scar_shard_hit", (v, f, at, a) => v.RemShardBreaks(at, a.dir.x, true));
            RmOn(C.ShardGone, null, (v, f, at, a) => v.RemShardBreaks(at, a.dir.x, false));
            RmOn(C.ShardsBroken, "scar_shards_broken", (v, f, _, _) => { v.RemRound(Chest(f), .15f, 1.1f, .040f, .34f, RmPale); v.RemFlecks(Chest(f), Vector2.up, 14, .3f, 71, .09f, 1.6f, RmLight); });
            RmOn(C.ReversalRings, "scar_rings", (v, f, _, _) => v.RemReversalRings(f));
            RmOn(C.ReversalCatches, "scar_caught", (v, f, _, _) => { Vector2 p = RmBefore(f); v.RemRound(p, .75f, .18f, .050f, .16f, RmPale); v.RemSpark(p, .95f, 14f, RmPale, 45f); v.RemFlecks(p, Vector2.up, 12, .3f, 37, .08f, 1.4f, RmLight); });
            RmOn(C.EchoHangs, "scar_echo", (v, f, at, a) => v.RemEchoHangs(f, a.follow, at, a.size, a.seconds));
            RmOn(C.EchoClick, "scar_click", (v, f, _, _) => { Vector2 p = HandL(f); v.RemSpark(p, .50f, 10f, RmPale, 0f); v.RemRound(p, .06f, .55f, .026f, .22f, RmPale); });
            RmOn(C.EchoOpens, "scar_opens", (v, f, at, a) => v.RemEchoOpens(f, at, a.size));
            RmOn(C.StaticBurst, "burst", (v, f, _, _) => v.RemPushes(f, false));
            RmOn(C.ChainBegins, "chain", (v, f, _, _) => { v.RemRound(Chest(f), 1.1f, .25f, .034f, .26f, RmEdge); v.RemSpark(Chest(f), .6f, 16f, RmPale, 10f); });
        }

        static Color RmEdge => RemLook.Late;
        /// <summary>A hand before his breast: where the two rings turn.</summary>
        static Vector2 RmBefore(Fighter f) => Chest(f) + new Vector2(f.facing * .62f, .02f);

        // =====================================================================================  the change, and the wisps
        /// <summary>Light drawn in to his breast, in short straight lines, for as long as <paramref name="frames"/>.</summary>
        internal void RemGathers(Fighter f, float frames, float from, Color c)
        {
            int seed = Mathf.RoundToInt(f.Pos.x * 43f);
            Dyn("RemGathers", MeshKit.Alpha, Order + 42, frames / 60f, false, (r, u) =>
            {
                if (f == null || f.rig == null) return;
                Vector2 at = Chest(f);
                for (int i = 0; i < 12; i++)
                {
                    float t = Mathf.Clamp01(u * 1.35f - .35f * TkDie(seed + i)), near = 1f - t * t;
                    if (t <= 0f || near < .08f) continue;
                    Vector2 d = KMath.Dir(i * 30f + 18f * TkDie(seed + i * 5)), a = at + d * (from * near), b = at + d * (from * Mathf.Min(1.1f, near * 1.3f + .06f));
                    Brush.Splinter(r, a, b, .02f, .026f, .2f, RmInk);
                    Brush.Splinter(r, a, b, .02f, .013f, .2f, i % 3 == 0 ? RmPale : c);
                }
            });
        }

        /// <summary>He is thrown open: the ink that was folded into him goes out on both sides, a ring over the deck, and one in the air.</summary>
        internal void RemSecondPhase(Fighter f)
        {
            RemDeckRing(f, f.Pos.x, 3.4f, .7f);
            RemRound(Chest(f), .2f, 2.1f, .060f, .42f, RmPale);
            RemBloom(f, Chest(f), 1.9f, 15, 23, .46f);
            RemFlecks(Chest(f), Vector2.right, 18, .5f, 77, .10f, 2.1f, RmLight);
            GameFeel.Shake(.3f);
        }

        /// <summary>Blades of ink with a violet body and a pale vein, out of a place to every side.</summary>
        internal void RemBloom(Fighter f, Vector2 at, float radius, int count, int seed, float seconds)
        {
            Dyn("RemBloom", MeshKit.Alpha, UnderThem(f, 5), seconds, false, (r, u) =>
            {
                float go = TkQuick(u * 2.8f), left = 1f - Brush.Smooth(.3f, 1f, u);
                for (int pass = 0; pass < 3; pass++)
                    for (int i = 0; i < count; i++)
                    {
                        float k = TkDie(seed + i), far = radius * (i % 2 == 0 ? 1f : .66f) * (.75f + .4f * k) * go, w = (.085f + .06f * k) * left;
                        Vector2 d = KMath.Dir(i * 360f / count + 16f * (k - .5f));
                        Brush.Splinter(r, at + d * (far * .35f * u), at + d * far, .10f * (k - .5f), pass == 0 ? w + .024f * left : pass == 1 ? w : w * .34f, .3f, pass == 0 ? RmInk : pass == 1 ? (i % 3 == 0 ? RmLight : RmMid) : RmPale);
                    }
            });
        }

        sealed partial class RemPresence
        {
            /// <summary>How much of each of the three is there, and how near it has come to the hand that uses it.</summary>
            readonly float[] _wisp = new float[3], _lent = new float[3];

            /// <summary>Frames of the entry on which the three go into him, and the one on which they come out again and stay.</summary>
            const float FirstIn = 28f, EachIn = 10f, AllOut = 62f, TheyBreak = 14f;

            /// <summary>Whose scar he is using: 0 Raikon's, 1 Akari's, 2 Takashi's, -1 none.</summary>
            int Scar()
            {
                if (!_f.IsAttacking || _f.move == null) return -1;
                return _f.move.id switch
                {
                    A.VioletSkyfall or A.ThunderStep => 0,
                    A.MemoryShards or A.SakuraGlitch or A.ReversalHeel => 1,
                    A.HollowEchoCut => 2,
                    _ => -1,
                };
            }

            /// <summary>Raikon's is a spark that never lies still, Akari's a broken ring, Takashi's the black sun. They go round him, behind his back and before his breast.</summary>
            void Wisps(bool there)
            {
                float entry = At(A.SiphonEntry), leaves = At(A.HollowEntry);
                if (_f.Vanished) return;                // he takes them along, and they are there again with him
                bool has = there && (RemLook.Phase(_f) == A.Siphon || leaves >= 0f && leaves < TheyBreak);
                int scar = Scar();
                if (!has && _wisp[0] + _wisp[1] + _wisp[2] <= .01f) return;
                Vector2 middle = new(_f.Sprites != null ? Hips(_f).x : _f.Pos.x, Mathf.Lerp(Hips(_f).y, Chest(_f).y, .55f));
                for (int i = 0; i < 3; i++)
                {
                    float want = has ? 1f : 0f, draw = 0f;
                    if (entry >= 0f && entry < AllOut)
                    {
                        // from far off into his breast, one after the other
                        float goes = FirstIn + EachIn * i;
                        want = entry < goes ? Mathf.Clamp01((entry - 4f) / 10f) : 0f;
                        draw = Mathf.Clamp01((entry - goes + 16f) / 16f);
                        draw *= draw;
                    }
                    _wisp[i] = Mathf.MoveTowards(_wisp[i], want, _dt * (want > _wisp[i] ? 5f : 11f));
                    _lent[i] = Mathf.MoveTowards(_lent[i], i == scar ? 1f : 0f, _dt * 5f);
                    if (_wisp[i] <= .02f) continue;
                    float wide = entry >= 0f && entry < AllOut ? 1.75f : 1f;
                    Vector2 hand = i == 0 ? Weapon(_f, .55f) : RmPalm(_f, out _) + new Vector2(0f, i == 1 ? .02f : .10f);
                    Vector2 On(float ago)
                    {
                        float a = (_time - ago) * 1.9f + i * Mathf.PI * 2f / 3f;
                        Vector2 p = middle + new Vector2(Mathf.Cos(a) * .86f * wide, Mathf.Sin(a) * .24f * wide + .17f * Mathf.Sin((_time - ago) * 1.3f + i * 2.1f) + .16f * (i - 1));
                        p = Vector2.Lerp(p, Chest(_f), draw);
                        return Vector2.Lerp(p, hand, _lent[i] * .88f);
                    }
                    bool near = Mathf.Sin(_time * 1.9f + i * Mathf.PI * 2f / 3f) < 0f || _lent[i] > .3f;
                    var r = near ? _front : _behind;
                    float s = _wisp[i] * (near ? 1f : .84f) * (1f + .12f * _lent[i]);
                    // the way it came
                    Vector2 head = On(0f);
                    for (int pass = 0; pass < 3; pass++)
                    {
                        r.Break();
                        for (int k = 0; k <= 9; k++)
                        {
                            Vector2 p = On(k * .035f), q = On(k * .035f + .02f), d = p - q;
                            Vector2 n = d.sqrMagnitude > 1e-7f ? new Vector2(-d.y, d.x).normalized : Vector2.up;
                            float w = s * (pass == 0 ? .070f : pass == 1 ? .050f : .018f) * Mathf.Pow(1f - k / 9.5f, .8f);
                            Color c = pass == 0 ? RmInk : pass == 1 ? RmMid : RmLight;
                            r.Add(p + n * w, p - n * w, c, c);
                        }
                        r.Break();
                    }
                    Sign(r, i, head, .105f * s);
                }
            }

            void Sign(Ribbon r, int whose, Vector2 p, float s)
            {
                if (s < .015f) return;
                switch (whose)
                {
                    case 0:
                        int beat = (int)(_time * 16f);
                        for (int k = 0; k < 3; k++)
                        {
                            Vector2 d = KMath.Dir(beat * 47f + k * 120f) * (s * 2.1f);
                            RmVein(r, p - d * .2f, p + d, beat * 3 + k * 7, s * .5f, s * .36f, RmInk, 4);
                            RmVein(r, p - d * .2f, p + d * .94f, beat * 3 + k * 7, s * .5f, s * .17f, RmPale, 4);
                        }
                        TkHoop(r, p, s * .40f, s * .40f, RmPale, 1f);
                        break;
                    case 1:
                        float turn = _time * 210f;
                        for (int k = 0; k < 3; k++)
                        {
                            TkHoop(r, p, s * 1.05f, s * .36f, RmInk, .78f, turn + k * 120f - 8f, turn + k * 120f + 92f);
                            TkHoop(r, p, s * 1.05f, s * .20f, RmPale, .78f, turn + k * 120f, turn + k * 120f + 84f);
                        }
                        break;
                    default:
                        TkHoop(r, p, s * .75f, s * .75f, RmPale, 1f);
                        TkHoop(r, p + new Vector2(s * .10f, s * .06f), s * .58f, s * .58f, RmInk, 1f);
                        for (int k = 0; k < 6; k++)
                        {
                            Vector2 d = KMath.Dir(k * 60f + _time * 30f);
                            Brush.Splinter(r, p + d * (s * 1.5f), p + d * (s * (2.0f + .35f * (k % 2))), 0f, s * .16f, .3f, RmLight);
                        }
                        break;
                }
            }
        }

        // =====================================================================================  Raikon's
        /// <summary>
        /// Where the bolt will fall: as wide as it is, a border that stands still from the first frame, and what runs in from both of its ends and meets in the middle on the frame it comes. Magenta, because only
        /// leaving it helps, in ink, so that it is seen on any deck.
        /// </summary>
        internal void RemSkyMark(Fighter f, Hazard h) => RemMark(f, h, true);

        /// <summary>The mark of any hazard of his on the deck.</summary>
        internal void RemMark(Fighter f, Hazard h, bool sky = false)
        {
            if (h == null) return;
            bool hard = h.Def.hit == null || h.Def.hit.level == HitLevel.Unblockable;
            float half = h.Def.size.x * .5f;
            Color c = hard ? RmClaw : RmPale;
            Track("RemMark", MeshKit.Alpha, UnderThem(f, 7), 6f, (r, v) =>
            {
                if (h == null || !h.Alive || h.Phase != HazardPhase.Telegraph) return false;
                float u = Mathf.Clamp01(h.Age / (float)Mathf.Max(1, h.TelegraphFrames)), came = TkQuick(u * 6f);
                Vector2 at = new(h.Centre.x, h.transform.position.y + .02f);
                // the ground that will burn is dark, so its border is read against anything
                TkHoop(r, at, half * .5f * came, half * .5f * came, RmInk, .15f);
                RmHoop(r, at, half * came, .018f + .014f * u, c, .15f);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 edge = at + new Vector2(side * half * came, 0f);
                    TkBar(r, edge + Vector2.down * .07f, edge + Vector2.up * (.14f + .34f * u), .034f, RmInk);
                    TkBar(r, edge + Vector2.down * .05f, edge + Vector2.up * (.12f + .32f * u), .018f, c);
                    // crooked veins that run to the middle
                    for (int i = 0; i < 2; i++)
                    {
                        Vector2 to = at + new Vector2(side * half * (1f - u * .96f), (i - .5f) * .07f);
                        RmVein(r, edge, to, (int)(v * 90f) / 2 * 13 + i * 5 + side, .035f, .022f, RmInk, 8, .7f);
                        RmVein(r, edge, to, (int)(v * 90f) / 2 * 13 + i * 5 + side, .035f, .010f, i == 0 ? RmPale : c, 8, .7f);
                    }
                }
                if (!sky) return true;
                // a hair of light from over the picture to the middle of it: this one comes from above
                float top = at.y + 6.5f, low = Mathf.Lerp(top, at.y + .5f, TkQuick(u * 1.2f));
                RmVein(r, new Vector2(at.x, top), new Vector2(at.x, low), (int)(v * 120f) * 7, .05f, .016f + .012f * u, RmInk, 16, 1f);
                RmVein(r, new Vector2(at.x, top), new Vector2(at.x, low), (int)(v * 120f) * 7, .05f, .005f + .007f * u, RmLight, 16, 1f);
                return true;
            });
        }

        /// <summary>The bolt: Raikon's own stroke (<see cref="Jag"/>, struck anew every three frames), in ink, violet and lavender-white, and what it does to the deck.</summary>
        internal void RemSkyBolt(Fighter f, Vector2 at, float half)
        {
            Vector2 foot = new(at.x, at.y + .03f), top = foot + new Vector2(Random.Range(-.5f, .5f), 7.2f);
            var jag = new Jag(top, foot, 17, .42f, 4, Random.Range(1, 1 << 20));
            const float life = .30f;
            Dyn("RemSkyBolt", MeshKit.Alpha, Order + 55, life, false, (r, u) =>
            {
                jag.Strike(Mathf.FloorToInt(u * life / RestrikeSeconds));
                float e = Mathf.Max(StrokeEnvelope(u), .9f * (1f - u * 2.2f));
                if (e <= .2f) return;
                for (int pass = 0; pass < 4; pass++)
                {
                    float w = half * (pass == 0 ? .30f : pass == 1 ? .245f : pass == 2 ? .16f : .075f) * (.3f + .8f * e);
                    Color c = pass == 0 ? RmInk : pass == 1 ? RmMid : pass == 2 ? RmLight : RmPale;
                    PolyStrip(r, jag.main, w * .55f, w, c, false);
                    if (pass < 3) foreach (var fork in jag.forks) PolyStrip(r, fork, w * .5f, .004f, c, false);
                }
            });
            RemDeckBurst(f, at.x, half * 1.1f, 1.05f, RmLight);
            RemDeckRing(f, at.x, half * 2.1f, .44f);
            RemCracks(f, at.x, half * 1.1f, 1.1f);
            RemFlecks(foot + Vector2.up * .2f, Vector2.right, 14, half * .7f, Mathf.RoundToInt(at.x * 19f), .09f, 1.6f, RmLight);
            GameFeel.Shake(.34f);
        }

        /// <summary>Cracks round a place on the deck, which close again.</summary>
        internal void RemCracks(Fighter f, float x, float radius, float seconds)
        {
            Vector2 c = new(x, Floor(f) + .02f);
            int seed = Mathf.RoundToInt(x * 71f);
            Dyn("RemCracks", MeshKit.Alpha, UnderThem(f, 7), seconds, false, (r, u) =>
            {
                float go = TkQuick(u * 7f), left = 1f - Brush.Smooth(.6f, 1f, u);
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < 9; i++)
                    {
                        Vector2 d = KMath.Dir(i * 40f + 30f * TkDie(seed + i));
                        d.y *= .14f;
                        TkCrackLine(r, c, c + d * (radius * (.6f + .5f * TkDie(seed + i * 3))), seed + i * 19, go, (pass == 0 ? .028f : .011f) * left, pass == 0 ? RmInk : RmLight);
                    }
            });
        }

        /// <summary>He comes as Raikon does: a crooked stroke stays behind along the way he went, and sparks where his foot was.</summary>
        internal void RemThunderStep(Fighter f)
        {
            var m = f.move;
            Vector2 from = Hips(f);
            float floor = Floor(f);
            RemDeckRing(f, from.x, .9f, .3f);
            float ends = -1f;
            Vector2 to = from;
            Track("RemThunderStep", MeshKit.Alpha, UnderThem(f, 5), .9f, (r, u) =>
            {
                float now = u * .9f;
                bool goes = Playing(f, m) && now < .22f;
                if (goes) to = Hips(f); else if (ends < 0f) ends = now;
                float left = ends < 0f ? 1f : 1f - (now - ends) / .20f;
                if (left <= 0f) return false;
                int beat = (int)(now * 20f);
                for (int i = 0; i < 3; i++)
                {
                    Vector2 off = Vector2.up * (.34f * (i - 1)), a = new(from.x, Mathf.Max(floor + .1f, from.y + off.y * 1.1f)), b = to + off * .8f;
                    RmVein(r, b, a, beat * 11 + i * 5, .11f, .058f * left, RmInk, 9);
                    RmVein(r, b, a, beat * 11 + i * 5, .11f, .036f * left, i == 1 ? RmLight : RmMid, 9);
                    RmVein(r, b, a, beat * 11 + i * 5, .11f, .014f * left, RmPale, 9);
                }
                return true;
            });
        }

        // =====================================================================================  Akari's
        /// <summary>The frames the three leave him on in the move he is in. The Chorus has its own.</summary>
        static (float a, float b, float c) RmLeaves(string move) => move == A.Chorus ? (84f, 96f, 106f) : (26f, 38f, 48f);

        /// <summary>
        /// A shard: a piece out of one of Akari's rings with the glass of a memory in it. <paramref name="ripe"/>: it is about to leave, and its edge is all light. It can be parried, so it is lavender-white.
        /// </summary>
        static void RmShard(Ribbon r, Vector2 p, float turn, float s, float spin, float ripe)
        {
            if (s < .02f) return;
            Vector2 d = KMath.Dir(turn), n = new(-d.y, d.x);
            // the glass: a long kite, ink, violet, and the half the light falls on
            float wide = s * .46f;
            Vector2 tip = p + d * (s * 1.15f), back = p - d * (s * .78f), up = p + n * wide + d * (s * .12f), low = p - n * wide + d * (s * .04f);
            float g = .020f;
            RmPlate(r, RmInk, tip + d * (g * 1.8f), up + n * g, back - d * (g * 1.4f), low - n * g);
            RmPlate(r, RmMid, tip, up, back, low);
            r.AddTriangle(tip, up, p - d * (s * .08f), RmPale, RmPale, RmPale);
            r.AddTriangle(back, low, p - d * (s * .08f), RmLight, RmLight, RmLight);
            if (ripe > .02f) Brush.Splinter(r, back, tip, 0f, wide * .5f * ripe, .5f, RmPale);
            // and the piece of her ring it hangs in
            for (int k = 0; k < 2; k++)
            {
                float a = spin + k * 180f;
                TkHoop(r, p, s * 1.22f, .030f + s * .05f, RmInk, .9f, a - 6f, a + 104f);
                TkHoop(r, p, s * 1.22f, .012f + s * .05f, k == 0 ? RmPale : RmLight, .9f, a, a + 98f);
            }
        }

        internal void RemShardsRise(Fighter f)
        {
            var m = f.move;
            float start = f.MoveTime;
            var leaves = RmLeaves(m?.id);
            Track("RemShardsRise", MeshKit.Alpha, Order + 45, 2f, (r, _) =>
            {
                if (!Playing(f, m) || f.MoveTime >= leaves.c) return false;
                float t = f.MoveTime - start, came = TkQuick(t / 9f);
                Vector2 c = Chest(f);
                for (int i = 0; i < 3; i++)
                {
                    float goes = i == 0 ? leaves.a : i == 1 ? leaves.b : leaves.c, left = goes - f.MoveTime;
                    if (left <= 0f) continue;
                    float a = 90f - f.facing * (62f * (i - 1)) + 5f * Mathf.Sin(t * .13f + i * 2f), ripe = Mathf.Clamp01(1f - left / 9f);
                    Vector2 p = c + KMath.Dir(a) * (.84f * came), hand = RmPalm(f, out bool behind);
                    p = Vector2.Lerp(p, hand + new Vector2(f.facing * .18f, 0f), ripe * ripe);
                    RmShard(r, p, Mathf.LerpAngle(a, f.facing > 0f ? 0f : 180f, Mathf.Max(ripe, .25f)), .23f * came * (1f + .15f * ripe), t * 5f + i * 120f, ripe);
                    if (ripe > .05f) RmHoop(r, p, Mathf.Lerp(.55f, .26f, ripe), .014f, RmPale);
                }
                return true;
            });
        }

        /// <summary>One in flight: it turns, and leaves three thin lines and the shapes it had behind it.</summary>
        internal void RemShardFlies(Fighter f, Transform rides, float way)
        {
            if (rides == null) return;
            way = way < 0f ? -1f : 1f;
            Vector2 was = rides.position;
            float turn = way > 0f ? 0f : 180f;
            Track("RemShardFlies", MeshKit.Alpha, Order + 45, 6f, (r, u) =>
            {
                if (rides == null) return false;
                float t = u * 6f;
                Vector2 p = rides.position, d = p - was;
                if (d.sqrMagnitude > 1e-6f) turn = Mathf.LerpAngle(turn, KMath.Ang(d), .5f);
                was = p;
                Vector2 on = KMath.Dir(turn), n = new(-on.y, on.x);
                float tail = Mathf.Min(1.15f, t * 9f);
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 a = p + n * (i * .13f) - on * .12f, b = a - on * (tail * (i == 0 ? 1f : .62f));
                    Brush.Splinter(r, b, a, 0f, .036f - .010f * Mathf.Abs(i), .8f, RmInk);
                    Brush.Splinter(r, b, a, 0f, .018f - .006f * Mathf.Abs(i), .8f, i == 0 ? RmPale : RmLight);
                }
                RmShard(r, p, turn, .24f, t * 620f, .35f + .35f * Mathf.Sin(t * 40f));
                return true;
            });
        }

        internal void RemShardBreaks(Vector2 at, float way, bool met)
        {
            int seed = Mathf.RoundToInt(at.x * 83f + at.y * 29f);
            RemFlecks(at, Vector2.up, met ? 9 : 5, .10f, seed, met ? .075f : .05f, met ? 1.3f : .7f, RmLight);
            if (met) RemSpark(at, .42f, 9f, RmPale, 30f);
        }

        /// <summary>The two rings that turn before him, one in the other, against each other. What is thrown into them is thrown back: lavender-white, and only as long as they stand.</summary>
        internal void RemReversalRings(Fighter f)
        {
            var m = f.move;
            float start = f.MoveTime, until = m != null && m.counterTo > 0 ? m.counterTo : 20f;
            Track("RemReversalRings", MeshKit.Alpha, Order + 45, 1.2f, (r, _) =>
            {
                if (!Playing(f, m) || f.MoveTime > until + 6f) return false;
                float t = f.MoveTime - start, came = TkQuick(t / 5f), gone = Mathf.Clamp01((f.MoveTime - until) / 6f), left = came * (1f - gone);
                Vector2 c = RmBefore(f);
                for (int k = 0; k < 2; k++)
                {
                    float rad = (k == 0 ? .58f : .36f) * (came + .25f * gone), way = k == 0 ? 1f : -1f, turn = t * 11f * way;
                    for (int i = 0; i < 3; i++)
                    {
                        float a = turn + i * 120f;
                        TkHoop(r, c, rad, .050f * left, RmInk, 1f, a - 3f, a + 99f);
                        TkHoop(r, c, rad, .030f * left, k == 0 ? RmPale : RmLight, 1f, a, a + 96f);
                        // the cut that has been taken out of each of them
                        Vector2 d = KMath.Dir(a + 108f);
                        Brush.Splinter(r, c + d * (rad - .07f), c + d * (rad + .09f), 0f, .016f * left, .5f, RmPale);
                    }
                }
                RmSpark(r, c, .22f * left, RmPale, t * 9f);
                return true;
            });
        }

        // =====================================================================================  Takashi's
        /// <summary>
        /// The cut that hangs: a hair of lavender-white in ink where the blade went, which grows thicker, and two marks that close on its middle on the frame it opens. As Takashi's, so that whoever has beaten him
        /// can read it.
        /// </summary>
        internal void RemEchoHangs(Fighter f, Transform rides, Vector2 ground, Vector2 size, float seconds)
        {
            var h = rides != null ? rides.GetComponent<Hazard>() : null;
            if (h == null) return;
            float half = Mathf.Max(.6f, size.x * .5f), lean = f.facing * 9f;
            Track("RemEchoHangs", MeshKit.Alpha, Order + 46, 6f, (r, _) =>
            {
                if (h == null || !h.Alive || h.Phase != HazardPhase.Telegraph) return false;
                float near = Mathf.Clamp01(h.Age / (float)Mathf.Max(1, h.TelegraphFrames)), grown = TkQuick(near * 4.5f), w = Mathf.Lerp(.009f, .024f, near * near);
                Vector2 c = RmEchoAt(h.transform.position, size), d = KMath.Dir(lean), n = new(-d.y, d.x), a = c - d * (half * grown), b = c + d * (half * grown);
                Brush.Splinter(r, a, b, .03f, w + .020f, .5f, RmInk);
                Brush.Splinter(r, a, b, .03f, w + .004f, .5f, RmEdge);
                Brush.Splinter(r, a, b, .03f, w * .72f, .5f, RmPale);
                float apart = .78f * (1f - near) + .05f, tall = .13f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 p = c + d * (side * apart);
                    Brush.Splinter(r, p - n * (tall + .025f), p + n * (tall + .025f), 0f, .030f, .5f, RmInk);
                    Brush.Splinter(r, p - n * tall, p + n * tall, 0f, .015f, .5f, RmPale);
                }
                return true;
            });
        }

        /// <summary>The middle of the cut: in the upper part of the box it strikes in, at the height of a breast.</summary>
        static Vector2 RmEchoAt(Vector2 ground, Vector2 size) => ground + Vector2.up * Mathf.Min(1.25f, size.y * .68f);

        internal void RemEchoOpens(Fighter f, Vector2 ground, Vector2 size)
        {
            Vector2 c = RmEchoAt(ground, size), d = KMath.Dir(f.facing * 9f);
            float half = Mathf.Max(.6f, size.x * .5f) * 1.12f;
            int seed = Mathf.RoundToInt(c.x * 47f);
            Dyn("RemEchoOpens", MeshKit.Alpha, Order + 50, .32f, false, (r, u) =>
            {
                float open = u < .12f ? TkQuick(u / .12f) : 1f - Brush.Smooth(.3f, 1f, u), along = half * (.74f + .26f * TkQuick(u * 5f));
                Vector2 a = c - d * along, b = c + d * along;
                TkGash(r, a, b, (.125f * 1.5f + .014f) * open, .03f, seed, .30f, u < .5f ? RmPale : RmLight);
                TkGash(r, a, b, .125f * open, .03f, seed + 41, .36f, RmInk);
                if (u < .12f) Brush.Splinter(r, a, b, .03f, .10f, .5f, RmPale);
                else if (open > .5f) Brush.Splinter(r, a, b, .03f, .010f * open, .5f, RmPale);
            });
            RemFlecks(c, d, 9, half * .7f, seed, .08f, 1.1f, RmLight);
            GameFeel.Shake(.14f);
        }
    }
}
