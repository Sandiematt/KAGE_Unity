using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>What a ring of Akari's does, told by its colour and its shape (docs/act2-sprite-moves/akari.md, "Two layers, never mixed").</summary>
    public enum RingTone { Gold, Crimson, Pink, Ivory, Purple }

    /// <summary>
    /// Moments of a ring that attacks, each in the tone of what it does.
    /// <list type="bullet">
    /// <item><b>Tell</b>: it gathers at the fist or heel that will strike, <see cref="CueArgs.seconds"/> before the blow. <b>Strike</b>: the blow opens (<see cref="CueArgs.window"/>).</item>
    /// <item><b>Snap</b>: it jumps off the fist to <see cref="CueArgs.size"/>.x metres and home again.</item>
    /// <item><b>Flight</b>: it rides <see cref="CueArgs.follow"/>. <b>Turn</b>: a Pink one hangs before it comes back. <b>Catch</b>: it is on her wrist again. <b>End</b>: spent.</item>
    /// <item><b>Chain</b>: five strung together, riding <see cref="CueArgs.follow"/>, along <see cref="CueArgs.dir"/>, <see cref="CueArgs.size"/>.x long.</item>
    /// <item><b>Saw</b>: five closed into a wheel. <b>Wave</b>: a wave of them along the deck. Both ride <see cref="CueArgs.follow"/>.</item>
    /// <item><b>Plant</b>: it hangs and its lock shrinks for <see cref="CueArgs.seconds"/>. <b>Release</b>: the lock has closed and it strikes along <see cref="CueArgs.dir"/>.</item>
    /// <item><b>Burst</b>: a shock ring, <see cref="CueArgs.size"/>.x wide. <b>Step</b>: a ring under her boot. <b>Mark</b>: a place on the floor, <see cref="CueArgs.size"/>, for <see cref="CueArgs.seconds"/>. <b>Floor</b>: Ivory ground.</item>
    /// <item><b>Hit</b>, <b>Guard</b>, <b>Parry</b>: contacts.</item>
    /// </list>
    /// </summary>
    public enum RingCue { Tell, Strike, Snap, Flight, Turn, Catch, End, Chain, Saw, Wave, Plant, Release, Burst, Step, Mark, Floor, Hit, Guard, Parry }

    /// <summary>What Akari's fight and her effects share about her ten rings: the names of the cues, the colours, and how many are where.</summary>
    public static partial class AkariRings
    {
        const string C = "VFX_Akari_Ring_";

        /// <summary>
        /// What the fight gives with a cue (AkariFight.Rings.cs). <see cref="CueArgs.owner"/> is Akari and <see cref="CueArgs.dir"/> the way she faces, or the way the ring goes.
        /// <see cref="CueArgs.seconds"/> is how long the thing lasts as she plays it, and <see cref="CueArgs.window"/> the blow it stands for, where it is one.
        /// <list type="bullet">
        /// <item><b>Tell</b> with a window: the fist, knee or heel in <c>window.points[0]</c> will strike. Without one: a cast, the ring gathers at her hand. It follows her.</item>
        /// <item><b>Chain</b>: size.x is how far beyond the fist it gets, size.y the angle it begins at (0 level, 90 straight up), dir where it ends. <c>window.line(MoveTime)</c> is where it is now.</item>
        /// <item><b>Flight</b>, <b>Saw</b>, <b>Wave</b>, <b>Plant</b>, <b>Release</b>, <b>Turn</b>: follow is the ring, and it is gone when the transform is. A Pink one and the saw come home as a new
        /// ring: a second Flight or Saw is asked for where they turned. Plant's seconds end as the lock has closed: it strikes four frames later.</item>
        /// <item><b>Mark</b> of the falling star: follow is the mark. It goes with him at first and then lies still.</item>
        /// <item><b>BridgeHold</b>, <b>ReversalHold</b>: as long as a blow is caught. <b>BridgeLock</b>, <b>ReversalLock</b>: the world stands still for its first ten frames.</item>
        /// <item><b>LockPour</b>: from her palms, size.x metres long. The five rings of it are Flights of their own, and wait at her palms until they leave.</item>
        /// <item><b>PrisonCast</b>: over him, while she casts. <b>PrisonCage</b>, <b>PrisonBreak</b>, <b>PrisonEnd</b>: the middle of the cage on the floor, size its width and height; it does not move.
        /// <b>PrisonPulse</b>: one ring of it darts at him along dir, with a Release of its own.</item>
        /// <item><b>JudgmentHalo</b>: the arch over her, until the tenth. <b>BeatMark</b>: one of the ten is the next: follow is the ring, which hangs in the arch for ten frames and then comes;
        /// seconds is the time to its beat, tint its colour. <b>BeatStrike</b>: the beat itself, on him, for the first nine; the tenth has <b>LastBell</b>. <see cref="BeatOf"/> tells which it is.</item>
        /// <item><b>Shatter</b>: all ten were turned aside. <b>Spent</b>: she kneels, and is open for seconds.</item>
        /// </list>
        /// </summary>
        public static int BeatOf(in CueArgs a) => AkariDirector.Peek(a.owner)?.BeatNow ?? 0;

        // ---- the set pieces, each with a picture of its own
        public const string BridgeHold = C + "BridgeHold", BridgeLock = C + "BridgeLock", ReversalHold = C + "ReversalHold", ReversalLock = C + "ReversalLock", ReversalKick = C + "ReversalKick",
            LockPour = C + "LockPour", LockBreak = C + "LockBreak", PrisonCast = C + "PrisonCast", PrisonCage = C + "PrisonCage", PrisonPulse = C + "PrisonPulse", PrisonBreak = C + "PrisonBreak",
            PrisonEnd = C + "PrisonEnd", HeartGather = C + "HeartGather", HeartBlast = C + "HeartBlast", StarRise = C + "StarRise", StarFall = C + "StarFall", BlitzPass = C + "BlitzPass", Leap = C + "Leap",
            Land = C + "Land", Fade = C + "Fade", OrbitRise = C + "OrbitRise", OrbitWave = C + "OrbitWave", MaskDim = C + "MaskDim", MaskOn = C + "MaskOn", MaskWave = C + "MaskWave",
            JudgmentRise = C + "JudgmentRise", JudgmentHalo = C + "JudgmentHalo", JudgmentWave = C + "JudgmentWave", BeatMark = C + "BeatMark", BeatStrike = C + "BeatStrike", LastGather = C + "LastGather",
            LastBell = C + "LastBell", Shatter = C + "Shatter", Spent = C + "Spent";

        public static readonly string[] SetPieces =
        {
            BridgeHold, BridgeLock, ReversalHold, ReversalLock, ReversalKick, LockPour, LockBreak, PrisonCast, PrisonCage, PrisonPulse, PrisonBreak, PrisonEnd, HeartGather, HeartBlast, StarRise, StarFall,
            BlitzPass, Leap, Land, Fade, OrbitRise, OrbitWave, MaskDim, MaskOn, MaskWave, JudgmentRise, JudgmentHalo, JudgmentWave, BeatMark, BeatStrike, LastGather, LastBell, Shatter, Spent,
        };

        static readonly string[,] Names = BuildNames();

        static string[,] BuildNames()
        {
            var names = new string[Enum.GetValues(typeof(RingCue)).Length, Enum.GetValues(typeof(RingTone)).Length];
            foreach (RingCue cue in Enum.GetValues(typeof(RingCue)))
                foreach (RingTone tone in Enum.GetValues(typeof(RingTone))) names[(int)cue, (int)tone] = C + cue + "_" + tone;
            return names;
        }

        /// <summary>The cue of a moment in a tone.</summary>
        public static string Cue(RingCue cue, RingTone tone) => Names[(int)cue, (int)tone];

        // ---- colours: the body of a ring's light, and its brightest or, for Crimson, its darkest
        static readonly Color[] Bodies = { KMath.Hex("#F6C674"), KMath.Hex("#FF2438"), KMath.Hex("#FF85C0"), KMath.Hex("#FFF6E8"), KMath.Hex("#A855F7") };
        static readonly Color[] Edges = { KMath.Hex("#FFE8A3"), KMath.Hex("#8E1530"), KMath.Hex("#FFC2E0"), KMath.Hex("#FFFFFF"), KMath.Hex("#D8B4FE") };
        // Her echo's (docs/act4-design.md, "What must stay readable"): what can be parried is lavender-white, what nothing stops magenta on dark violet, the safe floor stays ivory, a late beat is violet
        static readonly Color[] EchoBodies = { EchoPalette.Rim, EchoPalette.Unblockable, EchoPalette.Light, EchoPalette.SafeFloor, EchoPalette.Delayed };
        static readonly Color[] EchoEdges = { KMath.Hex("#FAF2FF"), EchoPalette.UnblockableDark, KMath.Hex("#E4CCFF"), EchoPalette.SafeFloor, KMath.Hex("#C9A0FF") };
        public static Color Body(RingTone tone) => (Vfx.Hollow ? EchoBodies : Bodies)[(int)tone];
        public static Color Edge(RingTone tone) => (Vfx.Hollow ? EchoEdges : Edges)[(int)tone];

        // ---- how many are where
        /// <summary>On both her forearms together, by phase, and in the air about her.</summary>
        public static readonly int[] Worn = { 10, 6, 0 }, Floating = { 0, 4, 10 };
        /// <summary>How many of those about her are away in an attack now. Her fight answers this; without one it is none.</summary>
        public static Func<Fighter, int> Away = _ => 0;

        /// <summary>The bank key heard with a cue, for a cue that has one.</summary>
        public static readonly Dictionary<string, string> Sounds = new();

        /// <summary>Hands every cue to <see cref="Vfx.AkariRing"/> and <see cref="Vfx.AkariSetPiece"/>. Idempotent.</summary>
        public static void Register()
        {
            foreach (RingCue cue in Enum.GetValues(typeof(RingCue)))
                foreach (RingTone tone in Enum.GetValues(typeof(RingTone)))
                {
                    var (moment, colour) = (cue, tone);
                    string id = Cue(cue, tone);
                    EffectCues.Register(id, (Vector2 p, in CueArgs a) =>
                    {
                        PlaySound(id, p, a, moment);
                        Vfx.I?.AkariRing(moment, colour, p, a);
                    });
                }
            foreach (string piece in SetPieces)
            {
                string id = piece;
                EffectCues.Register(id, (Vector2 p, in CueArgs a) =>
                {
                    PlaySound(id, p, a);
                    Vfx.I?.AkariSetPiece(id, p, a);
                });
            }
        }
    }
}
