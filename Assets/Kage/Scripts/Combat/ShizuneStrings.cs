using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The strings Shizune has seen, and which of them she knows: the rule of <see cref="ShizuneMemory"/> without a fighter, so it can be run by itself. Frames are the fight clock's.
    /// </summary>
    sealed class ShizuneStrings
    {
        /// <summary>Two attacks begun within this many frames of each other are a string.</summary>
        internal const int Close = 45;
        /// <summary>Shown this often, or twice within his last so many attacks, a string is about to be known.</summary>
        internal const int Often = 3, Lately = 4;
        /// <summary>A string he has not shown her for this many attacks fades: its showings are forgotten, known or not. Whoever goes on to something else is met by nobody.</summary>
        internal const int Fades = 12;
        /// <summary>How likely she meets a known string: the first time, for each further showing, at the most.</summary>
        internal const float First = 0.55f, More = 0.15f, Most = 0.85f;

        sealed class Seen { public int times, last = -99, known = -1; }

        readonly Dictionary<(string, string), Seen> _strings = new();
        (string, string) _learning, _meeting;
        int _attacks, _lastStart = -9999;
        string _lastId;
        bool _metLast;

        /// <summary>A string has been shown often enough, and she has not said so yet.</summary>
        internal bool HasSomethingToNote { get; private set; }
        internal int Known
        {
            get
            {
                int n = 0;
                foreach (var s in _strings.Values) if (s.known >= 0) n++;
                return n;
            }
        }

        /// <summary>
        /// He starts attack <paramref name="id"/> on frame <paramref name="now"/>. The chance, 0 to 1, that she meets it: 0 for anything but the first blow of a string she knows, and for the known
        /// one after a string she has met.
        /// </summary>
        internal float Watch(string id, int now)
        {
            _attacks++;
            bool follows = _lastId != null && now - _lastStart <= Close;
            if (follows)
            {
                var pair = (_lastId, id);
                if (!_strings.TryGetValue(pair, out var s)) _strings[pair] = s = new Seen();
                if (_attacks - s.last > Fades) { s.times = 0; s.known = -1; }
                s.times++;
                bool lately = s.times >= 2 && _attacks - s.last <= Lately;
                s.last = _attacks;
                if (s.known < 0 && !HasSomethingToNote && (s.times >= Often || lately)) { _learning = pair; HasSomethingToNote = true; }
            }
            _lastId = id;
            _lastStart = now;
            // Only the beginning of a string is met. In the middle of one he has already been let in.
            if (follows) return 0f;
            Seen best = null;
            foreach (var (pair, s) in _strings)
                if (pair.Item1 == id && s.known >= 0 && _attacks - s.last <= Fades && (best == null || s.times > best.times)) { best = s; _meeting = pair; }
            if (best == null) return 0f;
            if (_metLast) { _metLast = false; return 0f; }
            return Mathf.Min(Most, First + More * (best.times - best.known));
        }

        /// <summary>The haft has knocked on the deck: the string is known from here on.</summary>
        internal void Note()
        {
            if (!HasSomethingToNote) return;
            if (_strings.TryGetValue(_learning, out var s)) s.known = s.times;
            HasSomethingToNote = false;
        }

        /// <summary>She has shut the door on the last one asked about: whatever comes of that, it is a string he has shown her once.</summary>
        internal void Met()
        {
            if (_strings.TryGetValue(_meeting, out var s)) { s.times = 1; s.known = -1; }
            _metLast = true;
        }

        /// <summary>An empty page.</summary>
        internal void Forget()
        {
            _strings.Clear();
            HasSomethingToNote = _metLast = false;
            _lastId = null;
        }
    }
}
