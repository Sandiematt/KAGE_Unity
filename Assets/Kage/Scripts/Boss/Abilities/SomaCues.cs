using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The frames of Soma's moves that something is seen or heard on (docs/act3-sprite-moves/soma.md, "Cues"). Beside these every move of his has the beats <see cref="GonryuCues.Beats"/> gives it:
    /// .windup, .release, .contact and .fade, and every cut of "One Cut" the frame of the foot (<see cref="Foot"/>). All are registered silent for whoever makes his effects.
    /// </summary>
    public static class SomaCues
    {
        /// <summary>After a move's id: the front foot slides out, and the cut is on its way.</summary>
        public const string Foot = ".foot";
        /// <summary>The lie. <b>It must stay without breath, dust and sound</b>: that is half of how it is told from the truth.</summary>
        public const string Shoulder = SomaAbilities.Nothing + ".shoulder";
        /// <summary>The guard of the odachi touches the mouth of the scabbard: he can cut again.</summary>
        public const string Home = "soma.home";
        /// <summary>His eyes shut, and open again with nobody caught.</summary>
        public const string EyesShut = SomaAbilities.EyesShut + ".shut", EyesOpen = SomaAbilities.EyesShut + ".open";
        /// <summary>Everything stops.</summary>
        public const string BreathStill = SomaAbilities.HeldBreath + ".still";
        /// <summary>The second breath of any pair begins.</summary>
        public const string Second = "soma.second";
        /// <summary>The edge turns over, a hand above the deck.</summary>
        public const string SwallowTurn = SomaAbilities.Swallow + ".turn";
        /// <summary>The phase change, shot by shot: the scabbard off his back, thrown, the cord round his sleeves, the short sword untied, both swords in their places. Its hazard while it warns, and as it goes.</summary>
        public const string ScabbardLoose = SomaAbilities.EmptyScabbard + ".loose", ScabbardThrow = SomaAbilities.EmptyScabbard + ".throw", ScabbardTie = SomaAbilities.EmptyScabbard + ".tie",
            ScabbardUntie = SomaAbilities.EmptyScabbard + ".untie", ScabbardReady = SomaAbilities.EmptyScabbard + ".ready",
            ScabbardMark = SomaAbilities.ScabbardSlide + ".mark", ScabbardStrike = SomaAbilities.ScabbardSlide;
        /// <summary>The Last Stair: he breathes in; he looks; and he is on his knee.</summary>
        public const string StairBreath = SomaAbilities.LastStair + ".breath", StairLook = SomaAbilities.LastLook + ".look", StairKneel = SomaAbilities.LastSpent + ".kneel";

        static readonly string[] Silent =
        {
            Shoulder, Home, EyesShut, EyesOpen, BreathStill, Second, SwallowTurn, ScabbardLoose, ScabbardThrow, ScabbardTie, ScabbardUntie, ScabbardReady, ScabbardStrike, StairBreath, StairLook, StairKneel,
        };

        internal static void Register()
        {
            foreach (var cue in Silent)
                if (!EffectCues.IsRegistered(cue)) EffectCues.Register(cue, (Vector2 pos, in CueArgs args) => { });
            // Whatever draws his effects, what goes along the deck is never unmarked: the strip every hazard of the game has, over exactly the ground it strikes.
            if (!EffectCues.IsRegistered(ScabbardMark)) EffectCues.Register(ScabbardMark, (Vector2 pos, in CueArgs args) =>
            {
                var strip = args;
                strip.tint = SomaPartSet.Lemon;
                Hazard.PlayTelegraph(pos, strip);
            });
        }
    }
}
