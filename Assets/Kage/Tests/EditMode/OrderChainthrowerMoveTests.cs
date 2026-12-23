using NUnit.Framework;

namespace Kage.Tests
{
    public class OrderChainthrowerMoveTests
    {
        [Test] public void OrderChainthrower_FightsWithMovesOfHisOwn() => FoeMoveSetChecks.Check(OrderChainthrower.Id);
    }
}
