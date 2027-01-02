using System.Collections.Generic;
using UnityEngine;
using static Kage.RemAbilities;

namespace Kage
{
    /// <summary>
    /// How Corrupted Rem fights (docs/act4-sprite-moves/corrupted_rem.md, "How he chooses"). Every blow of his is an ability pressed by a rule here or by a string of his (<see cref="BossTuning"/>); the shared AI
    /// keeps his guard and his parry. He answers first what Kage has just done, and only then does what he likes:
    /// <list type="bullet">
    /// <item><b>I</b> An animal at arm's length: short strings on top of one another, and then, for half a second and more, nothing. He walks. Out of that walk he comes from further off than anybody reaches.</item>
    /// <item><b>II</b> He calls something out of the deck, and is somewhere else by the time it is there: round him, behind him, out of one of them.</item>
    /// <item><b>III</b> One boss's trap shut by another's: the cage, and the threads across it. He never stops, but the openings after his long ones are the longest.</item>
    /// </list>
    /// He begins nothing whose blows would come down together with something else of his (<see cref="RemMind.Fair"/>).
    /// </summary>
    public sealed class CorruptedRemStyle : FoeStyle
    {
        public override bool UsesDelayedReads => true;
        public override bool ReactDuringFootwork => true;
        public override bool PicksItsMoment => true;
        public override bool MindsItsReach => true;
        // every blow of his is an ability: no button of a family, no link of its strings
        public override bool SharedFollowUps => false;
        public override bool SharedPunish => false;

        // ---------------------------------------------------------------- by phase: how sure he is of what he sees, one roll for each thing Kage does
        static readonly float[] JumpRoll = { .56f, .64f, .74f }, PunishRoll = { .62f, .70f, .80f }, MashRoll = { .42f, .48f, .52f }, ParryRoll = { .48f, .50f, .38f };
        const float ParryPerRepeat = .10f;
        static readonly float[] ParryCap = { .74f, .76f, .66f };
        /// <summary>Frames after a blow of his before he wants the next one that no string brings: Kage's turn.</summary>
        static readonly int[] Rests = { 18, 16, 13 };
        /// <summary>Where he wants to stand, and from where he comes nearer.</summary>
        static readonly float[] Near = { 1.25f, 1.55f, 1.60f };
        const int GuardRead = 24;
        const float Unseen = 4f, Opens = 3.5f;

        // ---------------------------------------------------------------- the stalk: how often after a string, how long, and for how long after it he is ready to spring
        static readonly float[] StalkRoll = { .46f, .36f, .28f };
        static readonly int[] StalkFrom = { 28, 26, 25 }, StalkTo = { 45, 42, 36 }, StalkEvery = { 300, 360, 420 };
        const int Springs = 26;
        const float StalkNear = 1.5f, StalkFar = 5.5f;
        /// <summary>His pace while he stalks, of what he walks at otherwise: he is in no hurry.</summary>
        const float StalkPace = .60f;
        /// <summary>What he goes for him with out of it.</summary>
        static readonly string[][] OutOfAStalk =
        {
            new[] { PhantomStep, FlyingKnee, Takedown, FlipCrush, ClawRend }, new[] { GoblinBlink, ShadowLeap, PhantomStep, FlyingKnee, MutantPunch }, new[] { HollowMirage, VoidBlinkFlurry, VoidNodeBlitz, AbyssalGuillotine },
        };

        // ---------------------------------------------------------------- what he has for what, by phase, the best first
        static readonly string[][] MeetsAJump =
        {
            new[] { FlipCrush, MmaChain, QuadFlurry }, new[] { WispVolley, ShadowLeap, MmaChain, TwinImpale }, new[] { EclipseVerdict, VoidNodeBlitz, TwinImpale },
        };
        static readonly string[][] Punishes =
        {
            new[] { ClawRend, FlyingKnee, KneeExecution, SpiderSweep }, new[] { MutantPunch, ClawRend, GoblinBlink, FlyingKnee }, new[] { VoidBlinkFlurry, TwinImpale, ShadowTitanClaw, ClawRend },
        };
        /// <summary>For one button pressed over and over: out from under it, and back before it has ended.</summary>
        static readonly string[][] ToAMasher =
        {
            new[] { BackflipUpper, PhantomStep, Headbutt }, new[] { PhantomStep, BackflipUpper, VoidRoar }, new[] { HollowMirage, HollowUpper, VoidRoar },
        };
        static readonly string[][] OpensAGuard =
        {
            new[] { ChokeSlam, SpiderSweep, FlipCrush, ElbowRush, Takedown }, new[] { AriseAmbush, ChokeSlam, MutantPunch, WispMaw, SpiderSweep }, new[] { VoidThreads, AbyssalGuillotine, ShatteredAbyss, VoidSpearCage },
        };
        static readonly string[][] OpensALowGuard =
        {
            new[] { ChokeSlam, FlipCrush, KneeExecution }, new[] { ChokeSlam, ShadowLeap, AriseAmbush }, new[] { AbyssalGuillotine, VoidThreads, VoidBlinkFlurry },
        };
        /// <summary>What may be begun over a Kage who lies there: it is not out before he is on his feet, and he sees all of it.</summary>
        static readonly string[] WhileHeIsDown = { AriseWave, AriseStampede, WispVolley, VoidRain, EclipsePrison, VoidSpearCage };
        static readonly string[][] AfterHis = { new[] { Headbutt, KneeExecution, ClawRend }, new[] { ClawRend, TwinImpale, MutantPunch }, new[] { TwinImpale, ClawRend } };

        static StyleResponse Play(string id) => StyleResponse.Ability(id);

        /// <summary>Asked on every frame he is free. What it does has weighed the risk for itself.</summary>
        StyleRule Read(string name, StyleResponse response, System.Func<StyleView, bool> when) => Rule(name, response).When(v => Update(v) && when(v)).EveryFrame().AtOwnRisk();

        public CorruptedRemStyle()
        {
            var all = new List<string>(AllIds);
            // ---- what Kage does comes first
            foreach (string id in all) { string it = id; Read("a jump: " + it, Play(it), v => Jumps(v) && Best(v, MeetsAJump) == it); }
            foreach (string id in all) { string it = id; Read("he missed: " + it, Play(it), v => Missed(v) && Best(v, Punishes) == it); }
            foreach (string id in all) { string it = id; Read("one button: " + it, Play(it), v => _mash && Kages(v) && Best(v, ToAMasher) == it); }

            // ---- what he does himself
            foreach (string id in all) { string it = id; Read("springs: " + it, Play(it), v => _springs && Kages(v) && Best(v, OutOfAStalk) == it); }
            foreach (string id in all) { string it = id; Read("presses: " + it, Play(it), v => Press(v) == it); }

            // ---- and between two of them he takes the ground he wants
            Rule("he stalks him", StyleResponse.StepIn(9)).When(v => Update(v) && Stalks(v));
            Rule("near enough", StyleResponse.String(StyleStep.Wait(3))).When(v => Update(v) && v.Distance <= Near[Tier(v)] && v.Self.state == FState.Run);
            Rule("he runs him down", StyleResponse.StepIn(30)).When(v => Update(v) && v.Distance > CorruptedRem.RunsInBeyond);
            Rule("a step in", StyleResponse.StepIn(5)).When(v => Update(v) && v.Distance > Near[Tier(v)]);
            Rule("behind his guard", StyleResponse.Guard(12)).When(v => Update(v) && v.Phase < Eclipse).Within(0f, 1.6f).Chance(.28f).Cooldown(80);
            // a decision always ends in a rule of his
            Rule("at his distance", StyleResponse.String(StyleStep.Wait(3)));
        }

        // ---------------------------------------------------------------------------------------------- what he sees, once a frame
        int _frame = -1, _guardSince = -1, _swingFrame, _spent, _mashes, _stalkTo = -999, _stalkAgain;
        bool _inJump, _jumpRoll, _punish, _mash, _struck, _stalkAsked, _springs;
        MoveDef _swing;
        string _press, _last, _before;
        readonly List<(string id, float weight)> _open = new();

        static int Now(StyleView v) => v.Self.ctx != null ? v.Self.ctx.Clock.Frame : 0;
        /// <summary>The phase he is seen in: until its entry has begun he has the last one's moves.</summary>
        static int Tier(StyleView v) => Mathf.Clamp(v.Self.Phases?.Worn ?? 0, Predator, Eclipse);
        static bool Down(StyleView v) => v.Kage.IsDown || v.Kage.state == FState.Launched;
        static bool Kages(StyleView v) => !v.Kage.IsDown && v.Kage.state is not (FState.Launched or FState.Thrown or FState.Hitstun or FState.KO);

        /// <summary>Always true, so that it can lead a rule's test.</summary>
        bool Update(StyleView v)
        {
            int now = Now(v), t = Tier(v);
            if (now == _frame) return true;
            _frame = now;
            _press = null;
            if (!v.KageGuarding) _guardSince = -1;
            else if (_guardSince < 0) _guardSince = now;
            if (v.KageAirborne && !_inJump) _jumpRoll = v.Chance(JumpRoll[t]);
            _inJump = v.KageAirborne;

            var k = v.Kage;
            bool blow = k.IsAttacking && k.move.hits.Count > 0;
            if (blow && (k.move != _swing || k.moveFrame < _swingFrame)) _punish = v.Chance(PunishRoll[t]);
            (_swing, _swingFrame) = (blow ? k.move : null, blow ? k.moveFrame : 0);

            // the third blow of a flurry, and each one after it, is one roll for whether he has had enough of it
            int mash = v.Mash;
            _mash = mash >= 3 && (mash > _mashes ? v.Chance(MashRoll[t]) : _mash) && now - _spent > 4;
            _mashes = mash;

            // he is free and was not: a blow of his is over
            if (_struck) (_spent, _stalkAsked) = (now, false);
            _struck = false;
            Stalking(v, now, t);
            return true;
        }

        // ---------------------------------------------------------------------------------------------- the quiet before it
        /// <summary>
        /// After a string he may stop, and only walk: no blow of his own accord until it is over. Whatever Kage does meanwhile he answers as ever. When it ends he springs: for some frames he wants nothing but what
        /// comes from far off.
        /// </summary>
        void Stalking(StyleView v, int now, int t)
        {
            _springs = now >= _stalkTo && now < _stalkTo + Springs;
            v.Self.GroundMul = v.Self.Character.groundSpeedMul * (now < _stalkTo ? StalkPace : 1f);
            if (now < _stalkTo) return;
            if (_stalkAsked || now < _stalkAgain || now - _spent < 6 || !Kages(v) || v.Distance < StalkNear || v.Distance > StalkFar) return;
            _stalkAsked = true;
            if (!v.Chance(StalkRoll[t])) return;
            int frames = StalkFrom[t];
            while (frames < StalkTo[t] && v.Chance(.9f)) frames++;
            (_stalkTo, _stalkAgain, _springs) = (now + frames, now + StalkEvery[t], false);
            v.Self.GroundMul = v.Self.Character.groundSpeedMul * StalkPace;
            Shows(v.Self, RemCues.Stalks, v.Self.Pos, frames / 60f, follow: v.Self.transform);
        }
        bool Stalks(StyleView v) => Now(v) < _stalkTo && v.Distance > Near[Tier(v)] * .8f;

        bool Jumps(StyleView v) => _jumpRoll && v.KageAirborne && Kages(v);

        /// <summary>Kage's blow is past its last live frame, it touched nothing of his, and there is time to strike into the rest of it.</summary>
        bool Missed(StyleView v)
        {
            var k = v.Kage;
            return _punish && k.IsAttacking && k.move.hits.Count > 0 && !k.MoveConnected && k.moveFrame > Fighter.LastActiveFrame(k.move) + 2 && k.TicksUntil(k.move.total) >= 10;
        }

        bool Waits(StyleView v) => _guardSince >= 0 && Now(v) - _guardSince >= GuardRead;

        // ---------------------------------------------------------------------------------------------- what he may do from here
        static bool Ready(StyleView v, string id)
        {
            var a = AbilityCatalog.Get(id);
            if (a == null || v.Distance < a.range.x || v.Distance > a.range.y) return false;
            int slot = AIInputSource.SlotOf(v.Self, id);
            return slot > 0 && v.Self.AbilityReady(slot) && RemMind.Of(v.Self)?.Fair(a.move) != false;
        }

        /// <summary>Kage would cut into it.</summary>
        static bool Cut(StyleView v, AbilityDef a) => v.Self.input is AIInputSource ai && ai.WouldBeCut(v.Self, v.Kage, v.Distance, a.move);

        /// <summary>One of those he has for this, settled once a frame for all the rules that ask: any that is ready, the earlier in the list the likelier, and not the one he has just done if there is another.</summary>
        string Best(StyleView v, string[][] byPhase)
        {
            if (_bestFor == byPhase && _bestAt == _frame) return _best;
            (_bestFor, _bestAt, _best) = (byPhase, _frame, "");
            _open.Clear();
            var ids = byPhase[Tier(v)];
            for (int i = 0; i < ids.Length; i++)
            {
                var a = AbilityCatalog.Get(ids[i]);
                // an escape or a shove has its own test for the shared AI; here it is the answer that was asked for
                if (!Ready(v, ids[i]) || a.when != null && !a.reactive && !a.when(v.Self, v.Kage)) continue;
                _open.Add((ids[i], (ids[i] == _last ? .15f : 1f) * (v.Self.AbilitySeen(ids[i]) ? 1f : 2f) / (1f + .5f * i)));
            }
            int k = Weighted(v);
            if (k < 0) return _best;
            (_before, _last) = (_last, _open[k].id);
            if (byPhase == OutOfAStalk)
            {
                _springs = false;
                _stalkTo = -999;
                Shows(v.Self, RemCues.Ambush, v.Self.Pos, .3f, follow: v.Self.transform);
            }
            return _best = Taken(_open[k].id);
        }
        string[][] _bestFor;
        int _bestAt = -1;
        string _best = "";

        string Taken(string id) { _struck = true; return id; }

        static bool Has(string[] ids, string id) => System.Array.IndexOf(ids, id) >= 0;

        /// <summary>What he presses Kage with now, or nothing: everything of this phase that is ready, in reach and no gift to him, by weight. What has not been seen comes first, never the same thing three times.</summary>
        string Press(StyleView v)
        {
            if (_press != null) return _press;
            _press = "";
            int t = Tier(v), now = Now(v);
            if (now < _stalkTo || now - _spent < Rests[t] || v.Kage.state is FState.KO or FState.Thrown) return _press;
            bool down = Down(v), waits = Waits(v);
            _open.Clear();
            foreach (string id in v.Self.Phases.Boss.phases[t].abilities)
            {
                var a = AbilityCatalog.Get(id);
                if (a == null || a.pushAway || a.reactive || id == _last && id == _before || down && !Has(WhileHeIsDown, id) || !Ready(v, id)) continue;
                if (a.when != null && !a.when(v.Self, v.Kage) || Cut(v, a)) continue;
                float weight = a.weight * (v.Self.AbilitySeen(id) ? 1f : Unseen) * (id == _last ? .30f : 1f);
                if (waits) weight *= Has((v.Kage.LowGuard ? OpensALowGuard : OpensAGuard)[t], id) ? Opens : .5f;
                _open.Add((id, weight));
            }
            int k = Weighted(v);
            if (k < 0) return _press;
            (_before, _last) = (_last, _open[k].id);
            return _press = Taken(_open[k].id);
        }

        int Weighted(StyleView v)
        {
            float left = 0f;
            foreach (var o in _open) left += o.weight;
            for (int i = 0; i < _open.Count; i++)
            {
                if (i == _open.Count - 1 || v.Chance(_open[i].weight / left)) return i;
                left -= _open[i].weight;
            }
            return -1;
        }

        // ---------------------------------------------------------------------------------------------- Kage's blows
        /// <summary>
        /// A parry, more for each time Kage has just thrown the same one: this is for the blows that are slow enough to be seen. The quick ones he expects (<see cref="BossTuning.deflects"/>, AIInputSource.Deflect.cs).
        /// What he lets pass is the shared profile's, which guards.
        /// </summary>
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (blow.isThrow || blow.hits.Count == 0) return BlowRead.Pass;
            return v.Chance(Mathf.Min(ParryCap[Tier(v)], ParryRoll[Tier(v)] + ParryPerRepeat * v.Reader.Repeats(blow.id, 4))) ? BlowRead.Parry : BlowRead.Pass;
        }

        /// <summary>A blow he has turned aside is entered after a beat, so that the answer can be guarded.</summary>
        public override StyleResponse AfterParry(StyleView v)
        {
            foreach (string id in AfterHis[Tier(v)]) if (Ready(v, id)) return StyleResponse.String(StyleStep.Wait(13), StyleStep.Ability(id));
            return null;
        }
    }
}
