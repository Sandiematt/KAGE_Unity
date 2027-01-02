using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Keeps count of Akari's ten rings in the fight, one for each of her, in the fight's late tick: which are out, on which frame each means to strike, the cage and the contest, and the ten of
    /// the judgment. It calls them back when she falls, when a phase opens, when his rage art has the court, and when the move they hang on is broken off. It remembers what she has done, for the
    /// rules that keep her fair (AkariFight.Fair.cs), and tells the effects of every contact of her hands and feet.
    /// </summary>
    public sealed partial class AkariDirector : ILateTick
    {
        static readonly Dictionary<Fighter, AkariDirector> All = new();

        public readonly Fighter Akari;
        readonly FightContext _ctx;

        /// <summary>Her own time, in frames: it stands still when her world does (a hit-stop, a perfect dodge). Every beat is counted in it.</summary>
        public int Now { get; private set; }
        /// <summary>The floor she last stood on.</summary>
        public float GroundY;

        /// <summary>The rings that are out.</summary>
        public readonly List<Projectile> Out = new();
        /// <summary>The mark of the falling star.</summary>
        public Hazard Star;
        /// <summary>Where the vault begins and ends.</summary>
        internal float VaultFrom, VaultTo;
        /// <summary>Which side of him the reversal takes her to: -1 or 1. Kept from its first step, because he turns as she goes by.</summary>
        internal float RoundSide;
        /// <summary>The Ivory ground: its middle, half its width, and the frame it is over.</summary>
        public float SafeX, SafeHalf;
        public int SafeUntil = -1;

        /// <summary>The ring of the ten a cue is being asked for, 0 to 9 (<see cref="AkariRings.BeatOf"/>).</summary>
        internal int BeatNow;
        /// <summary>How many of the ten he has turned aside, and whether that was all of them.</summary>
        public int BeatsParried;
        public bool Shattered;
        /// <summary>Her guard is broken by the ten and she is still on her knee: she is drawn so, and not reeling on her feet.</summary>
        public bool OnHerKnee;

        /// <summary>Counts her cleanups (a phase opened, she fell): an effect bound to her ends when it changes.</summary>
        public int Epoch { get; private set; }

        AkariDirector(Fighter akari)
        {
            Akari = akari;
            _ctx = akari.ctx;
            GroundY = akari.Pos.y;
            _ctx.Events.Published += OnEvent;
        }

        /// <summary>The director of <paramref name="f"/>'s fight if there is one; never makes one (drawing code asks this).</summary>
        public static AkariDirector Peek(Fighter f) => f != null && f.ctx != null && All.TryGetValue(f, out var d) && d._ctx == f.ctx ? d : null;

        /// <summary>The director of <paramref name="f"/>'s fight, made on first use; null without a fight.</summary>
        public static AkariDirector Of(Fighter f)
        {
            if (f == null || f.ctx == null) return null;
            if (Peek(f) is { } d) return d;
            foreach (var gone in new List<Fighter>(All.Keys)) if (gone == null) All.Remove(gone);
            All[f] = d = new AkariDirector(f);
            f.ctx.LateTicks.Add(d);
            return d;
        }

        public void LateTick()
        {
            var f = Akari;
            if (f == null) return;
            using var voice = Vfx.As(f);
            if (f.Grounded && !AkariFight.InRequiem(f)) GroundY = f.Pos.y;
            OnHerKnee &= f.GuardBroken;
            bool fell = f.state == FState.KO || f.health <= 0f;
            if (fell && !_fell) Cleanup();
            _fell = fell;
            if (fell) return;

            Out.RemoveAll(p => p == null || !p.Alive);
            WatchHer(f);
            var foe = f.opponent;
            // a rage art of his has the court from its first frame: nothing of hers hangs over it
            bool art = foe != null && foe.Art != null;
            if (art && !_art) CallBack();
            _art = art;
            CallBackWhatHung(f);
            TickCage(f);
            FrameRequiem(AkariFight.OnHerStage(f) && !art);
            if (_ctx.Clock.Advances(f)) Now++;
        }

        bool _fell, _art;

        // ---------------------------------------------------------------------------------------------- what she has done
        MoveDef _move;
        int _moveFrame, _freeSince, _floored = -999;
        /// <summary>She has had her breath: her next move begins a new chain.</summary>
        bool _rested;
        readonly Dictionary<string, string> _after = new();

        /// <summary>The abilities she has played in a row, the last of them, and the last of those he should not see twice running.</summary>
        internal int InARow { get; private set; }
        internal string LastAbility { get; private set; }
        internal string LastSignature { get; private set; }
        internal int SinceSignature { get; private set; }
        /// <summary>Frames she has stood free since her last move; 0 while she is in one.</summary>
        internal int FreeFor => _move != null ? 0 : Now - _freeSince;
        /// <summary>
        /// Frames since the last thing of hers was over: her move, a ring of hers on its beat, something red, and his lying there after it. The cage's own blows go on without her and don't count.
        /// </summary>
        internal int QuietFor => _move != null ? 0 : Now - Mathf.Max(_freeSince, _floored, Mathf.Max(_lastBeat, RedOver) + AkariFight.Settles);
        /// <summary>What she went into from this one the last time she did.</summary>
        internal string FollowedBy(string id) => _after.TryGetValue(id, out string next) ? next : null;

        /// <summary>He is off his feet, or on his way up from the floor.</summary>
        static bool Floored(Fighter foe) => foe != null && (foe.IsDown || foe.state == FState.Launched || foe.IsAttacking && foe.moves != null && (foe.move == foe.moves.getUp || foe.move == foe.moves.getUpFront));

        void WatchHer(Fighter f)
        {
            if (Floored(f.opponent)) _floored = Now;
            if (!f.IsAttacking)
            {
                if (_move != null) (_move, _freeSince) = (null, Now);
                _rested = QuietFor + 1 > AkariFight.Breath[AkariFight.PhaseOf(f)];         // as the next frame will find it
                return;
            }
            if (f.move != _move || f.moveFrame < _moveFrame) Began(f, f.move);
            _moveFrame = f.moveFrame;
        }

        void Began(Fighter f, MoveDef move)
        {
            AkariFight.HoldHisBlade(f, move);
            if (AkariFight.RedIn(move) is { } red) RedUntil(Now + f.TicksUntil(red.to));
            string id = AkariFight.AbilityOf(move);
            if (id != null)
            {
                bool strung = _move != null || !_rested;
                _rested = false;
                InARow = (strung ? InARow : 0) + AkariFight.Links(id);
                if (strung && LastAbility != null) _after[LastAbility] = id;
                LastAbility = id;
                if (AkariFight.IsSignature(id)) (LastSignature, SinceSignature) = (id, 0);
                else SinceSignature++;
            }
            _move = move;
        }

        // ---------------------------------------------------------------------------------------------- the book of beats
        readonly List<int> _book = new();
        int _lastBeat = -999;

        /// <summary>The frame the last red thing of hers is over on.</summary>
        internal int RedOver { get; private set; } = -999;
        internal void RedUntil(int frame) => RedOver = Mathf.Max(RedOver, frame);

        /// <summary>Something of hers will strike on this frame.</summary>
        internal void Book(int frame, bool caged = false)
        {
            if (!caged) _lastBeat = Mathf.Max(_lastBeat, frame);
            _book.RemoveAll(b => b < Now - 2 * AkariFight.BetweenParries);
            _book.Add(frame);
        }

        /// <summary>No ring of hers strikes in the ten frames before this one, nor in so many after it.</summary>
        internal bool NoBeatNear(int frame, int after = AkariFight.BetweenParries)
        {
            foreach (int beat in _book) if (beat > frame - AkariFight.BetweenParries && beat < frame + after) return false;
            return true;
        }

        /// <summary>The first frame from <paramref name="wanted"/> on that is ten or more from every other ring and from every blow of the move she is in, and not in his fall from one.</summary>
        internal int Free(int wanted)
        {
            for (int frame = wanted; frame < wanted + 120; frame++) if (NoBeatNear(frame) && NoBlowNear(frame)) return frame;
            return wanted;
        }

        bool NoBlowNear(int frame)
        {
            var f = Akari;
            if (!f.IsAttacking) return true;
            float rate = Mathf.Max(0.1f, f.PlaybackRate);
            foreach (var w in f.move.hits)
            {
                int blow = Now + Mathf.CeilToInt((w.from - f.MoveTime) / rate);
                if (blow > frame - AkariFight.ClearAfter(w) && blow < frame + AkariFight.BetweenParries) return false;
            }
            return true;
        }

        // ---------------------------------------------------------------------------------------------- how many are away
        /// <summary>
        /// How many of those that float about her are away in an attack now: in the air, in the cage, or held in the move she plays. Her aura leaves them out (<see cref="AkariRings.Away"/>).
        /// </summary>
        public int RingsAway
        {
            get
            {
                var f = Akari;
                int phase = AkariFight.PhaseOf(f), away = Prisoner != null ? 4 : 0;
                if (f.IsAttacking && f.move == AkariFight.TenfoldJudgment)
                {
                    away = 0;
                    for (int n = 0; n < AkariFight.Beats.Length; n++) if (f.moveFrame >= AkariFight.BeatFrame(n) - AkariFight.BeatShown) away++;
                }
                else
                {
                    foreach (var p in Out) if (p != null && p.Alive && p.Tag is AkariFight.Flight s && !s.caged) away += s.rings;
                    if (f.IsAttacking) away += AkariFight.HeldIn(f.move, f.moveFrame);
                }
                return Mathf.Min(away, AkariRings.Floating[Mathf.Clamp(phase, 0, 2)]);
            }
        }

        // ---------------------------------------------------------------------------------------------- the contest
        int _lockParried;

        internal void BeginLock() => _lockParried = 0;

        /// <summary>One of the five was turned aside. Four of them, and the lock breaks: the rings burst back and she reels.</summary>
        internal void LockParried()
        {
            if (++_lockParried != AkariFight.LockBrokenBy) return;
            CallBack(p => p.Tag is AkariFight.Flight { course: AkariFight.Course.Pours });
            Break(AkariRings.LockBreak, Akari.Pos + new Vector2(Akari.facing * 1.0f, 1.2f), new Vector2(1.6f, 1.6f), AkariFight.LockReel);
        }

        /// <summary>What he has broken bursts, and she reels. A guard that broke with it holds her longer.</summary>
        void Break(string cue, Vector2 at, Vector2 size, int reel)
        {
            EffectCues.Play(cue, at, new CueArgs { owner = Akari, scale = 1f, dir = new Vector2(-Akari.facing, 0f), size = size, seconds = reel / 60f });
            GameFeel.Hitstop(12);
            GameFeel.Shake(0.45f);
            if (!Akari.GuardBroken && !AkariFight.InRequiem(Akari)) Akari.Stagger(reel);
        }

        // ---------------------------------------------------------------------------------------------- the cage
        /// <summary>Who stands in Hannya's Prison (null when nobody does).</summary>
        public Fighter Prisoner { get; private set; }
        /// <summary>The middle of it, the frame it shut on, and how many of its blows he has turned aside.</summary>
        public float CageX { get; private set; }
        public int CageSince { get; private set; }
        public int PulsesParried { get; private set; }
        int _pulses;

        internal void Shut(Fighter foe, float x)
        {
            (Prisoner, CageX, CageSince, PulsesParried, _pulses) = (foe, x, Now, 0, 0);
            foe.Cage(Akari, x - AkariFight.CageWidth * 0.5f, x + AkariFight.CageWidth * 0.5f);
            EffectCues.Play(AkariRings.PrisonCage, new Vector2(x, GroundY), new CueArgs
            {
                owner = Akari, scale = 1f, dir = new Vector2(Akari.facing, 0f), size = new Vector2(AkariFight.CageWidth, 2.4f), seconds = AkariFight.CageFrames / 60f,
            });
            GameFeel.Shake(0.25f);
        }

        void TickCage(Fighter f)
        {
            if (Prisoner == null) return;
            int age = Now - CageSince;
            if (Prisoner.state is FState.KO or FState.Ultimate || Prisoner.CagedBy != f) { OpenCage(null); return; }
            if (age >= AkariFight.CageFrames) { OpenCage(AkariRings.PrisonEnd); return; }
            // a ring lights its lock in good time for its beat. While she reels or lies there it keeps still: that opening is his
            int beat = AkariFight.FirstPulse + AkariFight.PulseEvery * _pulses;
            if (age < beat - AkariFight.LockCloses || beat > AkariFight.CageFrames) return;
            if (f.state is not (FState.Hitstun or FState.Launched or FState.Down or FState.Thrown) && !Prisoner.IsDown) AkariFight.Pulse(f, CageX, _pulses, CageSince + beat);
            _pulses++;
        }

        /// <summary>A blow of the cage was turned aside. Two of them, and it shatters: he is free, and she reels.</summary>
        internal void PulseParried()
        {
            if (Prisoner == null || ++PulsesParried < AkariFight.CageBrokenBy) return;
            OpenCage(null);
            Break(AkariRings.PrisonBreak, new Vector2(CageX, GroundY), new Vector2(AkariFight.CageWidth, 2.4f), AkariFight.CageReel);
        }

        /// <summary>Lets him go. <paramref name="cue"/>: how it is seen to end; null when something else shows it.</summary>
        void OpenCage(string cue)
        {
            if (Prisoner == null) return;
            if (Prisoner.CagedBy == Akari) Prisoner.Uncage();
            Prisoner = null;
            CallBack(p => p.Tag is AkariFight.Flight { caged: true });
            if (cue != null) EffectCues.Play(cue, new Vector2(CageX, GroundY), new CueArgs { owner = Akari, scale = 1f, dir = new Vector2(Akari.facing, 0f), size = new Vector2(AkariFight.CageWidth, 2.4f), seconds = 0.5f });
        }

        // ---------------------------------------------------------------------------------------------- the judgment
        /// <summary>It begins on an empty court.</summary>
        internal void BeginRequiem()
        {
            CallBack();
            (BeatsParried, Shattered) = (0, false);
        }

        internal void EndRequiem()
        {
            CallBack(p => p.Tag is AkariFight.Flight { course: AkariFight.Course.Beat });
            SafeUntil = -1;
        }

        /// <summary>How the Requiem is seen: from under the deck to over the arch, with both of them in the picture.</summary>
        const float RequiemEye = 2.77f, RequiemSize = 3.08f;

        /// <summary>
        /// The Requiem has the camera from the frame she springs until she has landed. The duel's framing would cut her head off where she hangs. Whatever ends the Requiem gives the camera back.
        /// </summary>
        void FrameRequiem(bool on)
        {
            var camera = _ctx.Camera;
            if (camera == null) return;
            // taken in her name, so that it is given back when her fight is torn down in the middle of it
            if (!on) { camera.Give(Akari); return; }
            var foe = Akari.opponent;
            float x = foe == null ? Akari.Pos.x : (Akari.Pos.x + foe.Pos.x) * 0.5f, half = RequiemSize * CameraRig.PullBack * (camera.cam != null ? camera.cam.aspect : 16f / 9f);
            camera.Take(Akari, new Vector2(camera.ClampX(x, half), GroundY + RequiemEye), RequiemSize, 1f);
        }

        // ---------------------------------------------------------------------------------------------- contacts
        /// <summary>A blow of her hands or feet that landed, was guarded or was parried, and a blow of his that she turned aside. A ring tells of its own (AkariFight.Rings.cs).</summary>
        void OnEvent(CombatEvent e)
        {
            if (Akari == null) return;
            using var voice = Vfx.As(Akari);
            // on the frame she falls: the knock-out's slow motion skips the late ticks that follow, and a ring still on its way could strike the Kage who has won
            if (e.Type == CombatEventType.KnockedOut && e.Target == Akari) { _fell = true; Cleanup(); return; }
            bool hers = e.Source == Akari && e.Window >= 0, turned = e.Target == Akari && e.Type == CombatEventType.Parried;
            if (!hers && !turned) return;
            RingCue? cue = e.Type switch { CombatEventType.Hit => RingCue.Hit, CombatEventType.Blocked => RingCue.Guard, CombatEventType.Parried => RingCue.Parry, _ => null };
            if (cue == null) return;
            var window = hers && Akari.move != null && Akari.move.id == e.MoveId && e.Window < Akari.move.hits.Count ? Akari.move.hits[e.Window] : null;
            Vector2 way = e.Knockback.sqrMagnitude > 0.01f ? e.Knockback.normalized : new Vector2(hers ? Akari.facing : -Akari.facing, 0.2f);
            EffectCues.Play(AkariRings.Cue(cue.Value, e.Level == HitLevel.Unblockable && hers ? RingTone.Crimson : RingTone.Gold), e.Contact,
                new CueArgs { owner = Akari, scale = window is { heavy: true } ? 1.3f : 1f, dir = way, window = window, seconds = 0.3f });
        }

        // ---------------------------------------------------------------------------------------------- the calling back
        /// <summary>What hangs on a move goes with it: the contest's rings, those that still circle her, and the judgment's.</summary>
        void CallBackWhatHung(Fighter f)
        {
            for (int i = Out.Count - 1; i >= 0; i--)
            {
                if (Out[i] == null || Out[i].Tag is not AkariFight.Flight s) continue;
                bool hangs = s.course switch
                {
                    AkariFight.Course.Pours => !(f.IsAttacking && f.move == AkariFight.RingLock),
                    AkariFight.Course.Circles => !(f.IsAttacking && f.move == AkariFight.OrbitCyclone),
                    AkariFight.Course.Beat => !AkariFight.InRequiem(f),
                    _ => false,
                };
                if (hangs) CallBack(Out[i], s);
            }
            if (SafeUntil < Now || f.IsAttacking && (f.move == AkariFight.HeartOfTen || f.move == AkariFight.TenfoldJudgment)) return;
            // broken off before it came to that: the ground goes with it
            SafeUntil = -1;
            EffectCues.Play(AkariRings.Cue(RingCue.End, RingTone.Ivory), new Vector2(SafeX, GroundY), new CueArgs { owner = f, scale = 1f, size = new Vector2(2f * SafeHalf, 0.2f), seconds = 0.3f });
        }

        void CallBack(Projectile p, AkariFight.Flight s)
        {
            EffectCues.Play(AkariRings.Cue(RingCue.End, s.tone), p.Position, new CueArgs { owner = Akari, scale = 1f, dir = new Vector2(p.Dir, 0f), seconds = 0.25f });
            _book.Remove(s.beat);
            _lastBeat = Mathf.Min(_lastBeat, Now);
            p.Kill();
            Out.Remove(p);
        }

        void CallBack(System.Predicate<Projectile> which)
        {
            for (int i = Out.Count - 1; i >= 0; i--)
                if (Out[i] != null && Out[i].Alive && Out[i].Tag is AkariFight.Flight s && which(Out[i])) CallBack(Out[i], s);
        }

        /// <summary>Everything of hers that is out, on the floor or round him.</summary>
        void CallBack()
        {
            OpenCage(null);
            CallBack(_ => true);
            Out.Clear();
            foreach (var p in new List<Projectile>(_ctx.Projectiles)) if (p != null && p.Owner == Akari) p.Kill();
            foreach (var h in new List<Hazard>(_ctx.Hazards)) if (h != null && h.Owner == Akari) h.Kill();
            _book.Clear();
            _lastBeat = Mathf.Min(_lastBeat, Now);
            (Star, SafeUntil, RedOver) = (null, -1, Mathf.Min(RedOver, Now));
        }

        /// <summary>She fell, or a phase opened: her rings are called back, and she begins a new count.</summary>
        public void Cleanup()
        {
            FrameRequiem(false);
            CallBack();
            (InARow, LastAbility, LastSignature, Shattered, OnHerKnee, BeatsParried) = (0, null, null, false, false, 0);
            _after.Clear();
            Epoch++;
        }
    }
}
