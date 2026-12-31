using UnityEngine;
using static Kage.ShizuneAbilities;
using static Kage.ShizuneMoves;

namespace Kage
{
    /// <summary>
    /// The Last Examination, her ultimate: three questions, each out of the same held pose. Where the blade waits is the question: flat at her ear (duck), on the deck behind her heel (jump),
    /// upright at the full length of her arm (get through under it). The order is drawn from the fight's own stream, and the last one, the hard one, is the height that has struck him most in this
    /// fight (<see cref="ShizuneMemory.Weakness"/>).
    /// <para>
    /// A blow that is guarded or that lands is a wrong answer. One that was in reach of him and touched nothing is a right one, and costs her a fifth of her posture. After three right ones she
    /// kneels, and is open for the longest time there is. A parry ends the examination there and then, as it ends anything.
    /// </para>
    /// The moves are plain ones; <see cref="ShizuneMemory"/> watches them and puts the next one on.
    /// </summary>
    public static class ShizuneExamination
    {
        /// <summary>She asks from here on, a share of her health.</summary>
        public const float AsksAt = 0.25f;
        /// <summary>What a right answer costs her, a share of her posture.</summary>
        public const float RightAnswer = 0.2f;
        public const int Questions = 3;

        static MoveDef _entry, _close, _passed;
        static MoveDef[] _asked, _hard;

        static bool Asks(Fighter self, Fighter kage) => self != null && self.health <= self.maxHealth * AsksAt;

        /// <summary>The naginata stood on the deck, both hands on it, and the coat rises round her.</summary>
        static MoveDef Entry() => new MoveDef(LastExamination, "The Last Examination", 54)
            .Key(14, One(Tall(), 0.18f, 1.18f, 91f, 0.14f, 1.36f, -0.30f), Ease.InOutQuad)
            .Key(40, One(Tall(), 0.18f, 1.17f, 91f, 0.14f, 1.35f, -0.30f))
            .Key(54, One(Tall(), 0.12f, 1.24f, 100f, 0.10f, 1.30f, -0.10f), Ease.InOutQuad)
            .Armour(0, 54)
            .Mark(14, ShizuneCues.ExamOpen).Gust(14, new Vector2(2f, 8f), 0.50f).Fx(6, 6, FxKind.Glint).Fx(14, 14, FxKind.Dust).Sword();

        static MoveDef High(int dmg) => new MoveDef(QuestionHigh, "The Head", 66)
            .Key(10, Two(Coil(), -0.18f, HeadLine, 178f, 0f, 0.34f), Ease.InOutQuad)
            .Key(27, Two(Coil(), -0.20f, HeadLine, 180f, 0f, 0.34f))
            .Key(30, One(Level(), 0.54f, HeadLine, 0f, -0.24f, 1.02f, 0.22f), Ease.OutExpo)
            .Key(35, One(Level(), 0.58f, HeadLine, 0f, -0.26f, 1.02f, 0.24f))
            .Key(52, One(Coil(), 0.02f, 1.12f, -20f, -0.20f, 1.02f), Ease.OutQuad)
            .Key(66, One(Tall(), 0.12f, 1.24f, 100f, 0.10f, 1.30f, -0.10f), Ease.InOutQuad)
            .Armour(0, 30)
            .Hit(30, 35, Edge, dmg, HitLevel.High, new Vector2(1.4f, 0.2f), stun: 26, hitstop: 9, shake: 0.28f, heavy: true, radius: HeadRadius, postureMul: 1.5f)
            .Vector(StrikeVector.Mid).Segment(Cuts, 1f)
            .Mark(1, ShizuneCues.AskHigh).Gust(30, new Vector2(12f, 1f), 0.24f).Fx(6, 6, FxKind.Glint).Fx(28, 36, FxKind.TrailBlade).Sword();

        static MoveDef Low(int dmg) => new MoveDef(QuestionLow, "The Feet", 66)
            .Key(10, One(ShizuneMoves.Low(), -0.20f, 0.74f, 190f, 0.24f, 0.92f), Ease.InOutQuad)
            .Key(27, One(ShizuneMoves.Low(), -0.22f, 0.72f, 191f, 0.24f, 0.92f))
            .Key(30, One(Sunk(), 0.54f, 0.58f, -8f, -0.24f, 0.90f, 0.22f), Ease.OutExpo)
            .Key(35, One(Sunk(), 0.58f, 0.56f, -9f, -0.26f, 0.90f, 0.24f))
            .Key(52, One(Sunk(), 0.24f, 0.62f, -16f, -0.22f, 0.92f), Ease.OutQuad)
            .Key(66, One(Tall(), 0.12f, 1.24f, 100f, 0.10f, 1.30f, -0.10f), Ease.InOutQuad)
            .Armour(0, 30)
            .Hit(30, 35, Edge, dmg, HitLevel.Low, new Vector2(1.4f, 0.4f), stun: 26, hitstop: 9, shake: 0.28f, heavy: true, radius: 0.085f, postureMul: 1.5f)
            .Vector(StrikeVector.Low).Segment(Cuts, 1f)
            .Mark(1, ShizuneCues.AskLow).Gust(30, new Vector2(10f, -3f), 0.24f).Fx(6, 6, FxKind.Glint).Fx(28, 36, FxKind.TrailBlade).Fx(30, 30, FxKind.Dust).Sword();

        static MoveDef Fall(int dmg) => new MoveDef(QuestionFall, "The Whole Man", 72)
            .Key(10, One(Tall(), 0.08f, 1.74f, 94f, -0.17f, 1.02f), Ease.InOutQuad)
            .Key(29, One(Tall(), 0.05f, 1.77f, 97f, -0.17f, 1.02f))
            .Key(32, One(Level(), 0.44f, 1.42f, 36f, -0.20f, 1.00f, 0.06f), Ease.InCubic)
            .Key(35, One(Drive(), 0.58f, 0.94f, -4f, -0.22f, 0.96f, 0.08f), Ease.Linear)
            .Key(38, One(Sunk(), 0.54f, 0.68f, -16f, -0.24f, 0.92f, 0.08f), Ease.Linear)
            .Key(56, One(Sunk(), 0.50f, 0.66f, -16f, -0.22f, 0.92f, 0.08f))
            .Key(72, One(Tall(), 0.12f, 1.24f, 100f, 0.10f, 1.30f, -0.10f), Ease.InOutQuad)
            .Armour(0, 32)
            .Hit(32, 38, Edge, dmg, HitLevel.Overhead, new Vector2(1.6f, 0.4f), stun: 28, hitstop: 10, shake: 0.32f, heavy: true, radius: 0.085f, postureMul: 1.7f)
            .Vector(StrikeVector.HighOverhead).Segment(Cuts, 1f)
            .Mark(1, ShizuneCues.AskFall).Gust(32, new Vector2(4f, -12f), 0.24f).Fx(6, 6, FxKind.Glint).Fx(30, 39, FxKind.TrailBlade).Fx(38, 38, FxKind.Dust).Sword();

        /// <summary>He has been asked. She lowers the naginata and looks at him, open to a blow all the way.</summary>
        static MoveDef Closing() => new MoveDef(ExaminationClose, "Again, Another Day", 50)
            .Key(12, One(Tall(), 0.20f, 1.10f, 60f, -0.10f, 1.02f), Ease.OutQuad)
            .Key(30, One(Tall(), 0.20f, 1.08f, 56f, -0.10f, 1.02f))
            .Key(50, Exam(), Ease.InOutQuad).Sword();

        /// <summary>"That one I did not teach you." Down on one knee, upright, the naginata beside her: his for as long as he likes.</summary>
        static MoveDef Passed()
        {
            Pose Knee() => One(P().Hip(0.02f, -0.46f, -3f).Chest(-8f).Head(-10f).FootN(0.36f, 0.13f).FootF(-0.38f, 0.10f, -60f), 0.22f, 0.98f, 90f, 0.32f, 0.62f, -0.12f);
            return new MoveDef(ExaminationPassed, "Not One I Taught You", 126)
                .Key(16, Knee(), Ease.InOutQuad)
                .Key(102, Knee())
                .Key(126, Exam(), Ease.InOutQuad)
                .Mark(12, ShizuneCues.Passed).Sword();
        }

        internal static void Register()
        {
            // the close and the kneel never come from a button or a slot: the watcher puts them on
            _entry = GonryuCues.Beats(Entry(), 40);
            _asked = new[] { GonryuCues.Beats(High(7), 27), GonryuCues.Beats(Low(7), 27), GonryuCues.Beats(Fall(7), 29) };
            _hard = new[] { GonryuCues.Beats(High(12), 27), GonryuCues.Beats(Low(12), 27), GonryuCues.Beats(Fall(12), 29) };
            _close = Closing();
            _passed = Passed();
            BossAbility.Reg(LastExamination, _entry, 60, 1.0f, 3.2f, 1f, Asks).weight = 3f;
        }

        // ---------------------------------------------------------------- one for each fighter, kept by her memory
        /// <summary>Where an examination stands: which questions are left, and how many answers were right.</summary>
        internal sealed class Paper
        {
            /// <summary>A question is put this close to the end of the one before: at her pace two frames of a move may pass in one of the fight, and none of them may be the one that counts.</summary>
            static bool Over(Fighter f) => f.moveFrame >= f.move.total - 2;

            readonly int[] _order = new int[Questions];
            int _next, _right;
            bool _judged;

            /// <summary>Every fight frame of hers, after the blows have been dealt.</summary>
            internal void Tick(Fighter f, ShizuneMemory memory)
            {
                if (!f.IsAttacking || f.move == null) return;
                if (f.move.id == LastExamination)
                {
                    if (f.moveFrame <= 1) Shuffle(f, memory);
                    if (Over(f)) Ask(f);
                    return;
                }
                int kind = KindOf(f.move);
                if (kind < 0) return;
                if (!_judged && f.moveFrame > f.move.hits[0].to) Judge(f);
                if (f.move != null && KindOf(f.move) == kind && Over(f)) Ask(f);
            }

            /// <summary>The height he is weakest at comes last. The other two in an order nobody knows before the fight.</summary>
            void Shuffle(Fighter f, ShizuneMemory memory)
            {
                _next = _right = 0;
                int last = memory.Weakness(), first = (last + 1) % Questions, second = (last + 2) % Questions;
                if (f.ctx.Random.Stream("shizune/examination/" + f.FighterId).Value() < 0.5f) (first, second) = (second, first);
                (_order[0], _order[1], _order[2]) = (first, second, last);
            }

            void Ask(Fighter f)
            {
                _judged = false;
                if (_next < Questions) { int q = _next++; f.StartMove((q == Questions - 1 ? _hard : _asked)[_order[q]]); return; }
                f.StartMove(_right >= Questions ? _passed : _close);
            }

            /// <summary>In reach of him, and it touched nothing: right. Far off he was not asked at all, which is neither.</summary>
            void Judge(Fighter f)
            {
                _judged = true;
                var kage = f.opponent;
                if (kage == null) return;
                float ahead = (kage.Pos.x - f.Pos.x) * f.facing;
                bool asked = ahead > -0.6f && ahead < f.StrikeExtent(f.move, f.move.hits[0]) + 0.45f;
                if (!asked) return;
                bool right = !f.MoveConnected;
                EffectCues.Play(right ? ShizuneCues.Right : ShizuneCues.Wrong, f.Pos + Vector2.up * 1.6f, new CueArgs { owner = f, dir = new Vector2(f.facing, 0f) });
                if (!right) return;
                _right++;
                f.AddPosture(f.PostureMax * RightAnswer, kage, f.move.id);
            }

            static int KindOf(MoveDef m) => m.id switch { QuestionHigh => 0, QuestionLow => 1, QuestionFall => 2, _ => -1 };
        }

        /// <summary>The questions and what ends them, for tools that want every move of hers.</summary>
        internal static MoveDef[] All => new[] { _asked[0], _asked[1], _asked[2], _close, _passed };
    }
}
