using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Hollow Husk on an Act II road (docs/act2-sprite-moves/hollow_husk.md): a wall that walks. A light blow doesn't stop it, so it doesn't trouble to
    /// answer one. What it does is take away the places to stand: a held guard is taken hold of (<see cref="EchoHuskMoves.Clutch"/>), a retreat or a long
    /// jump comes down on breaking ground (<see cref="EchoHuskMoves.Tremor"/>), a blow into the air brings both its fists. It goes on from what its last
    /// blow did (<see cref="EchoHuskBout"/>), holds one swing in three back a beat, and gives the road to the others after its own.
    /// </summary>
    public sealed class EchoHuskStyle : ActTwoRoadStyle
    {
        /// <summary>Metres from which its fists reach Kage, from where it stands.</summary>
        const float Fists = 1.35f;
        /// <summary>Frames a long blow of Kage's has left when the haymaker (live from its 30th) still finds him in it, and a shorter one the cuff (its 16th).</summary>
        const int LongOpening = 27, Opening = 14;
        /// <summary>Its health when it stops holding anything back.</summary>
        const float LastOfIt = 0.35f;

        /// <summary>It turns out of its own walking for what Kage does, but not out of the stand after its clutch.</summary>
        public override bool ReactDuringFootwork => !StandsOpen();

        EchoHuskBout _bout;
        /// <summary>What its last blows did. The first question of the fight makes it, and with it the effects of this act's Husk.</summary>
        EchoHuskBout Bout(StyleView v) => _bout ??= EchoHuskBout.On(v.Self);

        /// <summary>
        /// Its arms still hang after the Clutch. A miss counts from the frame it should have taken hold: 20 frames of recovery, then the 14 it stands there.
        /// </summary>
        bool StandsOpen() => _bout != null && _bout.Threw(EchoHuskMoves.Clutch, 36);

        /// <summary>
        /// The blow a plan began with has just ended: time for its second. A rule of its own, for a string gives up on a step after
        /// <see cref="AIInputSource.StyleStepMaxWait"/> frames, and on Easy the wind-ups are long enough to pass that.
        /// </summary>
        bool Began(StyleView v, string plan, string blow) => Bout(v).Threw(blow, 2) && AIInputSource.Of(v.Self)?.LastStyleRule == plan;

        readonly Dictionary<string, int> _asked = new();
        /// <summary>True the first time it is asked about each blow of Kage's: one roll a blow, however long the opening lasts.</summary>
        bool Once(StyleView v, string plan)
        {
            int blow = v.Reader.AttacksSeen;
            if (_asked.TryGetValue(plan, out int last) && last == blow) return false;
            _asked[plan] = blow;
            return true;
        }

        public EchoHuskStyle()
        {
            const string swipe = "husk.swipe", hook = "husk.hook", boot = "husk.boot", scoop = "husk.low";
            const string wall = "his back to the wall: the hook", under = "under him";

            // ---- on any free frame: what he just did ----
            Rule("the swing went by him: the other fist behind it", StyleResponse.Move(Btn.K)).EveryFrame()
                .When(v => Bout(v).Missed(swipe, 2) && v.Distance <= Fists && !v.Kage.InAttackMove).Chance(0.35f).Cooldown(200);
            Rule("its health failing: the slam on the end of the hook", StyleResponse.Ability(HollowHusk.SlamId)).EveryFrame()
                .Within(0f, 1.45f).When(v => Failing(v.Self) && Bout(v).Threw(hook, 2) && OnHisFeet(v)).Chance(0.35f).Cooldown(240);
            Rule("his back to the wall: the ground under him", StyleResponse.Move(Btn.S, dy: -1)).EveryFrame()
                .Within(0f, 1.5f).When(v => Began(v, wall, hook));
            Rule("then over him", StyleResponse.Ability(HollowHusk.SlamId)).EveryFrame()
                .Within(0f, 1.5f).When(v => Began(v, under, scoop));
            Rule("a long blow spent: the haymaker", StyleResponse.Move(Btn.S)).EveryFrame()
                .Within(0f, Fists).When(v => Spent(v.Kage, LongOpening) && Once(v, "haymaker")).Chance(0.8f).Cooldown(60);
            Rule("a spent blow: the cuff and the hook on top of it", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.K))).EveryFrame()
                .Within(0f, 1.3f).When(v => Spent(v.Kage, Opening) && Once(v, "cuff")).Chance(0.7f).Cooldown(50);
            Rule("a blow spent out of reach: its whole weight", StyleResponse.Move(Btn.S, fwd: 1)).EveryFrame()
                .Within(1.3f, 2.3f).When(v => Spent(v.Kage, 20) && Once(v, "weight")).Chance(0.6f).Cooldown(90);
            Rule("his jump, close: the uppercut", StyleResponse.Move(Btn.S, dy: 1)).EveryFrame()
                .Within(0f, 1.3f).KageAirborne().When(v => Jumping(v) && v.Kage.LogicVelocity.y > -4f).Chance(0.6f).Cooldown(75);
            Rule("his landing: the quake", StyleResponse.Move(Btn.S, dy: -1)).EveryFrame()
                .Within(0f, Fists).KageAirborne().When(v => v.Kage.state == FState.Air && v.Kage.LogicVelocity.y < 0f).Chance(0.6f).Cooldown(110);
            Rule("his jump from afar: he comes down on breaking ground", StyleResponse.Ability(EchoHuskMoves.TremorId)).EveryFrame()
                .Within(1.35f, 3.2f).KageAirborne().When(Jumping).Chance(0.5f).Cooldown(240);
            Rule("his light blows: the hook straight through them", StyleResponse.Move(Btn.K)).EveryFrame()
                .Within(0f, 1.25f).When(v => WalksThrough(v) && Once(v, "through")).Chance(0.35f).Cooldown(110);

            // ---- where it decides: his guard ----
            Rule("its health failing: both fists", StyleResponse.String(StyleStep.Press(Btn.P), StyleStep.Press(Btn.K)))
                .Within(0f, 1.3f).When(v => Failing(v.Self) && OnHisFeet(v)).Chance(0.5f).Cooldown(200);
            Rule("a guard about to break: the slam", StyleResponse.Ability(HollowHusk.SlamId))
                .Within(0f, 1.4f).KageGuarding().KagePostureAtLeast(0.6f).Chance(0.7f).Cooldown(120);
            // it stands with its arms hanging afterwards, caught or not
            Rule("a held guard: the clutch", StyleResponse.String(StyleStep.Ability(EchoHuskMoves.ClutchId), StyleStep.Wait(14)))
                .Within(0f, 1.45f).When(Throwable).Chance(0.6f).Cooldown(150);
            Rule("a guard held low: the slam over it", StyleResponse.Ability(HollowHusk.SlamId))
                .Within(0f, 1.4f).KageGuarding().When(v => v.Kage.LowGuard).Chance(0.6f).Cooldown(150);
            Rule("a held guard: the boot, and its weight behind it", StyleResponse.String(StyleStep.Press(Btn.K, fwd: 1), StyleStep.Press(Btn.S, fwd: 1)))
                .Within(0f, 1.2f).KageGuarding().Chance(0.55f).Cooldown(140);
            Rule("a guard held high: the scoop under it", StyleResponse.Move(Btn.S, dy: -1))
                .Within(0f, 1.3f).KageGuarding().When(v => !v.Kage.LowGuard).Chance(0.5f).Cooldown(90);
            Rule("the boot was stopped: the scoop after it", StyleResponse.Move(Btn.S, dy: -1))
                .Within(0f, 1.3f).When(v => Bout(v).Stopped(boot, 20)).Chance(0.6f).Cooldown(120);

            // ---- the others' turn ----
            Rule("its own blow thrown: it gives the road to the next", StyleResponse.StepOut(22))
                .Within(0f, 1.9f).When(v => Bout(v).SinceBlow < 45 && PartnerNear(v)).Chance(0.65f).Cooldown(130);

            // ---- his feet ----
            Rule("a retreat: the tremor after him", StyleResponse.Ability(EchoHuskMoves.TremorId))
                .Within(1.4f, 3.3f).When(Withdrawing).Chance(0.65f).Cooldown(160);
            Rule("a retreat still in reach: its whole weight", StyleResponse.Move(Btn.S, fwd: 1))
                .Within(1.1f, 2.3f).When(Withdrawing).Chance(0.6f).Cooldown(90);
            Rule(wall, StyleResponse.Move(Btn.K))
                .Within(0f, Fists).KageCornered().When(Free).Chance(0.55f).Cooldown(170);
            Rule("his posture failing: walk him down", StyleResponse.String(StyleStep.Walk(1, 10), StyleStep.Press(Btn.S)))
                .Within(0.9f, 1.8f).KagePostureAtLeast(0.6f).When(OnHisFeet).Chance(0.5f).Cooldown(90);

            // ---- its own pace: one swing in three waits a beat longer than he expects ----
            Rule("fists up, a breath, then the heave", StyleResponse.String(StyleStep.Guard(16), StyleStep.Press(Btn.S)))
                .Within(0f, 1.3f).When(v => Free(v) && Bout(v).Blows % 3 == 2).Chance(0.5f).Cooldown(170);
            Rule(under, StyleResponse.Move(Btn.S, dy: -1))
                .Within(0f, 1.3f).When(Free).Chance(0.22f).Cooldown(260);
            Rule("a step, a breath, the swing", StyleResponse.String(StyleStep.Walk(1, 10), StyleStep.Wait(9), StyleStep.Press(Btn.S)))
                .Within(1.2f, 1.75f).When(Free).Chance(0.4f).Cooldown(130);
            Rule("from far off: at a run, and its whole weight", StyleResponse.String(StyleStep.Walk(1, 30), StyleStep.Press(Btn.S, fwd: 1)))
                .Within(2.5f, 4.4f).When(Free).Chance(0.45f).Cooldown(170);

            // ---- and it never just stands there ----
            Rule("it comes on", StyleResponse.StepIn(40)).Within(2.6f, 99f).Chance(0.9f);
            Rule("it walks him down", StyleResponse.StepIn(18)).Within(1.7f, 2.6f).When(OnHisFeet).Chance(0.8f);
            Rule("a heavy step in", StyleResponse.StepIn(9)).Within(1.2f, 1.7f).When(OnHisFeet).Chance(0.4f);
            Rule("a heavy step back", StyleResponse.StepOut(9)).Within(0f, 0.85f).When(OnHisFeet).Chance(0.3f).Cooldown(70);
        }

        /// <summary>
        /// A blow that would move it is met with the guard, one it has seen before most of all. The light ones it takes on its bandages, unless they are all
        /// he throws and its own posture would go.
        /// </summary>
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            var window = v.Reader.CurrentWindow;
            if (!Guardable(blow, window)) return BlowRead.Pass;
            if (Moves(blow, window)) return v.Chance(Habit(v, blow, 4) ? 0.85f : 0.4f) ? BlowRead.Guard : BlowRead.Pass;
            return v.Mash >= ActTwoReader.Mashing && v.OwnPosture < 0.6f && v.Chance(0.55f) ? BlowRead.Guard : BlowRead.Pass;
        }

        /// <summary>A blow its bandages don't take (<see cref="CharacterFlags.Armour"/> stops the light ones alone).</summary>
        static bool Moves(MoveDef blow, HitWindow window) => window != null ? window.heavy : blow.hits.Exists(h => h.heavy);

        /// <summary>Kage has begun one more light blow at it, and has thrown a few. Not while it stands open after its clutch: that is his turn.</summary>
        bool WalksThrough(StyleView v) => !StandsOpen() && v.Mash >= 4 && v.Kage.InAttackMove && v.Kage.move.hits.Count > 0 && !Moves(v.Kage.move, null);

        static bool OnHisFeet(StyleView v) => v.Kage.Grounded && !v.Kage.IsDown;

        static bool Failing(Fighter husk) => husk.maxHealth > 0f && husk.health / husk.maxHealth < LastOfIt;

        /// <summary>He stands, and it has the road to itself, or half the time when it hasn't: with others beside it, it presses less.</summary>
        static bool Free(StyleView v) => OnHisFeet(v) && (!PartnerNear(v) || v.Chance(0.5f));

        /// <summary>Another of the wave stands within a few steps of Kage and could strike.</summary>
        static bool PartnerNear(StyleView v)
        {
            if (v.Self.ctx == null) return false;
            foreach (var f in v.Self.ctx.Fighters)
                if (f != null && f != v.Self && f.team == v.Self.team && f.isActiveAndEnabled && !f.Busy && Mathf.Abs(f.Pos.x - v.Kage.Pos.x) < 3.6f) return true;
            return false;
        }
    }

    /// <summary>
    /// What an Act II Husk's last blow did, for its plans, and the clock of its effects. The style makes it from the fighter it is asked about, and styles are
    /// handed out by chapter (<see cref="FoeStyles.For(string,string)"/>), so a Husk of Act I never has one: that is the whole switch.
    /// It reads the fighter in the fight's late tick (<see cref="ILateTick"/>) and changes nothing. The cues are drawn by Vfx.EchoHusk.cs.
    /// </summary>
    public sealed class EchoHuskBout : ILateTick
    {
        public const string SwingCue = "VFX_Kage_EchoHuskSwing", GatherCue = "VFX_Kage_EchoHuskGather", PressCue = "VFX_Kage_EchoHuskPress",
            QuakeCue = "VFX_Kage_EchoHuskQuake", ScrapeCue = "VFX_Kage_EchoHuskScrape", HitCue = "VFX_Kage_EchoHuskHit", BlockCue = "VFX_Kage_EchoHuskBlock";

        /// <summary>
        /// The effects on the moves it shares with Act I, each on a frame of the move's own clock. Its own two moves carry theirs with them
        /// (<see cref="EchoHuskMoves"/>), but for the arc of the Tremor's fists. A cue that follows the fist starts a little before the swing does.
        /// </summary>
        static readonly (string move, int frame, string cue)[] Cues =
        {
            ("husk.swipe", 5, GatherCue), ("husk.swipe", 25, SwingCue),
            ("husk.hook", 20, SwingCue),
            ("husk.cuff", 12, SwingCue),
            ("husk.uppercut", 11, SwingCue),
            ("husk.low", 18, SwingCue), ("husk.low", 23, ScrapeCue),
            ("husk.boot", 15, PressCue),
            ("husk.barge", 21, PressCue),
            ("husk.slam", 6, GatherCue), ("husk.slam", 24, SwingCue), ("husk.slam", 28, QuakeCue),
            (EchoHuskMoves.Tremor, 20, SwingCue),
            (HollowHuskMoves.ThreeShovels, 13, SwingCue), (HollowHuskMoves.ThreeShovels, 37, SwingCue), (HollowHuskMoves.ThreeShovels, 65, SwingCue), (HollowHuskMoves.ThreeShovels, 70, ScrapeCue),
            (HollowHuskMoves.BootAndGrave, 15, PressCue), (HollowHuskMoves.BootAndGrave, 30, GatherCue), (HollowHuskMoves.BootAndGrave, 48, SwingCue), (HollowHuskMoves.BootAndGrave, 52, QuakeCue),
        };

        readonly Fighter _f;
        MoveDef _move, _last;
        int _frame, _endedAt = int.MinValue / 2;
        bool _touched, _hit;

        EchoHuskBout(Fighter f) => _f = f;

        /// <summary>The one of <paramref name="f"/>, made on first asking. A new style of the same fighter goes on with it.</summary>
        public static EchoHuskBout On(Fighter f)
        {
            if (f == null || f.ctx == null) return new EchoHuskBout(f);
            foreach (var t in f.ctx.LateTicks) if (t is EchoHuskBout b && b._f == f) return b;
            var made = new EchoHuskBout(f);
            f.ctx.LateTicks.Add(made);
            f.ctx.Events.Published += made.Landed;
            return made;
        }

        int Now => _f != null && _f.ctx != null ? _f.ctx.Clock.Frame : 0;

        /// <summary>Blows it has thrown in this fight.</summary>
        public int Blows { get; private set; }
        /// <summary>Frames since its last blow ended; a great many before the first.</summary>
        public int SinceBlow => Now - _endedAt;

        /// <summary>Its last blow was <paramref name="move"/> and ended no more than <paramref name="within"/> frames ago.</summary>
        public bool Threw(string move, int within) => _last != null && _last.id == move && SinceBlow <= within;
        /// <summary>Its last blow was <paramref name="move"/>, ended no more than <paramref name="within"/> frames ago and touched nobody.</summary>
        public bool Missed(string move, int within) => Threw(move, within) && !_touched;
        /// <summary>The same, stopped by a guard.</summary>
        public bool Stopped(string move, int within) => Threw(move, within) && _touched && !_hit;

        public void LateTick()
        {
            if (_f == null) return;
            var m = _f.state == FState.Attack ? _f.move : null;
            if (_move != null && (m != _move || _f.moveFrame < _frame))
            {
                if (_move.hits.Count > 0 || _move.isThrow) { _last = _move; _endedAt = Now; }
                _move = null;
            }
            if (m == null) return;
            if (_move == null)
            {
                _move = m;
                _frame = -1;
                _touched = _hit = false;
                if (m.hits.Count > 0 || m.isThrow) Blows++;
            }
            _touched |= _f.MoveConnected;
            _hit |= _f.moveHit;
            foreach (var (move, frame, cue) in Cues)
                if (frame > _frame && frame <= _f.moveFrame && move == m.id)
                    EffectCues.Play(cue, _f.Pos, new CueArgs { owner = _f, dir = new Vector2(_f.facing, 0f), scale = 1f });
            _frame = _f.moveFrame;
        }

        /// <summary>A listener of the fight's events: a blow of its own that was felt. The shocks of the Tremor have their own look, and so has the drop of the Clutch.</summary>
        void Landed(CombatEvent e)
        {
            if (_f == null || e.Source != _f || e.Target == null || e.Type is not (CombatEventType.Hit or CombatEventType.Blocked)) return;
            var m = _f.move;
            if (m == null || m.id != e.MoveId || e.Window < 0 || e.Window >= m.hits.Count) return;
            var w = m.hits[e.Window];
            Vector2 way = w.strikeVector switch
            {
                StrikeVector.Upward => new Vector2(0.35f * _f.facing, 1f), StrikeVector.HighOverhead => new Vector2(0.5f * _f.facing, -1f), _ => new Vector2(_f.facing, 0f),
            };
            EffectCues.Play(e.Type == CombatEventType.Hit ? HitCue : BlockCue, e.Contact, new CueArgs { owner = _f, dir = way.normalized, scale = w.heavy ? 1f : 0.65f });
        }
    }
}
