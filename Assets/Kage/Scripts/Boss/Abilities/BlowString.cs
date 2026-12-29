using UnityEngine;

namespace Kage
{
    /// <summary>
    /// How the strings Act II's sub-bosses fight chest to chest with are written (the owner, 2026-12-29: "add more close-range combat mechanics to the sub-bosses"). No new
    /// motion could be drawn for them, so each is cut together from blows its owner already has: <see cref="Take"/> brings the poses, the live frames, the hit points and the step of
    /// one blow, and SpriteSplices.ActTwo.cs brings the exposures it is drawn with. So a blow lands where it is drawn, as it does in the move it comes from.
    /// <para>
    /// The rules are <see cref="CloseQuarters"/>'s: the first blow <see cref="CloseQuarters.Windup"/> frames or more after the start, every next one
    /// <see cref="CloseQuarters.Beat"/> or more after the last, only the last one heavy, nothing that can't be guarded, nobody knocked down, and an opening of
    /// <see cref="CloseQuarters.Open"/> frames at the end. ActTwoCloseQuartersTests holds them to it.
    /// </para>
    /// </summary>
    static class BlowString
    {
        /// <summary>
        /// Frames <paramref name="first"/> to <paramref name="last"/> of <paramref name="from"/>, begun on frame <paramref name="at"/> of this move: its poses, the blows that
        /// open in them, its chain, its trails and its steps, those <paramref name="stride"/> times as long. Not its cues, its armour or what it leads into.
        /// </summary>
        internal static MoveDef Take(this MoveDef m, MoveDef from, int first, int last, int at, float stride = 1f)
        {
            int by = at - first;
            bool In(int frame) => frame >= first && frame <= last;
            foreach (var k in from.keys) if (In(k.frame)) m.Key(k.frame + by, k.pose.Clone(), k.ease);
            foreach (var w in from.hits)
                if (In(w.from))
                    m.hits.Add(new HitWindow
                    {
                        from = w.from + by, to = w.to + by, points = w.points, radius = w.radius, dmg = w.dmg, level = w.level, sword = w.sword, strikeVector = w.strikeVector,
                        bladeFrom = w.bladeFrom, bladeTo = w.bladeTo, chainWhip = w.chainWhip,
                    });
            // the stop that ends a step lies one frame behind it
            foreach (var s in from.motions) if (s.from >= first && s.from <= last + 1) m.Move(s.from + by, s.to + by, s.vel.x * stride, s.vel.y, s.setY);
            foreach (var f in from.fx) if (In(f.from) && f.kind != FxKind.Glint) m.Fx(f.from + by, f.to + by, f.kind);
            foreach (var c in from.chainArc) if (In(c.frame)) m.Chain(c.frame + by, c.metres, c.angleDeg, c.bow, c.spinDeg, c.ease);
            return m;
        }

        /// <summary>The blow just taken goes on into the next one: it holds him there and hardly moves him.</summary>
        internal static MoveDef Light(this MoveDef m, int dmg, float push = .4f, int stun = 19, HitLevel? level = null)
        {
            var w = m.hits[m.hits.Count - 1];
            (w.dmg, w.kb, w.stun, w.hitstop, w.shake) = (dmg, new Vector2(push, 0f), stun, 5, .10f);
            w.level = level ?? w.level;
            return m;
        }

        /// <summary>The blow just taken is the last, with the whole body behind it. He reels and stays on his feet.</summary>
        internal static MoveDef Last(this MoveDef m, int dmg, float push = 2.4f, int stun = 22)
        {
            var w = m.hits[m.hits.Count - 1];
            (w.dmg, w.kb, w.stun, w.hitstop, w.shake, w.heavy, w.postureMul) = (dmg, new Vector2(push, .3f), stun, 8, .20f, true, 1.3f);
            return m;
        }

        /// <summary>Registers one for a Kage who stands against its owner (<see cref="AbilityDef.inside"/>), ready again after <paramref name="cooldown"/> seconds.</summary>
        internal static AbilityDef Inside(MoveDef move, double cooldown, float weight = 1f)
        {
            var a = BossAbility.Reg(move.id, move, cooldown, 0f, CloseQuarters.Far, 1f);
            a.inside = true;
            a.weight = weight;
            return a;
        }

        /// <summary>
        /// One that puts Kage back out of reach is a way out of a beating as well, for when the shove is not ready: out of the third blow in a row or later, when he has been kept
        /// from striking for long (<see cref="AIInputSource.BreaksOut"/>), and only from where its first blow lands.
        /// </summary>
        internal static AbilityDef WayOut(this AbilityDef a)
        {
            a.escapeAfterHits = 3;
            a.escapeIf = (self, _) => self.opponent != null && UnityEngine.Mathf.Abs(self.opponent.Pos.x - self.Pos.x) <= CloseQuarters.Far && AIInputSource.Of(self) is { } ai && ai.BreaksOut(self);
            return a;
        }
    }
}
