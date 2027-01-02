using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What the gadgets of the arenas look like while they are at it (ArenaThings.Gadgets.cs): the clock of a bomb, its burst, and the streams of the flamethrowers. All of it is the game's own fire (Flames.cs) in the
    /// paint of the arenas, and everything that says how long and how far is there before it hurts.
    /// </summary>
    public partial class Vfx
    {
        static readonly Color FuseRed = KMath.Hex("#E0301E"), FusePale = KMath.Hex("#FFE9A8"), FuseInk = KMath.Hex("#1A1016"), FuseGold = KMath.Hex("#FFB52A");

        // the strokes of 1, 2 and 3 in a box of 1 by 1, a pair of points each
        static readonly Vector2[][] Digits =
        {
            new Vector2[] { new(.30f, .76f), new(.55f, 1f), new(.55f, 1f), new(.55f, 0f) },
            new Vector2[] { new(.18f, .80f), new(.48f, 1f), new(.48f, 1f), new(.80f, .74f), new(.80f, .74f), new(.18f, 0f), new(.18f, 0f), new(.84f, 0f) },
            new Vector2[] { new(.18f, .92f), new(.50f, 1f), new(.50f, 1f), new(.78f, .76f), new(.78f, .76f), new(.42f, .54f), new(.42f, .54f), new(.82f, .28f), new(.82f, .28f), new(.50f, 0f), new(.50f, 0f), new(.16f, .10f) },
        };

        /// <summary>
        /// A fuse that burns: a flame on the wick that grows, and for a bomb its clock: a ring round it that runs out, the seconds over it, a beat of red with each tick, and for the last of them how far it will
        /// reach on the floor. It goes with the thing wherever that goes, in hands and in flight.
        /// </summary>
        internal void FuseBurns(ArenaThing g, FightContext ctx, float radius)
        {
            bool bomb = g.Kind == Rules.RoadThing.Bomb;
            Vector2 Middle() => g.picture != null ? (Vector2)g.picture.transform.position : g.Centre;
            Vector2 Wick() => g.picture != null ? (Vector2)g.picture.transform.TransformPoint(new Vector3(bomb ? .11f : .10f, bomb ? .29f : .31f, 0f)) : g.Centre + Vector2.up * .3f;
            Track("FuseFlame", Flames.Paint(FlamePaint.Ember), Order + 47, 12f, (r, u) =>
            {
                if (g.Gone || !g.Burns) return false;
                Flames.Stand(r, FlameKind.Lick, Wick() - Vector2.up * .04f, .42f + .34f * (1f - g.Left), u * 12f * (1f + .6f * (1f - g.Left)), g.Flight != null ? -Mathf.Clamp(g.Flight.Velocity.x * .05f, -.4f, .4f) : 0f, wide: 1.15f, afloat: .6f);
                return true;
            });
            if (!bomb) return;
            Track("BombClock", MeshKit.Alpha, Order + 48, 12f, (r, u) =>
            {
                if (g.Gone || !g.Burns) return false;
                Vector2 c = Middle();
                float left = g.Left, since = (ctx.Clock.Frame - g.beat) / 9f, beat = Mathf.Clamp01(1f - since), size = .40f + .05f * beat;
                bool hurry = g.fuse <= 60;
                // what is left of its time, from the top round, over the dark of what is gone
                TkHoop(r, c, size, .040f, FuseInk.WithA(.85f), 1f);
                TkHoop(r, c, size, .024f, Color.Lerp(hurry ? FuseRed : FuseGold, FusePale, beat), 1f, 90f, 90f + 360f * left);
                // each tick goes through it
                if (beat > 0f) TkHoop(r, c, .26f + .34f * (1f - beat), .030f * beat, FuseRed.WithA(beat), 1f);
                int second = Mathf.Clamp(Mathf.CeilToInt(g.fuse / 60f), 1, 3);
                float high = .30f * (1f + .22f * beat);
                Vector2 at = c + new Vector2(-.5f * high, size + .13f);
                var strokes = Digits[second - 1];
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < strokes.Length; i += 2)
                    {
                        Vector2 a = at + strokes[i] * high, b = at + strokes[i + 1] * high, d = (b - a).normalized * (pass == 0 ? .030f : .014f);
                        TkBar(r, a - d, b + d, pass == 0 ? .042f : .022f, pass == 0 ? FuseInk : hurry ? Color.Lerp(FuseRed, FusePale, beat) : FusePale);
                    }
                return true;
            });
            Track("BombReach", MeshKit.Alpha, Order - 6, 12f, (r, u) =>
            {
                if (g.Gone || !g.Burns) return false;
                if (g.fuse > 52 || g.Holder != null || g.Flight != null) return true;
                float near = 1f - g.fuse / 52f, floor = g.Feet.y + .02f;
                bool on = g.fuse / 5 % 2 == 0;
                for (int pass = 0; pass < 2; pass++)
                    TkHoop(r, new Vector2(g.Feet.x, floor), radius * Mathf.Lerp(.55f, 1f, Brush.Out(near)), pass == 0 ? .045f : .022f, pass == 0 ? FuseInk.WithA(.8f) : on ? FuseRed : FusePale, .12f);
                return true;
            });
        }

        /// <summary>It goes off: the burst itself, a second one that is thrown out by it, fire that lies on the floor for a moment, pieces and smoke.</summary>
        internal void ArenaBlast(Vector2 at, float radius, float floor)
        {
            bool low = at.y - floor < radius;
            float ground = low ? floor - .02f : float.NegativeInfinity;
            FireBurst(at + Vector2.up * .12f, radius * 1.12f, FlamePaint.Ember, .62f, Order + 36, ground);
            FireBurst(at + new Vector2(radius * .16f, radius * .30f), radius * .72f, FlamePaint.Ember, .84f, Order + 35, ground);
            Ring(at, radius * .2f, radius * 1.15f, .12f, new Color(1f, .72f, .36f), .26f, true);
            Star(at, 1.15f, FusePale, FuseGold, .10f, 8, true, Order + 58);
            if (low)
                Dyn("ArenaBlastFire", Flames.Paint(FlamePaint.Ember), Order + 31, .95f, false, (r, u) =>
                {
                    float up = Brush.Out(Mathf.Clamp01(u * 6f)), gone = Brush.Smooth(.35f, 1f, u), half = radius * (.55f + .4f * Brush.Out(u));
                    Flames.Ground(r, at.x - half, at.x + half, floor - .02f, .95f * up * (1f - .4f * u), u * .95f, .3f, gone * .8f);
                });
            for (int i = 0; i < 9; i++) Puff(at + KMath.Dir(i * 40f) * (radius * .35f), KMath.Dir(i * 40f) * 1.7f + Vector2.up * .9f, new Color(.16f, .12f, .13f, .62f), .42f + .2f * Hash(i, 3), .9f + .3f * Hash(i, 5));
            for (int i = 0; i < 16; i++) Embers(at, KMath.Dir(i * 22.5f + 8f * Hash(i, 2)) * (3f + 4f * Hash(i, 4)), i % 3 == 0 ? FusePale : FuseGold, .05f + .05f * Hash(i, 6), .5f + .5f * Hash(i, 7));
        }

        /// <summary>A stream from its first sputter to its last spark: a flame at the mouth and two rails of light on the floor as far as it will come, then the fire, and embers that rise off it.</summary>
        internal void ArenaStreams(ArenaStream s, FightContext ctx)
        {
            Track("StreamWarns", MeshKit.Alpha, Order - 5, 8f, (r, _) =>
            {
                if (s.over || s.age >= s.warns + ArenaStream.Opens) return false;
                float near = s.Near, far = s.length * Brush.Out(Mathf.Clamp01(near * 2.2f));
                bool last = s.warns - s.age < 14 && s.age / 3 % 2 == 0;
                for (int pass = 0; pass < 2; pass++)
                {
                    Color c = pass == 0 ? FuseInk.WithA(.8f) : last ? FusePale : Color.Lerp(FuseGold, FuseRed, near);
                    TkBar(r, new Vector2(s.mouth.x, s.floor + .03f), new Vector2(s.mouth.x + s.way * far, s.floor + .03f), pass == 0 ? .038f : .018f, c);
                    // arrows that run the way it will come
                    for (int i = 0; i < 4; i++)
                    {
                        float x = far * Mathf.Repeat(i * .25f + s.age * .022f, 1f);
                        Vector2 p = new(s.mouth.x + s.way * x, s.floor + .03f);
                        for (int side = -1; side <= 1; side += 2) TkBar(r, p + new Vector2(-s.way * .13f, side * .075f + .075f), p + Vector2.up * .075f, pass == 0 ? .034f : .016f, c);
                    }
                }
                return true;
            });
            Track("StreamPilot", Flames.Paint(FlamePaint.Ember), Order + 35, 8f, (r, u) =>
            {
                if (s.over || s.age >= s.warns) return false;
                float flicker = .55f + .45f * Mathf.Sin(s.age * .9f) * Mathf.Sin(s.age * .37f);
                Flames.Stand(r, FlameKind.Lick, s.mouth - new Vector2(s.way * .02f, .08f), (.30f + .55f * s.Near * flicker), u * 8f, s.way * .2f * s.Near, turn: -s.way * 50f * s.Near, wide: 1.1f, afloat: .5f);
                return true;
            });
            int last = -1;
            Track("Stream", Flames.Paint(FlamePaint.Ember), Order + 36, 8f, (r, _) =>
            {
                if (s.over) return false;
                if (s.age <= s.warns) return true;
                float clock = ctx.Clock.Frame / 60f, open = s.Open, shut = s.Shut;
                // it comes out a little over what it burns, which is fair to whoever jumps it
                Flames.Stream(r, s.mouth, new Vector2(s.way, .07f), s.length * 1.04f, clock, open, shut, 1.05f, floor: s.floor - .02f);
                float from = s.mouth.x + s.way * s.length * (.18f + .8f * shut), to = s.mouth.x + s.way * s.length * .96f * open;
                if (Mathf.Abs(to - from) > .3f && (to - from) * s.way > 0f) Flames.Ground(r, Mathf.Min(from, to), Mathf.Max(from, to), s.floor - .02f, .50f, clock, .3f, .25f + .5f * shut, s.way * .25f);
                if (s.age / 3 != last && shut < .5f)
                {
                    last = s.age / 3;
                    Embers(s.mouth + new Vector2(s.way * s.length * open * Random.Range(.3f, 1f), Random.Range(0f, .5f)), new Vector2(s.way * Random.Range(.6f, 2.4f), Random.Range(.5f, 1.9f)), Random.value < .3f ? FusePale : FuseGold, Random.Range(.03f, .07f), Random.Range(.4f, .9f));
                }
                return true;
            });
        }

        /// <summary>Oil that burns on a floor, as long as its <see cref="Hazard"/> does.</summary>
        internal void FloorBurns(Hazard h, float wide)
        {
            float shut = -1f;
            Track("FloorBurns", Flames.Paint(FlamePaint.Ember), Order + 33, 8f, (r, u) =>
            {
                float now = u * 8f, gone = 0f;
                if (h != null && h.Alive) { if (!h.Struck) return true; shut = now; }
                else if (shut < 0f || (gone = (now - shut) / .3f) >= 1f) return false;
                var at = h != null ? h.Centre : default;
                if (h == null) return false;
                float floor = h.transform.position.y, up = Mathf.Clamp01((h.Age - h.TelegraphFrames) / 8f);
                Flames.Ground(r, at.x - wide * .56f, at.x + wide * .56f, floor - .02f, .92f * (.4f + .6f * up), now, .2f, gone * .8f);
                return true;
            });
        }
    }
}
