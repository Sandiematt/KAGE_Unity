using NUnit.Framework;

namespace Kage.Tests
{
    public class HollowHuskMoveTests
    {
        [Test] public void HollowHusk_FightsWithMovesOfItsOwn() => FoeMoveSetChecks.Check(HollowHusk.Id);
    }
}
