using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The people Kage meets on a road who don't fight (the Survivor by his fire, the wounded on the roadside) and the things staged with them.
    /// None of them stays in the picture once the Order arrives: when an encounter's gate closes they are all gone at once. Those at or behind
    /// that gate (every one of them stands inside the arena the fight fills) are gone for the rest of the visit; anyone further on comes back
    /// when the gate opens, still waiting where the road left him.
    /// </summary>
    public sealed class RoadBystanders
    {
        /// <summary>How far past a gate (metres) a bystander still counts as on the fight's ground.</summary>
        public const float GateReach = 1.5f;

        sealed class Entry { public string id; public float x; public GameObject[] parts; public bool gone; }

        readonly List<Entry> _all = new();
        bool _encounter;

        /// <summary>The number of bystanders staged (gone or not).</summary>
        public int Count => _all.Count;

        /// <summary>Registers <paramref name="id"/> at road position <paramref name="x"/>: the actor and everything staged with him.</summary>
        public void Add(string id, float x, params GameObject[] parts) => _all.Add(new Entry { id = id, x = x, parts = parts });

        /// <summary>True while <paramref name="id"/> is on the road and in view: staged, not gone, and no encounter on.</summary>
        public bool Present(string id)
        {
            if (_encounter) return false;
            foreach (var e in _all) if (e.id == id) return !e.gone;
            return false;
        }

        /// <summary>
        /// A gate at road position <paramref name="gate"/> (metres) closed (<paramref name="closed"/>) or opened. Bind it to
        /// <see cref="StretchSession.GateChanged"/>.
        /// </summary>
        public void OnGate(float gate, bool closed)
        {
            _encounter = closed;
            foreach (var e in _all)
            {
                if (closed && e.x <= gate + GateReach) e.gone = true;
                Show(e, !closed && !e.gone);
            }
        }

        static void Show(Entry e, bool on)
        {
            foreach (var p in e.parts) if (p != null && p.activeSelf != on) p.SetActive(on);
        }
    }
}
