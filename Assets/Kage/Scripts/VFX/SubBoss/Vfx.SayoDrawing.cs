using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Places on Sayo's drawing. While she has no sprite set they come from her rig. Her kodachi spends her first stance in its scabbard, so an effect on the
    /// blade asks <see cref="BladeOut"/> first and takes the scabbard's mouth while it is not.
    /// </summary>
    internal static class SayoAnchors
    {
        /// <summary>
        /// Her drawing at the frame the fight has reached, or null while her part set draws her. Cues run before the pictures of a frame are chosen, so a move's frame is
        /// shown first, its slide included, without moving the drawing's clock.
        /// </summary>
        internal static SpriteBridge Now(Fighter f)
        {
            var s = f != null ? f.Sprites : null;
            if (s != null && f.IsAttacking && !f.rig.PaintingHeld)
            {
                var (clip, exposure) = s.Shows(f.move);
                if (clip != s.Clip || exposure != s.Exposure) s.Draw(0f);
            }
            return s;
        }

        /// <summary>A place on the kodachi, 0 at the grip to 1 at the point, wherever it is: in her hand or in the scabbard.</summary>
        internal static Vector2 Blade(Fighter f, float along) =>
            Now(f) is { } s ? s.Weapon(along) : f.rig.World(B.Sword, Vector2.Lerp(f.BladeBaseLocal, f.BladeTipLocal, along));

        internal static Vector2 Point(Fighter f, SpritePoint point, B bone, Vector2 local = default) =>
            Now(f) is { } s && s.Point(point, out var at, out _) ? at : f.rig.World(bone, local);

        internal static Vector2 Eyes(Fighter f) => Point(f, SpritePoint.Eyes, B.Head, new Vector2(.06f, .06f));
        internal static Vector2 Chest(Fighter f) => Point(f, SpritePoint.Chest, B.Chest);
        internal static Vector2 Hips(Fighter f) => Point(f, SpritePoint.Hips, B.Hips);
        internal static Vector2 HandR(Fighter f) => Point(f, SpritePoint.HandR, B.HandF);
        internal static Vector2 HandL(Fighter f) => Point(f, SpritePoint.HandL, B.HandN);

        /// <summary>The deck under her: under one of her boots, or under the middle of the drawing.</summary>
        internal static Vector2 Floor(Fighter f, SpritePoint? boot = null)
        {
            float y = f.Grounded ? f.Pos.y : f.rig.groundY;
            if (Now(f) is not { } s) return new Vector2(f.Pos.x, y);
            return new Vector2(boot.HasValue && s.Point(boot.Value, out var at, out _) ? at.x : s.X, y);
        }

        /// <summary>The mouth of the scabbard, at her hip or in her left hand.</summary>
        internal static Vector2 Mouth(Fighter f) =>
            Now(f) is { } s && s.Point(SpritePoint.Scabbard, out var at, out _) ? at : f.rig.World(B.Hips, new Vector2(.12f, .02f));

        /// <summary>A place along the scabbard, 0 where her hand takes it to 1 at its capped end. False on the rig, which has none.</summary>
        internal static bool Scabbard(Fighter f, float along, out Vector2 at)
        {
            at = default;
            if (Now(f) is not { } s) return false;
            var image = s.Clip.images[s.Clip.At(s.Exposure)];
            if (image.Off_Hilt is not { Length: 2 } || image.Off_Tip is not { Length: 2 }) return false;
            at = Vector2.LerpUnclamped(On(s, s.Clip, image.Off_Hilt, s.Stands), On(s, s.Clip, image.Off_Tip, s.Stands), along);
            return true;
        }

        internal static Vector2 On(SpriteBridge s, SpriteClip clip, float[] uv, Vector2 feet) => SpriteFighterView.Anchor(clip, uv, feet, s.Facing, s.Scale);

        /// <summary>Metres of steel that stand out of the scabbard in the drawing on show: 0 while it is shut, the whole blade once it is out. The rig's sword is always drawn.</summary>
        internal static float Bared(Fighter f)
        {
            if (Now(f) is not { } s) return 1f;
            var image = s.Clip.images[s.Clip.At(s.Exposure)];
            if (!Sheathed(s, s.Clip, image)) return 1f;
            return s.Point(SpritePoint.Guard, out var guard, out _) && s.Point(SpritePoint.Scabbard, out var mouth, out _) ? (guard - mouth).magnitude : 0f;
        }

        /// <summary>The blade is free of the scabbard.</summary>
        internal static bool BladeOut(Fighter f) => Now(f) is not { } s || !Sheathed(s, s.Clip, s.Clip.images[s.Clip.At(s.Exposure)]);

        /// <summary>
        /// Whether the point of the kodachi is still inside the scabbard in <paramref name="image"/>. The scabbard is modelled in the sword's own axes, so a blade that is in it lies along
        /// it. A drawing without a scabbard goes by the guard, which stands on the mouth.
        /// </summary>
        internal static bool Sheathed(SpriteBridge s, SpriteClip clip, SpriteDrawing image)
        {
            if (image.Off_Hilt is { Length: 2 } && image.Off_Tip is { Length: 2 })
            {
                Vector2 a = On(s, clip, image.Off_Hilt, Vector2.zero), b = On(s, clip, image.Off_Tip, Vector2.zero);
                Vector2 grip = On(s, clip, image.Blade_Hilt, Vector2.zero), tip = On(s, clip, image.Blade_Tip, Vector2.zero);
                Vector2 way = b - a, blade = tip - grip;
                float along = Mathf.Clamp01(Vector2.Dot(tip - a, way) / Mathf.Max(1e-4f, way.sqrMagnitude));
                return (a + way * along - tip).magnitude < .045f && Vector2.Dot(way, blade) > .985f * way.magnitude * blade.magnitude;
            }
            return s.Point(image, SpritePoint.Guard, out var guard, out _) && s.Point(image, SpritePoint.Scabbard, out var mouth, out _) && (guard - mouth).sqrMagnitude < .02f * .02f;
        }
    }

    /// <summary>
    /// One cut of the Quiet Kodachi, painted along the path its drawn point took. It has a rhythm no other blade here has: a silver flash for as long as the steel passes, then a line as
    /// thin as a hair, and only then, late, the cut opens. Indigo night shows between a silver lip and a pink one, and it closes from both ends. Flat and hard-edged like her drawings;
    /// it gets narrower, never paler. Every place on it goes by the moment the blade passed there, so the opening runs along the cut after the sword.
    /// </summary>
    internal sealed class SayoCut
    {
        /// <summary>Half the width of the flash and of the late opening, metres, and how long after the blade the cut has closed again, seconds.</summary>
        internal struct Style
        {
            public float flash, open, life;
            /// <summary>How far a level cut, or one straight out of the scabbard, bows towards the viewer, of its length.</summary>
            public float bow;
            /// <summary>The longest path shown, metres back from the point.</summary>
            public float length;
            /// <summary>A thrust: its cut lies along the blade, not along the way the point took.</summary>
            public bool thrust;
            /// <summary>The steel side of the flash and the outer lip, its other side and the inner lip.</summary>
            public Color lit, back;
        }

        struct Sample { public Vector2 grip, tip; public float time; }

        const int Max = 28, Fine = 8, N = 44;
        readonly Sample[] _s = new Sample[Max];
        readonly float _face;
        int _n;
        bool _drawn;                                        // it begins at the mouth of the scabbard

        // Worked out and used within one call, on the main thread.
        static readonly Sample[] Dense = new Sample[(Max - 1) * Fine + 1];
        static readonly float[] Along = new float[Dense.Length];
        static readonly Vector2[] P = new Vector2[N], Q = new Vector2[N], Across = new Vector2[N];
        static readonly float[] Born = new float[N], Flash = new float[N], Open = new float[N];

        internal SayoCut(float face) => _face = face >= 0f ? 1f : -1f;

        internal int Count => _n;
        internal Vector2 Tip => _s[_n - 1].tip;
        internal float LastTime => _s[_n - 1].time;
        /// <summary>Metres the point has travelled.</summary>
        internal float Travel { get; private set; }
        /// <summary>The way the point went last.</summary>
        internal Vector2 Way => _n > 1 ? _s[_n - 1].tip - _s[_n - 2].tip : Vector2.zero;

        /// <summary>The cut comes out of the scabbard: it begins at <paramref name="mouth"/>.</summary>
        internal void Begin(Vector2 mouth, Vector2 towards, float time)
        {
            _drawn = true;
            Add(mouth, mouth + (towards - mouth).normalized * .04f, time);
        }

        /// <summary>
        /// The next place of the sword. False, and nothing kept, when it has turned back: the cut is over. <paramref name="sure"/> when it is known to belong to the swing.
        /// </summary>
        internal bool Add(Vector2 grip, Vector2 tip, float time, bool sure = false)
        {
            if (_n > 0)
            {
                Vector2 step = tip - _s[_n - 1].tip;
                float far = step.magnitude;
                if (far < .03f) return true;
                if (!sure && _n > (_drawn ? 2 : 1) && !CutPath.SameSwing(_s[_n - 2].grip, _s[_n - 2].tip, _s[_n - 1].grip, _s[_n - 1].tip, grip, tip)) return false;
                Travel += far;
            }
            if (_n == Max)
            {
                _n--;
                System.Array.Copy(_s, 1, _s, 0, _n);
            }
            _s[_n++] = new Sample { grip = grip, tip = tip, time = time };
            return true;
        }

        internal bool Gone(float now, float life) => _n == 0 || now - _s[_n - 1].time > life;

        /// <summary>Works out the path: round the grip between two drawings, then even steps along it, then rounded. False when it is too short to be a cut.</summary>
        bool Shape(float floor, in Style style)
        {
            if (_n < 2) return false;
            if (style.thrust) { Straight(floor); return true; }
            int n = 0;
            for (int k = 0; k + 1 < _n; k++)
            {
                var a = _s[k];
                var b = _s[k + 1];
                Vector2 ra = a.tip - a.grip, rb = b.tip - b.grip;
                float la = ra.magnitude, lb = rb.magnitude, angle = KMath.Ang(ra), turn = Mathf.DeltaAngle(angle, KMath.Ang(rb));
                // Between two drawings the blade may turn more than half round. Her blows all pass in front of her, never behind her back; straight under or over her is neither.
                if (Mathf.Abs(turn) > 120f && KMath.Dir(angle + turn * .5f).x * _face < -.3f) turn -= Mathf.Sign(turn) * 360f;
                bool swing = Mathf.Min(la, lb) > .3f && Mathf.Abs(turn) > 10f;      // a blade that points at the camera has no angle worth following
                for (int i = 0; i < Fine; i++)
                {
                    float t = i / (float)Fine;
                    Vector2 grip = Vector2.Lerp(a.grip, b.grip, t);
                    Dense[n++] = new Sample
                    {
                        grip = grip, time = Mathf.Lerp(a.time, b.time, t),
                        tip = swing ? grip + KMath.Dir(angle + turn * t) * Mathf.Lerp(la, lb, t) : Vector2.Lerp(a.tip, b.tip, t),
                    };
                }
            }
            Dense[n++] = _s[_n - 1];
            Along[0] = 0f;
            for (int i = 1; i < n; i++) Along[i] = Along[i - 1] + (Dense[i].tip - Dense[i - 1].tip).magnitude;
            float total = Along[n - 1];
            if (total < .25f) return false;
            float start = Mathf.Max(0f, total - style.length);
            int j = 0;
            for (int i = 0; i < N; i++)
            {
                float at = Mathf.Lerp(start, total, i / (N - 1f));
                while (j < n - 2 && Along[j + 1] < at) j++;
                float t = Mathf.InverseLerp(Along[j], Along[j + 1], at);
                P[i] = Vector2.Lerp(Dense[j].tip, Dense[j + 1].tip, t);
                Q[i] = Vector2.Lerp(Dense[j].grip, Dense[j + 1].grip, t);
                Born[i] = Mathf.Lerp(Dense[j].time, Dense[j + 1].time, t);
                P[i].y = Mathf.Max(floor, P[i].y);
            }
            // A level cut comes round between her and the camera, and so does every draw: the straight line between two drawings bows downwards, towards the viewer.
            Vector2 chord = P[N - 1] - P[0], down = new Vector2(chord.y, -chord.x);
            if (down.y > 0f) down = -down;
            float level = _drawn ? 1.2f : Mathf.InverseLerp(.6f, 1.2f, Mathf.Abs(chord.x)) * Mathf.InverseLerp(.6f, .35f, Mathf.Abs(chord.y) / Mathf.Max(.01f, Mathf.Abs(chord.x)));
            level *= style.bow * Mathf.InverseLerp(1.45f, 1.1f, (total - start) / Mathf.Max(.01f, chord.magnitude));
            for (int i = 1; i < N - 1; i++)
            {
                P[i] += down * (level * Mathf.Sin(i / (N - 1f) * Mathf.PI));
                P[i].y = Mathf.Max(floor, P[i].y);
            }
            // Round it between its ends.
            for (int pass = 0; pass < 28; pass++)
            {
                Vector2 before = P[0];
                for (int i = 1; i < N - 1; i++)
                {
                    Vector2 here = P[i];
                    P[i] = before * .25f + here * .5f + P[i + 1] * .25f;
                    before = here;
                }
            }
            // The hand's side of it: one side for the whole cut, or it would turn over where the blade passes the hand.
            float side = 0f;
            for (int i = 0; i < N; i++)
            {
                Vector2 track = P[Mathf.Min(N - 1, i + 1)] - P[Mathf.Max(0, i - 1)];
                track = track.sqrMagnitude > 1e-10f ? track.normalized : Vector2.right;
                Across[i] = new Vector2(-track.y, track.x);
                side += Vector2.Dot(Across[i], Q[i] - P[i]);
            }
            if (side < 0f)
                for (int i = 0; i < N; i++) Across[i] = -Across[i];
            return true;
        }

        /// <summary>A thrust: from behind the guard to a little past the point, along the blade as it stands in the last drawing.</summary>
        void Straight(float floor)
        {
            var last = _s[_n - 1];
            Vector2 d = (last.tip - last.grip).normalized, a = last.grip - d * .25f, b = last.tip + d * .35f, across = new Vector2(-d.y, d.x);
            for (int i = 0; i < N; i++)
            {
                float u = i / (N - 1f);
                P[i] = Vector2.Lerp(a, b, u);
                P[i].y = Mathf.Max(floor, P[i].y);
                Q[i] = P[i] - across;
                Across[i] = -across;
                Born[i] = Mathf.Lerp(_s[0].time, last.time, u);
            }
        }

        /// <summary>
        /// What is painted: the flash of the passing steel, in front of everybody; the white line in it (additive); or the hair and the late opening, which belong behind both fighters, for
        /// there is night in it and Kage is black.
        /// </summary>
        internal enum Pass { Flash, Core, Night }

        /// <summary>Paints one <paramref name="pass"/> of it as it is at <paramref name="now"/>. The night doesn't stand: it is eaten away in teeth, from where the blade came from to where it went.</summary>
        internal void Draw(Ribbon ink, float now, in Style style, float floor, Pass pass)
        {
            if (Gone(now, style.life) || !Shape(floor, style)) return;
            for (int i = 0; i < N; i++)
            {
                float u = i / (N - 1f), age = now - Born[i];
                float body = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pow(u, 1.5f) * Mathf.PI)), .7f);       // widest past the middle, pointed at both ends
                if (pass != Pass.Night)
                {
                    Flash[i] = style.flash * body * (1f - Vfx.Ramp(.025f, .07f, age));
                    Open[i] = 0f;
                    continue;
                }
                float eaten = Vfx.Ramp(style.life * .45f, style.life, age), tooth = Mathf.Repeat(u * 7f, 1f), left = Mathf.Clamp01(1f - eaten * (1f + .9f * tooth));
                Open[i] = style.open * Mathf.Sin(u * Mathf.PI) * Vfx.Ramp(.04f, .07f, age) * left;
                Flash[i] = age < .025f ? 0f : .008f * Mathf.Min(1f, 12f * Mathf.Min(u, 1f - u)) * left;        // the hair between the two
            }
            if (pass == Pass.Core)
            {
                ink.Break();
                for (int i = 0; i < N; i++)
                {
                    float w = Flash[i] * .42f;
                    if (Open[i] > .004f || w < .002f) { ink.Break(); continue; }
                    Band(ink, i, -w * .25f, w, Vfx.SayoSilver);
                }
                return;
            }
            const float Edge = .015f;
            Strip(ink, 0, Edge, Vfx.SayoInk);
            Strip(ink, 1, 0f, Vfx.SayoNight);
            Strip(ink, 2, 0f, style.back);
            Strip(ink, 3, 0f, style.lit);
        }

        void Strip(Ribbon rib, int layer, float edge, Color c)
        {
            rib.Break();
            for (int i = 0; i < N; i++)
            {
                float f = Flash[i], o = Open[i], from, to;
                if (Mathf.Max(f, o) < .003f) { rib.Break(); continue; }      // thinner than this it is a row of dots
                float e = Mathf.Min(edge, 2f * Mathf.Max(f, o));
                float lip = Mathf.Min(.016f, o * .5f);
                if (layer == 0) { from = -Mathf.Max(f * .35f, o + lip) - e; to = Mathf.Max(f, o + lip) + e; }
                else if (layer == 1) { from = -o; to = o; if (o < .002f) { rib.Break(); continue; } }
                else if (layer == 2)
                {
                    // the pink edge of the kodachi: behind the flash, then the inner lip
                    if (o > .002f) { from = o; to = o + lip; }
                    else { from = f * .45f; to = f; if (f < .008f) { rib.Break(); continue; } }
                }
                else if (o > .002f) { from = -o - lip; to = -o; }
                else { from = -f * .35f; to = f < .008f ? f : f * .5f; }
                Band(rib, i, from, to, c);
            }
        }

        // From a to b metres across the path, towards the hand.
        static void Band(Ribbon rib, int i, float a, float b, Color c) => rib.Add(P[i] + Across[i] * a, P[i] + Across[i] * b, c, c);
    }

    /// <summary>
    /// Follows Sayo's drawn weapons and leaves a <see cref="SayoCut"/> for every blow they strike, in every move of hers, with no cue asked for: the kodachi in her right hand, the scabbard
    /// in her left, and both when a blow is both. It goes through every drawing of the swing: the ones before the blow that belong to it, and any a slow screen skipped. A blade that is in
    /// the scabbard, gone or out of sight cuts nothing.
    /// </summary>
    public sealed class SayoBladeTrail : WeaponTrail
    {
        readonly Fighter _f;
        readonly Hand _sword, _scabbard;

        public SayoBladeTrail(Fighter f) => (_f, _sword, _scabbard) = (f, new Hand(f, false), new Hand(f, true));

        public override void Tick(bool emit, Vector2 a, Vector2 b)
        {
            if (_f == null) return;
            _sword.Tick();
            _scabbard.Tick();
        }

        // The cuts live in the shared effect ribbons and close by themselves.
        public override void Dispose() { }

        sealed class Hand
        {
            const int Lead = 7;                             // drawings before the blow that may belong to its swing
            const int Held = 5;                             // drawings the blade may have stood still in already when the blow goes live
            const float Step = 1f / 45f;

            readonly Fighter _f;
            readonly bool _off;
            SayoCut _cut;
            HitWindow _of;                                  // the blow the live cut belongs to
            MoveDef _move;
            SpriteClip _clip;
            int _slot, _entry = -1;
            Vector2 _stands;

            public Hand(Fighter f, bool off) => (_f, _off) = (f, off);

            /// <summary>The blow of this hand that is live. What the blade does after its last frame is getting ready again, and no cut.</summary>
            HitWindow Blow()
            {
                if (!_f.IsAttacking || _f.move == null) return null;
                foreach (var w in _f.move.hits)
                    if (_f.moveFrame >= w.from && _f.moveFrame <= w.to && (_off ? Vfx.SayoScabbardStrikes(w) : Vfx.SayoBladeStrikes(w))) return w;
                return null;
            }

            public void Tick()
            {
                var v = Vfx.I;
                var w = Blow();
                if (v == null || w == null || _f.Vanished) { _cut = null; _of = null; return; }
                float now = Vfx.SayoClock;
                bool fresh = _of != w || _entry != _f.StateEntries || _move != _f.move;
                var s = _f.Sprites;
                if (fresh && s != null && !Seen(s, s.Clip, s.Clip.Slot(s.Exposure))) { _cut = null; return; }      // not free yet: its cut begins when it is
                if (fresh)
                {
                    (_of, _entry, _move) = (w, _f.StateEntries, _f.move);
                    _cut = new SayoCut(_f.facing);
                    v.SayoPaint(_cut, Vfx.SayoStyle(w, _off), _f);
                }
                if (_cut == null) return;
                if (s == null)
                {
                    Vector2 grip = _off ? _f.rig.World(B.HandN, _f.NearBladeBaseLocal) : SayoAnchors.Blade(_f, 0f);
                    if (!_cut.Add(grip, _off ? _f.rig.World(B.HandN, _f.NearBladeTipLocal) : SayoAnchors.Blade(_f, 1f), now)) _cut = null;
                    return;
                }
                if (!s.Body.enabled || s.Body.forceRenderingOff || !fresh && s.Clip != _clip) { _cut = null; return; }
                Follow(s, now, fresh);
            }

            void Follow(SpriteBridge s, float now, bool fresh)
            {
                var clip = s.Clip;
                int slot = clip.Slot(s.Exposure);
                Vector2 stands = s.Stands;
                if (fresh)
                {
                    // The fight may reach the blow a drawing or two after the blade has: go back to the drawing it arrived in, or it would look as if it had never moved.
                    int first = slot;
                    while (first > 0 && slot - first < Held && Seen(s, clip, first - 1) && (Tip(s, clip, first - 1, stands) - Tip(s, clip, first, stands)).magnitude < .1f) first--;
                    int came = first;
                    Vector2 grip1 = Grip(s, clip, first, stands), tip1 = Tip(s, clip, first, stands), grip2 = grip1, tip2 = tip1;
                    bool born = false;                      // it left the scabbard inside this swing
                    while (first > 0 && came - first < Lead)
                    {
                        if (!Seen(s, clip, first - 1)) { born = !_off; break; }
                        Vector2 grip = Grip(s, clip, first - 1, stands), tip = Tip(s, clip, first - 1, stands);
                        // Only just out and still pointing back past her hip: the cut begins at the mouth of the scabbard, not at a point behind her.
                        if (!_off && Vector2.Dot(tip - grip, tip1 - grip1) < 0f && JustDrawn(s, clip, first - 1)) { born = true; break; }
                        if ((tip - tip1).magnitude < .1f || first < came && !CutPath.SameSwing(grip, tip, grip1, tip1, grip2, tip2)) break;      // still, or drawing back
                        (grip2, tip2, grip1, tip1) = (grip1, tip1, grip, tip);
                        first--;
                    }
                    if (born && s.Point(Image(clip, first), SpritePoint.Scabbard, out var mouth, out _) && (tip1 - mouth).magnitude > .1f)
                        _cut.Begin(mouth, tip1, now - (slot - first + 1) * Step);
                    for (int at = first; at <= slot; at++) _cut.Add(Grip(s, clip, at, stands), Tip(s, clip, at, stands), now - (slot - at) * Step, true);
                }
                else
                {
                    float from = _cut.Count > 0 ? Mathf.Max(_cut.LastTime, now - 1f / 30f) : now;
                    for (int at = _slot + 1; at <= slot; at++)
                    {
                        float t = (at - _slot) / (float)(slot - _slot);
                        Vector2 feet = Vector2.Lerp(_stands, stands, t);
                        if (Seen(s, clip, at) && _cut.Add(Grip(s, clip, at, feet), Tip(s, clip, at, feet), Mathf.Lerp(from, now, t))) continue;
                        _cut = null;
                        break;
                    }
                }
                (_clip, _slot, _stands) = (clip, slot, stands);
            }

            static SpriteDrawing Image(SpriteClip clip, int slot) => clip.images[clip.drawings[slot]];

            /// <summary>The sword was in the scabbard a few drawings before this one.</summary>
            static bool JustDrawn(SpriteBridge s, SpriteClip clip, int slot)
            {
                for (int at = slot - 1; at >= 0 && slot - at <= 4; at--)
                    if (SayoAnchors.Sheathed(s, clip, Image(clip, at))) return true;
                return false;
            }

            /// <summary>This hand holds its weapon free in that drawing.</summary>
            bool Seen(SpriteBridge s, SpriteClip clip, int slot)
            {
                var image = Image(clip, slot);
                return _off ? image.Off_Hilt is { Length: 2 } && image.Off_Tip is { Length: 2 } : !SayoAnchors.Sheathed(s, clip, image);
            }

            Vector2 Grip(SpriteBridge s, SpriteClip clip, int slot, Vector2 feet) => SayoAnchors.On(s, clip, _off ? Image(clip, slot).Off_Hilt : Image(clip, slot).Blade_Hilt, feet);
            Vector2 Tip(SpriteBridge s, SpriteClip clip, int slot, Vector2 feet) => SayoAnchors.On(s, clip, _off ? Image(clip, slot).Off_Tip : Image(clip, slot).Blade_Tip, feet);
        }
    }
}
