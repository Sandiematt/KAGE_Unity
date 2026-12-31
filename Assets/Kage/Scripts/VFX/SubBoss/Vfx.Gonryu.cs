using System.Collections.Generic;
using UnityEngine;
using static Kage.ActOnePlaces;
using static Kage.GonryuAbilities;
using static Kage.GonryuCues;

namespace Kage
{
    public sealed class GonryuLook : CombatLook
    {
        public override bool SpriteTrail => true;
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) =>
            slot == TrailSlot.Blade ? new GateTrail(f, parent) : new QuietTrail();
        public override bool Charge(Fighter f) => true;
        public override bool Glint(Fighter f) { Vfx.I?.GateGlint(f); return true; }
        public override bool Hit(Fighter f, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            Vfx.I?.GateClash(Lands(f, w, p), dir, crit || w.heavy ? .52f : .32f);
            return true;
        }
        public override bool Block(Fighter f, Vector2 p, Vector2 dir, HitWindow w)
        {
            Vfx.I?.GateClash(Lands(f, w, p), -dir, .24f);
            return true;
        }
    }

    /// <summary>
    /// The wake of the bar: a short, broad, dull wedge right behind the iron shoe, along the last metre of the way it really came. As broad as the shoe is across that way, heavy on the side nearer the ground,
    /// its back end worn as a dry brush leaves it, and gone in eight frames. A level blow leaves a flat one, a falling one a steep one that ends on the deck.
    /// </summary>
    internal sealed class GateTrail : DrawnCutTrail
    {
        internal GateTrail(Fighter f, Transform parent) : base("GonryuBar", parent, .135f, Vfx.BehindBoth(f, 4), f, MeshKit.Alpha) { }
        protected override bool Turns => true;
        protected override float Lead => 4f;
        protected override bool Edge(Fighter f, MoveDef m, HitWindow w, out Vector2 inner, out Vector2 outer)
        {
            bool butt = (w.points is { Length: > 0 } && w.points[0] == HitPoint.Hilt) || (m.id == TheYoke && w == m.hits[0]);
            inner = Weapon(f, butt ? 0f : .66f);
            outer = butt ? ActOnePlaces.Contact(f, w) : Weapon(f, 1f);
            return butt || Vfx.GateBar(w);
        }

        static Vector2 Middle(Section s) => (s.a + s.b) * .5f;

        // Where each of its hairs lies across the wake (-1 its light side, 1 its heavy side), how broad it is, and how much of the way it goes back.
        static readonly float[] At = { -.7f, -.27f, .2f, .68f }, Broad = { .27f, .3f, .31f, .34f }, Back = { .62f, .9f, .74f, 1f };

        protected override void DrawStroke(List<Section> secs, bool live)
        {
            int last = secs.Count - 1;
            if (last < 1) return;
            float left = 1f - secs[last].age, floor = Floor(owner), run = 0f, whole = 1.02f * left;
            int first = last;
            while (first > 0 && run < whole) { run += Vector2.Distance(Middle(secs[first]), Middle(secs[first - 1])); first--; }
            if (run < .3f || left <= .04f) return;
            whole = Mathf.Min(run, whole);
            if (Cutting != null) _of = Cutting;
            if (live) _move = owner.move;
            // the bar falls on for a frame or two after its window, and its weight goes into the deck under it
            Vector2 end = Middle(secs[last]), before = Middle(secs[Mathf.Max(first, last - 3)]);
            if (!live && _of != null && _of.level == HitLevel.Overhead && Playing(owner, _move))
            {
                Vector2 now = (Weapon(owner, .74f) + Weapon(owner, 1f)) * .5f;
                if ((now - end).sqrMagnitude < 1f && now.y < end.y) end = now;
                if (end.y < floor + .75f) end.y = floor;
            }
            // the heavy side: away from him where the bar swings, toward the ground where it goes straight
            Vector2 way = Middle(secs[last]) - before, side = new(-way.y, way.x), edge = secs[last].b - secs[last].a;
            float outward = Vector2.Dot(edge, side.normalized), heavy = Mathf.Abs(outward) > .15f ? Mathf.Sign(outward) : side.y < 0f ? 1f : -1f;
            float wide = Mathf.Sqrt(left) * Mathf.Clamp01(run / .85f);
            var r = ribs[0];
            // A level blow comes round toward us or runs along itself: seen from here the shoe hardly crosses its own length, and what it leaves is flat.
            Vector2 whence = Middle(secs[first]), went = Middle(secs[last]) - whence;
            if (_of != null && _of.level != HitLevel.Overhead && (went.magnitude < .55f * run || Mathf.Abs(Vector2.Dot(edge.normalized, went.normalized)) > .72f))
            {
                Flat(r, secs[last].b, edge.normalized, left, wide, floor);
                return;
            }
            for (int layer = 0; layer < 3; layer++)
                for (int h = layer == 2 ? 3 : 0; h < 4; h++)
                {
                    Hair(secs, first, last, run, whole * Back[h], At[h], Broad[h], wide, heavy, end, floor);
                    if (layer == 0) WardenInk.Lay(r, -1, 1, .026f, Vfx.GateInk, Vfx.GateInk, floor);
                    else if (layer == 1) WardenInk.Lay(r, -1.05f, 1.05f, 0f, h == 0 ? Vfx.GateSteel : Vfx.GateIron, h == 0 ? Vfx.GateSteel : Vfx.GateIron, floor);
                    else WardenInk.Lay(r, -.3f, .42f, 0f, Vfx.GateBrass, Vfx.GateBrass, floor);
                }
        }

        /// <summary>Under the bar and behind its shoe: heavy toward the ground, and a second, thinner hair below it.</summary>
        static void Flat(Ribbon r, Vector2 tip, Vector2 bar, float left, float wide, float floor)
        {
            Vector2 low = new Vector2(-bar.y, bar.x) * (bar.x > 0f ? -1f : 1f);
            for (int h = 1; h >= 0; h--)
                for (int layer = 0; layer < 3 - h; layer++)
                {
                    float back = (h == 0 ? 1.15f : .78f) * left;
                    WardenInk.Start();
                    for (int i = 0; i <= 9; i++)
                    {
                        float u = i / 9f, w = wide * (h == 0 ? .26f : .06f) * Mathf.Pow(u, .6f) * (i == 9 ? .8f : 1f);
                        Vector2 p = tip - bar * (back * (1f - u) + h * .1f) + low * (h == 0 ? .07f : .1f + wide * .29f * (.45f + .55f * u));
                        p.y = Mathf.Max(floor + .01f, p.y);
                        WardenInk.To(p, bar.x > 0f ? 0f : w, bar.x > 0f ? w : 0f, .35f + 2f * u);
                    }
                    int s = bar.x > 0f ? 1 : -1;
                    if (layer == 0) WardenInk.Lay(r, -1, 1, .026f, Vfx.GateInk, Vfx.GateInk, floor);
                    else if (layer == 1) WardenInk.Lay(r, -1, 1, 0f, Vfx.GateIron, Vfx.GateIron, floor);
                    else WardenInk.Lay(r, s > 0 ? .6f : -.86f, s > 0 ? .86f : -.6f, 0f, Vfx.GateBrass, Vfx.GateBrass, floor);
                }
        }

        HitWindow _of;
        MoveDef _move;

        void Hair(List<Section> secs, int first, int last, float run, float length, float at, float broad, float wide, float heavy, Vector2 end, float floor)
        {
            float skip = run - length, gone = 0f;
            Vector2 before = Middle(secs[first]);
            bool begun = false;
            Vector2 held = default;
            WardenInk.Start();
            for (int i = first + 1; i <= last + 1; i++)
            {
                Vector2 to = i > last ? end : Middle(secs[i]), way = to - before;
                float step = way.magnitude;
                if (step < 1e-4f) continue;
                // the way it goes over a few samples: his turns have corners in them, and the wake has none
                Vector2 over = i > last ? way : Middle(secs[Mathf.Min(i + 3, last)]) - Middle(secs[Mathf.Max(i - 3, 0)]);
                if (over.sqrMagnitude < 1e-6f) over = way;
                Vector2 n = new Vector2(-over.y, over.x) * (heavy / over.magnitude);
                if (i > last || Vector2.Dot(n, held) < 0f) n = held;
                held = n;
                Vector2 edge = secs[Mathf.Min(i, last)].b - secs[Mathf.Min(i, last)].a;
                float half = .07f + .5f * Mathf.Abs(Vector2.Dot(edge, n));
                if (gone + step > skip)
                {
                    float back = Mathf.Clamp01((skip - gone) / step);
                    if (!begun) Place(Vector2.Lerp(before, to, back), .0f);
                    if (!begun && step * (1f - back) > .12f) Place(Vector2.Lerp(before, to, back + .07f / step), .07f / length);
                    begun = true;
                    Place(to, Mathf.Clamp01((gone + step - skip) / Mathf.Max(.01f, length)));
                }
                gone += step;
                before = to;

                // broad almost to its back end, and drawn together there
                void Place(Vector2 p, float u)
                {
                    float w = half * wide * broad * Mathf.Pow(u, .38f);
                    p += n * (at * half * wide * Mathf.Lerp(.5f, 1f, u));
                    p.y = Mathf.Max(floor, p.y);
                    WardenInk.To(p, w, w, .3f + 1.5f * u);
                }
            }
        }
    }

    public partial class Vfx
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterGonryu()
        {
            foreach (string id in new[] { KeepOff, MindTheStep, MindYourHead, NoWayOver, TollBar, ClosingTime, Timber, ShutOut,
                OffTheHinges, BackAgain, TornOut, BatteringRam, SplitPost, UnderTheFloor, DownItComes, OpenHand, GetOut })
                WardenBeats(Bind, id);
            foreach (string id in new[] { WhoGoesThere, Doorstep, BoltedTwice, TheWatch, NoGateLeft, BothLeaves, TheYoke })
                WardenBeats(Bind, id, 2);
            WardenBeats(Bind, TheGateFalls, 3);
            foreach (string cue in new[] { Barred + Windup, Barred + Release, TollMast, TollMark, TollShut, TollOpen, Knock, Stride, BarredSet, BarredLift,
                TimberFall, WatchOne, WatchTwo, RamScrape, PostStuck, PostFree, TurnHigh, TurnMid, LeapLeave, LeapLand,
                GateHigh, GateLow, GateShadow, GateDown, GateStuck, GateMark, GateStrike, BrokenStand, BrokenDraw, BrokenBurst, BrokenFall, BrokenReady })
                Bind(cue);

            static void Bind(string cue)
            {
                string key = cue switch
                {
                    TollMark or TimberFall or GateShadow or BrokenDraw => "boss_gonryu_strain",
                    TollShut or BarredSet or PostStuck or GateDown => "boss_gonryu_bolt",
                    TollOpen or BarredLift or PostFree or RamScrape or GateStuck => "boss_gonryu_drag",
                    Stride or LeapLeave or BrokenStand => "boss_gonryu_boot",
                    LeapLand or BrokenFall or GateStrike => "boss_gonryu_deck",
                    BrokenBurst => "boss_gonryu_break",
                    Knock or TurnMid or GateLow => "boss_gonryu_knock",
                    TollMast or TurnHigh or GateHigh or WatchOne or WatchTwo or BrokenReady => "boss_gonryu_stud",
                    Doorstep + Release or BothLeaves + Release => "boss_gonryu_boot",
                    OpenHand + Release or WhoGoesThere + Release or ShutOut + Release or GetOut + Release => "boss_gonryu_knock",
                    MindTheStep + Release or UnderTheFloor + Release or TornOut + Release => "boss_gonryu_drag",
                    BoltedTwice + GonryuCues.Contact + "2" or BothLeaves + GonryuCues.Contact + "2" => "boss_gonryu_bolt",
                    // Concurrent beats share one attack, including the hazard and its shadow.
                    TollBar + Windup or Timber + Windup or GateMark or TollBar + Fade or SplitPost + Fade or DownItComes + Release => null,
                    _ when cue.EndsWith(Windup, System.StringComparison.Ordinal) => "boss_gonryu_grip",
                    _ when cue.EndsWith(Release, System.StringComparison.Ordinal) => "boss_gonryu_swing",
                    _ when cue.EndsWith(Fade, System.StringComparison.Ordinal) => "boss_gonryu_settle",
                    _ => "boss_gonryu_check",
                };
                EffectCues.Register(cue, (Vector2 pos, in CueArgs a) =>
                {
                    if (key != null) a.owner?.CombatAudio?.PlayAt(pos, key);
                    I?.GonryuCue(cue, pos, a);
                });
            }
        }

        internal static bool GateBar(HitWindow w) => w?.points != null && w.points.Length > 0 && w.points[0] == HitPoint.Blade;
        static Vector2 GateEnd(Fighter f, HitWindow w) => GateBar(w) || w == null ? Weapon(f, 1f) : ActOnePlaces.Contact(f, w);

        // What will strike, as it is held: along the bar from the grip to the shoe, along the arm to the fist, along the shin to the foot.
        static void GateTell(Ribbon r, Fighter f, HitWindow w, float u)
        {
            if (GateBar(w) || w == null)
            {
                Vector2 grip = Weapon(f, .2f), shoe = Weapon(f, 1f);
                GateGlide(r, grip, shoe, u, .1f);
                return;
            }
            Vector2 end = ActOnePlaces.Contact(f, w);
            bool leg = w.points[0] is HitPoint.FootN or HitPoint.FootF or HitPoint.ShinN or HitPoint.ShinF or HitPoint.KneeN;
            Vector2 from = leg ? Hips(f) : Chest(f);
            GateGlide(r, Vector2.Lerp(from, end, .3f), end, u, .06f);
        }

        internal void GateGlint(Fighter f)
        {
            if (f?.move == null || f.rig == null) return;
            Now(f);
            WardenRide("GonryuGlint", f, f.MoveTime + 11, (r, u) => GateTell(r, f, Window(f, 60), u));
        }

        void GonryuCue(string cue, Vector2 pos, in CueArgs a)
        {
            if (cue == GateMark) { GateFloor(pos, a); return; }
            if (cue == GateStrike) { GateSplit(a.owner, pos, a.size.x); return; }
            var f = a.owner;
            if (f == null || f.rig == null || f.move == null) return;
            Now(f);
            var m = f.move;
            Vector2 feet = Feet(f), tip = Weapon(f, 1f), deck = new(tip.x, Floor(f));
            switch (cue)
            {
                case TollMark: GateToll(f); return;
                case TollMast: case TimberFall: case BrokenReady: GateGlint(f); return;
                case TollShut: GateClash(tip, Vector2.right * f.facing, .38f); return;
                case TollOpen: case PostFree: case BarredLift: GateDust(f, deck, .56f); return;
                case Knock: case WatchOne: case WatchTwo:
                    GateClash(Chest(f) + Vector2.right * (.25f * f.facing), Vector2.up, cue == Knock ? .34f : .23f); return;
                case Stride: case RamScrape: case LeapLeave: case BrokenStand: GateDust(f, feet, .76f); return;
                case BarredSet:
                    GateBoards(f, new Vector2(Weapon(f, 0).x, feet.y), .7f);
                    GateGlint(f);
                    return;
                case PostStuck:
                    GateBoards(f, deck, 1.2f);
                    GateDust(f, deck, 1.35f);
                    return;
                case GateDown: GateDust(f, deck, 1.3f); return; // Its hazard splits the deck on the same blow.
                case GateStuck: GateDust(f, deck, .46f); return;
                case LeapLand: GateBoards(f, feet, 1f); GateDust(f, feet, 1.38f); return;
                case TurnHigh: case TurnMid: case GateHigh: case GateLow: case GateShadow: GateGlint(f); return;
                case BrokenDraw:
                    // the light runs along the bar he is bending, again and again
                    WardenRide("GonryuStrain", f, 48, (r, u) => GateGlide(r, Weapon(f, .1f), Weapon(f, 1f), Mathf.Repeat(u * 3.2f, 1f), .08f));
                    return;
                case BrokenBurst:
                    GateStuds(Chest(f), feet.y, 12, 1f);
                    GateClash(Chest(f), Vector2.up, .52f);
                    return;
                case BrokenFall:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector2 p = new(f.Pos.x + s * 1.84f, feet.y);
                        GateDust(f, p, 1f);
                        GateStuds(p, feet.y, 4, .75f);
                    }
                    return;
            }
            if (cue.EndsWith(Windup, System.StringComparison.Ordinal))
            {
                if (m.hits.Count == 0) { GateGlint(f); return; }
                WardenRide("GonryuDraw", f, m.hits[^1].from, (r, _) =>
                {
                    foreach (var hit in m.hits)
                    {
                        if (f.MoveTime > hit.to) continue;
                        // it leaves the grip twenty-two frames ahead of the blow and is at the shoe two before it
                        GateTell(r, f, hit, Mathf.Clamp01(1f - (hit.from - 2f - f.MoveTime) / 20f) * (f.MoveTime < hit.from ? 1f : 0f));
                        return;
                    }
                });
            }
            else if (cue.EndsWith(Release, System.StringComparison.Ordinal))
            {
                if (m.id != DownItComes) GateDust(f, feet, .5f);
            }
            else if (cue.EndsWith(Fade, System.StringComparison.Ordinal))
            {
                if (m.id != TollBar && m.id != SplitPost) GateDust(f, feet, .35f);
            }
            else
            {
                var w = Window(f, 1);
                if (w == null) return;
                var end = GateEnd(f, w);
                if (w.level == HitLevel.Low) GateDust(f, new Vector2(end.x, feet.y), .86f);
                if (m.id == Timber) GateBoards(f, new Vector2(tip.x, feet.y), 1f);
                if (CombatLook.PhaseTwo(f))
                {
                    var boards = f.transform.parent?.GetComponentInChildren<GonryuBoards>();
                    if (boards != null)
                    {
                        bool front = boards.transform.InverseTransformPoint(end).x > 0;
                        var leaf = boards.transform.TransformPoint(front ? 1.90f : -1.78f, .15f, 0);
                        GateStuds(leaf, feet.y, w.heavy ? 5 : 2, .64f);
                    }
                }
            }
        }
    }
}
