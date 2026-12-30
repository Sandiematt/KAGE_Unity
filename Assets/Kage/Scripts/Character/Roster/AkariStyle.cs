using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// How Akari thinks (docs/act2-sprite-moves/akari.md, "How she strings and thinks"; ADR-0012). Every move she makes is an ability pressed by a rule here or by a chain of hers
    /// (<see cref="BossTuning"/>); the shared AI only keeps her guard and her parry. She never stands and waits: nearly every rule is asked on every frame she is free, and what holds her back is
    /// the four rules of a fair fight (<see cref="AkariFight.Fair"/>), not a clock.
    /// <list type="bullet">
    /// <item><b>I, pressure.</b> She stays at 1.0 to 2.2 m and runs in from beyond 2.4.</item>
    /// <item><b>II, keep out.</b> She wants him between 2.6 and 5.2 m. From 2.1 to 6.5 m rings come without a pause, and whoever comes nearer is answered on her first free frame.</item>
    /// <item><b>III, all over him.</b> As in I, faster, while the rings strike by themselves.</item>
    /// <item><b>In all three</b> a held guard is opened by height or by red, a jump is met, a miss is punished, and what he has not seen yet comes first.</item>
    /// </list>
    /// </summary>
    public sealed class AkariStyle : FoeStyle
    {
        public override bool UsesDelayedReads => true;
        /// <summary>A walk or a wait of hers gives way to a blow the moment one is fair.</summary>
        public override bool ReactDuringFootwork => true;
        /// <summary>Against a player she has read she begins nothing he would cut into.</summary>
        public override bool PicksItsMoment => true;
        // every blow of hers is an ability: no button of a family, no link of its strings
        public override bool SharedFollowUps => false;
        public override bool SharedPunish => false;

        // ---------------------------------------------------------------- where she fights
        /// <summary>The first phase and the third: from here she runs, and nearer than this she needs no step.</summary>
        const float RunsFrom = Akari.RunsInBeyond, CloseEnough = 1.35f;
        /// <summary>The second: inside this he is answered, nearer than that she gives ground, and further than the last she comes nearer when she has nothing for him from there.</summary>
        public const float TooNear = 2.1f, WantsFrom = 2.6f, Middle = 3.8f;

        // ---------------------------------------------------------------- how sure she is of herself, by phase: one roll for each thing he does
        static readonly float[] JumpRoll = { 0.65f, 0.75f, 0.85f }, PunishRoll = { 0.7f, 0.8f, 0.9f }, SwingRoll = { 0.40f, 0.85f, 0.45f };
        /// <summary>Against a blow she sees: a parry, more for each time he has just thrown the same one, and a step back in the phase that wants the room.</summary>
        static readonly float[] ParryRoll = { 0.34f, 0.30f, 0.40f }, StepRoll = { 0.06f, 0.30f, 0.12f };
        const float ParryPerRepeat = 0.12f, ParryCap = 0.70f;
        /// <summary>A guard held for half a second is one that waits, and is opened.</summary>
        const int GuardRead = 30;
        /// <summary>What he has not seen in this phase weighs this much more, and against a guard that waits what opens it.</summary>
        const float Unseen = 6f, Opens = 4f;

        // ---------------------------------------------------------------- what she has
        static readonly string[][] Presses =
        {
            AkariFight.DuelistIds.Where(id => id != AkariFight.IronBridgeId && id != AkariFight.WeaveSnapId).ToArray(),
            new[]
            {
                AkariFight.GoldWhipId, AkariFight.ReturningOrbitId, AkariFight.CrimsonWaveId, AkariFight.PurpleSnareId, AkariFight.ChainOfFiveId, AkariFight.RingLockId, AkariFight.RingSawId,
            },
            new[]
            {
                AkariFight.HannyasPrisonId, AkariFight.RingNodeBlitzId, AkariFight.OrbitCycloneId, AkariFight.DemonUpperId, AkariFight.IndependentCrossId, AkariFight.FallingStarId,
                AkariFight.HeartOfTenId, AkariFight.ReturningOrbitId, AkariFight.CrimsonWaveId, AkariFight.FlyingKneeId, AkariFight.AnkleSweepId,
            },
        };
        /// <summary>The four answers to a Kage who has come inside.</summary>
        static readonly string[] Answers = { AkariFight.SakuraReversalId, AkariFight.RingRepulseId, AkariFight.BackflipVolleyId, AkariFight.SkyStepVaultId };
        /// <summary>What meets a jump, and what punishes a miss, by phase, the best first.</summary>
        static readonly string[][] MeetsAJump =
        {
            new[] { AkariFight.ElbowSkyId }, new[] { AkariFight.GoldWhipId, AkariFight.BackflipVolleyId, AkariFight.ReturningOrbitId }, new[] { AkariFight.DemonUpperId, AkariFight.OrbitCycloneId },
        };
        static readonly string[][] Punishes =
        {
            new[] { AkariFight.TrappingHandsId, AkariFight.QuadFlurryId, AkariFight.IronSnapId, AkariFight.FlyingKneeId }, new[] { AkariFight.GoldWhipId, AkariFight.ChainOfFiveId },
            new[] { AkariFight.IndependentCrossId, AkariFight.FlyingKneeId, AkariFight.RingNodeBlitzId, AkariFight.OrbitCycloneId },
        };
        /// <summary>What she does into a blow of his that has begun: she catches it on her rings, or is under it.</summary>
        static readonly string[][] IntoHisSwing = { new[] { AkariFight.IronBridgeId, AkariFight.WeaveSnapId }, new[] { AkariFight.SakuraReversalId }, new[] { AkariFight.SakuraReversalId } };
        /// <summary>What opens a standing guard, and a low one. Red opens both.</summary>
        static readonly string[] UnderAGuard = { AkariFight.AnkleSweepId, AkariFight.RingSawId, AkariFight.ChainOfFiveId }, OverALowGuard = { AkariFight.AxeHeelId, AkariFight.ChainOfFiveId },
            Red = { AkariFight.CrimsonPalmId, AkariFight.CrimsonWaveId, AkariFight.RingRepulseId, AkariFight.DemonUpperId, AkariFight.FallingStarId, AkariFight.HeartOfTenId };
        /// <summary>What may greet him as he gets up: none of these is out before he is on his feet.</summary>
        static readonly string[] WhileHeIsDown = { AkariFight.PurpleSnareId, AkariFight.HeartOfTenId };

        /// <summary>Everything she may play: the moves of her fight, and the step back, the roll and the two get-ups that every fighter has.</summary>
        public static string[] Moves
        {
            get
            {
                AkariFight.Register();
                return AkariFight.AllMoveIds.Concat(new[] { "backflip", "roll", "getUp", "getUpFront" }).ToArray();
            }
        }

        static StyleResponse Play(string id) => StyleResponse.Ability(id);

        /// <summary>A rule asked on every frame she is free. What it does has weighed the risk for itself.</summary>
        StyleRule Read(string name, StyleResponse response, System.Func<StyleView, bool> when) => Rule(name, response).When(v => Update(v) && when(v)).EveryFrame().AtOwnRisk();

        public AkariStyle()
        {
            var all = AkariFight.AllAbilityIds.ToArray();
            // ---- what he does comes first
            foreach (string id in all) { string it = id; Read("a jump: " + it, Play(it), v => Jumps(v) && Best(v, MeetsAJump) == it); }
            foreach (string id in all) { string it = id; Read("he missed: " + it, Play(it), v => Missed(v) && Best(v, Punishes) == it); }
            foreach (string id in all) { string it = id; Read("he swings: " + it, Play(it), v => Swings(v) && Best(v, IntoHisSwing) == it); }


            // ---- II. Whoever comes inside is answered at once
            foreach (string id in Answers) { string it = id; Read("too near: " + it, Play(it), v => v.Phase == 1 && v.Distance < TooNear && !Down(v) && Answer(v) == it); }
            Read("too near, and nothing left: out", StyleResponse.DashOut(), v => v.Phase == 1 && v.Distance < TooNear && !Down(v) && Answer(v) == "").OwnCornered(false).Cooldown(40);

            // ---- what she does herself
            foreach (string id in all) { string it = id; Read("presses: " + it, Play(it), v => Press(v) == it); }

            // ---- and between two of them she takes the ground she wants
            Read("near enough", StyleResponse.String(StyleStep.Wait(3)), v => v.Phase != 1 && v.Distance <= CloseEnough && v.Self.state == FState.Run);
            Rule("she runs him down", StyleResponse.StepIn(40)).When(v => Update(v) && v.Phase != 1 && v.Distance > RunsFrom);
            Rule("a step in", StyleResponse.StepIn(5)).When(v => Update(v) && v.Phase != 1 && v.Distance > CloseEnough);
            Rule("out of his reach", StyleResponse.StepOut(8)).When(v => Update(v) && v.Phase == 1 && v.Distance < WantsFrom).OwnCornered(false);
            // to where all of her rings reach him, the whip and the chain too
            Rule("not so far", StyleResponse.StepIn(8)).When(v => Update(v) && v.Phase == 1 && v.Distance > Middle);
            // a decision always ends in a rule of hers
            Rule("at her distance", StyleResponse.String(StyleStep.Wait(3)));
        }

        // ---------------------------------------------------------------------------------------------- what she sees, once a frame
        int _frame = -1, _guardSince = -1, _swingFrame, _swingAt = -1;
        bool _inJump, _jumpRoll, _punish, _answers, _dashed;
        MoveDef _swing;
        string _press, _answer, _lastAnswer, _answerBefore;
        readonly List<(string id, float weight)> _open = new();

        static int Now(StyleView v) => v.Self.ctx != null ? v.Self.ctx.Clock.Frame : 0;
        static int Tier(StyleView v) => Mathf.Clamp(v.Phase, 0, 2);
        static bool Down(StyleView v) => v.Kage.IsDown || v.Kage.state == FState.Launched;
        static bool Up(StyleView v) => !v.Kage.IsDown && v.Kage.state is not (FState.Launched or FState.Thrown or FState.Hitstun);

        /// <summary>Always true, so that it can lead a rule's test.</summary>
        bool Update(StyleView v)
        {
            int now = Now(v), t = Tier(v);
            if (now == _frame) return true;
            _frame = now;
            (_press, _answer) = (null, null);
            if (!v.KageGuarding) _guardSince = -1;
            else if (_guardSince < 0) _guardSince = now;
            if (v.KageAirborne && !_inJump) _jumpRoll = v.Chance(JumpRoll[t]);
            _inJump = v.KageAirborne;

            // a blow of his that has just begun, or a dash at her: one roll for whether she has read it, and one for whether its end is hers
            var k = v.Kage;
            bool blow = k.IsAttacking && k.move.hits.Count > 0, dash = k.state == FState.Dash && (v.Self.Pos.x - k.Pos.x) * k.LogicVelocity.x > 0f;
            if (blow && (k.move != _swing || k.moveFrame < _swingFrame)) (_punish, _answers, _swingAt) = (v.Chance(PunishRoll[t]), v.Chance(SwingRoll[t]), now);
            else if (dash && !_dashed) (_answers, _swingAt) = (v.Chance(SwingRoll[t]), now);
            (_swing, _swingFrame, _dashed) = (blow ? k.move : null, blow ? k.moveFrame : 0, dash);
            return true;
        }

        /// <summary>He is in a jump she means to meet.</summary>
        bool Jumps(StyleView v) => _jumpRoll && v.KageAirborne && Up(v);

        /// <summary>His blow is past its last live frame, it touched nothing of hers, and there is time to strike into the rest of it.</summary>
        bool Missed(StyleView v)
        {
            var k = v.Kage;
            return _punish && k.IsAttacking && k.move.hits.Count > 0 && !k.MoveConnected && k.moveFrame > Fighter.LastActiveFrame(k.move) && k.TicksUntil(k.move.total) >= 10;
        }

        /// <summary>He swings at her, or dashes in, and she has read it in time: her rings are up six frames after she begins, so a quick jab is too quick for her.</summary>
        bool Swings(StyleView v)
        {
            var k = v.Kage;
            if (!_answers || Now(v) - _swingAt > 12 || !k.Grounded || v.Distance > 2.3f) return false;
            if (!k.IsAttacking || k.move.hits.Count == 0) return _dashed && v.Phase >= 1;
            return k.TicksUntil(k.move.hits[0].from) >= 6;
        }

        /// <summary>His guard has been up for a while: it waits for her.</summary>
        bool Waits(StyleView v) => _guardSince >= 0 && Now(v) - _guardSince >= GuardRead;

        // ---------------------------------------------------------------------------------------------- what she may do from here
        static bool Ready(StyleView v, string id)
        {
            var a = AkariFight.Ability(id);
            return a != null && v.Distance >= a.range.x && v.Distance <= a.range.y && v.Self.AbilityReady(AIInputSource.SlotOf(v.Self, id));      // and fair (AkariFight.Fair)
        }

        /// <summary>He would cut into it.</summary>
        static bool Cut(StyleView v, string id) => v.Self.input is AIInputSource ai && ai.WouldBeCut(v.Self, v.Kage, v.Distance, AkariFight.Ability(id).move);

        static string Best(StyleView v, string[][] byPhase)
        {
            foreach (string id in byPhase[Tier(v)]) if (Ready(v, id)) return id;
            return "";
        }

        /// <summary>
        /// The answer to a Kage inside 2.1 m, one roll a frame, never the same three times running: the reversal above all when he swings or dashes, the flip only with room behind her, and
        /// over him when there is a wall.
        /// </summary>
        string Answer(StyleView v)
        {
            if (_answer != null) return _answer;
            _answer = "";
            _open.Clear();
            var her = v.Self;
            float behind = her.Pos.x < v.Kage.Pos.x ? her.Pos.x - her.StageLeft : her.StageRight - her.Pos.x;
            bool comes = v.Kage.state == FState.Dash || v.Kage.IsAttacking && v.Kage.move.hits.Count > 0 && v.Kage.moveFrame < v.Kage.move.hits[0].from;
            foreach (string id in Answers)
            {
                if (id == _lastAnswer && id == _answerBefore || !Ready(v, id)) continue;
                float weight = id switch
                {
                    AkariFight.SakuraReversalId => comes ? 4f : 0.5f,
                    AkariFight.RingRepulseId => 1.4f,
                    AkariFight.BackflipVolleyId => behind >= 2.4f ? 1.4f : 0f,
                    _ => behind < 1.6f ? 4f : 0.5f,
                };
                if (weight > 0f) _open.Add((id, weight));
            }
            int k = Weighted(v);
            if (k < 0) return _answer;
            (_answerBefore, _lastAnswer) = (_lastAnswer, _open[k].id);
            return _answer = _open[k].id;
        }

        /// <summary>
        /// What she presses him with now, or nothing: everything of this phase that is ready, fair, in reach and not a gift to him, by weight. What he has not seen comes first, and against a guard
        /// that waits what opens it.
        /// </summary>
        string Press(StyleView v)
        {
            if (_press != null) return _press;
            _press = "";
            bool down = Down(v), waits = Waits(v);
            if (v.Phase == 1 && v.Distance < TooNear && !down) return _press;             // there she answers
            _open.Clear();
            foreach (string id in Presses[Tier(v)])
            {
                if (down && System.Array.IndexOf(WhileHeIsDown, id) < 0 || !Ready(v, id) || Cut(v, id)) continue;
                float weight = AkariFight.Ability(id).weight * (v.Self.AbilitySeen(id) ? 1f : Unseen);
                if (v.KageGuarding && System.Array.IndexOf(v.Kage.LowGuard ? OverALowGuard : UnderAGuard, id) < 0 && AkariFight.StoppedBy(v.Kage.LowGuard, id)) weight *= 0.2f;
                if (waits && (System.Array.IndexOf(v.Kage.LowGuard ? OverALowGuard : UnderAGuard, id) >= 0 || System.Array.IndexOf(Red, id) >= 0)) weight *= Opens;
                _open.Add((id, weight));
            }
            int k = Weighted(v);
            return _press = k >= 0 ? _open[k].id : "";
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

        // ---------------------------------------------------------------------------------------------- his blows
        /// <summary>A blow within her sight: a parry, or a step back where she wants the room. What she lets pass is the shared profile's, which guards.</summary>
        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            Update(v);
            int t = Tier(v);
            if (v.Distance <= 2f && !v.OwnCornered && v.Chance(StepRoll[t])) return BlowRead.Dodge;
            return v.Chance(Mathf.Min(ParryCap, ParryRoll[t] + ParryPerRepeat * v.Reader.Repeats(blow.id, 4))) ? BlowRead.Parry : BlowRead.Pass;
        }

        /// <summary>What follows her parry, by phase, the best first and the last whatever its cooldown. In the first one a string that throws him: after a lone quick hand he was free again before she was.</summary>
        static readonly string[][] AfterHers =
        {
            new[] { AkariFight.TrappingHandsId, AkariFight.QuadFlurryId, AkariFight.IronSnapId }, new[] { AkariFight.GoldWhipId }, new[] { AkariFight.IndependentCrossId },
        };
        public override StyleResponse AfterParry(StyleView v) => Play(Best(v, AfterHers) is { Length: > 0 } id ? id : AfterHers[Tier(v)][^1]);
    }
}
