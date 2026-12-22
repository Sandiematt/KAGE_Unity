using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Kage.CombatLab
{
    /// <summary>Kage's controller: input buffer, move flow, physics, hit tests and the training dummy.</summary>
    public sealed class CombatArena : MonoBehaviour
    {
        /// <summary>Kage's sprites, manifest and shadow.</summary>
        public SpriteFighterView view;
        public BoxCollider2D dummy;
        public Transform dummyShadow;
        /// <summary>F2 swaps the dummy for him.</summary>
        public HeavyFoe foe;
        public SpriteRenderer player => view.body;
        public bool Fighting { get; private set; }
        public InkImpact effects;
        public CombatHud hud;
        public int Hits { get; private set; }
        public int Frame { get; private set; }
        public string Move => current?.id;

        /// <summary>
        /// Size of the fighters, their reach, travel and effects against the first version. The camera stays put.
        /// It is the size Kage's sprites are drawn at.
        /// </summary>
        public const float Size = SpriteClips.KageSize;

        static readonly string[] Lights = { "LightCut1", "LightCut2", "LightCut3" };
        static readonly string[] Palms = { "PalmStrike1", "PalmStrike2", "HighKick" };
        static readonly string[] Kicks = { "FrontKick", "SpinKick" };
        // Forward speed given on a strike exposure, before Size. Travel in open space is speed * Size / friction.
        static readonly Dictionary<string, float> Lunges = new() {
            ["LightCut1"] = 7.5f, ["LightCut2"] = 7, ["LightCut3"] = 8.5f, ["HeavyOverhead"] = 7,
            ["Thrust"] = 12, ["SlideSlash"] = 14, ["AirDiveSlash"] = 3, ["SpinSlashHigh"] = 6.5f,
            ["LowSweepSpin"] = 6, ["SwordFlurry"] = 6, ["HighKick"] = 7, ["FrontKick"] = 8.5f, ["SpinKick"] = 7,
            ["DropKick"] = 10, ["PalmStrike1"] = 6.5f, ["PalmStrike2"] = 7, ["ShadowPalmBurst"] = 4
        };
        const float Friction = 13, SlideFriction = 5, RunSpeed = 4.1f * Size, LeapSpeed = 5 * Size, DiveSpeed = 22 * Size;
        const float Gravity = 30 * Size, JumpSpeed = 9.8f * Size, RollDistance = 3 * Size; // A jump peaks 1.6 * Size up.
        const float Buffer = .2f, Grace = .1f, ChainIdle = .6f, ComboIdle = 1.5f;
        // Centers ease apart inside Reach and never close past Core on foot.
        const float Reach = 1.1f * Size, Core = .85f * Size;
        // A foe's blow counts from here on for Kage: inside this many units of a swing he may still defend.
        const float ThreatRange = 2.6f * Size;
        enum Blow { Missed, Parried, Guarded, Landed }
        // Kage can't be hit while he is down or for this long after he stands up. Foes keep their distance until then. His own attack ends it early.
        const float WakeGuard = .8f;
        const float Stagger = .32f, Telegraph = .5f, SwingTime = .15f, ParryWindow = 4f / 60 + .001f, DeathHold = 1.2f, LandTime = .13f;
        // Seconds the fight stops when the foe blocks. A hit stops it for .06.
        const float BlockStop = .035f;

        Dictionary<string, SpriteClip> clips;
        // Unity would bring these back after a recompile as blank copies, so Load finds them again.
        [NonSerialized] SpriteClip current, idle, run, crouch, jump;
        // One buffered command, with the modifiers held when it was pressed.
        Key want;
        int wantDir;
        bool wantDown, wantAir, wantRun;
        float wantTime;
        // Held keys, read once per frame.
        bool down, guardHeld, lightHeld;
        Vector3 rest;
        int facing = 1, side = -1, moveDir, beat, strikeAt, lightStep, palmStep, kickStep, pressJ, movePress, combo, blows;
        float x, y, velocity, elapsed, drive, strideTime, loopTime, landTime, chainIdle;
        float jumpTime, coyote, guardTime, guardAge = 9, comboTime, train, swing, stagger, knockback;
        Vector2 bladeOffset;
        float bladeAngle, strikeAngle;
        bool live, struck;
        float wake;
        bool Helpless => Move == SpriteClips.Death || wake > 0;
        // The effects are dressing: with none, or with them switched off, the fight runs the same.
        InkImpact Fx => effects && effects.isActiveAndEnabled ? effects : null;
        bool Frozen => Fx && Fx.FreezeRemaining > 0;

        // The picture on screen. It moves on between exposures, and so do the blade and limb anchors.
        int Shown => current.At(Frame + Mathf.Clamp(elapsed * current.fps - beat, 0, .99f));
        SpriteExposure Now => current.images[Shown];
        bool Grounded => y <= 0 && velocity <= 0;
        // AirDiveSlash hangs in the air until its strike.
        bool Falling => !Grounded && (Move != "AirDiveSlash" || live);
        // Whoever stands across from Kage: the post, or the foe.
        float Across => Fighting ? foe.X : rest.x;
        Collider2D Target => Fighting ? foe.hurtbox : dummy;
        int Toward => x <= Across ? 1 : -1;
        bool PastStrikes => current.strikes.Length == 0 || Frame > current.strikes[^1];
        // Recovery that movement and jump may break.
        bool Cancelable => current != null && Move is not (SpriteClips.Block or "PowerUp" or SpriteClips.Death) &&
            Frame >= current.cancelFrame && PastStrikes;
        bool CanGuard => Grounded && (current == null || Move is not (SpriteClips.Death or "PowerUp") &&
            (current.strikes.Length > 0 ? PastStrikes : Frame >= current.cancelFrame));

        void Awake()
        {
            Load();
            rest = dummy.transform.position;
            if (foe) foe.gameObject.SetActive(false);
            x = player.transform.position.x;
            side = -Toward;
            facing = Toward;
            Pose();
        }

        // Once at the start, and again after a recompile in Play mode, which drops the clips and the move in hand.
        void Load()
        {
            if (clips != null) return;
            clips = view.Clips;
            (idle, run, crouch, jump) = (clips[SpriteClips.Idle], clips[SpriteClips.Run], clips["Crouch"], clips["Jump"]);
            End();
        }

        // A stalled editor must not fast-forward the fight.
        void Update() => Step(Mathf.Min(Time.unscaledDeltaTime, .25f));

        // One game frame: read the keyboard, then move. The check scripts call this with exact frames.
        void Step(float dt)
        {
            var kb = Keyboard.current;
            int axis = 0;
            down = guardHeld = lightHeld = false;
            if (kb != null)
            {
                if (kb.f2Key.wasPressedThisFrame) Swap();
                axis = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
                down = kb.sKey.isPressed;
                guardHeld = kb.fKey.isPressed;
                lightHeld = kb.jKey.isPressed;
                // Only one command is buffered, so a later line wins a shared frame. The HUD reads F1.
                if (kb.fKey.wasPressedThisFrame) Press(Key.F, axis);
                if (kb.tKey.wasPressedThisFrame) Press(Key.T, axis);
                if (kb.wKey.wasPressedThisFrame) Press(Key.W, axis);
                if (kb.oKey.wasPressedThisFrame) Press(Key.O, axis);
                if (kb.pKey.wasPressedThisFrame) Press(Key.P, axis);
                if (kb.iKey.wasPressedThisFrame) Press(Key.I, axis);
                if (kb.kKey.wasPressedThisFrame) Press(Key.K, axis);
                if (kb.uKey.wasPressedThisFrame) Press(Key.U, axis);
                if (kb.lKey.wasPressedThisFrame) Press(Key.L, axis);
                if (kb.jKey.wasPressedThisFrame) Press(Key.J, axis);
                if (kb.spaceKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame ||
                    kb.rightShiftKey.wasPressedThisFrame) Press(Key.Space, axis);
            }
            Tick(dt, axis);
        }

        void Press(Key key, int axis)
        {
            switch (key)
            {
                case Key.W: jumpTime = Grace; return;
                case Key.F: guardTime = SwingTime; guardAge = 0; return;
                case Key.T:
                    if (Fighting || train > 0 || Move == SpriteClips.Death) return;
                    train = Telegraph;
                    swing = 0;
                    Note("INCOMING");
                    return;
                case Key.J: pressJ++; break;
            }
            want = key;
            wantTime = Buffer;
            wantDir = axis;
            wantDown = down;
            wantAir = !Grounded;
            wantRun = current == null && strideTime > .12f;
        }

        void Tick(float dt, int axis)
        {
            Load();
            float raw = dt, frozen = Fx ? Fx.FreezeRemaining : 0;
            if (Fx) Fx.Advance(dt);
            if (Fighting) foe.view.Advance(dt); // His flash shows through the hitstop.
            dt = Mathf.Max(0, dt - frozen);
            if (dt == 0) { guardAge += raw; return; }
            wake -= dt;
            if (!Fighting) Sway(dt);
            HoldLight();
            if (Move == SpriteClips.Block && !guardHeld && guardTime <= 0) End();
            TryStart(axis);
            // The age of the F press at the moment of contact, whatever the frame rate.
            if (train > 0 && (train -= dt) <= 0) Incoming(guardAge + train + dt);
            if (Fighting) Duel(dt);
            guardAge += raw;
            float span = dt; // The loop below uses dt up.
            // Step exposure by exposure, so a slow frame skips no strike and moves the same distance.
            for (int i = 0; i < 64 && dt > 0 && !Frozen; i++)
            {
                // The dive holds its strike exposure until the deck.
                bool diving = Move == "AirDiveSlash" && live && Frame == strikeAt && y > 0;
                float step = dt;
                if (current != null && !diving) step = Mathf.Min(dt, Mathf.Max(0, (beat + 1f) / current.fps - elapsed));
                // Stop at touchdown, so nothing airborne carries on past it.
                if (Falling)
                    step = Mathf.Min(step, (velocity + Mathf.Sqrt(velocity * velocity + 2 * Gravity * y)) / Gravity + .0001f);
                Travel(step, axis);
                dt -= step;
                if (diving)
                {
                    if (y == 0) TryHit(false);
                    continue;
                }
                if (current == null) continue;
                elapsed += step;
                if (elapsed < (beat + 1f) / current.fps - .0001f) continue;
                elapsed = ++beat / (float)current.fps;
                Next();
                TryStart(axis);
            }
            Track();
            // The stroke moves with the lunge. Anything it visibly reaches is a hit.
            if (current != null) TryHit(false);
            Pose();
            if (Fx) Fx.Charge(new Vector2(x, y), Move == "PowerUp");
            if (hud) hud.ShowMove(Move ?? (!Grounded ? "Jump" : down ? "Crouch" : strideTime > 0 ? SpriteClips.Run : null));

            if (current == null && (chainIdle += span) > ChainIdle) lightStep = palmStep = kickStep = 0;
            if ((wantTime -= span) <= 0) want = Key.None;
            jumpTime -= span;
            guardTime -= span;
            coyote = Grounded ? Grace : coyote - span;
            if (comboTime > 0 && (comboTime -= span) <= 0)
            {
                combo = 0;
                if (hud) hud.ShowHits(Hits, 0);
            }
        }

        // J still down from the press that started a light cut turns it into the cleave.
        void HoldLight()
        {
            if (!lightHeld || movePress != pressJ || current == null || !current.id.StartsWith("LightCut")) return;
            if (!live)
            {
                if (elapsed >= .2f) Begin("HeavyOverhead", moveDir);
            }
            else if (elapsed >= .3f && want == Key.None)
            {
                movePress = -1;
                want = Key.U;
                wantDir = moveDir;
                wantTime = Buffer;
            }
        }

        string Resolve() => want switch {
            Key.J => wantAir ? "AirDiveSlash" : wantDown ? "SlideSlash" : Lights[lightStep],
            Key.U => "HeavyOverhead",
            Key.K => "Thrust",
            Key.I => wantDown ? "LowSweepSpin" : "SpinSlashHigh",
            Key.L => wantAir ? "DropKick" : wantDown ? Kicks[kickStep] : wantRun ? "DropKick" : Palms[palmStep],
            Key.O => "ShadowPalmBurst",
            Key.P => "PowerUp",
            _ => "Roll"
        };

        bool Ready(string id)
        {
            if (!Grounded && !(wantAir && id is "AirDiveSlash" or "DropKick")) return false;
            if (current == null || Move == SpriteClips.Block) return true;
            if (Move == SpriteClips.Death) return false;
            // The special always flows into its flurry, unless he rolls out.
            if (Move == "PowerUp") return id == "Roll";
            // Attacks can be rolled out of before they strike and right after.
            if (id == "Roll" && current.strikes.Length > 0) return Frame < current.strikes[0] || PastStrikes;
            return Frame >= current.cancelFrame;
        }

        // Start whatever the buffer, the jump buffer, the guard key or the stick may start now.
        void TryStart(int axis)
        {
            if (want != Key.None)
            {
                string id = Resolve();
                if (Ready(id))
                {
                    int dir = id == "Roll" && wantDir == 0 ? facing : wantDir;
                    movePress = want == Key.J ? pressJ : -1;
                    want = Key.None;
                    Begin(id, dir);
                }
            }
            if (jumpTime > 0 && (Grounded || coyote > 0 && velocity <= 0) &&
                (current == null || Move == SpriteClips.Block || Cancelable))
            {
                End();
                velocity = JumpSpeed;
                jumpTime = coyote = landTime = 0;
            }
            if ((guardHeld || guardTime > 0) && want == Key.None && Move != SpriteClips.Block && CanGuard) Begin(SpriteClips.Block, 0);
            if (axis != 0 && Grounded && Cancelable) End();
        }

        // dir 0 faces the dummy. A move never turns around after this.
        void Begin(string id, int dir)
        {
            Load();
            current = clips[id];
            Frame = beat = 0;
            elapsed = drive = strideTime = landTime = chainIdle = 0;
            live = struck = false;
            if (current.strikes.Length > 0) wake = 0; // Striking back gives the protection up.
            moveDir = dir;
            facing = dir != 0 ? dir : Toward;
            // Every other move breaks a chain.
            lightStep = id == "LightCut1" ? 1 : id == "LightCut2" ? 2 : 0;
            palmStep = id == "PalmStrike1" ? 1 : id == "PalmStrike2" ? 2 : 0;
            kickStep = id == "FrontKick" ? 1 : 0;
            if (id == "AirDiveSlash") velocity = 0; // Hang at this height through the anticipation.
            else if (id == "DropKick")
            {
                // Its own arc: airborne through the strike window, then down.
                float air = Mathf.Max(.35f, (current.activeEndFrame + 1f) / current.fps);
                velocity = Gravity * air / 2 - y / air;
            }
            Pose();
            Enter();
        }

        void End()
        {
            current = null;
            Frame = beat = 0;
            drive = strideTime = 0;
            live = false;
        }

        // The next exposure of the current move is due.
        void Next()
        {
            int count = current.frameCount, total = count;
            if (Move == SpriteClips.Death) total += Mathf.CeilToInt(DeathHold * current.fps);
            if (Move != SpriteClips.Block && beat >= total)
            {
                if (Move == "PowerUp") Begin("SwordFlurry", moveDir);
                else
                {
                    if (Move == SpriteClips.Death)
                    {
                        blows = 0;
                        wake = WakeGuard;
                        want = Key.None;
                        jumpTime = guardTime = 0;
                    }
                    End();
                }
                return;
            }
            Frame = Move == SpriteClips.Death ? Mathf.Min(beat, count - 1) : beat % count;
            if (Move == SpriteClips.Block || beat < count) Enter();
        }

        // A new exposure is on screen.
        void Enter()
        {
            bool strike = Array.IndexOf(current.strikes, Frame) >= 0;
            if (strike)
            {
                live = true;
                struck = false;
                strikeAt = Frame;
                Strike();
                if (Lunges.TryGetValue(Move, out float speed)) drive = facing * speed * Size;
                if (Move == "AirDiveSlash" && y > 0) velocity = -DiveSpeed;
            }
            if (beat < current.frameCount - 2)
            {
                if (Move == "Roll" && Fx) Fx.Dust(new Vector2(x, 0), facing, .4f);
                if (Move == "SlideSlash" && live && Fx) Fx.Dust(new Vector2(x, 0), facing, .7f);
            }
            if (!live) return;
            Track();
            TryHit(Frame > strikeAt);
        }

        // Horizontal motion, the vertical arc and body separation over one slice of time.
        void Travel(float dt, int axis)
        {
            float before = x;
            bool air = !Grounded, falling = Falling, pass = false;
            loopTime += dt;
            if (current == null)
            {
                bool low = down && !air;
                if (!low) x += axis * RunSpeed * dt;
                strideTime = axis != 0 && !low && !air ? strideTime + dt : 0;
                if (axis != 0) facing = axis;
                else if (!air) facing = Toward;
                landTime -= dt;
            }
            else
            {
                bool travelling = beat < current.frameCount - 2;
                if (Move == "Roll" && travelling)
                {
                    x += facing * RollDistance * current.fps / (current.frameCount - 2) * dt;
                    pass = true;
                }
                else if (Move == "SlideSlash") pass = live && travelling;
                else if (Move == "DropKick" && air) x += facing * LeapSpeed * dt;
                // Exact friction integral, so the step is the same at any frame rate.
                float friction = Move == "SlideSlash" ? SlideFriction : Friction;
                float slow = Mathf.Exp(-friction * dt);
                x += drive * (1 - slow) / friction;
                drive *= slow;
            }
            if (falling)
            {
                y += velocity * dt - .5f * Gravity * dt * dt;
                velocity -= Gravity * dt;
                if (y <= 0 && velocity < 0) Land();
            }
            Separate(before, dt, pass);
            x = Mathf.Clamp(x, -Limit, Limit);
        }

        // Half the width of the picture, less a margin.
        float Limit
        {
            get
            {
                var cam = effects && effects.view ? effects.view : Camera.main;
                return cam ? Mathf.Clamp(cam.aspect * cam.orthographicSize - 1, 1, 5) : 5;
            }
        }

        void Land()
        {
            y = velocity = 0;
            landTime = current == null ? LandTime : 0; // A move lands in its own exposures.
            if (Fx) Fx.Dust(new Vector2(x, 0), facing, Move == "AirDiveSlash" ? 1 : .5f);
        }

        void Separate(float before, float dt, bool pass)
        {
            float mid = Across, reach = Fighting ? foe.Spacing : Reach, core = Fighting ? foe.Core : Core;
            if (Fighting && foe.Dead) pass = true; // Kage may step over him.
            float offset = x - mid;
            if (pass)
            {
                // Rolls and slides go through. Afterwards he stays on the side he reached.
                side = offset > 0 ? 1 : offset < 0 ? -1 : facing;
                return;
            }
            if (Mathf.Abs(offset) >= reach && offset * side < 0 && Mathf.Abs(before - mid) >= reach)
                side = before > mid ? 1 : -1; // A long step may not tunnel through the post.
            float gap = offset * side;
            if (gap >= reach) return;
            gap = Mathf.Max(gap, Mathf.Min((before - mid) * side, core));
            gap = Mathf.Lerp(reach, gap, Mathf.Exp(-14 * dt));
            x = mid + side * gap;
        }

        void Pose()
        {
            SpriteClip clip;
            float at;
            if (current != null) (clip, at) = (current, Frame + Mathf.Clamp(elapsed * current.fps - beat, 0, .99f));
            else if (!Grounded)
            {
                // Jump strip: 0 crouches, the last two land, the rest run from rising to falling.
                float fall = Mathf.Clamp01(.5f - velocity / (2 * JumpSpeed));
                (clip, at) = (jump, 1 + fall * (jump.frameCount - 4));
            }
            else if (down) (clip, at) = Loop(crouch, loopTime);
            else if (strideTime > 0) (clip, at) = Loop(run, strideTime);
            else if (landTime > 0) (clip, at) = (jump, jump.frameCount - 1 - landTime / LandTime);
            else (clip, at) = Loop(idle, loopTime);
            view.Show(clip, at, new Vector2(x, y), facing);
        }

        static (SpriteClip, float) Loop(SpriteClip clip, float time) => (clip, time * clip.fps % clip.frameCount);

        Vector2 Anchor(float[] uv)
        {
            if (uv == null || uv.Length < 2) return new Vector2(x, y + 1.2f * Size);
            return SpriteFighterView.Anchor(current, uv, new Vector2(x, y), facing);
        }

        void Strike()
        {
            SpriteExposure frame = current.frames[Frame], windup = current.frames[Mathf.Max(0, Frame - 1)];
            var kind = current.attackType switch {
                "thrust" => StrokeKind.Thrust, "low" => StrokeKind.Low, "spin" => StrokeKind.Spin,
                "kick" => StrokeKind.Kick, "palm" => StrokeKind.Palm, "burst" => StrokeKind.Burst,
                _ => StrokeKind.Slash
            };
            var spec = new StrokeSpec {
                kind = kind,
                palette = kind is StrokeKind.Palm or StrokeKind.Burst ? StrokePalette.Shadow :
                    kind == StrokeKind.Kick || Move.StartsWith("LightCut") || Move == "LowSweepSpin" ?
                    StrokePalette.Cyan : StrokePalette.Crimson,
                body = new Vector2(x, y), hilt = Anchor(frame.Blade_Hilt), tip = Anchor(frame.Blade_Tip),
                contact = Anchor(frame.contact), pivot = Anchor(frame.pivot), windup = Anchor(windup.contact),
                facing = facing,
                sweep = Move switch { "FrontKick" => 140, "DropKick" => 170, "SpinKick" => 180, _ => 158 }
            };
            if (Fx) Fx.Strike(in spec);
            bladeOffset = spec.tip - spec.body;
            strikeAngle = Vector2.SignedAngle(Vector2.right, spec.tip - spec.hilt);
            bladeAngle = 0;
        }

        // A thrust stays on the blade tip until the sword recoils. Other strokes ride with the body.
        // A stroke whose move was cancelled stays where it was painted.
        void Track()
        {
            if (!live || !Fx || !Fx.StrokeVisible) return;
            Vector2 body = new(x, y);
            if (current.attackType != "thrust")
            {
                Fx.Follow(Fx.Pinned ? body + bladeOffset : body, bladeAngle);
                return;
            }
            if (Frame <= strikeAt + 2)
            {
                SpriteExposure frame = Now;
                Vector2 tip = Anchor(frame.Blade_Tip);
                bladeOffset = tip - body;
                bladeAngle = Mathf.DeltaAngle(strikeAngle, Vector2.SignedAngle(Vector2.right, tip - Anchor(frame.Blade_Hilt)));
            }
            Fx.Follow(body + bladeOffset, bladeAngle);
        }

        // One hit per strike: the limb or blade sweep while it is live, or the painted stroke.
        void TryHit(bool wholeStroke)
        {
            if (!live || struck || Fighting && foe.Dead) return;
            Collider2D target = Target;
            bool swinging = Frame <= strikeAt + 1;
            if (!swinging && !(Fx && Fx.StrokeVisible)) return;
            Physics2D.SyncTransforms(); // The post and stroke both move by Transform.
            SpriteExposure frame = Now;
            Vector2 end = Anchor(frame.contact), at = default;
            bool hit = false;
            if (swinging && (end.x - x) * facing >= 0)
            {
                // Sweep from the hips for a kick, else from the shoulders.
                float height = Anchor(frame.pivot).y + (current.attackType == "kick" ? 0 : .4f * Size);
                Vector2 start = new(x, height);
                var cast = Physics2D.CircleCast(start, .22f * Size, end - start, (end - start).magnitude,
                    1 << target.gameObject.layer);
                hit = cast.collider == target;
                // A sweep that starts inside him has no point of its own: take the limb or blade's.
                at = cast.distance > 0 ? cast.point : target.ClosestPoint(end);
            }
            if (!hit && !(Fx && Fx.Touches(target, end, wholeStroke, out at))) return;
            struck = true;
            if (Fighting && !foe.Take(Move is "HeavyOverhead" or "ShadowPalmBurst" ? 2 : 1, x))
            {
                drive = -facing * 3 * Size;
                // Steel on steel: a spark where they met, and a shorter stop than a hit's.
                if (Fx) Fx.Guard(at, -facing, false, BlockStop);
                Note("BLOCKED");
                return;
            }
            Hits++;
            combo++;
            comboTime = ComboIdle;
            knockback = facing;
            stagger = Stagger;
            if (Fx) Fx.Hit(at);
            if (hud) hud.ShowHits(Hits, combo);
        }

        void Sway(float dt)
        {
            stagger = Mathf.Max(0, stagger - dt);
            swing = Mathf.Max(0, swing - dt);
            // The post kicks away from the impact, then springs back around its base.
            float recoil = Mathf.Sin((Stagger - stagger) * 30) * stagger * knockback;
            // Its training strike winds up away from Kage, then whips toward him.
            float wind = train > 0 ? -16 * (1 - train / Telegraph) : 28 * swing / SwingTime;
            float lean = -42 * recoil + wind * Toward;
            // Rock on the edge of the stand instead of sinking into the deck.
            float lift = .52f * Size * Mathf.Abs(Mathf.Sin(lean * Mathf.Deg2Rad));
            dummy.transform.SetPositionAndRotation(rest + Vector3.up * lift, Quaternion.Euler(0, 0, lean));
        }

        // The dummy's training strike lands. age is how long ago F was pressed.
        void Incoming(float age)
        {
            swing = SwingTime;
            if (Mathf.Abs(x - rest.x) > 2 * Size || y > 1.5f * Size) return;
            if (Receive(age, 6) != Blow.Parried) return;
            swing = 0;
            stagger = Stagger;
            knockback = Toward;
        }

        // The foe's turn: he acts, then a live swing that reaches Kage is settled once.
        void Duel(float dt)
        {
            bool threat = current != null && current.strikes.Length > 0 && !live && Mathf.Abs(foe.X - x) < ThreatRange;
            bool fallen = foe.Dead;
            foe.Step(dt, x, threat, Helpless, Limit);
            if (fallen && !foe.Dead) Note(foe.title);
            if (!foe.Reaches(new Vector2(x, y))) return;
            var blow = Receive(guardAge + dt, foe.Push);
            if (blow == Blow.Missed) return; // A roll must outlast the whole swing.
            foe.Spend();
            if (blow == Blow.Parried) foe.Reel();
        }

        /// <summary>F2: the dummy steps out for the foe, or back in.</summary>
        void Swap()
        {
            if (!foe) return;
            Load();
            Fighting = !Fighting;
            train = swing = stagger = 0;
            blows = 0;
            dummy.transform.SetPositionAndRotation(rest, Quaternion.identity);
            dummy.gameObject.SetActive(!Fighting);
            if (dummyShadow) dummyShadow.gameObject.SetActive(!Fighting);
            if (effects) effects.Aim(Fighting ? null : dummy.GetComponent<SpriteRenderer>());
            foe.gameObject.SetActive(Fighting);
            if (foe.view.shadow) foe.view.shadow.gameObject.SetActive(Fighting);
            if (Fighting)
            {
                foe.Meet(Size);
                foe.Enter(x, Limit);
            }
            side = -Toward;
            Note(Fighting ? foe.title : "TRAINING DUMMY");
        }

        // A blow reaches Kage. age is how long ago F was pressed, push how hard it shoves him.
        Blow Receive(float age, float push)
        {
            if (Helpless || Move == "Roll") return Blow.Missed;
            int away = -Toward; // Kage's side of whoever strikes.
            Vector2 clash = new(x - away * .7f * Size, y + 1.35f * Size);
            bool ready = Move is SpriteClips.Block or "Parry" || CanGuard;
            if (ready && age <= ParryWindow)
            {
                Begin("Parry", 0);
                blows = 0;
                if (Fx) Fx.Guard(clash, facing, true);
                Note("PARRY");
                return Blow.Parried;
            }
            else if (ready && (guardHeld || Move == SpriteClips.Block))
            {
                if (Move != SpriteClips.Block) Begin(SpriteClips.Block, 0);
                blows = 0;
                drive = away * push * .5f * Size;
                if (Fx) Fx.Guard(clash, facing, false);
                Note("GUARD");
                return Blow.Guarded;
            }
            {
                bool fell = ++blows >= 3;
                want = Key.None;
                jumpTime = 0;
                velocity = Mathf.Min(velocity, 0);
                Begin(fell ? SpriteClips.Death : SpriteClips.HitRecoil, 0);
                drive = away * push * Size;
                if (Fx) Fx.Dust(new Vector2(x, 0), -away, .5f);
                Note(fell ? "DOWN" : "HIT");
                return Blow.Landed;
            }
        }

        void Note(string text)
        {
            if (hud) hud.Note(text);
        }

        // The check scripts start each case from a clean state.
        void Warp(float at)
        {
            Load();
            if (Fx) Fx.Advance(1); // Ends the stroke and any hitstop.
            End();
            want = Key.None;
            x = at;
            y = velocity = jumpTime = coyote = guardTime = landTime = comboTime = train = swing = stagger = wake = 0;
            combo = blows = lightStep = palmStep = kickStep = 0;
            guardAge = 9;
            down = guardHeld = lightHeld = false;
            facing = Toward;
            side = -facing;
            dummy.transform.SetPositionAndRotation(rest, Quaternion.identity);
            Physics2D.SyncTransforms();
            Pose();
        }
    }
}
