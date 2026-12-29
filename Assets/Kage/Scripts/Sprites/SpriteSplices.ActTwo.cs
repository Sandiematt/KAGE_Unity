namespace Kage.CombatLab
{
    /// <summary>
    /// The drawings of what Act II's four sub-bosses do chest to chest since 2026-12-29 (Boss/Abilities: TsugumiInside, SayoInside, UtsushiInside, KasaneInside). Each string is
    /// cut from the clips its blows come from, in the same order, so what strikes is what is drawn. A cut goes from the end of one blow into the windup of the next, where the
    /// hands and feet are nearest to each other. Each has as many exposures as its frames ask for (SubBossDrawingRateTests), and every clip begins and ends in the stance of its phase.
    /// </summary>
    public static partial class SpriteSplices
    {
        static partial void OfActTwo(Table t)
        {
            t.For("Tsugumi");
            t.Clip("tsugumi.knockTwice").Cut("tsugumi.coldCall", 0, 9).Cut("tsugumi.doorstep", 1, 16).Cut("tsugumi.returned", 14, 16).Strikes(7, 17);
            t.Clip("tsugumi.signedFor").Cut("tsugumi.coldCall", 0, 1).Cut("tsugumi.coldCall", 9, 23).Cut("tsugumi.slit", 3, 15).Strikes(7, 15, 21);
            t.Clip("tsugumi.doorShut").Cut("tsugumi.coldCall", 0, 11).Cut("tsugumi.returned", 4, 16).Strikes(7, 15);
            t.Clip("tsugumi.postageDue").Cut("tsugumi.talon", 0, 14).Cut("tsugumi.express", 20, 25).Cut("tsugumi.flyingKnee", 3, 18).Strikes(8, 17, 26);
            t.Clip("tsugumi.smallPrint").Cut("tsugumi.express", 0, 3).Cut("tsugumi.express", 19, 25).Cut("tsugumi.talon", 12, 22).Cut("tsugumi.wingbeat", 7, 16).Strikes(7, 14, 26);
            t.Clip("tsugumi.homeAddress").Cut("tsugumi.flyingKnee", 0, 14).Cut("tsugumi.express", 26, 39).Strikes(8, 19);

            t.For("Sayo");
            t.Clip("sayo.sheathedLesson").Cut("sayo.hiltCheck", 0, 12).Cut("sayo.pocketCuts", 2, 22).Strikes(7, 17, 24);
            t.Clip("sayo.wristTrap").Cut("sayo.scabbardThrow", 0, 13).Cut("sayo.firstDraw", 6, 30).Cut("sayoSlowHand", 23, 23).Strikes(11, 24);
            t.Clip("sayo.lowCourtesy").Cut("sayo.pocketCuts", 0, 8).Cut("sayo.mistSweep", 1, 21).Strikes(6, 19);
            t.Clip("sayo.underAndOver").Cut("sayo.hookAndFall", 0, 10).Cut("sayo.bothHands", 9, 31).Strikes(7, 16, 23);
            t.Clip("sayo.turnedWrist").Cut("sayo.wholeFang", 0, 1).Cut("sayo.wholeFang", 19, 24).Cut("sayo.hookAndFall", 1, 9).Cut("sayo.scabbardCheck", 12, 17).Strikes(5, 14);
            t.Clip("sayo.longKnock").Cut("sayo.bothHands", 0, 8).Cut("sayo.scabbardCheck", 3, 17).Strikes(7, 13);

            t.For("Utsushi");
            t.Clip("utsushi.shadowBoxing").Cut("utsushi.emptyPalm", 0, 7).Cut("utsushi.faceToFace", 7, 15).Cut("utsushi.mirrorHeel", 1, 15).Strikes(5, 13, 22);
            t.Clip("utsushi.lowMirror").Cut("utsushi.mirrorWheel", 0, 12).Cut("utsushi.faceToFace", 16, 28).Strikes(6, 16);
            t.Clip("utsushi.heldReflection").Cut("utsushi.faceToFace", 0, 10).Cut("utsushi.emptyPalm", 0, 12).Cut("utsushi.mirrorThrust", 14, 16).Strikes(6, 16);
            t.Clip("utsushi.takenHand").Cut("utsushi.borrowedCut", 0, 3).Cut("utsushi.mirrorCut", 1, 11).Cut("utsushi.emptyPalm", 1, 12).Cut("utsushi.mirrorThrust", 14, 16).Strikes(9, 19);
            t.Clip("utsushi.takenHand.leg").Cut("utsushi.borrowedCut", 0, 3).Cut("utsushi.mirrorHeel", 2, 11).Cut("utsushi.faceToFace", 9, 15).Cut("utsushi.faceToFace", 21, 28).Strikes(8, 17);
            t.Clip("utsushi.takenHand.low").Cut("utsushi.borrowedCut", 0, 3).Cut("utsushi.mirrorWheel", 0, 12).Cut("utsushi.faceToFace", 16, 28).Strikes(10, 20);
            t.Clip("utsushi.takenHand.fall").Cut("utsushi.borrowedCut", 0, 3).Cut("utsushi.faceToFace", 17, 24).Cut("utsushi.mirrorCut", 2, 15).Strikes(6, 16);
            t.Clip("utsushi.wrongWay").Cut("utsushi.insideOut", 0, 1).Cut("utsushi.insideOut", 9, 14).Cut("utsushi.insideOut", 2, 9).Cut("utsushi.insideOut", 13, 28).Strikes(5, 12, 22);
            t.Clip("utsushi.cutShort").Cut("utsushi.hemCut", 0, 8).Cut("utsushi.insideOut", 0, 8).Cut("utsushi.emptyHeel", 1, 16).Strikes(6, 15, 23);
            t.Clip("utsushi.twoFaces").Cut("utsushi.insideOut", 0, 1).Cut("utsushi.insideOut", 13, 23).Cut("utsushi.insideOut", 9, 14).Cut("utsushi.insideOut", 23, 28).Strikes(8, 16);

            t.For("Kasane");
            t.Clip("kasane.woundFist").Cut("kasane.countersign", 0, 6).Cut("kasane.dottedLine", 1, 6).Cut("kasane.countersign", 6, 16).Strikes(5, 11, 17);
            t.Clip("kasane.overdue").Cut("kasane.dottedLine", 0, 6).Cut("kasane.finalNotice", 0, 12).Strikes(5, 13);
            t.Clip("kasane.stampedTwice").Cut("kasane.countersign", 0, 3).Cut("kasane.countersign", 6, 14).Cut("kasane.dottedLine", 7, 15).Strikes(8, 16);
            t.Clip("kasane.hauledIn").Cut("kasane.execution", 0, 7).Cut("kasane.collateral", 7, 16).Strikes(6, 11);
            t.Clip("kasane.trippedUp").Cut("kasane.garnish", 0, 9).Cut("kasane.deadWeight", 6, 17).Strikes(6, 14);
            t.Clip("kasane.compoundInterest").Cut("kasane.deadWeight", 0, 7).Cut("kasane.collateral", 7, 13).Cut("kasane.foreclosure", 3, 12).Strikes(5, 11, 18);
        }
    }
}
