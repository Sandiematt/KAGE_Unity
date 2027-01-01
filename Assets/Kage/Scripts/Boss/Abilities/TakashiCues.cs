using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The frames of Takashi's moves that something is seen or heard on. Every move has the beats <see cref="GonryuCues.Beats"/> gives it, after its own id: .windup, .release, .contact (.contact2, ...) and
    /// .fade. Beside those each part of his fight names its own, in a file of its own: this class is partial. Whoever makes the fight registers a cue silent with <see cref="Silent"/>, and whoever makes
    /// the effects registers the same name with what it shows and plays.
    /// </summary>
    public static partial class TakashiCues
    {
        // ---- phase I
        /// <summary>The ring of his guard glints before a draw. His hand is on the grip; the blade starts to leave the scabbard; it is out.</summary>
        public const string RingGlint = "takashi.ring", UnsheatheGrip = TakashiAbilities.Unsheathe + ".grip", UnsheatheShock = TakashiAbilities.Unsheathe + ".shock";
        /// <summary>The scabbard clicks; a hanging cut is laid where the last one went by; it tears open.</summary>
        public const string Click = TakashiAbilities.Zanshin + ".click", EchoHangs = "takashi.echo.hangs", EchoOpens = "takashi.echo";
        /// <summary>A light blow has run off his armour; the crimson and gold glint of a grab.</summary>
        public const string ArmourRings = "takashi.armour", GrabGlint = "takashi.grab";
        /// <summary>Kage in his hand, and flung down.</summary>
        public const string GripHolds = TakashiAbilities.Grip + ".holds", GripSlams = TakashiAbilities.Grip + ".slams", ThrowSlams = TakashiAbilities.ShoulderThrow + ".slams";

        static readonly string[] PhaseOne = { RingGlint, UnsheatheGrip, UnsheatheShock, Click, EchoHangs, EchoOpens, ArmourRings, GrabGlint, GripHolds, GripSlams, ThrowSlams };

        /// <summary>A cue nobody has given a picture or a sound yet. One that has them keeps them.</summary>
        internal static string Silent(string cue)
        {
            if (!EffectCues.IsRegistered(cue)) EffectCues.Register(cue, (Vector2 pos, in CueArgs args) => { });
            return cue;
        }

        internal static void Register()
        {
            foreach (var cue in PhaseOne) Silent(cue);
            RegisterSusanoo();
            RegisterDomain();
        }

        static partial void RegisterSusanoo();
        static partial void RegisterDomain();
    }
}
