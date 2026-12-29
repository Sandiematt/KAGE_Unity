using System;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The hair or the helmet a sprite Kage wears. It rides the drawn head of whatever drawing is on show, its locks swing about their roots and its tails
    /// hang from it (<see cref="GearCloth"/>). A lock is a spring on its tip in the world, stepped 60 times a second whatever the frame rate is, as
    /// crown() in Tools/kage_combat/dynamics.py moved them: a run, a dash, a landing, a blow and a turn move it by themselves, because the head moves.
    /// It never stretches and never turns further than its own most, so the drawing of a style holds in every pose.
    /// <para>Sway in Tools/hair_art/hairkit.py holds the same sums for the proofs. Change both.</para>
    /// <para>Nothing is allocated after the constructor. Works in edit mode.</para>
    /// </summary>
    public sealed class SpriteHeadAttachment : IDisposable
    {
        const float Tick = 1f / 60f;
        const int MostTicks = 6, SettleTicks = 40;
        const float Teleport = 1.2f, TeleportSpeed = 45f;       // metres in one picture, and metres a second
        const float Wound = 2.5f;                               // times its most: further a lock is not wound up, so it comes back at once
        const int Head = (int)GearBone.Head, Neck = (int)GearBone.Neck;
        // Depths, mm. Hair begins this much nearer than the head, and never lies farther than Clear, where his scarf's tails are. What hangs less than Behind
        // nearer than the head hangs behind them.
        const float Hair = -7.25f, Clear = -7f, Behind = -4.9f, WrapGap = .6f, FurthestBack = 1.3f;

        /// <summary>One lock. Places are (y, z) of cell space for the way he faces: x behind him, y up, millimetres.</summary>
        struct Lock
        {
            public Vector2 tip, arm, side;      // in the head's frame; side is the way the tip goes when the lock turns from behind to up
            public float size, pull, drag, push, most, sweep, gust;
            public float lag, move;             // of the tip along side: behind its place on the head, and gone in the last tick
            public Vector2 was, now;            // its drift after the last two ticks
        }

        public string Id => Model.Id;
        public GearModel Model { get; }
        public GearCloth[] Cloths { get; }
        /// <summary>How far each lock carries what hangs on it by weight 1: (y, z) in the head's frame, millimetres.</summary>
        public Vector4[] Drifts { get; } = new Vector4[GearSpace.MostLocks];

        readonly Lock[] _locks;
        readonly bool[] _behind;                // the tails that hang behind the scarf
        readonly Vector3[] _back = new Vector3[GearSpace.MostBones];
        Vector2 _feet, _at, _blow;              // world mm; the head for the way he faces; metres a second
        float _lean, _facing, _speed, _owed, _time;
        bool _ready;

        SpriteHeadAttachment(GearModel model)
        {
            Model = model;
            Cloths = new GearCloth[model.Cloths.Length];
            _behind = new bool[Cloths.Length];
            for (int i = 0; i < Cloths.Length; i++)
            {
                Cloths[i] = new GearCloth(model.Cloths[i], model.Bind);
                float near = 0f;
                foreach (var point in model.Cloths[i].chains[0]) near = Mathf.Min(near, point.x - model.Bind[Head].x);
                _behind[i] = near >= Behind;
            }
            _locks = new Lock[model.Locks.Length];
            for (int i = 0; i < _locks.Length; i++)
            {
                var from = model.Locks[i];
                var arm = from.tip - from.root;
                float size = Mathf.Max(.1f, arm.magnitude), pull = Mathf.Clamp(from.stiffness * .8f, .01f, .99f);
                ref var l = ref _locks[i];
                l.tip = from.tip;
                l.arm = arm;
                l.size = size;
                l.side = new Vector2(-arm.y, arm.x) / size;
                // The tables are written for 30 steps a second. A steady push bends a lock as far as there, so it shrinks with the pull.
                l.pull = 1f - Mathf.Sqrt(1f - pull);
                l.drag = Mathf.Sqrt(Mathf.Clamp01(from.drag));
                l.push = Mathf.Min(1f, size / 9f) * l.pull / pull;
                (l.most, l.sweep, l.gust) = (from.most, from.sweep, from.gust);
            }
        }

        /// <summary>Null when there is no such hair or helmet for the sprites.</summary>
        internal static SpriteHeadAttachment Load(string id) => GearModel.Head(id) is { } model ? new SpriteHeadAttachment(model) : null;

        /// <summary>The next step finds hair and tails at rest: a new round, a leap to another place.</summary>
        internal void Snap()
        {
            _ready = false;
            foreach (var cloth in Cloths) cloth.Snap();
        }

        /// <summary>A jolt, metres a second in the world: a blow he takes, a landing. It waits while a hit-stop holds him.</summary>
        internal void Blow(Vector2 speed)
        {
            _blow = Vector2.ClampMagnitude(_blow + speed, 12f);
            foreach (var cloth in Cloths) cloth.Blow(speed);
        }

        /// <summary>
        /// Moves locks and tails on by <paramref name="dt"/> seconds of his own time, 0 while a hit-stop holds him. True when their picture has changed.
        /// It may move the head in <paramref name="on"/> a little farther from the camera, and the piece is to be drawn there.
        /// </summary>
        internal bool Step(in GearCarry on, float dt)
        {
            // Bent over, as in a roll, his head comes nearer than his neck, and the hair with it. It steps back behind the scarf's wrap then.
            var head = on.place[Head];
            head.x += Mathf.Max(0f, Mathf.Min(Mathf.Min(on.place[Neck].x - head.x - WrapGap, FurthestBack), Clear - Hair - head.x));
            on.place[Head] = head;
            bool moved = Swing(on, dt);

            // The scarf's tails are drawn at one depth wherever his head goes, so what hangs behind them doesn't come forward with it.
            Array.Copy(on.place, _back, _back.Length);
            _back[Head].x = Mathf.Max(0f, head.x);
            var back = on;
            back.place = _back;
            for (int i = 0; i < Cloths.Length; i++) moved |= Cloths[i].Step(dt, _behind[i] ? back : on);
            return moved;
        }

        bool Swing(in GearCarry on, float dt)
        {
            if (_locks.Length == 0) return false;
            var feet = on.feet * on.metre;
            float facing = on.facing < 0f ? -1f : 1f, gone = (feet - _feet).magnitude;
            if (!_ready || dt > .5f || (gone > Teleport * on.metre && gone > TeleportSpeed * on.metre * dt)) Settle(feet, facing, on);
            else
            {
                if (facing != _facing) Turn(facing);
                float before = _owed;
                _owed = Mathf.Min(_owed + Mathf.Max(0f, dt), MostTicks * Tick + .5f * Tick);
                int ticks = (int)(_owed / Tick);
                for (int k = 0; k < ticks; k++)
                    Advance(Vector2.Lerp(_feet, feet, ((k + 1) * Tick - before) / Mathf.Max(1e-5f, dt)), on);
                _owed -= ticks * Tick;
            }
            _feet = feet;

            // A quarter of a pixel of a sheet is not worth another picture.
            float part = Mathf.Clamp01(_owed / Tick);
            bool moved = false;
            for (int i = 0; i < _locks.Length && !moved; i++)
                moved = ((Vector4)Vector2.LerpUnclamped(_locks[i].was, _locks[i].now, part) - Drifts[i]).sqrMagnitude > GearSpace.Unseen;
            if (moved)
                for (int i = 0; i < _locks.Length; i++) Drifts[i] = Vector2.LerpUnclamped(_locks[i].was, _locks[i].now, part);
            return moved;
        }

        void Settle(Vector2 feet, float facing, in GearCarry on)
        {
            (_facing, _speed, _owed, _blow) = (facing, 0f, 0f, Vector2.zero);
            (_at, _lean) = Seen(feet, on);
            for (int i = 0; i < _locks.Length; i++) _locks[i].lag = _locks[i].move = 0f;
            for (int k = 0; k < SettleTicks; k++) Advance(feet, on);
            _ready = true;
        }

        /// <summary>
        /// He has turned round in one picture. The tips are still where they were in the world, on his other side, so every lock starts wound up towards that
        /// side and swings through.
        /// </summary>
        void Turn(float facing)
        {
            for (int i = 0; i < _locks.Length; i++)
            {
                ref var l = ref _locks[i];
                Vector2 side = Turned(l.side, _lean), tip = Turned(l.tip, _lean);
                float mirrored = side.y * side.y - side.x * side.x;
                l.lag = l.lag * mirrored - 2f * tip.x * side.x;
                l.move *= mirrored;
            }
            _at.x = -_at.x;
            _speed = -_speed;
            _facing = facing;
        }

        /// <summary>The head of the drawing on show, for the way he faces: its place, and its lean in radians.</summary>
        (Vector2, float) Seen(Vector2 feet, in GearCarry on) =>
            (new Vector2(on.place[Head].y - feet.x * _facing, on.place[Head].z + feet.y), GearSpace.Lean(on.turn[Head]) * Mathf.Deg2Rad);

        /// <summary>From the head's frame into the picture for a head that leans, positive from ahead to up.</summary>
        static Vector2 Turned(Vector2 v, float lean)
        {
            float cos = Mathf.Cos(lean), sin = Mathf.Sin(lean);
            return new Vector2(v.x * cos + v.y * sin, v.y * cos - v.x * sin);
        }

        void Advance(Vector2 feet, in GearCarry on)
        {
            _time += Tick;
            float frame = _time * 30f;
            // A drawing may move the head by centimetres from one tick to the next: half of it now, half of the rest then.
            var (at, lean) = Seen(feet, on);
            at = Vector2.Lerp(_at, at, .5f);
            lean = _lean + Mathf.DeltaAngle(_lean * Mathf.Rad2Deg, lean * Mathf.Rad2Deg) * Mathf.Deg2Rad * .5f;
            var gone = at - _at;
            // Millimetres ahead in a thirtieth of a second x .19, as advance() of costume.py counts his speed, and the wind he meets on top.
            _speed = Mathf.Lerp(_speed, Mathf.Clamp(-gone.x * .38f, -1.5f, 1.5f), .245f);
            float rush = Mathf.Clamp(_speed - on.air.x * _facing * on.metre / 30f * .19f, -1.5f, 1.5f), fast = Mathf.Clamp(rush * 1.4f, -.4f, 1f), laid = Mathf.Max(0f, fast);
            float wind = Mathf.Sin(frame * .21f) + .4f * Mathf.Sin(frame * .49f);
            var kick = new Vector2(-_blow.x * _facing, _blow.y) * (on.metre * Tick);
            _blow = Vector2.zero;
            for (int i = 0; i < _locks.Length; i++)
            {
                ref var l = ref _locks[i];
                var side = Turned(l.side, lean);
                // The tip's own place went this far along the way it can swing; the lock stays behind by as much.
                l.lag -= Vector2.Dot(gone + Turned(l.tip, lean) - Turned(l.tip, _lean), side);
                float gust = (.34f * wind + .3f * Mathf.Sin(frame * .29f + i * .7f)) * l.gust;
                var force = new Vector2(rush * .55f, gust * .8f + Mathf.Abs(rush) * .45f) * l.push + kick;
                l.move = l.move * l.drag - l.lag * l.pull + Vector2.Dot(force, side);
                l.lag += l.move;
                float most = l.most + (l.sweep > 0f ? .17f * laid : 0f), wound = Wound * most * l.size;
                l.lag = Mathf.Clamp(l.lag, -wound, wound);

                float angle = l.lag / l.size + Mathf.Atan2(-l.arm.y, l.arm.x) * l.sweep * fast;
                angle = most > 0f ? most * (float)Math.Tanh(angle / most) : 0f;
                l.was = l.now;
                l.now = l.side * (angle * l.size) + l.arm * (l.sweep > 0f ? .05f * laid : 0f);
            }
            (_at, _lean) = (at, lean);
        }

        public void Dispose() { foreach (var cloth in Cloths) cloth.Dispose(); }
    }
}
