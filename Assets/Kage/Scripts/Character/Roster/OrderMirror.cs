using UnityEngine;

namespace Kage
{
    public static class OrderMirror
    {
        public const string Id = "order_mirror";
        public const float Edge = .658f;

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.family = WeaponFamilies.Katana;
            d.weaponId = "cutter_blade";
            d.bladeLength = Edge;
            d.moveSet = family => new OrderMirrorMoves(family);
            d.colors = new FighterColors(OrderMirrorLook.Iron, OrderMirrorLook.Bone, OrderMirrorLook.Ink);
            d.ledgeWay = LedgeWay.Climbs;
            d.fightRange = 1.22f;
            d.runInBeyond = 2.65f;
            d.attackRate = .81f;
            d.parryRate = .03f;
            d.evadeLimit = 1;
            d.mindsItsReach = true;
            d.oneButtonGuard = .9f;
            d.armStrikes = true;            // the edge begins past a Kage who touches him: the arm behind it meets him there
            CloseString.Add(d, OrderMirrorMoves.Inside, 5.2);
            CloseString.AddShove(d, OrderMirrorMoves.Bash);
            return d;
        }

        // The disc is ahead of the hurt circles. Sweep against it before the body cast.
        // These are gameplay coordinates, also used when the sprite sheets are unloaded.
        internal static bool Intercept(Projectile p, Vector2 from, Vector2 to)
        {
            bool knife = p.Def == Fighter.KunaiProjectile;
            if ((!knife && p.Tag is not ArenaThing) || p.Owner == null) return false;
            Vector2 travel = to - from;
            if (Mathf.Abs(travel.x) < .00001f) return false;
            foreach (var guard in p.Ctx.Fighters)
            {
                if (guard == null || guard.CharacterId != Id || guard.team == p.Owner.team ||
                    guard.facing * travel.x >= 0 || !guard.isActiveAndEnabled || guard.health <= 0 ||
                    guard.GuardBroken || guard.Pinned || guard.IsBound || guard.Vanished) continue;

                bool raised = guard.state == FState.Attack && guard.move?.id == OrderMirrorMoves.Dash && guard.MoveTime < 19;
                if (!raised && guard.state is not (FState.Idle or FState.Walk or FState.Run or FState.Blockstun)) continue;
                var face = guard.Pos + new Vector2(guard.facing * (raised ? .63f : .54f), raised ? 1.25f : 1.16f);
                // A low or high throw can miss the rim. A knife already inside his arm gets through.
                float ahead = (from.x - face.x) * guard.facing;
                if (ahead < -p.Def.radius || ahead > Mathf.Abs(travel.x) + p.Def.radius) continue;
                float t = Mathf.Clamp01((face.x - from.x) / travel.x);
                if (Mathf.Abs(from.y + travel.y * t - face.y) > .32f + p.Def.radius) continue;

                Vector2 at = p.Position;
                if (knife)
                {
                    Projectile.Spawn(p.Ctx, guard, ReturnedKnife, at, -p.Dir);
                    p.Kill();
                    GameFeel.Hitstop(4);
                    guard.CombatAudio?.PlayAt(at, "def_counter_catch", SfxKind.Counter);
                }
                else if (p.Ctx.Things?.SendBack(p, guard) != true) continue;
                if (guard.PresentsCombat) Vfx.I?.MirrorGlint(at, .32f);
                return true;
            }
            return false;
        }

        // Only the reflected flight overrides the ordinary kunai parry rule. A successful
        // parry gives the knife back to its new owner without spending another throw.
        static readonly ProjectileDef ReturnedKnife = new()
        {
            id = Fighter.KunaiProjectile.id, hit = Fighter.KunaiProjectile.hit,
            speed = Fighter.KunaiProjectile.speed, radius = Fighter.KunaiProjectile.radius,
            lifeFrames = Fighter.KunaiProjectile.lifeFrames, flightCue = Fighter.KunaiCue,
            parryable = true,
            onHit = (p, target, result) =>
            {
                if (result == HitResult.Parried && target is Fighter by)
                    Projectile.Spawn(p.Ctx, by, Fighter.KunaiProjectile, p.Position, -p.Dir);
            },
        };
    }
}
