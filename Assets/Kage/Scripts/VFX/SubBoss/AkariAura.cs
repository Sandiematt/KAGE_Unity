using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What stands about Akari while she fights (docs/act2-sprite-moves/akari.md, "Her aura"). Raikon's aura in pink (<see cref="RaikonAura.Sakura"/>), as low as his is in his first phase, in all three of hers
    /// (the owner, 2026-12-30: more than that made the fight hard to look at, and a thin rim alone could not be seen). It lights up with her attacks as his does (<see cref="Light"/>), and only then flames and lightning burst out of her (AkariAura.Fury.cs). In the second phase four of her rings go slowly round her, in the third all ten stand in an arch behind her head. A ring that is away in an
    /// attack is missing from it (<see cref="AkariRings.Away"/>). While she is thrown about or lies on the deck there is none of it. In Tenfold Judgment the arch goes up and becomes the ten.
    /// Drawing only: nothing here touches the fight. How it is drawn is in AkariAura.Drawing.cs. <see cref="Step"/> is public so that pictures taken by hand can run it.
    /// </summary>
    [DefaultExecutionOrder(260)]
    public sealed partial class AkariAura : MonoBehaviour
    {
        /// <summary>The changes and the frames of them on which her rings leave her wrists (docs, "The shifts").</summary>
        const string ToOrbit = AkariFight.ShiftOrbitId, ToHannya = AkariFight.ShiftHannyaId, Judgment = AkariFight.RequiemId, Broken = AkariFight.RequiemSpentId;
        const float OrbitLeaves = 54f, HannyaLeaves = 40f;
        const float Lead = 22f;                 // frames before a blow in which it draws together

        /// <summary>Where the dimming of the court lies: over the street and its props, under every mark on the deck.</summary>
        internal const int DreadOrder = AkariInk.FloorOrder - 9;

        Fighter _f;
        int _phase, _look = -1;
        float _t, _grown, _alive = 1f, _pull, _flare, _turning, _lift, _level;
        bool _requiem, _spent;
        MoveDef _move, _strung;
        int _frame = -1;
        /// <summary>Raikon's aura in her pink: the line round her, the glow, the small flames, the embers and the light at her feet.</summary>
        RaikonAura _flames;

        /// <summary>How far a blow lights it up as it opens: one of a string, a heavy one, and one that nothing stops, white-hot from its warning on, as Raikon's.</summary>
        const float LitBlow = 0.28f, LitHeavy = 0.42f, LitRed = 1f;
        const int RedWarns = 24;

        /// <summary>The phase it looks like, 0 to 2: during a change it is the old one until her rings leave her.</summary>
        public int Phase => Mathf.Max(0, _look);
        /// <summary>How much of it is there, 0 to 1.</summary>
        public float Grown => _grown;
        /// <summary>How far a windup has drawn it together, 0 to 1.</summary>
        public float Pull => _pull;
        /// <summary>The start it gives as a blow opens, 0 to 1, falling.</summary>
        public float FlareAmount => _flare;
        /// <summary>Tenfold Judgment is on: the arch is over the court.</summary>
        public bool InRequiem => _requiem;
        /// <summary>The Judgment has been spent: only embers are left until she has her breath back.</summary>
        public bool Spent => _spent;
        /// <summary>How many rings float about her in the picture now.</summary>
        public int Rings { get; private set; }

        // ------------------------------------------------------------------------------------------------ what others ask of it

        /// <summary>The aura on <paramref name="f"/> in boss phase <paramref name="phase"/> (0 to 2), made on first use.</summary>
        public static AkariAura Attach(Fighter f, int phase)
        {
            if (f == null) return null;
            var a = Of(f);
            if (a == null) a = f.gameObject.AddComponent<AkariAura>();
            a._f = f;
            a._phase = Mathf.Clamp(phase, 0, 2);
            if (phase <= 0)
            {
                a._requiem = a._spent = false;
                a._pull = a._flare = a._lift = 0f;
                a._look = -1;
            }
            return a;
        }

        public static AkariAura Of(Fighter f) => f != null ? f.GetComponent<AkariAura>() : null;

        /// <summary>She is gone, from this moment: it goes out and is lit anew where she stands next.</summary>
        public static void Collapse(Fighter f) { var a = Of(f); if (a != null) a._grown = 0f; }

        /// <summary>It starts, as at a blow.</summary>
        public static void Pulse(Fighter f, float amount = 1f) { var a = Of(f); if (a != null) a._flare = Mathf.Max(a._flare, amount); }

        /// <summary>One of her effects lights it up, 0 to 1; 1 is white-hot, "do not block".</summary>
        public static void Light(Fighter f, float amount)
        {
            RaikonAura.Flare(f, amount);
            var a = Of(f);
            if (a != null) a.Rouse(0.7f + 0.3f * amount);
        }

        /// <summary>The Judgment begins, or is spent. Her own moves do this by themselves.</summary>
        public static void Requiem(Fighter f, bool on)
        {
            var a = Of(f);
            if (a == null) return;
            a._requiem = on;
            a._spent = !on;
        }

        // ------------------------------------------------------------------------------------------------ every frame

        void LateUpdate() { if (Application.isPlaying) Step(Time.deltaTime); }

        void OnDisable() => Hide();

        void OnDestroy() => Release();

        /// <summary>One frame of it: reads her move, runs its clocks, moves its rings and asks to be drawn.</summary>
        public void Step(float dt)
        {
            var v = Vfx.I;
            if (_f == null || _f.rig == null || v == null) { Hide(); if (_flames != null) _flames.Burn(dt, 0f); return; }
            using var voice = Vfx.As(_f);
            bool down = _f.state == FState.KO || _f.health <= 0f, gone = _f.Vanished || !_f.rig.gameObject.activeInHierarchy || _f.rig.VisibleAlpha <= 0f;
            // It is a fighter's: off her feet and on the deck she has none, and it is lit again round her when she stands (the owner, 2026-12-30)
            bool fallen = _f.state is FState.Launched or FState.Down or FState.Thrown or FState.KO;
            if (_flames == null) _flames = RaikonAura.AttachSakura(_f, Phase);
            _t += dt;
            _level = AkariPaint.Level(_f);
            _phase = Mathf.RoundToInt(_level);
            _alive = Mathf.MoveTowards(_alive, down ? 0f : 1f, dt / 0.6f);
            Read(dt);
            int look = Look();
            // a phase opens a moment before the move that turns her begins: what is only there for a frame is not shown
            _turning = look == _look ? 0f : _turning + dt;
            if (_look < 0 || _turning > 0.05f) Turn(look);
            _grown = gone || down || fallen ? Mathf.MoveTowards(_grown, 0f, dt / (gone ? 0.07f : fallen ? 0.12f : 0.4f)) : Mathf.MoveTowards(_grown, _spent ? 0.3f : 1f, dt / 0.42f);
            RunFury(dt);
            if (gone || fallen || down) Quench();
            if ((gone || fallen) && _grown <= 0f) { Hide(); _flames.Burn(dt, 0f); _placed = false; return; }
            if (_alive <= 0f) { Hide(); _flames.Burn(dt, 0f); return; }
            Show(v);
            bool placed = _placed;
            Follow(dt, gone);
            Flames(dt, gone, placed);
            _flames.Burn(dt, gone ? 0f : _grown * _alive * _f.rig.Tint.Item3);
            Lend(v);
            AkariStage.Of(v).Show(this);
        }

        /// <summary>A move that keeps rings on a string behind her hand takes them from here (<see cref="AkariFight.HeldIn"/> says how many), and they are drawn by the string until the move is over.</summary>
        void Lend(Vfx v)
        {
            if (!_f.IsAttacking || _f.move == null) { _strung = null; return; }
            if (_f.move == _strung || _f.move != AkariFight.ChainOfFive && _f.move != AkariFight.GoldWhip) return;
            int held = AkariFight.HeldIn(_f.move, _f.moveFrame);
            if (held <= 0) return;
            _strung = _f.move;
            v.AkariStrung(_f, _f.move == AkariFight.ChainOfFive ? 5 : held, 4f);
        }

        /// <summary>The phase to look like: her own, but in a change the old one until her rings leave her.</summary>
        int Look()
        {
            if (!_f.IsAttacking || _f.move == null) return _phase;
            if (_f.move.id == ToOrbit) return _f.MoveTime < OrbitLeaves ? 0 : 1;
            if (_f.move.id == ToHannya) return _f.MoveTime < HannyaLeaves ? Mathf.Clamp(_f.Phases?.WornBefore ?? 1, 0, 1) : 2;
            return _phase;
        }

        void Turn(int look)
        {
            _turning = 0f;
            if (_look < 0) _grown = 0f;
            else { _flare = 1f; Scatter(); }
            _look = look;
            RaikonAura.AttachSakura(_f, look);          // a phase up makes it surge
        }

        /// <summary>The windup, the blow and the recovery, from the move's hit windows: together over the 22 frames before the first, half between those of a string, and a start as each opens.</summary>
        void Read(float dt)
        {
            float goal = 0f;
            if (_f.IsAttacking && _f.move != null)
            {
                var m = _f.move;
                int now = _f.moveFrame, before = m == _move && now >= _frame ? _frame : -1;
                if (before < 0) _shock = 9f;           // a move from its beginning, the same one again too
                HitWindow next = null;
                int last = -1;
                foreach (var w in m.hits)
                {
                    last = Mathf.Max(last, w.to);
                    if (w.from > now && (next == null || w.from < next.from)) next = w;
                    if (w.from <= before || w.from > now) continue;
                    bool heavy = w.heavy || w.knockdown || w.launch;
                    _flare = Mathf.Max(_flare, heavy ? 1f : 0.65f);
                    Light(_f, w.level == HitLevel.Unblockable ? LitRed : heavy ? LitHeavy : LitBlow);
                    Shocks(w, heavy);
                }
                if (next != null)
                {
                    if (next.level == HitLevel.Unblockable && next.from - now <= RedWarns) Light(_f, LitRed);
                    goal = Mathf.Clamp01((now - (next.from - Lead)) / Lead);
                    if (last > next.to || before >= 0 && now > m.hits[0].to) goal = Mathf.Max(goal, 0.4f);
                }
                _spent = m.id == Broken;
                _requiem = !_spent && m.id.StartsWith(Judgment, System.StringComparison.Ordinal);
                (_move, _frame) = (m, now);
            }
            else
            {
                (_move, _frame) = (null, -1);
                _requiem = false;
                if (_spent && _f.state is FState.Idle or FState.Walk or FState.Run) _spent = false;
            }
            _pull = Mathf.MoveTowards(_pull, goal, dt * (goal > _pull ? 6f : 4f));
            _flare = Mathf.Max(0f, _flare - dt / 0.22f);
            _lift = Mathf.MoveTowards(_lift, _requiem ? 1f : 0f, dt / 0.55f);
        }

        /// <summary>The draw order of her body now.</summary>
        internal int Order => _f != null && _f.rig != null ? _f.rig.baseOrder : 0;
    }
}
