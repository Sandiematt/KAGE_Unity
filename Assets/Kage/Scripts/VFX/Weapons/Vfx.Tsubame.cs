using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Tsubame's effects (docs/weapon-vfx/tsubame.md): <b>two swallows in a storm</b>. Every cut is a thin jagged bolt struck along the way the drawn blade went. It stands
    /// still in the air, jumps to a new path every two or three frames, breaks into splinters and is gone within a quarter of a second.
    /// <para>Three values, hard edges: a white core in a cyan body in an ink edge. What dies gets thinner and comes apart, it never turns pale. Raikon's lightning is thick,
    /// violet-red and falls from the sky. This is thin, cyan, and starts at his hands and feet.</para>
    /// </summary>
    public partial class Vfx
    {
        static readonly Color TsubameInk = KMath.Hex("#021626"), TsubameBody = KMath.Hex("#38c8ff"), TsubameCore = KMath.Hex("#e6f9ff"), TsubameBlue = KMath.Hex("#1062a0");

        /// <summary>The storm of one Kage with Tsubame in his hands. <see cref="TsubameFx"/> keeps it and tells it what happens.</summary>
        public static TsubameStorm TsubameFollow(Fighter f) => f != null && f.rig != null ? new TsubameStorm(f) : null;

        /// <summary>
        /// Everything Tsubame has in the air, in pools that are filled once and four ribbons that are kept: nothing is allocated in a fight but the pictures of the shades.
        /// Cuts and shades live on his own time, so a hit-stop holds them. Their flicker, contacts, sparks and parries run on real time, so they play on through it.
        /// </summary>
        public sealed partial class TsubameStorm
        {
            const float Frame = 1f / 60f;
            /// <summary>Seconds from one strike of a bolt to the next: two or three frames.</summary>
            const float Restrike = 2.5f * Frame;
            const float Kept = 60f;                         // seconds a ribbon would outlast him if nobody took it down
            const float LightLife = 10f * Frame, HeavyLife = 12f * Frame;
            const float InFront = 0.3f;                     // metres ahead of his feet from which a cut passes in front of him: clear of his eye

            enum Ride : byte { None, Main, Off, Across }
            enum Mark : byte { Hit, Heavy, Guard, Cross, Parry, Deck }

            struct Bolt
            {
                public Vector2 a, b;
                public float born, struck, life, half, amp, bow, tail, head, seed;
                public int segments, forks;
                public bool real, behind, swing;
                public Ride ride;
            }
            struct Afterimage { public Vector2 offset; public int frames; public float solid; public bool mirrored; }
            struct Sign { public Mark mark; public Vector2 at; public float angle, size, born, life, seed; }
            struct Spark { public Vector2 at, way; public float born, life, size; public bool white; }

            readonly Fighter _f;
            readonly Bolt[] _bolts = new Bolt[56];
            readonly Sign[] _signs = new Sign[12];
            readonly Spark[] _sparks = new Spark[72];
            readonly Cut[] _cuts = { new(), new(), new(), new(), new(), new() };
            int _bolt, _sign, _spark, _cut;

            readonly DynFx[] _ribbons = new DynFx[4];
            Vfx _vfx;                                       // whose they are
            readonly Afterimage[] _due = new Afterimage[4]; // shades asked for since the last picture: they are taken of the next one, which shows the blow
            int _shades;
            float _own = 1f, _real = 1f;                    // his time and real time, seconds
            float _nextArc, _nextDeck;
            bool _full, _odd;

            // the drawing: which strikes of the clip on show have been painted, and how far the live cuts have followed it
            SpriteClip _clip;
            int _entry = -1, _next, _slot, _strike;
            Vector2 _stands;
            Cut _main, _second;
            bool _crossed, _rungs, _gathered;

            int _knots;                                     // of the dash that is on
            Vector2 _knot;
            bool _knotDue;
            float _knotUp;
            float _dived = -9f;

            internal TsubameStorm(Fighter f) => _f = f;

            /// <summary>How far the storm has grown, 0 to 1: his momentum.</summary>
            public float Level => _f.Style != null && _f.Style.tempoMax > 0f ? Mathf.Clamp01(_f.Momentum / _f.Style.tempoMax) : 0f;

            float Facing => _f.Sprites != null ? _f.Sprites.Facing : _f.facing;
            float Floor => _f.rig != null ? _f.rig.groundY + 0.02f : 0.02f;
            Vector2 Feet => _f.Sprites != null ? _f.Sprites.Stands : _f.Pos;

            Vector2 Point(SpritePoint point, Vector2 otherwise) => _f.Sprites != null && _f.Sprites.Point(point, out var at, out _) ? at : otherwise;
            Vector2 Chest => Point(SpritePoint.Chest, Feet + new Vector2(0.04f * Facing, 1.02f));

            /// <summary>A place on one of the drawn blades. His chest where the picture has none, so that nothing is struck.</summary>
            Vector2 Blade(bool off, float along)
            {
                var s = _f.Sprites;
                if (s == null) return _f.SeenWeapon(along);
                if (off && s.OffWeapon(along, out var at)) return at;
                var picture = s.Clip.images[s.Clip.At(s.Exposure)];
                return picture.Blade_Hilt is { Length: 2 } && picture.Blade_Tip is { Length: 2 } ? s.Weapon(along) : Chest;
            }

            // =====================================================================================
            //  KEEPING IT IN THE AIR
            // =====================================================================================
            /// <summary>Hangs the four ribbons on the scene's effects, and keeps them there: no move they were hung in takes them down with it.</summary>
            void Hang()
            {
                var vfx = I;
                if (vfx == null || _f.rig == null) return;
                if (_vfx != vfx || _ribbons[0] == null)
                {
                    _vfx = vfx;
                    int under = BehindBoth(_f, 30);
                    bool Shown() => _f != null && _f.isActiveAndEnabled;
                    _ribbons[0] = vfx.Dyn("TsubameBehind", MeshKit.Alpha, under, Kept, false, (rib, _) => { if (Shown()) Paint(rib, true, false); });
                    _ribbons[1] = vfx.Dyn("TsubameBehindLit", vfx.AddHDR(1.9f), under + 1, Kept, false, (rib, _) => { if (Shown()) Paint(rib, true, true); });
                    _ribbons[2] = vfx.Dyn("Tsubame", MeshKit.Alpha, Order + 54, Kept, false, (rib, _) => { if (Shown()) Paint(rib, false, false); });
                    _ribbons[3] = vfx.Dyn("TsubameLit", vfx.AddHDR(2.2f), Order + 56, Kept, false, (rib, _) => { if (Shown()) Paint(rib, false, true); });
                }
                foreach (var ribbon in _ribbons) (ribbon.t, ribbon.life) = (0f, Kept);
            }

            /// <summary>He puts Tsubame away: everything goes at once.</summary>
            public void End()
            {
                Clear();
                for (int i = 0; i < _ribbons.Length; i++)
                {
                    if (_ribbons[i] != null) _ribbons[i].life = 0f;
                    _ribbons[i] = null;
                }
            }

            void Clear()
            {
                for (int i = 0; i < _bolts.Length; i++) _bolts[i].life = 0f;
                for (int i = 0; i < _signs.Length; i++) _signs[i].life = 0f;
                for (int i = 0; i < _sparks.Length; i++) _sparks[i].life = 0f;
                foreach (var cut in _cuts) cut.Clear();
                Rest();
                _knots = _shades = 0;
                _knotDue = _full = false;
                foreach (var fx in Shades()) fx.t = fx.life;
            }

            System.Collections.Generic.IEnumerable<TsubameShadeFx> Shades()
            {
                if (_vfx == null) yield break;
                foreach (var fx in _vfx._live)
                    if (fx is TsubameShadeFx shade && shade.storm == this) yield return shade;
            }

            /// <summary>Each frame that is drawn: <paramref name="dt"/> seconds of his own time, <paramref name="real"/> real ones.</summary>
            public void Tick(float dt, float real)
            {
                if (_f == null || _f.rig == null) return;
                Hang();
                _own += dt;
                if (!GameFeel.paused && !GameFeel.storyPaused) _real += real;
                Follow(dt > 0f);
                if (dt > 0f)
                {
                    Gather();
                    Stand();
                    if (_knotDue)
                    {
                        Knot(Chest + Vector2.up * _knotUp);
                        if (_knots <= 2) Shade(new Vector2(0f, _knotUp), 7, _knots == 1 ? 0.36f : 0.24f);
                        _knotDue = false;
                    }
                    else if (_knots > 0 && _f.state != FState.Dash) DashOver();
                }
                for (int i = 0; i < _shades; i++) _vfx.TsubameShade(this, _f.rig, _due[i].offset, _due[i].frames * Frame, _due[i].solid, _due[i].mirrored);
                _shades = 0;
                foreach (var cut in _cuts) cut.Shape(_own, _real, Feet.x, Facing);
                if (_main != null && _second != null) Meet();
                if (dt > 0f) _stands = Feet;
            }

            /// <summary>His move was broken off: what it left is gone within 8 frames.</summary>
            public void Broken()
            {
                const float Left = 8f * Frame;
                for (int i = 0; i < _bolts.Length; i++)
                    if (_bolts[i].swing) _bolts[i].life = Mathf.Min(_bolts[i].life, (_bolts[i].real ? _real : _own) - _bolts[i].born + Left);
                foreach (var cut in _cuts) cut.Hurry(_own + Left);
                foreach (var shade in Shades()) shade.Hurry(4f * Frame);
                _shades = 0;
                Rest();
            }

            // =====================================================================================
            //  THE CUTS: struck along the drawn blade's own way
            // =====================================================================================
            /// <summary>
            /// Starts a cut at each strike of the clip on show, and lets it grow while the strike is live. The drawing decides, not the fight's frame: the cut lies where the blade was drawn.
            /// </summary>
            /// <param name="goes">His time goes on. In a hit-stop a new blow may still show, but the picture only shakes.</param>
            void Follow(bool goes)
            {
                var s = _f.Sprites;
                if (s == null) return;
                if (_entry != _f.StateEntries) { (_entry, _next, _gathered) = (_f.StateEntries, 0, false); Rest(); }
                var move = _f.IsAttacking ? _f.move : null;
                var clip = s.Clip;
                if (move == null || clip == null || clip.strikes == null) { Rest(); return; }
                bool finisher = Finishers.IsFinisher(move.id);
                // a hand drawn for a throw or a kunai strikes nothing
                if (move.isThrow || (move.hits.Count == 0 && !finisher)) return;
                if (_clip != clip) { Rest(); _clip = clip; }
                for (; _next < clip.strikes.Length && s.Exposure >= clip.strikes[_next]; _next++) Begin(s, clip, move, _next);
                if (_main == null || !goes) return;
                if (s.Exposure >= _strike + 2f) { Rest(); return; }
                int slot = clip.Slot(s.Exposure);
                for (int at = _slot + 1; at <= slot; at++)
                {
                    float t = (at - _slot) / (float)(slot - _slot);
                    Take(s, clip, at, Vector2.Lerp(_stands, s.Stands, t), Mathf.Lerp(_own - Frame, _own, t));
                }
                if (slot <= _slot) Take(s, clip, slot, s.Stands, _own);           // one drawing held while he moves on: the pass, the dive
                _slot = slot;
            }

            void Rest() => (_main, _second) = (null, null);

            void Begin(SpriteBridge s, SpriteClip clip, MoveDef move, int index)
            {
                _strike = clip.strikes[index];
                var picture = clip.images[clip.At(_strike)];
                bool limb = clip.Unarmed || clip.ByLimb(_strike), off = picture.Off_Tip is { Length: 2 };
                var window = move.hits.Count > 0 ? move.hits[Mathf.Min(index, move.hits.Count - 1)] : null;
                bool heavy = window != null && !limb && (window.heavy || window.launch);

                bool main = false, second = false;
                if (!limb)
                    foreach (var e in move.fx)
                    {
                        main |= e.kind == FxKind.TrailBlade;
                        second |= e.kind == FxKind.TrailBladeN;
                    }
                bool both = main && second && off;
                // his rig's near hand need not be the sheet's left one: a lone cut is the blade that touches in the drawing
                bool left = !limb && off && picture.contact[0] == picture.Off_Tip[0] && picture.contact[1] == picture.Off_Tip[1];

                _main = Open(limb ? Part.Limb : left && !both ? Part.Off : Part.Main, heavy);
                _second = both ? Open(Part.Off, heavy) : null;
                _crossed = _rungs = false;

                // the swing that led here is part of the cut, as far as it went one way
                int slot = clip.Slot(_strike), before = index > 0 ? clip.Slot(clip.strikes[index - 1] + 1.99f) : 0;
                int first = Mathf.Max(before, slot - (heavy ? 5 : 4));
                for (int at = Back(s, clip, _main, slot, first); at <= slot; at++) Take(s, clip, at, s.Stands, _own - (slot - at) * Frame, _main);
                if (_second != null) for (int at = Back(s, clip, _second, slot, first); at <= slot; at++) Take(s, clip, at, s.Stands, _own - (slot - at) * Frame, _second);
                _slot = slot;
            }

            Cut Open(Part part, bool heavy)
            {
                var cut = _cuts[_cut];
                _cut = (_cut + 1) % _cuts.Length;
                float level = Level, thin = part == Part.Limb ? 0.68f : 1f;
                cut.Clear();
                (cut.part, cut.heavy) = (part, heavy);
                cut.seed = Random.value;
                cut.struck = _real;
                cut.half = (heavy ? 0.03f : 0.024f) * thin * (1f + 0.15f * level);
                cut.amp = (heavy ? 0.08f : 0.062f) * Mathf.Lerp(1f, thin, 0.6f);
                cut.pitch = heavy ? 0.17f : 0.145f;
                cut.life = heavy ? HeavyLife : LightLife;
                cut.forks = part == Part.Limb ? Mathf.RoundToInt(level * 1.5f) : (heavy ? 2 : 1) + Mathf.RoundToInt(level * 2.6f);
                return cut;
            }

            /// <summary>The first picture of the swing that ends at <paramref name="slot"/>: back to where the blade stood still or was still being drawn back.</summary>
            static int Back(SpriteBridge s, SpriteClip clip, Cut cut, int slot, int first)
            {
                Place(s, clip, slot, cut.part, s.Stands, out _, out var next);
                Vector2 way = Vector2.zero;
                int at = slot;
                while (at > first)
                {
                    Place(s, clip, at - 1, cut.part, s.Stands, out _, out var tip);
                    Vector2 step = next - tip;
                    if (slot - at > 0 && step.sqrMagnitude < 0.08f * 0.08f) break;
                    if (slot - at > 1 && Vector2.Dot(step, way) < -0.3f * step.magnitude * way.magnitude) break;
                    if (step.sqrMagnitude > 1e-6f) way = step;
                    next = tip;
                    at--;
                }
                return at;
            }

            void Take(SpriteBridge s, SpriteClip clip, int slot, Vector2 feet, float time)
            {
                Take(s, clip, slot, feet, time, _main);
                if (_second != null) Take(s, clip, slot, feet, time, _second);
            }

            void Take(SpriteBridge s, SpriteClip clip, int slot, Vector2 feet, float time, Cut cut)
            {
                Place(s, clip, slot, cut.part, feet, out var grip, out var tip);
                tip.y = Mathf.Max(tip.y, Floor + 0.02f);
                cut.Add(grip, tip, time, (tip.x - feet.x) * s.Facing < InFront);
            }

            static void Place(SpriteBridge s, SpriteClip clip, int slot, Part part, Vector2 feet, out Vector2 grip, out Vector2 tip)
            {
                var image = clip.images[clip.drawings[slot]];
                bool off = part == Part.Off && image.Off_Tip is { Length: 2 } && image.Off_Hilt is { Length: 2 };
                Vector2 On(float[] uv) => SpriteFighterView.Anchor(clip, uv, feet, s.Facing, s.Scale);
                grip = On(part == Part.Limb ? image.pivot : off ? image.Off_Hilt : image.Blade_Hilt);
                tip = On(part == Part.Limb ? image.contact : off ? image.Off_Tip : image.Blade_Tip);
            }

            /// <summary>The two blades' bolts: rungs of light jump from one to the other as they stand, and where they cross it sparks, once.</summary>
            void Meet()
            {
                if (!_rungs && _main.corners > 3 && _second.corners > 3)
                {
                    _rungs = true;
                    int rungs = _main.heavy ? 2 : 1;
                    for (int i = 0; i < rungs; i++)
                    {
                        float at = 0.62f + 0.24f * i;
                        Vector2 a = _main.Along(at), b = _second.Along(at + 0.06f);
                        float far = (b - a).magnitude;
                        if (far > 0.1f && far < 0.9f) Strike(a, b, 0.012f, 0.045f, 3, 5, after: i * 2, swing: true);
                    }
                }
                if (_crossed || !_main.Crosses(_second, out var where)) return;
                _crossed = true;
                Put(Mark.Cross, where, 45f, _main.heavy ? 0.3f : 0.2f, 6);
                Scatter(where, 90f, 180f, 3 + Mathf.RoundToInt(3f * Level), 4.5f);
            }

            /// <summary>The blow is over. One that met nobody runs out into the air off the point.</summary>
            public void Spent(in SwingFx s, bool landed)
            {
                if (landed || s.window == null || !s.window.sword) return;
                Vector2 way = KMath.Rot(s.dir, Random.Range(-24f, 24f)) * Random.Range(0.26f, 0.38f);
                Strike(s.tip, s.tip + way, 0.013f, 0.05f, 4, 6, swing: true);
            }

            // =====================================================================================
            //  THE WINDUP'S SIGN
            // =====================================================================================
            /// <summary>The first frame of a move: a hair of light runs up each blade that will cut.</summary>
            public void Wake(MoveDef move)
            {
                if (move == null || move.hits.Count == 0) return;
                bool main = false, off = false;
                foreach (var e in move.fx) { main |= e.kind == FxKind.TrailBlade; off |= e.kind == FxKind.TrailBladeN; }
                int frames = Mathf.Clamp(move.hits[0].from - 1, 3, 5);
                if (main) Along(Ride.Main, frames);
                if (off) Along(Ride.Off, frames, main ? 1 : 0);
            }

            void Along(Ride blade, int frames, int after = 0, bool swing = true) =>
                Strike(default, default, 0.0115f, 0.032f, 4, frames, ride: blade, tail: 0.7f, head: 0.6f, after: after, swing: swing);

            /// <summary>The last frames before a heavy blow: an arc jumps from point to point as both blades come round.</summary>
            void Gather()
            {
                if (_gathered || !_f.IsAttacking || _f.move.hits.Count == 0) return;
                var w = _f.move.hits[0];
                if (!w.sword || !(w.heavy || w.launch) || _f.moveFrame < w.from - 4 || _f.moveFrame >= w.from) return;
                _gathered = true;
                Strike(default, default, 0.015f, 0.05f, 6, Mathf.Max(3, w.from - _f.moveFrame), ride: Ride.Across, bow: 0.16f, tail: 0.6f, head: 0.6f, swing: true);
            }

            // =====================================================================================
            //  THE STORM: his momentum, while he stands
            // =====================================================================================
            void Stand()
            {
                float level = Level;
                bool full = level >= 0.97f;
                if (full && !_full) Discharge();
                _full = level >= 0.8f && (_full || full);

                bool calm = _f.state is FState.Idle or FState.Walk or FState.Run or FState.Crouch or FState.Land or FState.Blockstun or FState.Skid;
                if (!calm) { _nextArc = Mathf.Max(_nextArc, _own + 0.08f); return; }
                if (_own >= _nextArc)
                {
                    _odd = !_odd;
                    bool across = level > 0.3f && _odd;
                    if (across)
                    {
                        // from blade to blade behind his back, so his face and hands stay clear
                        float far = (Blade(true, 1f) - Blade(false, 1f)).magnitude;
                        Strike(default, default, 0.015f + 0.008f * level, 0.075f, Mathf.Clamp(Mathf.RoundToInt(far / 0.13f), 4, 11), 6, 1 + Mathf.RoundToInt(level * 2f),
                            behind: true, ride: Ride.Across, bow: 0.46f * Mathf.Min(1.4f, far), tail: 0.35f, head: 0.35f);
                    }
                    else Along(Random.value < 0.5f ? Ride.Main : Ride.Off, 5, swing: false);
                    // seldom with no momentum, a crackle with much of it. Never even
                    _nextArc = _own + (level <= 0f ? Random.Range(1.2f, 2.1f) : Mathf.Lerp(0.34f, 0.075f, level) * Random.Range(0.6f, 1.5f));
                }
                if (level < 0.9f || !_f.Grounded || _own < _nextDeck) return;
                _nextDeck = _own + Random.Range(0.09f, 0.2f);
                float side = Random.value < 0.5f ? 1f : -1f;
                Vector2 foot = side * Facing > 0f ? Point(SpritePoint.FootL, Feet + new Vector2(0.5f * side, 0f)) : Point(SpritePoint.FootR, Feet + new Vector2(0.56f * side, 0f));
                Vector2 to = new(foot.x + side * Random.Range(0.18f, 0.42f), Floor);
                Strike(new Vector2(foot.x + side * 0.03f, Floor + Random.Range(0.3f, 0.44f)), to, 0.017f, 0.06f, 4, 5, 1, tail: 0.5f, head: 1f);
                Scatter(to, 90f, 50f, 2, 3.5f);
            }

            /// <summary>The storm reaches its top: once, both blades run out into the deck.</summary>
            void Discharge()
            {
                for (int i = 0; i < 2; i++)
                {
                    Vector2 tip = Blade(i == 1, 1f), to = new(tip.x + Mathf.Sign(tip.x - Feet.x) * 0.24f, Floor);
                    Strike(tip, to, 0.024f, 0.09f, 7, 9, 2, real: true, tail: 0.7f, head: 1f, after: i * 2);
                    Put(Mark.Deck, to, 90f, 0.3f, 8, i * 2);
                    Scatter(to, 90f, 55f, 5, 5f, i * 2);
                }
                WeaponAccents.Play("VFX_Kage_Tsubame_Storm", new Vector2(Feet.x, Floor), 1f, Facing, owner: _f);
            }

            // =====================================================================================
            //  CONTACTS
            // =====================================================================================
            /// <summary>A blow landed: a tooth of lightning through the foe and a small star of swallowtails. A heavy one: two teeth crossed, and a bolt from the foe into the deck.</summary>
            public void Land(Vector2 at, Vector2 dir, bool blade, bool strong)
            {
                float angle = KMath.Ang(dir), level = Level;
                float size = (strong ? 1.5f : 0.92f) * (blade ? 1f : 0.76f);
                // it lies further into the foe than the blow, so its near points end short of his own mask. In the air he would fall through it
                Put(strong ? Mark.Heavy : Mark.Hit, at + new Vector2(Mathf.Sign(dir.x) * 0.15f * size, 0f), angle, size, strong ? (_f.Grounded ? 12 : 7) : 8);
                Scatter(at, angle, 68f, Mathf.RoundToInt((strong ? 9f : 5f) * (1f + level)), strong ? 8f : 6.5f);
                // the storm goes on out of the foe's back: one bolt more for each half of it
                int more = (strong ? 1 : 0) + Mathf.RoundToInt(level * 2f);
                for (int i = 0; i < more; i++)
                {
                    float turn = (i % 2 == 0 ? 1f : -1f) * Random.Range(12f, 34f);
                    Strike(at, at + KMath.Dir(angle + turn) * Random.Range(0.55f, 0.95f) * (strong ? 1.25f : 1f), strong ? 0.022f : 0.017f, 0.08f, 6, 8, 1, real: true, after: 1 + i);
                }
                if (!strong) return;
                Vector2 deck = new(at.x + Mathf.Sign(dir.x) * Random.Range(0.18f, 0.42f), Floor);
                if (at.y - deck.y < 1.9f)
                {
                    Strike(at, deck, 0.022f, 0.09f, 7, 9, 1, real: true, tail: 0.8f, head: 0.8f, after: 2);
                    Put(Mark.Deck, deck, 90f, 0.22f, 7, 3);
                }
                WeaponAccents.Play("VFX_Kage_Tsubame_Cross", at, 1f, dir.x >= 0f ? 1f : -1f, owner: _f, real: true);
            }

            /// <summary>A blow met a guard: nothing goes through. It crawls along the guard both ways and falls back at him.</summary>
            public void Turned(Vector2 at, Vector2 dir)
            {
                Vector2 along = new(-dir.y, dir.x);
                float angle = KMath.Ang(dir);
                Put(Mark.Guard, at, angle, 0.3f, 6);
                Strike(at, at + along * 0.46f - dir * 0.13f, 0.017f, 0.06f, 5, 7, real: true);
                Strike(at, at - along * 0.4f - dir * 0.16f, 0.015f, 0.06f, 5, 7, real: true, after: 1);
                Scatter(at, angle + 180f, 52f, 5, 5f);
            }

            /// <summary>
            /// He turned a blow aside: four needles at the crossing, and two bolts back along the attacker's blade, two frames apart. Perfect: they go on through him into the deck, and
            /// a shade of Kage stands behind the guard.
            /// </summary>
            public void Parry(Vector2 at, Vector2 toward, bool perfect)
            {
                var foe = _f.opponent;
                Vector2 way = toward.sqrMagnitude > 1e-6f ? toward.normalized : new Vector2(Facing, 0f), hand = at + way * 0.95f;
                if (foe != null && foe.rig != null)
                {
                    // along his weapon to the hand that holds it, if that is where the drawing has it
                    Vector2 grip = foe.SeenWeapon(0f), to = grip - at;
                    if (to.sqrMagnitude is > 0.3f * 0.3f and < 2.4f * 2.4f && Vector2.Dot(to, way) > 0f) hand = grip;
                }
                Vector2 side = Vector2.Perpendicular((hand - at).normalized);
                int segments = Mathf.Clamp(Mathf.RoundToInt((hand - at).magnitude / 0.14f), 5, 12);
                float k = perfect ? 1.3f : 1f;
                // the fight has the clash at his chest. It is seen where his blades cross, an arm's length ahead of his mask
                float ahead = (at.x - Feet.x) * Facing;
                if (ahead < 0.55f) at.x += (0.55f - ahead) * Facing;
                Put(Mark.Parry, at, KMath.Ang(way), perfect ? 0.6f : 0.44f, 8);
                Strike(at + side * 0.04f, hand + side * 0.09f, 0.026f * k, 0.075f, segments, 9, 1, real: true, head: 0.6f);
                Strike(at - side * 0.05f, hand - side * 0.11f + way * 0.12f, 0.021f * k, 0.09f, segments, 8, perfect ? 2 : 1, real: true, head: 0.5f, after: 2);
                Scatter(at, KMath.Ang(way), 62f, perfect ? 11 : 6, perfect ? 8f : 6f);
                Along(Ride.Main, 5, swing: false);
                Along(Ride.Off, 5, 1, false);
                if (!perfect) return;
                Vector2 through = new(foe != null ? Mathf.Lerp(hand.x, foe.Pos.x, 0.8f) + Mathf.Sign(way.x) * 0.2f : hand.x + way.x * 0.6f, Floor);
                Strike(hand, through, 0.027f, 0.12f, 9, 10, 2, real: true, tail: 0.9f, head: 0.7f, after: 3);
                Put(Mark.Deck, through, 90f, 0.3f, 8, 4);
                Shade(new Vector2(-0.46f * Facing, 0f), 8, 0.36f);
            }

            // =====================================================================================
            //  SHADES, FOOTWORK, THE KNOCK-OUT
            // =====================================================================================
            /// <summary>A heavy blow leaves a broken shade of him half a step behind. A light one leaves none: a second Kage outweighs a small cut.</summary>
            public void Swung(in SwingFx s)
            {
                if (s.window == null || s.move.id == Pass) return;
                if (s.window.sword && (s.window.heavy || s.window.launch)) Shade(new Vector2(-0.46f * s.facing, 0f), 8, 0.36f);
                if (s.move.id == "twin.dive") _dived = _own;
            }

            const string Pass = "twin.dashThrough";

            /// <summary>The Swallow Pass leaves two of them on its way through the foe, each where he was, the second thinner.</summary>
            public void Passing(int frame) { if (frame is 6 or 10) Shade(Vector2.zero, 7, frame == 6 ? 0.34f : 0.24f); }

            /// <summary>While the Dive falls. Its landing goes by this.</summary>
            public void Falling(in SwingFx s) { if (s.move.id == "twin.dive") _dived = _own; }

            void Shade(Vector2 offset, int frames, float solid, bool mirrored = false)
            {
                if (_shades < _due.Length) _due[_shades++] = new Afterimage { offset = offset, frames = frames, solid = solid, mirrored = mirrored };
            }

            /// <summary>
            /// Each frame of a dash along <paramref name="dir"/>: a bolt from chest to chest, low, high, low, on frames 0, 5 and 10, and at the first two a broken shade, the second thinner. He pushes off the deck with a swallowtail
            /// and a spit of light along it, back where he came from.
            /// </summary>
            public void Dash(int frame, float dir, bool grounded)
            {
                if (frame == 0)
                {
                    _knots = 0;
                    if (grounded)
                    {
                        Vector2 heel = new(Feet.x - 0.25f * dir, Floor);
                        Put(Mark.Deck, heel, 90f + 38f * dir, 0.28f, 7);
                        Strike(heel, heel - new Vector2(0.55f * dir, 0f), 0.016f, 0.04f, 5, 6);
                        Scatter(heel, 90f + 45f * dir, 28f, 4, 4.5f);
                    }
                }
                if (frame % 5 != 0 || frame > 10) return;
                (_knotDue, _knotUp) = (true, frame % 10 == 0 ? (grounded ? 0f : -0.12f) : grounded ? 0.22f : 0.16f);
            }

            void Knot(Vector2 at)
            {
                if (_knots > 0 && (at - _knot).sqrMagnitude > 0.2f * 0.2f)
                    Strike(_knot, at, 0.026f, 0.085f, Mathf.Clamp(Mathf.RoundToInt((at - _knot).magnitude / 0.16f), 4, 10), 10, 1 + Mathf.RoundToInt(Level), tail: 1f, head: 1f);
                _knot = at;
                _knots++;
            }

            void DashOver()
            {
                Knot(Chest);
                _knots = 0;
            }

            /// <summary>A foot comes down: a swallowtail off the deck. A landing sends a bolt along it both ways, out of the Dive twice as far.</summary>
            public void Step(Vector2 at, float weight)
            {
                at.y = Floor;
                float level = Level;
                bool dive = _own - _dived < 0.2f;
                if (weight < 0.5f && !dive)
                {
                    if (level <= 0f && (_odd = !_odd)) return;          // hardly there without the storm
                    Put(Mark.Deck, at, 90f + 40f * Facing, 0.1f + 0.1f * level, 5);
                    if (level > 0.6f) Strike(at, at + new Vector2(-Random.Range(0.3f, 0.5f) * Facing, 0f), 0.012f, 0.035f, 4, 5);
                    return;
                }
                _dived = -9f;
                float far = (dive ? 1.1f : 0.42f) + 0.25f * weight + 0.3f * level;
                Put(Mark.Deck, at, 90f, dive ? 0.42f : 0.24f, 8);
                for (int side = -1; side <= 1; side += 2)
                    Strike(at + new Vector2(0.06f * side, 0f), at + new Vector2(far * side * Random.Range(0.85f, 1.1f), 0f), dive ? 0.026f : 0.018f, 0.045f, dive ? 8 : 5, 8, dive ? 2 : 0);
                Scatter(at, 90f, 65f, dive ? 9 : 4, dive ? 6f : 4f);
            }

            /// <summary>
            /// A blow of a knock-out. Each leaves a tooth and a shade, on this side of the foe and on the other by turns. The last one: a shade on each side strikes through the foe at
            /// once, a cross of two bolts nearly three metres long, on a new path every two or three frames, and light along the deck both ways.
            /// </summary>
            public void KnockOut(int blow, bool last, Vector2 at, Vector2 dir)
            {
                float face = dir.x >= 0f ? 1f : -1f, foot = Feet.x, beyond = 2f * (at.x - foot);         // from his feet to as far beyond the foe
                bool far = blow % 2 == 1;
                if (!last)
                {
                    Put(Mark.Hit, at, KMath.Ang(dir) + (far ? 180f : 0f), 0.95f + 0.05f * blow, 9);
                    Scatter(at, KMath.Ang(dir), 80f, 6 + blow, 7f);
                    Shade(new Vector2(far ? beyond + 0.3f * face : -0.5f * face, 0f), 8, 0.36f, far);
                    Vector2 from = at + new Vector2((far ? 0.75f : -0.75f) * face, blow % 4 < 2 ? 0.34f : -0.3f);
                    Strike(from, at + (at - from) * 0.8f, 0.024f, 0.09f, 8, 9, 2, real: true, after: 1);
                    return;
                }
                Put(Mark.Heavy, at + new Vector2(0.28f * face, 0f), 0f, 1.75f, 14);
                Scatter(at, 90f, 180f, 20, 9.5f);
                Shade(new Vector2(-0.55f * face, 0f), 8, 0.42f);
                Shade(new Vector2(beyond + 0.35f * face, 0f), 8, 0.42f, true);
                // his own from his fist, down and far out behind the foe; the other one from behind the foe, short of his mask
                Strike(at + new Vector2(-0.4f * face, 0.24f), at + new Vector2(1.75f * face, -1.05f), 0.05f, 0.14f, 11, 15, 4, real: true, tail: 0.6f, head: 0.7f);
                Strike(at + new Vector2(1.65f * face, 1.05f), at + new Vector2(-0.45f * face, -0.29f), 0.05f, 0.14f, 10, 15, 4, real: true, tail: 0.6f, head: 0.7f, after: 1);
                Vector2 under = new(at.x, Floor);
                Strike(at, under, 0.03f, 0.1f, 6, 11, 1, real: true, tail: 1f, head: 1f, after: 2);
                Put(Mark.Deck, under, 90f, 0.46f, 11, 3);
                for (int side = -1; side <= 1; side += 2) Strike(under, under + new Vector2(1.5f * side, 0f), 0.026f, 0.05f, 9, 11, 1, real: true, after: 3);
                WeaponAccents.Play("VFX_Kage_Tsubame_Cross", at, 1.5f, face, owner: _f, real: true);
            }

            // =====================================================================================
            //  THE POOLS
            // =====================================================================================
            /// <param name="after">Frames until it strikes.</param>
            /// <param name="tail">Its share of the width where it starts, and <paramref name="head"/> where it ends.</param>
            /// <param name="swing">It belongs to the move he plays and goes with it.</param>
            void Strike(Vector2 a, Vector2 b, float half, float amp, int segments, int frames, int forks = 0, bool real = false, bool behind = false, Ride ride = Ride.None,
                float bow = 0f, float tail = 1f, float head = 0.25f, int after = 0, bool swing = false)
            {
                _bolts[_bolt] = new Bolt
                {
                    a = a, b = b, half = half, amp = amp, segments = Mathf.Clamp(segments, 2, MostSegments), life = frames * Frame, forks = forks, real = real, behind = behind, ride = ride,
                    bow = bow, tail = tail, head = head, swing = swing, seed = Random.value, born = (real ? _real : _own) + after * Frame, struck = _real + after * Frame,
                };
                _bolt = (_bolt + 1) % _bolts.Length;
            }

            void Put(Mark mark, Vector2 at, float angle, float size, int frames, int after = 0)
            {
                _signs[_sign] = new Sign { mark = mark, at = at, angle = angle, size = size, born = _real + after * Frame, life = frames * Frame, seed = Random.value };
                _sign = (_sign + 1) % _signs.Length;
            }

            /// <summary>Splinters thrown from a place: fast at first, then they hang and fall.</summary>
            void Scatter(Vector2 at, float angle, float spread, int count, float speed, int after = 0)
            {
                for (int i = 0; i < count; i++)
                {
                    float a = angle + Random.Range(-spread, spread) + (i % 5 == 4 ? 180f : 0f);
                    _sparks[_spark] = new Spark
                    {
                        at = at, way = KMath.Dir(a) * (speed * Random.Range(0.45f, 1.2f)), born = _real + after * Frame, life = Random.Range(6f, 12f) * Frame,
                        size = Random.Range(0.8f, 1.25f), white = i % 3 != 0,
                    };
                    _spark = (_spark + 1) % _sparks.Length;
                }
            }
        }

        // =====================================================================================
        //  THE SHADE
        // =====================================================================================
        /// <summary>
        /// His outline as he is drawn now, in flat blue, torn into slivers by cuts that lean one way and the other, left standing <paramref name="offset"/> metres away for
        /// <paramref name="hold"/> seconds. <paramref name="solid"/> is how much of the stage behind it is covered.
        /// </summary>
        void TsubameShade(TsubameStorm storm, FighterRig rig, Vector2 offset, float hold, float solid, bool mirrored)
        {
            if (rig == null) return;
            var root = rig.Snapshot(TsubameBlue, FightBuilder.FoeSortOrder - 40, silhouette: true);
            root.transform.SetParent(transform, true);
            var pictures = root.GetComponentsInChildren<MeshRenderer>();
            var fx = new TsubameShadeFx { storm = storm, go = root, pictures = pictures, hold = hold, life = hold, solid = solid };
            if (pictures.Length == 1)
            {
                var body = pictures[0];
                var filter = body.GetComponent<MeshFilter>();
                if (!root.TryGetComponent<MeshOwner>(out var owner)) owner = root.AddComponent<MeshOwner>();
                float scale = Mathf.Max(0.01f, Mathf.Abs(body.transform.lossyScale.y)), seed = Random.value;
                var whole = filter.sharedMesh;
                var some = TsubameTorn(whole, scale, seed, 0);
                var rest = TsubameTorn(whole, scale, seed, 1);
                owner.meshes.Add(some);
                owner.meshes.Add(rest);
                filter.sharedMesh = some;
                if (mirrored)
                {
                    var size = body.transform.localScale;
                    body.transform.localScale = new Vector3(-size.x, size.y, size.z);
                }
                // half of the slivers are gone before the others
                fx.first = MeshKit.MakeRenderer("Slivers", root.transform, rest, body.sharedMaterial, body.sortingOrder);
                fx.first.transform.SetPositionAndRotation(body.transform.position, body.transform.rotation);
                fx.first.transform.localScale = body.transform.localScale;
            }
            root.transform.position += (Vector3)offset;
            _live.Add(fx);
            fx.Paint();
        }

        static readonly System.Collections.Generic.List<Vector3> TsubameV = new(), TsubameP = new(), TsubameQ = new();
        static readonly System.Collections.Generic.List<Vector2> TsubameUv = new(), TsubamePu = new(), TsubameQu = new();
        static readonly System.Collections.Generic.List<int> TsubameT = new();

        /// <summary>
        /// Every second sliver of a picture: strips of it 5 to 11 cm high between cuts that lean by turns, pulled a little to the side, with gaps as high between them.
        /// <paramref name="which"/> is the first or the second half of them. <paramref name="scale"/>: metres of one of the mesh's units.
        /// </summary>
        static Mesh TsubameTorn(Mesh picture, float scale, float seed, int which)
        {
            TsubameV.Clear(); TsubameUv.Clear(); TsubameT.Clear();
            Vector3[] points = picture.vertices;
            Vector2[] uvs = picture.uv;
            int[] triangles = picture.triangles;
            var box = picture.bounds;
            float middle = box.center.x, low = box.min.y;
            for (int band = 0; low < box.max.y && band < 40; band++)
            {
                float thick = Mathf.Lerp(0.05f, 0.11f, Hash(band * 3, seed)) / scale, gap = Mathf.Lerp(0.05f, 0.1f, Hash(band * 5 + 1, seed)) / scale;
                float high = low + thick, leanLow = (band % 2 == 0 ? 1f : -1f) * Mathf.Lerp(0.03f, 0.12f, Hash(band * 7, seed)), leanHigh = leanLow * -0.6f;
                if (band % 2 == which)
                {
                    float pull = (Hash(band * 11, seed) - 0.5f) * 0.12f / scale;
                    for (int t = 0; t + 2 < triangles.Length; t += 3)
                    {
                        TsubameP.Clear(); TsubamePu.Clear();
                        for (int k = 0; k < 3; k++) { TsubameP.Add(points[triangles[t + k]]); TsubamePu.Add(uvs[triangles[t + k]]); }
                        TsubameClip(middle, low, leanLow, 1f);
                        TsubameClip(middle, high, leanHigh, -1f);
                        int from = TsubameV.Count;
                        for (int k = 0; k < TsubameP.Count; k++) { TsubameV.Add(TsubameP[k] + new Vector3(pull, 0f, 0f)); TsubameUv.Add(TsubamePu[k]); }
                        for (int k = 2; k < TsubameP.Count; k++) { TsubameT.Add(from); TsubameT.Add(from + k - 1); TsubameT.Add(from + k); }
                    }
                }
                low = high + gap;
            }
            var mesh = new Mesh { name = picture.name + " torn" };
            mesh.SetVertices(TsubameV);
            mesh.SetUVs(0, TsubameUv);
            var white = new Color[TsubameV.Count];
            for (int i = 0; i < white.Length; i++) white[i] = Color.white;
            mesh.SetColors(white);
            mesh.SetTriangles(TsubameT, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Keeps what of the corners in <see cref="TsubameP"/> lies above (<paramref name="side"/> 1) or below (-1) a leaning line.</summary>
        static void TsubameClip(float middle, float height, float lean, float side)
        {
            float Over(Vector3 p) => (p.y - height - (p.x - middle) * lean) * side;
            TsubameQ.Clear(); TsubameQu.Clear();
            int n = TsubameP.Count;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                float a = Over(TsubameP[i]), b = Over(TsubameP[j]);
                if (a >= 0f) { TsubameQ.Add(TsubameP[i]); TsubameQu.Add(TsubamePu[i]); }
                if (a >= 0f == b >= 0f) continue;
                float t = a / (a - b);
                TsubameQ.Add(Vector3.Lerp(TsubameP[i], TsubameP[j], t));
                TsubameQu.Add(Vector2.Lerp(TsubamePu[i], TsubamePu[j], t));
            }
            TsubameP.Clear(); TsubamePu.Clear();
            TsubameP.AddRange(TsubameQ); TsubamePu.AddRange(TsubameQu);
        }

        /// <summary>It stands quite still. Halfway through half of its slivers are out, and then the rest. It never fades.</summary>
        sealed class TsubameShadeFx : Fx
        {
            public TsubameStorm storm;
            public MeshRenderer[] pictures;
            public MeshRenderer first;
            public float hold, solid;

            public void Hurry(float left) => life = Mathf.Min(life, t + left);

            public void Paint()
            {
                var block = _sharedMpb ??= new MaterialPropertyBlock();
                foreach (var picture in pictures) Colour(picture, picture, block);
                if (pictures.Length > 0) Colour(first, pictures[0], block);
                block.Clear();          // the stars share it, and must not take his sheet for their own
            }

            void Colour(MeshRenderer one, MeshRenderer sheet, MaterialPropertyBlock block)
            {
                if (one == null || sheet == null) return;
                sheet.GetPropertyBlock(block);
                block.SetVector(MeshKit.PropColor, new Vector4(1f, 1f, 1f, solid));
                block.SetColor(MeshKit.PropFlashColor, Color.Lerp(TsubameBlue, TsubameBody, 0.85f));
                block.SetFloat(MeshKit.PropFlash, 1f);
                one.SetPropertyBlock(block);
            }

            public override void Tick(float u) { if (first != null && t > hold * 0.5f) first.enabled = false; }
        }
    }
}
