using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>What Kage fights in a harness run.</summary>
    public enum Foe { Bag, Ai, Scripted, None }

    /// <summary>
    /// The fight harness: builds a fight from code with no game bootstrap, on a manual clock, with Kage
    /// on the left and the training bag or the Ronin on the right. Drive it with scripted input,
    /// step it a fixed number of frames, and observe it only through the event log and public state.
    /// Dispose it (or let the test tear down) before building the next one.
    /// </summary>
    public sealed class HeadlessFight : IDisposable
    {
        public const float KageX = -0.4f;
        public static readonly Vector2 BagAnchor = new(1.6f, 2.65f);    // the dev arena's training bag

        public readonly GameObject Root;
        public readonly FightContext Ctx;
        public readonly FightLoop Loop;
        public readonly CombatEventLog Log;
        public readonly Fighter Kage;
        public readonly Fighter Ronin;          // null against the bag
        public readonly PunchingBag Bag;        // null against the Ronin and with no foe
        public readonly ScriptedInput KageInput;
        public readonly ScriptedInput RoninInput;   // set for Foe.Scripted (falls back to the AI when its script ends)
        public readonly AIInputSource Ai;
        readonly LazyFrames _frames = new();

        struct FighterSnap
        {
            public string id, moveId;
            public float x, y, hp;
            public FState state;
            public int moveFrame;
        }

        struct FrameSnap
        {
            public int frame, fighterStart, fighterCount;
            public bool hasBag;
            public float bagX, bagY, bagRot;
            public string formatted;
        }

        sealed class LazyFrames : IReadOnlyList<string>
        {
            readonly List<FrameSnap> _snaps = new();
            readonly List<FighterSnap> _fighters = new();
            static readonly StringBuilder _sb = new(160);

            public int Count => _snaps.Count;

            public void Capture(FightContext ctx, PunchingBag bag)
            {
                var fs = ctx.Fighters;
                int start = _fighters.Count;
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
                var snap = new FrameSnap { frame = ctx.Clock.Frame - 1, fighterStart = start, fighterCount = fs.Count };
                if (bag != null)
                {
                    var bp = bag.BagPosition;
                    snap.hasBag = true; snap.bagX = bp.x; snap.bagY = bp.y; snap.bagRot = bag.BagRotation;
                }
                _snaps.Add(snap);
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
                    int end = s.fighterStart + s.fighterCount;
                    for (int i = s.fighterStart; i < end; i++)
                    {
                        var f = _fighters[i];
                        _sb.Append(' ').Append(f.id)
                           .Append(' ').Append(f.x.ToString("0.00000", ci))
                           .Append(' ').Append(f.y.ToString("0.00000", ci))
                           .Append(' ').Append(f.state)
                           .Append(' ').Append(f.moveId != null ? f.moveId + ":" + f.moveFrame : "-")
                           .Append(" hp=").Append(f.hp.ToString("0.###", ci));
                    }
                    if (s.hasBag)
                    {
                        _sb.Append(" bag ").Append(s.bagX.ToString("0.00000", ci))
                           .Append(' ').Append(s.bagY.ToString("0.00000", ci))
                           .Append(' ').Append(s.bagRot.ToString("0.00000", ci));
                    }
                    s.formatted = _sb.ToString();
                    _snaps[index] = s;
                    return s.formatted;
                }
            }

            public IEnumerator<string> GetEnumerator() { for (int i = 0; i < _snaps.Count; i++) yield return this[i]; }
            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        /// <param name="foeDef">Who the foe is (default the Ronin's catalog entry), for example the heavy test dummy.</param>
        /// <param name="kageDef">Kage's character data (default his catalog entry), for example with a helmet equipped.</param>
        /// <param name="bagAnchor">Where the training bag hangs from (default the dev arena's), for example low enough that the bag reaches the floor.</param>
        public HeadlessFight(int seed, Foe foe, float kageX = KageX, float roninX = 0.6f, float kageMeter = 0f, CharacterDef foeDef = null, CharacterDef kageDef = null, Vector2? bagAnchor = null)
        {
            Root = new GameObject("HeadlessFight");
            var b = new FightBuilder(Root.transform, seed, manualClock: true);
            b.AddGround();
            KageInput = new ScriptedInput();
            Kage = b.Spawn(kageDef ?? CharacterCatalog.Get(KageCharacter.Id), 0, KageInput);
            if (foe == Foe.Bag)
            {
                Bag = b.AddBag(Root.transform, bagAnchor ?? BagAnchor);
            }
            else if (foe != Foe.None)
            {
                Ai = new AIInputSource();
                IInputSource input = Ai;
                if (foe == Foe.Scripted) { RoninInput = new ScriptedInput { fallback = Ai }; input = RoninInput; }
                var def = foeDef ?? CharacterCatalog.Get(global::Kage.Ronin.Id);
                Ai.Configure(def);   // a scripted foe's fallback AI takes the character's knobs too
                Ronin = b.Spawn(def, 1, input);
            }
            Ctx = b.Build();
            Loop = b.Loop;
            Log = new CombatEventLog(Ctx.Events);
            Ctx.Begin();

            Kage.ResetForRound(kageX, 1f);
            Kage.BeginFight();
            Kage.meter = kageMeter;
            if (Ronin != null)
            {
                Ronin.ResetForRound(roninX, -1f);
                Ronin.BeginFight();
            }
        }

        /// <summary>Runs <paramref name="frames"/> frames, recording positions and state after each.</summary>
        public HeadlessFight Run(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                Loop.StepHeadless();
                _frames.Capture(Ctx, Bag);
            }
            return this;
        }

        /// <summary>Runs until <paramref name="until"/> is true or <paramref name="maxFrames"/> pass.</summary>
        public HeadlessFight RunUntil(Func<bool> until, int maxFrames = 600)
        {
            for (int i = 0; i < maxFrames && !until(); i++) Run(1);
            return this;
        }

        public IEnumerable<CombatEvent> Events(CombatEventType t)
        {
            foreach (var e in Log.All) if (e.Type == t) yield return e;
        }

        /// <summary>One line per frame: frame, then each body's position (5 decimals) and each fighter's state and move.</summary>
        public IReadOnlyList<string> Frames => _frames;

        public void Dispose()
        {
            Log.Dispose();
            // immediately, so the next fight's Physics2D.Simulate never sees this fight's bodies
            if (Root != null) UnityEngine.Object.DestroyImmediate(Root);
        }
    }
}
