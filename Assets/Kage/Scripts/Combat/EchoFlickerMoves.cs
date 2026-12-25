using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What the Hollow Flicker has on Act II's roads and nowhere else (docs/act2-sprite-moves/hollow_flicker.md): Vacant Step. It hops out of the blow,
    /// goes flat through Kage and cuts him from behind.
    /// <para>Only <see cref="EchoFlickerStyle"/> starts it. For the shared AI its <see cref="AbilityDef.when"/> never holds, and the AI drops such an ability
    /// before it rolls for one (<c>AIInputSource.TryAbility</c>), so the Flicker of Act I's roads neither uses it nor rolls once more or less because of it.</para>
    /// <para>The clip <c>flicker.step</c> shows it. The move has that step's length, its hit window and its poses on the same frames, so every drawing stays on
    /// show exactly as long as in the step: 45 a second, with nothing drawn anew. What differs is where he goes.</para>
    /// </summary>
    public static class EchoFlickerMoves
    {
        /// <summary>The ability's id in <see cref="CharacterDef.abilities"/>, and its move's.</summary>
        public const string ThroughId = "echoFlickerThrough", ThroughMove = "flicker.through";

        /// <summary>
        /// The frame it sets off for the far side of him, and the frame it stands there. The blow comes on <see cref="Cuts"/>, 16 frames later: he has to see it, turn round and guard.
        /// </summary>
        public const int Leaves = 4, Arrives = 11, Cuts = 27;

        /// <summary>Metres past Kage it comes out, and the furthest it goes from.</summary>
        public const float Past = 0.95f, Reach = 2.5f;

        /// <summary>The least room behind him, metres: with less it comes out in front of him, on its own side.</summary>
        public const float Room = 0.7f;
        const float Margin = 0.4f;                  // and it stays this far inside the stage

        // the step's own poses (HollowFlickerMoves), measured from the same drawings
        static Pose Watch() => new Pose().Dual().Hip(0f, -.16f, -8f).Chest(-17f).Head(12f).Feet(.34f, -.32f)
            .HandF(-.18f, .68f).Blade(202f).HandN(.44f, .91f).BladeN(8f);
        static Pose Lean() => Watch().Hip(-.12f, -.21f, 5f).Chest(6f).Feet(.18f, -.38f).Blade(148f);
        static Pose DrawBack() => Watch().Hip(-.06f, -.16f, -5f).HandF(.06f, 1.12f).Blade(86f).HandN(.27f, 1.02f).BladeN(105f);
        static Pose Point() => new Pose().Dual().Hip(.11f, -.16f, -10f).Chest(-18f).Head(14f).Feet(.42f, -.24f)
            .HandF(.56f, 1.02f).Blade(2f).HandN(-.22f, .84f).BladeN(169f);

        static MoveDef Through() => new MoveDef(ThroughMove, "Vacant Step", 45)
            .Key(8, Lean()).Key(19, DrawBack()).Key(24, DrawBack())
            .Key(Cuts, Point(), Ease.OutExpo).Key(32, Point()).Key(45, Watch(), Ease.InOutQuad)
            .Travel(1, Leaves - 1, -.14f)
            .Vault(Leaves, Arrives, Past, 0f, Room, Margin)         // flat along the floor: no hop
            .Travel(22, Cuts, .23f).Travel(36, 43, -.12f)
            .Invuln(Leaves - 1, Arrives + 1).NoPush(Leaves - 1, Arrives + 2)
            .Fx(Leaves, Leaves, FxKind.AfterImage)                  // one shape of it is left standing there
            .Hit(Cuts, 32, new[] { HitPoint.Blade }, 7, HitLevel.Mid, new Vector2(.8f, .6f), stun: 18, hitstop: 5, shake: .09f, radius: .08f)
            .Vector(StrikeVector.Thrust).Sword();

        /// <summary>Where it would come out if it set off now: the sums of <c>Fighter.BeginVault</c>, for the mark on the floor.</summary>
        public static float ComesOutAt(Fighter flicker)
        {
            float him = flicker.opponent.Pos.x, to = Mathf.Sign(him - flicker.Pos.x);
            if (flicker.ctx == null) return him + to * Past;
            float lo = flicker.ctx.Bounds.Left + Margin, hi = flicker.ctx.Bounds.Right - Margin, at = Mathf.Clamp(him + to * Past, lo, hi);
            return Mathf.Abs(at - him) < Room ? Mathf.Clamp(him - to * Past, lo, hi) : at;
        }

        /// <summary>Gives <paramref name="flicker"/> the ability. One line in Roster/HollowFlicker.cs.</summary>
        public static void AddTo(CharacterDef flicker)
        {
            flicker.abilities ??= new List<string>();
            if (!flicker.abilities.Contains(ThroughId)) flicker.abilities.Add(ThroughId);
            AbilityCatalog.Register(new AbilityDef
            {
                id = ThroughId,
                move = Through(),
                cooldownFrames = 270,
                range = new Vector2(0f, Reach),
                when = (_, _) => false,         // the style's alone
            });
        }
    }
}
