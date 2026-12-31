using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;
using static Kage.GonryuCues;
using static Kage.SomaAbilities;
using static Kage.SomaCues;

namespace Kage
{
    /// <summary>
    /// Soma, the Silent Blademaster: almost nothing (docs/act3-subbosses-vfx.md). A breath as the foot goes out, dust under a sandal, and one hair of light along the way the edge went, which shows after
    /// it has gone by. <b>What is drawn never lies.</b> His hand on the grip promises nothing, so nothing is drawn at it, for a true cut as little as for <see cref="Nothing"/>.
    /// </summary>
    public sealed class SomaLook : CombatLook
    {
        public override bool SpriteTrail => true;
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) => slot switch
        {
            TrailSlot.Blade => new HairTrail(f, parent, false),
            TrailSlot.BladeN => new HairTrail(f, parent, true),
            _ => new QuietTrail(),
        };
        public override bool Charge(Fighter f) => true;
        public override bool Glint(Fighter f) { if (f.move != null && f.move.hits.Count > 0) Vfx.I?.SomaGlint(f); return true; }
        public override bool Hit(Fighter f, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            if (HairTrail.Cuts(f, w, false) || HairTrail.Cuts(f, w, true)) Vfx.I?.SomaCuts(Lands(f, w, p), dir, crit || w.heavy ? .62f : .42f);
            else Vfx.I?.SomaKnocks(Lands(f, w, p), dir, .40f);
            return true;
        }
        public override bool Block(Fighter f, Vector2 p, Vector2 dir, HitWindow w) { Vfx.I?.SomaKnocks(Lands(f, w, p), -dir, .28f); return true; }
    }

    /// <summary>
    /// The way of the edge. While the blade is live there is only the sword; the line is there, whole, on the frame the window shuts, stands for a moment, and goes out from the end it began with. Through a
    /// hit-stop it waits, so on a blow that lands the light comes when the world moves again.
    /// </summary>
    internal sealed class HairTrail : DrawnCutTrail
    {
        const float Life = .50f;
        readonly bool _short;
        readonly List<Vector2> _way = new(160);
        internal HairTrail(Fighter f, Transform parent, bool near) : base(near ? "SomaShort" : "SomaOdachi", parent, Life, Vfx.Order + 46, f, MeshKit.Alpha) => _short = near;
        protected override bool Turns => true;
        protected override float Lead => 2f;
        protected override Vector2 Hold(Fighter f) => _short ? HandL(f) : HandR(f);
        /// <summary>Whether a blow is made with the edge of this sword. The short one strikes as a line of its own (<see cref="SomaMoves.ShortSword"/>); in One Cut the same kind of blow is the end of the scabbard.</summary>
        internal static bool Cuts(Fighter f, HitWindow w, bool near)
        {
            if (w?.points is not { Length: > 0 } || f?.move == null) return false;
            bool line = w.points[0] == HitPoint.Ring && CombatLook.PhaseTwo(f);
            return near ? line || w.points[0] == HitPoint.BladeN : w.points[0] == HitPoint.Blade;
        }

        protected override bool Edge(Fighter f, MoveDef m, HitWindow w, out Vector2 inner, out Vector2 outer)
        {
            inner = outer = default;
            // the end of the scabbard, the pommel: they knock
            _blow = w;
            if (!Cuts(f, w, _short)) return false;
            if (_short)
            {
                bool there = OffWeapon(f, .97f, out outer);
                OffWeapon(f, .4f, out inner);
                return there;
            }
            (inner, outer) = (Weapon(f, .4f), Weapon(f, .97f));
            return true;
        }

        HitWindow _blow;

        /// <summary>
        /// A cut that falls or climbs is the bow its point went. A level one is seen from its edge, and is ruled straight at the height it was made at. A thrust lies along the blade.
        /// </summary>
        bool Lay(List<Section> secs)
        {
            float way = owner.facing;
            var far = secs[0];
            float low = far.b.y;
            foreach (var s in secs)
            {
                if ((s.b.x - far.b.x) * way > 0f) far = s;
                low = Mathf.Min(low, s.b.y);
            }
            bool level = _blow != null && _blow.level is HitLevel.High or HitLevel.Low && !_blow.launch, thrust = _blow != null && _blow.strikeVector == StrikeVector.Thrust;
            if (!level && !thrust)
            {
                _way.Clear();
                foreach (var s in secs) _way.Add(s.b);
                if (Brush.Way(_way, Hold(owner), _short ? 2.0f : 6.0f, Floor(owner)) && Brush.Length > .7f) return true;
            }
            if (!level) far = secs[^1];                               // he thrusts behind himself as well
            else if (_blow.level == HitLevel.Low) far.b.y = _short && _blow.line != null ? owner.Pos.y + _blow.line(0f).Item2.y : Mathf.Max(low, Floor(owner) + .16f);       // his hand may be drawn higher than the blow goes: the line is where it strikes
            Vector2 back = level ? Vector2.left * way : (far.a - far.b).normalized;
            float reach = level ? (_short ? 1.5f : 2.4f) : (_short ? 1.5f : 2.6f);
            Brush.Straight(far.b - back * .16f, far.b + back * reach, (level && _blow.level == HitLevel.Low ? .05f : -.05f) * way);
            return true;
        }

        protected override void DrawStroke(List<Section> secs, bool live)
        {
            if (live) return;
            float t = secs[^1].age * Life * 60f;                    // frames since the edge had gone by
            const float Stands = 6f, Gone = 17f;
            if (t > Gone) return;
            if (!Lay(secs)) return;
            float shut = Brush.Smooth(Stands, Gone, t), open = Mathf.Sin(Mathf.PI * Mathf.Clamp01((t + 2f) / (Stands + 6f)));
            Vfx.Hairline(ribs[0], 0f, 1f - shut, _short ? .012f : .015f, (_short ? .020f : .034f) * open + .013f, 1f - .55f * shut);
        }
    }

    public partial class Vfx
    {
        static readonly string[] OneCut = { FallingSleeve, LowWater, BirdOverTheStair, Reed, PlumbLine, Threshold, StepNotTaken, HeldBreath, SomaAbilities.EyesOpen },
            Bodies = { TurnedAway, OneStepDown, MakeRoom, NoRoom },
            Pairs = { ShorterWord, StepAndSky, ReedAndRoot, ThroughAndBack, DoorAndWall, TwoShores, DownTheStair, Swallow, ShortAnswer },
            Single = { UnderTheEaves, CrossedAnswer, BothDoors, LastStair, LastAbove, LastNear, LastFar };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterSoma()
        {
            foreach (string id in OneCut) { WardenBeats(Bind, id); Bind(id + Foot); }
            foreach (string id in Bodies) WardenBeats(Bind, id);
            foreach (string id in Pairs) WardenBeats(Bind, id, 2);
            foreach (string id in Single) WardenBeats(Bind, id);
            foreach (string cue in new[] { Shoulder, Home, SomaCues.EyesShut, SomaCues.EyesOpen, BreathStill, Second, SwallowTurn, ScabbardLoose, ScabbardThrow, ScabbardTie, ScabbardUntie, ScabbardReady, ScabbardMark,
                ScabbardStrike, StairBreath, StairLook, StairKneel, LastStair + Foot, SomaAbilities.EyesShut + Windup, CrossedBlades + Windup, EmptyScabbard + Windup, EmptyScabbard + Release, LastLook + Windup,
                LastLook + Release, LastSpent + Windup, LastSpent + Release })
                Bind(cue);

            static void Bind(string cue)
            {
                bool one = Named(OneCut, cue);
                string sound = cue switch
                {
                    // The lie, and the hand that goes to the grip before a true cut: the same silence. The ear is told by the foot.
                    Shoulder => null,
                    _ when one && cue.EndsWith(Windup, System.StringComparison.Ordinal) => null,
                    _ when cue.EndsWith(Foot, System.StringComparison.Ordinal) => "boss_soma_foot",
                    Home => "boss_soma_home",
                    BreathStill => "boss_soma_still",
                    Second => "boss_soma_second",
                    SomaCues.EyesShut or SomaCues.EyesOpen => "boss_soma_eyes",
                    SwallowTurn or CrossedBlades + Windup => "boss_soma_edge",
                    ScabbardLoose or ScabbardUntie => "boss_soma_loose",
                    ScabbardThrow => "boss_soma_throw",
                    ScabbardStrike => "boss_soma_slide",
                    ScabbardTie => "boss_soma_cord",
                    ScabbardReady => "boss_soma_edge",
                    StairBreath => "boss_soma_inward",
                    StairKneel => "boss_soma_kneel",
                    // One sound for one thing: the mark, the look and the entries have a neighbour that speaks for them.
                    ScabbardMark or StairLook or SomaAbilities.EyesShut + Windup or EmptyScabbard + Windup or EmptyScabbard + Release or LastLook + Windup or LastLook + Release or LastSpent + Windup
                        or LastSpent + Release or LastStair + Windup or LastAbove + Windup or LastNear + Windup or LastFar + Windup => null,
                    _ when Named(Bodies, cue) => cue.EndsWith(Release, System.StringComparison.Ordinal) ? "boss_soma_sleeve" : cue.EndsWith(GonryuCues.Contact, System.StringComparison.Ordinal) ? "boss_soma_knock"
                        : cue.EndsWith(Windup, System.StringComparison.Ordinal) ? "boss_soma_breath" : null,
                    ShortAnswer + GonryuCues.Contact => "boss_soma_knock",
                    _ when cue.EndsWith(Windup, System.StringComparison.Ordinal) => "boss_soma_breath",
                    _ when cue.EndsWith(Release, System.StringComparison.Ordinal) => one ? "boss_soma_draw" : "boss_soma_pass",
                    _ when cue.EndsWith(GonryuCues.Contact + "2", System.StringComparison.Ordinal) => "boss_soma_short",
                    _ when cue.EndsWith(Fade, System.StringComparison.Ordinal) => "boss_soma_hair",
                    // the edge itself makes no sound of its own as it goes by
                    _ => null,
                };
                EffectCues.Register(cue, (Vector2 pos, in CueArgs a) =>
                {
                    if (sound != null) a.owner?.CombatAudio?.PlayAt(pos, sound);
                    I?.SomaCue(cue, pos, a);
                });
            }
        }

        static bool Named(string[] moves, string cue)
        {
            foreach (string id in moves) if (cue.StartsWith(id, System.StringComparison.Ordinal) && cue.Length > id.Length && cue[id.Length] == '.') return true;
            return false;
        }

        void SomaCue(string cue, Vector2 pos, in CueArgs a)
        {
            if (cue == Shoulder) return;                                // nothing, and nothing is told
            if (cue == ScabbardMark) { ScabbardLane(pos, a); return; }
            if (cue == ScabbardStrike) { ScabbardGoes(pos, a.size.x, a.owner != null ? a.owner.facing : 1f); return; }
            var f = a.owner;
            if (f?.rig == null || f.move == null) return;
            Now(f);
            var m = f.move;
            float way = f.facing;
            switch (cue)
            {
                case Home: SomaSpark(Weapon(f, 0f), .17f, 9f); return;
                case SomaCues.EyesShut: Lids(f); return;
                case SomaCues.EyesOpen: SomaSpark(Eyes(f), .20f, 10f); return;
                case BreathStill: Motes(f); return;
                case Second: SomaBreath(f, .74f); return;
                case SwallowTurn: AlongEdge(f); return;
                case CrossedBlades + Windup: CrossSign(f); return;
                case ScabbardLoose: SomaSpark(HandL(f), .20f, 10f); return;
                case ScabbardThrow: SomaBreath(f, 1f); SomaDust(new Vector2(HandL(f).x, Floor(f)), 1f, way); return;
                case ScabbardTie: Tied(f); return;
                case ScabbardUntie: SomaSpark(HandL(f), .20f, 10f); return;
                case ScabbardReady: SomaSpark(Weapon(f, .92f), .30f, 12f); if (OffWeapon(f, .92f, out var near)) SomaSpark(near, .22f, 12f); return;
                case StairBreath: Inward(f); return;
                case StairLook: Glance(f); return;
                case StairKneel: SomaBreath(f, 1.25f); SomaDust(new Vector2(Weapon(f, 1f).x, Floor(f)), .9f, way); return;
            }
            if (cue.EndsWith(Foot, System.StringComparison.Ordinal)) { SomaBreath(f, m.id is HeldBreath or LastStair ? 1.25f : 1f); SomaDust(Front(f), .85f, way); return; }
            if (cue.EndsWith(Windup, System.StringComparison.Ordinal))
            {
                if (m.id is EmptyScabbard or LastStair or LastLook or LastSpent || Among(OneCut, m.id)) return;
                if (Among(Pairs, m.id) || m.id is UnderTheEaves or CrossedAnswer or BothDoors) SomaBreath(f, 1f);
                if (Among(Bodies, m.id) || m.id == ShortAnswer) SomaWarns(f);
            }
            else if (cue.EndsWith(Release, System.StringComparison.Ordinal)) { if (Among(Bodies, m.id) || Among(Pairs, m.id)) SomaDust(Feet(f), .5f, -way); }
        }

        static bool Among(string[] ids, string id) => System.Array.IndexOf(ids, id) >= 0;

        /// <summary>The sandal that has gone out.</summary>
        static Vector2 Front(Fighter f)
        {
            Vector2 r = Point(f, SpritePoint.FootR, f.Pos), l = Point(f, SpritePoint.FootL, f.Pos);
            return new Vector2((r.x - l.x) * f.facing > 0f ? r.x : l.x, Floor(f));
        }
    }
}
