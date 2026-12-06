using static Kage.OpponentKit;
using static Kage.SubBossDrawing;

namespace Kage
{
    /// <summary>Utsushi, the Borrowed Face. A convex theatre mask looks out at the audience
    /// while its owner stands in profile. The sleeves repeat the two halves of the mask.</summary>
    public sealed class UtsushiPartSet : IPartSet
    {
        public string Id => Utsushi.Id;

        public RigDef Build(CharacterDef c)
        {
            var silk = Paint("161222", "302337", "554052");
            var lacquer = Paint("240F1E", "532639", "8C4656");
            var brass = Paint("725043", "C0976F", "F2D9AD");
            var pearl = Paint("8D7576", "E3CCC0", "FFF1D8");
            var ink = Ink("241620");
            var rose = Ink("E65082");
            var a = new SubBossDrawing("UTSUSHI", 0.96f, Ink("CB97AD"), rose, silk, lacquer);
            a.FlowingFigure();

            a.Drape("TheatreTrain", B.Chest, Slot.Pelvis - 1, 904, 254, SoftPresets.Cape,
                Path(874, 237).QuadTo(935, 204, 955, 276).QuadTo(970, 441, 1044, 551)
                    .QuadTo(1010, 606, 921, 638).QuadTo(958, 560, 916, 496)
                    .QuadTo(867, 388, 874, 237).Bind(), lacquer,
                Mark(silk.mid, Path(930, 289).QuadTo(944, 450, 1012, 549)
                    .LineTo(990, 573).QuadTo(941, 474, 925, 389).Bind()),
                Stroke(brass.mid, 5, 939, 296, 950, 452, 1029, 548));
            a.Piece("StageRobe", B.Chest, Slot.Torso,
                Path(822, 227).QuadTo(868, 207, 931, 237).QuadTo(948, 293, 921, 350)
                    .LineTo(936, 422).QuadTo(867, 451, 807, 409).QuadTo(829, 354, 806, 286)
                    .QuadTo(797, 251, 822, 227).Bind(), silk,
                Mark(pearl.mid, Path(821, 228).LineTo(848, 220).QuadTo(867, 250, 901, 274)
                    .QuadTo(860, 315, 822, 393).LineTo(816, 366).QuadTo(835, 318, 873, 276).Bind()),
                Stroke(brass.mid, 5, 856, 226, 870, 252, 910, 273));
            a.Drape("PleatedApron", B.Hips, Slot.FrontPlates, 858, 407, SoftPresets.Tails,
                Path(807, 389).QuadTo(859, 407, 920, 389).QuadTo(938, 487, 973, 554)
                    .CubicTo(953, 580, 918, 603, 886, 610).QuadTo(872, 593, 859, 544)
                    .QuadTo(857, 584, 841, 611).CubicTo(817, 621, 791, 601, 777, 581).QuadTo(806, 475, 807, 389).Bind(), silk,
                Mark(lacquer.lit, Path(810, 428).LineTo(834, 433).LineTo(803, 591)
                    .LineTo(784, 580).Bind()),
                Mark(lacquer.mid, Path(889, 426).QuadTo(903, 428, 911, 421).QuadTo(924, 503, 953, 554)
                    .QuadTo(947, 567, 934, 572).QuadTo(904, 513, 889, 426).Bind()),
                Stroke(brass.mid, 4, 876, 452, 889, 523, 903, 589));
            a.Piece("MirrorObi", B.Hips, Slot.Belt,
                Path(806, 383).QuadTo(864, 399, 925, 378).LineTo(930, 413)
                    .QuadTo(863, 435, 806, 415).Bind(), lacquer,
                Stroke(brass.mid, 4, 814, 391, 858, 408, 919, 390),
                Mark(brass.mid, Oval(857, 406, 14, 13)), Mark(ink, Oval(857, 406, 9, 8)));
            // An exaggerated hanging sleeve gives one side of the body the outline of a bell.
            a.Piece("MirrorSleeve", B.ArmNU, Slot.NearArm + 1,
                Path(880, 244).QuadTo(916, 213, 947, 237).QuadTo(960, 320, 1003, 379)
                    .QuadTo(978, 422, 927, 443).QuadTo(927, 387, 896, 343)
                    .QuadTo(872, 296, 880, 244).Bind(), pearl,
                Mark(lacquer.mid, Path(910, 237).QuadTo(940, 233, 947, 264)
                    .QuadTo(955, 314, 971, 340).QuadTo(949, 334, 940, 316)
                    .QuadTo(946, 372, 976, 395).LineTo(946, 423).QuadTo(945, 355, 921, 314)
                    .QuadTo(899, 274, 910, 237).Bind()),
                Stroke(brass.mid, 5, 933, 429, 971, 412, 994, 381),
                Mark(brass.shade, Oval(916, 260, 15, 15)), Mark(pearl.mid, Oval(916, 260, 10, 10)),
                Mark(lacquer.mid, Path(917, 250).QuadTo(929, 254, 925, 265)
                    .QuadTo(920, 274, 912, 269).QuadTo(922, 263, 917, 250).Bind()));

            // A low chignon and two long loops of cord frame the round mask.
            a.Piece("Chignon", B.Head, Slot.Head,
                Path(785, 161).QuadTo(783, 115, 829, 108).QuadTo(869, 96, 895, 127)
                    .QuadTo(919, 117, 930, 140).QuadTo(941, 164, 915, 178)
                    .QuadTo(901, 185, 887, 174).QuadTo(884, 204, 861, 220)
                    .QuadTo(802, 218, 785, 161).Bind(), silk,
                Stroke(brass.mid, 5, 895, 136, 915, 142, 918, 169),
                Stroke(lacquer.lit, 4, 802, 133, 837, 104, 874, 130));
            a.Piece("MaskCords", B.Head, Slot.Head + 1,
                Band(4, QuadXy(Frame.Ref, 873, 166, 945, 315, 883, 214)), brass);
            // The rear profile faces away from the broad, full-cheeked front face.
            // Keep the space between the two chins open so both read in silhouette.
            a.ShadowFace("MourningMask", Slot.HeadTop,
                Path(847, 146).CubicTo(859, 121, 895, 121, 904, 145)
                    .QuadTo(909, 154, 909, 160).QuadTo(922, 164, 916, 172)
                    .QuadTo(917, 178, 928, 185).QuadTo(935, 193, 920, 194)
                    .QuadTo(918, 197, 923, 201).QuadTo(924, 204, 917, 205)
                    .QuadTo(924, 219, 911, 223).CubicTo(886, 228, 864, 209, 852, 192)
                    .QuadTo(844, 173, 847, 146).Bind(),
                Path(875, 146).QuadTo(894, 140, 904, 158).QuadTo(891, 147, 875, 150).Bind(),
                Path(879, 200).QuadTo(892, 183, 908, 180).QuadTo(893, 187, 884, 202).Bind());
            a.ShadowFace("Face", Slot.Face,
                Path(784, 151).CubicTo(797, 126, 844, 122, 862, 140)
                    .CubicTo(884, 160, 872, 196, 855, 219).CubicTo(843, 238, 818, 246, 799, 229)
                    .CubicTo(781, 213, 771, 183, 779, 164).QuadTo(781, 155, 784, 151).Bind(),
                Path(811, 160).QuadTo(813, 175, 805, 185).QuadTo(811, 191, 821, 185)
                    .QuadTo(816, 183, 815, 177).Bind(),
                Path(787, 192).CubicTo(800, 208, 824, 210, 845, 189)
                    .CubicTo(832, 216, 803, 227, 787, 192).Bind(),
                Path(832, 229).QuadTo(855, 218, 867, 179).QuadTo(866, 211, 842, 229).Bind());
            a.WhiteEyes(
                Path(783, 175).QuadTo(787, 157, 805, 169).QuadTo(798, 178, 783, 175).Bind(),
                Path(829, 169).QuadTo(837, 152, 858, 163).QuadTo(850, 174, 829, 169).Bind(),
                Path(883, 162).QuadTo(896, 163, 910, 170).QuadTo(897, 176, 883, 165).Bind());

            return a.rig;
        }
    }
}
