using System;
using UnityEngine;

namespace Kage
{
    [Serializable, TuningFile("boss")]
    public sealed class BossTuning
    {
        public bool difficulty = true, delayedReads = true, whiffOpenings = true, borrowedFace = true, clinchPressure = true, risingKnifeGate = true;
        public int slowRead = 22, fastRead = 12, wideError = 7, narrowError = 3, whiffBeat = 16, clinchCooldown = 180;
        public float readMin = 0.48f, readMax = 0.9f, unfamiliarMul = 0.52f, antiAirChance = 0.86f, whiffChainMul = 0.25f, risingKnifeChance = 0.65f;
        public float copyRange = 1.6f, copyChance = 0.72f, echoChance = 0.58f;
        public int copyCooldown = 150, echoCooldown = 210, echoWait = 12, copyWait = 6;
        public float echoNear = 1.25f, echoRange = 2.6f, echoSpeed = 5.2f;

        public Mode[] modes =
        {
            new Mode { id = "easy", levelOffset = -0.22f, reactionFloor = 15, styleMul = 0.74f },
            new Mode { id = "normal", levelOffset = 0, reactionFloor = 10, styleMul = 1 },
            new Mode { id = "hard", levelOffset = 0.08f, reactionFloor = 8, styleMul = 1.08f },
            new Mode { id = "impossible", levelOffset = 0.16f, reactionFloor = 6, styleMul = 1.15f },
        };

        public StringTable[] strings =
        {
            new StringTable { id = "kuroe", chance = new[] { 0.3f, 0.5f }, beat = new[] { 16, 13 } },
            new StringTable { id = "garan", chance = new[] { 0.45f, 0.62f }, beat = new[] { 13, 11 } },
            new StringTable { id = "hisame", chance = new[] { 0.6f, 0.76f }, beat = new[] { 10, 8 } },
            new StringTable { id = "shiden", chance = new[] { 0.72f, 0.88f }, beat = new[] { 8, 6 } },
            new StringTable { id = "tsugumi", chance = new[] { 0.76f, 0.9f }, beat = new[] { 7, 5 } },
            new StringTable { id = "sayo", chance = new[] { 0.8f, 0.92f }, beat = new[] { 6, 4 } },
            new StringTable { id = "utsushi", chance = new[] { 0.84f, 0.94f }, beat = new[] { 5, 3 } },
            new StringTable { id = "kasane", chance = new[] { 0.88f, 0.96f }, beat = new[] { 4, 2 } },
            new StringTable { id = "raikon", chance = new[] { 0.65f, 0.82f, 0.93f, 0.97f }, beat = new[] { 10, 6, 3, 2 } },
        };

        public Whiff[] whiffOverrides =
        {
            new Whiff { id = "tsubaPress", whiffChainMul = 0.55f },
        };

        [Serializable]
        public class Mode
        {
            public string id;
            public float levelOffset, styleMul;
            public int reactionFloor;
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
