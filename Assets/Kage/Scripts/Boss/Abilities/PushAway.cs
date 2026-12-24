using UnityEngine;
using static Kage.BossAbility;

namespace Kage
{
    /// <summary>
    /// The close-range counter every boss has: when Kage crowds him, or goes on pressing the one thing he has been read for, he strikes him out of close
    /// range and has his own distance again. Long weapons use what they have up close, the shaft, a knee, a palm; the others a shoulder, a pommel, a fan.
    /// <para>
    /// What makes it fair is the same for all of them. The windup is shown with a glint and lasts at least <see cref="Windup"/> frames. Blows don't stop it
    /// before it lands (<see cref="AIInputSource.MakesRoomWith"/>), and all of them hurt. It is a plain Mid: guarded, parried, jumped or stepped out of. It hurts little, its shove is what it is for, and a miss leaves
    /// him open for the rest of the move. The AI's side is <see cref="AIInputSource.WantsRoom"/>: a cooldown, a rest between two shoves, and only against a Kage on his feet.
    /// </para>
    /// </summary>
    public static class PushAway
    {
        /// <summary>The shortest windup of a shove, frames.</summary>
        public const int Windup = 16;
        /// <summary>The speed Kage is thrown back with, metres a second, and the frames he reels: about two metres.</summary>
        public const float Shove = 7.2f;
        public const int Stun = 24;
        /// <summary>Seconds before the same shove can come again.</summary>
        public const double Cooldown = 5.0;

        /// <summary>
        /// Registers <paramref name="move"/> as the shove of a boss, used from touching distance to <paramref name="far"/> metres. It is never an opener of his:
        /// he takes it only when he wants room, on a free frame or straight out of the stun of a player who keeps landing the same thing.
        /// </summary>
        public static AbilityDef Reg(string id, MoveDef move, float far, double cooldown = Cooldown)
        {
            var a = BossAbility.Reg(id, move, cooldown, 0f, far, 1f);
            a.reactive = true;
            a.when = (_, _) => false;       // for room only (AIInputSource.WantsRoom)
            return Mark(a);
        }

        /// <summary>Makes an ability a boss already has his shove as well, on top of when he uses it otherwise.</summary>
        public static AbilityDef Mark(AbilityDef a)
        {
            if (a == null) return null;
            a.pushAway = true;
            if (a.escapeAfterHits > 0) return a;
            a.escapeAfterHits = 1;
            a.escapeIf = (self, hit) => AIInputSource.Of(self) is { } ai && ai.BreaksOut(self);
            return a;
        }

        static readonly HitPoint[] Boot = { HitPoint.FootN, HitPoint.ShinN, HitPoint.KneeN }, Palms = { HitPoint.Fist }, Hilt = { HitPoint.Hilt };

        /// <summary>
        /// A push-kick out of a boss's own stance, for the ones drawn by their part sets: the knee comes up and is held there, and the heel goes straight out.
        /// </summary>
        public static MoveDef Kick(string id, string name, System.Func<Pose> ready, int dmg, int total = 46)
        {
            Pose Chambered() => ready().Hip(0.02f, -0.07f, 10f).Chest(8f).Head(-4f).LegN(96f, -112f, 10f).FootF(-0.18f, 0.13f);
            Pose Out() => ready().Hip(0.44f, -0.02f, 17f).Chest(16f).Head(-8f).LegN(102f, -3f, 14f).FootF(0.04f, 0.13f);
            return Blow(new MoveDef(id, name, total)
                // the blow begins with the knee, so it also meets a Kage who touches him
                .Key(7, Chambered(), Ease.OutQuad).Key(18, Chambered())
                .Key(21, Out(), Ease.OutExpo).Key(24, Out())
                .Key(total, ready(), Ease.InOutQuad)
                .Travel(9, 17, .20f).Travel(29, 40, -.20f)
                .Fx(17, 23, FxKind.TrailFootN), 17, 23, Boot, dmg);
        }

        /// <summary>An open palm driven off the back leg out of a boss's own stance, the other hand kept back.</summary>
        public static MoveDef Palm(string id, string name, System.Func<Pose> ready, int dmg, int total = 46)
        {
            Pose Drawn() => ready().Hip(-0.10f, -0.22f, 8f).Chest(12f).Head(-6f).Feet(0.32f, -0.36f).HandN(-0.16f, 1.10f, 10f);
            Pose Out() => ready().Hip(0.16f, -0.18f, -13f).Chest(-26f).Head(13f).Feet(0.48f, -0.32f).HandN(0.78f, 0.98f, -80f);
            return Blow(new MoveDef(id, name, total)
                .Key(6, Drawn(), Ease.OutQuad).Key(17, Drawn())
                .Key(20, Out(), Ease.OutExpo).Key(23, Out())
                .Key(total, ready(), Ease.InOutQuad)
                .Travel(12, 18, .20f).Travel(28, 40, -.20f)
                .Fx(17, 22, FxKind.TrailFist), 16, 22, Palms, dmg);
        }

        /// <summary>The pommel rammed out of a boss's own stance, the blade turned back over the shoulder.</summary>
        public static MoveDef Pommel(string id, string name, System.Func<Pose> ready, int dmg, int total = 46)
        {
            Pose Drawn() => ready().Hip(-0.08f, -0.18f, 7f).Chest(10f).Head(-5f).Feet(0.30f, -0.34f).HandF(-0.02f, 1.12f).Blade(158f);
            Pose Out() => ready().Hip(0.15f, -0.16f, -11f).Chest(-22f).Head(11f).Feet(0.46f, -0.32f).HandF(0.66f, 1.14f).Blade(176f);
            return Blow(new MoveDef(id, name, total)
                .Key(6, Drawn(), Ease.OutQuad).Key(15, Drawn())
                .Key(18, Out(), Ease.OutExpo).Key(23, Out())
                .Key(total, ready(), Ease.InOutQuad)
                .Travel(12, 18, .35f).Travel(28, 40, -.25f), 18, 22, Hilt, dmg).Sword();
        }

        /// <summary>
        /// The blow of a shove: a Mid that throws Kage back <see cref="Shove"/> and floors nobody. Open it a frame before the knee or the hand leaves the body: at full stretch
        /// both are past a Kage who touches him.
        /// </summary>
        public static MoveDef Blow(MoveDef m, int from, int to, HitPoint[] with, int dmg, float shove = Shove, float radius = .14f) => m
            .Hit(from, to, with, dmg, HitLevel.Mid, new Vector2(shove, .5f), stun: Stun, hitstop: 8, shake: .24f, heavy: true, radius: radius, postureMul: 1.4f)
            .Vector(StrikeVector.Thrust).Armour(0, to).Fx(3, 3, FxKind.Glint);
    }
}
