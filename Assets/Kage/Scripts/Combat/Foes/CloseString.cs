using System.Linq;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The close-range strings of the mini-bosses (the owner, 2026-12-29: "Add more close-range combat mechanics to the sub-bosses, all of ACT 1 and 2"): two
    /// for each, an ability with <see cref="AbilityDef.inside"/> that the AI asks for when Kage stands against him (AIInputSource.Pressure.cs, FightInside).
    /// <para>
    /// There is no new drawing for them. A string is made of blows its set already has, one behind the other: <see cref="Make"/> takes a blow's poses, points,
    /// line, effects and cues as they are, moves them to the frame the string wants them on, and gives them the damage of a string. Its clip is cut from the
    /// same blows (SpriteSplices.MiniBosses.cs), so what lands is where it is drawn, as it was in the blow by itself.
    /// </para>
    /// <para>
    /// The rules are those of <see cref="CloseQuarters"/>: <see cref="CloseQuarters.Windup"/> frames before the first blow, more than <see cref="CloseQuarters.Beat"/>
    /// between two, only the last one heavy, nothing that can't be guarded or that floors Kage, and at least <see cref="CloseQuarters.Open"/> frames open after
    /// it. A blow that lands holds him for less than the wait for the next, so he can always raise the guard that one asks for. The last blow glints.
    /// MiniBossCloseRangeTests holds them to it.
    /// </para>
    /// </summary>
    internal static class CloseString
    {
        /// <summary>One blow of a string: window <c>window</c> of <c>from</c>, live from frame <c>at</c> of the string, after a step of <c>step</c> metres.</summary>
        public readonly struct Blow
        {
            public readonly MoveDef from;
            public readonly int window, at, dmg;
            public readonly float step;
            public Blow(MoveDef from, int at, int dmg, float step = 0f, int window = 0) => (this.from, this.at, this.dmg, this.step, this.window) = (from, at, dmg, step, window);
        }

        /// <summary>The frames a blow's step takes, before it is live.</summary>
        const int StepFrames = 6;
        /// <summary>A key this soon after the blow is the end of it.</summary>
        const int HoldLook = 4;
        /// <summary>The glint of the last blow comes this long before it.</summary>
        const int GlintLead = 14;

        public static MoveDef Make(string id, string name, int total, params Blow[] blows)
        {
            var m = new MoveDef(id, name, total);
            int free = 0;                       // the first frame the blow before this one has left
            for (int i = 0; i < blows.Length; i++)
            {
                var b = blows[i];
                bool last = i == blows.Length - 1;
                var w = b.from.hits[b.window];
                int shift = b.at - w.from, to = w.to + shift;
                int begins = b.window > 0 ? b.from.hits[b.window - 1].to + 1 : 0;       // the frames of its own move before this belong to another blow of it
                bool Its(int frame) => frame >= begins && frame + shift > free && (last ? frame + shift < total - 3 : frame + shift <= to);

                for (int k = 0; k < b.from.keys.Count; k++)
                {
                    var key = b.from.keys[k];
                    if (k < b.from.keys.Count - 1 && Its(key.frame)) m.Key(key.frame + shift, key.pose.Clone(), key.ease);
                }
                if (last) m.Key(total, b.from.keys[^1].pose.Clone(), Ease.InOutQuad);
                else if (m.keys[^1].frame < to)
                {
                    // it stays where it struck until it is over, and only then goes on to the next windup
                    var held = b.from.keys.Take(b.from.keys.Count - 1).FirstOrDefault(k => k.frame > w.to && k.frame <= w.to + HoldLook)?.pose ?? m.keys[^1].pose;
                    m.Key(to, held.Clone());
                }

                var points = Whole(w.points);
                if (last)
                    m.Hit(b.at, to, points, b.dmg, w.level, new Vector2(2.6f, .3f), stun: 22, hitstop: 8, shake: .20f, heavy: true, radius: w.radius, postureMul: 1.3f);
                else
                    m.Hit(b.at, to, points, b.dmg, w.level, new Vector2(.5f, 0f), stun: Mathf.Clamp(blows[i + 1].at - to - 4, 10, 20), hitstop: 5, shake: .10f, radius: w.radius);
                m.Vector(w.strikeVector).Segment(w.bladeFrom, w.bladeTo);

                if (b.step != 0f) m.Travel(Mathf.Max(free + 1, b.at - StepFrames), b.at - 1, b.step);
                foreach (var f in b.from.fx)
                    if (f.kind != FxKind.Glint && f.kind != FxKind.AfterImage && Its(f.from)) m.Fx(f.from + shift, Mathf.Min(f.to, w.to + 1) + shift, f.kind);
                foreach (var (frame, cue, sound) in b.from.cues)
                    if (frame >= begins && frame <= w.to) m.cues.Add((Mathf.Max(free + 1, frame + shift), cue, sound));       // a tell that has no room so early comes as soon as it can
                foreach (var (frame, act) in b.from.steps)
                    if (i == 0 && frame == 0) m.Step(0, act);
                m.swordFront |= b.from.swordFront;
                free = to;
            }
            int glint = Mathf.Max(m.hits[^2].to + 1, m.hits[^1].from - GlintLead);
            m.Fx(glint, glint, FxKind.Glint);
            return m;
        }

        /// <summary>A kick lands with the whole leg: with the boot alone it passed a Kage who touched him, and chest to chest is where these are for.</summary>
        static HitPoint[] Whole(HitPoint[] points) => System.Array.IndexOf(points, HitPoint.FootN) >= 0 ? new[] { HitPoint.FootN, HitPoint.ShinN, HitPoint.KneeN } : points;

        /// <summary>
        /// Lists a string of a mini-boss as an ability of his, asked only when Kage stands against him. The move is his set's (<see cref="MoveSet.Ability"/>), so that every
        /// fight builds it with the rest of his moves.
        /// </summary>
        public static void Add(CharacterDef foe, string id, double cooldown, float weight = 1f)
        {
            var a = BossAbility.Reg(id, null, cooldown, 0f, CloseQuarters.Far, 1f);
            a.inside = true;
            a.weight = weight;
            foe.abilities.Add(id);
        }

        /// <summary>
        /// Makes one of his kicks or shoves his way out as well (<see cref="PushAway"/>): when he is crowded, and when he has been pressed for long
        /// (<see cref="AIInputSource.PressedLong"/>). His set answers for the move.
        /// </summary>
        public static void AddShove(CharacterDef foe, string id)
        {
            PushAway.Reg(id, null, 1.2f);
            foe.abilities.Add(id);
        }

        /// <summary>The one of <paramref name="moves"/> with this id, for a set's <see cref="MoveSet.Ability"/>.</summary>
        public static MoveDef Find(string id, params MoveDef[] moves) => moves.FirstOrDefault(m => m.id == id);
    }
}
