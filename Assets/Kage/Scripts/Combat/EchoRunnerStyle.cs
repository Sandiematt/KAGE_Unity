using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Order Runner on an Act II road: a deserter who fell in with the Hollows and learned their patience. It hangs off Kage's reach,
    /// darts through a spent blow or a retreat, slices low under a held guard and steps out of the cut he keeps throwing.
    /// </summary>
    public sealed class EchoRunnerStyle : ActTwoRoadStyle
    {
        public override bool ReactDuringFootwork => true;

        public EchoRunnerStyle()
        {
            Rule("a spent blow or a retreat: dart through", StyleResponse.Move(Btn.S, fwd: 1))
                .Within(0.7f, 2.8f).When(v => Spent(v.Kage, 10) || Withdrawing(v)).Chance(0.6f).Cooldown(55).EveryFrame();
            Rule("a held guard: the low slice", StyleResponse.Move(Btn.S, dy: -1))
                .Within(0f, 1.3f).KageGuarding().Chance(0.55f).Cooldown(60);
            Rule("in his reach and idle: hang back", StyleResponse.StepOut(12))
                .Within(0f, 1.0f).When(v => !v.Kage.IsAttacking).Chance(0.35f).Cooldown(60);
        }

        public override BlowRead ReadBlow(StyleView v, MoveDef blow)
        {
            if (blow.hits.Count == 0 || AIInputSource.ReadsProjectile(blow)) return BlowRead.Pass;
            return Habit(v, blow) && v.Chance(0.55f) ? BlowRead.Dodge : BlowRead.Pass;
        }
    }
}
