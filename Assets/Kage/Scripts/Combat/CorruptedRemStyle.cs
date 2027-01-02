using System.Collections.Generic;
using UnityEngine;
using static Kage.RemAbilities;

namespace Kage
{
    /// <summary>
    /// How Corrupted Rem fights (docs/act4-sprite-moves/corrupted_rem.md, "How he chooses"). Every blow of his is an ability pressed by a rule here or by a string of his (<see cref="BossTuning"/>); the shared AI
    /// keeps his guard and his parry. He answers first what Kage has just done, and only then does what he likes:
    /// <list type="bullet">
    /// <item><b>I</b> As in the spar: near, in short strings, and a step back behind his blade after them. The claw comes to whoever waits.</item>
    /// <item><b>II</b> A little further off, where the scars are long. Something borrowed, and then something that was not there a moment ago.</item>
    /// <item><b>III</b> He hangs over the deck and is never far. The rests are the shortest, and the openings are after his long blows.</item>
    /// </list>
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
        static readonly float[] JumpRoll = { .56f, .64f, .74f }, PunishRoll = { .58f, .68f, .78f }, MashRoll = { .36f, .42f, .46f }, ParryRoll = { .50f, .54f, .38f };
        const float ParryPerRepeat = .10f;
        static readonly float[] ParryCap = { .76f, .78f, .66f };
        /// <summary>Frames after a blow of his before he wants the next one that no string brings: Kage's turn.</summary>
        static readonly int[] Rests = { 20, 17, 13 };
        /// <summary>Where he wants to stand, and from where he comes nearer.</summary>
        static readonly float[] Near = { 1.45f, 1.65f, 1.60f };
        const int GuardRead = 26;
        const float Unseen = 4f, Opens = 3.5f;

        // ---------------------------------------------------------------- what he has for what, by phase, the best first
        static readonly string[][] MeetsAJump =
        {
            new[] { ArmadaSweep, SwallowRush }, new[] { HollowEchoCut, MemoryShards, ThunderStep }, new[] { RiftRend, PhantomPredation },
        };
        static readonly string[][] Punishes =
        {
            new[] { SwallowRush, HollowSnare, HiltCheck, CrescentVault }, new[] { ThunderStep, VioletSkyfall, HollowEchoCut, HiltCheck }, new[] { ZeroPointFlurry, RiftRend, PhantomPredation },
        };
        /// <summary>For one button pressed over and over: a stance that catches it, or a blow it does not stop.</summary>
        static readonly string[][] ToAMasher =
        {
            new[] { BrothersCounter, HiltCheck, CrescentVault }, new[] { SakuraGlitch, BlinkCancel, HiltCheck }, new[] { PhantomPredation, CorruptionCrush, HiltCheck },
        };
        static readonly string[][] OpensAGuard =
        {
            new[] { SplitDiscipline, HollowSnare, ArmadaSweep }, new[] { MemoryRewind, VioletSkyfall, HollowEchoCut, BlinkCancel }, new[] { CorruptionCrush, ZeroPointFlurry },
        };
        static readonly string[][] OpensALowGuard =
        {
            new[] { CrescentVault, SplitDiscipline, HollowSnare }, new[] { MemoryRewind, VioletSkyfall }, new[] { PhantomPredation, CorruptionCrush },
        };
        /// <summary>What may be begun over a Kage who lies there: it is not out before he is on his feet, and he sees all of it.</summary>
        static readonly string[] WhileHeIsDown = { MemoryShards, CorruptedFrames };
        static readonly string[][] AfterHis = { new[] { HiltCheck, SwallowRush }, new[] { ThunderStep, HollowEchoCut }, new[] { ZeroPointFlurry, RiftRend } };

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
            foreach (string id in all) { string it = id; Read("presses: " + it, Play(it), v => Press(v) == it); }

            // ---- and between two of them he takes the ground he wants
            Rule("near enough", StyleResponse.String(StyleStep.Wait(3))).When(v => Update(v) && v.Distance <= Near[Tier(v)] && v.Self.state == FState.Run);
            Rule("he runs him down", StyleResponse.StepIn(30)).When(v => Update(v) && v.Distance > CorruptedRem.RunsInBeyond);
            Rule("a step in", StyleResponse.StepIn(5)).When(v => Update(v) && v.Distance > Near[Tier(v)]);
            Rule("behind his guard", StyleResponse.Guard(14)).When(v => Update(v) && v.Phase < Singularity).Within(0f, 1.7f).Chance(.35f).Cooldown(70);
            // a decision always ends in a rule of his
            Rule("at his distance", StyleResponse.String(StyleStep.Wait(3)));
        }

        // ---------------------------------------------------------------------------------------------- what he sees, once a frame
        int _frame = -1, _guardSince = -1, _swingFrame, _spent, _mashes;
        bool _inJump, _jumpRoll, _punish, _mash, _struck;
        MoveDef _swing;
        string _press, _last, _before;
        readonly List<(string id, float weight)> _open = new();

        static int Now(StyleView v) => v.Self.ctx != null ? v.Self.ctx.Clock.Frame : 0;
        /// <summary>The phase he is seen in: until its entry has begun he has the last one's moves.</summary>
        static int Tier(StyleView v) => Mathf.Clamp(v.Self.Phases?.Worn ?? 0, Half, Singularity);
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
            if (_struck) _spent = now;
            _struck = false;
            return true;
        }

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
            return slot > 0 && v.Self.AbilityReady(slot);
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
            for (int i = 0; i < ids.Length; i++) if (Ready(v, ids[i])) _open.Add((ids[i], (ids[i] == _last ? .15f : 1f) / (1f + .5f * i)));
            int k = Weighted(v);
            if (k < 0) return _best;
            (_before, _last) = (_last, _open[k].id);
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
            if (now - _spent < Rests[t] || v.Kage.state is FState.KO or FState.Thrown) return _press;
            bool down = Down(v), waits = Waits(v);
            _open.Clear();
            foreach (string id in v.Self.Phases.Boss.phases[t].abilities)
            {
                var a = AbilityCatalog.Get(id);
                if (a == null || a.pushAway || a.reactive || id == _last && id == _before || down && !Has(WhileHeIsDown, id) || !Ready(v, id)) continue;
                if (a.when != null && !a.when(v.Self, v.Kage) || Cut(v, a)) continue;
                float weight = a.weight * (v.Self.AbilitySeen(id) ? 1f : Unseen) * (id == _last ? .35f : 1f);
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
