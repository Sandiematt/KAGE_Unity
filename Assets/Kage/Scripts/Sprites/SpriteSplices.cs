using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kage.CombatLab
{
    /// <summary>
    /// A clip cut together from exposures of clips the same set already has, for a move without a drawing of its own. It is built when the set loads
    /// (<see cref="SpriteFighterSet"/>) and is a whole <see cref="SpriteClip"/> from then on: contacts, travel, the timing by hit windows, finishers, effects and
    /// Kage's gear read it like any other.
    /// <code>
    /// t.For("Kage").Clip("FinisherIronTide").Cut("HookPunch", 2, 6).Cut("RisingKnee", 3, 8).Strikes(3, 9).As("unarmed");
    /// </code>
    /// </summary>
    public sealed class SpriteSplice
    {
        public readonly string id;
        /// <summary>From one exposure to another, or with <c>picture</c> 0 and up that one picture of the first, for as many exposures as <c>last</c> says.</summary>
        internal readonly List<(string clip, int first, int last, int picture)> cuts = new();
        internal int[] strikes = Array.Empty<int>();
        internal string attackType, weapon;
        internal string[] moves = Array.Empty<string>();
        internal int cancel = -1;
        internal bool loop, each;
        public SpriteSplice(string id) => this.id = id;

        /// <summary>Exposures <paramref name="first"/> to <paramref name="last"/> of a clip, both included, after what is there already. The same exposure again holds it.</summary>
        public SpriteSplice Cut(string clip, int first, int last) { cuts.Add((clip, first, last, -1)); return this; }
        /// <summary>One picture alone, the <paramref name="picture"/>th of an exposure, held for <paramref name="exposures"/>. For a stance that sways a little there and back.</summary>
        public SpriteSplice Hold(string clip, int exposure, int picture, int exposures) { cuts.Add((clip, exposure, exposures, picture)); return this; }
        /// <summary>It goes round, as a guard does.</summary>
        public SpriteSplice Loops() { loop = true; return this; }
        /// <summary>The exposures of the new clip on which a blow lands, in order.</summary>
        public SpriteSplice Strikes(params int[] exposures) { strikes = exposures; return this; }
        /// <summary><see cref="SpriteClip.attackType"/> and <see cref="SpriteClip.weapon"/>, when they are not those of the first cut.</summary>
        public SpriteSplice As(string attackType, string weapon = null) { (this.attackType, this.weapon) = (attackType, weapon); return this; }
        /// <summary>Each strike is the kind of blow its own source is (<see cref="SpriteClip.TypeAt"/>), a cut in one place and a thrust in another.</summary>
        public SpriteSplice EachAsDrawn() { each = true; return this; }
        /// <summary>Game moves it shows besides the one of its own name.</summary>
        public SpriteSplice Moves(params string[] ids) { moves = ids; return this; }
        /// <summary>The first exposure the next move may interrupt; without it, the end.</summary>
        public SpriteSplice Cancel(int exposure) { cancel = exposure; return this; }

        /// <summary>Builds it out of <paramref name="clips"/>. Throws when a cut or a strike is not there: a splice is written by hand.</summary>
        public SpriteClip Build(IReadOnlyDictionary<string, SpriteClip> clips)
        {
            if (cuts.Count == 0) throw new ArgumentException($"{id} has no cut");
            SpriteClip Source(string name) => clips.TryGetValue(name, out var found) ? found : throw new ArgumentException($"{id} is cut from {name}, which the set does not have");
            var head = Source(cuts[0].clip);
            var frames = new List<SpriteExposure>();
            var images = new List<SpriteDrawing>();
            var sprites = new List<Sprite>();
            var sources = new List<(SpriteClip clip, int image)>();
            var drawings = new List<int>();
            var starts = new List<int>();
            var travel = new List<float>();
            var taken = new Dictionary<(SpriteClip, int), int>();
            float gone = 0f;            // how far the cuts before this one have carried him
            int Take(SpriteClip from, int image)
            {
                if (taken.TryGetValue((from, image), out int at)) return at;
                taken[(from, image)] = at = images.Count;
                images.Add(from.images[image]);
                sprites.Add(from.sprites[image]);
                sources.Add((from, image));
                return at;
            }
            foreach (var (name, first, last, picture) in cuts)
            {
                var from = Source(name);
                if (picture >= 0)
                {
                    if (first < 0 || first >= from.frameCount || last < 1 || from.Slot(first) + picture >= (first + 1 < from.frameCount ? from.Slot(first + 1) : from.drawings.Length))
                        throw new ArgumentException($"{id}: {name} has no picture {picture} in exposure {first}");
                    int at = Take(from, from.drawings[from.Slot(first) + picture]);
                    for (int e = 0; e < last; e++)
                    {
                        starts.Add(drawings.Count);
                        if (from.frames is { Length: > 0 }) frames.Add(from.frames[Mathf.Min(first, from.frames.Length - 1)]);
                        drawings.Add(at);
                        travel.Add(gone);
                    }
                    continue;
                }
                if (first < 0 || last < first || last >= from.frameCount) throw new ArgumentException($"{id}: {name} has exposures 0 to {from.frameCount - 1}, not {first} to {last}");
                if (from.cellHeight != head.cellHeight || SpriteFighterSet.Bald(from) != SpriteFighterSet.Bald(head)) throw new ArgumentException($"{id}: {name} is not drawn as {cuts[0].clip} is");
                bool moves = from.travel is { Length: > 0 };
                int begin = from.Slot(first), end = begin;
                for (int e = first; e <= last; e++)
                {
                    starts.Add(drawings.Count);
                    if (from.frames is { Length: > 0 }) frames.Add(from.frames[Mathf.Min(e, from.frames.Length - 1)]);
                    int slot = from.Slot(e), next = e + 1 < from.frameCount ? from.Slot(e + 1) : from.drawings.Length;
                    next = Mathf.Max(next, slot + 1);
                    for (; slot < next; slot++)
                    {
                        drawings.Add(Take(from, from.drawings[slot]));
                        travel.Add(gone + (moves ? from.travel[slot] - from.travel[begin] : 0f));
                        end = slot;
                    }
                }
                if (moves) gone += from.travel[end] - from.travel[begin];
            }
            int count = starts.Count;
            starts.Add(drawings.Count);
            for (int i = 0; i < strikes.Length; i++)
                if (strikes[i] < 0 || strikes[i] >= count || (i > 0 && strikes[i] <= strikes[i - 1])) throw new ArgumentException($"{id}: strike {strikes[i]} is not in order within its {count} exposures");
            return new SpriteClip
            {
                id = id, fileName = head.fileName, attackType = attackType ?? head.attackType, weapon = weapon ?? head.weapon,
                cellWidth = head.cellWidth, cellHeight = head.cellHeight, pivotNormalized = head.pivotNormalized,
                frameCount = count, fps = head.fps, loop = loop, cancelFrame = cancel >= 0 ? cancel : count,
                activeStartFrame = strikes.Length > 0 ? strikes[0] : -1, activeEndFrame = strikes.Length > 0 ? Mathf.Min(count - 1, strikes[^1] + 1) : -1,
                strikes = strikes, moves = moves, frames = frames.ToArray(), travel = travel.ToArray(), drawings = drawings.ToArray(), starts = starts.ToArray(),
                images = images.ToArray(), sprites = sprites.ToArray(), sources = sources.ToArray(), typedBySource = each,
            };
        }
    }

    /// <summary>
    /// Every splice, by the id of the set's manifest ("Kage", which is KageCombat's, "KageTsubame", "Garan"). Each part of the roster has a file of its own that writes one of the partial methods
    /// below. A splice named after a clip of the set takes that clip's place, and may be cut from it.
    /// </summary>
    public static partial class SpriteSplices
    {
        public sealed class Table
        {
            internal readonly Dictionary<string, List<SpriteSplice>> sets = new();
            string _set;
            /// <summary>The set the next clips are for.</summary>
            public Table For(string set) { _set = set; return this; }
            public SpriteSplice Clip(string id)
            {
                if (!sets.TryGetValue(_set, out var list)) sets[_set] = list = new List<SpriteSplice>();
                var splice = new SpriteSplice(id);
                list.Add(splice);
                return splice;
            }
        }

        static Table _table;

        static partial void OfKage(Table t);          // SpriteSplices.Kage.cs: his parries and finishers
        static partial void OfActOne(Table t);        // SpriteSplices.ActOne.cs: Kuroe, Garan, Hisame, Shiden
        static partial void OfActTwo(Table t);        // SpriteSplices.ActTwo.cs: Tsugumi, Sayo, Utsushi, Kasane
        static partial void OfActThree(Table t);      // SpriteSplices.ActThree.cs: Takashi
        static partial void OfActFour(Table t);       // SpriteSplices.ActFour.cs: Corrupted Rem
        static partial void OfMiniBosses(Table t);    // SpriteSplices.MiniBosses.cs: the Order's elites and the Hollows

        /// <summary>The sets that have any.</summary>
        public static IEnumerable<string> Sets => All.sets.Keys;
        public static IReadOnlyList<SpriteSplice> Of(string set) => set != null && All.sets.TryGetValue(set, out var list) ? list : Array.Empty<SpriteSplice>();

        static Table All
        {
            get
            {
                if (_table != null) return _table;
                var t = new Table();
                OfKage(t);
                OfActOne(t);
                OfActTwo(t);
                OfActThree(t);
                OfActFour(t);
                OfMiniBosses(t);
                return _table = t;
            }
        }
    }
}
