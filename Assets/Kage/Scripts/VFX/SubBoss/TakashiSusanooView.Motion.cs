using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// How the giant moves. For each of the nine moves there is a row of stances on the frames of the move sheet (Tools/kage_combat/characters/takashi_contract.py, "susanoo"), read by his move clock, so the
    /// frame on which a hand or the blade is where it strikes is the frame its hazard strikes on, also at his speed of this phase, in a slowed world and in a hit-stop, which holds both. In between it breathes,
    /// looms over whoever comes near, walks with him and flinches. Hair, flames and shoulder plates lag behind all of that on springs.
    /// <para>
    /// A stance says where the two wrists are, in metres from the point of the deck under him with ahead as plus, and the arms are laid to them (<see cref="Arm"/>). An arm that does not reach slides in its
    /// shoulder, under the plate, and then grows a little: a fist that comes at the lane comes nearer to whoever looks, too.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(-5)]       // before the effects are built on its hands and its blade (Vfx.LateUpdate)
    public sealed partial class TakashiSusanooView
    {
        // ---------------------------------------------------------------- a stance
        struct Stance
        {
            /// <summary>The breast moved by, metres, and how far it leans ahead and the head bows, degrees.</summary>
            public float x, y, lean, head;
            /// <summary>The wrists.</summary>
            public Vector2 near, far;
            /// <summary>The great blade, degrees over level, 90 straight up; the far hand, degrees from how it was drawn, up with a plus.</summary>
            public float blade, palm;

            public static Stance Lerp(in Stance a, in Stance b, float t) => new()
            {
                x = Mathf.LerpUnclamped(a.x, b.x, t), y = Mathf.LerpUnclamped(a.y, b.y, t), lean = Mathf.LerpUnclamped(a.lean, b.lean, t), head = Mathf.LerpUnclamped(a.head, b.head, t),
                near = Vector2.LerpUnclamped(a.near, b.near, t), far = Vector2.LerpUnclamped(a.far, b.far, t), blade = Mathf.LerpUnclamped(a.blade, b.blade, t), palm = Mathf.LerpUnclamped(a.palm, b.palm, t),
            };
        }

        readonly struct Beat
        {
            public readonly int frame;
            public readonly Stance stance;
            public readonly Ease ease;
            public Beat(int frame, Stance stance, Ease ease = Ease.InOutQuad) => (this.frame, this.stance, this.ease) = (frame, stance, ease);
        }

        static Stance S(float x, float y, float lean, float head, float nx, float ny, float blade, float fx, float fy, float palm = 0f) =>
            new() { x = x, y = y, lean = lean, head = head, near = new Vector2(nx, ny), far = new Vector2(fx, fy), blade = blade, palm = palm };

        /// <summary>It stoops over the two of them, so that its face is in the picture and looks at Kage: the blade up behind it, the fist hanging before him.</summary>
        static readonly Stance Rest = S(.22f, -.40f, 10f, 9f, -3.55f, 1.95f, 99f, 2.45f, 1.50f);
        /// <summary>A great blow was turned aside: the arm that struck is flung up and back, and the whole trunk after it.</summary>
        static readonly Stance Recoil = S(-.85f, .05f, -15f, -14f, -4.30f, 3.10f, 122f, 1.15f, 4.10f, 64f);
        static readonly Stance Slumped = S(.25f, -.75f, 19f, 20f, -3.10f, 1.35f, 64f, 1.95f, .75f, -20f);

        static readonly Dictionary<string, Beat[]> Moves = new()
        {
            [TakashiAbilities.Awakening] = new[]
            {
                new Beat(62, S(0f, .35f, -15f, -18f, -4.35f, 4.80f, 126f, 3.55f, 5.00f, 62f)), new Beat(100, S(0f, .42f, -17f, -21f, -4.45f, 5.00f, 130f, 3.70f, 5.20f, 66f)),
                new Beat(118, S(.15f, -.12f, 9f, 8f, -3.70f, 2.05f, 96f, 2.60f, 1.60f)), new Beat(132, Rest),
            },
            [TakashiAbilities.SovereignPressure] = new[]
            {
                new Beat(0, Rest), new Beat(20, S(.10f, -.35f, 13f, 12f, -2.90f, 2.20f, 98f, 1.35f, 2.35f, 30f)), new Beat(30, S(.14f, -.46f, 16f, 15f, -2.70f, 2.10f, 96f, 1.20f, 2.25f, 34f)),
                new Beat(34, S(0f, .30f, -13f, -14f, -4.55f, 3.90f, 128f, 3.50f, 4.05f, 52f), Ease.InCubic), new Beat(44, S(0f, .36f, -15f, -16f, -4.60f, 4.05f, 131f, 3.62f, 4.20f, 54f), Ease.OutQuad),
                new Beat(60, S(.05f, -.10f, 5f, 4f, -3.90f, 2.20f, 98f, 2.40f, 1.70f)), new Beat(88, Rest),
            },
            [TakashiAbilities.Tsunami] = new[]
            {
                new Beat(0, Rest), new Beat(6, S(.06f, -.20f, 5f, 6f, -3.00f, 2.25f, 100f, 2.30f, 1.90f)), new Beat(28, S(-.35f, -.05f, -7f, 5f, -1.80f, 2.50f, 101f, 2.95f, 2.70f, 30f)),
                new Beat(46, S(-.50f, -.08f, -10f, 7f, -1.85f, 2.35f, 106f, 3.15f, 2.95f, 36f)), new Beat(50, S(-.62f, -.14f, -12f, 9f, -2.10f, 2.20f, 115f, 3.20f, 2.90f, 36f)),
                new Beat(54, S(.85f, -.20f, 13f, -2f, -.40f, 2.55f, 7f, 1.10f, 2.60f, 10f), Ease.InQuad), new Beat(58, S(1.15f, -.34f, 18f, 0f, -.05f, 1.75f, -12f, .55f, 2.70f, 0f), Ease.Linear),
                new Beat(64, S(1.22f, -.42f, 20f, 3f, .10f, 1.45f, -15f, .30f, 2.75f, -6f), Ease.OutQuad), new Beat(70, S(1.12f, -.40f, 19f, 4f, .00f, 1.45f, -14f, .40f, 2.60f, -6f)),
                new Beat(94, S(1.00f, -.44f, 18f, 9f, -.10f, 1.40f, -13f, .60f, 2.20f, -6f)), new Beat(112, S(.35f, -.10f, 6f, 2f, -3.30f, 2.20f, 62f, 1.90f, 1.90f)), new Beat(128, Rest),
            },
            [TakashiAbilities.TitanGauntlet] = new[]
            {
                new Beat(0, Rest), new Beat(14, S(-.20f, 0f, -5f, 2f, -4.00f, 2.55f, 106f, 1.00f, 2.90f, 24f)), new Beat(33, S(-.55f, .06f, -12f, 3f, -3.80f, 2.80f, 110f, -.35f, 3.35f, 40f)),
                new Beat(37, S(-.50f, .02f, -12f, 2f, -3.85f, 2.85f, 112f, -.55f, 3.25f, 40f), Ease.Linear), new Beat(40, S(.95f, -.26f, 15f, -4f, -4.05f, 3.10f, 122f, 3.70f, 1.20f, 36f), Ease.InQuad),
                new Beat(44, S(1.20f, -.34f, 18f, -2f, -4.05f, 3.20f, 126f, 4.00f, 1.12f, 34f), Ease.OutExpo), new Beat(66, S(1.05f, -.32f, 16f, 3f, -4.00f, 2.90f, 118f, 3.80f, 1.05f, 30f)),
                new Beat(92, S(.30f, -.08f, 4f, 2f, -4.05f, 2.40f, 104f, 2.50f, 1.75f, 6f)), new Beat(112, Rest),
            },
            [TakashiAbilities.HeavenSplitter] = new[]
            {
                new Beat(0, Rest), new Beat(12, S(.10f, -.70f, 12f, 10f, -3.60f, 1.70f, 92f, 2.00f, 1.15f)), new Beat(18, S(.10f, -.85f, 14f, 8f, -3.50f, 1.60f, 90f, 1.90f, 1.05f)),
                new Beat(28, S(0f, .10f, -4f, -10f, -2.40f, 5.30f, 100f, 1.60f, 5.10f, 70f), Ease.OutQuad), new Beat(40, S(-.10f, .22f, -13f, -6f, -1.60f, 6.10f, 138f, .55f, 6.00f, 96f)),
                new Beat(50, S(-.14f, .24f, -16f, 4f, -1.70f, 6.15f, 152f, .30f, 6.05f, 100f)), new Beat(60, S(.95f, -.62f, 21f, 8f, .00f, 1.62f, -17f, 1.35f, 1.35f, 0f), Ease.InCubic),
                new Beat(64, S(1.02f, -.72f, 23f, 11f, .05f, 1.52f, -17f, 1.40f, 1.20f, 0f), Ease.OutQuad), new Beat(106, S(.95f, -.68f, 21f, 15f, .00f, 1.50f, -17f, 1.38f, 1.15f, 0f)),
                new Beat(128, S(.40f, -.20f, 8f, 6f, -2.40f, 2.10f, 58f, 1.90f, 1.50f)), new Beat(152, Rest),
            },
            [TakashiAbilities.EclipseBeam] = new[]
            {
                new Beat(0, Rest), new Beat(8, S(.05f, -.22f, 4f, 7f, -4.15f, 3.00f, 112f, 2.80f, 2.60f, 20f)), new Beat(34, S(-.10f, -.10f, -3f, 5f, -4.55f, 4.60f, 124f, 3.60f, 4.80f, 56f)),
                new Beat(58, S(-.20f, -.02f, -7f, 7f, -4.65f, 4.95f, 130f, 3.75f, 5.10f, 62f)), new Beat(62, S(.60f, -.34f, 14f, 2f, -1.55f, 1.95f, 74f, 2.55f, 1.45f, 24f), Ease.InQuad),
                new Beat(76, S(.66f, -.38f, 15f, 3f, -1.50f, 1.90f, 72f, 2.62f, 1.40f, 26f), Ease.OutQuad), new Beat(104, S(.45f, -.46f, 14f, 14f, -2.60f, 1.70f, 78f, 2.10f, 1.25f)), new Beat(140, Rest),
            },
            [TakashiAbilities.TitanGrasp] = new[]
            {
                new Beat(0, Rest), new Beat(12, S(-.10f, .04f, -4f, 2f, -4.05f, 2.50f, 106f, 2.50f, 3.30f, 34f)), new Beat(28, S(-.25f, .10f, -8f, 6f, -4.00f, 2.60f, 108f, 2.55f, 4.60f, 48f)),
                new Beat(32, S(-.28f, .10f, -9f, 7f, -4.00f, 2.60f, 109f, 2.50f, 4.75f, 50f)), new Beat(36, S(.55f, -.28f, 13f, 6f, -4.00f, 2.60f, 112f, 1.95f, 1.45f, 8f), Ease.InQuad),
                new Beat(42, S(.60f, -.32f, 14f, 8f, -4.00f, 2.55f, 112f, 2.00f, 1.30f, 2f), Ease.OutQuad), new Beat(72, S(.45f, -.30f, 11f, 12f, -4.00f, 2.40f, 106f, 1.90f, 1.35f)), new Beat(118, Rest),
            },
            [TakashiAbilities.ColossalTrap] = new[]
            {
                new Beat(0, Rest), new Beat(12, S(-.10f, .06f, -5f, 4f, -4.05f, 2.45f, 105f, 1.90f, 4.60f, 40f)), new Beat(28, S(-.18f, .16f, -9f, 10f, -4.05f, 2.50f, 107f, 1.35f, 5.95f, 30f)),
                new Beat(34, S(-.20f, .20f, -11f, 12f, -4.05f, 2.50f, 108f, 1.20f, 6.15f, 26f)), new Beat(38, S(.30f, -.50f, 15f, 17f, -4.00f, 2.60f, 112f, .85f, 1.35f, -42f), Ease.InQuad),
                new Beat(43, S(.34f, -.60f, 17f, 19f, -4.00f, 2.60f, 113f, .85f, 1.05f, -44f), Ease.OutExpo), new Beat(68, S(.30f, -.54f, 15f, 16f, -4.00f, 2.50f, 109f, .90f, 1.05f, -40f)), new Beat(104, Rest),
            },
            [TakashiAbilities.TitanSwipe] = new[]
            {
                new Beat(0, Rest), new Beat(14, S(-.15f, .06f, -6f, 2f, -3.90f, 2.90f, 104f, 3.20f, 4.10f, 50f)), new Beat(27, S(-.25f, .10f, -9f, 3f, -3.80f, 3.10f, 106f, 3.60f, 4.55f, 58f)),
                new Beat(32, S(.55f, -.18f, 11f, 2f, -4.05f, 3.20f, 112f, 3.55f, 1.55f, 6f), Ease.InQuad), new Beat(37, S(.35f, -.24f, 9f, 5f, -4.25f, 3.60f, 118f, 1.10f, 1.20f, -52f), Ease.OutQuad),
                new Beat(54, S(-.10f, .02f, -7f, 4f, -4.45f, 4.15f, 126f, .90f, 2.10f, -30f)), new Beat(58, S(1.60f, -.38f, 20f, -2f, .95f, 1.45f, 100f, 1.10f, 2.60f, 0f), Ease.InQuad),
                new Beat(63, S(1.85f, -.46f, 23f, 0f, 2.05f, 1.35f, 106f, 1.00f, 2.70f, 0f), Ease.OutQuad), new Beat(74, S(1.45f, -.38f, 18f, 5f, .80f, 1.30f, 104f, 1.20f, 2.30f)), new Beat(104, Rest),
            },
        };

        /// <summary>The frames of a move on which something of its hits: the whole figure shudders after each.</summary>
        static readonly Dictionary<string, int[]> Strikes = new()
        {
            [TakashiAbilities.SovereignPressure] = new[] { 34 }, [TakashiAbilities.Tsunami] = new[] { 54 }, [TakashiAbilities.TitanGauntlet] = new[] { 40 }, [TakashiAbilities.HeavenSplitter] = new[] { 60 },
            [TakashiAbilities.EclipseBeam] = new[] { 62 }, [TakashiAbilities.TitanGrasp] = new[] { 36, 100 }, [TakashiAbilities.ColossalTrap] = new[] { 38 }, [TakashiAbilities.TitanSwipe] = new[] { 32, 58 },
            [TakashiAbilities.Awakening] = new[] { 62 },
        };

        // ---------------------------------------------------------------- what is going to strike
        /// <summary>A part of the giant that a blow comes from.</summary>
        internal enum Limb_ { Trunk, Near, Far, Blade }

        /// <summary>For each move what strikes, from the frame it is drawn back to the one it strikes on, and a little after: until then the rest of the giant stands in the shade.</summary>
        static readonly Dictionary<string, (Limb_ limb, int from, int at)[]> Tells = new()
        {
            [TakashiAbilities.Tsunami] = new[] { (Limb_.Blade, 8, 54) }, [TakashiAbilities.TitanGauntlet] = new[] { (Limb_.Far, 12, 40) }, [TakashiAbilities.HeavenSplitter] = new[] { (Limb_.Blade, 20, 60) },
            [TakashiAbilities.TitanGrasp] = new[] { (Limb_.Far, 8, 36) }, [TakashiAbilities.ColossalTrap] = new[] { (Limb_.Far, 10, 38) }, [TakashiAbilities.TitanSwipe] = new[] { (Limb_.Far, 8, 32), (Limb_.Near, 40, 58) },
            [TakashiAbilities.SovereignPressure] = new[] { (Limb_.Trunk, 12, 34) }, [TakashiAbilities.EclipseBeam] = new[] { (Limb_.Trunk, 20, 62) },
        };
        /// <summary>How dark the rest of it gets.</summary>
        const float Shade = .50f;
        const int After = 9;

        Limb_ _aims;
        float _held, _shade;
        Vector2 _handWas, _tipWas;

        /// <summary>What it is about to strike with, and how far it has drawn that back: 0 as it begins to 1 as it comes, and down again after.</summary>
        internal (Limb_ limb, float held) Aims => (_aims, _held);
        /// <summary>Metres the fire on its fist and on its blade is left behind, and how its flames are blown.</summary>
        internal Vector2 HandLag { get; private set; }
        internal Vector2 BladeLag { get; private set; }
        internal float Blown => _fire.x;
        internal float Veil => _veil;
        /// <summary>The upper edges of its two shoulder plates, from the outer end in.</summary>
        internal (Vector2, Vector2) NearPlate => _drawn == null ? (default, default) : (_plateR.TransformPoint(new Vector3(-.95f, -.20f)), _plateR.TransformPoint(new Vector3(.62f, .22f)));
        internal (Vector2, Vector2) FarPlate => _drawn == null ? (default, default) : (_plateL.TransformPoint(new Vector3(.52f, -.20f)), _plateL.TransformPoint(new Vector3(-.35f, .05f)));

        float Lit(Limb_ limb) => _shade <= 0f || limb == _aims || _aims == Limb_.Blade && limb == Limb_.Near ? 1f : 1f - (1f - Shade) * _shade;

        void Aim(float dt)
        {
            float held = 0f;
            if (_f.IsAttacking && Tells.TryGetValue(_f.move.id, out var tells) && !(_f.move.id == TakashiAbilities.ColossalTrap && _watch.CalledOff))
                foreach (var (limb, from, at) in tells)
                {
                    float t = _f.MoveTime;
                    if (t < from || t >= at + After) continue;
                    _aims = limb;
                    held = t < at ? Mathf.Clamp01((t - from) / (at - from)) : 1f - (t - at) / After;
                }
            _held = held;
            float was = _shade;
            _shade = Mathf.MoveTowards(_shade, held > 0f ? Mathf.Clamp01(held * 2.6f) : 0f, dt * 6f);
            if (_shade != was) Dress();
            if (dt <= 0f) return;
            Vector2 hand = _aims == Limb_.Near ? NearHand : FarHand, tip = AlongBlade(.8f);
            float ease = 1f - Mathf.Exp(-12f * dt);
            HandLag = Vector2.Lerp(HandLag, Vector2.ClampMagnitude((_handWas - hand) / dt * .05f, 1.6f), ease);
            BladeLag = Vector2.Lerp(BladeLag, Vector2.ClampMagnitude((_tipWas - tip) / dt * .035f, 1.8f), ease);
            (_handWas, _tipWas) = (hand, tip);
        }

        static Stance Read(Beat[] beats, float frame)
        {
            if (frame <= beats[0].frame) return beats[0].stance;
            for (int i = 1; i < beats.Length; i++)
            {
                if (frame >= beats[i].frame) continue;
                var (a, b) = (beats[i - 1], beats[i]);
                return Stance.Lerp(a.stance, b.stance, KMath.Apply(b.ease, (frame - a.frame) / (b.frame - a.frame)));
            }
            return beats[^1].stance;
        }

        // ---------------------------------------------------------------- what hangs on it
        struct Spring
        {
            public float x, v;
            public void Step(float to, float stiff, float drag, float dt)
            {
                for (int i = 0; i < 2; i++)
                {
                    v += (stiff * (to - x) - drag * v) * dt * .5f;
                    x += v * dt * .5f;
                }
            }
        }

        // ---------------------------------------------------------------- whose it is
        Fighter _f;
        TitanWatch _watch;
        bool _out;                              // it is to be seen at all
        Transform _chest, _neck, _hair, _skirt, _plateR, _plateL;
        Vector3 _chestRest, _neckRest, _hairRest, _skirtRest;
        float _clock, _blend = 1f, _flash, _jolt, _thrown, _back, _shudder, _gait, _lastX, _speed, _retry;
        Vector2 _joltWay;
        int _jolts;
        object _source;
        Stance _from, _shown;
        Spring _hairSwing, _plates, _fire, _lift;
        float _lastLean, _lastMove;
        readonly Limb _near = new(), _far = new();

        sealed class Limb
        {
            public Transform shoulder, elbow, wrist;
            public Vector3 rest;                // the shoulder in the breast
            public float upper, fore, upperAt, foreAt;      // metres, and the way each was drawn, degrees
        }

        /// <summary>Metres from its fist to the point of the great blade.</summary>
        const float Blade = 5.06f;
        const float Rad = Mathf.Rad2Deg;

        /// <summary>The figure of one Takashi, on the stage beside him. It is empty until its atlas is in.</summary>
        internal static TakashiSusanooView For(Fighter f, TitanWatch watch)
        {
            var go = new GameObject("Takashi's Susanoo");
            go.transform.SetParent(f.transform.parent, false);
            var view = go.AddComponent<TakashiSusanooView>();
            (view._f, view._watch, view._lastX) = (f, watch, f.Pos.x);
            view._shown = view._from = Rest;
            view.frontFill = .26f;             // light, and not lacquer: he is to be seen in it
            SusanooArt.Hold();
            view.Fetch();
            return view;
        }

        void Fetch()
        {
            if (_drawn != null || !SusanooArt.Ready(out var picture, out var places)) return;
            Build(picture, places, null);
        }

        internal bool Visible => _out && _drawn != null;

        void Measure()
        {
            (_chest, _neck, _hair, _skirt, _plateR, _plateL) = (Bone("ChestCore"), Bone("Neck"), Bone("Hair"), Bone("Skirt"), Bone("PauldronR"), Bone("PauldronL"));
            (_chestRest, _neckRest, _hairRest, _skirtRest) = (_chest.localPosition, _neck.localPosition, _hair.localPosition, _skirt.localPosition);
            void Take(Limb l, string side)
            {
                (l.shoulder, l.elbow, l.wrist) = (Bone("Shoulder" + side), Bone("Elbow" + side), Bone("Wrist" + side));
                l.rest = l.shoulder.localPosition;
                Vector2 a = l.elbow.localPosition, b = l.wrist.localPosition;
                (l.upper, l.fore, l.upperAt, l.foreAt) = (a.magnitude, b.magnitude, KMath.Ang(a), KMath.Ang(b));
            }
            Take(_near, "R");
            Take(_far, "L");
        }

        // ---------------------------------------------------------------- places on it, in the world, for the effects
        /// <summary>A place along the great blade, 0 at the fist to 1 at the point. Without a figure, where it would be.</summary>
        internal Vector2 AlongBlade(float u) => World(_shown.near + KMath.Dir(_shown.blade) * (Blade * u));
        /// <summary>The same at any frame of a move that has the blade in it, however few of them were drawn on its way: what the wave behind a swing is laid along.</summary>
        internal Vector2 BladeOf(string move, float frame, float u)
        {
            if (!Moves.TryGetValue(move, out var beats)) return AlongBlade(u);
            var s = Read(beats, frame);
            AboveDeck(ref s);
            var at = World(s.near + KMath.Dir(s.blade) * (Blade * u));
            if (move == TakashiAbilities.HeavenSplitter) at.y += TakashiAbilities.LeapHeight(frame) - (_f.Pos.y - _f.Floor);
            return at;
        }
        /// <summary>Where a hand is at a frame of a move.</summary>
        internal Vector2 HandOf(string move, float frame, bool far)
        {
            if (!Moves.TryGetValue(move, out var beats)) return far ? FarHand : NearHand;
            var s = Read(beats, frame);
            return World(far ? s.far + KMath.Dir(s.palm - 36f) * .62f : s.near + new Vector2(.55f, -.1f));
        }
        /// <summary>How far the point of its blade and its hands go, now and in the next half second of the blow it is in: metres behind him, ahead of him, and over the floor.</summary>
        internal void Reach(out float behind, out float ahead, out float top)
        {
            float b = 0f, a = 0f, t = 0f;
            void See(Vector2 at)
            {
                float x = (at.x - _f.Pos.x) * (_f.facing >= 0f ? 1f : -1f);
                (b, a, t) = (Mathf.Max(b, -x), Mathf.Max(a, x), Mathf.Max(t, at.y - _f.Floor));
            }
            See(AlongBlade(1f));
            See(NearHand);
            See(FarHand);
            if (_f.IsAttacking && Moves.ContainsKey(_f.move.id))
                for (float on = 9f; on <= 27f; on += 9f)
                {
                    See(BladeOf(_f.move.id, _f.MoveTime + on, 1f));
                    See(HandOf(_f.move.id, _f.MoveTime + on, true));
                }
            (behind, ahead, top) = (b, a, t);
        }
        internal Vector2 NearHand => World(_shown.near);
        /// <summary>The middle of the far hand: the wrist is where it is held.</summary>
        internal Vector2 FarHand => World(_shown.far + KMath.Dir(_shown.palm - 36f) * .62f);
        /// <summary>The black sun on its breast.</summary>
        internal Vector2 CoreAt => _drawn != null ? (Vector2)_chest.TransformPoint(new Vector3(.20f, .30f)) : World(new Vector2(.28f + _shown.x, 3.9f + _shown.y));
        internal Vector2 EyesAt => _drawn != null ? (Vector2)_neck.TransformPoint(new Vector3(.42f, .68f)) : World(new Vector2(.35f, 5.3f));
        internal Vector2 World(Vector2 at) => (Vector2)transform.position + new Vector2(at.x * (_f != null ? _f.facing : 1f), at.y);
        /// <summary>From a place on its breast, in metres of the figure that looks to the right.</summary>
        internal Vector2 OnChest(Vector2 at) => _drawn != null ? (Vector2)_chest.TransformPoint(at) : World(at + new Vector2(0f, 3.6f));
        internal Vector2 OnFarArm(Vector2 at) => _drawn != null ? (Vector2)_far.elbow.TransformPoint(at) : FarHand;
        internal Vector2 OnBlade(Vector2 at) => World(_shown.near + KMath.Rot(at, _shown.blade));
        internal int OrderBehind => _baseOrder - 6;

        // ---------------------------------------------------------------- once a frame of the screen
        void LateUpdate() => Tick(Time.deltaTime);

        internal void Tick(float dt)
        {
            if (_f == null || _f.rig == null) { MeshKit.DestroySafe(gameObject); return; }
            using var voice = Vfx.As(_f);
            if (_drawn == null && (_retry -= Mathf.Max(dt, .001f)) <= 0f) { _retry = .5f; Fetch(); }

            _clock += dt;
            float x = _f.transform.position.x, step = (x - _lastX) * _f.facing;
            _lastX = x;
            if (dt > 0f) _speed = Mathf.Lerp(_speed, Mathf.Clamp(step / dt, -14f, 14f), 1f - Mathf.Exp(-12f * dt));
            _gait += Mathf.Abs(step);
            transform.position = new Vector3(x, _f.transform.position.y, 0f);
            transform.localScale = new Vector3(_f.facing >= 0f ? 1f : -1f, 1f, 1f);

            var want = Wanted(out object source);
            if (!Equals(source, _source)) (_source, _from, _blend) = (source, _shown, 0f);
            _blend = Mathf.Min(1f, _blend + dt * 60f / (source is string ? 8f : 15f));
            _shown = Stance.Lerp(_from, want, KMath.Smooth01(_blend));
            _thrown = Mathf.Max(0f, _thrown - dt * 2.4f);
            _back = Mathf.MoveTowards(_back, _thrown > .35f ? 1f : 0f, dt * (_thrown > .35f ? 13f : 3.2f));
            if (_back > 0f) _shown = Stance.Lerp(_shown, Recoil, KMath.Smooth01(_back));
            AboveDeck(ref _shown);

            if (_watch.Jolts != _jolts)
            {
                _jolts = _watch.Jolts;
                (_jolt, _flash, _thrown) = (1f, Mathf.Max(_flash, .42f), 1f);
                _joltWay = new Vector2(-1f, .35f);
            }
            _jolt *= Mathf.Exp(-6.5f * dt);
            _shudder *= Mathf.Exp(-8f * dt);
            _flash = Mathf.Max(0f, _flash - dt * 3.2f);
            Struck();

            bool is_ = _watch.Now is TitanWatch.State.Stands or TitanWatch.State.Falls;
            if (_drawn == null) { _out = is_; return; }
            if (is_ != _out) { _out = is_; if (is_) _flash = 1f; Dress(); }
            if (!_out) return;
            if (HisOrder != _baseOrder || UnderOrder != _underOrder) Sort();
            Hands();
            Thin(dt);
            Aim(dt);
            Lay(dt);
            Gather();
            _paint.SetVector(DeckId, new Vector4(_f.Floor - .02f, .38f));
            _paint.SetFloat(MeshKit.PropFlash, Mathf.Clamp01(_flash) * .92f);
            _paint.SetColor(MeshKit.PropFlashColor, Vfx.Violet(FlashGold));
        }

        static readonly Color FlashGold = new(1f, .93f, .68f, 1f);
        static readonly int DeckId = Shader.PropertyToID("_Deck");
        float _struckAt;
        string _struckIn;

        /// <summary>The weight of a blow comes back up its arm.</summary>
        void Struck()
        {
            string id = _f.IsAttacking ? _f.move.id : null;
            float now = id != null ? _f.MoveTime : 0f;
            if (id != null && Strikes.TryGetValue(id, out var frames))
                foreach (int at in frames)
                    if (now >= at && (_struckIn != id || _struckAt < at) && now < at + 4 && !(id == TakashiAbilities.ColossalTrap && _watch.CalledOff) && !(at == 100 && !_f.move.isThrow)) _shudder = 1f;
            (_struckIn, _struckAt) = (id, now);
        }

        /// <summary>What it does now, and a name for it: when the name changes the figure flows over from where it is.</summary>
        Stance Wanted(out object source)
        {
            bool slumps = _f.GuardBroken || _f.state is FState.Down or FState.KO or FState.Launched || _watch.Now == TitanWatch.State.Falls || _f.state == FState.Hitstun && _f.StunLeft > 34;
            if (slumps && !_f.IsAttacking) { source = 1; var s = Slumped; s.y += .05f * Mathf.Sin(_clock * 9f); s.head += 2f * Mathf.Sin(_clock * 5f); return s; }
            if (_f.state == FState.Hitstun)
            {
                source = 2;
                var s = Idle();
                float k = Mathf.Exp(-_f.stateFrame * .09f);
                (s.x, s.lean, s.head) = (s.x - .38f * k, s.lean - 9f * k, s.head - 12f * k);
                s.far += new Vector2(-.25f, .35f) * k;
                s.blade += 7f * k;
                return s;
            }
            if (_f.IsAttacking && Moves.TryGetValue(_f.move.id, out var beats))
            {
                if (_f.move.id == TakashiAbilities.ColossalTrap && _watch.CalledOff) { source = 3; return Idle(); }
                source = _f.move.id;
                var s = Read(beats, _f.MoveTime);
                if (_f.move.isThrow && _f.opponent is { state: FState.Thrown } held) Holds(ref s, held);
                Trembles(ref s);
                return s;
            }
            source = 0;
            return Idle();
        }

        /// <summary>Kage is in the far hand, and it goes where he goes.</summary>
        void Holds(ref Stance s, Fighter held)
        {
            float up = held.Pos.y - _f.Floor, t = _f.MoveTime;
            s.far = new Vector2((held.Pos.x - _f.Pos.x) * _f.facing - .42f, up + 1.28f);
            s.palm = Mathf.Lerp(4f, 34f, up / 2.3f);
            float high = Mathf.Clamp01(up / 2.3f);
            (s.x, s.y, s.lean, s.head) = (Mathf.Lerp(.55f, .05f, high), Mathf.Lerp(-.28f, .12f, high), Mathf.Lerp(13f, -7f, high), Mathf.Lerp(6f, -4f, high));
            if (t >= 84f) s.lean += 9f * KMath.Smooth01((t - 84f) / 14f);
        }

        /// <summary>Before it lets go it shakes with what it holds back.</summary>
        void Trembles(ref Stance s)
        {
            (float from, float to) = _f.move.id switch
            {
                TakashiAbilities.Tsunami => (34f, 50f), TakashiAbilities.TitanGauntlet => (24f, 37f), TakashiAbilities.HeavenSplitter => (40f, 50f), TakashiAbilities.EclipseBeam => (36f, 58f),
                TakashiAbilities.Awakening => (64f, 102f), TakashiAbilities.SovereignPressure => (16f, 30f), _ => (0f, 0f),
            };
            float t = _f.MoveTime;
            if (t < from || t >= to) return;
            float k = .25f + .75f * (t - from) / (to - from), a = Mathf.Sin(t * 2.3f) * k;
            s.near += new Vector2(.035f, .05f) * a;
            s.far += new Vector2(-.04f, .045f) * a;
            s.head += a * .8f;
            s.blade += a * .7f;
        }

        /// <summary>It breathes slowly, sways from foot to foot when he walks, and bends over whoever comes near.</summary>
        Stance Idle()
        {
            var s = Rest;
            float b = Mathf.Sin(_clock * 1.55f), c = Mathf.Sin(_clock * 1.55f - .9f), slow = Mathf.Sin(_clock * .62f);
            s.y += .085f * b;
            s.lean += 1.1f * slow - .6f * b;
            s.head += 1.4f * Mathf.Sin(_clock * .8f + .6f);
            s.near += new Vector2(.05f * slow, .10f * c);
            s.far += new Vector2(.08f * slow, .12f * c);
            s.blade += 1.8f * c;
            s.palm += 3f * slow;
            if (_f.opponent != null)
            {
                float off = (_f.opponent.Pos.x - _f.Pos.x) * _f.facing, near = Mathf.Clamp01(1f - (Mathf.Abs(off) - 1.1f) / 3.2f);
                s.lean += 4f * near;
                s.head += 5f * near;
                s.x += .10f * near;
                s.far = Vector2.Lerp(s.far, new Vector2(2.75f, 2.65f), near * .8f);
                s.palm += 16f * near;
            }
            float walk = Mathf.Clamp01(Mathf.Abs(_speed) / .9f) * (_f.Grounded && !_f.IsAttacking ? 1f : .15f), g = _gait / 1.15f * Mathf.PI;
            s.y -= .11f * walk * Mathf.Pow(Mathf.Abs(Mathf.Cos(g)), 3f);
            s.lean += walk * (2.2f * Mathf.Sin(g) + 1.5f * Mathf.Sign(_speed));
            s.near.x -= .22f * walk * Mathf.Sin(g);
            s.far.x += .30f * walk * Mathf.Sin(g);
            s.blade -= 3f * walk * Mathf.Sin(g);
            return s;
        }

        /// <summary>The point of the blade scrapes along the deck and never goes through it.</summary>
        static void AboveDeck(ref Stance s)
        {
            float low = (.06f - s.near.y) / Blade;
            if (low <= -1f || Mathf.Sin(s.blade / Rad) >= low || Mathf.Cos(s.blade / Rad) < 0f) return;
            s.blade = Mathf.Asin(low) * Rad;
        }

        // ---------------------------------------------------------------- the bones
        void Hands()
        {
            string id = _f.IsAttacking ? _f.move.id : null;
            float t = _f.MoveTime;
            var far = id switch
            {
                TakashiAbilities.TitanGrasp => t < 40f || _f.move.isThrow && t < 104f ? Hand.Open : Hand.Fist,
                TakashiAbilities.TitanSwipe => t is > 8f and < 84f ? Hand.Open : Hand.Fist,
                TakashiAbilities.Awakening or TakashiAbilities.EclipseBeam => t < 104f ? Hand.Open : Hand.Fist,
                TakashiAbilities.SovereignPressure => t is >= 34f and < 58f ? Hand.Open : Hand.Fist,
                TakashiAbilities.HeavenSplitter => t is > 20f and < 52f ? Hand.Open : Hand.Fist,
                _ => Hand.Fist,
            };
            // the blade goes out while both hands rake
            Hold(id == TakashiAbilities.TitanSwipe && t is > 40f and < 88f ? Hand.Open : Hand.Grip, far);
        }

        /// <summary>
        /// A duel lifts whoever strikes over the other one, and then the front of the giant lies over Kage as well. He has to be seen: while he stands in it the front of it goes thin.
        /// </summary>
        void Thin(float dt)
        {
            var k = _f.opponent;
            bool hides = k != null && k.rig != null && k.rig.baseOrder < HisOrder + 4 && Mathf.Abs(k.Pos.x - _f.Pos.x) < 3.5f;
            float to = hides ? .34f : 1f, was = _veil;
            _veil = Mathf.MoveTowards(_veil, to, dt * 5f);
            if (_veil != was) Dress();
        }

        void Lay(float dt)
        {
            var s = _shown;
            // turned over the hips, so that the hem of its armour stays where it stands
            float shake = _shudder * Mathf.Sin(_clock * 62f), lean = s.lean - 11f * _jolt + shake * 1.3f;
            Vector2 push = _joltWay * (.34f * _jolt) + new Vector2(.03f, .06f) * shake;
            var hips = new Vector2(0f, .95f);
            Vector2 chest = hips + KMath.Rot((Vector2)_chestRest - hips, -lean) + new Vector2(s.x, s.y) + push;
            _chest.localPosition = new Vector3(chest.x, chest.y, 0f);
            _chest.localRotation = Turn(-lean);

            float turn = (lean - _lastLean) / Mathf.Max(dt, 1f / 120f), move = (s.x - _lastMove) / Mathf.Max(dt, 1f / 120f) + _speed;
            if (dt > 0f)
            {
                (_lastLean, _lastMove) = (lean, s.x);
                _hairSwing.Step(Mathf.Clamp(move * 3.4f + turn * .05f, -34f, 34f) + 3f * Mathf.Sin(_clock * 1.3f), 95f, 9f, dt);
                _plates.Step(Mathf.Clamp(turn * .035f + move * .8f, -13f, 13f), 210f, 13f, dt);
                _fire.Step(Mathf.Clamp(-move * .055f, -.5f, .5f), 70f, 8f, dt);
                _lift.Step(Mathf.Clamp(Mathf.Abs(move) * .03f + _shudder * .5f + _flash * .4f, 0f, .8f), 120f, 9f, dt);
            }
            _neck.localPosition = _neckRest;
            _neck.localRotation = Turn(lean * .55f - s.head + _jolt * 14f);
            _hair.localPosition = _hairRest + new Vector3(0f, .01f * Mathf.Sin(_clock * 1.3f + .8f), 0f);
            _hair.localRotation = Turn(_hairSwing.x);
            // the flames stand on the deck however it leans
            Vector2 foot = KMath.Rot(new Vector2(_skirtRest.x + _chestRest.x + _fire.x * .6f, _skirtRest.y + _chestRest.y) - chest, lean);
            _skirt.localPosition = new Vector3(foot.x, foot.y, _skirtRest.z);
            _skirt.localRotation = Turn(lean + _fire.x * 5f);
            _skirt.localScale = new Vector3(1f + .012f * Mathf.Sin(_clock * 2.1f), 1f + .07f * Mathf.Sin(_clock * 3.1f) + .04f * Mathf.Sin(_clock * 7.3f) + _lift.x, 1f);

            Arm(_near, s.near + push * .6f, lean, chest, s.blade - 138f);
            Arm(_far, s.far + push * 1.7f, lean, chest, s.palm);
            _plateR.localRotation = Turn(_plates.x + .30f * Mathf.Clamp(Mathf.DeltaAngle(-26f, KMath.Wrap(_near.shoulder.localEulerAngles.z)), -70f, 70f));
            _plateL.localRotation = Turn(_plates.x * .8f + .30f * Mathf.Clamp(KMath.Wrap(_far.shoulder.localEulerAngles.z), -20f, 80f));
        }

        static Quaternion Turn(float degrees) => Quaternion.Euler(0f, 0f, degrees);

        /// <summary>Lays an arm from its shoulder to a wrist at <paramref name="to"/>, the elbow under the line between them, and turns the hand <paramref name="hand"/> degrees from how it was drawn.</summary>
        static void Arm(Limb l, Vector2 to, float lean, Vector2 chest, float hand)
        {
            Vector2 root = chest + KMath.Rot(l.rest, -lean), way = to - root;
            float far = way.magnitude, whole = (l.upper + l.fore) * .985f, slide = Mathf.Clamp(far - whole, 0f, 1.05f);
            if (slide > 0f) { root += way / far * slide; way = to - root; far = way.magnitude; }
            float grow = Mathf.Clamp(far / whole, 1f, 1.32f), a = l.upper * grow, b = l.fore * grow;
            far = Mathf.Clamp(far, Mathf.Abs(a - b) + .06f, (a + b) * .999f);
            float line = KMath.Ang(way), bend = Mathf.Acos(Mathf.Clamp((a * a + far * far - b * b) / (2f * a * far), -1f, 1f)) * Rad;
            float first = line - bend;
            Vector2 elbow = root + KMath.Dir(first) * a, wrist = root + KMath.Dir(line) * far;
            float second = KMath.Ang(wrist - elbow), turnA = first - l.upperAt, turnB = second - l.foreAt;
            Vector2 inChest = KMath.Rot(root - chest, lean);
            l.shoulder.localPosition = new Vector3(inChest.x, inChest.y, l.rest.z);
            l.shoulder.localRotation = Turn(turnA + lean);
            l.shoulder.localScale = new Vector3(grow, grow, 1f);
            l.elbow.localRotation = Turn(turnB - turnA);
            l.wrist.localRotation = Turn(hand - turnB);
        }

        // ---------------------------------------------------------------- out of light and back into him
        const int Bursting = 17;
        bool _apart;

        /// <summary>
        /// Coming, every piece flies out of him to its place, the trunk first and the hands last, and goes a little past it. Falling in, they go the other way one after the other and shrink: the sword into his
        /// sword, the rest into his shoulders. The ribbons of fire on their way are the effects'.
        /// </summary>
        void Gather()
        {
            bool falls = _watch.Now == TitanWatch.State.Falls;
            float u = falls ? _watch.Age / (float)Mathf.Max(1, _watch.Frames) : _watch.Age / (float)Bursting;
            if (!falls && u >= 1.4f)
            {
                if (!_apart) return;
                _apart = false;
                foreach (var d in _drawn) { d.on.transform.localPosition = new Vector3(0f, 0f, d.on.transform.localPosition.z); d.on.transform.localRotation = d.turn; d.on.transform.localScale = Vector3.one; }
                return;
            }
            _apart = true;
            if (falls) _flash = Mathf.Max(_flash, .15f + .6f * u);
            Vector2 him = (Vector2)transform.position + new Vector2(.05f * _f.facing, 1.95f), hilt = (Vector2)transform.position + new Vector2(.30f * _f.facing, 1.10f);
            for (int i = 0; i < _drawn.Length; i++)
            {
                var d = _drawn[i];
                float late = i * 7 % _drawn.Length / (float)_drawn.Length * .38f, k;
                if (falls) k = 1f - KMath.Apply(Ease.InCubic, Mathf.Clamp01((u * 1.38f - late - .06f) / 1f));
                else k = KMath.Apply(Ease.OutBack, Mathf.Clamp01((u * 1.1f - late * .5f) / .8f));
                var t = d.on.transform;
                float z = t.localPosition.z;
                Vector2 home = t.parent.position, at = Vector2.LerpUnclamped(d.held ? hilt : him, home, k);
                Vector3 local = t.parent.InverseTransformPoint(at);
                t.localPosition = new Vector3(local.x, local.y, z);
                t.localScale = new Vector3(Mathf.Max(.02f, k), Mathf.Max(.02f, k), 1f);
                t.localRotation = d.turn * Turn((1f - k) * (i % 2 == 0 ? 70f : -85f));
            }
        }
    }
}
