using System;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The one thing the fight with Nagi has to say in words (SAN-345): on the paper slip of <see cref="PlacePrompts"/>, once in a save, while he first stands in the hush. It has no keys, because there is nothing
    /// to press.
    /// </summary>
    public static class NagiPrompt
    {
        public const string Id = "nagi_softly", Verb = "Walk softly", Hint = "Nagi hears a run.";
        /// <summary>Frames he has to have stood in it with the slip up before it counts as read.</summary>
        public const int ReadFrames = 240;

        public static PlacePrompts For(FightContext ctx, Fighter kage, Func<string, bool> isDone, Action<string> markDone)
        {
            int read = 0;
            return new PlacePrompts(ctx, kage, isDone, markDone).Add(new PlacePrompt(
                id: Id,
                verb: Verb,
                hint: _ => Hint,
                keys: _ => Array.Empty<string>(),
                when: () =>
                {
                    if (kage.state == FState.KO || !NagiHush.HoldsKage(ctx)) return null;
                    read++;
                    return new Vector2(kage.Pos.x, kage.Pos.y + PlacePrompts.SlipAnchorHeight);
                },
                done: () => read >= ReadFrames));
        }
    }
}
