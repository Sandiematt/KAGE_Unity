using System;
using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The rage art of a weapon (docs/legendary-arts.md, docs/weapon-styles.md): the Rage Art button with a full Rage bar. One subclass in a file of its own
    /// for each weapon, found by <see cref="WeaponId"/>. How great it is goes by the weapon's tier: Legendary, Epic, Rare. The one common weapon and bare
    /// hands have none. The core around it is Fighter.RageArt.cs.
    /// <list type="bullet">
    /// <item><b>The clock.</b> <see cref="Frame"/> runs on every frame from 1 to <see cref="Total"/>, 60 a second. Hit-stop holds it and slow motion
    /// stretches it. Kage is in <see cref="FState.Ultimate"/>: nothing touches him and he passes through everybody.</item>
    /// <item><b>The world</b> is held from the first frame until <see cref="Finish"/>: foes, projectiles, hazards. What Kage owns goes on.</item>
    /// <item><b>The blows</b> cannot be blocked or parried. Nobody falls before the finisher: <see cref="Blow"/> and <see cref="BlowAround"/> leave a
    /// foe its last point, so the knock-out always comes with <see cref="Finish"/>.</item>
    /// <item><b>His place.</b> There is no gravity in an art: he is where <see cref="Place"/> and <see cref="Move"/> put him. On the deck the clip's
    /// own travel carries him on, so his feet stay planted (<see cref="Strides"/>).</item>
    /// <item><b>His picture</b> is the clip <see cref="Clip"/>, timed by <see cref="Exposures"/>. A set that lacks it shows the <see cref="StandIn"/>s.</item>
    /// <item><b>The end.</b> However the art ends (its last frame, a new round, a story scene, his removal), <see cref="End"/> runs once and the core
    /// gives back the world, the camera, the HUD, the scene and the foe. The art itself only lets go of what it made.</item>
    /// </list>
    /// An art that throws an exception is logged and cut short; the fight goes on.
    /// </summary>
    public abstract class RageArt
    {
        // =====================================================================================
        //  WHAT AN ART SAYS OF ITSELF
        // =====================================================================================
        /// <summary>The weapon it belongs to: "nichirin", "iwakudaki".</summary>
        public abstract string WeaponId { get; }
        /// <summary>Its name and kanji on the band, and the word slammed onto the screen by the finisher.</summary>
        public abstract string Name { get; }
        public abstract string Kanji { get; }
        public abstract string Word { get; }
        /// <summary>Frames in all, at 60 a second.</summary>
        public abstract int Total { get; }
        /// <summary>The sprite clip that shows it whole.</summary>
        public abstract string Clip { get; }
        /// <summary>The move id its blows are published with.</summary>
        public virtual string Id => Clip;
        /// <summary>
        /// Which exposure of the clip each frame of the art shows, straight lines in between: {(0, 0), (40, 12), (58, 14.5f)}. Two frames with the same
        /// exposure hold a picture. Null spreads the clip evenly over <see cref="Total"/>.
        /// </summary>
        public virtual (int frame, float exposure)[] Exposures => null;
        /// <summary>Seconds the band with its name takes to cross the screen.</summary>
        public virtual float BandSeconds => 1.05f;
        /// <summary>Its knock-out has no star of light and no rings over it, only what the art itself shows there.</summary>
        public virtual bool QuietKnockOut => false;
        /// <summary>It is a boss's: the HUD's band and word are not shown for it, and it says its name itself (<see cref="SayWord"/>). Kage's all leave it off.</summary>
        public virtual bool OwnTitles => false;
        /// <summary>The finisher has landed: the word on the screen.</summary>
        protected virtual void SayWord(Hud hud) => hud.ArtWord(this);
        /// <summary>The damage of a blow of <paramref name="dmg"/> on <paramref name="foe"/>: times his weapon and his gear.</summary>
        internal virtual int Weigh(Fighter by, Fighter foe, int dmg) => DamageCalc.For(by, foe, dmg, false, true);
        /// <summary>On the deck the clip's travel moves him with it. Turn it off for a clip whose travel is only drift.</summary>
        protected virtual bool Strides => true;

        // =====================================================================================
        //  THE BEATS
        // =====================================================================================
        /// <summary>Once, before the first frame: the world is held, he faces the foe, the band is on its way.</summary>
        protected virtual void Begin() { }
        /// <summary>One frame of the art, 1 to <see cref="Total"/>. Every frame is given once and none is skipped.</summary>
        protected abstract void Frame(int f);
        /// <summary>Every drawn frame, after Kage is drawn: <paramref name="dt"/> seconds of the game's time and <paramref name="real"/> real ones since the last.</summary>
        protected virtual void Draw(float dt, float real) { }
        /// <summary>It is over, or <paramref name="cut"/> short. Let go of every effect the art still has.</summary>
        protected virtual void End(bool cut) { }

        // =====================================================================================
        //  WHAT IT CAN READ
        // =====================================================================================
        protected Fighter Kage { get; private set; }
        /// <summary>The foe it was started on. It may be gone: ask <see cref="Live"/>.</summary>
        protected Fighter Foe { get; private set; }
        /// <summary>The frame it is at.</summary>
        protected int F { get; private set; }
        /// <summary>The foe is still there to be struck.</summary>
        protected bool Live => Fighter.ArtLive(Foe);
        /// <summary>The finisher has landed: the world runs again.</summary>
        public bool Finished { get; private set; }
        /// <summary>The finisher knocked the foe out.</summary>
        public bool Killed { get; private set; }
        protected float Facing => Kage.facing;
        /// <summary>+1 when the foe is on his right, -1 on his left.</summary>
        protected float Side => Mathf.Abs(FoeAt.x - Kage.Pos.x) > .01f ? Mathf.Sign(FoeAt.x - Kage.Pos.x) : Kage.facing;
        /// <summary>The foe's feet, or where they were last.</summary>
        protected Vector2 FoeAt => Live ? Foe.Pos : _foeWas;
        /// <summary>The middle of the foe's chest, or where it was last.</summary>
        protected Vector2 Chest => FoeAt + Vector2.up * (1.05f * _foeSize);
        /// <summary>Half way between the two.</summary>
        protected float Middle => (Kage.Pos.x + FoeAt.x) * .5f;
        /// <summary>The ends of the stage.</summary>
        protected float StageLeft => Kage.StageLeft;
        protected float StageRight => Kage.StageRight;
        protected virtual WeaponLook Look => WeaponLook.For(WeaponId);
        /// <summary>The effects, or null where nothing is shown.</summary>
        protected static Vfx V => Vfx.I;

        /// <summary>A place on the drawn weapon, 0 at the grip to 1 at the point.</summary>
        protected Vector2 Weapon(float along) => Kage.SeenWeapon(along);
        /// <summary>A place on his drawing, or the fallback where the picture does not say.</summary>
        protected Vector2 At(SpritePoint point, Vector2 otherwise) =>
            Kage.Sprites != null && Kage.Sprites.Point(point, out var at, out _) ? at : otherwise;

        // =====================================================================================
        //  KAGE
        // =====================================================================================
        /// <summary>He stands at x at once, y metres above the deck, and stays there. <paramref name="face"/> turns him: 1 right, -1 left, 0 as he was.</summary>
        protected void Place(float x, float y = 0f, float face = 0f)
        {
            _pathFrames = 0;
            _stand = InStage(x, y);
            if (face != 0f) Face(face);
            Kage.Warp(_stand);
        }

        /// <summary>
        /// He moves from where he is to x, y metres above the deck, in <paramref name="frames"/> frames. <paramref name="arch"/> metres above the straight
        /// line in the middle make it a leap. It replaces a movement he is still in; at its end he stays, in the air too.
        /// </summary>
        protected void Move(float x, float y, int frames, float arch = 0f, Ease ease = Ease.Linear)
        {
            _pathFrom = Kage.Pos;
            _pathTo = InStage(x, y);
            _pathStart = F;
            _pathFrames = Mathf.Max(1, frames);
            _arch = arch;
            _ease = ease;
        }

        /// <summary>Turns him: 1 right, -1 left.</summary>
        protected void Face(float way) { if (way != 0f) Kage.SetFacing(way, true); }

        /// <summary>He is out of sight, or in it again. The end of the art always shows him.</summary>
        protected void Hide(bool on)
        {
            _hidden = on;
            Kage.rig.SetVisible(!on);
        }

        /// <summary>
        /// For a set that has no <see cref="Clip"/> yet: from frame <paramref name="from"/> on, over <paramref name="frames"/> frames, exposures
        /// <paramref name="first"/> to <paramref name="last"/> of another clip of his, and its last picture until the next one begins. Call them in
        /// <see cref="Begin"/>, in order. With the clip there they do nothing.
        /// </summary>
        protected void StandIn(int from, int frames, string clip, float first, float last) => _standIns.Add((from, Mathf.Max(1, frames), clip, first, last));

        // =====================================================================================
        //  THE FOE
        // =====================================================================================
        /// <summary>The foe is caught: out of any move or fall, on its feet on the deck, turned to Kage, and held there. The first <see cref="Blow"/> does it too.</summary>
        protected void Bind()
        {
            if (!Live || Finished) return;
            _bound = true;
            Kage.ArtBind(Foe, Mathf.Max(30, Total - F + 60));
            if (Foe.Pos.y > .05f) Lift(0f, 7, float.NaN, Ease.InQuad);
        }

        /// <summary>
        /// The bound foe is carried to <paramref name="y"/> metres above the deck in <paramref name="frames"/> frames, and to <paramref name="x"/> unless
        /// that is left out. It hangs there until it is carried again or the finisher takes it.
        /// </summary>
        protected void Lift(float y, int frames, float x = float.NaN, Ease ease = Ease.InOutQuad)
        {
            if (!Live || Finished) return;
            if (!_bound) Bind();
            _liftFrom = Foe.Pos;
            _liftTo = InStage(float.IsNaN(x) ? Foe.Pos.x : x, y);
            _liftStart = F;
            _liftFrames = Mathf.Max(1, frames);
            _liftEase = ease;
        }

        // =====================================================================================
        //  THE BLOWS
        // =====================================================================================
        /// <summary>
        /// A blow on the foe: it reels where it is held. It takes <paramref name="dmg"/> (times his weapon and his gear), but never the last point. The first
        /// one that lands opens the <see cref="Scene"/>. <paramref name="at"/>: where the numbers and sparks go, its chest unless said. False when there
        /// is nobody left to strike.
        /// </summary>
        protected bool Blow(int dmg, int hitstop = 3, float shake = .16f, Vector2? at = null)
        {
            if (!Live) return false;
            if (!Finished && !_bound) Bind();
            Kage.ArtBlow(this, Foe, dmg, Vector2.zero, false, at ?? Chest, Mathf.Max(30, Total - F + 60));
            GameFeel.Hitstop(hitstop);
            GameFeel.Shake(shake);
            if (!Finished && !_opened) Scene(true);
            return true;
        }

        /// <summary>
        /// A blow on everybody else within <paramref name="range"/> metres of x (a wave along the deck), the foe of the art left out unless
        /// <paramref name="foeToo"/>. <paramref name="push"/> is away from x and up, metres a second; with <paramref name="launch"/> it throws them when the
        /// world runs again. <paramref name="airborne"/>: those off the deck too. How many it caught.
        /// </summary>
        protected int BlowAround(float x, float range, int dmg, Vector2 push, bool launch = false, bool foeToo = false, bool airborne = false, int stun = 50)
        {
            int caught = 0;
            var all = Kage.ctx?.Fighters;
            if (all == null) return 0;
            for (int i = 0; i < all.Count; i++)
            {
                var other = all[i];
                if (other == null || other == Kage || other.team == Kage.team || !Fighter.ArtLive(other)) continue;
                if (other == Foe && !foeToo) continue;
                if (Mathf.Abs(other.Pos.x - x) > range || (!airborne && other.Pos.y > .3f)) continue;
                float away = Mathf.Abs(other.Pos.x - x) > .01f ? Mathf.Sign(other.Pos.x - x) : Kage.facing;
                if (Kage.ArtBlow(this, other, dmg, new Vector2(push.x * away, push.y), launch, other.Pos + Vector2.up * .9f, stun)) caught++;
            }
            return caught;
        }

        /// <summary>
        /// The finisher, once in an art: the world runs again, the word is on the screen, and the scene goes. It throws the foe
        /// (<paramref name="push"/>: away from Kage and up, metres a second), or knocks it out where it stands. True for a knock-out.
        /// </summary>
        protected bool Finish(int dmg, Vector2 push, Vector2? at = null, int hitstop = 9, float slow = .3f, float slowSeconds = .45f, float shake = .7f, float punch = .12f)
        {
            if (Finished) return Killed;
            Vector2 where = at ?? Chest;
            if (Live && !_bound) Bind();
            _liftFrames = 0;
            Finished = true;
            GameFeel.SlowMo(slow, slowSeconds);             // a knock-out has a longer one of its own, which takes its place
            Kage.ArtWorldRuns();
            Killed = Live && Kage.ArtFinish(this, Foe, dmg, push, where);
            Kage.ArtFellSpared(this);
            Kage.Guarded(() => { if (Screen is { } hud) SayWord(hud); });       // the picture never costs the fight its end
            GameFeel.Flash(Look.hot.WithA(.2f), .13f);
            GameFeel.Hitstop(hitstop);
            GameFeel.Shake(shake);
            GameFeel.Punch(punch);
            _scene?.Close(false);
            return Killed;
        }

        // =====================================================================================
        //  THE SCREEN
        // =====================================================================================
        /// <summary>
        /// The camera: half the height of the view in metres, and its middle, held inside the stage. It eases there and stays until the next call.
        /// Without <paramref name="y"/> the deck keeps its usual place. <paramref name="pace"/>: 1 as in a fight, higher is quicker.
        /// </summary>
        protected void Camera(float size, float x, float y = float.NaN, float pace = 2f) =>
            Kage.ArtCamera(size, x, float.IsNaN(y) ? size * .64f : y, pace);

        /// <summary>
        /// The art's own backdrop (<see cref="ArtScene"/>) over the stage and behind the fighters. The first landed blow opens it and the finisher closes
        /// it: call this only to do either by hand.
        /// </summary>
        protected void Scene(bool on)
        {
            _opened = true;
            if (on) _scene?.Open();
            else _scene?.Close(false);
        }

        /// <summary>The screen cracks round a place in the world, a warning: a jagged star that glints and is gone in under a second. The sound is the art's.</summary>
        protected void Crack(Vector2 at) => Kage.Guarded(() => { if (Screen is { } hud) hud.CrackScreen(at, Look); });

        /// <summary>
        /// The whole screen breaks from a place in the world and tumbles away, <paramref name="delay"/> real seconds from now: long enough for the word to have
        /// landed, for it breaks with the rest. For a knock-out.
        /// </summary>
        protected void Shatter(Vector2 at, float delay = .22f) => Kage.Guarded(() => { if (Screen is { } hud) hud.ShatterScreen(at, Look, delay); });

        /// <summary>A recorded sound, or the plain one that stands in where the bank has none by that name.</summary>
        protected void Sound(string key, SfxKind otherwise, float intensity = 1f, float pitch = 1f) => Kage.ArtSfx(key, otherwise, intensity, pitch);
        /// <summary>The HUD, or null where none is shown.</summary>
        protected Hud Screen => Kage.ArtHud;

        // =====================================================================================
        //  THE CORE'S SIDE
        // =====================================================================================
        ArtScene.Runner _scene;
        bool _opened, _bound, _hidden;
        Vector2 _foeWas, _stand, _pathFrom, _pathTo, _liftFrom, _liftTo;
        float _foeSize = 1f, _arch, _travel;
        int _pathStart, _pathFrames, _liftStart, _liftFrames;
        Ease _ease, _liftEase;
        SpriteClip _walked;
        float _walkedFacing;
        readonly List<(int from, int frames, string clip, float first, float last)> _standIns = new();
        (int frame, float exposure)[] _table;
        bool _timed;
        internal readonly List<Fighter> spared = new();

        Vector2 InStage(float x, float y) => new(Mathf.Clamp(x, Kage.StageLeft, Kage.StageRight), Mathf.Max(.02f, y));

        internal void Start(Fighter kage, Fighter foe)
        {
            Kage = kage;
            Foe = foe;
            _foeWas = foe.Pos;
            _foeSize = foe.Character?.bodyScale ?? 1f;
            _stand = InStage(kage.Pos.x, kage.Pos.y);
            if (kage.ArtShown) _scene = ArtScene.Prepare(WeaponId, kage, foe);
            Camera(1.9f, kage.Pos.x + kage.facing * .35f);      // close on him, until the art says otherwise
            Begin();
        }

        internal bool Over => F >= Total;

        internal void Step()
        {
            F++;
            if (Live) _foeWas = Foe.Pos;
            Frame(F);
            if (_liftFrames > 0 && !Finished && Live)
            {
                float u = Mathf.Clamp01((F - _liftStart) / (float)_liftFrames);
                Kage.ArtCarry(Foe, Vector2.Lerp(_liftFrom, _liftTo, KMath.Apply(_liftEase, u)));
                if (u >= 1f) _liftFrames = 0;
            }
        }

        /// <summary>Where his feet are at the end of this frame.</summary>
        internal Vector2 Feet()
        {
            float step = Stride();
            if (_pathFrames > 0)
            {
                float u = Mathf.Clamp01((F - _pathStart) / (float)_pathFrames);
                var at = Vector2.Lerp(_pathFrom, _pathTo, KMath.Apply(_ease, u));
                at.y += _arch * 4f * u * (1f - u);
                if (u >= 1f) { _pathFrames = 0; _stand = _pathTo; }
                return at;
            }
            if (_stand.y <= .03f) _stand = InStage(_stand.x + step, _stand.y);
            return _stand;
        }

        /// <summary>World metres the clip has carried him since the last frame.</summary>
        float Stride()
        {
            if (!Strides || Kage.Sprites is not { } view || Picture(view.Set) is not { } now || now.clip.travel is not { Length: > 0 } way) return 0f;
            float at = way[Mathf.Clamp(now.clip.Slot(now.exposure), 0, way.Length - 1)];
            bool same = _walked == now.clip && _walkedFacing == Kage.facing;
            float step = same ? at - _travel : 0f;
            (_walked, _walkedFacing, _travel) = (now.clip, Kage.facing, at);
            return Mathf.Abs(step) > 1f ? 0f : Kage.facing * step * view.Scale;     // a loop that begins again
        }

        /// <summary>The clip and exposure of the frame it is at; null when the set has neither its clip nor a stand-in.</summary>
        internal (SpriteClip clip, float exposure)? Picture(SpriteFighterSet set)
        {
            if (set == null) return null;
            if (set.Clips.TryGetValue(Clip, out var own)) return (own, Mathf.Clamp(ExposureAt(F, own.frameCount), 0f, own.frameCount - .01f));
            for (int i = _standIns.Count - 1; i >= 0; i--)
            {
                var s = _standIns[i];
                if (F < s.from || !set.Clips.TryGetValue(s.clip, out var other)) continue;
                return (other, Mathf.Clamp(Mathf.Lerp(s.first, s.last, (F - s.from) / (float)s.frames), 0f, other.frameCount - .01f));
            }
            return null;
        }

        float ExposureAt(float frame, int count)
        {
            if (!_timed) (_timed, _table) = (true, Exposures);
            var table = _table;
            if (table == null || table.Length == 0) return frame * count / Mathf.Max(1, Total);
            var (f0, e0) = (0, 0f);
            foreach (var (f1, e1) in table)
            {
                if (frame < f1) return Mathf.Lerp(e0, e1, (frame - f0) / Mathf.Max(1, f1 - f0));
                (f0, e0) = (f1, e1);
            }
            return e0;
        }

        internal void Drawn(float dt, float real) => Draw(dt, real);

        /// <summary>The last call of the core. The scene of an art cut short goes at once.</summary>
        internal void Stop(bool cut)
        {
            try { End(cut); }
            finally
            {
                if (_hidden && Kage != null && Kage.rig != null) Kage.rig.SetVisible(true);
                _scene?.Close(cut);
                _scene = null;
            }
        }

        // =====================================================================================
        //  THE BANK
        // =====================================================================================
        static Dictionary<string, Type> _types;

        /// <summary>A new art of this weapon, or null: the plain starter, bare hands and every foe's weapon have none.</summary>
        public static RageArt For(string weaponId)
        {
            _types ??= Bank.Find<RageArt>(a => a.WeaponId);
            return weaponId != null && _types.TryGetValue(weaponId, out var type) ? (RageArt)Activator.CreateInstance(type) : null;
        }

        /// <summary>True when this weapon has a rage art.</summary>
        public static bool Has(string weaponId)
        {
            _types ??= Bank.Find<RageArt>(a => a.WeaponId);
            return weaponId != null && _types.ContainsKey(weaponId);
        }

        internal static class Bank
        {
            internal static Dictionary<string, Type> Find<T>(Func<T, string> weapon)
            {
                var found = new Dictionary<string, Type>();
                foreach (var type in typeof(T).Assembly.GetTypes())
                    if (type.IsSubclassOf(typeof(T)) && !type.IsAbstract)
                        found[weapon((T)Activator.CreateInstance(type))] = type;
                return found;
            }
        }
    }

    /// <summary>
    /// The backdrop of a rage art: it opens over the stage, behind the shadows and the fighters, and goes again. The stage under it is not touched. One
    /// subclass for each weapon, found by <see cref="WeaponId"/>. It is built on the art's first frame and stays out of sight until the first landed blow
    /// opens it; the finisher closes it. <see cref="Frame"/> draws both: an eye, a wipe, or <see cref="Fade"/>.
    /// </summary>
    public abstract class ArtScene
    {
        /// <summary>The draw orders it may use: in front of every stage's scenery and floor, behind the fighters' shadows.</summary>
        public const int Back = -990, Front = -905;

        public abstract string WeaponId { get; }
        protected virtual float OpenSeconds => .4f;
        protected virtual float CloseSeconds => .55f;

        /// <summary>Everything it draws hangs under this. Its origin is the deck under the middle of the view as it opens.</summary>
        protected Transform Root { get; private set; }
        protected Fighter Kage { get; private set; }
        protected Fighter Foe { get; private set; }
        protected WeaponLook Look => WeaponLook.For(WeaponId);
        /// <summary>The finisher has landed and it is going.</summary>
        protected bool Closing { get; private set; }
        /// <summary>Real seconds since it opened.</summary>
        protected float Age { get; private set; }
        /// <summary>What the camera shows, in the scene's own metres: y = 0 is the deck.</summary>
        protected Rect View { get; private set; }

        /// <summary>Makes its meshes, once. It is not in sight yet.</summary>
        protected abstract void Build();
        /// <summary>Every drawn frame while it is in sight. <paramref name="open"/> runs from 0 to 1 as it opens and back to 0 as it goes, in a straight line.</summary>
        protected abstract void Frame(float open, float dt);
        /// <summary>The finisher has landed: what hangs falls. The closing begins now.</summary>
        protected virtual void Last() { }

        /// <summary>
        /// A layer under <see cref="Root"/>. <paramref name="follow"/>: 0 stands still in the world, 1 moves with the camera, sideways;
        /// <paramref name="followUp"/> the same up and down.
        /// </summary>
        protected Transform Layer(string name, float follow, float followUp = 0f)
        {
            var layer = new GameObject(name).transform;
            layer.SetParent(Root, false);
            _layers.Add((layer, follow, followUp));
            return layer;
        }

        /// <summary>Everything drawn under <paramref name="under"/> at this share of its own opacity. Every material here has a _Color (MeshKit's all do).</summary>
        protected void Fade(Transform under, float alpha)
        {
            if (!_faded.TryGetValue(under, out var all))
            {
                all = new List<(Renderer, Vector4)>();
                foreach (var r in under.GetComponentsInChildren<Renderer>(true))
                    all.Add((r, r.sharedMaterial != null && r.sharedMaterial.HasProperty(MeshKit.PropColor) ? r.sharedMaterial.GetVector(MeshKit.PropColor) : Vector4.one));
                _faded[under] = all;
            }
            _block ??= new MaterialPropertyBlock();
            foreach (var (r, own) in all)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetVector(MeshKit.PropColor, new Vector4(own.x, own.y, own.z, own.w * Mathf.Clamp01(alpha)));
                r.SetPropertyBlock(_block);
            }
        }

        readonly List<(Transform t, float x, float y)> _layers = new();
        readonly Dictionary<Transform, List<(Renderer, Vector4)>> _faded = new();
        MaterialPropertyBlock _block;

        static Dictionary<string, Type> _types;

        /// <summary>Builds the scene of this weapon out of sight; null when it has none.</summary>
        internal static Runner Prepare(string weaponId, Fighter kage, Fighter foe)
        {
            _types ??= RageArt.Bank.Find<ArtScene>(s => s.WeaponId);
            if (weaponId == null || !_types.TryGetValue(weaponId, out var type)) return null;
            var scene = (ArtScene)Activator.CreateInstance(type);
            var go = new GameObject("Art scene " + weaponId);
            go.transform.SetParent(kage.transform.parent, false);
            var runner = go.AddComponent<Runner>();
            scene.Root = go.transform;
            scene.Kage = kage;
            scene.Foe = foe;
            runner.Hold(scene);
            try { scene.Build(); }
            catch (Exception e) { Debug.LogException(e, kage); MeshKit.DestroySafe(go); return null; }
            go.SetActive(false);
            return runner;
        }

        /// <summary>Opens a scene, moves its layers with the camera, closes it and takes it away. After the camera (200) has moved.</summary>
        [DefaultExecutionOrder(210)]
        internal sealed class Runner : MonoBehaviour
        {
            ArtScene _s;
            float _open;
            Vector2 _home;

            internal void Hold(ArtScene scene) => _s = scene;

            internal void Open()
            {
                if (this == null || _s == null || gameObject.activeSelf || _s.Closing) return;
                gameObject.SetActive(true);
                var cam = Eye;
                _home = cam != null ? (Vector2)cam.transform.position : new Vector2(_s.Kage.Pos.x, 1.4f);
                transform.position = new Vector3(_home.x, 0f, 0f);
                Tick(0f);
            }

            internal void Close(bool atOnce)
            {
                if (this == null || _s == null) return;
                if (atOnce || !gameObject.activeSelf) { _s = null; gameObject.SetActive(false); MeshKit.DestroySafe(gameObject); return; }
                if (_s.Closing) return;
                _s.Closing = true;
                try { _s.Last(); }
                catch (Exception e) { Debug.LogException(e, this); Close(true); }
            }

            Camera Eye => _s.Kage != null && _s.Kage.ctx?.Camera != null ? _s.Kage.ctx.Camera.cam : Camera.main;

            void LateUpdate()
            {
                if (_s == null) return;
                Tick(GameFeel.paused || GameFeel.storyPaused ? 0f : Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime);
            }

            /// <summary>One drawn frame; a gallery in the editor calls it by hand.</summary>
            public void Tick(float dt)
            {
                if (_s == null || !gameObject.activeSelf) return;
                _s.Age += dt;
                _open = Mathf.MoveTowards(_open, _s.Closing ? 0f : 1f, dt / Mathf.Max(.01f, _s.Closing ? _s.CloseSeconds : _s.OpenSeconds));
                var cam = Eye;
                if (cam != null)
                {
                    Vector2 at = cam.transform.position;
                    float up = cam.orthographicSize, side = up * cam.aspect;
                    _s.View = new Rect(at.x - _home.x - side, at.y - up, side * 2f, up * 2f);
                    foreach (var (t, x, y) in _s._layers)
                        if (t != null) t.localPosition = new Vector3((at.x - _home.x) * x, (at.y - _home.y) * y, 0f);
                }
                try { _s.Frame(_open, dt); }
                catch (Exception e) { Debug.LogException(e, this); Close(true); return; }
                if (_s.Closing && _open <= 0f) Close(true);
            }
        }
    }
}
