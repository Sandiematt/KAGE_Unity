using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The fires of all the Lamp Casters of a fight (docs/act3-sprite-moves/order_lamp.md, "The fire"). Each is a <see cref="Hazard"/> as any other of the game, with its standard mark: it warns, lies
    /// there burning, and goes out.
    /// <list type="bullet">
    /// <item><b>There is always a way.</b> The road's floor, which every ledge drops to, keeps a stretch of <see cref="Gap"/> without fire that begins no further than <see cref="Near"/> from
    /// Kage, whoever lays what. A fire that would shut it is not laid (<see cref="Shuts"/>).</item>
    /// <item><b>Two casts at once and no more</b>, however many keepers there are (<see cref="MayCast"/>).</item>
    /// <item><b>It burns</b> whoever of the other side stands in it, again and again, and his feet stay on the floor: he walks out, jumps over or rolls through. A guard is no help.</item>
    /// <item><b>It lights what lies in it</b>: a keg's fuse, a lantern's oil (<see cref="ArenaThings.Scorch"/>).</item>
    /// </list>
    /// They go out with the keeper who laid them. One for each fight, made when it is first asked for.
    /// </summary>
    sealed class LampFires : ILateTick
    {
        internal const int Most = 2;
        internal const float Gap = 1.5f, Near = 3f;
        /// <summary>Fight frames the tongue, the ember and the ring's leavings burn, and those between two burns of whoever stays in one.</summary>
        internal const int TongueBurns = 78, EmberBurns = 110, RingBurns = 44, Again = 26;
        const int Patches = 4, Runs1 = 4;
        const float First = 2f, Wide = .9f, High = .42f;

        sealed class Patch { public Hazard hazard; public Fighter by; public float left, right, floor; public int cast; }

        readonly FightContext _ctx;
        readonly List<Patch> _all = new();
        readonly List<(float left, float right)> _road = new();
        int _casts;

        LampFires(FightContext ctx)
        {
            _ctx = ctx;
            ctx.LateTicks.Add(this);
        }

        /// <summary>The fight's, or null outside one.</summary>
        internal static LampFires Of(FightContext ctx)
        {
            if (ctx == null) return null;
            foreach (var t in ctx.LateTicks) if (t is LampFires l) return l;
            return new LampFires(ctx);
        }

        // ---------------------------------------------------------------- the rule

        /// <summary>Fewer than <see cref="Most"/> casts burn or are on their way, <paramref name="f"/>'s own left out while it has not begun.</summary>
        internal static bool MayCast(Fighter f)
        {
            if (Of(f?.ctx) is not { } fires) return false;
            int n = 0;
            for (int i = 0; i < fires._all.Count; i++)
            {
                bool seen = false;
                for (int k = 0; k < i; k++) seen |= fires._all[k].cast == fires._all[i].cast;
                if (!seen) n++;
            }
            foreach (var other in f.ctx.Fighters) if (other != null && other != f && OrderLampMoves.WillLay(other)) n++;
            return n < Most;
        }

        /// <summary>
        /// With these on it the floor from <paramref name="left"/> to <paramref name="right"/> has no stretch of <see cref="Gap"/> left that begins within <see cref="Near"/> of
        /// <paramref name="kage"/>. The list is put in order.
        /// </summary>
        internal static bool Shuts(List<(float left, float right)> fires, float left, float right, float kage)
        {
            fires.Sort((a, b) => a.left.CompareTo(b.left));
            float from = left;
            for (int i = 0; i <= fires.Count; i++)
            {
                float to = i < fires.Count ? Mathf.Min(fires[i].left, right) : right;
                if (to - from >= Gap && kage + Near >= from && kage - Near <= to) return false;
                if (i < fires.Count) from = Mathf.Max(from, fires[i].right);
            }
            return true;
        }

        bool WouldShut(Fighter f, float left, float right, float floor)
        {
            _road.Clear();
            foreach (var p in _all) if (p.floor < .1f) _road.Add((p.left, p.right));
            if (floor < .1f) _road.Add((left, right));
            return Shuts(_road, _ctx.Bounds.Left, _ctx.Bounds.Right, f.opponent != null ? f.opponent.Pos.x : f.Pos.x);
        }

        // ---------------------------------------------------------------- laying it

        /// <summary>One fire on the floor at the height <paramref name="floor"/>, cut to the arena and to the ledge it lies on. Null when there is no room for it.</summary>
        Hazard Lay(Fighter f, float x, float half, float floor, int warns, int burns, int cast, bool ends, bool marked = true)
        {
            float left = Mathf.Max(x - half, _ctx.Bounds.Left - .3f), right = Mathf.Min(x + half, _ctx.Bounds.Right + .3f);
            if (floor > .1f)
            {
                if (_ctx.Floors?.LedgeUnder(new Vector2(x, floor + .05f)) is not { } ledge || Mathf.Abs(ledge.Top - floor) > .1f) return null;
                (left, right) = (Mathf.Max(left, ledge.Left), Mathf.Min(right, ledge.Right));
            }
            if (right - left < .45f || WouldShut(f, left, right, floor)) return null;
            var def = new HazardDef
            {
                id = "lamp.fire", telegraphFrames = warns, strikeFrames = burns, endsWithMove = ends, size = new Vector2(right - left, High), noHit = true, touch = Burns, hit = Burn,
                strikeCue = OrderLampLook.Catches,
            };
            if (!marked) def.telegraphCue = null;
            var h = Hazard.Spawn(_ctx, f, def, new Vector2((left + right) / 2f, floor), warns);
            _all.Add(new Patch { hazard = h, by = f, left = left, right = right, floor = floor, cast = cast });
            if (f.PresentsCombat) Vfx.I?.LampFire(h, left, right, floor);
            return h;
        }

        /// <summary>Fight frames from now to the move's frame <paramref name="at"/>.</summary>
        static int Until(Fighter f, float at) => Mathf.Max(1, Mathf.CeilToInt((at - f.MoveTime) / Mathf.Max(.05f, f.PlaybackRate)));

        /// <summary>The marks of the tongue, from where the lamp will touch the floor outwards. It goes no further than the floor does, and stops where it would shut the way.</summary>
        internal static void Runs(Fighter f)
        {
            if (Of(f.ctx) is not { } all) return;
            int cast = ++all._casts;
            for (int i = 0; i < Patches; i++)
                if (all.Lay(f, f.Pos.x + f.facing * (First + Wide * (i + .5f)), Wide / 2f, f.Floor, Until(f, OrderLampMoves.Touches + Runs1 * i), TongueBurns, cast, ends: true) == null) break;
        }

        /// <summary>What the ring leaves behind on either side. The ring itself strikes, room or none.</summary>
        internal static void Rings(Fighter f)
        {
            if (Of(f.ctx) is not { } all || !MayCast(f)) return;
            int cast = ++all._casts;
            foreach (int side in new[] { 1, -1 }) all.Lay(f, f.Pos.x + side * 1.2f, .45f, f.Floor, Until(f, 18f), RingBurns, cast, ends: true, marked: false);
        }

        /// <summary>The frame a cast sends its fire out on. The tongue's lies there already.</summary>
        internal static void Cast(Fighter f, MoveDef m)
        {
            if (m.id == OrderLampMoves.Lob) Of(f.ctx)?.Lobs(f);
        }

        // ---------------------------------------------------------------- the ember

        /// <summary>Metres a second squared it falls with, and how high over the higher end of its way it goes.</summary>
        const float Falls = 22f, Over = .7f;

        void Lobs(Fighter f)
        {
            var from = f.Pos + new Vector2(OrderLampMoves.FromLamp.x * f.facing, OrderLampMoves.FromLamp.y);
            var foe = f.opponent;
            Vector2 to = foe != null ? new Vector2(foe.Pos.x, foe.Floor) : new Vector2(f.Pos.x + 4f * f.facing, f.Floor);
            to.x = f.Pos.x + f.facing * Mathf.Max((to.x - f.Pos.x) * f.facing, 1.2f);         // never back over the keeper's own head
            float over = Over;
            ArenaFloors.Ledge through = null;
            if (_ctx.Floors != null)
                foreach (var l in _ctx.Floors.Ledges)
                {
                    if (l.Out) continue;
                    if (l.Top < from.y + .3f && l.Top > f.Floor + .5f && l.Under(from.x, .3f)) through = l;     // the lamp stands up through a low one
                    if (l.Top > to.y + .5f && l.Under(to.x)) over = .1f;                                        // he is under one: as flat as it goes
                }
            float top = Mathf.Max(0f, to.y - from.y) + over, drop = from.y + top - to.y;
            float seconds = Mathf.Sqrt(2f * top / Falls) + Mathf.Sqrt(2f * drop / Falls);
            var v = new Vector2(Mathf.Clamp((to.x - from.x) / seconds, -9f, 9f), Mathf.Sqrt(2f * Falls * top));
            to.x = from.x + v.x * seconds;
            var mark = Lay(f, to.x, .85f, to.y, Mathf.CeilToInt(seconds * 60f), EmberBurns, ++_casts, ends: false);
            var def = new ProjectileDef
            {
                id = "lamp.ember", speed = Mathf.Abs(v.x), radius = .2f, gravityScale = Falls / -Physics2D.gravity.y, lifeFrames = 220, parryable = true, flightCue = OrderLampLook.Ember,
                hit = new HitWindow { level = HitLevel.Mid, dmg = 5, stun = 16, kb = new Vector2(1.6f, .4f), radius = .2f, hitstop = 5, shake = .12f }, onHit = Meets, onEnd = Ends,
            };
            var p = Projectile.SpawnAimed(_ctx, f, def, from, v);
            (p.Tag, p.Through) = (mark, through);
        }

        /// <summary>Parried, it goes back to the lamp it came from, and there is no fire where it would have come down.</summary>
        static void Meets(Projectile p, IHittable target, HitResult result)
        {
            if (result != HitResult.Parried || target is not Fighter by) return;
            if (p.Tag is Hazard mark && mark != null) mark.Kill();
            Vector2 way = p.Owner != null ? p.Owner.Pos + Vector2.up * 1.2f - p.Position : new Vector2(-p.Dir, 0f);
            Projectile.SpawnAimed(p.Ctx, by, Back, p.Position, way.normalized * Back.speed);
        }

        static void Ends(Projectile p, Vector2 at)
        {
            if (!p.Deflected) EffectCues.Play(OrderLampLook.Splash, at, new CueArgs { owner = p.Owner, scale = 1f });
        }

        static readonly ProjectileDef Back = new()
        {
            id = "lamp.ember.back", speed = 12f, radius = .22f, lifeFrames = 90, flightCue = OrderLampLook.Ember, onEnd = Ends,
            hit = new HitWindow { level = HitLevel.Mid, dmg = 12, stun = 28, kb = new Vector2(3f, .6f), radius = .22f, hitstop = 8, shake = .2f, heavy = true, postureMul = 1.6f },
        };

        // ---------------------------------------------------------------- the burn

        static readonly HitWindow Burn = new() { level = HitLevel.Unblockable, dmg = 3, stun = 10, keepsFeet = true, kb = new Vector2(.4f, 0f), hitstop = 2, shake = .04f };

        /// <summary>Every burning frame, for everybody whose feet are in it. The whole cast burns him as one fire: he does not pay twice where two patches meet.</summary>
        static void Burns(Hazard h, Fighter who)
        {
            if (h.Owner == null || Of(h.Ctx) is not { } all) return;
            int now = h.Ctx.Clock.Frame;
            if (all._next.TryGetValue(who, out int at) && now < at) return;
            var info = new HitInfo
            {
                attacker = h.Owner, w = Burn, dmg = DamageCalc.For(h.Owner, who, Burn.dmg, false, false), kb = new Vector2(who.Pos.x >= h.Centre.x ? Burn.kb.x : -Burn.kb.x, 0f),
                zone = HitZone.Legs, contact = who.Pos + Vector2.up * .3f, moveId = h.Def.id, window = -1, origin = HitOrigin.Hazard,
            };
            if (ExternalHit.Deliver(h.Owner, who, info, out _) != ExternalHit.Outcome.Missed) all._next[who] = now + Again;
        }

        readonly Dictionary<Fighter, int> _next = new();

        public void LateTick()
        {
            for (int i = _all.Count - 1; i >= 0; i--)
            {
                var p = _all[i];
                if (p.hazard == null || !p.hazard.Alive) { _all.RemoveAt(i); continue; }
                bool gone = p.by == null || p.by.state == FState.KO || p.by.health <= 0f;       // it goes out with the keeper
                bool noFloor = p.floor > .1f && _ctx.Floors != null && _ctx.Floors.FloorUnder(new Vector2((p.left + p.right) / 2f, p.floor + .05f)) < p.floor - .1f;      // its ledge is out from under it
                if (gone || noFloor) { p.hazard.Kill(); _all.RemoveAt(i); continue; }
                if (p.hazard.Struck) _ctx.Things?.Scorch(p.by, (p.left + p.right) / 2f, (p.right - p.left) / 2f, p.floor);
            }
        }
    }
}
