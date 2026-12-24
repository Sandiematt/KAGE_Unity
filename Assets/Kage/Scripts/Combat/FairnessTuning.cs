using System;

namespace Kage
{
    /// <summary>Player and foe combat rules. Times are logic frames. Push speeds are metres per second.</summary>
    [Serializable, TuningFile("fairness")]
    public sealed class FairnessTuning
    {
        public bool enabled = true;
        public bool guardInRecovery = true;
        public bool airRecovery = true;
        public int defaultLandingFrames = 6;
        public bool throwTech = true;
        public int techFrames = 7;
        public float techLabelHeight = 2f;
        public float techLabelScale = 0.8f;
        public float techPush = 4.5f;
        public bool protectBlockstun = true;
        public bool comboLimits = true;
        public float damageStep = 0.1f;
        public float damageFloor = 0.4f;
        public int stunStep = 2;
        public int stunFloor = 3;
        public int juggleCap = 5;
        public int bounceCap = 1;
        public float wallPush = 1.6f;
        public bool adjustStunForSpeed = true;
        public bool neutralRiposte = true;
        public int riposteCost = 15;
        public bool shortShadowStep = true;
        public bool hitOnlyDashCancel = true;
        public bool queueInputs = true;
        public int queueSize = 4;
        public int attackBuffer = 8;
        public int chainBuffer = 10;
        public int airBuffer = 6;
        public int jumpCancelBuffer = 6;
        public int jumpBuffer = 5;
        public int quickJumpBuffer = 3;
        public int dashBuffer = 4;
        public int riposteBuffer = 8;
        public bool keepDashThroughCooldown = true;
        public bool directionalChains = true;
        public bool specialCancel = true;
        public bool airChain = true;
        public float randomCritChance = 0f;
        public bool startupCounter = true;
        public int counterBonusFrames = 4;

        [Serializable]
        public struct Landing
        {
            public string move;
            public int frames;
            public Landing(string move, int frames) { this.move = move; this.frames = frames; }
        }

        public Landing[] landing = {
            new("airPunch", 4),
            new("airKick", 6),
            new("airSlash", 6),
            new("airCleave", 10),
            new("tachi.airHilt", 5),
            new("tachi.airKick", 6),
            new("tachi.airCleave", 10),
            new("twin.airJab", 3),
            new("twin.airKick", 5),
            new("twin.airSpin", 6),
            new("twin.dive", 8),
            new("spear.airPoke", 5),
            new("spear.airDive", 9),
            new("spear.airSweep", 6),
            new("chain.airJab", 3),
            new("chain.airKick", 5),
            new("chain.airReap", 6),
            new("chain.shadowFall", 8),
            new("cleaver.airChop", 6),
            new("cleaver.airKick", 7),
            new("cleaver.airPlunge", 10),
            new("fists.airSlam", 8),
        };

        public int LandingFrames(string id)
        {
            foreach (var entry in landing) if (entry.move == id) return entry.frames;
            return defaultLandingFrames;
        }

        // Immutable in play. Never load live window sizes into legacy replays.
        internal static readonly FairnessTuning Original = new()
        {
            enabled = false,
            guardInRecovery = false,
            airRecovery = false,
            throwTech = false,
            protectBlockstun = false,
            comboLimits = false,
            wallPush = 0,
            adjustStunForSpeed = false,
            neutralRiposte = false,
            riposteCost = 0,
            shortShadowStep = false,
            hitOnlyDashCancel = false,
            queueInputs = false,
            keepDashThroughCooldown = false,
            directionalChains = false,
            specialCancel = false,
            airChain = false,
            randomCritChance = 0.1f,
            startupCounter = false,
        };
    }

    public partial class Fighter
    {
        // Each side's inputs and reactions influence the other side's replay.
        bool LegacyAI => input is AIInputSource ai && ai.LegacyReplay;
        /// <summary>A fight against the legacy AI, or with the fairness rules off: the parry, the break and hit-stop keep their old numbers too (docs/combat-nine-sols.md).</summary>
        internal bool OldRules => ReferenceEquals(FairT, FairnessTuning.Original);
        FairnessTuning FairT
        {
            get
            {
                var t = Tuning.Get<FairnessTuning>();
                return !t.enabled || LegacyAI || (opponent != null && opponent.LegacyAI) ? FairnessTuning.Original : t;
            }
        }
    }
}
