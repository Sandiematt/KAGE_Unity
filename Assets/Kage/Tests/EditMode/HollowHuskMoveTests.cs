using NUnit.Framework;

namespace Kage.Tests
{
    public class HollowHuskMoveTests
    {
        [Test] public void HollowHusk_FightsWithMovesOfItsOwn() => FoeMoveSetChecks.Check(HollowHusk.Id, allowed: new[]
        {
            (EchoHuskMoves.Clutch, FoeCheck.Used, "Act II's road style alone starts it (EchoHuskMoves, SAN-214)"),
            (EchoHuskMoves.Tremor, FoeCheck.Used, "Act II's road style alone starts it (EchoHuskMoves, SAN-214)"),
        });
    }
}
