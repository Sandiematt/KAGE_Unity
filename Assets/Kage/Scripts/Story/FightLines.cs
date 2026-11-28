using System;
using System.Collections.Generic;
using Kage.Rules;

namespace Kage
{
    /// <summary>
    /// The boss fight session's fight lines (SAN-140, GLOSSARY: fight line): it watches the fight's event stream for one foe and, when one of
    /// the foe's lines in the story script is triggered, publishes <see cref="CombatEventType.FightLineSaid"/> on the same stream. The triggers:
    /// <list type="bullet">
    /// <item><b>start</b>: the fight begins (<see cref="CombatEventType.FightStarted"/>, or <see cref="Begin"/> for a host whose stream started
    /// before play did: the stage world, after the title card and the before-scene).</item>
    /// <item><b>ability</b>: the foe starts the named ability's move, in whichever version its phase plays (<see cref="MoveDef.variantFor"/>).</item>
    /// <item><b>move</b>: the foe starts the named move (an ability's follow-up, a counter stance's answer...).</item>
    /// <item><b>phase</b>: the foe enters the phase (<see cref="CombatEventType.BossPhaseChanged"/>).</item>
    /// </list>
    /// A line is not said again until its <see cref="FightLine.minGap"/> seconds of fight clock have passed. Nothing triggers before the
    /// fight has begun. Saying a line only publishes the event: it never touches the clock, hitstop, the world's time scale or a fighter, so
    /// the fight goes on as if nobody spoke. A later foe only adds lines to the script: this class is the same for every foe.
    /// </summary>
    public sealed class FightLines : IDisposable
    {
        /// <summary>Fight clock frames a second (the fixed step).</summary>
        const double FramesPerSecond = 60.0;

        readonly FightContext _ctx;
        readonly Fighter _foe;
        readonly string _speaker;
        readonly List<(FightLine line, int number)> _lines = new();
        readonly Dictionary<FightLine, int> _saidAt = new();
        bool _begun, _publishing;

        /// <summary>True once the fight has begun for the lines (its start line, if any, has been said).</summary>
        public bool Begun => _begun;

        /// <param name="foe">The speaking fighter: the speaker id is its character id.</param>
        public FightLines(FightContext ctx, Fighter foe, StoryScript script)
        {
            _ctx = ctx;
            _foe = foe;
            _speaker = foe != null ? foe.CharacterId : null;
            if (script != null && _speaker != null)
                for (int i = 0; i < script.fightLines.Length; i++)
                {
                    var fl = script.fightLines[i];
                    if (fl != null && fl.speaker == _speaker && !string.IsNullOrWhiteSpace(fl.text)) _lines.Add((fl, i + 1));
                }
            if (_ctx != null) _ctx.Events.Published += OnEvent;
        }

        /// <summary>How many lines the foe has in the script.</summary>
        public int Count => _lines.Count;

        /// <summary>Play begins: the start line is said (once).</summary>
        public void Begin()
        {
            if (_begun) return;
            _begun = true;
            foreach (var (fl, n) in _lines) if (fl.trigger == FightLineTrigger.Start) Say(fl, n);
        }

        public void Dispose()
        {
            if (_ctx != null) _ctx.Events.Published -= OnEvent;
        }

        void OnEvent(CombatEvent e)
        {
            if (_publishing) return;
            switch (e.Type)
            {
                case CombatEventType.FightStarted:
                    Begin();
                    break;
                case CombatEventType.MoveStarted:
                    if (!_begun || e.Source == null || !ReferenceEquals(e.Source, _foe)) break;
                    foreach (var (fl, n) in _lines)
                    {
                        if (fl.trigger == FightLineTrigger.Move && fl.move == e.MoveId) Say(fl, n);
                        else if (fl.trigger == FightLineTrigger.Ability && IsAbilityMove(fl.ability, e.MoveId)) Say(fl, n);
                    }
                    break;
                case CombatEventType.BossPhaseChanged:
                    if (!_begun || _foe == null || (e.Target != null ? !ReferenceEquals(e.Target, _foe) : e.TargetId != _foe.FighterId)) break;
                    foreach (var (fl, n) in _lines) if (fl.trigger == FightLineTrigger.Phase && fl.phase == e.Index) Say(fl, n);
                    break;
            }
        }

        /// <summary>The move <paramref name="moveId"/> is the ability's, or the version of it the foe's phase plays.</summary>
        bool IsAbilityMove(string abilityId, string moveId)
        {
            var m = _foe.AbilityMove(abilityId);
            if (m == null || moveId == null) return false;
            if (m.id == moveId) return true;
            var v = m.variantFor?.Invoke(_foe);
            return v != null && v.id == moveId;
        }

        void Say(FightLine fl, int number)
        {
            int now = _ctx.Clock.Frame;
            if (_saidAt.TryGetValue(fl, out int at) && (now - at) < fl.minGap * FramesPerSecond) return;
            _saidAt[fl] = now;
            _publishing = true;
            try { _ctx.Events.Publish(CombatEvent.FightLineSaid(now, _foe, fl.speaker, fl.text, fl.voice, number)); }
            finally { _publishing = false; }
        }

        // ---------------------------------------------------------------- script integrity

        /// <summary>
        /// What the foe a speaker id names can do, for <see cref="StoryScript.FightLineProblems"/>: the character catalog's ability slots (and the
        /// slots no boss phase enables), every move its abilities and phases can start (each ability's move, its follow-ups, counter answers and
        /// string links, each phase's entry move), and its phase count. Null when no character has that id or it never fights.
        /// </summary>
        public static FightLineFoe FoeOf(string speakerId)
        {
            var def = string.IsNullOrEmpty(speakerId) ? null : CharacterCatalog.Get(speakerId);
            if (def == null || (def.flags & CharacterFlags.NonFighter) != 0) return null;
            var foe = new FightLineFoe { abilities = def.abilities != null ? def.abilities.ToArray() : new string[0] };
            var boss = def.bossId != null ? BossCatalog.Get(def.bossId) : null;
            if (boss != null)
            {
                foe.phases = Math.Max(1, boss.Count);
                var enabled = new HashSet<string>();
                bool all = false;
                foreach (var ph in boss.phases)
                {
                    if (ph.abilities == null) all = true;
                    else enabled.UnionWith(ph.abilities);
                    AddMove(foe.moves, ph.enterMove);
                }
                if (!all) foreach (var id in foe.abilities) if (!enabled.Contains(id)) foe.unused.Add(id);
            }
            foreach (var id in foe.abilities) AddMove(foe.moves, AbilityCatalog.Get(id)?.move);
            return foe;
        }

        static void AddMove(HashSet<string> into, MoveDef m)
        {
            var stack = new Stack<MoveDef>();
            if (m != null) stack.Push(m);
            while (stack.Count > 0)
            {
                var x = stack.Pop();
                if (x == null || x.id == null || !into.Add(x.id)) continue;
                stack.Push(x.then);
                stack.Push(x.onContact);
                stack.Push(x.counterAnswer);
                stack.Push(x.braceAnswer);
                stack.Push(x.whiff);
                foreach (var c in x.chain.Values) stack.Push(c);
            }
        }
    }
}
