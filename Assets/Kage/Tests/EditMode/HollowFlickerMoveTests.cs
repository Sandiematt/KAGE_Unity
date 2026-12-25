using NUnit.Framework;

namespace Kage.Tests
{
    public class HollowFlickerMoveTests
    {
        [Test] public void HollowFlicker_FightsWithMovesOfItsOwn() => FoeMoveSetChecks.Check(HollowFlicker.Id,
            allowed: (EchoFlickerMoves.ThroughMove, FoeCheck.Travel | FoeCheck.Used,
                "Act II's road style alone starts it (EchoFlickerMoves, SAN-214), and it goes through Kage to his far side, so the ground it covers is his distance and not its drawing's"));
    }
}
