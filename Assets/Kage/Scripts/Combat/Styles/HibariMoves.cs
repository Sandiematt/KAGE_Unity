using System.Collections.Generic;
using UnityEngine;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// Hibari, the jitte (docs/weapon-moves/hibari.md): a short rod with one hooked prong in his right hand, the left palm free. Every Weapon press is its own; the hands and
    /// the kicks are the katana set's, and their links into the blade lead to the rod instead.
    /// <list type="bullet">
    /// <item><b>The string</b>: Wrist Check, Rib Thrust, Backhand. Short, quick and planted.</item>
    /// <item><b>The catch</b> (Back + Weapon, <see cref="fork"/>): the fork takes a high blow of a weapon and nothing else (<see cref="Catches"/>). The bind turns the foe's weapon down and
    /// holds him, and for <see cref="SwitchFrames"/> the next thrust, neutral or forward, is the Side Switch.</item>
    /// <item><b>The Side Switch</b> (<see cref="turn"/>): past the foe, round to face him, and the thrust from there. With a wall at the foe's back he comes down on the side he started
    /// from (<see cref="MoveDef.vaultRoom"/>), and always inside the stage (<see cref="MoveDef.vaultMargin"/>).</item>
    /// </list>
    /// Frames are authored at 60 a second. The poses put the rod where the drawings have it (Tools/kage_combat/characters/kage_hibari.py), and the travel is the drawings' own steps.
    /// </summary>
    public sealed class HibariMoves : StyledMoves
    {
        /// <summary>From the collar to the cap, metres: the cap is 0.64 m from his fist and 0.50 m from the bottom of the fork.</summary>
        public const float BladeLength = 0.56f;
        /// <summary>The part of that line which strikes: from the bottom of the fork on.</summary>
        const float Fork = 0.107f;

        /// <summary>Frames after a catch in which the next thrust is the Side Switch.</summary>
        public const int SwitchFrames = 75;
        /// <summary>Frames the foe is held by the bind, if his own reel would be shorter or his string went on.</summary>
        const int HoldFrames = 34;
        /// <summary>Metres to the foe up to which a thrust can become the Side Switch. Further off it is the thrust.</summary>
        const float SwitchReach = 2.2f;
        /// <summary>The frame of the Side Switch on which he is past the foe and turns to him.</summary>
        public const int TurnFrame = 10;

        public readonly MoveDef check, thrust, backhand, lunge, fork, bind, turn, tap, scoop, drop;

        static readonly HitPoint[] Rod = { HitPoint.Blade };
        static readonly HitPoint[] Butt = { HitPoint.Hilt };

        // His own copy of the katana's moves, so that their links can lead to the rod without changing them for his katanas.
        readonly KatanaMoves _k;
        readonly KageArts _arts;

        Fighter _caught;            // whose weapon the fork took
        int _caughtAt = -1;         // the fight's frame it did
        Fighter _passing;           // whom the Side Switch goes past

        /// <summary>His stance with the jitte: upright, the rod before his ribs and the open left hand ahead.</summary>
        static Pose Guard() => new Pose().Hip(0f, -0.07f, -2f).Chest(-4f).Head(3f).Feet(0.36f, -0.34f).HandN(0.42f, 1.34f, 40f).HandF(0.16f, 1.05f).Blade(26f);

        static Pose Body(float hx, float hy, float lean, float chest) => new Pose().Hip(hx, hy, lean).Chest(chest).Head(-(lean + chest) * 0.55f).Feet(0.36f, -0.34f);

        public HibariMoves(KatanaMoves family) : base(family)
        {
            _k = KatanaMoves.Build();
            if (family.arts != null) KageArts.Teach(_k);
            _arts = _k.arts;
            ShareBodyMoves(_k);
            counterSlash = null;        // a catch here is answered by the bind

            check = new MoveDef("hibari.check", "Wrist Check", 26)
                .Key(5, Body(0f, -0.06f, -1f, 2f).HandN(0.4f, 1.36f, 40f).HandF(0.2f, 1.34f).Blade(104f), Ease.OutQuad)
                .Key(9, Body(0.05f, -0.08f, -6f, -16f).HandN(0.22f, 1.16f, 30f).HandF(0.55f, 1.18f).Blade(4f), Ease.InQuad)
                .Key(12, Body(0.05f, -0.09f, -6f, -18f).HandN(0.2f, 1.14f, 30f).HandF(0.54f, 1.12f).Blade(-14f), Ease.Linear)
                .Key(26, Guard(), Ease.InOutQuad)
                .Hit(9, 11, Rod, 5, HitLevel.Mid, new Vector2(0.6f, 0f), stun: 18, hitstop: 4, shake: 0.06f, radius: 0.07f)
                .Vector(StrikeVector.Mid).Segment(Fork, 1f)
                .Fx(7, 12, FxKind.TrailBlade).Sword().Cancel(12);

            thrust = new MoveDef("hibari.thrust", "Rib Thrust", 28)
                .Key(4, Body(-0.02f, -0.09f, 0f, 2f).HandN(0.44f, 1.28f, 30f).HandF(-0.08f, 1.06f).Blade(4f), Ease.OutQuad)
                .Key(8, Body(0.06f, -0.1f, -8f, -18f).HandN(0.16f, 1.14f, 40f).HandF(0.42f, 1.01f).Blade(-3f), Ease.OutExpo)
                .Key(12, Body(0.06f, -0.1f, -8f, -18f).HandN(0.16f, 1.14f, 40f).HandF(0.42f, 1.01f).Blade(-3f))
                .Key(28, Guard(), Ease.InOutQuad)
                .Hit(8, 10, Rod, 7, HitLevel.Mid, new Vector2(1f, 0f), stun: 20, hitstop: 5, shake: 0.09f, radius: 0.07f)
                .Vector(StrikeVector.Thrust).Segment(Fork, 1f)
                .Fx(6, 11, FxKind.TrailBlade).Sword().Cancel(12);

            backhand = new MoveDef("hibari.backhand", "Backhand", 36)
                .Key(7, Body(0.02f, -0.1f, -4f, -8f).HandN(0.24f, 1.1f, 20f).HandF(0.2f, 1.2f).Blade(166f), Ease.InOutQuad)
                .Key(11, Body(0.06f, -0.04f, -5f, -14f).HandN(-0.24f, 0.98f, -60f).HandF(0.56f, 0.97f).Blade(4f), Ease.InQuad)
                .Key(15, Body(0.06f, -0.04f, -5f, -14f).HandN(-0.26f, 0.98f, -60f).HandF(0.55f, 1.03f).Blade(-3f), Ease.Linear)
                .Key(36, Guard(), Ease.InOutQuad)
                .Travel(9, 11, 0.16f).Travel(16, 25, -0.16f)
                .Hit(11, 14, Rod, 10, HitLevel.Mid, new Vector2(3.2f, 0.4f), stun: 26, hitstop: 7, shake: 0.2f, heavy: true, radius: 0.08f, postureMul: 1.25f)
                .Vector(StrikeVector.Mid).Segment(Fork, 1f)
                .Fx(8, 16, FxKind.TrailBlade).Fx(11, 11, FxKind.Dust).Sword().Cancel(19);

            // The back foot is brought up, the front one goes out from it, and the back one follows him in: he is 0.7 m nearer at the end of it.
            lunge = new MoveDef("hibari.lunge", "Long Step Thrust", 41)
                .Key(6, Body(0f, -0.1f, -2f, 0f).HandN(0.46f, 1.26f, 30f).HandF(-0.1f, 1.04f).Blade(6f).Feet(0.16f, -0.2f), Ease.InOutQuad)
                .Key(13, Body(0.08f, -0.17f, -8f, -18f).HandN(0.06f, 1.0f, 20f).HandF(0.56f, 0.93f).Blade(0f).Feet(0.46f, -0.52f), Ease.OutExpo)
                .Key(19, Body(0.08f, -0.17f, -8f, -18f).HandN(0.06f, 1.0f, 20f).HandF(0.56f, 0.93f).Blade(0f).Feet(0.46f, -0.52f))
                .Key(41, Guard(), Ease.InOutQuad)
                .Travel(1, 6, 0.25f).Travel(7, 13, 0.35f).Travel(21, 31, 0.1f)
                .Hit(13, 16, Rod, 9, HitLevel.Mid, new Vector2(2.2f, 0.2f), stun: 23, hitstop: 6, shake: 0.16f, heavy: true, radius: 0.08f, postureMul: 1.15f)
                .Vector(StrikeVector.Thrust).Segment(Fork, 1f)
                .Fx(9, 17, FxKind.TrailBlade).Fx(3, 3, FxKind.Dust).Fx(13, 13, FxKind.Dust).Sword().Cancel(18);

            var raised = Body(-0.02f, -0.03f, 2f, 6f).HandN(0.3f, 1.1f, 40f).HandF(0.32f, 1.62f).Blade(74f);
            fork = new MoveDef("hibari.catch", "Fork Catch", 36)
                .Key(4, raised.Clone(), Ease.OutExpo)
                .Key(24, raised.Clone(), Ease.Linear)
                .Key(36, Guard(), Ease.InOutQuad)
                .Fx(4, 4, FxKind.Glint).Sword();
            (fork.counterFrom, fork.counterTo, fork.counterFrontOnly) = (4, 22, true);
            fork.counterWhen = Catches;

            // What the fork has, it turns over and down, with the palm on the arm that holds it. No blow of its own: the opening is spent on the thrust.
            bind = new MoveDef("hibari.bind", "Fork Bind", 24)
                .Key(4, Body(0.02f, -0.08f, -3f, -8f).HandN(0.46f, 1.2f, 20f).HandF(0.4f, 1.24f).Blade(20f), Ease.OutQuad)
                .Key(9, Body(0.04f, -0.12f, -5f, -14f).HandN(0.48f, 1.16f, 10f).HandF(0.38f, 1.0f).Blade(-18f), Ease.InOutQuad)
                .Key(14, Body(0.04f, -0.12f, -5f, -14f).HandN(0.48f, 1.16f, 10f).HandF(0.38f, 1.0f).Blade(-18f))
                .Key(24, Guard(), Ease.InOutQuad)
                .Step(0, Hold)
                .Invuln(0, 6).Sword().Cancel(5);
            fork.counterAnswer = bind;

            turn = new MoveDef("hibari.turn", "Side Switch", 44)
                .Key(3, Body(0.02f, -0.12f, -6f, -10f).HandN(0.36f, 1.14f, 40f).HandF(0.24f, 1.24f).Blade(58f).Feet(0.2f, -0.24f), Ease.OutQuad)
                .Key(TurnFrame, Body(0f, -0.06f, 0f, 0f).HandN(0.2f, 1.2f, 60f).HandF(0.14f, 1.36f).Blade(90f).Feet(0.04f, -0.04f), Ease.InOutQuad)
                .Key(16, Body(-0.02f, -0.1f, 0f, 2f).HandN(0.44f, 1.26f, 30f).HandF(-0.08f, 1.08f).Blade(4f), Ease.InOutQuad)
                .Key(20, Body(0.06f, -0.08f, -8f, -18f).HandN(0.16f, 1.14f, 40f).HandF(0.42f, 1.06f).Blade(-2f), Ease.OutExpo)
                .Key(25, Body(0.06f, -0.08f, -8f, -18f).HandN(0.16f, 1.14f, 40f).HandF(0.42f, 1.06f).Blade(-2f))
                .Key(44, Guard(), Ease.InOutQuad)
                .Step(0, Spend)
                .Vault(2, TurnFrame, past: 0.62f, height: 0f, room: 0.6f, margin: 0.5f)
                .Step(2, f => _passing = f.opponent)
                .Step(TurnFrame, FacePassed)
                .Travel(TurnFrame + 1, TurnFrame + 2, -0.14f).Travel(TurnFrame + 3, TurnFrame + 5, -0.24f).Travel(TurnFrame + 6, TurnFrame + 8, -0.04f)
                .Hit(20, 23, Rod, 12, HitLevel.Mid, new Vector2(2.4f, 0.6f), stun: 28, hitstop: 8, shake: 0.24f, heavy: true, radius: 0.09f, postureMul: 1.4f)
                .Vector(StrikeVector.Thrust).Segment(Fork, 1f)
                .Invuln(1, 13).NoPush(1, 15)
                .Fx(2, 10, FxKind.AfterImage).Fx(2, 2, FxKind.Dust).Fx(11, 11, FxKind.Dust).Fx(18, 24, FxKind.TrailBlade).Sword().Cancel(27);

            tap = new MoveDef("hibari.tap", "Ankle Tap", 30)
                .Key(6, Body(-0.02f, -0.24f, -4f, -4f).HandN(0.4f, 1.1f, 40f).HandF(0.24f, 1.12f).Blade(100f), Ease.OutQuad)
                .Key(10, Body(0.04f, -0.32f, -10f, -22f).HandN(0.3f, 1f, 60f).HandF(0.48f, 0.57f).Blade(-34f), Ease.InQuad)
                .Key(13, Body(0.04f, -0.32f, -10f, -22f).HandN(0.3f, 1f, 60f).HandF(0.46f, 0.52f).Blade(-42f), Ease.Linear)
                .Key(30, Guard(), Ease.InOutQuad)
                .Hit(10, 12, Rod, 5, HitLevel.Low, new Vector2(0.5f, 0f), stun: 21, hitstop: 4, shake: 0.07f, otg: true, radius: 0.09f)
                .Vector(StrikeVector.Low).Segment(Fork, 1f)
                .Fx(8, 13, FxKind.TrailBlade).Fx(11, 11, FxKind.Dust).Sword().Cancel(13);

            scoop = new MoveDef("hibari.scoop", "Scoop Under the Guard", 41)
                .Key(7, Body(0f, -0.3f, -8f, -20f).HandN(0.4f, 0.92f, 40f).HandF(0.16f, 0.66f).Blade(-42f), Ease.InOutQuad)
                .Key(11, Body(0.06f, -0.12f, -6f, -10f).HandN(0.12f, 1f, 0f).HandF(0.52f, 1.1f).Blade(14f), Ease.InQuad)
                .Key(16, Body(0.04f, -0.02f, 2f, 6f).HandN(0f, 1f, 0f).HandF(0.44f, 1.68f).Blade(70f), Ease.OutQuad)
                .Key(20, Body(0.04f, -0.02f, 2f, 6f).HandN(0f, 1f, 0f).HandF(0.42f, 1.7f).Blade(72f))
                .Key(41, Guard(), Ease.InOutQuad)
                .Hit(11, 15, Rod, 9, HitLevel.Mid, new Vector2(0.8f, 6.4f), stun: 28, hitstop: 7, shake: 0.2f, launch: true, heavy: true, radius: 0.08f, postureMul: 1.2f)
                .Vector(StrikeVector.Upward).Segment(Fork, 1f)
                .Fx(8, 17, FxKind.TrailBlade).Sword().JumpCancel(17);

            drop = new MoveDef("hibari.drop", "Descending Butt Strike", 34)
                .Key(5, new Pose().Hip(0f, 0.02f, 4f).Chest(10f).Head(-6f).LegN(88f, -118f).LegF(70f, -110f).HandN(0.4f, 1.5f, 50f).HandF(-0.02f, 1.7f).Blade(168f), Ease.OutQuad)
                .Key(9, new Pose().Hip(0.04f, 0.02f, -8f).Chest(-24f).Head(12f).LegN(92f, -122f).LegF(74f, -112f).HandN(0.1f, 1.06f, 20f).HandF(0.56f, 1.16f).Blade(150f), Ease.InQuad)
                .Key(15, new Pose().Hip(0.04f, 0.02f, -10f).Chest(-28f).Head(14f).LegN(92f, -122f).LegF(74f, -112f).HandN(0.1f, 1.04f, 20f).HandF(0.56f, 0.94f).Blade(130f), Ease.Linear)
                .Key(34, new Pose().Hip(0f, 0f, -6f).Chest(-12f).Head(8f).LegN(70f, -96f).LegF(50f, -90f).HandN(0.36f, 1.2f, 30f).HandF(0.3f, 0.98f).Blade(60f), Ease.InOutQuad)
                .Hit(9, 15, Butt, 10, HitLevel.Overhead, new Vector2(1f, -2.4f), stun: 22, hitstop: 7, shake: 0.18f, heavy: true, radius: 0.13f)
                .Vector(StrikeVector.HighOverhead)
                .Fx(6, 15, FxKind.TrailFist).Sword().Air();

            check.chain[Btn.S] = thrust;
            thrust.chain[Btn.S] = backhand;
            tap.chain[Btn.S] = scoop;                   // Down + S, S: low, then up under the guard that came down for it
            bind.chain[Btn.S] = turn;
            LinkHands();

            // The Stepping Punch is an open palm here, and he steps where the drawing does: the front foot out, the back one after it. It glided on both.
            _k.lunge.motions.Clear();
            _k.lunge.Travel(1, 8, 0.17f).Travel(14, 23, 0.04f);
        }

        /// <summary>The links of his hands and feet that led into a katana's cut lead to the rod.</summary>
        void LinkHands()
        {
            foreach (var m in _k.All)
                if (m.chain.TryGetValue(Btn.S, out var cut) && System.Array.IndexOf(new[] { _k.iai, _k.crownWheel, _k.tameCut }, cut) >= 0) m.chain[Btn.S] = check;
            _k.cross.chain[Btn.S] = thrust;             // P, P, S
            _k.kick2.chain[Btn.S] = backhand;           // K, K, S
            check.chain[Btn.K] = _k.pushKick;           // S, K: off him
            thrust.chain[Btn.P] = _k.uppercut;          // S, S, P: up on the free hand
            if (_arts == null) return;
            _k.lunge.chain[Btn.S] = thrust;             // Forward + P, S
            _k.crouchPunch.chain[Btn.S] = tap;          // Down + P, S
            _arts.hookPunch.chain[Btn.S] = lunge;
            _arts.compassHeel.chain[Btn.S] = lunge;
            _arts.quadFist.chain[Btn.S] = backhand;
            _arts.turningKick.chain[Btn.S] = lunge;     // after the foe it sent away
            check.chain[Btn.K] = _arts.turningKick;     // S, K, as with a katana
        }

        // =====================================================================================
        //  THE CATCH AND THE SWITCH
        // =====================================================================================
        /// <summary>Metres above the attacker's floor from which a blade comes in high enough for the fork: the ribs.</summary>
        public const float ForkHeight = .95f;

        /// <summary>
        /// What the fork takes: a blow with a weapon in it that is High or Overhead, or a Mid one that comes in at the ribs or above. Two sword cuts in three are Mid, and Act III's guards
        /// have no other, so by its level alone the fork would hardly ever have caught one of theirs. Everything else gets through: a cut at the hip or the legs, a kick, a fist, a
        /// thing thrown. A grab never asks.
        /// </summary>
        public static bool High(in HitInfo info) => info.origin == HitOrigin.Melee && info.w is { sword: true } w &&
            (w.level is HitLevel.High or HitLevel.Overhead || (w.level == HitLevel.Mid && info.attacker != null && info.contact.y - info.attacker.Floor >= ForkHeight));

        bool Catches(HitInfo info)
        {
            if (!High(info)) return false;
            _caught = info.attacker;
            return true;
        }

        /// <summary>
        /// The bind begins: his weapon is in the fork, and the next thrust is the Side Switch. A foe whose string would go on, or who reels for less, is held for
        /// <see cref="HoldFrames"/>, long enough for a thrust pressed at once. One pressed later meets him as he is then.
        /// </summary>
        void Hold(Fighter self)
        {
            _caughtAt = Frame(self);
            if (_caught != null && _caught.state is not (FState.KO or FState.Launched or FState.Down or FState.Thrown) &&
                (_caught.state != FState.Hitstun || _caught.StunLeft < HoldFrames)) _caught.Stagger(HoldFrames);
        }

        /// <summary>The Side Switch begins: the catch is spent, and it goes past the foe whose weapon it was.</summary>
        void Spend(Fighter self)
        {
            _caughtAt = -1;
            if (_caught != null && _caught.state != FState.KO) self.opponent = _caught;
        }

        /// <summary>Past him, or back on his own side at a wall: he faces the foe he went round, whoever else has come nearer meanwhile.</summary>
        void FacePassed(Fighter self)
        {
            if (_passing == null) return;
            float to = _passing.Pos.x - self.Pos.x;
            if (Mathf.Abs(to) > 0.001f && Mathf.Sign(to) != self.facing) self.SetFacing(Mathf.Sign(to), true);
            self.opponent = _passing;
        }

        static int Frame(Fighter self) => self.ctx != null ? self.ctx.Clock.Frame : 0;

        /// <summary>The fork has just held this foe's weapon and he is still near: the next thrust is the Side Switch.</summary>
        public bool SwitchReady(Fighter self)
        {
            if (_caughtAt < 0 || self == null || _caught == null || self.opponent != _caught || _caught.state is FState.KO or FState.Launched or FState.Down) return false;
            int since = Frame(self) - _caughtAt;
            return since >= 0 && since <= SwitchFrames && (_caught.Pos.x - self.Pos.x) * self.facing > 0f && Mathf.Abs(_caught.Pos.x - self.Pos.x) <= SwitchReach;
        }

        // =====================================================================================
        //  THE BUTTONS
        // =====================================================================================
        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (b == Btn.X) return null;                                                    // the Crescent is a katana's
            if (b != Btn.S)
                return !air && b == Btn.P && fwd < 0 && dy >= 0 ? _k.cross : _k.Select(b, fwd, dy, air, self);      // Back + Punch: the butt at once, in place of Poised Fang
            if (air) return drop;
            if (dy < 0) return tap;
            if (self != null && self.move == bind && SwitchReady(self)) return turn;        // Back may still be held from the catch
            if (dy > 0 && fwd == 0) return scoop;
            if (fwd < 0) return fork;
            if (SwitchReady(self)) return turn;
            return fwd > 0 || (self != null && self.IsForwardDash) ? lunge : check;
        }

        public override MoveDef Ability(string abilityId) => null;
        public override MoveDef BareHanded(MoveDef m) => _k.BareHanded(m);

        public override IEnumerable<MoveDef> All
        {
            get
            {
                foreach (var m in new[]
                {
                    _k.jab, _k.cross, _k.uppercut, _k.crouchPunch, _k.lunge, _k.kick1, _k.kick2, _k.axeKick, _k.sweep, _k.pushKick, throwGrab, throwWhiff,
                    _k.airKick, _k.airPunch, roll, backflip, _k.groundPound, getUp, getUpFront,
                }) yield return m;
                if (_arts != null) foreach (var m in _arts.Bare) yield return m;
                foreach (var m in new[] { check, thrust, backhand, lunge, fork, bind, turn, tap, scoop, drop }) yield return m;
            }
        }
    }
}
