using NUnit.Framework;

namespace Kage.Tests
{
    public class OrderRunnerMoveTests
    {
        [Test] public void OrderRunner_FightsWithMovesOfHisOwn() => FoeMoveSetChecks.Check(OrderRunner.Id);
    }
}
