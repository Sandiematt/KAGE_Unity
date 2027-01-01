using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The effects of Total Eclipse (<see cref="TotalEclipseArt"/>): the way each crescent goes, the silver ring and the golden one that run round the foe and are drawn in with every blow, and the black
    /// disc they shut into, with a corona as thin as a hair. No rays: those belong to the wave and the Corona of his moves. Behind them all is <see cref="TotalEclipseScene"/>.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>One Total Eclipse, told by the art on every drawn frame what it is at; the layers below only read it. Its places are the pen's (<see cref="NisshokuArtPen"/>).</summary>
        internal sealed class NisshokuArtCast
        {
            const float Never = 1e6f;

            public float face = 1f, deck;
            /// <summary>The frame of the art, with its fraction.</summary>
            public float frame;
            /// <summary>The middle of the foe's chest, Kage's feet, and the arc of each crescent.</summary>
            public Vector2 hub, feet, sun, moon;
            /// <summary>The frames on which each of the two rings was first thrown, and the last blow.</summary>
            public float silverAt = Never, goldAt = Never, pulledAt = -Never;
            /// <summary>How near totality is, 0 to 1, and the notches it has gone since everything stood still.</summary>
            public float near;
            public int clicks;
            /// <summary>The frame both have shut, below 0 until then.</summary>
            public float shutAt = -1f;
            public bool cut, over;

            /// <summary><see cref="near"/> and <see cref="clicks"/> as they are drawn: they snap, but not within one frame.</summary>
            public float Near { get; private set; }
            public float Clicked { get; private set; }
            /// <summary>What is left of it, 1 to 0: an art broken off is out of the air in six frames.</summary>
            public float Left { get; private set; } = 1f;

            internal void Run(float dt)
            {
                Near = Mathf.Lerp(Near, near, 1f - Mathf.Exp(-dt * 16f));
                Clicked = Mathf.Lerp(Clicked, clicks, 1f - Mathf.Exp(-dt * 34f));
                if (cut) Left = Mathf.Max(0f, Left - dt * 10f);
            }
        }

        const int NisshokuArtFront = Order + 46, NisshokuArtGlow = Order + 50;
        static int NisshokuArtBehind(Fighter f) => f != null && f.rig != null ? BehindBoth(f, 26) : FightBuilder.FoeSortOrder - 26;

        int _nisshokuArtBehind;

        /// <summary>The rings and the ways of the blades for one art. They are drawn until it says it is over, or for as long as is left of it when it is cut.</summary>
        internal NisshokuArtCast NisshokuArtBegin(Fighter f, float face)
        {
            var c = new NisshokuArtCast { face = face, deck = f.rig != null ? f.rig.groundY : 0f };
            _nisshokuArtBehind = NisshokuArtBehind(f);
            void Layer(string name, int order, bool light, System.Action<NisshokuArtPen, NisshokuArtCast> draw) =>
                Track(name, light ? AddHDR(1.9f) : MeshKit.Alpha, order, 60f, (rib, u) =>
                {
                    if (c.over || c.Left <= 0f) return false;
                    draw(new NisshokuArtPen(rib, c.face, c.deck + .01f), c);
                    return true;
                });
            // the first one keeps the time of a cut
            Layer("Total Eclipse, far", _nisshokuArtBehind - 2, false, static (pen, cast) =>
            {
                cast.Run(GameFeel.paused ? 0f : Mathf.Clamp(Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime, 1f / 240f, .05f));
                NisshokuArtRings(pen, cast, false);
                NisshokuArtWheel(pen, cast, false);
            });
            Layer("Total Eclipse, near", NisshokuArtFront, false, static (pen, cast) =>
            {
                NisshokuArtRings(pen, cast, true);
                NisshokuArtSwings(pen, cast);
                NisshokuArtWheel(pen, cast, true);
            });
            Layer("Total Eclipse, light", NisshokuArtGlow, true, NisshokuArtLight);
            return c;
        }

        /// <summary>The art is over; <paramref name="cut"/>: broken off, and what is in the air is gone within six frames.</summary>
        internal void NisshokuArtEnd(NisshokuArtCast c, bool cut)
        {
            if (c == null) return;
            if (cut) c.cut = true;
            else c.over = true;
        }

        /// <summary>An effect of its own in real frames, so that it blooms through the hit-stop. It goes with the art when that is cut. <paramref name="draw"/>: pen, frame, what is left.</summary>
        void NisshokuArtShot(NisshokuArtCast c, string name, int order, bool light, float frames, System.Action<NisshokuArtPen, float, float> draw)
        {
            float cutAt = -1f;
            DynFx fx = null;
            fx = Dyn(name, light ? AddHDR(1.9f) : MeshKit.Alpha, order, frames / 60f, true, (rib, u) =>
            {
                float frame = u * frames;
                if (c.cut && cutAt < 0f) cutAt = frame;
                float left = cutAt < 0f ? 1f : 1f - (frame - cutAt) / 6f;
                if (left <= 0f) { if (fx != null) fx.life = Mathf.Min(fx.life, fx.t); return; }
                draw(new NisshokuArtPen(rib, c.face, c.deck + .01f), frame, left);
            });
        }

        static float NisshokuArtOut(float t) => KMath.Apply(Ease.OutExpo, Mathf.Clamp01(t));

        // =====================================================================================
        //  THE RINGS ROUND THE FOE
        // =====================================================================================
        /// <summary>
        /// A silver crescent runs round the foe, and a golden one against it. Each blow draws them in. When he is down on the deck they stand up, silver to the left as in the sky, and shut in the sky's
        /// own notches.
        /// </summary>
        static void NisshokuArtRings(NisshokuArtPen pen, NisshokuArtCast c, bool near)
        {
            if (c.shutAt >= 0f) return;
            float stand = KMath.Smooth01((c.frame - TotalEclipseArt.Deck) / (TotalEclipseArt.Clicks[0] - TotalEclipseArt.Deck - 1f)), struck = Mathf.Clamp01(1f - (c.frame - c.pulledAt) / 7f);
            bool whole = stand > .45f;
            if (whole && near) return;              // upright it stands behind them both
            float rx = Mathf.Lerp(Mathf.Lerp(1.4f, .86f, c.Near) * (1f - .1f * struck), 1.02f, stand), ry = Mathf.Lerp(rx * .27f, 1.02f, stand);
            float depth = Mathf.Lerp(.15f, .19f, stand) * (1f + .35f * struck), half = Mathf.Lerp(78f, 62f + 9.2f * c.Clicked, stand);
            float left = c.face > 0f ? 180f : 0f;
            One(c.silverAt, true, -19f, 200f + c.frame * 8.5f, left);
            One(c.goldAt, false, 21f, -20f - c.frame * 7.5f, left + 180f);

            void One(float since, bool moon, float lean, float runs, float stands)
            {
                float age = c.frame - since;
                if (age < 0f) return;
                float open = NisshokuArtOut((age + 1f) / 12f);
                Vector2 at = c.hub + new Vector2(0f, (moon ? .12f : -.1f) * (1f - stand));
                float mid = stand <= 0f ? runs : stand >= 1f ? stands : runs + Mathf.DeltaAngle(runs, stands) * stand;
                pen.Orbit(at, rx * Mathf.Lerp(1.5f, 1f, open), ry * Mathf.Lerp(1.5f, 1f, open), lean * (1f - stand), mid, half * open, depth * open * c.Left, moon, near, whole, c.Left);
            }
        }

        // =====================================================================================
        //  THE WAY OF THE BLADES
        // =====================================================================================
        /// <summary>
        /// A swing: the frame it lands on, whose it is (1 the moon's, 2 the sun's, 3 both), the middle of its round from his feet, the way it turns (1 is against the clock for a man who looks to the
        /// right), how far round it is drawn and how deep it is.
        /// </summary>
        readonly struct NisshokuArtSwing
        {
            public readonly int hit, whose;
            public readonly Vector2 middle;
            public readonly float way, degrees, depth;
            public NisshokuArtSwing(int hit, int whose, float x, float y, float way, float degrees, float depth) =>
                (this.hit, this.whose, middle, this.way, this.degrees, this.depth) = (hit, whose, new Vector2(x, y), way, degrees, depth);
        }

        static readonly NisshokuArtSwing[] NisshokuArtWays =
        {
            new(TotalEclipseArt.Hook, 1, -.04f, 1.2f, 1f, 160f, .2f),
            new(TotalEclipseArt.Upper, 2, .1f, 1.05f, 1f, 185f, .28f),
            new(TotalEclipseArt.Launch, 2, .02f, 1.25f, 1f, 200f, .32f),
            new(TotalEclipseArt.Retreat, 1, -.02f, 1.1f, 1f, 165f, .22f),
            new(TotalEclipseArt.Shoulder, 2, 0f, .98f, -1f, 200f, .34f),
            new(TotalEclipseArt.Dive, 3, -.02f, 1.1f, -1f, 175f, .3f),
            new(TotalEclipseArt.Finisher, 3, -.06f, 1f, -1f, 190f, .32f),
        };

        const float NisshokuArtComes = 3f, NisshokuArtGoes = 9f;

        /// <summary>How much of a swing there is now: how far it is drawn, and what is left of it.</summary>
        static bool NisshokuArtShown(in NisshokuArtSwing s, float frame, out float drawn, out float left)
        {
            float t = frame - s.hit;
            drawn = Mathf.Clamp01((t + NisshokuArtComes) / NisshokuArtComes);
            left = 1f - KMath.Smooth01((t - 1f) / NisshokuArtGoes);
            return t > -NisshokuArtComes && left > .02f;
        }

        /// <summary>The arcs end on the drawn blades themselves, and wane from their old end.</summary>
        static void NisshokuArtSwings(NisshokuArtPen pen, NisshokuArtCast c)
        {
            foreach (var s in NisshokuArtWays)
            {
                if (!NisshokuArtShown(s, c.frame, out float drawn, out float left)) continue;
                Vector2 mid = c.feet + s.middle;
                float span = s.degrees * drawn * (.35f + .65f * left), depth = s.depth * (.3f + .7f * drawn) * (.25f + .75f * left) * c.Left;
                if ((s.whose & 1) != 0) One(c.moon, true, s.whose == 3 ? .14f : 0f, s.way);
                if ((s.whose & 2) != 0) One(c.sun, false, 0f, s.way);

                void One(Vector2 blade, bool moon, float out_, float way)
                {
                    Vector2 r = blade - mid;
                    float head = KMath.Ang(r), radius = Mathf.Clamp(r.magnitude + out_, .45f, 1.25f), tail = head - way * span, fade = Mathf.Min(1f, left * 1.6f) * c.Left;
                    if (moon) pen.Moon(mid, radius, tail, head + way * 9f, depth, fade);
                    else pen.Sun(mid, radius, tail, head + way * 9f, depth, depth * .75f * left, fade);
                }
            }
        }

        /// <summary>Into the last blow he goes once round himself, and both blades with him: silver and gold run round him, a half turn apart.</summary>
        static void NisshokuArtWheel(NisshokuArtPen pen, NisshokuArtCast c, bool near)
        {
            float t = (c.frame - TotalEclipseArt.Turn) / (TotalEclipseArt.Finisher - TotalEclipseArt.Turn - 1f);
            if (t <= 0f || t >= 1f) return;
            float open = KMath.Smooth01(t * 3f) * (1f - KMath.Smooth01((t - .8f) / .2f)), spin = -380f * t * t;
            Vector2 at = c.feet + new Vector2(0f, 1.05f);
            pen.Orbit(at, .98f, .25f, -6f, 190f + spin, 76f * open, .17f * open * c.Left, true, near, false, c.Left);
            pen.Orbit(at, .9f, .23f, 7f, 10f + spin, 76f * open, .17f * open * c.Left, false, near, false, c.Left);
        }

        static void NisshokuArtLight(NisshokuArtPen pen, NisshokuArtCast c)
        {
            float k = NisshokuArtPen.Light * c.Left;
            // both crescents answer the sky as he lifts them
            float lifted = (c.frame - TotalEclipseArt.Raise) / 12f;
            if (lifted > 0f && lifted < 1f)
            {
                float a = Mathf.Sin(Mathf.PI * lifted) * k;
                pen.Glint(c.moon, KMath.Dir(70f - 30f * lifted), .42f * Mathf.Sin(Mathf.PI * lifted), NisshokuArtPen.Pale.WithA(.9f * a));
                pen.Glint(c.sun, KMath.Dir(110f + 30f * lifted), .3f * Mathf.Sin(Mathf.PI * lifted), NisshokuArtPen.Hot.WithA(.7f * a));
            }
            // the edge the blade has just left
            foreach (var s in NisshokuArtWays)
            {
                if (!NisshokuArtShown(s, c.frame, out float drawn, out float left) || left < .45f) continue;
                Vector2 mid = c.feet + s.middle, r = ((s.whose & 2) != 0 ? c.sun : c.moon) - mid;
                float head = KMath.Ang(r);
                pen.Sickle(mid, Mathf.Clamp(r.magnitude, .45f, 1.25f) + .004f, head - s.way * s.degrees * .6f * drawn, head + s.way * 6f, .05f,
                    (s.whose == 1 ? NisshokuArtPen.Pale : NisshokuArtPen.Hot).WithA((left - .45f) * 1.5f * k));
            }
        }
    }
}
