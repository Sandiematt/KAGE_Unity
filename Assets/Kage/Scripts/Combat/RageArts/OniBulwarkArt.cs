using UnityEngine;

namespace Kage
{
    /// <summary>Oni Bulwark (鬼岩), Tetsugan's Rare rage art. The oni bites down, the ram pins the foe against basalt and the millstone takes the wall apart.</summary>
    public sealed class OniBulwarkArt : RageArt
    {
        public const int Plant = 6, Clamp = 18, Shove = 44, Drive = 58, Wall = 74, Wind = 98, Break = 108, Rubble = 132, Rest = 144, Last = 174;
        internal const int ShoveFrom = 39, DriveFrom = 50, SweepFrom = 85;
        public const int ShoveDamage = 5, DriveDamage = 6, WallDamage = 4, BreakDamage = 16, WaveDamage = 9;
        internal const float Brace = 1.94f, Carry = 2f, ShoveTravel = .6f, ShoveHeight = -.3f, DriveHeight = -.41f;
        const float Margin = 1.2f, WallDepth = 1.85f;

        public override string WeaponId => "tetsugan";
        public override string Name => "Oni Bulwark";
        public override string Kanji => "鬼岩";
        public override string Word => "BEDROCK";
        public override int Total => Last;
        public override string Clip => "OniBulwark";
        public override float BandSeconds => .78f;
        public override bool QuietKnockOut => true;
        protected override bool Strides => false;

        float _start, _stop, _side, _step;
        Vfx.TetsuganBulwark _stone;

        protected override void Begin()
        {
            _side = Side;
            // Reserve the whole run, including the far edge of the wall. Only a cage narrower than the run compresses it.
            float span = StageRight - StageLeft, margin = Mathf.Min(Margin, span * .16f);
            float scale = Mathf.Clamp01((span - 2f * margin) / (Brace + Carry + WallDepth));
            _step = _side * scale;
            float near = (_side > 0f ? StageLeft : -StageRight) + margin + Brace * scale;
            float far = (_side > 0f ? StageRight : -StageLeft) - margin - (Carry + WallDepth) * scale;
            _start = _side * Mathf.Clamp(_side * FoeAt.x, near, Mathf.Max(near, far));
            _stop = _start + Carry * _step;
            float plant = _start - Brace * _step;
            Move(plant, 0f, Plant, ease: Ease.OutQuad);
            if (Mathf.Abs(FoeAt.x - _start) > .001f || FoeAt.y > .05f)
                Lift(0f, Plant, _start, Ease.OutQuad);

            StandIn(0, Plant, "IronGuard", 0f, 4f);
            StandIn(Plant, ShoveFrom - Plant, "IronGuard", 4f, 10.9f);
            StandIn(ShoveFrom, Shove - ShoveFrom, "tetsugan.shove", 0f, 3f);
            StandIn(Shove, DriveFrom - Shove, "tetsugan.shove", 3f, 8.9f);
            StandIn(DriveFrom, Drive - DriveFrom, "tetsugan.drive", 0f, 4f);
            StandIn(Drive, Wall - Drive, "tetsugan.drive", 4f, 6.6f);
            StandIn(Wall, SweepFrom - Wall, "tetsugan.drive", 6.6f, 9.9f);
            StandIn(SweepFrom, Wind - SweepFrom, "tetsugan.sweep", 0f, 2.8f);
            StandIn(Wind, Break - Wind, "tetsugan.sweep", 2.8f, 4f);
            StandIn(Break, Rest - Break, "tetsugan.sweep", 4f, 9.95f);
            StandIn(Rest, Last - Rest, "Idle", 0f, 5.99f);

            Camera(2.18f, plant + .54f * _step, 1.68f, 3f);
            if (V != null)
            {
                _stone = new Vfx.TetsuganBulwark();
                _stone.Build(V, Kage, Look, _step, _stop, Chest.y - FoeAt.y + .02f);
            }
        }

        protected override void Frame(int f)
        {
            switch (f)
            {
                case Plant:
                    Face(_side);
                    Sound("art_tetsugan_plant", SfxKind.Land, .76f);
                    break;
                case Clamp:
                    GameFeel.Shake(.12f);
                    Sound("art_tetsugan_clamp", SfxKind.Block, .84f);
                    break;
                case ShoveFrom:
                    Bind();
                    Move(_start - 1.66f * _step, 0f, Shove - f, ease: Ease.InQuad);
                    Camera(1.82f, _start - .55f * _step, 1.21f, 3f);
                    break;
                case Shove:
                    Blow(ShoveDamage, 4, .22f, Chest + Vector2.up * ShoveHeight);
                    Lift(0f, Drive - f - 1, _start + ShoveTravel * _step, Ease.OutQuad);
                    Sound("art_tetsugan_shove", SfxKind.Hit, .83f);
                    break;
                case DriveFrom:
                    Move(_start + (ShoveTravel - 1.52f) * _step, 0f, Drive - f, ease: Ease.InQuad);
                    break;
                case Drive:
                    Blow(DriveDamage, 5, .32f, Chest + Vector2.up * DriveHeight);
                    Lift(0f, Wall - f, _stop, Ease.Linear);
                    Move(_stop - 1.32f * _step, 0f, Wall - f);
                    Camera(2.07f, _stop - .55f * _step, 1.36f, 2.4f);
                    Sound("art_tetsugan_drive", SfxKind.HitHeavy, .9f);
                    break;
                case Wall:
                    // The last step of Lift is applied just after Frame.
                    Blow(WallDamage, 6, .39f, new Vector2(_stop, Chest.y));
                    GameFeel.Kick(Vector2.left * _side, .11f);
                    Camera(1.92f, _stop, 1.36f, 3f);
                    Sound("art_tetsugan_wall", SfxKind.Thud, .95f);
                    break;
                case SweepFrom:
                    Move(_stop - 1.86f * _step, 0f, Wind - f, ease: Ease.OutQuad);
                    Camera(2.03f, _stop - .69f * _step, 1.33f, 2f);
                    break;
                case Wind:
                    Move(_stop - 1.36f * _step, 0f, Break - f, ease: Ease.InCubic);
                    Sound("art_tetsugan_wind", SfxKind.Whoosh, .83f);
                    break;
                case Break:
                    Camera(2.48f, _stop, 1.51f, 5f);
                    Finish(BreakDamage, new Vector2(9.5f, 2.8f), hitstop: 10, slow: .3f, slowSeconds: .4f, shake: .63f, punch: .11f);
                    BlowAround(_stop, 2.6f, WaveDamage, new Vector2(5f, 2.4f), launch: true);
                    if (GameFeel.reduceFlash) GameFeel.Flash(Look.deep.WithA(.08f), .14f);
                    Sound("art_tetsugan_break", SfxKind.Shatter);
                    break;
                case Rubble:
                    Sound("art_tetsugan_rubble", SfxKind.Land, .59f);
                    break;
                case Rest:
                    Camera(2.1f, _stop - .85f * _step, pace: 1f);
                    break;
            }
        }

        protected override void Draw(float dt, float real)
        {
            if (_stone != null && V != null) _stone.Draw(F, Kage);
        }

        protected override void End(bool cut)
        {
            _stone?.End();
            _stone = null;
        }
    }

    /// <summary>The arena stays visible behind the oni.</summary>
    public sealed class OniBulwarkTint : ArtTint
    {
        public override string WeaponId => "tetsugan";
        protected override float Edges => .56f;
        protected override float Middle => .18f;
        protected override float Light => GameFeel.reduceFlash ? .08f : .1f;
    }
}
