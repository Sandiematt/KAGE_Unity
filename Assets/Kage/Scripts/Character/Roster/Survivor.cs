using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Survivor (SAN-136, GLOSSARY "The Survivor"): the old man of the Outer Districts who keeps a fire, remembers Kage's face and guides
    /// him through Act I. A speaker, not a fighter: his character data carries <see cref="CharacterFlags.NonFighter"/>, he is not in the fight
    /// catalog (no foe list, dev arena or pacing table sees him) and a fight refuses to spawn him (<see cref="FightBuilder.Spawn(CharacterDef,int,IInputSource)"/>).
    /// He stands in a stage as a <see cref="StoryActor"/>: a drawn rig with no hurt circles, never a target, never hit. His look is
    /// <see cref="SurvivorPartSet"/>, his poses <see cref="SurvivorPoses"/>.
    /// </summary>
    public static class Survivor
    {
        public const string Id = "survivor";

        public static CharacterDef Def()
        {
            return new CharacterDef
            {
                id = Id,
                displayName = "The Survivor",
                title = "of the Outer Districts",
                partSet = Id,
                flags = CharacterFlags.NonFighter,
                colors = new FighterColors(SurvivorPalette.Wrap, Color.white, SurvivorPalette.CoatDeep),
                hurt = new System.Collections.Generic.List<HurtDef>(),       // no hurt circles: nothing can strike him
                aiProfile = "none",                                          // not the player either
            };
        }
    }
}
