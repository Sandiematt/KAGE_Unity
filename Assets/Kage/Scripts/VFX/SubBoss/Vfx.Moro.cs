using UnityEngine;
using static Kage.ActOnePlaces;
using static Kage.MoroAbilities;
using static Kage.MoroCues;
using static Kage.GonryuCues;

namespace Kage
{
    public partial class Vfx
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterMoro()
        {
            foreach (string id in new[] { LayTheLine, LongSpan, Tap, SlackWire, TripWire, TakeUpSlack, DeadWeight, CallItIn,
                OpenValve, StandClear, Crossover, TwoCircuits, OverTheHump, Backlash, BothWays, OverheadLine, ReelIn, Breaker, Surge })
                WardenBeats(Bind, id);
            foreach (string id in new[] { PipeElbow, Porcelain, ShortCircuit, HighLow, BetweenHands })
                WardenBeats(Bind, id, 2);
            WardenBeats(Bind, EverythingOn, 3);
            foreach (string cue in new[] { Haul + Windup, Haul + Release, HaulOn, DeckMark, DeckLive, DeckShock, Struck, Dark,
                LitAgain, LitDies, SpanOut, SpanArch, SpanDown, ValveTurns, ValveBurst, ValveShut, SurgeBurst, CircuitOpen, CircuitSet,
                CircuitShut, CircuitSpent, LineHigh, LineLow, CoppersMeet, CoppersPart, LinesQuiet, CopperBites, LineTight, EverythingHigh,
                EverythingLow, EverythingArch, EverythingDown, UnwindBite, UnwindHaul, UnwindBurst, UnwindCoat, UnwindReady })
                Bind(cue);

            static void Bind(string cue)
            {
                string sound = cue switch
                {
                    DeckMark or ValveTurns or CircuitSet => "boss_moro_charge",
                    DeckLive or CircuitShut => "boss_moro_live",
                    DeckShock or EverythingDown or SurgeBurst or UnwindBurst => "boss_moro_discharge",
                    Struck => "boss_moro_ground",
                    Dark or LitDies or LinesQuiet or CircuitSpent or ValveShut => "boss_moro_trip",
                    LitAgain or UnwindReady or LineHigh or EverythingHigh or CoppersPart => "boss_moro_light",
                    SpanOut or LineLow or EverythingLow or UnwindCoat => "boss_moro_drag",
                    SpanArch or EverythingArch or LineTight or CircuitOpen => "boss_moro_tension",
                    HaulOn or UnwindHaul => "boss_moro_reel",
                    ValveBurst => "boss_moro_vent",
                    SpanDown or CoppersMeet or CopperBites or UnwindBite => "boss_moro_copper",
                    DeadWeight + Release or PipeElbow + Release or BetweenHands + Release or StandClear + Release
                        or Backlash + Release or ReelIn + Release => "boss_moro_piston",
                    Breaker + Release or Porcelain + Release => "boss_moro_clog",
                    // Named cues on the same frame own the stroke.
                    Haul + Release or OpenValve + GonryuCues.Contact or OpenValve + Fade or Surge + GonryuCues.Contact
                        or ShortCircuit + GonryuCues.Contact + "2" or ShortCircuit + Fade => null,
                    _ when cue.EndsWith(Windup, System.StringComparison.Ordinal) => "boss_moro_relay",
                    _ when cue.EndsWith(Release, System.StringComparison.Ordinal) => "boss_moro_whip",
                    _ when cue.EndsWith(Fade, System.StringComparison.Ordinal) => "boss_moro_spent",
                    _ => "boss_moro_snap",
                };
                EffectCues.Register(cue, (Vector2 pos, in CueArgs a) =>
                {
                    if (sound != null) a.owner?.CombatAudio?.PlayAt(pos, sound);
                    I?.MoroCue(cue, pos, a);
                });
            }
        }

        static Vector2 Copper(Fighter f, bool left)
        {
            if (left && OffWeapon(f, 1, out var p)) return p;
            return Weapon(f, 1);
        }

        /// <summary>What strikes in this window, in the drawing: a copper, a fist, the mouth of the pipe.</summary>
        static Vector2 MoroEnd(Fighter f, HitWindow w)
        {
            if (w == null) return HandR(f);
            if (f.move.id == OpenValve) return Pipe(f);
            return w.points[0] == HitPoint.Blade ? Copper(f, MoroSmall(f.move, w)) : ActOnePlaces.Contact(f, w);
        }

        /// <summary>His tell sits on what will strike: the copper crackles, more the nearer it is. When the copper is over the top of the picture, the fist that holds the line does.</summary>
        static void MoroWarning(Ribbon r, Fighter f, HitWindow w, float size)
        {
            for (int line = 0; line < 2; line++)
            {
                bool small = line == 1, both = MoroBoth(f.move, w);
                if (w.points[0] != HitPoint.Blade)
                {
                    if (!small) MoroSparks(r, MoroEnd(f, w), Vector2.right * f.facing, f.MoveTime, size);
                    continue;
                }
                if (!both && small != MoroSmall(f.move, w)) continue;
                if (Copper(f, small).y < Floor(f) + 3.1f) MoroCopper(r, f, small, f.MoveTime, size);
                else MoroSparks(r, small ? HandL(f) : HandR(f), Vector2.up, f.MoveTime, size * .8f);
            }
        }

        internal void MoroGlint(Fighter f)
        {
            if (f?.rig == null || f.move == null || f.move.id is Backlash or Surge) return;
            Now(f);
            WardenRide("MoroGlint", f, f.MoveTime + 9, (r, u) =>
            {
                var w = Window(f, 60);
                if (w != null && w.level != HitLevel.Unblockable && f.MoveTime < w.from - 2f) MoroWarning(r, f, w, .85f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(.15f + u * .85f)));
            });
        }

        // The coppers alight for a few frames: they have met, bitten, or been turned away from each other.
        void MoroAlight(Fighter f, bool great, bool small, float frames, float size) =>
            WardenRide("MoroAlight", f, f.MoveTime + frames, (r, u) =>
            {
                if (great) MoroCopper(r, f, false, f.MoveTime, size * (1f - u * u));
                if (small) MoroCopper(r, f, true, f.MoveTime, size * (1f - u * u));
            });

        // The light comes home along the line he pulls on, once or again and again.
        void MoroHome(Fighter f, float until, float times) =>
            WardenRide("MoroPull", f, until, (r, u) =>
            {
                if (MoroCables.Take(f, false)) MoroRunner(r, Mathf.Repeat(u * times, 1f) * 1.3f, .9f, f.MoveTime, Floor(f), true);
            });

        // The two places the gap of Short Circuit lies between: on each cable, as high over the deck as what bites there. When he lifts the coppers the places stay where they were.
        static Vector2 MoroStands(Fighter f, float ahead) => new(f.Pos.x + f.facing * ahead, Floor(f) + Current);
        static void MoroGap(Fighter f, ref Vector2 near, ref Vector2 far)
        {
            float high = near.y;
            // the small hand's cable stands at the far copper, the great one's at the near
            if (MoroCables.Take(f, false)) Hold(ref near);
            if (MoroCables.Take(f, true)) Hold(ref far);
            void Hold(ref Vector2 at)
            {
                Vector2 on = MoroCables.Over(high);
                if (Mathf.Abs(on.y - high) < .02f && Mathf.Abs(on.x - at.x) < .4f) at = on;
            }
        }

        void MoroCue(string cue, Vector2 pos, in CueArgs a)
        {
            if (cue == DeckMark) { MoroDeck(pos, a); return; }
            if (cue is DeckLive or DeckShock) return; // The mark draws what bites, all of it.
            var f = a.owner;
            if (f?.rig == null || f.move == null) return;
            Now(f);
            var m = f.move;
            Vector2 d = Vector2.right * f.facing;
            switch (cue)
            {
                case Struck:
                    // It is all inside him: he is white for a few frames, and the copper that brought it home spits.
                    f.rig.Flash(MoroFlashed, 1f, 7f);
                    MoroAlight(f, true, m.id == GroundedOpen, 9f, 1.05f);
                    return;
                case Dark: case LitDies: case LinesQuiet:
                    float gone = f.MoveTime, back = cue == Dark ? 100f : cue == LinesQuiet ? m.hits[0].from : Mathf.Min(m.total, gone + 70f);
                    WardenRide("MoroOut", f, back, (r, u) =>
                    {
                        MoroUnlit(r, f);
                        MoroSmoke(r, Lantern(f), f.MoveTime, (f.MoveTime - gone) / 22f, Mathf.Clamp01((back - f.MoveTime) / 16f));
                    });
                    return;
                case LitAgain: case UnwindReady:
                    WardenRide("MoroLit", f, f.MoveTime + 10, (r, u) => MoroSparks(r, Lantern(f), Vector2.up, f.MoveTime, .8f * (1f - u * u)));
                    return;
                case UnwindBite: case CopperBites: case SpanDown: case EverythingDown:
                    MoroAlight(f, true, cue == EverythingDown, 11f, 1.1f); return;
                // His heights are told by the copper that strikes there (MoroWarning), not by a mark in the air.
                case SpanOut: case SpanArch: case EverythingArch: case LineHigh: case LineLow: case EverythingHigh: case EverythingLow: return;
                case CoppersMeet: MoroAlight(f, true, true, 10f, 1.1f); return;
                case CircuitOpen: case CoppersPart: MoroAlight(f, true, true, 10f, .8f); return;
                case CircuitSet:
                    // A thin thread hangs between the two cables and trembles. It is drawn in as the current comes.
                    Vector2 near = MoroStands(f, NearCopper), far = MoroStands(f, FarCopper);
                    WardenRide("MoroGap", f, m.hits[1].from, (r, u) =>
                    {
                        MoroGap(f, ref near, ref far);
                        float sag = (.27f - .2f * u * u) * Mathf.Min(1f, u * 6f + .3f), shake = .012f + .035f * u;
                        WardenInk.Start();
                        for (int i = 0; i <= 18; i++)
                        {
                            float x = i / 18f, hang = 4f * x * (1f - x), w = .009f + .016f * u;
                            WardenInk.To(Vector2.Lerp(near, far, x) + Vector2.up * (hang * (shake * Mathf.Sin(x * 19f + f.MoveTime * 1.9f) - sag)), w, w);
                        }
                        WardenInk.Lay(r, -1, 1, .016f + .006f * u, MoroInk, MoroInk);
                        WardenInk.Lay(r, -1, 1, 0, MoroJade, MoroWhite);
                        float size = .3f + .55f * u;
                        MoroCopper(r, f, false, f.MoveTime, size);
                        MoroCopper(r, f, true, f.MoveTime, size);
                    });
                    return;
                case CircuitShut:
                    Vector2 one = MoroStands(f, NearCopper), two = MoroStands(f, FarCopper);
                    WardenRide("MoroCircuit", f, m.hits[1].to + 1, (r, u) =>
                    {
                        MoroGap(f, ref one, ref two);
                        // for its first two frames it is one straight bar of light: it has snapped tight
                        float t = f.MoveTime, snap = Mathf.Clamp01(1f - (t - m.hits[1].from) / 3f), last = Mathf.Clamp01((m.hits[1].to + 1 - t) / 3f);
                        MoroBolt(r, one, two, t, (.062f + .03f * snap) * (.45f + .55f * last), .1f * (1f - snap));
                        int roll = (int)(t / 3f) * 3;
                        for (int i = 0; i < 3; i++)
                        {
                            float x = (i + .25f + .5f * Hash(roll + i, 5)) / 3f, up = (roll / 3 + i) % 2 == 0 ? 1f : -1f;
                            MoroFork(r, Vector2.Lerp(one, two, x), new Vector2(.5f - Hash(roll + i, 8), up).normalized, .32f * last, .9f, roll + i * 5);
                        }
                    });
                    return;
                case CircuitSpent: return;
                case ValveTurns:
                    WardenRide("MoroValve", f, m.hits[0].from, (r, u) => MoroSparks(r, Pipe(f), d, f.MoveTime, .4f + .6f * u)); return;
                case ValveBurst: case SurgeBurst:
                    // What the pipe lets go lies along the blow, as far as it bites; the shove goes out of him both ways.
                    WardenRide("MoroPressure", f, m.hits[0].to + 1, (r, u) =>
                    {
                        bool round = cue == SurgeBurst;
                        Vector2 p = f.Pos + Vector2.up * .95f;
                        int roll = (int)(f.MoveTime / 3f) * 3;
                        float thin = 1f - u * u;
                        for (int s = round ? -1 : 1; s <= 1; s += 2)
                            for (int i = -1; i <= 1; i++)
                            {
                                // out of him in a fan, no two of a length
                                Vector2 from = round ? p + d * (s * .3f) + Vector2.up * (i * .13f + .05f * s) : Pipe(f);
                                Vector2 to = p + d * (s * (i == 0 ? 1.56f : i == s ? 1.38f : 1.12f)) + Vector2.up * (i * (round ? .62f : .4f));
                                MoroFork(r, from, (to - from).normalized, Vector2.Distance(from, to), (i == 0 ? .95f : .7f) * thin, roll + i * 7 + s);
                            }
                    });
                    return;
                case ValveShut: return;
                case HaulOn: MoroHome(f, 21f, 2f); return;
                case LineTight: MoroHome(f, m.hits[0].from, 1f); return;
                case UnwindHaul: MoroHome(f, 46f, 2f); return;
                case UnwindBurst:
                    WardenRide("MoroBurst", f, f.MoveTime + 12, (r, u) => MoroSparks(r, HandL(f), Vector2.up, f.MoveTime, 1.5f * (1f - u * u)));
                    return;
                case UnwindCoat: return;
            }

            if (cue.EndsWith(Windup, System.StringComparison.Ordinal))
            {
                if (m.id == Haul) return;
                WardenRide("MoroTell", f, m.hits[^1].from, (r, _) =>
                {
                    var w = Window(f, m.total);
                    if (w == null || w.level == HitLevel.Unblockable || f.MoveTime >= w.from) return;
                    if ((m.id == Backlash && f.MoveTime >= 8) || (m.id == Surge && f.MoveTime >= 3)) return;
                    // quiet at first, and strong over the last dozen frames; on a lash the bead on the cable takes over then
                    float near = Mathf.Clamp01(1f - (w.from - f.MoveTime) / 14f);
                    if (w.from - f.MoveTime < 22f) MoroWarning(r, f, w, .4f + .4f * near);
                });
            }
            // The blows of the cables are drawn with the cables (MoroWires). A blow of his body has the current in what strikes, for as long as it is out.
            else if (!cue.EndsWith(Release, System.StringComparison.Ordinal) && !cue.EndsWith(Fade, System.StringComparison.Ordinal))
            {
                var w = Window(f, 1);
                if (w == null || w.points[0] == HitPoint.Blade || m.id is Surge or OpenValve) return;
                WardenRide("MoroBody", f, w.to + 2, (r, u) => MoroSparks(r, ActOnePlaces.Contact(f, w), d, f.MoveTime, (w.heavy ? 1.1f : .85f) * (1f - u * u)));
            }
        }
    }
}
