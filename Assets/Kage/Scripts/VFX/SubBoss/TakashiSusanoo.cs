using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Kage
{
    /// <summary>
    /// The Susanoo of Takashi's second phase as the rest of his fight knows it: it is raised round him, it falls in on him, and it is gone. What it looks like is <see cref="TakashiSusanooView"/>. It is no
    /// fighter: what it strikes with are hazards and projectiles of his.
    /// </summary>
    public static class TakashiSusanoo
    {
        /// <summary>It bursts out round him and stands whole after this many of his frames. Phase II's entry calls it, and a jump straight into the phase with 0.</summary>
        public static void Raise(Fighter f, int frames) { if (f != null) TitanWatch.Of(f).Raise(frames); }
        /// <summary>It cracks and falls in on his shoulders and his sword in this many frames, and is gone. The first beat of the Domain Expansion.</summary>
        public static void Implode(Fighter f, int frames) { if (f != null) TitanWatch.Of(f).Implode(frames); }
        /// <summary>Gone at once: a new round, the end of the fight.</summary>
        public static void Clear(Fighter f) { if (f != null) TitanWatch.Of(f).Clear(); }
        /// <summary>Great blows turned aside since it last staggered.</summary>
        public static int Parried(Fighter f) => f != null ? TitanWatch.Of(f).Parries : 0;
        /// <summary>It stands round him now.</summary>
        public static bool Stands(Fighter f) => f != null && TitanWatch.Of(f).Now == TitanWatch.State.Stands;
    }

    /// <summary>
    /// The giant in the fight: whether it is there, what of his has met Kage, and what a parry does to it. One for each Takashi, and a late tick of his fight (after hits, hazards and projectiles), so it counts
    /// the frames of the fight: it stands still in a hit-stop and goes at his speed in a slowed world. It draws nothing.
    /// </summary>
    internal sealed class TitanWatch : ILateTick
    {
        internal enum State { Gone, Gathers, Stands, Falls }

        /// <summary>Of his posture, what a parried great blow costs him, and the breaking wave, which also staggers him.</summary>
        const float ParryShare = .24f, CrestShare = .30f;
        /// <summary>Parried great blows after which it staggers for good measure, and the frames he stands open after that and after the crest.</summary>
        const int Enough = 3, StaggerFrames = 96, CrestFrames = 62;
        /// <summary>
        /// What the camera has to show of it, metres from the point of the deck under him: behind him, ahead of him with the fist of its far arm, and up to the point of the blade as it is held at rest. A blow that
        /// reaches further, or raises the blade over its hat, widens this for as long as it lasts (<see cref="Reaches"/>).
        /// </summary>
        internal const float Behind = 4.1f, Ahead = 3.7f, Tall = 7.15f;
        const float Stride = 1.15f;

        static readonly ConditionalWeakTable<Fighter, TitanWatch> All = new();
        internal static TitanWatch Of(Fighter f)
        {
            var w = All.GetValue(f, x => new TitanWatch(x));
            w.Join();
            return w;
        }

        readonly Fighter _f;
        TakashiSusanooView _view;
        CameraRig _held;
        int _phase = -1, _parries, _metAt;
        bool _spent;                    // it has fallen in already: it doesn't come again by itself
        string _metBy;
        Fighter _metWhom;
        float _health, _walked, _lastX;

        internal State Now { get; private set; }
        /// <summary>Fight frames since it is as it is, and how many it takes to gather or to fall.</summary>
        internal int Age { get; private set; }
        internal int Frames { get; private set; }
        /// <summary>The elbow of the trap met a guard: the fist comes down.</summary>
        internal bool Guarded;
        /// <summary>The fist of the trap was called off: nobody had guarded.</summary>
        internal bool CalledOff { get; private set; }
        /// <summary>It goes up with each blow that was turned aside; where the last one met, and whether that was the one that staggers it.</summary>
        internal int Jolts { get; private set; }
        internal Vector2 JoltAt { get; private set; }
        internal int Parries => _parries;

        TitanWatch(Fighter f)
        {
            _f = f;
            f.onHit += (by, to, info, result) => { if (result == HitResult.Blocked && info.moveId == TakashiAbilities.ColossalTrap) Guarded = true; };
        }

        void Join()
        {
            var ctx = _f.ctx;
            if (ctx == null) return;
            if (!ctx.LateTicks.Contains(this)) ctx.LateTicks.Add(this);
            if (_view == null && _f.PresentsCombat) _view = TakashiSusanooView.For(_f, this);
        }

        internal TakashiSusanooView View => _view;
        /// <summary>The frame its air was last drawn in (<see cref="Vfx.TitanAir"/>): when that is some time ago, it is asked for again.</summary>
        internal int AirAt = -99;

        void Go(State to, int frames) => (Now, Age, Frames) = (to, 0, frames);
        void Play(string cue, Vector2 at, float scale = 1f, Vector2 dir = default) => EffectCues.Play(cue, at, new CueArgs { owner = _f, scale = scale, dir = dir == default ? new Vector2(_f.facing, 0f) : dir, seconds = Frames / 60f });

        internal void Raise(int frames)
        {
            _parries = 0;
            _spent = false;
            if (frames <= 0) { Go(State.Stands, 0); return; }
            Go(State.Gathers, frames);
            Play(TakashiCues.TitanGathers, _f.Pos);
        }

        internal void Implode(int frames)
        {
            if (Now is State.Gone or State.Falls) return;
            _spent = true;
            Go(State.Falls, Mathf.Max(1, frames));
            Play(TakashiCues.TitanFalls, _f.Pos);
            SweepUp();
        }

        internal void Clear()
        {
            Go(State.Gone, 0);
            (_parries, _metBy, _metWhom, _phase) = (0, null, null, -1);
            Guarded = CalledOff = _spent = false;
            LetCameraGo();
            SweepUp();
        }

        void LetCameraGo()
        {
            if (_held != null) _held.LetGo(this);
            _held = null;
        }

        static bool Mine(string id) => id.StartsWith(TakashiAbilities.Tsunami, System.StringComparison.Ordinal) || id.StartsWith(TakashiAbilities.HeavenSplitter, System.StringComparison.Ordinal) ||
            id.StartsWith(TakashiAbilities.TitanGauntlet, System.StringComparison.Ordinal) || id.StartsWith(TakashiAbilities.ColossalTrap, System.StringComparison.Ordinal) ||
            id.StartsWith(TakashiAbilities.EclipseBeam, System.StringComparison.Ordinal) || id.StartsWith(TakashiAbilities.TitanGrasp, System.StringComparison.Ordinal) ||
            id.StartsWith(TakashiAbilities.TitanSwipe, System.StringComparison.Ordinal) || id.StartsWith(TakashiAbilities.SovereignPressure, System.StringComparison.Ordinal);

        /// <summary>What it has on its way goes with it.</summary>
        void SweepUp()
        {
            var ctx = _f.ctx;
            if (ctx == null) return;
            for (int i = ctx.Hazards.Count - 1; i >= 0; i--) if (i < ctx.Hazards.Count && ctx.Hazards[i] is { } h && h.Owner == _f && Mine(h.Def.id)) h.Kill();
            for (int i = ctx.Projectiles.Count - 1; i >= 0; i--) if (i < ctx.Projectiles.Count && ctx.Projectiles[i] is { } p && p.Owner == _f && Mine(p.Def.id)) p.Kill();
        }

        internal void CallOff(string id)
        {
            CalledOff = true;
            foreach (var h in _f.ctx.Hazards.ToArray()) if (h != null && h.Owner == _f && h.Def.id == id && !h.Struck) h.Kill();
        }

        // ---------------------------------------------------------------- what has met Kage
        /// <summary>False for a second's worth of frames after <paramref name="id"/> has met him: the wave behind a blade is the same blow.</summary>
        internal bool MayMeet(string id, Fighter who) => !(_metBy == id && _metWhom == who && _f.ctx.Clock.Frame - _metAt < 60);

        internal void Landed(string id, Fighter who, Vector2 at, HitResult result)
        {
            (_metBy, _metWhom, _metAt) = (id, who, _f.ctx.Clock.Frame);
            if (result == HitResult.Parried) Parried(id, who, at);
        }

        /// <summary>
        /// Cracking the titan. A parry of something thrown costs its thrower nothing by the shared rule, so the price is taken here: a quarter of his posture, which may break it, a longer stop, and every third one
        /// it staggers. The breaking wave staggers him by itself.
        /// </summary>
        void Parried(string id, Fighter by, Vector2 at)
        {
            bool crest = id == TakashiAbilities.TitanCrest, enough = ++_parries >= Enough;
            Jolts++;
            JoltAt = at;
            GameFeel.Hitstop(enough ? 14 : 11);
            GameFeel.Shake(enough ? .6f : .36f);
            Play(TakashiCues.TitanCracks, at, enough ? 1.5f : 1f, new Vector2(-_f.facing, .25f));
            _f.AddPosture(_f.PostureMax * (crest ? CrestShare : ParryShare), by, id);
            if (!crest && !enough || _f.state == FState.KO) return;
            if (!_f.GuardBroken) _f.Stagger(enough ? StaggerFrames : CrestFrames);
            if (!enough) return;
            _parries = 0;
            Play(TakashiCues.TitanStaggers, _f.Pos);
        }

        // ---------------------------------------------------------------- once a frame of the fight
        public void LateTick()
        {
            var ctx = _f != null ? _f.ctx : null;
            if (ctx == null || !ctx.Clock.Advances(_f)) return;
            using var voice = Vfx.As(_f);
            if (_view == null && _f.PresentsCombat) Join();
            Age++;
            int phase = TakashiAbilities.PhaseOf(_f);
            if (_f.state == FState.KO) { if (Now is State.Gathers or State.Stands) Implode(40); }
            else if (phase != _phase)
            {
                if (_phase == TakashiAbilities.EchoSusanoo) SweepUp();
                _phase = phase;
                _parries = 0;
            }
            bool his = TakashiAbilities.In(_f, TakashiAbilities.EchoSusanoo), enters = _f.IsAttacking && _f.move == TakashiAbilities.AwakeningMove || _f.ForcedMove != null;
            if (_f.state != FState.KO)
            {
                if (his && Now == State.Gone && !_spent && !enters) Raise(0);                    // straight into the phase, without its entry
                else if (phase > TakashiAbilities.EchoSusanoo && TakashiAbilities.In(_f, phase) && Now == State.Stands) Implode(35);     // the entry of the last phase asks for it before this
                else if (phase < TakashiAbilities.EchoSusanoo && Now != State.Gone) Clear();
            }
            if (Now == State.Gathers)
            {
                if (_f.state != FState.KO && !(_f.IsAttacking && _f.move == TakashiAbilities.AwakeningMove)) Go(State.Stands, 0);       // he was taken out of it: it is there all the same
                else if (Age >= Frames)
                {
                    Go(State.Stands, 0);
                    Play(TakashiCues.TitanBursts, _f.Pos);
                }
            }
            if (Now == State.Falls && Age >= Frames) Go(State.Gone, 0);
            if (_f.IsAttacking && _f.move.id == TakashiAbilities.ColossalTrap && _f.moveFrame <= 1) CalledOff = false;
            if (Now == State.Stands && _view != null && ctx.Clock.Frame - AirAt > 8 && Vfx.I != null)
            {
                AirAt = ctx.Clock.Frame;
                Vfx.I.TitanAir(_f, this);
            }
            HoldCamera(ctx);
            Ribs();
            Treads();
        }

        void HoldCamera(FightContext ctx)
        {
            // it goes out while it gathers, so that the whole of it is in the picture as it bursts out, and comes home as it falls in
            if (Now is not (State.Gathers or State.Stands) || ctx.Camera == null) { LetCameraGo(); return; }
            _held = ctx.Camera;
            Reaches();
            float x = _f.Pos.x, left = _f.facing >= 0f ? _behind : _ahead, right = _f.facing >= 0f ? _ahead : _behind, top = _f.Floor + _tall;
            var kage = _f.opponent;
            if (kage != null) (left, right) = (Mathf.Max(left, x - kage.Pos.x + 1.1f), Mathf.Max(right, kage.Pos.x - x + 1.1f));
            _held.Contain(this, x - left, x + right, top);      // the deck with its marks stays where it is, whoever leaps
        }

        float _behind = Behind, _ahead = Ahead, _tall = Tall;

        /// <summary>
        /// The box of the camera follows what the giant does: it is out before a blow has gone as far as it goes, since the blow is read ahead, and comes back at a quarter of that speed, so that the picture breathes
        /// with the great blows and doesn't pump.
        /// </summary>
        void Reaches()
        {
            float behind = Behind, ahead = Ahead, tall = Tall + .75f * Mathf.Max(0f, _f.Pos.y - _f.Floor);
            if (_view != null)
            {
                _view.Reach(out float b, out float a, out float t);
                // the point of a raised blade may come nearer to the upper edge than its hat at rest
                (behind, ahead, tall) = (Mathf.Max(behind, b + .35f), Mathf.Max(ahead, a + .35f), Mathf.Max(tall, t * .92f));
            }
            static void Ease(ref float now, float to) => now = Mathf.Lerp(now, to, to > now ? .13f : .032f);
            Ease(ref _behind, behind);
            Ease(ref _ahead, ahead);
            Ease(ref _tall, tall);
        }

        /// <summary>A light blow that his armour has taken rings off the ribs. Fighter.Armour asks his look; this is the giant's part of it.</summary>
        void Ribs()
        {
            if (Now == State.Stands && _f.health < _health - .01f && _f.IsAttacking && (_f.MoveArmoured || _f.move.Unflinches(_f.moveFrame)))
            {
                var k = _f.opponent;
                float at = k != null ? Mathf.Clamp(k.Pos.x - _f.Pos.x, -1.1f, 1.1f) : _f.facing;
                Play(TakashiCues.RibSparks, _f.Pos + new Vector2(at, 1.5f), 1f, new Vector2(at >= 0f ? 1f : -1f, .6f));
            }
            _health = _f.health;
        }

        /// <summary>Every metre or so its weight comes down.</summary>
        void Treads()
        {
            float x = _f.Pos.x;
            bool walks = Now == State.Stands && _f.state is FState.Walk or FState.Run && _f.Grounded;
            _walked = walks ? _walked + Mathf.Abs(x - _lastX) : Mathf.Min(_walked, Stride * .5f);
            _lastX = x;
            if (_walked < Stride || Now != State.Stands) return;
            _walked = 0f;
            Play(TakashiCues.TitanTreads, _f.Pos);
        }
    }

    /// <summary>
    /// The atlas of the giant and the places of its joints, fetched once with his fight and let go with the last who shows it. While they are not in, or were never built, nothing is drawn and the fight goes on:
    /// its marks, waves and blows do not need them.
    /// </summary>
    internal static class SusanooArt
    {
        internal const string Picture = "Susanoo/takashi", Places = "Susanoo/takashi.places";
        const string Files = "Assets/Kage/Art/Sprites/Susanoo/takashi_susanoo";

        static AsyncOperationHandle<Texture2D> _picture;
        static AsyncOperationHandle<TextAsset> _places;
        static int _holders;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() => (_picture, _places, _holders) = (default, default, 0);

        internal static void Hold() => _holders++;

        internal static void Release()
        {
            if (--_holders > 0) return;
            _holders = 0;
            if (_picture.IsValid()) Addressables.Release(_picture);
            if (_places.IsValid()) Addressables.Release(_places);
            (_picture, _places) = (default, default);
        }

        static bool Built(string address, System.Type type)
        {
            foreach (var catalog in Addressables.ResourceLocators) if (catalog.Locate(address, type, out _)) return true;
            return false;
        }

        /// <summary>True as soon as both are in. Asked again until then.</summary>
        internal static bool Ready(out Texture2D picture, out TextAsset places)
        {
            (picture, places) = (null, null);
#if UNITY_EDITOR
            if (!Application.isPlaying || AddressableSprites.CatalogRead() && !Built(Picture, typeof(Texture2D)))
            {
                picture = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(Files + ".png");
                places = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(Files + ".json");
                return picture != null && places != null;
            }
#endif
            if (!AddressableSprites.CatalogRead()) return false;
            if (!_picture.IsValid())
            {
                if (!Built(Picture, typeof(Texture2D)) || !Built(Places, typeof(TextAsset))) return false;
                _picture = Addressables.LoadAssetAsync<Texture2D>(Picture);
                _places = Addressables.LoadAssetAsync<TextAsset>(Places);
            }
            if (!_picture.IsDone || !_places.IsDone) return false;
            if (_picture.Status != AsyncOperationStatus.Succeeded || _places.Status != AsyncOperationStatus.Succeeded) return false;
            (picture, places) = (_picture.Result, _places.Result);
            return true;
        }
    }
}
