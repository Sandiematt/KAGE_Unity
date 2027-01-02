using UnityEngine;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// The moves of a fighter with one of an arena's things (SAN-339), whoever he is and whatever his weapon: he picks it up, and throws it forwards, up or down, from the
    /// ground or out of a jump. Their ids are those of the clips that show them (SAN-317).
    /// <para><b>Where the clips plug in.</b> Each move has one frame that counts: the thing is off the floor, or out of his hands. <see cref="ThingTuning"/> has them, and
    /// <see cref="Exposure"/> fits the clip to them by the drawings that have the thing in his hands (<c>SpriteExposure.load</c>). A set without the clips shows a stand-in
    /// (SpriteBridge), and the thing is held before his chest (<see cref="Held"/>).</para>
    /// </summary>
    public static class Things
    {
        public const string PickUp = "PickUp", Throw = "ThrowObject", ThrowUp = "ThrowUp", ThrowDown = "ThrowDown";
        public const string CarryIdle = "CarryIdle", CarryWalk = "CarryWalk", CarryJump = "CarryJump";

        /// <summary>The middle of its base while he carries it, and where it leaves his hands: metres ahead of his feet and over them, as the clips have it.</summary>
        internal static readonly Vector2 Held = new(.49f, .91f), FromChest = new(.81f, 1.12f), FromOverhead = new(.35f, 1.73f), FromBelow = new(.72f, .73f);

        /// <summary>As he takes hold of it the middle of the thing is this far ahead of his feet (docs/act3-sprite-moves/kage_climb_throw.md): he steps to there first.</summary>
        internal const float TakenFrom = .67f;

        internal sealed class Set { public MoveDef pickUp, ahead, up, down, airAhead, airUp, airDown; public int lifts; }
        static (ThingTuning of, Set quick, Set slow) _sets;

        /// <summary>The moves of <paramref name="f"/>: Kage has it in his hands and out of them again at once, a foe takes the time that it takes to see him do it.</summary>
        internal static Set For(Fighter f) => f.isPlayer ? Sets.quick : Sets.slow;

        static (ThingTuning of, Set quick, Set slow) Sets
        {
            get
            {
                var t = Tuning.Get<ThingTuning>();
                if (_sets.of == t) return _sets;
                static Set Make(int pickUp, int lifts, int total, int leaves, int totalUp, int leavesUp, int totalDown, int leavesDown) => new()
                {
                    lifts = lifts,
                    pickUp = new MoveDef(PickUp, "Pick Up", pickUp).Key(lifts, Crouch().HandN(.5f, .3f).HandF(.5f, .3f)).Key(pickUp, Stance(), Ease.InOutQuad).Step(lifts, f => f.LiftsThing()),
                    ahead = Hurl(Throw, "Throw", total, leaves, .85f, 1.25f), airAhead = Hurl(Throw, "Throw", total, leaves, .85f, 1.25f).Air(),
                    up = Hurl(ThrowUp, "Throw Up", totalUp, leavesUp, .3f, 1.95f), airUp = Hurl(ThrowUp, "Throw Up", totalUp, leavesUp, .3f, 1.95f).Air(),
                    down = Hurl(ThrowDown, "Throw Down", totalDown, leavesDown, .7f, .75f), airDown = Hurl(ThrowDown, "Throw Down", totalDown, leavesDown, .7f, .75f).Air(),
                };
                return _sets = (t, Make(t.pickUp, t.lifts, t.throwObject, t.leaves, t.throwUp, t.leavesUp, t.throwDown, t.leavesDown),
                    Make(t.foePickUp, t.foeLifts, t.foeThrow, t.foeLeaves, t.foeThrow, t.foeLeaves, t.foeThrow, t.foeLeaves));
            }
        }

        /// <summary>
        /// What an onlooker takes the throw for: something flies, and at the middle. A foe's mind reads that off the move, as with any shot, and the turns of a group fight count it as a blow.
        /// What really flies is the thing (Fighter.ReleasesThing).
        /// </summary>
        static readonly ProjectileDef Sign = new() { id = "thing", hit = new HitWindow { level = HitLevel.Mid } };

        static MoveDef Hurl(string id, string name, int total, int leaves, float handsX, float handsY)
        {
            var m = new MoveDef(id, name, total)
                .Key(Mathf.Max(1, leaves * 6 / 10), Stance().Chest(8f).HandN(.25f, 1.15f).HandF(.25f, 1.15f), Ease.OutQuad)
                .Key(leaves, Stance().Chest(-14f).HandN(handsX, handsY).HandF(handsX, handsY), Ease.OutExpo).Key(total, Stance(), Ease.InOutQuad);
            (m.projectileFrame, m.projectile) = (leaves, Sign);
            return m;
        }

        /// <summary>One of these moves.</summary>
        public static bool Is(MoveDef m) => m != null && (Picks(m) || m.projectile == Sign);
        internal static bool Picks(MoveDef m) => m != null && (m == Sets.quick.pickUp || m == Sets.slow.pickUp);

        /// <summary>The place in a clip at a frame of its move: the drawing in which the thing comes into his hands, or is gone from them, falls on the frame it does.</summary>
        internal static float Exposure(CombatLab.SpriteClip clip, MoveDef move, float frame)
        {
            bool picks = Picks(move);
            int key = picks ? move == Sets.quick.pickUp ? Sets.quick.lifts : Sets.slow.lifts : move.projectileFrame, turn = 0;
            for (bool held = !picks; turn < clip.frameCount && (clip.images[clip.At(turn)].load is { Length: >= 6 }) == held;) turn++;
            float last = clip.frameCount - .01f;
            if (turn <= 0 || turn >= clip.frameCount) return Mathf.Min(last, frame * clip.frameCount / Mathf.Max(1, move.total));       // no such drawing: straight through
            return frame < key ? Mathf.Min(frame / key * turn, turn - .01f) : Mathf.Min(last, turn + (frame - key) / Mathf.Max(1, move.total - key) * (clip.frameCount - turn));
        }
    }
}
