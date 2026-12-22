using NUnit.Framework;

namespace Kage.Tests
{
    public class HollowFlickerMoveTests
    {
        [Test] public void HollowFlicker_FightsWithMovesOfItsOwn() => FoeMoveSetChecks.Check(HollowFlicker.Id);
    }
}
