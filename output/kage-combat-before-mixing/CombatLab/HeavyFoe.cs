using System;
using UnityEngine;

namespace Kage.CombatLab
{
    /// <summary>
    /// A slow, heavy sprite foe: stalks forward, winds up with a held telegraph, blocks now and then, staggers and
    /// collapses. It draws sprites only, with no effects of its own. The clips and the attack table make the
    /// character, so another heavy foe is a new manifest and other numbers.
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
        /// <summary>He walks until this close.</summary>
        public float range = 2.05f;
        /// <summary>Seconds he waits between attacks.</summary>
        public float restMin = .45f, restMax = 1.05f;
        public float blockChance = .35f, blockHold = .7f;
        /// <summary>Bodies ease apart inside spacing and never close past core.</summary>
        public float spacing = 1.45f, core = 1.15f;

        const float Clear = 1.25f, BodyHalf = .35f, StandUp = 3, CalmAfter = 1.4f, Shove = .22f;
        const int Committed = 3, MaxStaggers = 3;

        CombatClip clip;
        int beat, facing = -1, left, staggers, last = -1;
        float x, home, elapsed, wait, hold, calm, blockRest, down, push;
        bool landed, sawThreat;
        Attack attack;

        public float X => x;
        public string State => clip?.id;
        public int Frame { get; private set; }
        public int Health => left;
        public bool Dead => State == "Death";
        public bool Attacking => clip != null && clip.strikes.Length > 0;
        /// <summary>The current strike can still connect.</summary>
        public bool Swinging => Attacking && !landed && SpriteFighterView.Live(clip, Frame);
        public float Push => attack.push;

        /// <summary>Full health, standing at x and facing Kage.</summary>
        public void Enter(float at, float kage)
        {
            home = x = at;
            left = health;
            staggers = 0;
            blockRest = calm = down = push = 0;
            last = -1;
            sawThreat = false;
            facing = kage < x ? -1 : 1;
            hurtbox.enabled = true;
            wait = .8f;
            Play("Idle");
        }

        void Play(string id)
        {
            clip = view[id];
            Frame = beat = 0;
            elapsed = 0;
            landed = false;
            Draw();
        }

        void Draw() => view.Show(clip, Frame, new Vector2(x, 0), facing);

        /// <summary>One slice of time. threat: Kage has started an attack that could reach.</summary>
        public void Step(float dt, float kage, bool threat, float limit)
        {
            wait -= dt;
            blockRest -= dt;
            if (hold > 0) hold -= dt;
            if ((calm -= dt) <= 0) staggers = 0;
            // One decision per attack of Kage's, however long it threatens.
            bool fresh = threat && !sawThreat;
            sawThreat = threat;
            if (State is "Idle" or "Walk") Think(kage, fresh);
            elapsed += dt;
            for (int i = 0; i < 64 && elapsed >= 1f / clip.fps; i++)
            {
                elapsed -= 1f / clip.fps;
                Next(kage, limit);
            }
            if (Dead && (down -= dt) <= 0) Enter(home, kage);
            Draw();
        }

        void Think(float kage, bool threat)
        {
            float gap = Mathf.Abs(kage - x);
            facing = kage < x ? -1 : 1;
            if (threat && blockRest <= 0 && UnityEngine.Random.value < blockChance)
            {
                Block();
                return;
            }
            if (wait <= 0 && Pick(gap)) return;
            if (gap > range) { if (State != "Walk") Play("Walk"); }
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
            Play("HeavyBlock");
        }

        // The next exposure. He moves only here, by what the source clip's hips did, so a planted boot stays put.
        void Next(float kage, float limit)
        {
            int from = Frame, count = clip.frameCount;
            beat++;
            if (beat >= count && !clip.loop)
            {
                if (Dead) return;
                if (State == "HeavyBlock" && hold > 0) { beat = count - 1; return; }
                wait = State switch
                {
                    // Straight back at Kage out of a block.
                    "HeavyBlock" => 0,
                    "HitRecoil" => Mathf.Min(wait, .2f),
                    _ => UnityEngine.Random.Range(restMin, restMax)
                };
                Play("Idle");
                Think(kage, false);
                return;
            }
            Frame = beat % count;
            float moved = clip.travel[Frame] - clip.travel[from] + (Frame < from ? clip.stride : 0);
            // Heels dig in over the first exposures of a recoil.
            x += facing * moved + push;
            push *= .35f;
            x = Mathf.Clamp(x, -limit, limit);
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
            if (front && !Attacking && (State == "HeavyBlock" || staggers >= MaxStaggers))
            {
                // Also his way out of an endless combo: the fourth blow meets the hammer.
                if (State != "HeavyBlock") Block();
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
