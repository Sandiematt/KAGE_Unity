using System.Collections.Generic;
using UnityEngine;
using Kage.Rules;

namespace Kage
{
    /// <summary>
    /// The things of a road's arenas (SAN-339, docs/things-to-throw.md): where they lie, who carries one, what flies, bursts and burns, and when a new one comes.
    /// <see cref="FightContext.Things"/> holds it, and is null on every road without things: nothing of this runs there and no press means anything else than it did.
    /// <para>A thrown thing is a <see cref="Projectile"/> like any other, so it is guarded, parried and dodged as those are. What is its own is here: it counts by its speed, a parry
    /// or a blow of Kage's sends it back, and it breaks, lies there or burns on where it ends. <see cref="StretchSession"/> ticks it last thing in a frame.</para>
    /// <para>The one roll, which kind a place brings next, is on the stream "things".</para>
    /// </summary>
    public sealed partial class ArenaThings
    {
        /// <summary>A place that things come to.</summary>
        sealed class Spot
        {
            public StretchThing data;
            public int encounter, wait;
            public ArenaThing thing;
        }

        readonly FightContext _ctx;
        readonly StretchData _road;
        readonly Transform _root;
        readonly List<Spot> _spots = new();
        readonly List<ArenaThing> _all = new(), _tmp = new();
        readonly List<(Hazard fire, float y)> _fires = new();
        int _on = -1;               // the encounter that is on

        static ThingTuning T => Tuning.Get<ThingTuning>();
        bool Shown => !_ctx.Clock.Manual || Fighter.ShownByHand;

        /// <summary>Everything that is whole or still lies there in pieces.</summary>
        public IReadOnlyList<ArenaThing> All => _all;

        /// <summary>The things of <paramref name="road"/>, each at its place, or null for a road without any and without a foe who brings his own (ArenaThings.Powder.cs).</summary>
        public static ArenaThings Build(FightContext ctx, Transform parent, StretchData road)
        {
            bool powder = HasBearers(road);
            return road.HasThings || powder ? new ArenaThings(ctx, parent, road) { _powder = powder } : null;
        }

        ArenaThings(FightContext ctx, Transform parent, StretchData road)
        {
            (_ctx, _road) = (ctx, road);
            _root = new GameObject("Things").transform;
            _root.SetParent(parent, false);
            for (int e = 0; e < road.Encounters.Length; e++)
            {
                if (road.Encounters[e].Arena is not { } arena) continue;
                BuildSpouts(e, arena);
                foreach (var d in arena.Things)
                {
                    var spot = new Spot { data = d, encounter = e };
                    _spots.Add(spot);
                    if (Whole(e) < arena.MostThings) Fill(spot, falls: false);
                }
            }
        }

        /// <summary>The road is over: nobody holds anything, and all of it goes.</summary>
        public void Dispose()
        {
            EmptyHands();
            foreach (var f in _ctx.Fighters) if (f != null) f.Thing = null;
            if (_root != null) MeshKit.DestroySafe(_root.gameObject);
        }

        // ---------------------------------------------------------------- what there is

        int Whole(int encounter)
        {
            int n = 0;
            foreach (var g in _all) if (!g.Gone && g.Encounter == encounter) n++;
            return n;
        }

        ArenaThing Make(string kind, int encounter, Vector2 feet)
        {
            var g = new ArenaThing(kind, encounter) { Feet = feet };
            _all.Add(g);
            if (Shown) g.picture = ThingPicture.Make(g, _root);
            return g;
        }

        void Fill(Spot spot, bool falls)
        {
            var d = spot.data;
            string kind = d.Kinds.Length == 1 ? d.Kinds[0] : d.Kinds[_ctx.Random.Stream("things").Range(0, d.Kinds.Length)];
            float x = (float)d.X, y = (float)(d.On?.Top ?? 0.0), from = y;
            if (falls)
            {
                from = y + 3.2f;            // from the rafters, or from close under the next ledge
                if (_ctx.Floors != null) foreach (var l in _ctx.Floors.Ledges) if (l.Top > y + .1f && l.Under(x)) from = Mathf.Min(from, l.Top - .8f);
                from = Mathf.Max(from, y);
            }
            spot.thing = Make(kind, spot.encounter, new Vector2(x, from));
            spot.thing.still = !falls;
        }

        /// <summary>The nearest one he can take hold of from where he stands, or null.</summary>
        public ArenaThing Beside(Fighter f)
        {
            ArenaThing best = null;
            foreach (var g in _all) if (Reaches(f, g) && (best == null || Mathf.Abs(g.Feet.x - f.Pos.x) < Mathf.Abs(best.Feet.x - f.Pos.x))) best = g;
            return best;
        }

        internal bool Reaches(Fighter f, ArenaThing g) => g.Lies && Mathf.Abs(g.Feet.x - f.Pos.x) <= T.reach && Mathf.Abs(g.Feet.y - f.Pos.y) <= T.reachUp;

        /// <summary>The nearest one that lies on the floor <paramref name="f"/> stands on, inside the walls and no further than <paramref name="within"/>. For a foe's mind.</summary>
        internal ArenaThing OnHisFloor(Fighter f, float within)
        {
            ArenaThing best = null;
            foreach (var g in _all)
            {
                float d = Mathf.Abs(g.Feet.x - f.Pos.x);
                if (!g.Lies || g.Burns || d > within || Mathf.Abs(g.Feet.y - f.Floor) > .1f || g.Feet.x < _ctx.Bounds.Left || g.Feet.x > _ctx.Bounds.Right) continue;
                if (best == null || d < Mathf.Abs(best.Feet.x - f.Pos.x)) best = g;
            }
            return best;
        }

        // ---------------------------------------------------------------- hands

        internal void Take(Fighter f, ArenaThing g)
        {
            Unlink(g);
            Upright(g);
            (g.Holder, f.Thing) = (f, g);
            g.still = false;
            g.thrower = f;
            g.bounced = 0;
            f.throwAim = null;
            Sound(g.Feet, "throw_grab", SfxKind.Grab, .5f);
            Arm(g);
        }

        /// <summary>A foe who brings his own (<see cref="CharacterDef.ownThing"/>) has it in his hands.</summary>
        internal void Bring(Fighter f, string kind) => Take(f, Make(kind, Mathf.Max(0, _on), f.Pos));

        /// <summary>Its place is free, and waits for the next one.</summary>
        void Unlink(ArenaThing g)
        {
            foreach (var s in _spots) if (s.thing == g) (s.thing, s.wait) = (null, s.data.Again);
        }

        /// <summary>He sets it down before his feet.</summary>
        internal void PutDown(Fighter f)
        {
            if (f.Thing is { } g) LetGo(g, new Vector2(f.Pos.x + f.facing * .45f, f.Pos.y + .25f));
        }

        /// <summary>It falls out of his hands from where it was.</summary>
        void Drop(ArenaThing g)
        {
            var f = g.Holder;
            LetGo(g, f != null ? new Vector2(f.Pos.x + f.facing * .4f, f.Pos.y + .7f) : g.Feet);
        }

        void LetGo(ArenaThing g, Vector2 feet)
        {
            if (!ReferenceEquals(g.Holder, null)) (g.Holder.Thing, g.Holder.throwAim) = (null, null);
            g.Holder = null;
            g.still = false;
            g.fall = 0f;
            g.Feet = new Vector2(Mathf.Clamp(feet.x, _ctx.Bounds.Left, _ctx.Bounds.Right), feet.y);
        }

        /// <summary>Nobody carries anything any more: a gate has moved, or the road is over.</summary>
        public void EmptyHands()
        {
            foreach (var g in _all) if (!ReferenceEquals(g.Holder, null)) Drop(g);
        }

        // ---------------------------------------------------------------- flight

        /// <summary>The thing in <paramref name="f"/>'s hands leaves them by the throw <paramref name="how"/> (<see cref="Things"/>), at <paramref name="aim"/> if a foe has aimed it.</summary>
        internal void Throw(Fighter f, string how, Vector2? aim)
        {
            var g = f.Thing;
            var t = T;
            var k = g.Numbers;
            (f.Thing, g.Holder) = (null, null);
            var from = how == Things.ThrowUp ? Things.FromOverhead : how == Things.ThrowDown ? Things.FromBelow : Things.FromChest;
            float pull = -Physics2D.gravity.y * k.gravity;
            var v = aim ?? (how == Things.ThrowUp ? new Vector2(t.upDrift * f.facing, Mathf.Sqrt(2f * pull * t.throwsUp))
                : how == Things.ThrowDown ? new Vector2(t.downAhead * f.facing, -t.downSpeed) : new Vector2(k.speed * f.facing, k.up));
            if (g.Kind == RoadThing.Keg && g.fuse < 0) Light(g, t.fuse);
            Arm(g);
            g.bounced = 0;
            g.spent = g.Kind == RoadThing.Flamer;
            if (Mathf.Abs(v.x) > .1f) g.way = Mathf.Sign(v.x);
            Fly(g, f, f.Pos + new Vector2(from.x * f.facing, from.y + g.Height / 2f), v, how == Things.ThrowDown && f.Grounded ? f.FloorLedge : null);
            Sound(g.Centre, "proj_kunai_throw", SfxKind.Whoosh, .8f);
        }

        /// <param name="through">The ledge a throw downwards goes through: the one he stands on.</param>
        void Fly(ArenaThing g, Fighter by, Vector2 centre, Vector2 velocity, ArenaFloors.Ledge through)
        {
            var k = g.Numbers;
            Upright(g);
            (g.thrower, g.still, g.struck) = (by, false, false);
            g.Feet = centre - Vector2.up * (g.Height / 2f);
            var def = new ProjectileDef
            {
                id = "thing." + g.Kind, speed = Mathf.Abs(velocity.x), gravityScale = k.gravity, radius = k.radius, lifeFrames = 360, parryable = true,
                hit = new HitWindow
                {
                    level = HitLevel.Mid, dmg = k.damage, stun = k.stun, postureMul = k.posture, kb = new Vector2(k.pushX, k.pushY), radius = k.radius,
                    heavy = k.heavy, knockdown = k.heavy, hitstop = k.heavy ? 9 : 5, shake = k.heavy ? .3f : .14f,
                },
                steer = Steers, onHit = Meets, onEnd = Ends,
            };
            var p = Projectile.SpawnAimed(_ctx, by, def, centre, velocity);
            p.Tag = g;
            p.Through = through;
            g.Flight = p;
        }

        /// <summary>Before each frame of its flight: its blow by its speed, and Kage's blade in its way.</summary>
        void Steers(Projectile p)
        {
            if (p.Tag is not ArenaThing g || g.Flight != p) return;
            var t = T;
            var k = g.Numbers;
            if (p.Owner == null) p.Harmless = true;             // whoever threw it is off the road
            p.Def.hit.dmg = Mathf.Max(1, Mathf.RoundToInt(k.damage * Mathf.Clamp(p.Velocity.magnitude / new Vector2(k.speed, k.up).magnitude, t.slowShare, t.fastShare)));
            if (g.Kind == RoadThing.Flamer) g.spin = Mathf.Clamp(p.Velocity.y * 4f, -40f, 40f) * g.way;        // it flies mouth first
            else g.spin -= p.Velocity.x * 34f * Time.fixedDeltaTime;
            g.Feet = p.Position - Vector2.up * (g.Height / 2f);
            if (p.Owner != null && StruckBy(p.Position, k.radius, p.Owner.team) is { } by) SendBack(p, by);
        }

        /// <summary>The fighter of Kage's side whose blow passes through here on this frame. A foe sends a thing back by a parry, or when he is made to (<see cref="SendBack"/>).</summary>
        Fighter StruckBy(Vector2 at, float radius, int notOf)
        {
            foreach (var s in _ctx.Sweeps)
            {
                if (s.owner == null || s.owner.team != 0 || notOf == 0) continue;
                Vector2 way = s.to - s.from;
                float u = way.sqrMagnitude > 1e-8f ? Mathf.Clamp01(Vector2.Dot(at - s.from, way) / way.sqrMagnitude) : 0f, near = radius + s.radius;
                if ((s.from + way * u - at).sqrMagnitude <= near * near) return s.owner;
            }
            return null;
        }

        /// <summary>
        /// A thing in flight goes back the way it came, and is <paramref name="by"/>'s from now on: a parry does it, and a blow of Kage's. False when <paramref name="p"/> is no thing. The
        /// Mirror Guard's shield is one more caller (its ticket).
        /// </summary>
        internal bool SendBack(Projectile p, Fighter by)
        {
            if (p.Tag is not ArenaThing g || g.Flight != p || by == null) return false;
            var k = g.Numbers;
            float way = p.Owner != null && p.Owner != by && Mathf.Abs(p.Owner.Pos.x - p.Position.x) > .1f ? Mathf.Sign(p.Owner.Pos.x - p.Position.x) : by.facing;
            var at = p.Position;
            g.Flight = null;
            p.Kill();
            g.bounced = 0;
            g.way = way;
            Arm(g);
            Fly(g, by, at, new Vector2(way * k.speed * T.backFaster, Mathf.Max(k.up, 1.8f)), null);
            GameFeel.Hitstop(4);
            if (Shown) Vfx.I?.Glint(at, by.fxCore);
            Sound(at, "def_counter_catch", SfxKind.Counter, .7f);
            return true;
        }

        void Meets(Projectile p, IHittable target, HitResult result)
        {
            if (p.Tag is not ArenaThing g || g.Flight != p) return;
            if (result == HitResult.Parried && target is Fighter by && SendBack(p, by)) return;
            g.struck = true;
        }

        /// <summary>It has struck somebody, a wall or a floor.</summary>
        void Ends(Projectile p, Vector2 at)
        {
            if (p.Tag is not ArenaThing g || g.Flight != p) return;
            g.Flight = null;
            var b = _ctx.Bounds;
            g.spin = g.Kind == RoadThing.Flamer ? 0f : g.spin;
            float wall = StretchRoad.WallGap - p.Def.radius - .08f;
            bool walls = at.x < b.Left - wall || at.x > b.Right + wall;
            g.Feet = new Vector2(Mathf.Clamp(at.x, b.Left, b.Right), Mathf.Max(0f, at.y - p.Def.radius));
            g.fall = 0f;
            if (Bounces(g, p, at, walls)) return;
            if (walls && g.Kind == RoadThing.Flamer) g.way = at.x < (b.Left + b.Right) * .5f ? 1f : -1f;        // off the wall, and it breathes back into the arena
            // a crate stands where it lands, a keg and a bomb burn on where they fall, and the dragon's head breathes there; the other two break on anything
            if (g.Explodes || g.Kind == RoadThing.Flamer || (g.Kind == RoadThing.Crate && !g.struck && !walls)) { Sound(at, "kind_thud", SfxKind.Thud, .7f); return; }
            Break(g);
        }

        void Break(ArenaThing g)
        {
            Unlink(g);
            g.Gone = true;
            g.left = T.piecesLie;
            float floor = _ctx.Floors?.FloorUnder(g.Feet + Vector2.up * .1f) ?? 0f;
            if (g.Kind == RoadThing.Lantern && g.thrower != null) Burn(g.thrower, new Vector2(g.Feet.x, floor));
            if (g.picture != null) g.picture.Show(ArenaPropState.Broken);
            Sound(g.Feet, g.Kind == RoadThing.Crate ? "throw_slam" : "def_sword_break", SfxKind.Thud, g.Kind == RoadThing.Crate ? .8f : .55f);
            if (!Shown || Vfx.I == null) return;
            Vfx.I.Dust(g.Feet, g.Kind == RoadThing.Crate ? 1.1f : .7f, 0f);
            for (int i = -2; i <= 2; i++) Vfx.I.Puff(g.Centre, new Vector2(i * .7f, 1.4f - Mathf.Abs(i) * .3f), new Color(.75f, .6f, .42f), .12f, .35f);
        }

        // ---------------------------------------------------------------- the keg and the lantern

        void Light(ArenaThing g, int frames)
        {
            if (!g.Explodes || g.Gone || (g.fuse > 0 && g.fuse <= frames)) return;
            bool first = g.fuse < 0;
            if (first && g.picture != null) g.picture.Show(ArenaPropState.Burning);
            g.fuse = frames;
            g.whole = Mathf.Max(frames, first ? 0 : g.whole);
            if (first && Shown) Vfx.I?.FuseBurns(g, _ctx, g.Kind == RoadThing.Bomb ? T.bombRadius : T.burstRadius);
        }

        /// <summary>
        /// Everybody near it is struck, the thrower and his own side too. A guard holds against it, but who stands beside his own keg has none: that blow is
        /// credited to nobody else.
        /// </summary>
        void Burst(ArenaThing g)
        {
            var t = T;
            if (!ReferenceEquals(g.Holder, null)) Drop(g);
            if (g.Flight != null) { var p = g.Flight; g.Flight = null; p.Kill(); }
            Unlink(g);
            g.Gone = true;
            g.left = t.piecesLie;
            if (g.picture != null) g.picture.Show(ArenaPropState.Broken);
            var at = g.Centre;
            bool bomb = g.Kind == RoadThing.Bomb;
            float radius = bomb ? t.bombRadius : t.burstRadius;
            if (Shown) Vfx.I?.ArenaBlast(at, radius, _ctx.Floors?.FloorUnder(g.Feet + Vector2.up * .1f) ?? 0f);
            GameFeel.Shake(bomb ? .55f : .45f);
            GameFeel.Hitstop(6);
            Sound(at, "arena_bomb_blast", SfxKind.Thud, 1f);
            Blast(at, radius, bomb ? t.bombDamage : t.burstDamage, g.thrower, "thing." + g.Kind + ".burst", null);
            Catches(at, radius, g);
        }

        /// <summary>The blow of a burst, a keg's or a whole rack's, on everybody near it but <paramref name="except"/>.</summary>
        void Blast(Vector2 at, float radius, int damage, Fighter thrower, string moveId, Fighter except)
        {
            var t = T;
            foreach (var f in _ctx.Fighters.ToArray())
            {
                if (f == null || f == except || !f.isActiveAndEnabled || f.state == FState.KO) continue;
                var body = new Vector2(f.Pos.x, Mathf.Clamp(at.y, f.Pos.y + .1f, f.Pos.y + 1.6f));
                if ((body - at).magnitude > radius + .2f) continue;
                float away = Mathf.Abs(f.Pos.x - at.x) > .05f ? Mathf.Sign(f.Pos.x - at.x) : -f.facing;
                var by = thrower != null && thrower.team != f.team ? thrower : f;
                var w = new HitWindow
                {
                    level = by == f ? HitLevel.Unblockable : HitLevel.Mid, dmg = damage, stun = t.burstStun, postureMul = t.burstPosture,
                    kb = new Vector2(t.burstPushX, t.burstPushY), heavy = true, knockdown = true, hitstop = 9, shake = .3f, radius = .1f,
                };
                var info = new HitInfo
                {
                    attacker = by, w = w, dmg = DamageCalc.For(by == f ? null : by, f, w.dmg, false, false), kb = new Vector2(w.kb.x * away, w.kb.y),
                    zone = HitZone.Body, contact = body, moveId = moveId, window = -1, origin = HitOrigin.Hazard,
                };
                if (by != f) ExternalHit.Deliver(by, f, info, out _);
                else if (f.HittableBy(w)) f.ReceiveHit(info);
            }
        }

        /// <summary>What lies near a burst: another keg catches, the rest breaks. Where bearers are about a third one does not catch.</summary>
        void Catches(Vector2 at, float radius, ArenaThing burst)
        {
            foreach (var other in _all.ToArray())
            {
                if (other == burst || other.Gone || other.Holder != null || other.Flight != null || (other.Centre - at).magnitude > radius) continue;
                if (other.Kind == RoadThing.Bomb) { other.thrower = other.thrower != null ? other.thrower : burst?.thrower; Arm(other); other.fuse = Mathf.Min(other.fuse, 16); }       // one sets off the next
                else if (other.Kind != RoadThing.Keg) Break(other);
                else if (!_powder || other.Burns || Alight() < MostAlight) Light(other, 14);
            }
        }

        const string FireCue = "VFX_Kage_ThingFire";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Cues() => EffectCues.Register(FireCue, (Vector2 pos, in CueArgs a) => Vfx.I.Ring(pos + Vector2.up * .05f, .1f, .8f, .07f, new Color(1f, .62f, .22f), .3f, false, .25f));

        /// <summary>The lantern's oil on the floor: a <see cref="Hazard"/> that burns whoever of the other side stands in it, again and again.</summary>
        void Burn(Fighter by, Vector2 floor)
        {
            var t = T;
            const int Catches = 6;
            var burn = new HitWindow { level = HitLevel.Unblockable, dmg = t.burnDamage, stun = 9, keepsFeet = true, kb = new Vector2(.3f, 0f), hitstop = 0, shake = .03f };
            var def = new HazardDef
            {
                id = "thing.lantern.fire", telegraphFrames = Catches, strikeFrames = t.fireFrames, size = new Vector2(t.fireWidth, .5f), hit = burn, noHit = true, strikeCue = FireCue,
                touch = (h, f) =>
                {
                    if (h.Owner == null || (h.Age - Catches - 1) % Mathf.Max(1, t.burnEvery) != 0) return;
                    ExternalHit.Deliver(h.Owner, f, new HitInfo
                    {
                        attacker = h.Owner, w = burn, dmg = DamageCalc.For(h.Owner, f, burn.dmg, false, false), kb = new Vector2(f.Pos.x >= h.Centre.x ? burn.kb.x : -burn.kb.x, 0f),
                        zone = HitZone.Legs, contact = f.Pos + Vector2.up * .3f, moveId = h.Def.id, window = -1, origin = HitOrigin.Hazard,
                    }, out _);
                },
            };
            var fire = Hazard.Spawn(_ctx, by, def, floor);
            _fires.Add((fire, floor.y));
            if (Shown) Vfx.I?.FloorBurns(fire, t.fireWidth);
        }

        // ---------------------------------------------------------------- a frame

        /// <summary>
        /// Last thing in a frame. <paramref name="encounter"/>: the one that is on, or -1. Only there new things come: to a place that has been empty for its time, and while fewer than the
        /// arena's most are whole. With none left at all it is no more than <see cref="ThingTuning.soonest"/> frames.
        /// </summary>
        public void Tick(int encounter)
        {
            var t = T;
            _on = encounter;
            _tmp.Clear();
            _tmp.AddRange(_all);
            foreach (var g in _tmp)
            {
                if (g.Gone) { if (--g.left <= 0) { _all.Remove(g); if (g.picture != null) MeshKit.DestroySafe(g.picture.gameObject); continue; } }
                if (!ReferenceEquals(g.Holder, null))
                {
                    var f = g.Holder;
                    if (f == null || !f.MayHold) Drop(g);
                    else g.Feet = f.Pos + new Vector2(Things.Held.x * f.facing, Things.Held.y);
                }
                if (ReferenceEquals(g.Holder, null) && g.Flight == null) Settle(g);
                // he strikes it away: a keg before it goes off, and a bomb whether it ticks yet or not
                if (!g.Gone && g.Lies && (g.Burns || g.Kind == RoadThing.Bomb) && StruckBy(g.Centre, g.Numbers.radius, -1) is { } by)
                    {
                        Unlink(g);
                        g.bounced = 0;
                        Arm(g);
                        Fly(g, by, g.Centre + Vector2.up * .1f, new Vector2(g.Numbers.speed * T.backFaster * by.facing, g.Numbers.up), null);
                        GameFeel.Hitstop(4);
                    }
                Spews(g);
                if (!g.Gone && g.Burns)
                {
                    Ticks(g);
                    if (--g.fuse <= 0) Burst(g);
                    else if (Shown && g.fuse % 4 == 0) Vfx.I?.Spark(g.Centre + Vector2.up * (g.Height * .4f), new Vector2(0f, 1.2f), new Color(1f, .75f, .35f), .05f, .25f);
                }
                if (Shown && _ctx.Clock.Manual && g.picture != null) g.picture.Place();
            }

            for (int i = _fires.Count - 1; i >= 0; i--)
            {
                var (fire, y) = _fires[i];
                if (fire == null || !fire.Alive) { _fires.RemoveAt(i); continue; }
                float x = fire.Centre.x, half = t.fireWidth / 2f;
                if (_ctx.Floors != null && _ctx.Floors.FloorUnder(new Vector2(x, y + .05f)) < y - .1f) { fire.Kill(); continue; }      // its ledge is out from under it
                foreach (var g in _all) if (g.Lies && Mathf.Abs(g.Feet.x - x) < half && Mathf.Abs(g.Feet.y - y) < .2f && !g.Burns) Light(g, 60);
            }

            TickStreams();
            TickSpouts(encounter);
            TickRacks();
            if (encounter < 0 || _road.Encounters[encounter].Arena is not { } arena) return;
            int whole = Whole(encounter), most = arena.MostThings;
            foreach (var s in _spots)
            {
                if (s.encounter != encounter || s.thing != null) continue;
                if (whole == 0) s.wait = Mathf.Min(s.wait, t.soonest);
                if (s.wait > 0) { s.wait--; continue; }
                if (whole >= most || (s.data.On != null && Out(s.data.On.Id, encounter)) || Occupied(s)) continue;
                Fill(s, falls: true);
                whole++;
            }
        }

        bool Out(string ledge, int encounter)
        {
            foreach (var l in _ctx.Floors.Ledges) if (l.Encounter == encounter && l.Id == ledge) return l.Out;
            return false;
        }

        /// <summary>Something else lies there, or somebody stands there: it would come down on his head.</summary>
        bool Occupied(Spot s)
        {
            float x = (float)s.data.X, y = (float)(s.data.On?.Top ?? 0.0);
            foreach (var g in _all) if (!g.Gone && Mathf.Abs(g.Feet.x - x) < .6f && Mathf.Abs(g.Feet.y - y) < .8f) return true;
            foreach (var f in _ctx.Fighters) if (f != null && f.state != FState.KO && Mathf.Abs(f.Pos.x - x) < .7f && Mathf.Abs(f.Pos.y - y) < 1f) return true;
            return false;
        }

        /// <summary>It falls to the floor under it, and lies there until that floor goes.</summary>
        void Settle(ArenaThing g)
        {
            float floor = _ctx.Floors?.FloorUnder(g.Feet) ?? 0f, dt = Time.fixedDeltaTime;
            if (g.Feet.y <= floor + .005f)
            {
                if (!g.still && !g.Gone) { if (Shown) Vfx.I?.Dust(new Vector2(g.Feet.x, floor), .5f, 0f); Sound(g.Feet, "kind_thud", SfxKind.Thud, .4f); }
                g.Feet = new Vector2(g.Feet.x, floor);
                (g.still, g.fall, g.spin) = (true, 0f, 0f);
                return;
            }
            g.still = false;
            g.fall = Mathf.Min(12f, g.fall + 24f * dt);
            g.Feet = new Vector2(g.Feet.x, Mathf.Max(floor, g.Feet.y - g.fall * dt));
        }

        void Sound(Vector2 at, string key, SfxKind kind, float loud, float pitch = 1f)
        {
            if (Shown && Application.isPlaying) (_ctx.Audio ?? KageGame.I?.Audio)?.PlayAt(at, key, kind, loud, pitch);
        }
    }
}
