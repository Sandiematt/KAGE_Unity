using Kage.Rules;

namespace Kage
{
    public partial class AIInputSource
    {
        JsAiRole _role = JsTables.AiRole("regular");
        bool UsesRole => Profiled && !LegacyReplay;
        float RoleReaction => UsesRole ? (float)_role.React : 1f;
        float ReactionScale => T.reactionScale / LevelScale() * RoleReaction;

        // A zero-length profile is an explicit immediate response (scripted drills).
        int ReactionFloor => UsesRole && profile.reactMaxFrames > 0 ? BossTuning.Current.reactionFloor : 0;

        internal float WindupScale(MoveDef m) =>
            _loneTwin && m.id is "mute.cut" or "mute.low" or OrderMuteMoves.Inside ? .85f :
            UsesRole && _role.Id == "sub" && !m.roleWindupBaked ? (float)_role.Windup : 1f;
    }
}
