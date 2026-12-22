using System;
using UnityEngine;

namespace Kage.CombatLab
{
    /// <summary>
    /// A slow, heavy sprite foe: stalks forward, winds up with a held telegraph, blocks now and then, staggers and
    /// collapses. It draws sprites only, with no effects of its own. The clips and the attack table make the
    /// character, so another heavy foe is a new manifest and other numbers.
    /// Sandbox only: the real game doesn't use these sprites.
    /// The arena owns the clock and Kage. It calls Step once per frame and settles both sides' hits.
    /// </summary>
    [RequireComponent(typeof(SpriteFighterView))]
    public sealed class HeavyFoe : MonoBehaviour
    {
        [Serializable] public struct Attack
        {
            public string clip;
            /// <summary>Distances between the fighters at which it may start.</summary>
            public float near, far;
            public float weight;
            /// <summary>How hard it shoves Kage.</summary>
            public float push;
            /// <summary>Also strikes behind him.</summary>
            public bool around;
        }

        public string title = "ORDER IRONCLAD";
        public SpriteFighterView view;
        public Collider2D hurtbox;
        public Attack[] attacks;
        public int health = 24;
        /// <summary>Seconds he waits between attacks.</summary>
        public float restMin = .45f, restMax = 1.05f;
        public float blockChance = .35f, blockHold = .7f;

        // Shares of both fighters' drawn sizes together, so a bulkier foe keeps his distance by himself.
        const float SpacingShare = .8f, CoreShare = .68f, StalkGap = .3f, MercyGap = 1.1f, EntryGap = 3.2f;
        const float StandUp = 3, CalmAfter = 1.4f, Shove = .22f;
        // Kage's hurtbox is a capsule standing on his feet.
        const float BodyHeight = 2.3f * CombatArena.Size, BodyHalf = .33f * CombatArena.Size;
        // How thick the blow is around its line: the head of a weapon, or a hand or boot.
        const float WeaponRadius = .15f, LimbRadius = .2f;
        const int Samples = 16;
        // Exposures: of windup he can't be stopped in, and of a guard coming up.
        const int Committed = 3, MaxStaggers = 3, GuardStartup = 3;
        // Seconds. Blows on his guard never keep it up longer than this.
        const float MaxGuard = 1.6f;

        // A recompile in Play mode drops the clip but keeps its name and his place in it.
        [NonSerialized] SpriteClip loaded;
        string playing;
        SpriteClip Clip => string.IsNullOrEmpty(playing) ? null : loaded ??= view[playing];
        int beat, slot, facing = -1, left, staggers, last = -1;
        float x, elapsed, wait, hold, guarded, calm, blockRest, down, push;
        bool landed, sawThreat, backing;
        Attack attack;

        public float X => x;
        /// <summary>Bodies ease apart inside Spacing and never close past Core. Set from both sizes by <see cref="Meet"/>.</summary>
        public float Spacing { get; private set; }
        public float Core { get; private set; }
        public string State => playing;
        public int Frame { get; private set; }
        public int Health => left;
        public bool Dead => State == "Death";
        public bool Attacking => Clip != null && Clip.strikes.Length > 0;
        /// <summary>The current strike can still connect.</summary>
        public bool Swinging => Attacking && !landed && Clip.Live(Frame);
        /// <summary>His guard is up: blows from the front are blocked.</summary>
        public bool Guarding => State == "Block" && Frame >= Mathf.Min(GuardStartup, Clip.frameCount - 1);
        // The end of a windup can't be stopped. It is never more than half of it, so every attack can be.
        bool Committing => Frame >= Clip.strikes[0] - Mathf.Min(Committed, Clip.strikes[0] / 2);
        public float Push => attack.push;

        /// <summary>Takes his distances from how big he and his opponent are drawn.</summary>
        public void Meet(float opponentSize)
        {
            float both = opponentSize + view.set.Size;
            Spacing = SpacingShare * both;
            Core = CoreShare * both;
        }

        /// <summary>Full health, standing clear of Kage on the side with more room.</summary>
        public void Enter(float kage, float limit)
        {
            float right = limit - kage, left = kage + limit;
            Place(right >= left ? Mathf.Min(limit, kage + EntryGap) : Mathf.Max(-limit, kage - EntryGap), kage);
        }

        /// <summary>Full health at a given spot, facing Kage.</summary>
        public void Place(float at, float kage)
        {
            x = at;
            left = health;
            staggers = 0;
            blockRest = calm = down = push = 0;
            last = -1;
            sawThreat = backing = false;
            facing = kage < x ? -1 : 1;
            hurtbox.enabled = true;
            wait = .8f;
            Play("Idle");
        }

        void Play(string id)
        {
            playing = id;
            loaded = view[id];
            Frame = beat = slot = 0;
            backing = false;
            elapsed = 0;
            landed = false;
            Draw();
        }

        // The time inside the clip in exposures. Backing away plays the steps in reverse.
        float Now => Frame + Mathf.Clamp(elapsed * Clip.fps, 0, .99f);
        void Draw() => view.Show(Clip, backing ? Clip.frameCount - .01f - Now : Now, new Vector2(x, 0), facing);

        /// <summary>
        /// One slice of time. threat: Kage has started an attack that could reach. helpless: he is down or still getting
        /// up, so the foe breaks off and gives him room.
        /// </summary>
        public void Step(float dt, float kage, bool threat, bool helpless, float limit)
        {
            if (string.IsNullOrEmpty(playing)) Play("Idle"); // A reload that kept nothing. It turns null into "".
            float stepTotal = dt;
            wait -= dt;
            blockRest -= dt;
            if (hold > 0) hold -= dt;
            guarded += dt;
            if ((calm -= dt) <= 0) staggers = 0;
            // One decision per attack of Kage's, however long it threatens.
            bool fresh = threat && !sawThreat;
            sawThreat = threat;
            if (helpless)
            {
                // Lets a windup go, and is in no hurry once Kage is on his feet.
                wait = Mathf.Max(wait, restMin);
                if (Attacking && !Committing) Play("Idle");
            }
            if (State is "Idle" or "Walk") Think(kage, fresh, helpless);
            // Up to the next drawing or exposure at a time: he moves on both.
            for (int i = 0; i < 256 && dt > 0; i++)
            {
                float beatLeft = 1f / Clip.fps - elapsed;
                float slotLeft = (slot + 1f) * Clip.frameCount / Clip.drawings.Length / Clip.fps - Frame / (float)Clip.fps - elapsed;
                float step = Mathf.Min(dt, Mathf.Max(.0001f, Mathf.Min(beatLeft, slotLeft)));
                elapsed += step;
                dt -= step;
                if (elapsed >= 1f / Clip.fps - .0001f)
                {
                    elapsed = 0;
                    Next(kage, limit, helpless);
                }
                else Slide(kage, limit);
            }
            if (Dead && (down -= stepTotal) <= 0) Enter(kage, limit);
            Draw();
        }

        void Think(float kage, bool threat, bool helpless)
        {
            float gap = Mathf.Abs(kage - x);
            if (helpless)
            {
                // Backs off to a clear distance, then waits there.
                facing = kage < x ? -1 : 1;
                bool near = gap < Spacing + MercyGap;
                if (near && !(State == "Walk" && backing)) { Play("Walk"); backing = true; }
                else if (!near && State != "Idle") Play("Idle");
                return;
            }
            if (backing) Play("Idle");
            facing = kage < x ? -1 : 1;
            if (threat && blockRest <= 0 && UnityEngine.Random.value < blockChance)
            {
                Block();
                return;
            }
            if (wait <= 0 && Pick(gap)) return;
            if (gap > Spacing + StalkGap) { if (State != "Walk") Play("Walk"); }
            else if (State != "Idle") Play("Idle");
        }

        bool Pick(float gap)
        {
            float total = 0;
            for (int i = 0; i < attacks.Length; i++) total += Weight(i, gap);
            if (total <= 0) return false;
            float roll = UnityEngine.Random.value * total;
            for (int i = 0; i < attacks.Length; i++)
            {
                float w = Weight(i, gap);
                if (w <= 0 || (roll -= w) > 0) continue;
                attack = attacks[i];
                last = i;
                staggers = 0;
                Play(attack.clip);
                return true;
            }
            return false;
        }

        // The same swing twice running is rare, so each windup has to be read.
        float Weight(int i, float gap) =>
            gap < attacks[i].near || gap > attacks[i].far ? 0 : attacks[i].weight * (i == last ? .25f : 1);

        // The guard takes a few exposures to come up. Until then he is only armoured.
        void Block()
        {
            hold = blockHold;
            guarded = 0;
            blockRest = 2.2f;
            staggers = 0;
            Play("Block");
        }

        // He moves only when his picture changes, by what the source clip's hips did, so a planted boot stays put.
        void Slide(float kage, float limit)
        {
            int to = Clip.Slot(Now);
            if (to == slot) return;
            float moved = Clip.travel[to] - Clip.travel[slot] + (to < slot ? Clip.stride : 0);
            slot = to;
            float step = facing * (backing ? -moved : moved);
            // His own step never carries him into Kage, even with Kage against the wall.
            float ahead = kage - x;
            if (!Dead && step * ahead > 0) step = Mathf.Sign(step) * Mathf.Clamp(Mathf.Abs(ahead) - Core, 0, Mathf.Abs(step));
            x = Mathf.Clamp(x + step, -limit, limit);
        }

        void Next(float kage, float limit, bool helpless)
        {
            int count = Clip.frameCount;
            beat++;
            if (beat >= count && !Clip.loop)
            {
                if (Dead) return;
                if (State == "Block" && hold > 0) { beat = count - 1; return; }
                wait = State switch
                {
                    // Straight back at Kage out of a block.
                    "Block" => 0,
                    "HitRecoil" => Mathf.Min(wait, .2f),
                    _ => UnityEngine.Random.Range(restMin, restMax)
                };
                Play("Idle");
                Think(kage, false, helpless);
                return;
            }
            Frame = beat % count;
            Slide(kage, limit);
            // Heels dig in over the first exposures of a recoil.
            x = Mathf.Clamp(x + push, -limit, limit);
            push *= .35f;
        }

        /// <summary>Does the live swing reach Kage's body? feet is where he stands.</summary>
        public bool Reaches(Vector2 feet)
        {
            if (!Swinging) return false;
            // Worked out as if he stood at 0 and faced right.
            Vector2 at = new((feet.x - x) * facing, feet.y);
            if (attack.around) return Sweeps(Clip, Frame, at) || Sweeps(Clip, Frame, new Vector2(-at.x, at.y));
            return at.x > -BodyHalf && Sweeps(Clip, Frame, at);
        }

        /// <summary>
        /// How far from where an attack starts a standing Kage is still hit by it, its lunge included. Scene setup
        /// takes each attack's far from this.
        /// </summary>
        public static float Range(SpriteClip clip)
        {
            float best = 0;
            for (int frame = 0; frame < clip.frameCount; frame++)
            {
                if (!clip.Live(frame)) continue;
                float ahead = 8;
                while (ahead > 0 && !Sweeps(clip, frame, new Vector2(ahead, 0))) ahead -= .02f;
                best = Mathf.Max(best, ahead + clip.travel[clip.Slot(frame)] - clip.travel[0]);
            }
            return best;
        }

        // The blow from the last exposure to this one, as it turns round its hinge: the hilt of a weapon, the hips
        // behind a hand or foot. feet is Kage's, measured from the foe's.
        static bool Sweeps(SpriteClip clip, int frame, Vector2 feet)
        {
            SpriteExposure was = clip.frames[Mathf.Max(0, frame - 1)], now = clip.frames[frame];
            bool limb = clip.Unarmed;
            Vector2 from = Point(clip, limb ? was.pivot : was.Blade_Hilt), to = Point(clip, limb ? now.pivot : now.Blade_Hilt);
            Vector2 arm = Point(clip, limb ? was.contact : was.Blade_Tip) - from;
            Vector2 next = Point(clip, limb ? now.contact : now.Blade_Tip) - to;
            float angle = Mathf.Atan2(arm.y, arm.x) * Mathf.Rad2Deg, turn = Vector2.SignedAngle(arm, next);
            // Nearly half a turn could go either way: a swing goes over the top, not through the deck.
            if (Mathf.Abs(turn) > 150 && Mathf.Sin((angle + turn / 2) * Mathf.Deg2Rad) < 0) turn -= Mathf.Sign(turn) * 360;
            // A level spin, seen from the side, goes straight through.
            bool level = clip.attackType == "spin";
            Vector2 low = feet + Vector2.up * BodyHalf, high = feet + Vector2.up * (BodyHeight - BodyHalf);
            float near = BodyHalf + (limb ? LimbRadius : WeaponRadius);
            for (int i = 0; i <= Samples; i++)
            {
                float t = (float)i / Samples, radians = (angle + turn * t) * Mathf.Deg2Rad;
                Vector2 hinge = Vector2.Lerp(from, to, t);
                Vector2 end = hinge + (level ? Vector2.Lerp(arm, next, t) :
                    new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * Mathf.Lerp(arm.magnitude, next.magnitude, t));
                if (Apart(hinge, end, low, high) <= near) return true;
            }
            return false;
        }

        static Vector2 Point(SpriteClip clip, float[] uv) => SpriteFighterView.Anchor(clip, uv, Vector2.zero, 1);

        // The distance between two line segments.
        static float Apart(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            if (Side(a, b, c) * Side(a, b, d) < 0 && Side(c, d, a) * Side(c, d, b) < 0) return 0;
            return Mathf.Min(Mathf.Min(From(a, c, d), From(b, c, d)), Mathf.Min(From(c, a, b), From(d, a, b)));
        }

        static float Side(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);

        static float From(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 line = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, line) / Mathf.Max(line.sqrMagnitude, .000001f));
            return Vector2.Distance(p, a + line * t);
        }

        /// <summary>The swing has met Kage, his guard or his roll. It strikes once.</summary>
        public void Spend() => landed = true;

        /// <summary>Kage parried: the swing breaks and he reels, whatever he was doing.</summary>
        public void Reel()
        {
            push = -facing * Shove;
            Play("HitRecoil");
        }

        /// <summary>Kage's blow lands from a side. False when it was blocked.</summary>
        public bool Take(int damage, float from)
        {
            bool front = (from - x) * facing >= 0;
            if (front && Guarding)
            {
                hold = Mathf.Max(hold, Mathf.Min(.35f, MaxGuard - guarded));
                push = -facing * Shove * .4f;
                return false;
            }
            view.Flash();
            left -= damage;
            calm = CalmAfter;
            float away = from < x ? 1 : -1;
            if (left <= 0)
            {
                hurtbox.enabled = false;
                facing = -(int)away; // He falls away from the blow.
                push = 0;
                Play("Death");
                down = Clip.frameCount / (float)Clip.fps + StandUp;
                return true;
            }
            // Armour takes it without a flinch while the guard comes up, or once a swing is on its way. He still flashes.
            if (State == "Block" && !Guarding) return true;
            if (Attacking && Committing && Frame <= Clip.strikes[^1] + 1) return true;
            if (++staggers >= MaxStaggers)
            {
                // Also his way out of an endless combo: he shrugs this one off, turns to it and raises his guard.
                facing = -(int)away;
                push = away * Shove * .4f;
                Block();
                return true;
            }
            push = away * Shove;
            Play("HitRecoil");
            return true;
        }
    }
}
