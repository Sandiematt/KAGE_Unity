using System.Runtime.CompilerServices;
using static Kage.UtsushiAbilities;

namespace Kage
{
    /// <summary>
    /// Utsushi chest to chest, besides Face to Face and Inside Out (the owner, 2026-12-29; docs/act2-sprite-moves/utsushi.md). "Borrowed Face" fights with Kage's hands and feet in
    /// a mirror, and <see cref="Taken"/> steals one of his last blows: a hand comes back as a hand, a leg as a leg, a blow at the ankles or from above as that, and each time with
    /// one more that he did not give it. "Borrowed Blade" does everything with its back turned and in the wrong order. How they are written: <see cref="BlowString"/>.
    /// </summary>
    public static class UtsushiInside
    {
        static MoveDef Pluck(string id, int total) => new MoveDef(id, "Taken Hand", total).Key(5, SleeveUp(), Ease.OutQuad).Key(9, SleeveUp());

        /// <summary>The four things Taken Hand can be: a hand, a leg, the ankles, from above.</summary>
        public static MoveDef[] TakenHands { get; private set; }

        internal static void Register()
        {
            MoveDef face = FaceToFaceMove, inside = InsideOutMove, heel = UtsushiMoves.Heel, wheel = UtsushiMoves.Wheel, cut = UtsushiMoves.Cut,
                palm = PushAway.Palm(Palm, "Empty Palm", UtsushiMoves.Face, 9), back = BackHeelMove, hem = UtsushiMoves.Hem;

            // ---------------------------------------------------------------- "Borrowed Face"
            // His own three, from the wrong side: the hand, the knee, the heel at his head.
            BlowString.Inside(new MoveDef(ShadowBoxing, "Shadow Boxing", 88)
                .Take(palm, 0, 24, 0).Light(3)
                .Take(face, 24, 40, 27).Light(3)
                .Take(heel, 8, 24, 47).Last(5)
                .Key(88, UtsushiMoves.Face(), Ease.InOutQuad).Travel(66, 80, -.34f).Staged(4), 4.0, 1.2f);

            // The ankles, right round, and an elbow from above on whoever still looks down.
            BlowString.Inside(new MoveDef(LowMirror, "Low Mirror", 76)
                .Take(wheel, 0, 21, 0).Light(3)
                .Take(face, 41, 60, 27, 2.5f).Last(6)
                .Key(76, UtsushiMoves.Face(), Ease.InOutQuad).Travel(56, 70, -.30f)
                .Cue(26, HeavyTellCue, sound: false).Staged(4).Sword(), 4.6);

            // Its way out with a blow: the smile in his face, a held breath, and the open hand that puts him back where the mirror hangs.
            BlowString.Inside(new MoveDef(HeldReflection, "Held Reflection", 82)
                .Take(face, 0, 23, 0).Light(3)
                .Take(palm, 6, 24, 31).Last(6, 4.2f)
                .Key(82, UtsushiMoves.Face(), Ease.InOutQuad).Travel(54, 68, -.55f).Staged(4), 5.0, .9f).WayOut();

            // What he struck with last, and one more.
            var hand = Pluck(Taken, 84)
                .Take(cut, 8, 24, 13).Light(3)
                .Take(palm, 6, 24, 33).Last(6)
                .Key(84, UtsushiMoves.Face(), Ease.InOutQuad).Travel(58, 72, -.30f).Cue(0, FangTellCue, sound: false).Staged(12).Sword();
            var leg = Pluck(TakenLeg, 78)
                .Take(heel, 8, 22, 13).Light(3)
                .Take(face, 24, 40, 31, 2.8f).Last(6)
                .Key(78, UtsushiMoves.Face(), Ease.InOutQuad).Travel(56, 70, -.30f).Cue(0, FangTellCue, sound: false).Staged(12);
            var low = Pluck(TakenLow, 82)
                .Take(wheel, 8, 21, 13).Light(3)
                .Take(face, 41, 60, 31, 2.8f).Last(6)
                .Key(82, UtsushiMoves.Face(), Ease.InOutQuad).Travel(60, 74, -.30f).Cue(0, FangTellCue, sound: false).Cue(30, HeavyTellCue, sound: false).Staged(12).Sword();
            var above = Pluck(TakenFall, 82)
                .Take(face, 46, 60, 13, 2.5f).Light(4, .3f)
                .Take(cut, 8, 28, 34).Last(6)
                .Key(82, UtsushiMoves.Face(), Ease.InOutQuad).Travel(60, 74, -.30f).Cue(0, FangTellCue, sound: false).Staged(12, heavy: true).Sword();
            leg.hits[0].radius = .22f;          // against a Kage who touches him the heel goes past his head, and it is the thigh that meets him
            TakenHands = new[] { hand, leg, low, above };
            for (int i = 0; i < TakenHands.Length; i++)
            {
                int group = i;
                TakenHands[i].Step(0, f => Given.GetValue(f, _ => new Back()).group = group);
            }
            hand.variantFor = self => Stolen(self) is int group and > 0 ? TakenHands[group] : null;
            BlowString.Inside(hand, 4.4, 1.3f).when = (self, _) => Stolen(self) >= 0;

            // ---------------------------------------------------------------- "Borrowed Blade"
            // Inside Out in another order: the heel first, the elbow over his lowered guard, and the pommels when he has stopped waiting for them.
            BlowString.Inside(new MoveDef(WrongWay, "Wrong Way Round", 88)
                .Take(inside, 24, 40, 7, 2.2f).Light(4)
                .Take(inside, 7, 22, 26).Light(4)
                .Take(inside, 41, 60, 49).Last(9)
                .Key(88, UtsushiMoves.Worn(), Ease.InOutQuad).Travel(71, 83, -.30f).Staged(4), 4.0, 1.2f);

            // The hem at his ankles, the elbow, and the heel kicked out behind it: its way out with a blow.
            BlowString.Inside(new MoveDef(CutShort, "Cut Short", 84)
                .Take(hem, 0, 23, 0).Light(4)
                .Take(inside, 7, 22, 26).Light(4)
                .Take(back, 7, 27, 45).Last(8, 4.2f)
                .Key(84, UtsushiMoves.Worn(), Ease.InOutQuad).Travel(67, 80, -.45f).Staged(4).Sword(), 5.0, .9f).WayOut();

            // Both pommels, and late, with its back to him, the heel on his foot. Two blows and no more, so that it is on him again at once.
            BlowString.Inside(new MoveDef(TwoFaces, "Two Faces", 68)
                .Take(inside, 41, 60, 5).Light(4)
                .Take(inside, 24, 40, 31, 2.2f).Last(9, 1.8f)
                .Key(68, UtsushiMoves.Worn(), Ease.InOutQuad).Travel(52, 64, -.28f).Staged(4), 3.6);

            var t = ActTwoSubBossLadder.Utsushi;
            t.Chain(FaceToFace, ShadowBoxing, Crescent, Blink);
            t.Chain(ShadowBoxing, LowMirror, FaceToFace, Crescent);
            t.Chain(LowMirror, HeldReflection, ShadowBoxing, Crescent);
            t.Chain(HeldReflection, Blink, Crescent);
            t.Chain(Taken, FaceToFace, LowMirror, Crescent);
            t.Chain(InsideOut, CutShort, Fang, Crescent);
            t.Chain(WrongWay, TwoFaces, Fang, Crescent);
            t.Chain(TwoFaces, CutShort, WrongWay, Fang);
            t.Chain(CutShort, Blink, Fang);
        }

        /// <summary>Which of the four it gave back last.</summary>
        sealed class Back { public int group = -1; }
        static readonly ConditionalWeakTable<Fighter, Back> Given = new();
        /// <summary>How far back it remembers for this: his last four blows.</summary>
        const int Remembers = 4;

        static int Group(Technique kind) => kind switch { Technique.Heel => 1, Technique.Wheel => 2, Technique.Fall or Technique.Throw => 3, _ => 0 };

        /// <summary>
        /// What it takes out of his hand: the latest of his last four blows that is not what it gave back last time, or else the very last one. -1 while it has seen nothing. With only
        /// the last blow to go by, a jump or a throw had always been followed by a jab before it came to it.
        /// </summary>
        static int Stolen(Fighter self)
        {
            var seen = AIInputSource.Of(self)?.Reader?.Recent;
            var his = self.opponent?.moves;
            if (seen == null || his == null) return -1;
            int last = Given.TryGetValue(self, out var back) ? back.group : -1, latest = -1;
            for (int i = seen.Count - 1; i >= 0 && i >= seen.Count - Remembers; i--)
                foreach (var move in his.All)
                    if (move != null && move.id == seen[i])
                    {
                        if (move.hits.Count == 0 && !move.HasProjectile && !move.isThrow) break;
                        int group = Group(UtsushiMoves.KindOf(move));
                        if (group != last) return group;
                        if (latest < 0) latest = group;
                        break;
                    }
            return latest;
        }
    }
}
