namespace Kage
{
    /// <summary>
    /// The things that lie about in an arena, to pick up and throw (Resources/Tuning/things.json, SAN-339). Metres, metres a second, and frames at 60 a second. Damage is
    /// on the scale of a move's blow: Kage's heavy cuts do 10 to 12. Nothing here is read on a road without things.
    /// </summary>
    [System.Serializable, TuningFile("things")]
    public class ThingTuning
    {
        [System.Serializable]
        public class Kind
        {
            /// <summary>Its speed forwards and upwards as it leaves his hands, and its share of gravity.</summary>
            public float speed, up, gravity;
            /// <summary>What it strikes with, and the blow: posture multiplies what a guard loses by it.</summary>
            public float radius, posture;
            public int damage, stun;
            public float pushX, pushY;
            /// <summary>It throws off his feet whom it hits, and weighs on a guard like a heavy blow.</summary>
            public bool heavy;
        }

        public Kind crate = new() { speed = 7.5f, up = 2.4f, gravity = 1.5f, radius = .27f, posture = 1.2f, damage = 13, stun = 26, pushX = 3.2f, pushY = 3.4f, heavy = true };
        public Kind lantern = new() { speed = 8.5f, up = 2.8f, gravity = 1.3f, radius = .2f, posture = 1f, damage = 5, stun = 18, pushX = 1.2f, pushY = .5f };
        public Kind jar = new() { speed = 12f, up = 1.4f, gravity = 1f, radius = .18f, posture = 3.2f, damage = 6, stun = 24, pushX = 1.4f, pushY = .4f };
        public Kind keg = new() { speed = 7f, up = 3.2f, gravity = 1.5f, radius = .25f, posture = 1f, damage = 4, stun = 14, pushX = 1.2f, pushY = .5f };

        public Kind bomb = new() { speed = 10f, up = 3.4f, gravity = 1.6f, radius = .22f, posture = 1f, damage = 5, stun = 16, pushX = 1.6f, pushY = .6f };
        public Kind flamer = new() { speed = 9f, up = 2.6f, gravity = 1.6f, radius = .24f, posture = 1f, damage = 5, stun = 16, pushX = 1.6f, pushY = .5f };

        /// <summary>A blow counts by its speed against the speed it was thrown forwards with: never less than the first share of its damage, nor more than the second.</summary>
        public float slowShare = .7f, fastShare = 1.25f;
        /// <summary>How high above his hands a throw upwards goes, and its speed sideways.</summary>
        public float throwsUp = 4.3f, upDrift = 1.2f;
        /// <summary>A throw downwards: ahead, and down.</summary>
        public float downAhead = 3.2f, downSpeed = 9f;
        /// <summary>One that is struck or parried back flies this much faster.</summary>
        public float backFaster = 1.2f;

        /// <summary>The keg: frames from the throw to the burst, how far that reaches, and what it does to whoever is in it, the thrower too.</summary>
        public int fuse = 110, burstDamage = 14, burstStun = 28;
        public float burstRadius = 1.7f, burstPosture = 1.5f, burstPushX = 3.6f, burstPushY = 4.6f;

        /// <summary>The bomb: frames from the moment it is taken up or struck to the burst, whoever has it by then; how far that reaches, and what it does. It bounces off a floor so many times.</summary>
        public int bombFuse = 168, bombDamage = 17, bombBounces = 2;
        public float bombRadius = 2.05f;

        /// <summary>
        /// A stream of fire, out of a spout of the arena's or a dragon's head that was thrown: how far it reaches, how high it is at its end, the frames it sputters before, and burns (the arena's, and a thrown one).
        /// Who stands in it is burned every so many frames.
        /// </summary>
        public float streamLength = 3.4f, streamHigh = 1.25f;
        public int streamWarns = 48, streamBurns = 96, thrownWarns = 16, thrownBurns = 110, streamEvery = 16, streamDamage = 3;

        /// <summary>The lantern's fire on the floor: how wide, for how long, and a burn every so many frames for whoever stands in it.</summary>
        public float fireWidth = 1.5f;
        public int fireFrames = 110, burnEvery = 24, burnDamage = 2;

        /// <summary>He takes hold of what lies this near, sideways and up or down. No thing is taken while a foe stands this near before him: then the button strikes.</summary>
        public float reach = .95f, reachUp = .45f, foeNear = .8f;
        /// <summary>Broken pieces lie for this long.</summary>
        public int piecesLie = 110;
        /// <summary>With nothing whole left in the arena the next thing comes after this many frames at the latest.</summary>
        public int soonest = 180;

        // Kage's moves: how long, and the frame it is off the floor or out of his hands. At once: a press takes it, and the next one throws it, which may already be made while he takes it. The clips are fitted to
        // any numbers (Things.Exposure).
        public int pickUp = 9, lifts = 2, throwObject = 15, leaves = 3, throwUp = 15, leavesUp = 3, throwDown = 15, leavesDown = 3;
        /// <summary>A throw up and ahead goes this much faster than one ahead.</summary>
        public float slantFaster = 1.1f;
        // A foe's are as they were, at the shares the clips have (a third, and the end of exposure 6 of 12): his throw has to be seen coming.
        public int foePickUp = 36, foeLifts = 12, foeThrow = 28, foeLeaves = 16;
    }
}
