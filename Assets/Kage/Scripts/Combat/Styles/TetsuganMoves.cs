using System.Collections.Generic;
using UnityEngine;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// Tetsugan, the basalt kanabo (docs/weapon-moves/tetsugan.md): every Weapon press is its own; the punch button and the boots are the cleaver family's, and their links into a cut
    /// lead to the club instead.
    /// <list type="bullet">
    /// <item><b>The string</b>: Butt Check, Rib Sweep, Overhead Drop.</item>
    /// <item><b>The brace</b>: the first two swings end with the club level across him (<see cref="CheckBraceFrom"/>, <see cref="SweepBraceFrom"/>), so a pause is a brace. With the Weapon
    /// button kept down he stays in it (<see cref="brace"/>, also Back + Weapon) and calls the foe on. A foe that rushes in meets <see cref="Shove"/> (<see cref="RushBrace"/>,
    /// set in <see cref="TetsuganStyle"/>). One that waits gets the <see cref="BraceTotal"/> - <see cref="BraceOpens"/> frames in which he lets the stone down, and nothing cuts those short.</item>
    /// </list>
    /// Frames are authored at 60 a second. The poses put the club where the drawings have it (Tools/kage_combat/characters/kage_tetsugan.py), and the travel is the drawings' own steps.
    /// The stone alone strikes (<see cref="Collar"/>), and on the Shoulder Drive the flat of its cap (<see cref="Cap"/>): the grip never does, so the family's pommel blow is not his.
    /// </summary>
    public sealed class TetsuganMoves : StyledMoves
    {
        /// <summary>Metres from the lead hand, at the top of the wrap, to the flat of the cap.</summary>
        public const float BladeLength = 0.9f;
        /// <summary>Where on that line the stone begins, and where its cap does.</summary>
        const float Collar = 0.13f, Cap = 0.82f;

        /// <summary>The frames of the two swings in which the club is braced, and the one on which a held button keeps it there.</summary>
        public const int CheckBraceFrom = 21, CheckBraceTo = 32, SweepBraceFrom = 25, SweepBraceTo = 36, Stays = 4;
        /// <summary>The held brace: set from this frame, held at least to <see cref="BraceLeast"/> and at most until <see cref="BraceOpens"/>, and then he is open to the end.</summary>
        public const int BraceSet = 6, BraceLeast = 26, BraceOpens = 44, BraceTotal = 62;
        /// <summary>Where it goes on from a swing that ended in it: the first frame whose drawing has the club as level as the swing left it.</summary>
        public const int BraceCarriedOn = 9;
        /// <summary>Metres ahead at which a rush sets off the shove.</summary>
        public const float BraceReach = 1.7f;
        /// <summary>The frame the Overhead Drop meets the deck.</summary>
        public const int DropLands = 25;

        public readonly MoveDef check, sweep, drop, drive, brace, barrel, heave, airDrop;

        /// <summary>Stone Shove: what a rush into the braced club earns.</summary>
        public static readonly MoveDef Shove = BuildShove();

        static readonly HitPoint[] Stone = { HitPoint.Blade };

        // His own copy of the family's moves, so that their links can lead to the club without changing them for Onikiri.
        readonly CleaverMoves _c;

        static Pose P() => new Pose();
        static Pose Hold(Pose p, float x, float y, float blade) => p.HandF(x, y).Blade(blade).Grip();
        static Pose Body(float hx, float hy, float lean, float chest) => P().Hip(hx, hy, lean).Chest(chest).Head(-(lean + chest) * 0.5f).Feet(0.36f, -0.34f);

        /// <summary>His stance: planted and upright, the stone on the rear shoulder.</summary>
        static Pose Guard() => Hold(Body(0f, -0.1f, 2f, 4f), 0.04f, 1.36f, 127f);
        /// <summary>The brace: down behind the stone, level across him.</summary>
        static Pose Across() => Hold(Body(0.02f, -0.2f, -4f, -6f), 0.5f, 1.14f, 12f);

        static MoveDef BuildShove() => new MoveDef("tetsugan.shove", "Stone Shove", 33)
            .Key(2, Hold(Body(-0.02f, -0.18f, -2f, 0f), 0.42f, 1.12f, 20f), Ease.OutQuad)
            .Key(5, Hold(Body(0.14f, -0.26f, -12f, -24f), 0.64f, 1.04f, 26f), Ease.OutExpo)
            .Key(8, Hold(Body(0.2f, -0.28f, -14f, -30f), 0.86f, 0.93f, 21f), Ease.Linear)
            .Key(16, Hold(Body(0.2f, -0.28f, -14f, -30f), 0.84f, 0.93f, 24f))
            .Key(33, Guard(), Ease.InOutQuad)
            .Hit(5, 8, new[] { HitPoint.Blade }, 10, HitLevel.Mid, new Vector2(7.5f, 1.2f), stun: 30, hitstop: 9, shake: 0.34f, heavy: true, radius: 0.12f, postureMul: 1.6f)
            .Vector(StrikeVector.Thrust).Segment(Collar, 1f)
            .Invuln(0, 8)
            .Gust(5, new Vector2(11f, 0.6f), 0.16f)
            .Fx(4, 10, FxKind.TrailBlade).Fx(5, 5, FxKind.Dust).Sword().Cancel(20);

        public TetsuganMoves(CleaverMoves family) : base(family)
        {
            _c = CleaverMoves.Build(KatanaMoves.Build());
            if (family.arts != null) KageArts.Teach(_c);
            ShareBodyMoves(_c);

            check = new MoveDef("tetsugan.check", "Butt Check", 39)
                .Key(9, Hold(Body(-0.05f, -0.12f, 4f, 10f), -0.06f, 1.3f, 148f), Ease.OutQuad)
                .Key(14, Hold(Body(0.1f, -0.2f, -8f, -16f), 0.56f, 1.16f, 34f), Ease.InQuad)
                .Key(15, Hold(Body(0.1f, -0.2f, -8f, -16f), 0.62f, 1.09f, 23f), Ease.Linear)
                .Key(17, Hold(Body(0.1f, -0.2f, -8f, -16f), 0.54f, 1.08f, 18f), Ease.Linear)
                .Key(CheckBraceFrom + 4, Across(), Ease.InOutQuad)
                .Key(CheckBraceTo, Across())
                .Key(39, Guard(), Ease.InOutQuad)
                .Hit(14, 17, Stone, 9, HitLevel.Mid, new Vector2(2.4f, 0.2f), stun: 21, hitstop: 7, shake: 0.18f, radius: 0.11f, postureMul: 1.2f)
                .Vector(StrikeVector.Mid).Segment(Collar, 1f)
                .Gust(14, new Vector2(9f, -1.5f), 0.15f)
                .Fx(12, 18, FxKind.TrailBlade).Fx(14, 14, FxKind.Dust).Sword().Cancel(20);

            sweep = new MoveDef("tetsugan.sweep", "Rib Sweep", 43)
                .Key(8, Hold(Body(-0.04f, -0.16f, 4f, 6f), -0.2f, 1.02f, 176f), Ease.OutQuad)
                .Key(13, Hold(Body(0.12f, -0.18f, -8f, -20f), 0.66f, 0.93f, 0f), Ease.InQuad)
                .Key(15, Hold(Body(0.12f, -0.16f, -8f, -18f), 0.6f, 1.03f, -2f), Ease.Linear)
                .Key(17, Hold(Body(0.1f, -0.12f, -6f, -14f), 0.58f, 1.13f, 1f), Ease.Linear)
                .Key(SweepBraceFrom + 4, Across(), Ease.InOutQuad)
                .Key(SweepBraceTo, Across())
                .Key(43, Guard(), Ease.InOutQuad)
                .Hit(13, 17, Stone, 13, HitLevel.Mid, new Vector2(3.4f, 0.4f), stun: 25, hitstop: 9, shake: 0.26f, heavy: true, radius: 0.12f, postureMul: 1.35f)
                .Vector(StrikeVector.Mid).Segment(Collar, 1f)
                .Gust(13, new Vector2(12f, 0.6f), 0.18f)
                .Fx(11, 19, FxKind.TrailBlade).Fx(13, 13, FxKind.Dust).Sword().Cancel(24);

            drop = new MoveDef("tetsugan.drop", "Overhead Drop", 62)
                .Key(11, Hold(Body(-0.06f, -0.04f, 6f, 16f), -0.06f, 1.78f, 128f), Ease.OutQuad)
                .Key(18, Hold(Body(-0.08f, -0.03f, 8f, 22f), -0.1f, 1.84f, 146f), Ease.InOutQuad)
                .Key(22, Hold(Body(0.12f, -0.3f, -10f, -34f), 0.71f, 1.3f, 8f), Ease.InCubic)
                .Key(23, Hold(Body(0.12f, -0.33f, -10f, -36f), 0.76f, 0.86f, -19f), Ease.Linear)
                .Key(DropLands, Hold(Body(0.12f, -0.36f, -10f, -40f), 0.74f, 0.52f, -24f), Ease.Linear)
                .Key(27, Hold(Body(0.12f, -0.38f, -10f, -42f), 0.74f, 0.42f, -14f), Ease.Linear)
                .Key(40, Hold(Body(0.12f, -0.36f, -10f, -40f), 0.62f, 0.34f, -6f))
                .Key(62, Guard(), Ease.InOutQuad)
                .Armour(8, 27)
                .Hit(22, 27, Stone, 22, HitLevel.Overhead, new Vector2(1.4f, -3.2f), stun: 32, hitstop: 12, shake: 0.5f, knockdown: true, heavy: true, radius: 0.12f, postureMul: 1.7f)
                .Vector(StrikeVector.HighOverhead).Segment(Collar, 1f)
                .Gust(22, new Vector2(5.5f, -11.5f), 0.2f)
                .Fx(19, 27, FxKind.TrailBlade).Fx(DropLands, DropLands, FxKind.Shockwave).Fx(DropLands, DropLands, FxKind.Dust).Sword();

            drive = new MoveDef("tetsugan.drive", "Shoulder Drive", 46)
                .Key(9, Hold(Body(-0.02f, -0.18f, -4f, -8f), 0.16f, 1.14f, 20f), Ease.OutQuad)
                .Key(16, Hold(Body(0.16f, -0.24f, -14f, -28f), 0.52f, 0.83f, 0f), Ease.InQuad)
                .Key(19, Hold(Body(0.16f, -0.24f, -14f, -28f), 0.74f, 0.75f, 0f), Ease.Linear)
                .Key(21, Hold(Body(0.14f, -0.2f, -12f, -24f), 0.68f, 0.92f, 1f), Ease.Linear)
                .Key(27, Hold(Body(0.14f, -0.22f, -12f, -22f), 0.58f, 1.1f, 12f))
                .Key(46, Guard(), Ease.InOutQuad)
                .Armour(6, 21)
                .Hit(16, 21, Stone, 15, HitLevel.Mid, new Vector2(4.8f, 0.8f), stun: 28, hitstop: 10, shake: 0.34f, knockdown: true, heavy: true, radius: 0.13f, postureMul: 1.5f)
                .Vector(StrikeVector.Thrust).Segment(Cap, 1f)
                .Gust(16, new Vector2(12f, 0.6f), 0.18f)
                .Fx(8, 20, FxKind.AfterImage).Fx(14, 22, FxKind.TrailBlade).Fx(6, 6, FxKind.Dust).Fx(16, 16, FxKind.Dust).Sword();

            // No blow of its own, and nothing cuts the end of it short: that is the price of waiting it out.
            brace = new MoveDef("tetsugan.brace", "Stone Brace", BraceTotal)
                .Key(BraceSet, Across(), Ease.OutQuad)
                .Key(BraceOpens, Across())
                .Key(BraceTotal, Guard(), Ease.InOutQuad)
                .Armour(BraceSet, BraceOpens - 1)
                .Fx(5, 5, FxKind.Dust).Sword();
            for (int f = BraceLeast; f < BraceOpens; f++) brace.Step(f, self => self.LetBraceDown());

            check.Step(CheckBraceFrom + Stays, self => self.StayBraced(brace));
            sweep.Step(SweepBraceFrom + Stays, self => self.StayBraced(brace));

            barrel = new MoveDef("tetsugan.barrel", "Low Barrel Roll", 45)
                .Key(9, Hold(Body(-0.04f, -0.32f, -2f, -14f), -0.2f, 0.7f, -164f), Ease.OutQuad)
                .Key(14, Hold(Body(0.08f, -0.36f, -10f, -34f), 0.52f, 0.52f, -26f), Ease.InQuad)
                .Key(16, Hold(Body(0.08f, -0.36f, -10f, -34f), 0.53f, 0.55f, -27f), Ease.Linear)
                .Key(18, Hold(Body(0.08f, -0.36f, -10f, -34f), 0.44f, 0.65f, -36f), Ease.Linear)
                .Key(26, Hold(Body(0.08f, -0.34f, -10f, -30f), 0.34f, 0.9f, -20f))
                .Key(45, Guard(), Ease.InOutQuad)
                .Hit(14, 18, Stone, 11, HitLevel.Low, new Vector2(1.6f, 1.4f), stun: 24, hitstop: 8, shake: 0.22f, knockdown: true, otg: true, radius: 0.12f, postureMul: 1.2f)
                .Vector(StrikeVector.Low).Segment(Collar, 1f)
                .Gust(14, new Vector2(9.5f, -2f), 0.16f)
                .Fx(10, 19, FxKind.TrailBlade).Fx(12, 12, FxKind.Dust).Fx(17, 17, FxKind.Dust).Sword().Cancel(22);

            heave = new MoveDef("tetsugan.heave", "Underhand Heave", 48)
                .Key(10, Hold(Body(-0.02f, -0.38f, -6f, -30f), 0.02f, 0.5f, -160f), Ease.OutQuad)
                .Key(15, Hold(Body(0.08f, -0.14f, -4f, -10f), 0.48f, 1.08f, 4f), Ease.InQuad)
                .Key(16, Hold(Body(0.08f, -0.12f, -2f, -4f), 0.44f, 1.2f, 18f), Ease.Linear)
                .Key(18, Hold(Body(0.08f, -0.06f, 4f, 10f), 0.3f, 1.43f, 48f), Ease.Linear)
                .Key(20, Hold(Body(0.06f, -0.04f, 6f, 16f), 0.16f, 1.6f, 66f), Ease.Linear)
                .Key(28, Hold(Body(0.04f, -0.04f, 6f, 16f), 0.12f, 1.74f, 88f))
                .Key(48, Guard(), Ease.InOutQuad)
                .Armour(6, 18)
                .Hit(15, 20, Stone, 16, HitLevel.Mid, new Vector2(1.6f, 6.4f), stun: 30, hitstop: 10, shake: 0.38f, launch: true, knockdown: true, heavy: true, radius: 0.12f, postureMul: 1.45f)
                .Vector(StrikeVector.Upward).Segment(Collar, 1f)
                .Gust(15, new Vector2(6f, 10f), 0.2f)
                .Fx(13, 22, FxKind.TrailBlade).Fx(14, 14, FxKind.Dust).Sword().JumpCancel(24);

            Pose Air(float lean, float chest, float hy = 0f) => P().Hip(0f, hy, lean).Chest(chest).Head(-chest * 0.5f).LegN(68f, -98f).LegF(48f, -90f);
            airDrop = new MoveDef("tetsugan.airDrop", "Two-Hand Drop", 46)
                .Key(7, Hold(Air(-2f, 12f), -0.04f, 1.82f, 140f), Ease.OutQuad)
                .Key(11, Hold(Air(-8f, -30f, -0.22f), 0.72f, 0.66f, 6f), Ease.InCubic)
                .Key(16, Hold(Air(-8f, -36f, -0.34f), 0.72f, 0.5f, -16f), Ease.Linear)
                .Key(32, Hold(Air(-8f, -36f, -0.34f), 0.72f, 0.5f, -16f), Ease.Linear)
                .Key(46, Hold(Air(-6f, -14f), 0.44f, 0.98f, -20f))
                .Hit(11, 32, Stone, 17, HitLevel.Overhead, new Vector2(1.6f, -1.4f), stun: 28, hitstop: 12, shake: 0.4f, knockdown: true, heavy: true, radius: 0.12f, postureMul: 1.5f)
                .Vector(StrikeVector.HighOverhead).Segment(Collar, 1f)
                .Gust(11, new Vector2(6f, -9.5f), 0.18f)
                .Fx(9, 32, FxKind.TrailBlade).Sword().Air();

            check.chain[Btn.S] = sweep;
            check.chain[Btn.K] = _c.pushKick;           // off him
            sweep.chain[Btn.S] = drop;
            sweep.chain[Btn.K] = _c.pushKick;
            barrel.chain[Btn.S] = heave;                // Down + S, S: out from under him, then up
            Shove.chain[Btn.S] = drive;                 // after the foe it threw back
            LinkFamily();
            TakeSteps();
        }

        /// <summary>
        /// His feet: metres he is carried from frame to frame, read off the drawings of each blow, so that a planted foot stays where it is. The family's own moves were stepped for
        /// Onikiri's drawings, and on his copy they take these instead. A clip drawn again needs its line measured again.
        /// </summary>
        void TakeSteps()
        {
            foreach (var m in new[] { sweep, barrel, _c.hack, _c.hack2, _c.lowHack }) Step(m);      // both feet planted from first to last
            Step(drop, (0, 0, -0.15f), (1, 2, -0.04f), (3, 4, 0.07f), (5, 11, -0.01f), (12, 12, 0.08f), (13, 16, 0.07f), (17, 20, -0.02f), (21, 22, -0.11f), (23, 26, -0.05f), (27, 31, 0.04f), (32, 34, 0.05f), (51, 59, 0.13f), (60, 60, 0.01f));
            Step(drive, (0, 0, 0.14f), (2, 2, 0.22f), (3, 4, 0.36f), (6, 6, 0.18f), (7, 8, 0.23f), (10, 12, 0.24f), (13, 15, 0.02f), (16, 17, -0.01f), (18, 19, 0.08f), (20, 21, 0.22f), (22, 22, 0.05f), (24, 25, 0.15f), (26, 26, 0.1f), (28, 28, 0.11f), (29, 30, 0.04f), (38, 40, 0.17f), (42, 44, 0.16f));
            Step(heave, (0, 3, -0.1f), (4, 5, -0.12f), (8, 8, -0.04f), (9, 18, 0.05f), (19, 31, 0.17f), (32, 34, 0.03f), (35, 40, -0.13f), (41, 46, 0.07f));
            Step(_c.hew, (0, 0, -0.15f), (1, 2, -0.04f), (3, 3, 0.07f), (4, 9, -0.01f), (10, 10, 0.08f), (11, 13, 0.08f), (14, 16, -0.03f), (17, 18, -0.09f), (19, 22, -0.07f), (23, 26, 0.02f), (27, 29, 0.08f), (30, 37, -0.01f), (38, 42, 0.14f));
            Step(_c.stepHack, (0, 0, -0.09f), (1, 1, -0.04f), (2, 3, 0.04f), (4, 4, 0.11f), (6, 7, 0.13f), (8, 16, 0.26f), (17, 22, 0.08f), (23, 24, -0.01f), (25, 26, -0.15f), (27, 28, -0.19f), (30, 31, -0.12f));
            Step(_c.kick, (0, 1, 0.18f), (3, 3, 0.09f), (4, 4, 0.03f), (5, 6, 0.17f), (7, 19, -0.16f), (20, 20, -0.02f), (21, 23, -0.23f), (24, 27, -0.07f), (28, 28, -0.01f));
            Step(_c.pushKick, (0, 1, 0.18f), (3, 3, 0.09f), (4, 4, 0.03f), (5, 6, 0.17f), (7, 18, -0.13f), (19, 21, -0.05f), (22, 24, -0.23f), (25, 30, -0.08f));
            Step(_c.lowKick);
        }

        static void Step(MoveDef m, params (int from, int to, float metres)[] steps)
        {
            m.motions.Clear();
            foreach (var (from, to, metres) in steps) m.Travel(from, to, metres);
        }

        /// <summary>The links of his hands and boots that led into one of the family's big cuts lead to the club.</summary>
        void LinkFamily()
        {
            _c.hack.chain[Btn.S] = sweep;
            _c.stepHack.chain[Btn.S] = sweep;
            _c.hack2.chain[Btn.P] = drop;
            _c.hack2.chain[Btn.S] = drop;
            _c.lowHack.chain[Btn.S] = heave;
            _c.kick.chain[Btn.S] = drop;
            if (_c.arts != null) _c.arts.turningKick.chain[Btn.S] = drive;      // after the foe it sent away
        }

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (b == Btn.X) return null;
            if (air) return b == Btn.S ? airDrop : _c.Select(b, fwd, dy, true, self);
            if (b != Btn.S)
            {
                var m = _c.Select(b, fwd, dy, false, self);
                return m == _c.charge ? drive : m == _c.pommel ? _c.kick : m;
            }
            if (dy > 0) return heave;
            if (dy < 0) return barrel;
            if (fwd < 0) return brace;
            return fwd > 0 || (self != null && self.IsForwardDash) ? drive : check;
        }

        public override MoveDef Ability(string abilityId) => null;
        public override MoveDef BareHanded(MoveDef m) => _c.BareHanded(m);

        public override IEnumerable<MoveDef> All
        {
            get
            {
                foreach (var m in new[]
                {
                    check, sweep, drop, drive, brace, Shove, barrel, heave, airDrop,
                    _c.hack, _c.hack2, _c.stepHack, _c.lowHack, _c.hew, _c.kick, _c.pushKick, _c.lowKick, _c.airChop, _c.airKick,
                    throwGrab, throwWhiff, roll, backflip, getUp, getUpFront,
                }) yield return m;
                if (_c.arts != null) foreach (var m in _c.arts.All) yield return m;
            }
        }
    }
}
