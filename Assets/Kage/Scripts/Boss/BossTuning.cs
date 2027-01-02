using System;
using UnityEngine;

namespace Kage
{
    [Serializable, TuningFile("boss")]
    public sealed class BossTuning
    {
        public bool delayedReads = true, whiffOpenings = true, borrowedFace = true, clinchPressure = true, risingKnifeGate = true;

        /// <summary>Minimum frames before a profiled foe reacts to a new attack.</summary>
        public int reactionFloor = 10;
        public int slowRead = 22, fastRead = 12, wideError = 7, narrowError = 3, whiffBeat = 16, clinchCooldown = 180;
        public float readMin = 0.48f, readMax = 0.9f, unfamiliarMul = 0.52f, antiAirChance = 0.86f, whiffChainMul = 0.25f, risingKnifeChance = 0.65f;
        public float copyRange = 1.6f, copyChance = 0.72f, echoChance = 0.58f;
        public int copyCooldown = 150, echoCooldown = 210, echoWait = 12, copyWait = 6;
        public float echoNear = 1.25f, echoRange = 2.6f, echoSpeed = 5.2f;

        public StringTable[] strings =
        {
            new StringTable { id = "kuroe", chance = new[] { 0.4f, 0.62f }, beat = new[] { 15, 11 } },
            new StringTable { id = "garan", chance = new[] { 0.5f, 0.72f }, beat = new[] { 13, 10 } },
            new StringTable { id = "hisame", chance = new[] { 0.62f, 0.8f }, beat = new[] { 10, 7 } },
            new StringTable { id = "shiden", chance = new[] { 0.74f, 0.89f }, beat = new[] { 8, 6 } },
            new StringTable { id = "tsugumi", chance = new[] { 0.76f, 0.9f }, beat = new[] { 7, 5 } },
            new StringTable { id = "sayo", chance = new[] { 0.8f, 0.92f }, beat = new[] { 6, 4 } },
            new StringTable { id = "utsushi", chance = new[] { 0.84f, 0.94f }, beat = new[] { 5, 3 } },
            new StringTable { id = "kasane", chance = new[] { 0.88f, 0.96f }, beat = new[] { 4, 2 } },
            new StringTable { id = "gonryu", chance = new[] { 0.82f, 0.94f }, beat = new[] { 6, 3 } },
            new StringTable { id = "shizune", chance = new[] { 0.55f, 0.95f }, beat = new[] { 8, 3 } },
            new StringTable { id = "moro", chance = new[] { 0.60f, 0.94f }, beat = new[] { 8, 4 } },
            new StringTable { id = "nagi", chance = new[] { 0.52f, 0.90f }, beat = new[] { 12, 5 } },
            new StringTable { id = "soma", chance = new[] { 0.50f, 0.92f }, beat = new[] { 10, 4 } },
            new StringTable { id = "takashi", chance = new[] { 0.78f, 0.90f, 0.84f, 0.96f }, beat = new[] { 6, 3, 6, 2 } },
            new StringTable { id = "corrupted_rem", chance = new[] { 0.62f, 0.74f, 0.86f }, beat = new[] { 10, 8, 5 } },
            new StringTable { id = "akari", chance = new[] { 0.72f, 0.88f, 0.96f }, beat = new[] { 8, 5, 2 } },
            new StringTable { id = "raikon", chance = new[] { 0.65f, 0.82f, 0.93f, 0.97f }, beat = new[] { 10, 6, 3, 2 } },
        };

        public Whiff[] whiffOverrides =
        {
            new Whiff { id = "tsubaPress", whiffChainMul = 0.55f },
        };

        /// <summary>
        /// How often a sub-boss is ready for a blow of Kage's that comes too fast to react to (AIInputSource.Deflect.cs): the share of them he turns aside with a parry and the share he steps out
        /// of while he stands free. The chances increase by rank across both acts.
        /// </summary>
        public bool deflect = true;
        public Deflect[] deflects =
        {
            new Deflect { id = "kuroe", parry = 0.24f, dodge = 0f },
            new Deflect { id = "garan", parry = 0.28f, dodge = 0f },
            new Deflect { id = "hisame", parry = 0.2f, dodge = 0.16f },
            new Deflect { id = "shiden", parry = 0.36f, dodge = 0.05f },
            new Deflect { id = "tsugumi", parry = 0.24f, dodge = 0.24f },
            new Deflect { id = "sayo", parry = 0.44f, dodge = 0.08f },
            new Deflect { id = "utsushi", parry = 0.32f, dodge = 0.22f },
            new Deflect { id = "kasane", parry = 0.42f, dodge = 0.14f },
            new Deflect { id = "gonryu", parry = 0.44f, dodge = 0f },
            new Deflect { id = "shizune", parry = 0.50f, dodge = 0.06f },
            new Deflect { id = "moro", parry = 0.40f, dodge = 0f },
            new Deflect { id = "nagi", parry = 0.42f, dodge = 0f },
            new Deflect { id = "soma", parry = 0.52f, dodge = 0f },
            // by phase: the War Hero with his bare hands, the Master's Flow with the sword, the Susanoo, the Domain. In the first two he is a wall for whoever mashes: two in three are turned aside, soon again
            // and up to three in a row, and it takes a change of timing, a throw or a late blow to get through
            new Deflect { id = "takashi", parry = 0.62f, dodge = 0.04f, parries = new[] { 0.62f, 0.66f, 0.34f, 0.46f }, rest = new[] { 26, 22, 70, 48 }, run = new[] { 3, 3, 2, 2 }, heavy = 0.8f, cap = 0.84f },
            // by phase: the brother with the family's guard, the one who has three others in him, and the Hollow. Somewhat less than his father in each of the first two
            new Deflect { id = "corrupted_rem", parry = 0.50f, dodge = 0.06f, parries = new[] { 0.50f, 0.54f, 0.40f }, rest = new[] { 34, 30, 48 }, run = new[] { 2, 3, 2 }, heavy = 0.7f, cap = 0.76f },
        };
        /// <summary>Frames after a blow he has met in which he is ready for none, and how many he may meet in a row before he has struck himself or been hit.</summary>
        public int deflectRest = 75, deflectRun = 2;
        /// <summary>On top of it for each time he has just seen the same blow (up to three) and for each he has taken or stopped since his last own (up to four); a heavy blow is parried this much more seldom; the most of all.</summary>
        public float deflectRepeat = 0.08f, deflectPressed = 0.05f, deflectHeavy = 0.6f, deflectCap = 0.7f;
        /// <summary>How often he comes straight back with a blow after a step out of one. And the share of the posture a deflect costs Kage against any other foe's: it happens far more often.</summary>
        public float slipAnswer = 0.65f, deflectPosture = 0.6f;

        [Serializable]
        public class Deflect
        {
            public string id;
            public float parry, dodge;
            /// <summary>For a boss whose phases differ: the share he parries, the frames he rests after one, and how many in a row, by phase. Without them it is <see cref="parry"/> and the numbers below for all.</summary>
            public float[] parries;
            public int[] rest, run;
            /// <summary>His own, where they are above the shared ones: the share of a heavy blow's parry, and the most of all.</summary>
            public float heavy, cap;

            public float ParryIn(Fighter f) => parries is { Length: > 0 } ? parries[Mathf.Clamp(f?.Phases?.Index ?? 0, 0, parries.Length - 1)] : parry;
        }

        public Deflect DeflectOf(string id)
        {
            foreach (var row in deflects) if (row.id == id) return row;
            return null;
        }

        [Serializable]
        public class Whiff
        {
            public string id;
            public float whiffChainMul;
        }

        [Serializable]
        public class StringTable
        {
            public string id;
            public float[] chance;
            public int[] beat;

            int Phase(Fighter f) => Mathf.Clamp(f?.Phases?.Index ?? 0, 0, chance.Length - 1);
            public float Chance(Fighter f) => chance[Phase(f)];
            public int Beat(Fighter f) => beat[Phase(f)];
        }

        public static BossTuning Current => Tuning.Get<BossTuning>();

        public StringTable Table(string id)
        {
            foreach (var row in strings)
                if (row.id == id && row.chance.Length > 0 && row.chance.Length == row.beat.Length) return row;
            throw new InvalidOperationException($"Missing or invalid boss string table for {id}");
        }

        public void Chain(string boss, string from, params string[] next)
        {
            var a = AbilityCatalog.Get(from) ?? throw new InvalidOperationException($"{boss} has no ability {from}");
            var table = Table(boss);
            a.chain = next;
            a.chainChance = table.Chance;
            a.chainBeat = table.Beat;
            a.whiffChainMul = whiffChainMul;
            foreach (var row in whiffOverrides)
                if (row.id == from) a.whiffChainMul = row.whiffChainMul;
        }
    }
}
