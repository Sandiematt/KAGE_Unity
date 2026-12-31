namespace Kage.CombatLab
{
    /// <summary>
    /// The close-range strings of road foes (CloseString.cs), cut from the blows they are made of: each blow from its windup to the
    /// drawings that lead over to the next one, the last one to the end of its recovery. Each needs about three drawings for every four frames of the string, and no exposure of two
    /// may stay longer than four frames (SubBossDrawingRateTests).
    /// </summary>
    public static partial class SpriteSplices
    {
        static partial void OfMiniBosses(Table t)
        {
            t.For("OrderGuard");
            t.Clip(OrderGuardMoves.Inside).Cut("guard.boot", 0, 6).Cut("guard.low", 2, 10).Strikes(4, 9).As("slash");

            t.For("OrderHalberdier");
            t.Clip(OrderHalberdierMoves.Inside).Cut("halberd.butt", 0, 7).Cut("halberd.butt", 2, 9).Strikes(4, 10).As("palm");

            t.For("OrderMirror");
            t.Clip(OrderMirrorMoves.Inside).Cut(OrderMirrorMoves.Bash, 0, 7).Cut(OrderMirrorMoves.Bash, 2, 10).Strikes(4, 10).As("palm");

            t.For("OrderMute");
            t.Clip(OrderMuteMoves.Inside).Cut("mute.cut", 0, 7).Cut("mute.low", 3, 11).Strikes(4, 10).As("slash");
            t.Clip(OrderMuteMoves.Vault).Cut("Jump", 0, 6);

            t.For("OrderDancer");
            t.Clip(OrderDancerMoves.Inside).Cut(OrderDancerMoves.Snap, 0, 10).Cut(OrderDancerMoves.Sweep, 1, 14).Strikes(5, 17).As("kick");

            t.For("OrderStalker");
            t.Clip(OrderStalkerMoves.Inside).Cut("stalker.claws", 0, 6).Cut("stalker.rake", 2, 10).Strikes(4, 10).As("slash");
            t.Clip(OrderStalkerMoves.Drop).Cut(OrderStalkerMoves.Leap, 0, 12).Strikes(7).As("slash");

            t.For("OrderBreaker");
            t.Clip(OrderBreakerMoves.Inside).Cut("breaker.kick", 0, 11).Cut("breaker.cut", 1, 13).Strikes(6, 17).As("slash");
            t.Clip("breaker.wrench").Cut("breaker.chop", 8, 9).Cut("breaker.chop", 11, 17);

            t.For("OrderIronclad");
            t.Clip(OrderIroncladMoves.BootAndHaul).Cut("cleaver.kick", 0, 5).Cut("cleaver.slam", 1, 14).Strikes(3, 12).As("slash");
            t.Clip(OrderIroncladMoves.HaftAndHammer).Cut("ironclad.ram", 0, 6).Cut("cleaver.kick", 1, 5).Cut("ironclad.sunder", 1, 14).Strikes(3, 9, 18).As("slash");

            t.For("OrderShieldbearer");
            t.Clip(OrderShieldbearerMoves.RimAndShin).Cut("shieldbearer.shove", 0, 7).Cut("shieldbearer.low", 1, 9).Strikes(4, 11).As("thrust");
            t.Clip(OrderShieldbearerMoves.TwiceTheBoard).Cut("shieldbearer.shove", 0, 7).Cut("shieldbearer.bash", 1, 8).Cut("shieldbearer.cut", 1, 10).Strikes(4, 12, 20).As("slash");

            t.For("OrderChainthrower");
            t.Clip(OrderChainthrowerMoves.ReapAndBoot).Cut("chainthrower.cut", 0, 6).Cut("chainthrower.shove", 1, 7).Strikes(3, 9);
            t.Clip(OrderChainthrowerMoves.UpAndOver).Cut("chainthrower.rise", 0, 5).Cut("chainthrower.chop", 1, 9).Strikes(3, 9);

            t.For("HollowShade");
            // the reap's own recovery is too short for how long he stands open, so he comes up as after the held cut
            t.Clip(HollowShadeMoves.ColdHands).Cut("jab", 0, 5).Cut("push", 1, 6).Cut("lowReap", 1, 5).Cut("tameCut", 9, 10).Strikes(2, 7, 13).As("slash", "drawn");
            t.Clip(HollowShadeMoves.BreathOnHim).Cut("push", 0, 5).Cut("tameCut", 1, 10).Strikes(2, 12).As("slash");

            t.For("HollowFlicker");
            t.Clip(HollowFlickerMoves.Stitches).Cut("flicker.stab", 0, 6).Cut("flicker.low", 1, 6).Cut("flicker.kick", 1, 7).Strikes(3, 9, 15).As("slash");
            t.Clip(HollowFlickerMoves.HeelAndTwo).Cut("flicker.kick", 0, 6).Cut("flicker.pair", 1, 4).Cut("flicker.stab", 6, 6).Cut("flicker.pair", 5, 10).Strikes(3, 9, 13).As("slash");

            t.For("HollowHusk");
            t.Clip(HollowHuskMoves.ThreeShovels).Cut("husk.cuff", 0, 5).Cut("husk.hook", 1, 7).Cut("husk.low", 1, 9).Strikes(3, 10, 17);
            t.Clip(HollowHuskMoves.BootAndGrave).Cut("husk.boot", 0, 7).Cut("husk.slam", 1, 12).Strikes(5, 14).As("palm");

            t.For("HollowMimic");
            t.Clip(HollowMimicMoves.RingAndAnkle).Cut("mimic.knuckle", 0, 5).Cut("mimic.ankle", 1, 9).Strikes(4, 9).As("slash");
            t.Clip(HollowMimicMoves.NoRoom).Cut("mimic.knuckle", 0, 5).Cut("mimic.room", 1, 5).Cut("mimic.moons", 1, 15).Strikes(4, 9, 17).As("slash");

            t.For("HollowWard");
            t.Clip(HollowWardMoves.Threshold).Cut("ward.crossbar", 0, 7).Cut("ward.sill", 1, 14).Strikes(4, 12).As("slash");
            t.Clip(HollowWardMoves.DoorJamb).Cut("ward.latch", 0, 6).Cut("ward.crossbar", 1, 7).Cut("ward.latch", 7, 17).Strikes(4, 10, 17);
        }
    }
}
