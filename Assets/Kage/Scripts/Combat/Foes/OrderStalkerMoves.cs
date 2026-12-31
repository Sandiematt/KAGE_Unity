using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Claws close by, and the whole body from above. The fall and the leap are one blow: from a ledge it is short and steep, from the road a high arc, and an ink
    /// shadow lies on the floor where it will come down. Frames, poses and reach are those of the drawings (docs/act3-sprite-moves/order_stalker.md).
    /// </summary>
    public sealed class OrderStalkerMoves : FoeMoves
    {
        public const string Inside = "stalker.inside", Wall = "stalker.wall", Drop = "stalker.drop", Leap = "stalker.leap";
        const int HopsFrom = 10, Clings = 18, Springs = 30, Lands = 58;
        /// <summary>How high it clings to the wall, and how far short of Kage it comes down.</summary>
        const float ClingsAt = 1f, Short = .85f;

        readonly MoveDef claws, rake, knives, leap, drop, wall, inside;
        // the right hand, the one nearer the camera in the drawings, is the weapon's; the left is the second blade
        static readonly HitPoint[] Right = { HitPoint.Blade };
        static readonly HitPoint[] Left = { HitPoint.BladeN };
        static readonly HitPoint[] Boot = { HitPoint.FootN, HitPoint.ShinN };

        static Pose Bent() => new Pose().Dual().Hip(-.06f, -.2f, -14).Chest(-24).Head(26).Feet(.27f, -.36f)
            .HandF(.24f, .52f).Blade(-38).HandN(.46f, .58f).BladeN(-22);
        static Pose Low() => Bent().Hip(-.06f, -.42f, -18).Chest(-30).Head(34).HandF(.2f, .3f).Blade(-24).HandN(.42f, .34f).BladeN(-16);
        static Pose Tear(float x, float y, float aim) => Bent().Hip(.12f, -.22f, -12).Chest(-22).HandF(x, y).Blade(aim).HandN(.06f, .72f).BladeN(-60);
        static Pose Other(float x, float y, float aim) => Bent().Hip(.12f, -.22f, -12).Chest(-22).HandN(x, y).BladeN(aim).HandF(.1f, .66f).Blade(-64);
        static Pose Both(float x, float y, float aim, float chest = -28, float down = -.22f) => Bent().Hip(.12f, down, -12).Chest(chest).HandF(x, y).Blade(aim).HandN(x + .04f, y + .05f).BladeN(aim + 6);
        static Pose Sweep(float x, float y, float aim) => Bent().Hip(.16f, -.36f, -12).Chest(-44).Head(40).HandF(x, y).Blade(aim).HandN(.5f, .3f).BladeN(-20);
        static Pose Tucked(float up) => new Pose().Dual().Hip(0, up, 4).Chest(4).Head(-2).LegN(52, -84).LegF(20, -92).HandF(.02f, 1.5f).Blade(104).HandN(.16f, 1.56f).BladeN(96);
        static Pose Kick(float x = .86f, float y = .74f, float toes = 55) => new Pose().Dual().Hip(.28f, .12f, 14).Chest(16).Head(-8).FootN(x, y, toes).LegF(38, -96).HandF(-.2f, 1f).Blade(150).HandN(.1f, 1.3f).BladeN(84);

        public OrderStalkerMoves(MoveSet family) : base(family)
        {
            claws = new MoveDef("stalker.claws", "Shingle Tear", 86).Move(0, 1, 0f)
                .Key(13, Bent().HandF(-.12f, 1.24f).Blade(108))
                .Key(18, Tear(.53f, .92f, 8), Ease.InCubic).Key(20, Tear(.53f, .78f, -14), Ease.Linear).Key(23, Tear(.48f, .6f, -40), Ease.Linear)
                .Key(29, Bent().HandN(.02f, .56f).BladeN(-92))
                .Key(34, Other(.72f, .98f, 12), Ease.InCubic).Key(36, Other(.7f, 1.1f, 24), Ease.Linear).Key(39, Other(.58f, 1.26f, 46), Ease.Linear)
                .Key(47, Bent().Hip(-.04f, -.14f, 0).Chest(-6).HandF(.02f, 1.5f).Blade(110).HandN(.14f, 1.54f).BladeN(112)).Key(50, Bent().Hip(-.04f, -.14f, 0).Chest(-6).HandF(.02f, 1.5f).Blade(110).HandN(.14f, 1.54f).BladeN(112))
                .Key(54, Both(.77f, 1.02f, 2), Ease.InCubic).Key(56, Both(.77f, .8f, -16, -32), Ease.Linear).Key(59, Both(.72f, .56f, -36, -38), Ease.Linear)
                .Key(86, Bent(), Ease.InOutQuad)
                .Hit(18, 23, Right, 3, HitLevel.Mid, new Vector2(.5f, 0), stun: 13, hitstop: 4, shake: .06f, radius: .09f).Vector(StrikeVector.HighOverhead)
                .Hit(34, 39, Left, 3, HitLevel.Mid, new Vector2(.6f, .1f), stun: 14, hitstop: 4, shake: .06f, radius: .09f).Vector(StrikeVector.Upward)
                .Hit(54, 59, Right, 4, HitLevel.Mid, new Vector2(2.7f, .3f), stun: 20, hitstop: 7, shake: .16f, heavy: true, radius: .1f, postureMul: 1.2f).Vector(StrikeVector.HighOverhead)
                .Fx(8, 8, FxKind.Glint).Fx(26, 26, FxKind.Glint).Fx(43, 43, FxKind.Glint)
                .Fx(16, 24, FxKind.TrailBlade).Fx(32, 40, FxKind.TrailBladeN).Fx(52, 60, FxKind.TrailBlade).Sword();

            rake = new MoveDef("stalker.rake", "Gutter Rake", 54).Move(0, 1, 0f)
                .Key(9, Low().Hip(-.1f, -.32f, -16).HandF(-.34f, .7f).Blade(-128)).Key(17, Low().HandF(-.42f, .52f).Blade(-140))
                .Key(22, Sweep(.68f, .42f, -14), Ease.InCubic).Key(24, Sweep(.73f, .44f, -4), Ease.Linear).Key(27, Sweep(.71f, .56f, 12), Ease.Linear)
                .Key(54, Bent(), Ease.InOutQuad)
                .Hit(22, 27, Right, 6, HitLevel.Low, new Vector2(2, .3f), stun: 18, hitstop: 6, shake: .12f, radius: .09f).Vector(StrikeVector.Low)
                .Fx(11, 11, FxKind.Glint).Fx(20, 28, FxKind.TrailBlade).Sword();

            // One arm over the shoulder, then the other. From a ledge they come down at a slant.
            knives = new MoveDef("stalker.knives", "Two Nails", 66).Move(0, 1, 0f)
                .Key(13, Bent().Hip(-.06f, -.1f, 2).Chest(4).Head(4).HandF(-.1f, 1.46f).Blade(130).HandN(.5f, 1.08f).BladeN(14))
                .Key(22, Bent().Hip(.04f, -.12f, -6).Chest(-20).Head(16).HandF(.55f, 1.12f).Blade(0).HandN(.14f, .86f).BladeN(60), Ease.InCubic)
                .Key(32, Bent().Hip(-.04f, -.12f, 0).Chest(0).Head(4).HandF(.3f, .7f).Blade(-50).HandN(-.02f, 1.5f).BladeN(134))
                .Key(38, Bent().Hip(.05f, -.12f, -6).Chest(-22).Head(18).HandN(.62f, 1.1f).BladeN(0).HandF(.2f, .66f).Blade(-60), Ease.InCubic)
                .Key(66, Bent(), Ease.InOutQuad)
                .Fx(8, 8, FxKind.Glint).Fx(27, 27, FxKind.Glint)
                .Step(22, f => Throws(f, new Vector2(.75f, 1f))).Step(38, f => Throws(f, new Vector2(.88f, 1.02f)));

            leap = Falls(Leap, "Low Eaves", 88, from: 24, land: 50, live: 47, height: 1.7f, dmg: 8);
            drop = Falls(Drop, "Eaves Fall", 78, from: 20, land: 41, live: 38, height: .45f, dmg: 9);

            wall = new MoveDef(Wall, "Off the Wall", 100).Move(0, 1, 0f)
                .Key(7, Low()).Key(14, Tucked(.05f)).Key(Clings, Tucked(0).HandF(-.3f, 1.4f).Blade(150).HandN(.4f, .9f).BladeN(-10))
                .Key(Springs, Tucked(0).HandF(-.3f, 1.4f).Blade(150).HandN(.4f, .9f).BladeN(-10))
                .Key(44, Tucked(.08f).HandF(.2f, 1f).Blade(40).HandN(.3f, 1.1f).BladeN(60)).Key(52, Kick(), Ease.InCubic).Key(57, Kick(.76f, .6f, 40), Ease.Linear)
                .Key(62, Low()).Key(74, Low()).Key(100, Bent(), Ease.InOutQuad)
                .NoPush(Springs, Lands)
                .Hit(52, 57, Boot, 8, HitLevel.Mid, new Vector2(4.2f, .6f), stun: 24, hitstop: 8, shake: .24f, knockdown: true, heavy: true, radius: .12f, postureMul: 1.4f)
                .Vector(StrikeVector.Thrust)
                .Fx(6, 6, FxKind.Glint).Fx(40, 40, FxKind.Glint).Fx(50, 58, FxKind.TrailFootN)
                .Cue(Clings, OrderStalkerLook.Scrape).Cue(Lands, OrderStalkerLook.Landing);
            wall.Step(HopsFrom, SetsOff);
            for (int k = HopsFrom; k <= Lands; k++) wall.Step(k, FliesOffTheWall);

            inside = CloseString.Make(Inside, "Under the Eaves", 70, new(claws, 16, 5), new(rake, 40, 6)).Move(0, 1, 0f).Fx(5, 5, FxKind.Glint);
        }

        /// <summary>It gathers, goes up, and comes down with both hands on the place its shadow lies on, and stays there bent over them: the time to strike it.</summary>
        static MoveDef Falls(string id, string name, int total, int from, int land, int live, float height, int dmg) => new MoveDef(id, name, total).Move(0, 1, 0f)
            .Key(from - 8, Low()).Key(from - 2, Low()).Key(from + 4, Tucked(.04f), Ease.OutQuad).Key(live - 6, Tucked(.04f))
            .Key(live, Both(.82f, .74f, -6, -40, -.26f), Ease.InCubic).Key(live + 2, Both(.75f, .52f, -28, -46, -.36f), Ease.Linear).Key(live + 5, Both(.69f, .42f, -34, -48, -.4f), Ease.Linear)
            .Key(live + 22, Low()).Key(total, Bent(), Ease.InOutQuad)
            .Vault(from, land, -Short, height, .4f, .3f).Onto().NoPush(from, land)
            .Hit(live, live + 5, Right, dmg, HitLevel.Overhead, new Vector2(2.6f, .3f), stun: 25, hitstop: 9, shake: .28f, heavy: true, radius: .11f, postureMul: 1.5f)
            .Vector(StrikeVector.HighOverhead)
            .Cue(2, OrderStalkerLook.Shadow).Cue(from, OrderStalkerLook.Leaves).Cue(land, OrderStalkerLook.Landing)
            .Fx(from - 6, from - 6, FxKind.Glint).Fx(live - 3, live + 6, FxKind.TrailBlade).Sword();

        // ---------------------------------------------------------------- the nails

        /// <summary>A nail off his hand is a kunai in the fight. Parried, it goes back the way it came, up to the ledge as well.</summary>
        static readonly ProjectileDef Nail = new()
        {
            id = "stalker.nail",
            hit = new HitWindow { dmg = 3, level = HitLevel.Mid, kb = new Vector2(.7f, .2f), stun = 12, hitstop = 3, shake = .05f, radius = .09f },
            speed = 9.6f, radius = .09f, lifeFrames = 72, maxHits = 1, flightCue = Fighter.KunaiCue, parryable = true,
            onHit = (p, target, result) =>
            {
                if (result == HitResult.Parried && target is Fighter by) Projectile.SpawnAimed(p.Ctx, by, Fighter.KunaiProjectile, p.Position, -p.Velocity * 1.15f);
            },
        };

        /// <summary>At the height a standing Kage has his chest and a crouching one nothing.</summary>
        const float NailsAt = 1.2f;

        static void Throws(Fighter f, Vector2 hand)
        {
            if (f.ctx == null) return;
            var from = f.Pos + new Vector2(hand.x * f.facing, hand.y);
            Vector2 to = f.opponent != null ? new Vector2(f.opponent.Pos.x, f.opponent.Floor + NailsAt) - from : Vector2.right * f.facing;
            // never straight down past its own feet, and never behind it
            to.x = f.facing * Mathf.Max(to.x * f.facing, Mathf.Abs(to.y) * .4f, .2f);
            var nail = Projectile.SpawnAimed(f.ctx, f, Nail, from, to.normalized * Nail.speed);
            nail.Through = f.FloorLedge;
            f.CombatAudio?.Play("proj_kunai_throw", SfxKind.Slash);
        }

        // ---------------------------------------------------------------- the wall

        sealed class Flight { public float From, Wall, To, Floor; }
        static readonly ConditionalWeakTable<Fighter, Flight> Flights = new();

        static void SetsOff(Fighter f)
        {
            var way = Flights.GetOrCreateValue(f);
            (way.From, way.Floor, way.Wall) = (f.Pos.x, f.Floor, OrderStalker.WallAt(f, f.opponent) ?? f.Pos.x);
        }

        /// <summary>Back and up to the wall, a while on it, and off it feet first at where Kage stands as he lets go.</summary>
        static void FliesOffTheWall(Fighter f)
        {
            var way = Flights.GetOrCreateValue(f);
            float t = f.MoveTime;
            if (t < Springs) way.To = Aim(f, way);
            Vector2 want;
            if (t <= Clings)
            {
                float u = Mathf.InverseLerp(HopsFrom, Clings, t);
                want = new Vector2(Mathf.Lerp(way.From, way.Wall, KMath.Apply(Ease.OutQuad, u)), way.Floor + ClingsAt * KMath.Apply(Ease.OutQuad, u));
            }
            else if (t <= Springs) want = new Vector2(way.Wall, way.Floor + ClingsAt - .12f * Mathf.InverseLerp(Clings, Springs, t));        // the claws give a little
            else
            {
                float u = Mathf.InverseLerp(Springs, Lands, t);
                want = new Vector2(Mathf.Lerp(way.Wall, way.To, 1f - Mathf.Pow(1f - u, 1.5f)), way.Floor + (ClingsAt - .12f) * (1f - u * u) + .35f * Mathf.Sin(u * Mathf.PI));
            }
            float dt = Time.fixedDeltaTime;
            var v = (want - f.rb.position) / dt;
            v.y -= Physics2D.gravity.y * f.rb.gravityScale * dt;
            f.rb.linearVelocity = t >= Lands ? Vector2.zero : v;
        }

        static float Aim(Fighter f, Flight way)
        {
            if (f.opponent == null) return way.Wall + f.facing * 2f;
            float ahead = Mathf.Clamp((f.opponent.Pos.x - way.Wall) * f.facing - Short, 0f, 4.4f);
            return Mathf.Clamp(way.Wall + f.facing * ahead, f.StageLeft, f.StageRight);
        }

        // ---------------------------------------------------------------- which one

        /// <summary>He stands over Kage: the fall takes the place of the leap.</summary>
        static bool Over(Fighter self) => self?.opponent != null && self.Pos.y - self.opponent.Pos.y > .8f && self.Floor - self.opponent.Floor > .5f;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self) => air ? null : b switch
        {
            Btn.S when dy < 0 => rake,
            Btn.S => claws,
            Btn.P => Over(self) ? drop : leap,
            Btn.K => knives,
            _ => null,
        };

        public override IEnumerable<MoveDef> Own => new[] { claws, rake, knives, leap, drop, wall };
        public override MoveDef Ability(string id) => id == Inside ? inside : id == Wall ? wall : null;

        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            new AttackPattern("shingle tear", new AiTuning.PatternBand(5, 1.2f, 84), new PatternStep(Btn.S)),
            new AttackPattern("gutter rake", new AiTuning.PatternBand(4, 1.28f, 80), new PatternStep(Btn.S, vertical: -1)),
            new AttackPattern("low eaves", new AiTuning.PatternBand(5, 3.9f, 170) { near = 1.8f }, new PatternStep(Btn.P)),
            new AttackPattern("two nails", new AiTuning.PatternBand(3, 6, 230) { near = 2.6f }, new PatternStep(Btn.K)),
        };
    }
}
