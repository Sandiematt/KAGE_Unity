using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;
using static Kage.GonryuCues;
using static Kage.ShizuneAbilities;
using static Kage.ShizuneCues;

namespace Kage
{
    /// <summary>
    /// Shizune, the First Disciple: a teacher's brush (docs/act3-subbosses-vfx.md). Every cut is one stroke of ink along the way the blade went. What she thinks of him is written small, on paper or in
    /// the vermilion a teacher corrects with, and that colour is on no blow but the answer of <see cref="Correction"/>.
    /// </summary>
    public sealed class ShizuneLook : CombatLook
    {
        public override bool SpriteTrail => true;
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) => slot == TrailSlot.Blade ? new BrushTrail(f, parent) : new QuietTrail();
        public override bool Charge(Fighter f) => true;
        public override bool Glint(Fighter f) { Vfx.I?.BrushGlint(f); return true; }
        public override bool Hit(Fighter f, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            Vfx.I?.BrushMeets(Lands(f, w, p), dir, crit || w.heavy ? .62f : .40f, f.move != null && f.move.id == CorrectionAnswer);
            return true;
        }
        public override bool Block(Fighter f, Vector2 p, Vector2 dir, HitWindow w) { Vfx.I?.BrushTurned(Lands(f, w, p), -dir); return true; }
    }

    public partial class Vfx
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterShizune()
        {
            foreach (string id in new[] { Measure, Hem, EyesUp, RuledLine, FallingLeaf, TurnThePage, WholeCircle, CorrectionAnswer, Sleeve, YourDistance, Underline, Skyward, OpeningQuestion, OverTheClass,
                FullStop, DogEar, Dismissed, QuestionHigh, QuestionLow, QuestionFall })
                WardenBeats(Bind, id);
            foreach (string id in new[] { OnceMore, Footnote, CrossOut, TwoLeaves, Margin }) WardenBeats(Bind, id, 2);
            foreach (string id in new[] { RunningHand, UnbrokenLine }) WardenBeats(Bind, id, 3);
            foreach (string cue in new[] { Known, DoorShut, DoorOpen, CircleSet, CircleRing, PageTurn, LeafStuck, LeafFree, LineHeld, HandHeld, CrossHeld, LeafHigh, LeafLow, OverLeave, OverLand, StopLeave,
                StopLand, StopFree, StopMark, StopStrike, BowMark, BowStrike, BowLift, BowKnock, BowDown, BowCord, BowReady, ExamOpen, AskHigh, AskLow, AskFall, Right, Wrong, Passed,
                Correction + Windup, LastExamination + Windup, LastExamination + Release })
                Bind(cue);

            static void Bind(string cue)
            {
                string sound = cue switch
                {
                    Known or BowKnock or ExamOpen => "boss_shizune_knock",
                    DoorShut => "boss_shizune_shut",
                    DoorOpen or StopFree or LeafFree => "boss_shizune_free",
                    CircleSet or BowLift or BowReady => "boss_shizune_steel",
                    CircleRing or UnbrokenLine + GonryuCues.Contact + "2" => "boss_shizune_ring",
                    PageTurn or LeafHigh or LeafLow or AskHigh or AskLow or AskFall or FallingLeaf + Windup => "boss_shizune_paper",
                    LeafStuck or StopLand => "boss_shizune_stuck",
                    LineHeld or HandHeld or CrossHeld => "boss_shizune_held",
                    OverLeave or StopLeave => "boss_shizune_leap",
                    OverLand => "boss_shizune_land",
                    StopStrike or BowStrike => "boss_shizune_deck",
                    BowDown or Passed => "boss_shizune_cloth",
                    BowCord or Sleeve + Release => "boss_shizune_cord",
                    Right => "boss_shizune_right",
                    Wrong => "boss_shizune_wrong",
                    // One thing is heard at a time: what else lies on the same frame, or beside it, has the word.
                    StopMark or BowMark or WholeCircle + GonryuCues.Contact or WholeCircle + Release or LastExamination + Windup or LastExamination + Release or Correction + Windup
                        or QuestionHigh + Windup or QuestionLow + Windup or QuestionFall + Windup or OverTheClass + Release or FullStop + Release or FullStop + Fade or FallingLeaf + Fade => null,
                    FallingLeaf + Release or CorrectionAnswer + Release or OpeningQuestion + Release or QuestionHigh + Release or QuestionLow + Release or QuestionFall + Release => "boss_shizune_long",
                    Footnote + Release or YourDistance + Release or Margin + Release or DogEar + Release or Dismissed + Release => "boss_shizune_haft",
                    _ when cue.EndsWith(Windup, System.StringComparison.Ordinal) => "boss_shizune_load",
                    _ when cue.EndsWith(Release, System.StringComparison.Ordinal) => "boss_shizune_stroke",
                    _ when cue.EndsWith(Fade, System.StringComparison.Ordinal) => "boss_shizune_lift",
                    _ => "boss_shizune_dab",
                };
                EffectCues.Register(cue, (Vector2 pos, in CueArgs a) =>
                {
                    if (sound != null) a.owner?.CombatAudio?.PlayAt(pos, sound);
                    I?.ShizuneCue(cue, pos, a);
                });
            }
        }

        internal static bool BrushBlade(HitWindow w) => w?.points is { Length: > 0 } && w.points[0] == HitPoint.Blade;

        /// <summary>What strikes next, as it is drawn: the point of the naginata, the foot of the haft, a sandal, an elbow. A point that stands over the picture is told on the steel below it.</summary>
        static Vector2 BrushEnd(Fighter f, HitWindow w)
        {
            if (w != null && !BrushBlade(w)) return ActOnePlaces.Contact(f, w);
            Vector2 tip = Weapon(f, .95f);
            return tip.y > Floor(f) + 3.1f ? Weapon(f, .12f) : tip;
        }

        static HitWindow Coming(Fighter f)
        {
            foreach (var w in f.move.hits) if (w.to >= f.MoveTime) return w;
            return null;
        }

        internal void BrushGlint(Fighter f)
        {
            if (f?.move == null || f.rig == null) return;
            Now(f);
            WardenRide("ShizuneGlint", f, f.MoveTime + 9, (r, u) => Brush.Spark(r, BrushEnd(f, Coming(f)), 24f + 20f * u, .30f * (1f - u * u), Sumi, Paper));
        }

        void ShizuneCue(string cue, Vector2 pos, in CueArgs a)
        {
            if (cue is StopMark or BowMark) { BrushMark(pos, a); return; }
            if (cue is StopStrike or BowStrike) { BrushSplash(pos, a.size.x * .5f); return; }
            var f = a.owner;
            if (f?.rig == null) return;
            if (cue is Right or Wrong) { Marked(f, cue == Right); return; }
            if (f.move == null) return;
            Now(f);
            var m = f.move;
            float way = f.facing, deck = Floor(f);
            Vector2 feet = Feet(f), tip = Weapon(f, 1f);
            switch (cue)
            {
                case Known: Noted(f); return;
                case DoorShut: Door(f); return;
                case DoorOpen: BrushScuff(new Vector2(tip.x, deck), .55f, way); return;
                case CircleSet: CircleSign(f); return;
                case CircleRing: Circle(f); return;
                case PageTurn: Page(f); return;
                case LeafStuck: case StopLand: Stuck(new Vector2(tip.x, deck), way, cue == StopLand ? 1.15f : .8f); return;
                case LeafFree: case StopFree: BrushScuff(new Vector2(tip.x, deck), .6f, -way); return;
                case LineHeld: case HandHeld: case CrossHeld: Comma(f); return;
                case LeafHigh: LeafSign(f, 1.60f, 25); return;
                case LeafLow: LeafSign(f, .27f, 54); return;
                case OverLeave: case StopLeave: BrushScuff(feet, .95f, -way); return;
                case OverLand: BrushScuff(feet, 1f, way); return;
                case BowLift: WardenRide("ShizuneFoot", f, 28, (r, u) => Loaded(r, Point(f, SpritePoint.Scabbard, Feet(f)), u)); return;
                case BowKnock: BrushMeets(Point(f, SpritePoint.Scabbard, feet), Vector2.up, .5f, false); return;
                case BowDown: return;                                               // she bows. That is all there is to see
                case BowCord: Cord(f); return;
                case BowReady: BrushGlint(f); return;
                case ExamOpen: BrushMeets(Point(f, SpritePoint.Scabbard, feet), Vector2.up, .45f, false); Paperwork(f); return;
                case AskHigh: Ask(f, 0); return;
                case AskLow: Ask(f, 1); return;
                case AskFall: Ask(f, 2); return;
                case Passed: Flower(f); return;
            }
            if (cue.EndsWith(Windup, System.StringComparison.Ordinal))
            {
                if (m.hits.Count == 0) { if (m.id == Correction) BrushGlint(f); return; }
                if (m.id == CorrectionAnswer) BrushMeets(Chest(f) + new Vector2(way * .62f, -.1f), new Vector2(way, .3f), .5f, true);
                if (m.id == FallingLeaf) Falls(f);
                Load(f);
            }
            else if (cue.EndsWith(Release, System.StringComparison.Ordinal)) { if (f.Grounded && m.hits.Count > 0) BrushScuff(feet, .5f, -way); }
            else if (cue.EndsWith(Fade, System.StringComparison.Ordinal)) Shaken(f);
            else
            {
                var w = Window(f, 1f);
                if (w == null) return;
                Vector2 end = BrushEnd(f, w);
                if (!BrushBlade(w)) Dab(end, way, w.heavy ? .42f : .32f);
                else if (w.level == HitLevel.Low) BrushScuff(new Vector2(end.x, deck), .8f, way);
            }
        }
    }
}
