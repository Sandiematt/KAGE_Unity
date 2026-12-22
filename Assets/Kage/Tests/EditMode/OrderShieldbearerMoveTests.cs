using NUnit.Framework;

namespace Kage.Tests
{
    public class OrderShieldbearerMoveTests
    {
        [Test] public void OrderShieldbearer_FightsWithMovesOfHisOwn() => FoeMoveSetChecks.Check(OrderShieldbearer.Id);
    }
}
