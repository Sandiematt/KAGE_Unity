using UnityEngine;

namespace Kage
{
    /// <summary>Iron Gate (鉄門), Kannuki's Rare rage art. His guard shuts the gate, three blows bolt it and his boot takes it off its hinges.</summary>
    public sealed class IronGateArt : RageArt
    {
        public const int Plant = 7, Shut = 18, Jab = 46, Elbow = 62, Drive = 78, Spring = 94, Break = 104, Rest = 136, Last = 162;
        const int JabFrom = 37, ElbowFrom = 54, DriveFrom = 70, KickFrom = 89;
        public const int LockDamage = 4, BreakDamage = 14, WaveDamage = 8;
        internal const float JabHeight = .09f, ElbowHeight = .35f, DriveHeight = -.17f;
        const float GuardReach = 1.38f, Margin = 1.35f;

        public override string WeaponId => "kannuki";
        public override string Name => "Iron Gate";
        public override string Kanji => "鉄門";
        public override string Word => "GATEBREAK";
        public override int Total => Last;
        public override string Clip => "IronGate";
        public override float BandSeconds => .77f;
        public override bool QuietKnockOut => true;
        protected override bool Strides => false;

        float _side, _x;
        Vfx.KannukiGate _gate;

        protected override void Begin()
        {
            _side = Side;
            float left = StageLeft + Margin, right = StageRight - Margin;
            // Change sides only if planting there would put him on top of the foe.
            if (_side > 0f ? FoeAt.x < left + .65f : FoeAt.x > right - .65f) _side = -_side;
            _x = Mathf.Clamp(FoeAt.x, left + (_side > 0f ? GuardReach : 0f), right - (_side < 0f ? GuardReach : 0f));
            // He slides in from wherever he was, and stands before the leaves meet.
            Move(_x - _side * GuardReach, 0f, Shut - 5, ease: Ease.OutQuad);
            // Bring a cornered or airborne foe between the leaves before they meet.
            if (Mathf.Abs(FoeAt.x - _x) > .001f || FoeAt.y > .05f) Lift(0f, Shut - 2, _x, Ease.OutQuad);

            StandIn(0, Shut, "IronGuard", 0f, 3.6f);
            StandIn(Shut, JabFrom - Shut, "IronGuard", 3.6f, 7.9f);
            Strike(JabFrom, Jab, ElbowFrom, "kannuki.jab", 4.9f);
            Strike(ElbowFrom, Elbow, DriveFrom, "kannuki.elbow", 4.9f);
            Strike(DriveFrom, Drive, KickFrom, "kannuki.drive", 6.9f);
            Strike(KickFrom, Break, Rest, "kannuki.kick", 8.9f);
            StandIn(Rest, Last - Rest, "Idle", 0f, 7.9f);
            Camera(1.97f, _x - _side * .52f, 1.36f, 3f);
            if (V != null)
            {
                _gate = new Vfx.KannukiGate();
                _gate.Build(V, Kage, Look, _x, _side, Chest.y - FoeAt.y + .02f);
            }
        }

        // All four strikes are the third exposure, however long he takes to get there.
        void Strike(int from, int hit, int until, string clip, float last)
        {
            StandIn(from, hit - from, clip, 0f, 2f);
            StandIn(hit, until - hit, clip, 2f, last);
        }

        protected override void Frame(int f)
        {
            switch (f)
            {
                case Plant:
                    Face(_side);                    // past the foe already, if he had to change sides
                    Sound("art_kannuki_plant", SfxKind.Land, .75f);
                    break;
                case Shut:
                    Bind();
                    Blow(LockDamage, hitstop: 5, shake: .32f);
                    Sound("art_kannuki_shut", SfxKind.Clang, .91f);
                    break;
                case JabFrom:
                    Move(_x - _side * 1.03f, 0f, Jab - f, ease: Ease.InOutQuad);
                    break;
                case Jab:
                    Bolt(JabHeight, 1.72f, 3, .16f);
                    Sound("art_kannuki_jab", SfxKind.Clang, .8f);
                    break;
                case ElbowFrom:
                    Move(_x - _side * .58f, 0f, Elbow - f, ease: Ease.InOutQuad);
                    break;
                case Elbow:
                    Bolt(ElbowHeight, 1.55f, 4, .22f);
                    Sound("art_kannuki_elbow", SfxKind.Hit, .86f);
                    break;
                case Elbow + 3:
                    Move(_x - _side * 1.22f, 0f, 7, ease: Ease.InOutQuad);
                    break;
                case Drive - 6:
                    Move(_x - _side * 1.04f, 0f, 6, ease: Ease.InQuad);
                    break;
                case Drive:
                    Bolt(DriveHeight, 1.42f, 5, .29f);
                    Sound("art_kannuki_drive", SfxKind.HitHeavy, .92f);
                    break;
                case KickFrom:
                    Move(_x - _side * GuardReach, 0f, Spring - f, ease: Ease.OutQuad);
                    break;
                case Spring:
                    Sound("art_kannuki_spring", SfxKind.Clang, .83f);
                    Camera(1.86f, _x - _side * .44f, 1.28f, 3f);
                    break;
                case Break - 5:
                    Move(_x - _side * 1.13f, 0f, 5, ease: Ease.InQuad);
                    break;
                case Break:
                    Camera(2.38f, _x, 1.44f, 5f);
                    Finish(BreakDamage, new Vector2(8.5f, 3.2f), hitstop: 9, slow: .3f, slowSeconds: .35f, shake: .57f, punch: .1f);
                    BlowAround(_x, 2.4f, WaveDamage, new Vector2(4.5f, 2.2f), launch: true);
                    if (GameFeel.reduceFlash) GameFeel.Flash(Look.deep.WithA(.08f), .14f);
                    Sound("art_kannuki_break", SfxKind.Shatter);
                    break;
                case Rest:
                    Camera(2.1f, _x - _side * .6f, pace: 1f);
                    break;
            }
        }

        void Bolt(float height, float size, int stop, float shake)
        {
            Blow(LockDamage, stop, shake, Chest + Vector2.up * height);
            Camera(size, _x - _side * .41f, 1.17f, 2.7f);
            GameFeel.Kick(Vector2.right * _side, shake * .32f);
        }

        protected override void Draw(float dt, float real)
        {
            if (_gate != null && V != null) _gate.Draw(F, Kage);
        }

        protected override void End(bool cut)
        {
            _gate?.End();
            _gate = null;
        }
    }

    /// <summary>The stage stays in sight through a thin wash of iron.</summary>
    public sealed class IronGateTint : ArtTint
    {
        public override string WeaponId => "kannuki";
        protected override float Edges => .56f;
        protected override float Middle => .18f;
        protected override float Light => GameFeel.reduceFlash ? .08f : .1f;
    }
}
