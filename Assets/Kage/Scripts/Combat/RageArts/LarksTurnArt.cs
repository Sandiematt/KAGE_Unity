using UnityEngine;

namespace Kage
{
    /// <summary>Lark's Turn (雲雀返), Hibari's Rare rage art. The fork catches, three turns draw the line shut and a thrust breaks it.</summary>
    public sealed class LarksTurnArt : RageArt
    {
        public const int StepIn = 6, Catch = 18, First = 42, Second = 58, Third = 72, Still = 89, Verdict = 102, Rest = 127, Last = 156;
        internal const int OpenFork = 12, FirstFrom = 29, SecondFrom = 50, ThirdFrom = 65, Gather = 82;
        public const int CatchDamage = 3, TurnDamage = 4, VerdictDamage = 15;
        const float Reach = 1.3f, DrawBack = 1.88f, Margin = 1.3f;

        public override string WeaponId => "hibari";
        public override string Name => "Lark's Turn";
        public override string Kanji => "雲雀返";
        public override string Word => "VERDICT";
        public override int Total => Last;
        public override string Clip => "LarksTurn";
        public override float BandSeconds => .77f;
        public override bool QuietKnockOut => true;
        protected override bool Strides => false;

        float _side, _x;
        Vector2 _eye;
        Vfx.HibariLine _line;

        protected override void Begin()
        {
            float left = StageLeft + Margin, right = StageRight - Margin;
            _side = Side;
            if (_side > 0f ? FoeAt.x < left + .5f : FoeAt.x > right - .5f) _side = -_side;
            _x = Mathf.Clamp(FoeAt.x, left + DrawBack, right - DrawBack);
            if (Mathf.Abs(_x - FoeAt.x) > .001f || FoeAt.y > .05f) Lift(0f, Catch - 2, _x, Ease.OutQuad);
            // from wherever he was
            Move(_x - _side * Reach, 0f, Catch - 1, ease: Ease.InOutQuad);

            StandIn(0, OpenFork, "IronGuard", 0f, 5.9f);
            StandIn(OpenFork, Catch - OpenFork, "hibari.bind", 0f, 2f);
            StandIn(Catch, FirstFrom - Catch, "hibari.bind", 2f, 5.9f);
            Switch(FirstFrom, First, SecondFrom);
            Switch(SecondFrom, Second, ThirdFrom);
            Switch(ThirdFrom, Third, Gather);
            StandIn(Gather, Still - Gather, "hibari.lunge", 0f, 1f);
            StandIn(Verdict - 2, 2, "hibari.lunge", 1f, 2f);
            StandIn(Verdict, Rest - Verdict, "hibari.lunge", 2f, 5.9f);
            StandIn(Rest, Last - Rest, "Idle", 0f, 13.9f);
            Camera(2.05f, _x - _side * .64f, 1.26f, 3f);
            if (V != null)
            {
                _line = new Vfx.HibariLine();
                _line.Build(V, Look, _side);
            }
        }

        void Switch(int from, int hit, int until)
        {
            StandIn(from, hit - from, "hibari.turn", 0f, 3f);
            StandIn(hit, until - hit, "hibari.turn", 3f, 6.9f);
        }

        protected override void Frame(int f)
        {
            switch (f)
            {
                case StepIn:
                    Sound("art_hibari_step", SfxKind.Whoosh, .63f);
                    break;
                case OpenFork:
                    Face(_side);                    // past the foe already, if he had to change sides
                    break;
                case Catch:
                    Bind();
                    Blow(CatchDamage, hitstop: 4, shake: .19f);
                    Sound("art_hibari_bite", SfxKind.ClashRing, .86f);
                    Camera(1.94f, _x, 1.3f, 3f);
                    break;
                case FirstFrom:
                    Pass(_side, First, .92f);
                    break;
                case SecondFrom:
                    Pass(-_side, Second, 1.04f);
                    break;
                case ThirdFrom:
                    Pass(_side, Third, 1.18f);
                    break;
                case First - 5:
                case Third - 3:
                    Face(-_side);
                    break;
                case Second - 3:
                    Face(_side);
                    break;
                case First:
                    Turn(3, .15f);
                    Sound("art_hibari_first", SfxKind.Clang, .76f);
                    break;
                case Second:
                    Turn(3, .18f);
                    Sound("art_hibari_second", SfxKind.Clang, .81f);
                    break;
                case Third:
                    Turn(4, .23f);
                    Sound("art_hibari_third", SfxKind.ClashRing, .88f);
                    break;
                case Gather:
                    Move(_x + _side * DrawBack, 0f, Still - f, ease: Ease.OutQuad);
                    break;
                case Still:
                    Camera(1.72f, _x + _side * .35f, 1.28f, 2f);
                    Sound("art_hibari_taut", SfxKind.SwordWhoosh, .67f);
                    break;
                case Verdict - 1:
                    Move(_x + _side * .84f, 0f, 3, ease: Ease.OutQuad);
                    break;
                case Verdict:
                    _eye = Chest;
                    Finish(VerdictDamage, new Vector2(3.2f, 1.8f), _eye, hitstop: 8, slow: .3f, slowSeconds: .35f, shake: .46f, punch: .09f);
                    if (GameFeel.reduceFlash) GameFeel.Flash(Look.deep.WithA(.08f), .14f);
                    Sound("art_hibari_bell", SfxKind.Gong);
                    Camera(2.22f, _x, 1.33f, 5f);
                    break;
                case Rest:
                    Camera(2.04f, _x + _side * .23f, pace: 1f);
                    break;
            }
        }

        void Pass(float way, int hit, float pitch)
        {
            Move(_x + way * Reach, 0f, hit - F - 1, ease: Ease.InOutQuad);
            Sound("art_hibari_pass", SfxKind.SwordWhoosh, .6f, pitch);
        }

        void Turn(int stop, float shake)
        {
            Blow(TurnDamage, stop, shake);
            GameFeel.Kick(Vector2.right * Facing, shake * .34f);
        }

        protected override void Draw(float dt, float real)
        {
            if (V != null) _line?.Draw(F, Finished ? _eye : Chest);
        }

        protected override void End(bool cut)
        {
            _line?.End();
            _line = null;
        }
    }

    /// <summary>A thin wash of blue steel over the arena.</summary>
    public sealed class LarksTurnTint : ArtTint
    {
        public override string WeaponId => "hibari";
        protected override float Edges => .56f;
        protected override float Middle => .18f;
        protected override float Light => GameFeel.reduceFlash ? .08f : .1f;
    }
}
