using System;
using System.Collections.Generic;
using UnityEngine;
using Kage.Rules;

namespace Kage
{
    /// <summary>
    /// The Powder Bearers' part of it (SAN-351, docs/act3-sprite-moves/order_powder.md). Their kegs are kegs like any other: Kage picks one up, strikes it back, or lets it burst among them.
    /// Here is what they do with one beyond a throw, how many may burn, and what becomes of a bearer whose rack is struck.
    /// </summary>
    public sealed partial class ArenaThings
    {
        /// <summary>So many of the bearers' kegs burn at once and no more, a rack that has caught fire among them.</summary>
        public const int MostAlight = 2;
        /// <summary>Frames from the moment a rack catches fire to the burst. His clip is as long.</summary>
        public const int RackFuse = 96;
        /// <summary>The share of his full health that the blows on it have to do before it catches.</summary>
        const float RackHolds = .25f;
        const float RackRadius = 2.4f;
        const int RackDamage = 18;

        sealed class Rack
        {
            public float taken;
            public int fuse = -1;
            public bool due, gone;
            public Fighter by;
        }

        readonly Dictionary<Fighter, Rack> _racks = new();
        readonly List<Fighter> _bearers = new();
        bool _powder;           // bearers come on this road

        /// <summary>Whether a Powder Bearer is in a wave of <paramref name="road"/>: he brings his kegs to a road that has no things of its own.</summary>
        static bool HasBearers(StretchData road) => Array.Exists(road.Encounters, e =>
            Array.Exists(e.Waves, w => Array.Exists(w, id => GameRules.StageCharacterId(road.Chapter, id) == OrderPowder.Id)));

        // ---------------------------------------------------------------- how many burn

        int Alight()
        {
            int n = 0;
            foreach (var g in _all) if (!g.Gone && g.Burns) n++;
            foreach (var r in _racks.Values) if (r.fuse > 0) n++;
            foreach (var f in _ctx.Fighters) if (f != null && OrderPowderMoves.WillLight(f)) n++;
            return n;
        }

        /// <summary>He may begin with a keg: fewer than <see cref="MostAlight"/> burn or are about to, and his own rack is whole.</summary>
        internal bool MayLight(Fighter f) => f.Thing == null && !(_racks.TryGetValue(f, out var r) && (r.gone || r.fuse > 0)) && Alight() < MostAlight;

        // ---------------------------------------------------------------- his hands

        /// <summary>He holds it to the match in his teeth.</summary>
        internal void LightsHis(Fighter f)
        {
            if (f.Thing is not { } g) return;
            Light(g, OrderPowderMoves.Short);
            EffectCues.Play(OrderPowderLook.Match, g.Centre, new CueArgs { owner = f, scale = 1f });
        }

        /// <summary>The frame it leaves his hands, by the move <paramref name="how"/>.</summary>
        internal void LetsGo(Fighter f, string how)
        {
            if (f.Thing is not { } g) return;
            if (how == OrderPowderMoves.Leave)
            {
                LetGo(g, f.Pos + new Vector2(OrderPowderMoves.FromLeave.x * f.facing, OrderPowderMoves.FromLeave.y));
                g.still = true;
                g.fuse = 66;
                Sound(g.Feet, "kind_thud", SfxKind.Thud, .6f);
                return;
            }
            (f.Thing, g.Holder) = (null, null);
            if (how == OrderPowderMoves.Roll) { RollsOff(g, f); return; }
            var from = f.Pos + new Vector2(OrderPowderMoves.FromLob.x * f.facing, OrderPowderMoves.FromLob.y + g.Height / 2f);
            var v = HighArc(f, from, g.Numbers.gravity, out float seconds);
            g.fuse = Mathf.RoundToInt(seconds * 60f) + 34;           // it lies there half a second before it goes
            Fly(g, f, from, v, null);
            Sound(from, "swing_wood_heavy", SfxKind.Whoosh, .8f);
        }

        /// <summary>The arc that comes down where Kage stands now, on his ledge too. Under a ledge he can't be reached from above: then it goes in low.</summary>
        Vector2 HighArc(Fighter f, Vector2 from, float weight, out float seconds)
        {
            var foe = f.opponent;
            Vector2 to = foe != null ? new Vector2(foe.Pos.x, foe.Floor + .3f) - from : new Vector2(4f * f.facing, -1.5f);
            float pull = -Physics2D.gravity.y * weight, over = 1.6f;
            if (foe != null && _ctx.Floors != null)
                foreach (var l in _ctx.Floors.Ledges) if (!l.Out && l.Top > foe.Floor + .5f && l.Under(foe.Pos.x)) over = .3f;
            float top = Mathf.Max(0f, to.y) + over;
            seconds = Mathf.Sqrt(2f * top / pull) + Mathf.Sqrt(2f * (top - to.y) / pull);
            return new Vector2(Mathf.Clamp(to.x / seconds, -7.5f, 7.5f), Mathf.Sqrt(2f * pull * top));
        }

        // ---------------------------------------------------------------- along the floor

        /// <summary>One that rolled is taken up, or struck into the air: it is drawn standing again.</summary>
        static void Upright(ArenaThing g)
        {
            if (!g.rolls) return;
            g.rolls = false;
            if (g.picture != null) g.picture.Show(g.Burns ? ArenaPropState.Burning : ArenaPropState.Whole);
        }

        void RollsOff(ArenaThing g, Fighter f)
        {
            const float Speed = 5.4f;
            float r = g.Numbers.radius;
            g.fuse = 84;
            g.thrower = f;
            (g.still, g.struck, g.rolls) = (false, false, true);
            if (g.picture != null) g.picture.Show(ArenaPropState.Rolling);
            var def = new ProjectileDef
            {
                id = "thing.keg.roll", speed = Speed, groundWave = true, radius = r, lifeFrames = 360, parryable = true,
                hit = new HitWindow { level = HitLevel.Low, dmg = g.Numbers.damage, stun = 16, kb = new Vector2(1.2f, .4f), radius = r, hitstop = 5, shake = .14f },
                steer = Rolls, onHit = Meets, onEnd = Ends,
            };
            var at = f.Pos + new Vector2(OrderPowderMoves.FromRoll.x * f.facing, r + .02f);
            g.Feet = at - Vector2.up * r;
            var p = Projectile.SpawnAimed(_ctx, f, def, at, new Vector2(Speed * f.facing, 0f));
            p.Tag = g;
            g.Flight = p;
            Sound(at, "throw_slam", SfxKind.Thud, .45f);
        }

        /// <summary>It slows down, and lies where it has no way left or a wall stops it.</summary>
        void Rolls(Projectile p)
        {
            if (p.Tag is not ArenaThing g || g.Flight != p) return;
            Steers(p);
            if (g.Flight != p) return;              // struck back
            p.Velocity *= .987f;
            g.spin -= p.Velocity.x * 186f * Time.fixedDeltaTime;            // with the 34 of any flight: its way round its own rim
            if (Shown && p.Age % 7 == 0) Vfx.I?.Puff(p.Position - Vector2.up * p.Def.radius, new Vector2(-p.Velocity.x * .12f, .35f), new Color(.34f, .31f, .3f, .7f), .13f, .4f);
            var b = _ctx.Bounds;
            bool wall = p.Position.x < b.Left && p.Velocity.x < 0f || p.Position.x > b.Right && p.Velocity.x > 0f;
            if (!wall && Mathf.Abs(p.Velocity.x) > 1.1f) return;
            Ends(p, p.Position);
            p.Kill();
        }

        // ---------------------------------------------------------------- the rack

        /// <summary>A blow on <paramref name="f"/> landed on what he carries, and did so much.</summary>
        internal void RackTakes(Fighter f, float damage, Fighter by)
        {
            if (damage <= 0f || f.state == FState.KO || f.health <= 0f) return;
            if (!_racks.TryGetValue(f, out var r)) _racks[f] = r = new Rack();
            if (r.gone || r.fuse > 0) return;
            r.taken += by != null && by.team != f.team ? damage : damage * .5f;        // half for what his own side sets off: else two of them are done for in seconds, and Kage has done nothing
            if (by != null && by.team != f.team) r.by = by;
            r.due |= r.taken >= f.maxHealth * RackHolds;
            EffectCues.Play(OrderPowderLook.Spill, OrderPowderLook.LoadOf(f), new CueArgs { owner = f, scale = Mathf.Clamp01(r.taken / (f.maxHealth * RackHolds)) });
        }

        /// <summary>His rack burns.</summary>
        internal bool RackBurns(Fighter f) => _racks.TryGetValue(f, out var r) && r.fuse > 0;

        void TickRacks()
        {
            if (_racks.Count == 0) return;
            _bearers.Clear();
            _bearers.AddRange(_racks.Keys);
            foreach (var f in _bearers)
            {
                var r = _racks[f];
                if (f == null || f.state == FState.KO || f.health <= 0f) { _racks.Remove(f); continue; }       // the fuse goes out with him
                if (r.gone || f.Pinned) continue;                                   // and holds its breath while a finisher has him
                if (r.fuse < 0)
                {
                    if (!r.due || Alight() >= MostAlight) continue;
                    r.fuse = RackFuse;
                    f.QueueForcedMove(f.moves.Ability(OrderPowderMoves.Alight));
                    EffectCues.Play(OrderPowderLook.Catches, OrderPowderLook.LoadOf(f), new CueArgs { owner = f, scale = 1f, seconds = RackFuse / 60f });
                    continue;
                }
                if (f.ForcedMove == null && !(f.state == FState.Attack && f.move.id == OrderPowderMoves.Alight) && !f.Busy) f.QueueForcedMove(f.moves.Ability(OrderPowderMoves.Alight));
                if (r.fuse > 1) { r.fuse--; continue; }
                GoesUp(f, r);
            }
        }

        /// <summary>All of it at once: wider and harder than one keg, and he is in the middle of it.</summary>
        void GoesUp(Fighter f, Rack r)
        {
            var w = new HitWindow
            {
                level = HitLevel.Unblockable, dmg = 1, stun = 40, kb = new Vector2(2.2f, 5.2f), heavy = true, knockdown = true, otg = true, hitstop = 10, shake = .4f, radius = .1f,
            };
            if (!f.HittableBy(w)) return;           // thrown or bound: a frame later then
            var at = OrderPowderLook.LoadOf(f);
            r.fuse = 0;
            r.gone = true;
            if (f.Thing is { } held) Drop(held);
            if (f.Sprites != null) f.DrawFrom(f.Sprites.Set.InStance("burst"));         // what is left of it on his back
            EffectCues.Play(OrderPowderLook.Blast, at, new CueArgs { owner = f, scale = RackRadius });
            GameFeel.Shake(.6f);
            GameFeel.Hitstop(8);
            Sound(at, "boss_akari_ring_burst", SfxKind.Thud, 1f);
            Blast(at, RackRadius, RackDamage, r.by != null ? r.by : f, "powder.rack.burst", f);
            f.ReceiveHit(new HitInfo
            {
                attacker = f, w = w, dmg = Mathf.CeilToInt(f.maxHealth) * 2, kb = new Vector2(w.kb.x * f.facing, w.kb.y), zone = HitZone.Body, contact = at,
                moveId = "powder.rack.burst", window = -1, origin = HitOrigin.Hazard,
            });
            Catches(at, RackRadius, null);
        }
    }
}
