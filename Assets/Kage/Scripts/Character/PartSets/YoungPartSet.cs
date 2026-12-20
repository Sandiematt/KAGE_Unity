using UnityEngine;
using static Kage.OpponentKit;

namespace Kage
{
    // Painted in the same reference space as KageModel. Both boys wear the same family crest.
    // Keep the rig's pivots, weapon mounts and secondary hair. The hakama follow the sash and both feet.
    public sealed class YoungPartSet : IPartSet
    {
        public readonly struct Tones
        {
            public readonly Tone gi, cloth, silk, belt;
            public readonly Color rim;
            public Tones(Tone gi, Tone cloth, Tone silk, Tone belt, string rim)
            {
                this.gi = gi; this.cloth = cloth; this.silk = silk; this.belt = belt;
                this.rim = Hex(rim);
            }
        }

        static Color Hex(string s) => KMath.Hex(s);
        static Tone Dye(string dark, string mid, string light) => new(Hex(dark), Hex(mid), Hex(light));
        static readonly Tone Skin = Dye("#000000", "#000000", "#13121b");
        static readonly Tone Wrap = Dye("#756860", "#c8af91", "#ffedc9");
        static readonly Color Ink = Hex("#17121e"), Hair = Hex("#171422");
        public static readonly Tones KageTones = new(
            Dye("#996f5d", "#eed5b2", "#fff4dc"), Dye("#141421", "#2b2936", "#524658"),
            Dye("#7c1627", "#da3443", "#ff8370"), Dye("#271523", "#6d1c2e", "#dc4c48"), "#f17953");
        public static readonly Tones RemTones = new(
            Dye("#35365d", "#7484b8", "#c1d6f4"), Dye("#10132b", "#252947", "#4e537a"),
            Dye("#49267c", "#9257da", "#e0baff"), Dye("#43266a", "#864cbd", "#d3a6ff"), "#bea2ff");

        public static Wind DojoDraft => Wind.Blowing(new Vector2(.26f, .015f), gust: .72f, seed: 158, gustRate: .84f);
        public string Id { get; }
        readonly Tones _tones;
        public YoungPartSet(string id, Tones tones) { Id = id; _tones = tones; }

        public RigDef Build(CharacterDef c)
        {
            var d = KageModel.Build(KageModel.Look.Kage, c.hairstyle);
            d.name = Id.ToUpperInvariant();
            bool rem = Id == YoungRem.Id;
            var t = _tones;
            d.scarf = false;
            d.rimColor = t.rim;
            d.bodyColor = t.cloth.mid;
            d.parts.RemoveAll(p => p.bone != B.Sword);
            d.softCoat = d.coatTail = false;
            HakamaCloth.Add(d, t);
            Locks(d, t, rem);
            Body(d, t, rem);
            foreach (bool far in new[] { true, false })
            {
                Leg(d, t, far);
                Arm(d, t, far, rem);
            }
            Profile(d, t, rem);
            return d;
        }

        static Outline Path(float x, float y) => new Outline().MoveTo(x, y);
        static void Paint(PartDef part, Color color, Outline path) => part.polys.Add((path.Bind(), color));

        static void Body(RigDef d, Tones t, bool rem)
        {
            var top = AddCel(d, "Torso", B.Chest, 11, Path(830,235).QuadTo(862,204,916,229)
                .CubicTo(961,250,965,307,947,351).LineTo(955,371).LineTo(948,380)
                .QuadTo(884,401,809,379).LineTo(800,366).LineTo(809,352)
                .CubicTo(795,316,809,267,830,235).Bind(), t.gi, 21, 8);
            Paint(top, t.gi.shade, Path(939,272).QuadTo(928,329,855,355).LineTo(899,350)
                .LineTo(856,375).QuadTo(919,365,948,343).LineTo(944,316));
            Paint(top, t.gi.lit, Path(820,276).QuadTo(800,317,818,343).LineTo(842,353)
                .QuadTo(818,329,820,276));
            Paint(top, t.gi.shade, Path(817,314).QuadTo(853,338,875,333).LineTo(849,341));
            Paint(top, Skin.shade, Path(828,219).LineTo(872,209).LineTo(886,238).LineTo(847,294));
            Paint(top, Ink, Path(820,246).LineTo(836,226).LineTo(868,292).LineTo(848,310));
            Paint(top, Wrap.lit, Path(824,246).LineTo(834,232).LineTo(863,288).LineTo(851,299));
            Paint(top, Ink, Path(871,211).QuadTo(897,208,910,227).QuadTo(851,296,833,372)
                .LineTo(811,376).QuadTo(821,294,871,211));
            Paint(top, rem ? Wrap.lit : t.gi.lit, Path(875,216).LineTo(895,222)
                .QuadTo(842,296,828,370).LineTo(816,370).QuadTo(833,283,875,216));
            Paint(top, t.silk.shade, Path(892,219).LineTo(903,223).QuadTo(848,292,835,371)
                .LineTo(825,370).QuadTo(842,285,892,219));
            Paint(top, t.silk.mid, Path(887,220).LineTo(895,222).QuadTo(845,294,831,365)
                .LineTo(826,369).QuadTo(840,294,887,220));
            Paint(top, t.gi.lit, Path(823,346).QuadTo(873,330,890,317).LineTo(862,344).LineTo(886,341)
                .QuadTo(871,350,836,359));
            if (rem)
            {
                Paint(top, t.silk.shade, Path(873,226).QuadTo(919,235,954,290).LineTo(948,309).QuadTo(923,260,867,238));
                Paint(top, t.silk.lit, Path(875,227).QuadTo(924,242,953,293).QuadTo(916,246,873,233));
            }

            var obi = AddCel(d, "Belt", B.Chest, 18, Path(803,363).QuadTo(876,382,956,354)
                .QuadTo(965,378,958,400).QuadTo(880,426,802,404).QuadTo(798,386,803,363).Bind(), t.belt, 8, 4);
            Paint(obi, t.silk.mid, Path(802,381).QuadTo(864,398,959,369).LineTo(959,377).QuadTo(883,403,802,389));
            Paint(obi, t.belt.lit, Path(820,399).QuadTo(891,407,944,389).QuadTo(884,410,820,399));
            var knot = AddCel(d, "Obi_Knot", B.Chest, 19, RoundedAll(Frame.Ref,
                815,374, 837,378, 848,391, 838,410, 813,405, 807,390), t.silk, 8, 4);
            Paint(knot, t.silk.shade, Path(811,389).QuadTo(834,391,837,407).QuadTo(825,397,811,389));
            Paint(knot, t.silk.lit, Path(810,383).QuadTo(825,381,840,398).QuadTo(826,388,810,386));
            var tail = AddCloth(d, "Obi_End", B.Chest, 18, Path(819,398).QuadTo(824,431,794,475)
                .LineTo(814,466).LineTo(828,479).QuadTo(850,424,834,395).Bind(),
                t.silk, 7, 4, ChainFeel.Default, new[] {new float[]{827,402, 828,436, 814,469}}, sub:1, rim:false);
            Paint(tail, t.silk.shade, Path(822,408).QuadTo(817,449,799,468).LineTo(812,459)
                .LineTo(823,467).QuadTo(811,451,832,414));
            Paint(tail, Wrap.lit, Path(809,451).LineTo(829,459).LineTo(828,463).LineTo(807,455));
            AddCel(d, "Neck", B.Neck, 12, Capsule(853,198,854,231,20,16), Skin, 10, 3, rim:false);
        }

        static void Leg(RigDef d, Tones t, bool far)
        {
            int slot = far ? 5 : 13;
            float x = far ? 955 : 835;
            // Tabi and calf wraps sit just inside the two open hems.
            var wrap = AddCel(d, far ? "WrapF" : "WrapN", far ? B.FootF : B.FootN, slot,
                Capsule(x, 724, x, 763, 18, 17), Wrap, 7, 3, rim:false);
            Paint(wrap, Wrap.shade, Path(x-18,725).LineTo(x+18,733).LineTo(x+18,738).LineTo(x-18,728));
            Paint(wrap, Wrap.shade, Path(x-18,735).LineTo(x+18,742).LineTo(x+18,746).LineTo(x-18,737));
            Paint(wrap, Ink, Path(x+18,741).LineTo(x-18,756).LineTo(x-18,753).LineTo(x+18,740));
            var foot = AddCel(d,far ? "FootF" : "FootN",far ? B.FootF : B.FootN,slot+2,
                Path(x-21,751).QuadTo(x,744,x+22,754).LineTo(x+27,782).QuadTo(x+39,800,x+29,814)
                    .QuadTo(x-19,820,x-68,813).QuadTo(x-78,794,x-53,789).QuadTo(x-28,783,x-21,751).Bind(),
                t.cloth,10,4,role:PartRole.Boot);
            Paint(foot,Wrap.mid,Path(x-23,762).LineTo(x+22,752).LineTo(x+25,773).LineTo(x-26,781));
            Paint(foot,Wrap.shade,Path(x-22,763).LineTo(x+23,768).LineTo(x+23,772));
            Paint(foot,Wrap.mid,Path(x-70,803).QuadTo(x-40,809,x+32,803).LineTo(x+30,811).QuadTo(x-23,816,x-67,811));
            Paint(foot, t.silk.shade, Path(x+16,779).QuadTo(x-14,783,x-32,806)
                .LineTo(x-20,806).QuadTo(x-12,793,x+24,791));
            Paint(foot, t.silk.mid, Path(x-47,790).LineTo(x-31,784).LineTo(x-17,805).LineTo(x-32,806));
            Paint(foot, t.silk.lit, Path(x-43,790).LineTo(x-34,786).LineTo(x-24,800));
            Paint(foot, Wrap.lit, Path(x-68,804).QuadTo(x-38,808,x+29,804).LineTo(x-45,810).LineTo(x-65,808));
        }

        static void Arm(RigDef d, Tones t, bool far, bool rem)
        {
            string side = far ? "ArmF_" : "ArmN_";
            int slot = far ? 1 : 26;
            float ex = far ? 822 : 926, ey = far ? 385 : 375;
            float hx = far ? 797 : 914, hy = far ? 455 : 442;
            var f = Frame.Along(far ? 862 : 905, far ? 272 : 268, ex, ey, 1);
            var dye = far ? new Tone(Shade(t.gi.shade,.7f),t.gi.shade,t.gi.mid) : t.gi;
            float edge = rem ? .78f : 1.08f;
            var sleeve = AddCel(d, side+"Upper", far ? B.ArmFU : B.ArmNU,slot+1,
                new Outline(f).MoveTo(-.32f,0).CubicTo(-.33f,34,.06f,53,.48f,43)
                    .LineTo(edge-.16f,40).LineTo(edge,47).QuadTo(edge+.18f,11,edge+.05f,-48)
                    .LineTo(edge-.03f,-59).QuadTo(edge-.33f,-40,.26f,-48)
                    .QuadTo(-.29f,-50,-.32f,0).Bind(),dye,15,6,swordLayer:far);
            Outline S(float a,float b) => new Outline(f).MoveTo(a,b);
            Paint(sleeve,dye.shade,S(.1f,-34).QuadTo(.26f,-3,edge-.14f,23).LineTo(edge-.33f,-3)
                .LineTo(edge-.16f,1).QuadTo(.32f,-17,.1f,-34));
            Paint(sleeve,dye.lit,S(-.13f,20).QuadTo(.04f,44,.47f,37).QuadTo(.13f,31,-.13f,20));
            Paint(sleeve,Ink,S(edge-.1f,44).QuadTo(edge,0,edge-.11f,-51).LineTo(edge-.06f,-54)
                .QuadTo(edge+.07f,-4,edge-.05f,45));
            Paint(sleeve,t.silk.mid,S(edge-.19f,40).QuadTo(edge-.06f,0,edge-.17f,-47).LineTo(edge-.1f,-51)
                .QuadTo(edge+.02f,-4,edge-.11f,43));
            Paint(sleeve, dye.lit, S(edge-.24f,38).QuadTo(edge-.12f,-5,edge-.22f,-44)
                .LineTo(edge-.2f,-45).QuadTo(edge-.09f,-5,edge-.21f,38));
            Paint(sleeve, dye.shade, S(.35f,-39).QuadTo(.58f,-24,edge-.17f,-35)
                .LineTo(edge-.2f,-21).LineTo(edge-.42f,-23));
            if (!far)
            {
                // A stitched family crest on the upper sleeve.
                var c = f.Px(.17f,5);
                sleeve.polys.Add((Oval(c.x,c.y,21,21),Wrap.lit));
                sleeve.polys.Add((Oval(c.x,c.y,19,19),t.silk.shade));
                sleeve.polys.Add((Oval(c.x,c.y,15,15),Wrap.lit));
                sleeve.polys.Add((Oval(c.x-4,c.y-3,12,12),t.silk.shade));
                sleeve.polys.Add((Oval(c.x-5,c.y-4,4,4),Wrap.lit));
            }

            var arm = AddCel(d,side+"Fore",far ? B.ArmFL : B.ArmNL,slot,
                Capsule(ex,ey,hx,hy,24,16,3),far ? t.cloth : Wrap,9,4,swordLayer:far);
            f = Frame.Along(ex,ey,hx,hy,1);
            for (int i=0;i<4;i++)
            {
                float a = .1f + i*.23f, w = 22-i*1.5f;
                Paint(arm,far ? Wrap.shade : Ink,S(a,w).QuadTo(a+.19f,0,a+.13f,-w)
                    .LineTo(a+.18f,-w).QuadTo(a+.22f,0,a+.04f,w));
            }
            Paint(arm,t.silk.mid,S(.75f,-19).LineTo(.88f,18).LineTo(1,16).LineTo(.92f,-18));
            var hand = AddCel(d,far ? "HandF" : "HandN_Fist",far ? B.HandF : B.HandN,slot+2,
                Path(hx-14,hy-7).QuadTo(hx+14,hy-14,hx+16,hy+3)
                    .QuadTo(hx+25,hy+28,hx+5,hy+38).LineTo(hx-12,hy+42)
                    .QuadTo(hx-32,hy+42,hx-32,hy+22).QuadTo(hx-31,hy+10,hx-14,hy-7).Bind(),
                far ? t.cloth : Skin,9,4,rim:false,swordLayer:far);
            Paint(hand, t.cloth.lit, Path(hx-27,hy+19).QuadTo(hx-24,hy+7,hx-11,hy+7)
                .LineTo(hx-3,hy+13).LineTo(hx-16,hy+11));
            Paint(hand,Ink,Path(hx-31,hy+20).QuadTo(hx-23,hy+14,hx-11,hy+23).QuadTo(hx-22,hy+19,hx-31,hy+23));
            Paint(hand,Skin.shade,Path(hx-30,hy+31).LineTo(hx-16,hy+28).LineTo(hx-28,hy+34));
            Paint(hand,t.cloth.mid,Path(hx-16,hy-4).QuadTo(hx+3,hy-11,hx+16,hy+2)
                .QuadTo(hx+21,hy+17,hx+14,hy+25).QuadTo(hx-2,hy+29,hx-22,hy+8));
        }

        // Broad locks carry the same rim and silhouette as the small portraits. Only
        // the tips move in the hair field. The eyes and the headband stay on the skull.
        static void Locks(RigDef d, Tones t, bool rem)
        {
            var locks = new PartDef
            {
                name = rem ? "Hair_Swept" : "Hair_Spiked", role = PartRole.Hair,
                bone = B.Head, order = 84, soft = SoftKind.Hair, rim = false, polys = new()
            };
            d.parts.Add(locks);
            Color shade = rem ? Hex("#0d0b1e") : Hex("#0d0912");
            Color mid = rem ? Hex("#211b39") : Hex("#251826");
            Color shine = rem ? Hex("#403461") : Hex("#43303b");
            Color rim = rem ? Hex("#9a73dc") : Hex("#e64040");
            if (rem)
            {
                Paint(locks, shade, Path(809,166).LineTo(795,174).QuadTo(793,152,803,135)
                    .LineTo(769,145).LineTo(794,115).LineTo(779,106).QuadTo(808,77,850,73)
                    .LineTo(830,54).LineTo(889,69).LineTo(880,48).LineTo(928,74)
                    .LineTo(965,64).LineTo(953,82).QuadTo(978,84,1007,108).LineTo(974,106)
                    .LineTo(1001,131).LineTo(959,127).LineTo(986,156).LineTo(953,154)
                    .LineTo(975,185).LineTo(940,175).LineTo(948,191).LineTo(898,186)
                    .LineTo(886,204).LineTo(843,218));
                Paint(locks, mid, Path(795,104).QuadTo(820,77,876,79).LineTo(851,68)
                    .LineTo(905,81).LineTo(897,65).LineTo(951,94).LineTo(932,90)
                    .LineTo(981,120).LineTo(931,107).LineTo(957,131).LineTo(882,114)
                    .LineTo(840,118).LineTo(818,112).LineTo(788,132).LineTo(808,106));
                Paint(locks, shine, Path(792,106).QuadTo(833,77,867,88).LineTo(847,78)
                    .LineTo(921,97).LineTo(898,93).LineTo(944,111).LineTo(873,98)
                    .LineTo(890,105).LineTo(857,101).LineTo(814,109).LineTo(832,98));
                Paint(locks, rim, Path(768,146).LineTo(793,115).LineTo(778,106)
                    .QuadTo(814,74,848,73).LineTo(829,53).LineTo(889,67).LineTo(879,47)
                    .LineTo(929,74).LineTo(895,61).LineTo(901,76).LineTo(850,64).LineTo(862,78)
                    .QuadTo(820,79,788,105).LineTo(802,113).LineTo(781,138));
                Paint(locks, t.silk.lit, Path(937,77).LineTo(965,64).LineTo(955,81)
                    .QuadTo(975,83,1007,108).QuadTo(981,93,947,86).LineTo(955,72));
            }
            else
            {
                Paint(locks, shade, Path(810,163).LineTo(791,156).LineTo(797,148)
                    .LineTo(768,113).LineTo(799,120).LineTo(805,74).LineTo(817,92)
                    .LineTo(840,54).LineTo(848,75).LineTo(880,33).LineTo(892,63)
                    .LineTo(945,30).LineTo(925,82).LineTo(995,62).LineTo(965,103)
                    .LineTo(1010,113).LineTo(965,131).LineTo(1002,152).LineTo(956,151)
                    .LineTo(982,177).LineTo(943,169).LineTo(957,197).LineTo(928,186)
                    .LineTo(929,201).LineTo(887,193).LineTo(866,212).LineTo(832,212));
                Paint(locks, mid, Path(808,125).LineTo(839,70).LineTo(842,94).LineTo(877,51)
                    .LineTo(880,79).LineTo(928,49).LineTo(911,96).LineTo(979,73).LineTo(946,106)
                    .LineTo(990,116).LineTo(949,127).LineTo(970,143).LineTo(905,120)
                    .LineTo(886,110).LineTo(844,109).LineTo(852,102));
                Paint(locks, shine, Path(847,102).LineTo(885,78).LineTo(879,88).LineTo(923,56)
                    .LineTo(903,96).LineTo(978,74).LineTo(928,106).LineTo(948,112)
                    .LineTo(897,108).LineTo(909,104).LineTo(891,98).LineTo(900,83));
                Paint(locks, rim, Path(768,112).LineTo(798,119).LineTo(804,73).LineTo(817,91)
                    .LineTo(841,53).LineTo(848,74).LineTo(880,32).LineTo(894,62).LineTo(946,29)
                    .LineTo(926,82).LineTo(996,61).LineTo(965,103).LineTo(981,71)
                    .LineTo(915,92).LineTo(934,44).LineTo(891,73).LineTo(878,45)
                    .LineTo(844,87).LineTo(838,64).LineTo(817,104).LineTo(807,88)
                    .LineTo(802,127).LineTo(779,119).LineTo(790,139));
                Paint(locks, t.silk.lit, Path(928,75).LineTo(946,29).LineTo(897,59)
                    .LineTo(940,38));
                Paint(locks, t.silk.mid, Path(961,102).LineTo(1010,113).LineTo(965,132)
                    .LineTo(995,115));
            }
            Paint(locks, mid, Path(893,159).LineTo(947,152).LineTo(932,165).LineTo(955,173)
                .LineTo(918,171).LineTo(928,187).LineTo(894,177).LineTo(886,193));
        }

        static void Profile(RigDef d,Tones t,bool rem)
        {
            // The face stays rigid in front of the wind-driven hair. Keep the expression
            // legible at fighting distance with a single angled brow and a hard lid.
            var face = AddCel(d,"Head",B.Head,21,Path(808,149).QuadTo(836,132,882,157)
                .LineTo(875,197).QuadTo(852,219,831,225).QuadTo(817,226,812,211)
                .LineTo(808,198).LineTo(799,193).LineTo(808,181).QuadTo(803,164,808,149).Bind(),
                Skin,11,5,sub:1,rim:false,seamPx:3);
            Paint(face,Skin.shade,Path(808,151).LineTo(863,145).LineTo(853,183).LineTo(837,165).LineTo(808,168));
            Paint(face,Color.Lerp(Ink, t.silk.lit, .38f),rem ? Path(813,202).QuadTo(821,203,831,198).QuadTo(823,206,814,205)
                : Path(813,203).QuadTo(821,201,828,205).LineTo(814,206));
            Paint(face, Color.Lerp(Ink, t.silk.shade, .68f),
                Path(809,167).LineTo(848,154).QuadTo(835,186,815,184));
            // A solid white cut-out. Rem's wider lower lid gives him a different expression.
            Paint(face, Color.white, rem
                ? Path(811,170).LineTo(846,158).QuadTo(838,181,816,181).QuadTo(813,178,811,170)
                : Path(811,169).LineTo(846,157).QuadTo(836,179,817,179).LineTo(814,178));
            Paint(face,Hair,Path(845,145).LineTo(889,151).LineTo(876,198).LineTo(866,193)
                .LineTo(853,209).LineTo(856,179).LineTo(846,191).LineTo(849,164).LineTo(839,172));
            face.polys.Add((Oval(864,185,10,13,24),Skin.lit));
            face.polys.Add((Oval(866,185,5,8,24),Skin.shade));
            Paint(face, Skin.lit, Path(821,189).LineTo(839,180).LineTo(830,188));
            Paint(face, Color.Lerp(Color.black, t.rim, .49f), Path(810,199)
                .QuadTo(815,225,832,220).LineTo(854,210).QuadTo(813,242,810,199));
            // A high knot and swept tail for Rem, twin narrow streamers for Kage.
            if (rem)
            {
                var tuft = AddCloth(d,"TiedHair",B.Head,20,
                    Path(924,85).CubicTo(962,10,1037,28,1057,105).LineTo(1032,86)
                    .QuadTo(1044,128,1080,136).QuadTo(1049,147,1019,129).LineTo(1034,159)
                    .QuadTo(988,146,982,104).QuadTo(967,81,934,104).Bind(),
                    Dye("#120f23","#27223d","#605080"),16,7,ChainFeel.Default,
                    new[]{new float[]{940,86, 979,65, 1007,85, 1020,116, 1057,133}});
                Paint(tuft, t.silk.mid, Path(948,70).QuadTo(996,13,1037,83).QuadTo(991,37,948,70));
                Paint(tuft, Hair, Path(973,71).QuadTo(1006,67,1014,113).LineTo(1007,105)
                    .LineTo(1015,131).QuadTo(1002,125,998,97));
                AddCel(d, "HairTie", B.Head, 21, Oval(956,79,11,18,-36), t.silk, 5, 3, sub:3, rim:false);
            }
            var band = AddCel(d,"Headband",B.Head,22,Path(799,134).QuadTo(861,122,928,134)
                .LineTo(930,156).QuadTo(874,144,801,159).Bind(),t.silk,5,4,rim:false);
            Paint(band,t.silk.lit,Path(803,137).QuadTo(858,126,920,137).QuadTo(860,131,803,143));
            if (rem)
            {
                band.polys.Add((Oval(839,141,12,12),Wrap.lit));
                band.polys.Add((Oval(839,141,7,7),t.silk.shade));
            }
            Paint(band, t.silk.shade, Path(856,146).LineTo(886,137).LineTo(880,142)
                .LineTo(920,145).LineTo(890,146).LineTo(878,144));
            Paint(band,Hair,Path(802,119).LineTo(817,124).QuadTo(817,149,799,172).QuadTo(807,142,802,119));
            Paint(band,Hair,Path(866,119).LineTo(887,120).QuadTo(883,151,856,174).QuadTo(873,139,866,119));
            var cloth = ChainFeel.Default;
            cloth.stiffTip = .035f;
            cloth.breeze = 1.6f;
            float end = rem ? 1093 : 1060;
            var ribbon = AddCloth(d,"Headband_Tail1",B.Head,20,Path(925,146).CubicTo(982,132,1017,210,end,184)
                .LineTo(end-16,197).LineTo(end-8,209).CubicTo(1006,222,975,158,926,159).Bind(),
                t.silk,5,4,cloth,new[]{new float[]{927,151, 967,158, 1006,179, end-30,196, end-9,196}},sub:1,rim:false);
            Paint(ribbon, t.silk.lit, Path(942,152).CubicTo(980,158,1005,205,end-5,187)
                .CubicTo(1010,218,980,161,942,152));
            AddCloth(d,"Headband_Tail2",B.Head,20,Path(930,147).QuadTo(964,211,1018,235)
                .LineTo(997,233).LineTo(1001,245).QuadTo(944,214,919,150).Bind(),
                new Tone(t.silk.shade,t.silk.mid,t.silk.mid),11,2,cloth,
                new[]{new float[]{926,151, 944,181, 969,211, 1001,234}},sub:2,rim:false);
            AddCel(d,"Headband_Knot",B.Head,23,Oval(931,149,13,10,-25),t.silk,7,3,rim:false);
        }
    }
}
