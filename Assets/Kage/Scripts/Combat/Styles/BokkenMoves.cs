using System.Collections.Generic;
using UnityEngine;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>The brothers' shared practice form. No shop entry, perks, projectiles or meter cost.</summary>
    public sealed class BokkenMoves : MoveSet
    {
        public static readonly WeaponStyle Buttons = new()
        {
            weaponId = "bokken",
            buildMoves = family => new BokkenMoves((KatanaMoves)family)
        };

        static readonly HitPoint[] Blade = { HitPoint.Blade };
        readonly KatanaMoves _base;
        readonly MoveDef _wrist, _return, _thrust, _shin, _crown, _retreat, _double, _receive;

        // Keep the centre of mass over the feet. The extended lead foot plants before the point arrives.
        static Pose Cut(float step, float sink, float lean, float x, float y, float angle) =>
            new Pose().Hip(step, sink, lean * .35f).Chest(lean).Head(-lean * .64f)
                .Feet(.26f + step, -.24f + step * .3f).Grip().HandF(x, y).Blade(angle);

        BokkenMoves(KatanaMoves katana)
        {
            _base = katana;
            ShareBodyMoves(katana);

            // Short kote cut. The hands finish low, ready to turn over for the rising return.
            _wrist = new MoveDef("bokkenWrist", "Wrist Cut", 23)
                .Key(4, Cut(-.03f, -.10f, -3, .2f, 1.19f, 68))
                .Key(8, Cut(.08f, -.15f, -17, .49f, 1.05f, -9), Ease.OutQuad)
                .Key(11, Cut(.09f, -.17f, -21, .44f, .82f, -21))
                .Key(23, Stance(), Ease.InOutQuad)
                .Hit(6, 10, Blade, 4, HitLevel.High, new Vector2(.85f, 0), stun: 11, hitstop: 3, shake: .05f, radius: .065f)
                .Move(3, 7, 1.35f).Fx(5, 11, FxKind.TrailBlade).Sword().Cancel(11);

            _return = new MoveDef("bokkenReturn", "Turning Cut", 26)
                .Key(4, Cut(.02f, -.23f, -22, .22f, .69f, -57).EdgeUp())
                .Key(9, Cut(.10f, -.12f, -12, .5f, 1.08f, 12).EdgeUp(), Ease.InQuad)
                .Key(13, Cut(.07f, -.06f, -3, .32f, 1.38f, 63).EdgeUp(), Ease.OutCubic)
                .Key(26, Stance(), Ease.InOutQuad)
                .Hit(7, 11, Blade, 6, HitLevel.Mid, new Vector2(1.35f, .45f), stun: 13, hitstop: 4, shake: .08f)
                .Move(4, 9, 1.8f).Fx(5, 13, FxKind.TrailBlade).Sword().Cancel(14);

            // A straight two-handed entry with no invulnerability. Sidestep or parry the extended point.
            _thrust = new MoveDef("bokkenThrust", "Stepping Thrust", 32)
                .Key(6, Cut(-.09f, -.21f, -5, .02f, .93f, 8), Ease.InOutQuad)
                .Key(9, Cut(-.07f, -.23f, -10, .06f, .94f, 5))
                .Key(13, Cut(.17f, -.22f, -23, .65f, 1.06f, 0), Ease.OutExpo)
                .Key(17, Cut(.16f, -.22f, -23, .63f, 1.05f, -2))
                .Key(23, Cut(.03f, -.15f, -11, .21f, .92f, 14))
                .Key(32, Stance(), Ease.InOutQuad)
                .Hit(11, 16, Blade, 8, HitLevel.Mid, new Vector2(2.1f, 0), stun: 15, hitstop: 5, shake: .11f, radius: .07f)
                .Move(7, 13, 4.25f).Fx(10, 16, FxKind.TrailBlade).Fx(12, 12, FxKind.Dust).Sword().Cancel(19);

            _shin = new MoveDef("bokkenShin", "Shin Sweep", 31)
                .Key(7, Cut(-.04f, -.32f, -22, .06f, .73f, 57), Ease.InOutQuad)
                .Key(12, Cut(.11f, -.42f, -29, .48f, .52f, -22), Ease.InQuad)
                .Key(15, Cut(.12f, -.43f, -31, .42f, .43f, -11))
                .Key(22, Cut(.01f, -.25f, -19, .27f, .68f, 21))
                .Key(31, Stance(), Ease.InOutQuad)
                .Hit(11, 15, Blade, 6, HitLevel.Low, new Vector2(1.2f, 0), stun: 14, hitstop: 4, shake: .08f)
                .Move(6, 12, 2.2f).Fx(8, 16, FxKind.TrailBlade).Fx(13, 13, FxKind.Dust).Sword().Cancel(16);

            _crown = new MoveDef("bokkenCrown", "Crown Cut", 39)
                .Key(8, Jodan(Cut(-.06f, -.06f, 7, .08f, 1.55f, 110)), Ease.InOutQuad)
                .Key(15, Cut(-.07f, -.04f, 9, .02f, 1.57f, 131))
                .Key(19, Cut(.09f, -.12f, -10, .41f, 1.33f, 30), Ease.InQuad)
                .Key(22, Cut(.14f, -.28f, -27, .51f, .86f, -25), Ease.OutCubic)
                .Key(28, Cut(.12f, -.26f, -26, .45f, .74f, -33))
                .Key(39, Stance(), Ease.InOutQuad)
                .Hit(18, 22, Blade, 11, HitLevel.Overhead, new Vector2(2.65f, 0), stun: 19, hitstop: 7, shake: .16f, heavy: true)
                .Move(14, 20, 3.55f).Fx(16, 23, FxKind.TrailBlade).Fx(21, 21, FxKind.Dust).Sword();

            // Hiki: cut on the break, then carry the weight onto the back foot.
            _retreat = new MoveDef("bokkenRetreat", "Parting Cut", 31)
                .Key(5, Cut(.05f, -.17f, -16, .2f, .85f, -42))
                .Key(10, Cut(.04f, -.11f, -9, .49f, 1.18f, 15).EdgeUp(), Ease.InQuad)
                .Key(15, Cut(-.12f, -.08f, 8, .17f, 1.42f, 80).EdgeUp())
                .Key(23, Cut(-.1f, -.19f, 5, .22f, 1.16f, 51))
                .Key(31, Stance(), Ease.InOutQuad)
                .Hit(8, 12, Blade, 6, HitLevel.High, new Vector2(1.7f, 0), stun: 13, hitstop: 4, shake: .07f)
                .Move(10, 20, -3.25f).Fx(6, 14, FxKind.TrailBlade).Sword();

            // The second blow is delayed. A block still leaves time to release and catch the return.
            _double = new MoveDef("bokkenDouble", "Crossing Cuts", 48)
                .Key(6, Hasso(Cut(-.03f, -.08f, 2, 0, 1.36f, 105)))
                .Key(11, Cut(.08f, -.14f, -12, .45f, 1.16f, 3), Ease.InQuad)
                .Key(15, Cut(.12f, -.28f, -26, .36f, .7f, -39))
                .Key(23, Cut(-.05f, -.34f, -14, .11f, .61f, -64), Ease.InOutQuad)
                .Key(29, Cut(.11f, -.14f, -13, .52f, 1.04f, 5).EdgeUp(), Ease.InQuad)
                .Key(34, Cut(.09f, -.05f, 5, .24f, 1.5f, 88).EdgeUp())
                .Key(48, Stance(), Ease.InOutQuad)
                .Hit(9, 13, Blade, 5, HitLevel.High, new Vector2(1, 0), stun: 12, hitstop: 4, shake: .07f)
                .Hit(27, 32, Blade, 8, HitLevel.Mid, new Vector2(2.5f, .4f), stun: 16, hitstop: 5, shake: .12f)
                .Move(6, 11, 1.65f).Move(24, 30, 3.1f)
                .Fx(7, 15, FxKind.TrailBlade).Fx(25, 34, FxKind.TrailBlade).Sword();

            // Kaeshi: turn a frontal cut over the brow and answer from this position.
            // Committing early leaves the wrists open through recovery.
            _receive = new MoveDef("bokkenReceive", "Turn Aside", 31)
                .Key(4, Kasumi(Cut(-.05f, -.14f, 4, .1f, 1.4f, 18)))
                .Key(13, Cut(-.09f, -.18f, 7, .25f, 1.42f, 38).EdgeUp())
                .Key(20, Cut(-.03f, -.18f, -6, .42f, 1.25f, 18))
                .Key(31, Stance(), Ease.InOutQuad).Sword();
            _receive.counterFrom = 4;
            _receive.counterTo = 13;
            _receive.counterFrontOnly = true;
            _receive.counterAnswer = _return;
            counterSlash = _return;

            _wrist.chain[Btn.P] = _return;
            _wrist.chain[Btn.S] = _crown;
            _return.chain[Btn.S] = _thrust;
            _thrust.chain[Btn.P] = _retreat;
            _thrust.chain[Btn.S] = _shin;
            _shin.chain[Btn.S] = _crown;
            _shin.chain[Btn.P] = _return;
        }

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (!air)
            {
                if (b == Btn.P && dy >= 0 && fwd <= 0) return fwd < 0 ? _retreat : _wrist;
                if (b == Btn.S && dy < 0) return _shin;
                if (b == Btn.S && fwd > 0) return _thrust;
                if (b == Btn.S && fwd < 0) return _receive;
                if (b == Btn.X) return _double;
            }
            return _base.Select(b, fwd, dy, air, self);
        }

        public override MoveDef BareHanded(MoveDef m) =>
            m == _wrist ? _base.jab : m == _return ? _base.crossFist : _base.BareHanded(m);

        public override IEnumerable<MoveDef> All
        {
            get
            {
                foreach (var m in _base.All) yield return m;
                yield return _wrist; yield return _return; yield return _shin; yield return _thrust;
                yield return _crown; yield return _retreat; yield return _double; yield return _receive;
            }
        }
    }
}
