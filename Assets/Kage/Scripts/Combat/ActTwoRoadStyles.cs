using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Act II road styles (ADR-0012 addendum): how the foes at the City of Echoes' checkpoints fight. Act I's roads send the Order's
    /// footmen, chainthrowers, shieldbearers and ironclads (and the odd Hollow) at Kage on the shared utility AI alone. By Act II Kage has
    /// beaten Raikon and carries the weapons and armour of a whole act, and the Hollows have watched him do it: they fight like foes that know
    /// how he fights. Every foe on an Act II road gets a style with the Act II reader, so it
    /// <list type="bullet">
    /// <item>reads the blows Kage repeats and the flurries he mashes (parry, guard or step away, each foe in its own way);</item>
    /// <item>punishes a blow of his that whiffs, a held guard (the throw or the low), a jump and a retreat;</item>
    /// <item>keeps to the distance its weapon wants.</item>
    /// </list>
    /// The styles are looked up by chapter (<see cref="FoeStyles.For(string,string)"/>): the same Hollow Shade or Order Runner on an Act I road
    /// keeps its Act I fight frame for frame, and nothing here touches Act I. Act II's sub-bosses and Akari keep their own styles.
    /// </summary>
    public static class ActTwoRoadStyles
    {
        /// <summary>The campaign chapter these styles belong to (the stretch's chapter id).</summary>
        public const string Chapter = "act2";

        /// <summary>The road foes of Act II and their styles, by character id.</summary>
        public static readonly IReadOnlyDictionary<string, System.Func<FoeStyle>> Makers = new Dictionary<string, System.Func<FoeStyle>>
        {
            [HollowShade.Id] = () => new EchoShadeStyle(),
            [HollowFlicker.Id] = () => new EchoFlickerStyle(),
            [HollowMimic.Id] = () => new EchoMimicStyle(),
            [HollowWard.Id] = () => new EchoWardStyle(),
            [HollowHusk.Id] = () => new EchoHuskStyle(),
            [OrderRunner.Id] = () => new EchoRunnerStyle(),
        };
    }

    /// <summary>The reads every Act II road style shares: a spent blow, a habit, a retreat, a committed jump.</summary>
    public abstract class ActTwoRoadStyle : FoeStyle
    {
        public override bool UsesDelayedReads => true;

        /// <summary>
        /// Kage's attack is spent: past its last blow, it touched nothing, and its recovery has at least <paramref name="framesLeft"/> frames to
        /// run (the opening a road foe of Act II steps into).
        /// </summary>
        public static bool Spent(Fighter kage, int framesLeft = 8)
        {
            if (kage == null || !kage.IsAttacking || kage.MoveConnected) return false;
            var m = kage.move;
            if (m.isThrow || m.hits.Count == 0) return false;
            int last = -1;
            foreach (var h in m.hits) if (h.to > last) last = h.to;
            return kage.moveFrame > last && m.total - kage.moveFrame >= framesLeft;
        }

        /// <summary>Kage has been doing this: the blow is one of his last <paramref name="lookback"/> starts, or he is throwing a flurry.</summary>
        public static bool Habit(StyleView v, MoveDef blow, int lookback = 3) =>
            v.Reader.Repeats(blow.id, lookback) > 0 || v.Mash >= ActTwoReader.NormalPlay;

        /// <summary>A blow a guard can stop (not a throw, a projectile or an unblockable one).</summary>
        public static bool Guardable(MoveDef blow, HitWindow window = null) =>
            !blow.isThrow && !AIInputSource.ReadsProjectile(blow) && blow.hits.Count > 0 &&
            (window != null ? window.level != HitLevel.Unblockable : blow.hits.TrueForAll(h => h.level != HitLevel.Unblockable));

        /// <summary>A grounded Kage moving away from the foe (<see cref="TsugumiStyle.Withdrawing"/>).</summary>
        public static bool Withdrawing(StyleView v) => TsugumiStyle.Withdrawing(v.Self, v.Kage);

        /// <summary>Kage is in the air on purpose: a jump or an air attack (not a launch).</summary>
        public static bool Jumping(StyleView v) => !v.Kage.Grounded && v.Kage.state is FState.Air or FState.Attack;

        /// <summary>Kage's guard is up and he can be thrown.</summary>
        public static bool Throwable(StyleView v) => v.KageGuarding && v.Kage.CanBeThrown;
    }
}
