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
        const float Clear = 1.25f, BodyHalf = .35f, StandUp = 3, CalmAfter = 1.4f, Shove = .22f;
        const int Committed = 3, MaxStaggers = 3;

        SpriteClip clip;
        int beat, slot, facing = -1, left, staggers, last = -1;
        float x, elapsed, wait, hold, calm, blockRest, down, push;
        bool landed, sawThreat, backing;
        Attack attack;

        public float X => x;
        /// <summary>Bodies ease apart inside Spacing and never close past Core. Set from both sizes by <see cref="Meet"/>.</summary>
        public float Spacing { get; private set; }
        public float Core { get; private set; }
        public string State => clip?.id;
        public int Frame { get; private set; }
        public int Health => left;
        public bool Dead => State == "Death";
        public bool Attacking => clip != null && clip.strikes.Length > 0;
        /// <summary>The current strike can still connect.</summary>
        public bool Swinging => Attacking && !landed && clip.Live(Frame);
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
            clip = view[id];
            Frame = beat = slot = 0;
            backing = false;
            elapsed = 0;
            landed = false;
            Draw();
        }

        // The time inside the clip in exposures. Backing away plays the steps in reverse.
        float Now => Frame + Mathf.Clamp(elapsed * clip.fps, 0, .99f);
        void Draw() => view.Show(clip, backing ? clip.frameCount - .01f - Now : Now, new Vector2(x, 0), facing);

        /// <summary>
        /// One slice of time. threat: Kage has started an attack that could reach. helpless: he is down or still getting
        /// up, so the foe breaks off and gives him room.
        /// </summary>
        public void Step(float dt, float kage, bool threat, bool helpless, float limit)
        {
            float stepTotal = dt;
            wait -= dt;
            blockRest -= dt;
            if (hold > 0) hold -= dt;
            if ((calm -= dt) <= 0) staggers = 0;
            // One decision per attack of Kage's, however long it threatens.
            bool fresh = threat && !sawThreat;
            sawThreat = threat;
            if (helpless)
            {
                // Lets a windup go, and is in no hurry once Kage is on his feet.
                wait = Mathf.Max(wait, restMin);
                if (Attacking && Frame < clip.strikes[0] - Committed) Play("Idle");
            }
            if (State is "Idle" or "Walk") Think(kage, fresh, helpless);
            // Up to the next drawing or exposure at a time: he moves on both.
            for (int i = 0; i < 256 && dt > 0; i++)
            {
                float beatLeft = 1f / clip.fps - elapsed;
                float slotLeft = (slot + 1f) * clip.frameCount / clip.drawings.Length / clip.fps - Frame / (float)clip.fps - elapsed;
                float step = Mathf.Min(dt, Mathf.Max(.0001f, Mathf.Min(beatLeft, slotLeft)));
                elapsed += step;
                dt -= step;
                if (elapsed >= 1f / clip.fps - .0001f)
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

        void Block()
        {
            hold = blockHold;
            blockRest = 2.2f;
            Play("Block");
        }

        // He moves only when his picture changes, by what the source clip's hips did, so a planted boot stays put.
        void Slide(float kage, float limit)
        {
            int to = clip.Slot(Now);
            if (to == slot) return;
            float moved = clip.travel[to] - clip.travel[slot] + (to < slot ? clip.stride : 0);
            slot = to;
            float step = facing * (backing ? -moved : moved);
            // His own step never carries him into Kage, even with Kage against the wall.
            float ahead = kage - x;
            if (!Dead && step * ahead > 0) step = Mathf.Sign(step) * Mathf.Clamp(Mathf.Abs(ahead) - Core, 0, Mathf.Abs(step));
            x = Mathf.Clamp(x + step, -limit, limit);
        }

        void Next(float kage, float limit, bool helpless)
        {
            int count = clip.frameCount;
            beat++;
            if (beat >= count && !clip.loop)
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
            if (!Swinging || feet.y > Clear) return false;
            Vector2 at = new(x, 0);
            float ahead = (feet.x - x) * facing;
            float reach = (SpriteFighterView.Anchor(clip, clip.frames[Frame].Blade_Tip, at, facing).x - x) * facing;
            // The tip may dip toward him within the strike. The blow is as long as its longest exposure.
            foreach (int strike in clip.strikes)
                reach = Mathf.Max(reach, (SpriteFighterView.Anchor(clip, clip.frames[strike].Blade_Tip, at, facing).x - x) * facing);
            return ahead < reach + BodyHalf && ahead > (attack.around ? -reach - BodyHalf : -BodyHalf);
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
            if (front && !Attacking && (State == "Block" || staggers >= MaxStaggers))
            {
                // Also his way out of an endless combo: the fourth blow meets the hammer.
                if (State != "Block") Block();
                hold = Mathf.Max(hold, .35f);
                staggers = 0;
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
                down = clip.frameCount / (float)clip.fps + StandUp;
                return true;
            }
            // Too heavy to stop once the swing is on its way. He still flashes.
            if (Attacking && Frame >= clip.strikes[0] - Committed && Frame <= clip.strikes[^1] + 1) return true;
            staggers++;
            push = away * Shove;
            Play("HitRecoil");
            return true;
        }
    }
}
