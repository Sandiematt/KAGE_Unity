using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Draws a <see cref="Fighter"/> from a sprite set in place of his rig's parts (ADR-0015). It only reads: his state picks the clip and
    /// his move's own frames pick the drawing. Hits, hurt circles, the push body and clashes stay on the hidden skeleton.
    /// </summary>
    public sealed partial class SpriteBridge
    {
        /// <summary>Clips a set may have for the states an ordinary clip has to stand in for.</summary>
        public const string Launched = "Launched", GetUp = "GetUp", Kneel = "Kneel";
        /// <summary>The furthest a strike's drawing may slide towards its hit point, metres. A bigger gap is for the move or the art.</summary>
        public const float MaxSlide = .45f;

        // Kage is 1.9 m on the rig and 2.98 units on his sheets.
        const float Metres = 1.9f / 2.98f;
        const float SlideBack = 1.6f;               // m/s, once the strike is over
        const float Short = .06f;                   // metres a drawn weapon may end short of its blow before it is seen
        const float KneelAt = .42f;                 // Death's deepest crouch
        const float DrivenDown = 2f;                // the exposure of Impaled the slam itself shows: his knees have gone with it, and the shaft stands out above him
        const float SlammedIn = .2f, LiesAfter = .47f;      // seconds a foe held by a finisher takes onto its back, and until it lies still
        const float GuardDrop = 2.5f;               // a foe's guard comes down this much faster than it goes up
        const float GuardCatch = 2f;                // and is brought up this much faster by a blow that meets it half raised
        const float RunIn = .13f;                   // seconds a foe has to run before he is drawn running, and is then drawn so at least
        // Kage has won: the part of Noto from the flick that cleans the blade to the last drawing with it in the scabbard (the ones after take
        // it out again), or with empty hands the whole of IronGuard, his fists up once and down. Slower than in a fight.
        const float NotoFrom = 5f, NotoTo = 11f, WinExposures = 8f;     // exposures, and exposures a second

        readonly Fighter _f;
        readonly SpriteFighterView _view;
        readonly MaterialPropertyBlock _block = new();
        int _entry = -1;
        int _parries;
        float _clock, _step, _lastX, _slide, _slideFacing, _sinceParry = float.MaxValue;
        float _guard;                               // seconds of the raise a foe's guard is at
        HitWindow _live;                            // the window the slide is for, and what its skipped drawings add to it
        float _skipped;
        float _ran, _runs;                          // seconds this run has lasted, and that its drawings stay on show
        float _highest;
        bool Kage => _f.CharacterId == KageCharacter.Id;
        /// <summary>His breath while he stands: Kage's, young Kage's and Raikon's. Null for everybody else, whose Idle breathes by its drawings.</summary>
        public readonly IdleBreath Breath;
        /// <summary>His own sprite is drawn with the breath in it. Raikon has a material of his own for that (<see cref="RaikonCloth"/>).</summary>
        bool Breathes => Breath != null && _f.CharacterId != Raikon.Id;
        /// <summary>His drawing is turned into the paints of his phase (<see cref="AkariPaint"/>).</summary>
        readonly bool _repaints;
        readonly SpriteFall _fall;
        SpriteClip _clip;
        Vector2 _feet;
        readonly float[] _uv = new float[2];

        /// <summary>The exposure of his standing clip after so many seconds of standing, for a fighter whose breath follows something else than the clock (<see cref="RaikonCloth"/>). Null for everybody else.</summary>
        internal System.Func<SpriteClip, float, float> IdleAt;

        public SpriteFighterSet Set => _view.set;
        public SpriteRenderer Body => _view.body;
        /// <summary>The clip on show, and the time in it counted in exposures.</summary>
        public SpriteClip Clip => _clip;
        public float Exposure { get; private set; }
        /// <summary>Metres the drawing now stands ahead of the fighter, so his weapon ends where his blow lands.</summary>
        public float Slide => _slide;
        /// <summary>World x of the drawn body.</summary>
        public float X => _feet.x;
        /// <summary>World metres of a sheet unit.</summary>
        public float Scale => Body.transform.lossyScale.y;
        /// <summary>The way the drawing faces: the fighter's own, but for one who falls from a blow from behind. A kneel has turned him to Kage.</summary>
        public float Facing => _f.rig.facing * (_f.Kneeling ? 1f : _fall.Turn);

        internal SpriteBridge(Fighter f, SpriteFighterSet set)
        {
            _f = f;
            var root = new GameObject("Sprites", typeof(SpriteFighterView)) { layer = f.gameObject.layer };
            root.transform.SetParent(f.transform, false);
            var picture = new GameObject("Body", typeof(SpriteRenderer)) { layer = root.layer };
            picture.transform.SetParent(root.transform, false);
            _view = root.GetComponent<SpriteFighterView>();
            (_view.set, _view.beside) = (set, SpriteRoster.Beside(f));
            _view.body = picture.GetComponent<SpriteRenderer>();
            Breath = f.CharacterId switch
            {
                KageCharacter.Id => new IdleBreath(1f, true),
                YoungKage.Id => new IdleBreath(.8f, false),
                Raikon.Id => new IdleBreath(.8f, false),
                _ => null,
            };
            _repaints = f.CharacterId == Akari.Id && AkariPaint.Material != null;
            _view.body.sharedMaterial = _repaints ? AkariPaint.Material : Breathes && IdleBreath.Material != null ? IdleBreath.Material : MeshKit.Alpha;
            _view.SetHollow(f.IsEcho);
            _fall = new SpriteFall(f);
            MakeDresser();
            _lastX = f.transform.position.x;
            Draw(0f);
        }

        internal void Remove()
        {
            LegendaryHelmetFire.Dress(_f, Body, null);      // while its objects still stand
            MeshKit.DestroySafe(_view.gameObject);
        }

        /// <summary>
        /// Draws him from another set of his from this moment on, where he is in it: Kage as his sword breaks, or as he takes one up.
        /// </summary>
        internal void Use(SpriteFighterSet set)
        {
            _view.beside = SpriteRoster.Beside(_f);
            if (_view.set == set) return;
            _view.set = set;
            _clip = null;
            Draw(0f);
        }

        /// <summary>Shows the fighter as he is now, <paramref name="dt"/> seconds of his own time after the last call.</summary>
        internal void Draw(float dt)
        {
            var rig = _f.rig;
            if (_clip == null || !rig.PaintingHeld)
            {
                // The spawner sets the body scale after the fighter is set up, and a stage may change it.
                float size = Metres * (_f.Character?.bodyScale ?? 1f) * SpriteClips.KageSize / Set.Size;
                float parent = Mathf.Abs(Body.transform.parent.lossyScale.y);
                if (parent > 0f) Body.transform.localScale = new Vector3(size / parent, size / parent, 1f);

                bool entered = _entry != _f.StateEntries;
                if (entered)
                {
                    _entry = _f.StateEntries;
                    _clock = 0f;
                    if (_f.state != FState.Air && _f.state != FState.Dash) _highest = 0;
                }
                _clock += dt;
                if (_view.IsHollow) Glitch(entered, dt);
                _sinceParry = _f.ParriesMade > _parries ? 0f : _sinceParry + dt;
                _parries = _f.ParriesMade;
                _fall.Step(entered, dt);
                RaiseGuard(dt);
                RunOn(dt);
                Vector2 at = _f.transform.position;
                float moved = (at.x - _lastX) * Facing;
                _lastX = at.x;
                if (Set.idleOnly) (_clip, Exposure) = Stand(_clock);
                else if (_fall.On && !_f.Kneeling && !_f.Impaled) (_clip, Exposure, at) = _fall.Picture(Set, size);
                else (_clip, Exposure) = Pick(moved);
                if (Kage && _clip.id == "Jump" && _f.state != FState.Land)
                {
                    // Each drawing is cropped to put its lowest boot on the deck. In the air that would
                    // drop his hips as his knees tuck and lift them as he reaches for the ground.
                    var idle = Set.Clips[SpriteClips.Idle];
                    float hips = SpriteFighterView.Anchor(idle, idle.images[idle.At(0)].pivot, default, 1, size).y;
                    float tuck = SpriteFighterView.Anchor(_clip, _clip.images[_clip.At(Exposure)].pivot, default, 1, size).y;
                    at.y += (hips - tuck) * KMath.Smooth01(Mathf.Clamp01((at.y - _f.Floor) / .35f));
                }
                if (_f.Impaled && HeadIn(_clip, Exposure) is { } head && _f.PlantedWeapon is { } shaft)
                    at.x = shaft.AlongX(at.y + head.y) - rig.facing * head.x;       // his head stays on the shaft, and the rest of him hangs from it
                Slip(dt);
                _feet = at + new Vector2(_slide * rig.facing, 0f);
                _fall.Drawn(_feet + Vector2.up * SpriteFall.Hips(_clip, Exposure, size), _feet.y);
                Breath?.Step(dt, SpriteClips.Base(_clip.id) == SpriteClips.Idle && _f.state != FState.Ultimate && !_fall.On, Works);
            }
            _view.Show(_clip, Exposure, _feet + rig.PaintOffset, Facing);

            Breath?.Place(_clip, _clip.images[_clip.At(Exposure)], _view.transform.position, Facing, Scale);

            var (colour, flash, alpha) = rig.Tint;
            Body.sortingOrder = rig.baseOrder;
            bool dressed = Dress(dt, alpha);
            Body.enabled = alpha > 0f && !dressed;
            bool upright = Body.transform.rotation == Quaternion.identity;
            _dresser?.Show(dressed, colour, flash, alpha, upright ? Breath : null);
            _block.SetVector(MeshKit.PropColor, new Vector4(1f, 1f, 1f, alpha));
            // an echo is lit in violet too, and still flashes white
            if (_view.IsHollow && Mathf.Min(colour.r, colour.g, colour.b) < .9f) colour = EchoPalette.Keep(colour);
            _block.SetColor(MeshKit.PropFlashColor, colour);
            _block.SetFloat(MeshKit.PropFlash, flash);
            if (_view.IsHollow) SpriteFighterView.Tear(_block, _torn, _tornSeed);
            if (_repaints) _block.SetFloat(AkariPaint.LevelId, AkariPaint.Level(_f));
            if (Breathes)
            {
                Breath.Give(_block, upright);
                Breath.GiveCell(_block, Body);
            }
            Body.SetPropertyBlock(_block);
        }

        float _torn, _tornSeed, _tornLeft, _tornNext = 2f;      // an echo's picture: pixels it is torn by now, in which bands, for how long yet, and seconds until it slips by itself
        const float TornByHit = .17f, TornBySelf = .09f;

        /// <summary>An echo doesn't hold together: a blow he takes tears his picture for a moment, and every few seconds it slips by itself.</summary>
        void Glitch(bool entered, float dt)
        {
            if (entered && _f.state is FState.Hitstun or FState.Launched or FState.Thrown or FState.KO) (_tornLeft, _torn) = (TornByHit, 3f);
            else if ((_tornNext -= dt) <= 0f) (_tornNext, _tornLeft, _torn) = (2.4f + 2.6f * Vfx.Hash(_f.StateEntries, _clock), TornBySelf, 2f);
            if ((_tornLeft -= dt) <= 0f) { _torn = 0f; return; }
            _tornSeed = Mathf.Floor(_tornLeft * 20f) * 3.7f + _f.StateEntries;      // other bands every three frames
            if (_tornLeft < TornBySelf * .5f) _torn = 1f;
        }

        /// <summary>What takes his breath away: anything but standing, walking and holding his guard.</summary>
        bool Works => _f.state is FState.Attack or FState.Run or FState.Dash or FState.Air or FState.Hitstun or FState.Blockstun or FState.Launched or FState.Thrown or FState.Ultimate;

        /// <summary>The middle of his head in a picture, metres forward of his feet and up; null for a clip whose manifest has none.</summary>
        Vector2? HeadIn(SpriteClip clip, float exposure) => clip.images[clip.At(exposure)].head is { Length: 4 } h
            ? SpriteFighterView.Anchor(clip, new[] { (h[0] + h[2]) / 2f, (h[1] + h[3]) / 2f }, default, 1f, Scale) : null;

        /// <summary>Where his head is as a weapon is driven through it: metres forward of his feet and up. Null for a set that does not say.</summary>
        internal Vector2? ImpaledHead => Has(SpriteClips.Impaled, out var hangs) ? HeadIn(hangs, DrivenDown) : null;

        /// <summary>The same for the foot of his skull and the crown of his head.</summary>
        internal (Vector2 skull, Vector2 crown)? ImpaledSkull => Has(SpriteClips.Impaled, out var hangs) && hangs.images[hangs.At(DrivenDown)].head is { Length: 4 } h
            ? (SpriteFighterView.Anchor(hangs, new[] { h[0], h[1] }, default, 1f, Scale), SpriteFighterView.Anchor(hangs, new[] { h[2], h[3] }, default, 1f, Scale)) : null;

        /// <summary>His head in the picture on show, foot of the skull and crown, in the world; null where the picture does not say.</summary>
        public (Vector2 skull, Vector2 crown)? Head => _clip.images[_clip.At(Exposure)].head is { Length: 4 } h
            ? (World(new[] { h[0], h[1] }), World(new[] { h[2], h[3] })) : null;

        /// <summary>World position on the drawn weapon, 0 at the grip to 1 at the tip.</summary>
        public Vector2 Weapon(float along)
        {
            var image = _clip.images[_clip.At(Exposure)];
            return Vector2.LerpUnclamped(World(image.Blade_Hilt), World(image.Blade_Tip), along);
        }

        /// <summary>
        /// The sparks and the call-out go up before the next Draw. Show the catch now so the hit-stop holds the very
        /// blade they sit on, even on a turn. A sub-boss without a Parry catches with its raised guard.
        /// The solver still locks the two skeletons together at its own crossing.
        /// </summary>
        internal Vector2 ParryContact(Vector2 solved)
        {
            if (!Kage && _f.Tier != CombatTier.Sub) return solved;
            if (!Has("Parry", out _) && Has(SpriteClips.Block, out var block) && !block.loop)
                _guard = block.frameCount / (float)block.fps;
            Draw(0f);
            if (SpriteClips.Base(_clip.id) is not ("Parry" or SpriteClips.Block)) return solved;
            // Garan fights with his gauntlets until Storm. His cleaver hangs behind him.
            if (_clip.weapon == "sheathed" && (Kage || _f.CharacterId == Garan.Id)) return solved;
            var a = Weapon(0f);
            var b = Weapon(1f);
            if (OffWeapon(0f, out var grip) && OffWeapon(1f, out var tip))
            {
                // In Second Hand the scabbard intercepts the blow while the kodachi stays over her shoulder.
                if (_f.CharacterId == Sayo.Id && Set.Stance == "second") (a, b) = (grip, tip);
                else if (Kage)   // Tsubame catches at the crossing of the two knives.
                {
                    // where the two lines cross, kept on the steel of the near one: the ends alone (ParryContactSolver.ClosestPoints) would answer with his grip
                    Vector2 near = b - a, off = tip - grip, apart = grip - a;
                    float lean = near.x * off.y - near.y * off.x;
                    return a + near * Mathf.Clamp(Mathf.Abs(lean) > 1e-5f ? (apart.x * off.y - apart.y * off.x) / lean : .5f, .2f, .9f);
                }
            }
            // The chord of a sickle passes through air. Use the hook itself.
            if (_f.CharacterId == Kasane.Id || Set.Library.id == "KageYamigama") return b;
            Vector2 blade = b - a;
            if (blade.sqrMagnitude < .001f) return solved;
            float along = Vector2.Dot(solved - a, blade) / blade.sqrMagnitude;
            return a + blade * Mathf.Clamp(along, .25f, .9f);
        }

        /// <summary>The same on the weapon in his left hand. False when the drawing on show has none there.</summary>
        public bool OffWeapon(float along, out Vector2 at)
        {
            var image = _clip.images[_clip.At(Exposure)];
            bool has = image.Off_Hilt is { Length: 2 } && image.Off_Tip is { Length: 2 };
            at = has ? Vector2.LerpUnclamped(World(image.Off_Hilt), World(image.Off_Tip), along) : default;
            return has;
        }

        /// <summary>World position of the part that strikes in the drawing on show: the weapon's head, a boot, a fist.</summary>
        public Vector2 Contact => World(_clip.images[_clip.At(Exposure)].contact);

        /// <summary>
        /// A place on the drawing on show, in the world: for the way he faces, his size and the slide of a blow. False when his set has no such point, as
        /// every set drawn without them, and the caller uses what it has: <see cref="Contact"/>, <see cref="Weapon"/> or the skeleton.
        /// <paramref name="hidden"/> when his body is in front of it: the place still holds, but nothing should shine there over the drawing.
        /// </summary>
        public bool Point(SpritePoint point, out Vector2 at, out bool hidden) =>
            Point(_clip.images[_clip.At(Exposure)], point, out at, out hidden);

        internal bool Point(SpriteExposure image, SpritePoint point, out Vector2 at, out bool hidden)
        {
            bool has = image.Point(point, out var uv, out hidden);
            (_uv[0], _uv[1]) = (uv.x, uv.y);
            at = has ? World(_uv) : default;
            return has;
        }

        /// <summary>
        /// Where the thing he carries stands in the drawing on show: <paramref name="at"/> is the middle of its base, and <paramref name="turn"/> its turn about that point as
        /// a z rotation in the world (degrees, positive counter-clockwise), whichever way he faces. Draw it behind him: his arms and fists go over it. False while his hands are
        /// empty, so before he has lifted it and from the moment he lets go.
        /// </summary>
        public bool Carried(out Vector2 at, out float turn)
        {
            (at, turn) = (default, 0f);
            if (_clip.images[_clip.At(Exposure)].load is not { Length: >= 6 } load) return false;
            (_uv[0], _uv[1]) = (load[0], load[1]);
            var back = World(_uv);
            (_uv[0], _uv[1]) = (load[3], load[4]);
            var front = World(_uv);
            at = (back + front) / 2f;
            var along = (front - back) * Facing;
            turn = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
            return true;
        }

        /// <summary>Where the drawing stands: the feet of the picture on show, shaken and slid as it is.</summary>
        internal Vector2 Stands => _view.transform.position;

        /// <summary>The clip and exposure that show the move he is playing at the frame the fight has reached, which may not be drawn yet.</summary>
        internal (SpriteClip, float) Shows(MoveDef move) => Move(move, 0f);

        Vector2 World(float[] uv) => SpriteFighterView.Anchor(_clip, uv, _view.transform.position, Facing, Scale);

        /// <summary>
        /// Metres a window's hit point lies beyond the drawn weapon while <paramref name="clip"/> strikes at <paramref name="exposure"/>;
        /// negative when the drawing reaches further. No slide in it.
        /// </summary>
        public float Gap(MoveDef move, HitWindow window, SpriteClip clip, int exposure)
        {
            float drawn = float.MinValue;
            foreach (int strike in clip.strikes)
                if (exposure == strike || exposure == strike + 1)
                    for (int e = strike; e <= strike + 1 && e < clip.frameCount; e++)
                        drawn = Mathf.Max(drawn, SpriteFighterView.Anchor(clip, clip.images[clip.At(e)].contact, default, 1f, Scale).x);
            return drawn == float.MinValue ? 0f : _f.StrikeExtent(move, window) - drawn;
        }

        /// <summary>
        /// The hit point of a window that gets furthest ahead, which is what <see cref="Gap"/> holds the drawing to: which it is, the frame it is there, and
        /// where, in world metres ahead of his feet and up. It needs no sprite set. For the exporter of Tools/kage_combat/raikon_reach.json, not for a fight.
        /// </summary>
        public static (HitPoint point, int frame, Vector2 at) Furthest(Fighter f, MoveDef move, HitWindow window)
        {
            float far = f.StrikeExtent(move, window);
            // The same sum for one point on one frame. Extents start from nothing, so a point behind him counts as at his feet.
            float Reach(HitPoint point, int frame) => f.StrikeExtent(move, new HitWindow
            {
                from = frame, to = frame, points = new[] { point }, bladeFrom = window.bladeFrom, bladeTo = window.bladeTo, chainWhip = window.chainWhip,
            });
            var (best, at) = (window.points[0], window.from);
            float most = float.MinValue;
            for (int frame = window.from; frame <= window.to; frame++)
                foreach (var point in window.points)
                {
                    float x = Reach(point, frame);
                    if (x <= most) continue;
                    (best, at, most) = (point, frame, x);
                }

            // StrikeExtent keeps only the distance, so the height comes from the same pose.
            var pose = new Pose();
            move.Evaluate(f.def, at, PoseLib.Ref(), pose);
            var (swAbs, sword) = (pose.hasSwAbs, pose.swAbs);
            f.FinishGrip(pose);
            if (move.airborne)
            {
                // off the floor nothing keeps the point up (Fighter.ApplyGrip)
                (pose.hasSwAbs, pose.swAbs) = (swAbs, sword);
                pose.MarkDirty();
            }
            var fk = new PoseFK(f.def).Solve(pose);
            Vector2 Ahead(Vector2 a, Vector2 b) => a.x > b.x ? a : b;
            Vector2 Along(B bone, Vector2 from, Vector2 to) =>
                Ahead(fk.Point(bone, Vector2.Lerp(from, to, window.bladeFrom)), fk.Point(bone, Vector2.Lerp(from, to, window.bladeTo)));
            var place = best switch
            {
                HitPoint.Blade when f.WhipPoint(fk, move, window, at) is { } whip => whip,      // Kasane's casts land with the weight, not with his sickle
                HitPoint.Blade => Along(B.Sword, f.BladeBaseLocal, f.BladeTipLocal + f.BladeDirLocal * (move.ExtensionAt(at) * f.Weapon.reach)),
                HitPoint.BladeN => Ahead(fk.Point(f.NearBladeBone, f.NearBladeBaseLocal), fk.Point(f.NearBladeBone, f.NearBladeTipLocal)),
                HitPoint.Fist => fk.NearFist,
                HitPoint.FistF => fk.Point(B.HandF, f.def.BindLocal(B.Sword)),
                HitPoint.Hilt => fk.Point(B.HandF, f.def.hiltLocal),
                HitPoint.FootN => Ahead(fk.Point(B.FootN, f.def.footTipLocal), fk.Point(B.FootN, f.def.heelLocal)),
                HitPoint.FootF => Ahead(fk.Point(B.FootF, f.def.footTipLocal), fk.Point(B.FootF, f.def.heelLocal)),
                HitPoint.ShinN => fk.Point(B.LegNL, Shin),
                HitPoint.ShinF => fk.Point(B.LegFL, Shin),
                HitPoint.KneeN => fk.pos[(int)B.LegNL],
                HitPoint.Head => fk.Point(B.Head, f.BrowLocal),
                _ => throw new System.NotSupportedException(best.ToString()),
            } * Mathf.Abs(f.transform.localScale.x);
            if (Mathf.Abs(Mathf.Max(0f, place.x) - far) > .002f)
                throw new System.InvalidOperationException($"{move.id}: the {best} is {place.x:0.000} m ahead on frame {at}, but the blow reaches {far:0.000} m");
            return (best, at, new Vector2(far, place.y));
        }
        static readonly Vector2 Shin = new(0f, -.1f);        // Fighter.ShinLocal

        // While a blow is live the picture steps out until the drawn weapon ends where the skeleton's does.
        void Slip(float dt)
        {
            if (_slideFacing != _f.rig.facing) { _slideFacing = _f.rig.facing; _slide = 0f; }
            var move = _f.state == FState.Attack ? _f.move : null;
            if (move != null && _clip.Live((int)Exposure))
                foreach (var window in move.hits)
                    if (_f.moveFrame >= window.from && _f.moveFrame <= window.to)
                    {
                        float gap = Gap(move, window, _clip, (int)Exposure);
                        // blows that share one strike of the clip share its slide
                        if (_clip.strikes.Length < move.hits.Count)
                            foreach (var other in move.hits) gap = Mathf.Max(gap, Gap(move, other, _clip, (int)Exposure));
                        if (_live != window) (_live, _skipped) = (window, Skipped(move, window, Mathf.Clamp(gap, 0f, MaxSlide)));
                        _slide = Mathf.Clamp(gap + _skipped, 0f, MaxSlide);
                        return;
                    }
            _live = null;
            _slide = Mathf.MoveTowards(_slide, 0f, SlideBack * dt);
        }

        /// <summary>
        /// Metres a foe's weapon still ends short of the blow, slid by <paramref name="slide"/>, because he is quick: a move played faster than its frames passes
        /// over the first drawing of a strike, which is often the one that reaches furthest. Nothing when that drawing is shown, or the gap can't be seen.
        /// </summary>
        float Skipped(MoveDef move, HitWindow window, float slide)
        {
            float start = _clip.Exposure(move, Mathf.Max(_f.MoveTime, _f.moveFrame));
            int strike = (int)start;
            if (System.Array.IndexOf(_clip.strikes, strike) < 0) strike--;
            if (Kage || strike < 0 || _clip.At(start) == _clip.At(strike)) return 0f;
            float rate = Mathf.Max(.1f, _f.PlaybackRate), drawn = float.MinValue;
            for (float t = Mathf.Max(_f.MoveTime, _f.moveFrame); t < window.to + 1; t += rate)
                drawn = Mathf.Max(drawn, SpriteFighterView.Anchor(_clip, _clip.images[_clip.At(_clip.Exposure(move, t))].contact, default, 1f, Scale).x);
            float lacks = _f.StrikeExtent(move, window) - drawn - slide;
            return lacks > Short ? lacks : 0f;
        }

        /// <summary>
        /// A foe's guard goes on from where it is: a blow it stops leaves it up, and it comes down the way it went up. It used to begin again from the bottom
        /// after every blow and to be gone in one frame, and Kuroe, who raises hers for a third of a second at a time, flickered with it.
        /// </summary>
        void RaiseGuard(float dt)
        {
            if (Kage || !Has(SpriteClips.Block, out var block) || block.loop) { _guard = 0f; return; }
            float whole = block.frameCount / (float)block.fps;
            _guard = _f.state switch
            {
                FState.Blockstun => Mathf.Min(whole, _guard + dt * GuardCatch),
                FState.Idle or FState.Crouch when _f.InGuardStance => Mathf.Min(whole, _guard + dt),
                FState.Idle or FState.Crouch or FState.Walk => Mathf.Max(0f, _guard - dt * GuardDrop),
                _ => 0f,
            };
        }

        /// <summary>
        /// A foe closing in breaks into a run for two to six frames and is there. His running carry holds the weapon somewhere else, so it flashed up and was
        /// gone: he goes on in his walking drawings until he has run for <see cref="RunIn"/>.
        /// </summary>
        void RunOn(float dt)
        {
            if (_f.state is FState.Run or FState.Dash)
            {
                _ran = _f.state == FState.Dash ? RunIn : _ran + dt;
                if (_ran >= RunIn) _runs = RunIn;
            }
            else
            {
                _runs = _f.state is FState.Walk or FState.Skid ? Mathf.Max(0f, _runs - (_f.state == FState.Walk ? dt : 0f)) : 0f;
                if (_f.state != FState.Skid) _ran = 0f;
            }
        }

        /// <summary>A new round finds him with his guard down, and what hangs on him at rest.</summary>
        internal void DropGuard()
        {
            _guard = 0f;
            _snap = true;
        }

        SpriteClip Death => Set.Clips[SpriteClips.Death];

        (SpriteClip, float) Pick(float moved)
        {
            if (_f.Kneeling) return Has(Kneel, out var kneel) ? Once(kneel, _f.StorySeconds) : Part(Death, KneelAt);
            if ((_f.Pinned || _f.Impaled) && Held() is { Item1: not null } held) return held;
            if (_f.Thing != null && Carries(moved) is { Item1: not null } carries) return carries;
            switch (_f.state)
            {
                case FState.Ultimate when _f.ArtPicture(Set) is { } art: return art;        // his weapon's rage art shows its own
                case FState.Attack when _f.move != null: return Move(_f.move, moved);
                case FState.Idle or FState.Crouch or FState.Walk or FState.Land or FState.Skid
                    when Has("Parry", out var parry) && _sinceParry * parry.fps < parry.frameCount && (_sinceParry == 0f || _f.state is FState.Idle or FState.Crouch):
                    return Once(parry, _sinceParry);
                case FState.Idle or FState.Crouch or FState.Walk when _guard > 0f && !_f.InGuardStance: return Guard(_guard);     // coming down
                case FState.Walk or FState.Run or FState.Skid when !Kage: return _runs <= 0f && _f.GaitDir < 0f && Has(SpriteClips.WalkBack, out var back) ? Steps(back, -moved) : Steps(Set.Clips[_runs > 0f ? SpriteClips.Run : SpriteClips.Walk], moved);
                case FState.Walk: return Steps(Set.Clips[SpriteClips.Walk], moved);
                case FState.Dash when !_f.Grounded: return Airborne();
                case FState.Dash when !_f.IsForwardDash: return Guard(_clock);
                case FState.Run or FState.Dash or FState.Skid: return Steps(Set.Clips[SpriteClips.Run], moved);
                case FState.Air when _f.DroppingThrough && Has(DropThrough, out var drops): return Once(drops, _clock);
                case FState.Air: return Airborne();
                case FState.Climb: return Climbs();
                // the jump's last two drawings are the landing
                case FState.Land when Has("Jump", out var jump):
                    float landing = Mathf.Clamp01(_clock * 60f / _f.LandingFrames);
                    return (jump, jump.frameCount - 2 + landing * (Kage ? 1.99f : 1f));
                case FState.Blockstun: return Guard(Kage ? float.MaxValue : _guard);
                case FState.Hitstun when AkariFight.KneelsBroken(_f) && Has(AkariFight.RequiemSpentId, out var spent):       // ten of ten parried
                    return Part(spent, Mathf.Lerp(AkariFight.KneelingPart.x, AkariFight.KneelingPart.y, _clock / 2f));
                case FState.Hitstun: return Stagger();
                case FState.Thrown: return Once(Set.Clips[SpriteClips.HitRecoil], _clock);      // taken hold of; off his feet he falls (SpriteFall)
                case FState.Idle or FState.Crouch when _f.InGuardStance: return Guard(Kage ? _clock : _guard);
                case FState.Crouch when Has("Crouch", out var crouch): return Once(crouch, _clock);
                case FState.Victory when Has("Noto", out var noto): return (noto, Mathf.Min(NotoFrom + _clock * WinExposures, NotoTo - .01f));
                case FState.Victory when Has("IronGuard", out var salute): return (salute, Mathf.Min(_clock * WinExposures, salute.frameCount - .01f));
                default:
                    return Stand(_clock);
            }
        }

        /// <summary>
        /// Kage stands in the first drawing of his Idle, and the breath alone moves it (<see cref="IdleBreath"/>). The others' drawings go on under theirs: a headband flutters in
        /// young Kage's, a cloak in Raikon's.
        /// </summary>
        (SpriteClip, float) Stand(float seconds)
        {
            if (_f.perches && Has(Perch, out var sits)) return Once(sits, seconds);
            var idle = Set.Clips[SpriteClips.Idle];
            if (IdleAt != null) return (idle, IdleAt(idle, seconds));
            return Kage ? (idle, 0f) : Once(idle, seconds);
        }

        /// <summary>
        /// A foe held by one of Kage's finishers (Fighter.Finisher.cs) as its last blow left it: driven onto one knee, flat on its back,
        /// struggling up again, or knocked out slumped on the spear that pins it. Null for a stagger, which is HitRecoil's.
        /// </summary>
        (SpriteClip, float) Held()
        {
            float t = _f.HeldSeconds;
            if (_f.Impaled)
            {
                if (Has(SpriteClips.Impaled, out var hangs)) return Once(hangs, t + DrivenDown / hangs.fps);
                return Has(Kneel, out var slump) ? Once(slump, t) : Part(Death, Mathf.Min(KneelAt, t));
            }
            switch (_f.HeldAs)
            {
                case FinisherReaction.Kneel: return Has(Kneel, out var kneel) ? Once(kneel, t * 2f) : Part(Death, Mathf.Min(KneelAt, t * 2f));
                case FinisherReaction.Down:
                    if (t < SlammedIn && Has(Launched, out var over)) return Part(over, Mathf.Lerp(.2f, 1f, t / SlammedIn));
                    return Part(Death, Mathf.Lerp(SpriteFall.Lands, 1f, Mathf.InverseLerp(SlammedIn, LiesAfter, t)));
                case FinisherReaction.Rise:
                    float risen = t / Fighter.RiseSeconds;
                    // off its knee it comes back up the way it went down; off its back it gets up as from a fall
                    if (_f.RoseFrom == FinisherReaction.Kneel) return Has(Kneel, out var up) ? Part(up, 1f - risen) : Part(Death, KneelAt * (1f - risen));
                    return Has(GetUp, out var rise) ? Part(rise, risen) : Part(Death, 1f - risen);
                default: return (null, 0f);
            }
        }

        /// <summary>
        /// He stands, walks or jumps with a thing in his hands (SAN-339): the clips CarryIdle, CarryWalk and CarryJump. Without them, or in a move, null: he is drawn as ever.
        /// </summary>
        (SpriteClip, float) Carries(float moved)
        {
            switch (_f.state)
            {
                // the last two exposures of the jump land, and the first takes off
                case FState.Land when Has(Things.CarryJump, out var lands): return (lands, lands.frameCount - 2 + Mathf.Clamp01(_clock * 60f / _f.LandingFrames) * 1.99f);
                case FState.Idle or FState.Crouch or FState.Land or FState.Skid when Has(Things.CarryIdle, out var stands): return Once(stands, _clock);
                case FState.Walk or FState.Run when Has(Things.CarryWalk, out var walks): return Steps(walks, moved);
                case FState.Air when Has(Things.CarryJump, out var jumps): return (jumps, Mathf.Lerp(1f, jumps.frameCount - 2.01f, .5f - _f.rb.linearVelocity.y / (2f * Tuning.Get<LocomotionTuning>().jumpV)));
                default: return (null, 0f);
            }
        }

        /// <summary>He picks a thing up or throws it. A set without the clip shows him down in a crouch, or his throw of a foe.</summary>
        (SpriteClip, float) Handles(MoveDef move)
        {
            float frame = Mathf.Max(_f.MoveTime, _f.moveFrame);
            if (Has(move.id, out var clip)) return (clip, Things.Exposure(clip, move, frame));
            if (move.id == Things.PickUp) return Has("Crouch", out var crouch) ? Part(crouch, 1f - Mathf.Abs(2f * frame / move.total - 1f)) : Guard(_clock);
            clip = Set.ForMove(_f.moves.throwGrab?.id);
            return clip != null ? Part(clip, frame / move.total) : Guard(_clock);
        }

        (SpriteClip, float) Move(MoveDef move, float moved)
        {
            if (Things.Is(move)) return Handles(move);
            var moves = _f.moves;
            float part = Mathf.Clamp01(_f.MoveTime / Mathf.Max(1, move.total));
            if (move == moves.getUp || move == moves.getUpFront)
                return Has(GetUp, out var rise) ? Part(rise, part) : Part(Death, 1f - part);
            var clip = Set.ForMove(move.id);
            if (move.id == RemAbilities.HollowRewind && RemMemory.Peek(_f)?.Undoes == RemAbilities.CorruptionCrush && Has(SpriteSplices.CrushRewound, out var undone)) clip = undone;
            if (clip == null && move == moves.roll && !Has("Roll", out clip)) return Steps(Set.Clips[SpriteClips.Run], moved);
            if (clip == null && move == moves.backflip) return Guard(_clock);       // straight back, as a dash back: his guard up, not a run in reverse
            if (clip == null && move == SparHands.Drop) Has(SpriteClips.DropWeapon, out clip);
            if (clip == null && move.id == RemAbilities.MaskFalls) return Knelt(move);
            clip ??= Closest(move);
            if (clip == null || clip.id == SpriteClips.Block) return Guard(_clock);
            // moveFrame rounds a time a hair short of a frame up to it, and the hit windows go by moveFrame.
            float frame = Mathf.Max(_f.MoveTime, _f.moveFrame);
            // A heavier throw shown by the shoulder throw's drawing takes hold and lets go on the same pictures as it does. A throw with a
            // drawing of its own is timed by itself, though that drawing may stand in for the shoulder throw too (Garan's clinch).
            if (move.isThrow && clip.id != move.id && moves.throwGrab is MoveDef drawn && drawn != move && Set.ForMove(drawn.id) == clip)
                return (clip, clip.Exposure(drawn, Retime(frame, move, drawn)));
            return (clip, clip.Exposure(move, frame));
        }

        /// <summary>Corrupted Rem with his mask broken (RemAbilities.Finale.cs): down on his knee at the pace of the clip, held there, and up again in the last frames of the move. Without that clip, as deep as a fall has him.</summary>
        (SpriteClip, float) Knelt(MoveDef move)
        {
            float time = Mathf.Min(_f.MoveTime, (move.total - _f.MoveTime) * 2f) / 60f;
            return Has(Kneel, out var knee) ? Once(knee, time) : Part(Death, KneelAt * Mathf.Clamp01(time / .22f));
        }

        /// <summary>The frame of <paramref name="to"/> at the same point of the grab, the carry or the recovery as <paramref name="frame"/> of <paramref name="from"/>.</summary>
        static float Retime(float frame, MoveDef from, MoveDef to)
        {
            if (frame <= from.grabFrame) return frame * to.grabFrame / Mathf.Max(1, from.grabFrame);
            if (frame <= from.releaseFrame) return Mathf.Lerp(to.grabFrame, to.releaseFrame, Mathf.InverseLerp(from.grabFrame, from.releaseFrame, frame));
            return Mathf.Lerp(to.releaseFrame, to.total, Mathf.InverseLerp(from.releaseFrame, from.total, frame));
        }

        /// <summary>For a blow no clip names: a kick for a leg, a slash for one from above, else a swing. Null for a move with no blow.</summary>
        SpriteClip Closest(MoveDef move)
        {
            if (move.hits.Count == 0) return null;
            var hit = move.hits[0];
            bool leg = hit.points.Length > 0 && hit.points[0] is HitPoint.FootN or HitPoint.FootF or HitPoint.ShinN or HitPoint.ShinF or HitPoint.KneeN;
            string want = leg ? "kick" : hit.level == HitLevel.Overhead || hit.strikeVector == StrikeVector.HighOverhead ? "slash" : "spin";
            SpriteClip any = null;
            foreach (var clip in Set.Clips.Values)
            {
                if (clip.strikes.Length == 0) continue;
                if (clip.attackType == want) return clip;
                if (any == null || any.attackType == "kick") any = clip;
            }
            return any;
        }

        /// <summary>The clips of an arena with ledges (SAN-317): up and down a climb, over the top of it, and through a ledge. A set without them has a stand-in.</summary>
        internal const string Climb = "Climb", ClimbTop = "ClimbTop", DropThrough = "DropThrough", Hang = "Hang", Perch = "Perch";

        /// <summary>
        /// On a climb. His drawings go by the metres he has climbed, up and down again, so he hangs still when he does not move; and over the top by the way he has made.
        /// Until a set has the clips it is his jump: the gathered pictures of it, one after the other.
        /// </summary>
        (SpriteClip, float) Climbs()
        {
            float top = _f.ClimbTopPart;
            if (top > 0f && Has(ClimbTop, out var over)) return Part(over, top);
            if (_f.perches && Has(Hang, out var hangs)) return Once(hangs, _clock);
            if (Has(Climb, out var climb))
                return (climb, Mathf.Min(Mathf.Repeat(_f.Climbed / (climb.stride > 0f ? climb.stride * Scale : Fighter.ClimbCycle), 1f) * climb.frameCount, climb.frameCount - .001f));
            if (!Has("Jump", out var jump)) return (Set.Clips[SpriteClips.Run], 0f);
            return (jump, Mathf.Min(jump.frameCount - 2.01f, 1f + Mathf.PingPong(_f.Climbed * 4f, 2f)));
        }

        // The jump's first drawing takes off and its last two land. The ones between follow him from rising to falling.
        (SpriteClip, float) Airborne()
        {
            if (!Has("Jump", out var jump)) return (Set.Clips[SpriteClips.Run], 0f);
            float speed = _f.rb.linearVelocity.y;
            float falling = Mathf.Clamp01(.5f - speed / (2f * Tuning.Get<LocomotionTuning>().jumpV));
            if (Kage)
            {
                // A tap, a full jump and a second jump all open into the same pre-landing pose.
                // Velocity alone misses the last poses on a short jump and can spring back on ground contact.
                float y = Mathf.Max(0, _f.Pos.y - _f.Floor);
                _highest = speed > 0 ? y : Mathf.Max(y, _highest);
                if (speed <= 0 && _highest > 0)
                {
                    // The last airborne sample can be a whole physics step above the deck.
                    float remaining = Mathf.Max(0f, y + speed * Time.fixedDeltaTime - .025f);
                    falling = .5f + .5f * Mathf.Sqrt(1f - remaining / _highest);
                }
                float last = jump.frameCount - 2 - jump.frameCount / (float)jump.drawings.Length;
                return (jump, Mathf.Lerp(1f, last, falling));
            }
            return (jump, 1f + falling * (jump.frameCount - 4));
        }

        bool Has(string id, out SpriteClip clip) => Set.Clips.TryGetValue(id, out clip) || (_view.beside && _view.beside.Clips.TryGetValue(id, out clip));

        static (SpriteClip, float) Part(SpriteClip clip, float part) => (clip, Mathf.Clamp01(part) * (clip.frameCount - .01f));

        static (SpriteClip, float) Once(SpriteClip clip, float seconds) => clip.loop
            ? (clip, Mathf.Repeat(seconds * clip.fps, clip.frameCount))
            : (clip, Mathf.Min(seconds * clip.fps, clip.frameCount - .01f));

        // A blocked blow lands on a guard that is already up. A looping guard has no last drawing to hold.
        (SpriteClip, float) Guard(float seconds)
        {
            var block = Set.Clips[SpriteClips.Block];
            return Once(block, block.loop ? _clock : Mathf.Min(seconds, 60f));
        }

        // Steps follow the ground he covers, forwards or back, so a planted foot stays put.
        (SpriteClip, float) Steps(SpriteClip clip, float moved)
        {
            _step = Mathf.Repeat(_step + moved / Mathf.Max(.1f, clip.stride * Scale), 1f);
            return (clip, Mathf.Min(_step * clip.frameCount, clip.frameCount - .001f));
        }

        /// <summary>
        /// Kage's recoil <paramref name="seconds"/> into a stun with <paramref name="left"/> more to go, in exposures. It fills the stun as a foe's does, but
        /// a long one never stands still: he is struck back at once, sinks on through the reel for as long as it lasts, and comes out of it into
        /// his stance.
        /// </summary>
        public static float Reel(SpriteClip clip, float seconds, float left)
        {
            const float Struck = 3f, Out = 1.5f;        // exposures at the clip's own speed, at each end
            float end = clip.frameCount - .01f, all = seconds + left, whole = clip.frameCount / (float)clip.fps;
            if (all <= whole) return Mathf.Clamp(seconds / Mathf.Max(.01f, all), 0f, 1f) * end;
            float at = seconds * clip.fps, rest = left * clip.fps;
            if (at < Struck) return at;
            if (rest < Out) return Mathf.Clamp(clip.frameCount - rest, 0f, end);
            return Mathf.Lerp(Struck, clip.frameCount - Out, (at - Struck) / Mathf.Max(.01f, at + rest - Struck - Out));
        }

        // The recoil fills the stun, so he is back in his stance when he can act. A long one waits at the clip's cancel frame.
        (SpriteClip, float) Stagger()
        {
            var clip = Set.Clips[SpriteClips.HitRecoil];
            if (Kage) return (clip, Reel(clip, _clock, _f.StunLeft / 60f));
            float left = _f.StunLeft / 60f, whole = clip.frameCount / (float)clip.fps, all = _clock + left;
            if (all <= whole) return Part(clip, _clock / Mathf.Max(.01f, all));
            float wait = clip.cancelFrame > 0 ? clip.cancelFrame : clip.frameCount * .5f;
            float at = Mathf.Min(_clock * clip.fps, Mathf.Max(wait, clip.frameCount - left * clip.fps));
            return (clip, Mathf.Clamp(at, 0f, clip.frameCount - .01f));
        }
    }
}
