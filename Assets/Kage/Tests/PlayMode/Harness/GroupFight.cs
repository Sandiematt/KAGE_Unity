using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The fight harness for group fights (SAN-83): Kage against several foes on a manual clock. Kage is driven by
    /// <see cref="KageInput"/>, which falls back to <see cref="KageAi"/> when <c>kageAi</c> is set; each foe by its own
    /// scripted input, which falls back to its own AI (or stands still with <c>foesStill</c>). Dispose it before
    /// building the next fight.
    /// </summary>
    public sealed class GroupFight : IDisposable
    {
        public readonly GameObject Root;
        public readonly FightContext Ctx;
        public readonly FightLoop Loop;
        public readonly CombatEventLog Log;
        public readonly Fighter Kage;
        public readonly List<Fighter> Foes = new();
        public readonly ScriptedInput KageInput;
        public readonly AIInputSource KageAi;
        public readonly List<ScriptedInput> FoeInputs = new();
        public readonly List<AIInputSource> FoeAis = new();
        readonly LazyFrames _frames = new();

        struct FighterSnap { public string id, moveId; public float x, y, hp; public FState state; public int moveFrame; }
        struct FrameSnap { public int frame, fighterStart, fighterCount, engagedStart, engagedCount; public string target, formatted; }

        sealed class LazyFrames : IReadOnlyList<string>
        {
            readonly List<FrameSnap> _snaps = new();
            readonly List<FighterSnap> _fighters = new();
            readonly List<string> _engaged = new();
            static readonly StringBuilder _sb = new(200);

            public int Count => _snaps.Count;

            public void Capture(FightContext ctx, Fighter kage)
            {
                var fs = ctx.Fighters;
                int fStart = _fighters.Count;
                for (int i = 0; i < fs.Count; i++)
                {
                    var f = fs[i];
                    var p = f.Pos;
                    _fighters.Add(new FighterSnap
                    {
                        id = f.FighterId, x = p.x, y = p.y, state = f.state,
                        moveId = f.state == FState.Attack && f.move != null ? f.move.id : null,
                        moveFrame = f.moveFrame, hp = f.health,
                    });
                }
                int eStart = _engaged.Count;
                var eng = ctx.Engagement.Engaged;
                for (int i = 0; i < eng.Count; i++) _engaged.Add(eng[i].FighterId);
                _snaps.Add(new FrameSnap
                {
                    frame = ctx.Clock.Frame - 1, fighterStart = fStart, fighterCount = fs.Count,
                    engagedStart = eStart, engagedCount = eng.Count,
                    target = kage.opponent != null ? kage.opponent.FighterId : "-",
                });
            }

            public string this[int index]
            {
                get
                {
                    var s = _snaps[index];
                    if (s.formatted != null) return s.formatted;
                    var ci = CultureInfo.InvariantCulture;
                    _sb.Clear();
                    _sb.Append(s.frame.ToString(ci));
                    int fEnd = s.fighterStart + s.fighterCount;
                    for (int i = s.fighterStart; i < fEnd; i++)
                    {
                        var f = _fighters[i];
                        _sb.Append(' ').Append(f.id)
                           .Append(' ').Append(f.x.ToString("0.00000", ci))
                           .Append(' ').Append(f.y.ToString("0.00000", ci))
                           .Append(' ').Append(f.state)
                           .Append(' ').Append(f.moveId != null ? f.moveId + ":" + f.moveFrame : "-")
                           .Append(" hp=").Append(f.hp.ToString("0.###", ci));
                    }
                    _sb.Append(" engaged=");
                    int eEnd = s.engagedStart + s.engagedCount;
                    for (int i = s.engagedStart; i < eEnd; i++) _sb.Append(_engaged[i]).Append(',');
                    _sb.Append(" target=").Append(s.target);
                    s.formatted = _sb.ToString();
                    _snaps[index] = s;
                    return s.formatted;
                }
            }

            public IEnumerator<string> GetEnumerator() { for (int i = 0; i < _snaps.Count; i++) yield return this[i]; }
            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        public GroupFight(int seed, float kageX, float[] foeXs, string foeId = "order_footman", bool kageAi = false,
                          bool foesStill = false, CharacterDef kageDef = null, float aiLevel = 0.6f, bool ownPhysics = false)
        {
            Root = new GameObject("GroupFight");
            var b = new FightBuilder(Root.transform, seed, manualClock: true, ownPhysics: ownPhysics);
            b.AddGround();
            KageInput = new ScriptedInput();
            if (kageAi)
            {
                KageAi = new AIInputSource { level = aiLevel };
                KageInput.fallback = KageAi;
            }
            Kage = b.Spawn(kageDef ?? CharacterCatalog.Get(KageCharacter.Id), 0, KageInput);
            var def = CharacterCatalog.Get(foeId);
            foreach (var _ in foeXs)
            {
                var ai = new AIInputSource { level = aiLevel };
                ai.Configure(def);
                var input = new ScriptedInput { fallback = foesStill ? null : ai };
                FoeAis.Add(ai);
                FoeInputs.Add(input);
                Foes.Add(b.Spawn(def, 1, input));
            }
            Ctx = b.Build();
            Loop = b.Loop;
            Log = new CombatEventLog(Ctx.Events);
            Ctx.Begin();

            Kage.ResetForRound(kageX, 1f);
            Kage.BeginFight();
            for (int i = 0; i < Foes.Count; i++)
            {
                Foes[i].ResetForRound(foeXs[i], foeXs[i] > kageX ? -1f : 1f);
                Foes[i].BeginFight();
            }
        }

        /// <summary>Runs <paramref name="frames"/> loop frames (a frame frozen by hitstop or slow motion counts), calling <paramref name="after"/> after each.</summary>
        public GroupFight Run(int frames, Action after = null)
        {
            for (int i = 0; i < frames; i++)
            {
                Loop.StepHeadless();
                _frames.Capture(Ctx, Kage);
                after?.Invoke();
            }
            return this;
        }

        /// <summary>Runs until one frame has actually run (frames frozen by hitstop or slow motion are passed over).</summary>
        public GroupFight Next()
        {
            for (int i = 0; i < 600; i++)
            {
                bool ran = Loop.StepHeadless();
                _frames.Capture(Ctx, Kage);
                if (ran) break;
            }
            return this;
        }

        public IEnumerable<CombatEvent> Events(CombatEventType t)
        {
            foreach (var e in Log.All) if (e.Type == t) yield return e;
        }

        /// <summary>The foes in an attack move (<see cref="Fighter.InAttackMove"/>) right now.</summary>
        public int Attacking()
        {
            int n = 0;
            foreach (var f in Foes) if (f.InAttackMove) n++;
            return n;
        }

        /// <summary>One line per frame: frame, then per fighter id x y state move:moveFrame hp, then the engaged foes and Kage's target.</summary>
        public IReadOnlyList<string> Frames => _frames;

        public void Dispose()
        {
            Log.Dispose();
            if (Root != null) UnityEngine.Object.DestroyImmediate(Root);
            var own = Ctx.OwnScene;
            if (own.IsValid() && own.isLoaded) UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(own);
        }
    }
}
