using UnityEngine;
using Kage.Rules;

namespace Kage
{
    public partial class AIInputSource
    {
        // Each fight owns its setting. Shared move definitions stay on their authored timeline.
        public string difficulty;
        JsAiRole _role = JsTables.AiRole("regular");
        JsDifficulty Difficulty => GameRules.Difficulty(difficulty);
        bool Scaled => Profiled && !LegacyReplay && BossTuning.Current.difficulty;
        BossTuning.Mode Mode
        {
            get
            {
                var id = Difficulty.Id;
                foreach (var row in BossTuning.Current.modes) if (row.id == id) return row;
                throw new System.InvalidOperationException($"No boss tuning for difficulty {id}");
            }
        }

        float StyleMultiplier => Scaled ? Mode.styleMul : 1f;
        float ReactionScale => T.reactionScale / LevelScale() * (Scaled ? (float)(_role.React * Difficulty.Windup) : 1f);
        // A zero-length profile is an explicit immediate response (scripted drills).
        int ReactionFloor => Scaled && profile.reactMaxFrames > 0 ? Mode.reactionFloor : 0;

        internal float WindupScale(MoveDef m)
        {
            if (!Scaled) return 1f;
            return (float)(Difficulty.Windup * (m.roleWindupBaked || _role.Id != "sub" ? 1d : _role.Windup));
        }
    }
}
