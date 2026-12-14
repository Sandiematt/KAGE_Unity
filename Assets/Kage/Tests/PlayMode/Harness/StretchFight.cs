using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using Kage.Rules;

namespace Kage.Tests
{
    /// <summary>
    /// A scripted Kage for a stretch (SAN-89): he walks right along the road while nobody stands in his way, stands still behind a
    /// closed gate while the next wave is on its way, and fights with the AI (<see cref="AIInputSource"/>) while a foe stands.
    /// </summary>
    public sealed class RoadWalker : IInputSource
    {
        public StretchSession Session;
        public readonly AIInputSource Ai;
        public RoadWalker(float aiLevel) { Ai = new AIInputSource { level = aiLevel }; }

        public void Sample() { Ai.Sample(); }

        public FrameInput Poll(Fighter self)
        {
            var s = Session;
            if (s == null || s.State == StretchState.Walking) return new FrameInput { dx = 1 };
            if (s.FoesLeft == 0) return default;
            return Ai.Poll(self);
        }
    }

    /// <summary>
    /// The fight harness for stretches (SAN-89): a road (floor only), Kage driven by a <see cref="RoadWalker"/> and a
    /// <see cref="StretchSession"/> that spawns the waves, on a manual clock. Dispose it before building the next fight.
    /// </summary>
    public sealed class StretchFight : IDisposable
    {
        public readonly GameObject Root;
        public readonly FightContext Ctx;
        public readonly FightLoop Loop;
        public readonly CombatEventLog Log;
        public readonly Fighter Kage;
        public readonly StretchSession Session;
        public readonly StretchRoad Road;
        public readonly RoadWalker Walker;
        /// <summary>The tutorial prompts of the road (SAN-96), when built with <c>tutorial: true</c>; else null.</summary>
        public readonly StretchTutorial Tutorial;
        readonly LazyFrames _frames = new();

        struct FighterSnap { public string id; public float x, y, hp; public FState state; }
        struct FrameSnap { public int frame, fighterStart, fighterCount; public StretchState state; public string formatted; }

        sealed class LazyFrames : IReadOnlyList<string>
        {
            readonly List<FrameSnap> _snaps = new();
            readonly List<FighterSnap> _fighters = new();
            static readonly StringBuilder _sb = new(200);

            public int Count => _snaps.Count;

            public void Capture(FightContext ctx, StretchSession session)
            {
                var fs = ctx.Fighters;
                int start = _fighters.Count;
                for (int i = 0; i < fs.Count; i++)
                {
                    var f = fs[i];
                    var p = f.Pos;
                    _fighters.Add(new FighterSnap { id = f.FighterId, x = p.x, y = p.y, state = f.state, hp = f.health });
                }
                _snaps.Add(new FrameSnap { frame = ctx.Clock.Frame - 1, state = session.State, fighterStart = start, fighterCount = fs.Count });
            }

            public string this[int index]
            {
                get
                {
                    var s = _snaps[index];
                    if (s.formatted != null) return s.formatted;
                    var ci = CultureInfo.InvariantCulture;
                    _sb.Clear();
                    _sb.Append(s.frame.ToString(ci)).Append(' ').Append(s.state);
                    int end = s.fighterStart + s.fighterCount;
                    for (int i = s.fighterStart; i < end; i++)
                    {
                        var f = _fighters[i];
                        _sb.Append(' ').Append(f.id)
                           .Append(' ').Append(f.x.ToString("0.00000", ci))
                           .Append(' ').Append(f.y.ToString("0.00000", ci))
                           .Append(' ').Append(f.state)
                           .Append(" hp=").Append(f.hp.ToString("0.###", ci));
                    }
                    s.formatted = _sb.ToString();
                    _snaps[index] = s;
                    return s.formatted;
                }
            }

            public IEnumerator<string> GetEnumerator() { for (int i = 0; i < _snaps.Count; i++) yield return this[i]; }
            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        /// <summary>Kage hits hard and lasts (as in the group-fight tests), so a long run reaches its end without him going down first.</summary>
        public static CharacterDef StrongKage()
        {
            var d = CharacterCatalog.Get(KageCharacter.Id);
            d.damageMul = 4f;
            d.healthMul = 20f;
            return d;
        }

        /// <param name="rig">With a camera rig the road is drawn too (review sheets); without, it is the floor only.</param>
        /// <param name="kageInput">Drives Kage instead of the <see cref="RoadWalker"/> (SAN-96: the Prologue's scripted Kage); the walker is still built.</param>
        /// <param name="tutorial">Builds the road's tutorial prompts (<see cref="StretchTutorial"/>) too.</param>
        public StretchFight(int seed, StretchData data, CharacterDef kageDef = null, float aiLevel = 0.9f, float foeLevel = 0.6f, CameraRig rig = null,
            Func<StretchFight, IInputSource> kageInput = null, bool tutorial = false)
        {
            Root = new GameObject("StretchFight");
            var b = new FightBuilder(Root.transform, seed, manualClock: true);
            Walker = new RoadWalker(aiLevel);
            Kage = b.Spawn(kageDef ?? StrongKage(), 0, Walker);
            Ctx = b.Build();
            Road = rig != null ? StretchRoad.Build(Root.transform, data, Ctx.Bounds, rig) : StretchRoad.BuildPhysics(Root.transform, data, Ctx.Bounds);
            Loop = b.Loop;
            Log = new CombatEventLog(Ctx.Events);
            Session = new StretchSession(Ctx, b, data, Kage, foeInput: _ => new AIInputSource { level = foeLevel });
            Walker.Session = Session;
            if (tutorial) Tutorial = new StretchTutorial(Ctx, Session, Kage);
            if (kageInput != null) Kage.input = kageInput(this);
            Road.Bind(Session);
            Ctx.Begin();
            Session.Begin();
        }

        /// <summary>Runs <paramref name="frames"/> loop frames, calling <paramref name="after"/> after each.</summary>
        public StretchFight Run(int frames, Action after = null)
        {
            for (int i = 0; i < frames; i++)
            {
                Loop.StepHeadless();
                _frames.Capture(Ctx, Session);
                after?.Invoke();
            }
            return this;
        }

        /// <summary>Runs until <paramref name="until"/> is true or <paramref name="maxFrames"/> pass; returns whether it became true.</summary>
        public bool RunUntil(Func<bool> until, int maxFrames, Action after = null)
        {
            for (int i = 0; i < maxFrames; i++)
            {
                if (until()) return true;
                Run(1, after);
            }
            return until();
        }

        public IEnumerable<CombatEvent> Events(CombatEventType t)
        {
            foreach (var e in Log.All) if (e.Type == t) yield return e;
        }

        /// <summary>The foes in an attack move (<see cref="Fighter.InAttackMove"/>) right now.</summary>
        public int Attacking()
        {
            int n = 0;
            foreach (var f in Session.Foes) if (f.InAttackMove) n++;
            return n;
        }

        /// <summary>One line per frame: frame, the session's state, then each fighter's id, x, y, state and health.</summary>
        public IReadOnlyList<string> Frames => _frames;

        public void Dispose()
        {
            Tutorial?.Dispose();
            Session.Dispose();
            Road.Dispose();
            Log.Dispose();
            if (Root != null) UnityEngine.Object.DestroyImmediate(Root);
        }
    }
}
