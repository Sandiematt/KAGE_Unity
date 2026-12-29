using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The one wind of the stage on show (the owner, 2026-12-29: "raikon wind physics feels like a loop, make it flowyyy"). Before it every piece had a clock of its own: the streamers a sine of two
    /// seconds, the storm bank a steady slide the other way, his cloth the 2.7 seconds of his drawings. Now what the air moves asks here, so clouds, streamers, embers, the ribbons and leaves
    /// of <see cref="StormGusts"/> and his cloak agree on the way it blows and feel the same gust, each a moment later the further down the wind it stands.
    /// <para>
    /// It blows to the right, the way the rain slants. <see cref="Level"/> 0 is the breeze of an ordinary stage and 1 the gale of the Final Overload; <see cref="Blow"/> asks for a level and the air
    /// gets there over about two seconds. The gusts are <see cref="Wind"/>'s noise: they build and die and never come round again. It draws no random numbers, and nothing of the fight reads it:
    /// the phases' wind on the rigs (<see cref="PhaseDef.wind"/>) is what it was.
    /// </para>
    /// </summary>
    public static class StageWind
    {
        const float Rises = 0.5f;           // levels a second
        // The rate stays: it multiplies the time, and to change it would throw the gusts along. A stronger wind is faster and gustier, not quicker to turn.
        static readonly Wind Breeze = Wind.Blowing(new Vector2(0.55f, 0.02f), 0.8f, 173, 0.8f), Gale = Wind.Blowing(new Vector2(3.1f, 0.12f), 4.6f, 173, 0.8f);

        static float _level, _asked, _seen;

        /// <summary>Seconds on the clock the gusts go by. It stands still in a hit-stop, as everything it blows does.</summary>
        public static float Now => Application.isPlaying ? Time.time : 0f;

        /// <summary>How hard it blows now, 0 to 1.</summary>
        public static float Level
        {
            get
            {
                float now = Now;
                if (now != _seen) _level = Mathf.MoveTowards(_level, _asked, Rises * Mathf.Abs(now - _seen));
                _seen = now;
                return _level;
            }
        }

        /// <summary>Asks for a level, 0 to 1. The storm that raised the wind asks for 0 as it goes.</summary>
        public static void Blow(float level)
        {
            _ = Level;          // up to now at the old one
            _asked = Mathf.Clamp01(level);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => _level = _asked = _seen = 0f;

        static Wind Blowing
        {
            get
            {
                float level = Level;
                var wind = Breeze;
                wind.steady = Vector2.Lerp(Breeze.steady, Gale.steady, level);
                wind.gust = Mathf.Lerp(Breeze.gust, Gale.gust, level);
                return wind;
            }
        }

        /// <summary>A gust at a world x and a time, 0 (a lull) to 1 (its height). The noise keeps to the middle, so its ends are drawn out: there are real lulls and real blasts.</summary>
        public static float Gust(float x, float time) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.82f, Breeze.GustAt(time, x)));

        public static float Gust(float x) => Gust(x, Now);

        /// <summary>The air at a place, eddies and all, m/s.</summary>
        public static Vector2 At(Vector2 at) => Blowing.Flow(Now, at, 0.35f + 2f * Level);

        /// <summary>How hard it blows at a world x, gust included: about 0.2 in the breeze's lulls to 1 in a blast of the gale.</summary>
        public static float Force(float x, float time) => Mathf.Lerp(0.2f + 0.25f * Gust(x, time), 0.5f + 0.5f * Gust(x, time), Level);

        public static float Force(float x) => Force(x, Now);
    }
}
