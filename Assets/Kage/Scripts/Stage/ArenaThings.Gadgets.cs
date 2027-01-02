using System.Collections.Generic;
using UnityEngine;
using Kage.Rules;

namespace Kage
{
    /// <summary>A stream of fire along a floor: it sputters, it comes out as far as it goes, it burns, and it goes out from the spout on.</summary>
    internal sealed class ArenaStream
    {
        public Vector2 mouth;
        public float way, length, high, floor;
        public int warns, burns, age;
        /// <summary>Whose it is: who threw the head it comes out of. Null for a spout of the arena's, which spares nobody.</summary>
        public Fighter by;
        public bool over;
        internal const int Opens = 9, Shuts = 18;
        /// <summary>0 to 1: how near it is, how much of its way it has come, and how much of it is gone again.</summary>
        public float Near => Mathf.Clamp01(age / (float)Mathf.Max(1, warns));
        public float Open => Mathf.Clamp01((age - warns) / (float)Opens);
        public float Shut => Mathf.Clamp01((age - warns - burns) / (float)Shuts);
        public bool Burns => age > warns && age < warns + burns + Shuts;
        internal readonly Dictionary<Fighter, int> burned = new();
    }

    /// <summary>
    /// The two gadgets of the checkpoints' arenas (docs/things-to-throw.md, "Bombs and flamethrowers"; the owner, 2027-01-02).
    /// <list type="bullet">
    /// <item><b>The bomb</b> ticks from the moment it is taken up, struck or caught in another's burst, and bursts when its time is up, wherever it is and whoever has it: in flight, in hands, at somebody's feet.
    /// Throwing it, striking it back and parrying it do not stop the clock. It bounces.</item>
    /// <item><b>The flamethrower</b> is a dragon's head of bronze. Thrown, it breathes fire the way it flew from where it comes to lie. And some stand in the arena and breathe by turns
    /// (<see cref="RoadSpout"/>): a stream of fire on the floor that burns Kage and his foes alike, lights what is in it, and is jumped, guarded or left.</item>
    /// </list>
    /// </summary>
    public sealed partial class ArenaThings
    {
        sealed class Spout
        {
            public StretchSpout data;
            public int encounter, wait;
            public ArenaStream stream;
            public Transform art;
        }

        readonly List<Spout> _spouts = new();
        readonly List<ArenaStream> _streams = new();

        /// <summary>What a stream strikes with. It keeps a man on his feet and pushes him out of it.</summary>
        static HitWindow Scald(bool guarded) => new()
        {
            level = guarded ? HitLevel.Mid : HitLevel.Unblockable, dmg = T.streamDamage, stun = 11, keepsFeet = true, kb = new Vector2(1.7f, 0f), hitstop = 0, shake = .05f, postureMul = .35f, radius = .1f,
        };

        /// <summary>The mouth of a dragon's head over the floor it stands on, metres, and ahead of its middle.</summary>
        internal const float MouthUp = .30f, MouthAhead = .34f;

        void BuildSpouts(int encounter, StretchArena arena)
        {
            foreach (var d in arena.Spouts)
            {
                var s = new Spout { data = d, encounter = encounter, wait = d.First };
                _spouts.Add(s);
                if (!Shown) continue;
                var (art, size) = ArenaPropArt.Build("spout", ArenaPropState.Whole, _root);
                art.localPosition = new Vector3((float)d.X - d.Way * MouthAhead, (float)(d.On?.Top ?? 0.0) + size.y / 2f, 0f);
                art.localScale = new Vector3(d.Way, 1f, 1f);
                s.art = art;
            }
        }

        // ---------------------------------------------------------------- the bomb
        /// <summary>It ticks now. Nothing stops it.</summary>
        void Arm(ArenaThing g)
        {
            if (g.Kind != RoadThing.Bomb || g.Gone || g.fuse > 0) return;
            Light(g, T.bombFuse);
            Sound(g.Centre, "arena_bomb_arm", SfxKind.Grab, .9f);
        }

        /// <summary>A second between two ticks at first, and less and less: how long it has is heard without looking.</summary>
        static int TickEvery(int fuse) => fuse > 120 ? 30 : fuse > 60 ? 15 : fuse > 24 ? 8 : 4;

        void Ticks(ArenaThing g)
        {
            if (g.Kind != RoadThing.Bomb || g.fuse <= 0) return;
            int every = TickEvery(g.fuse);
            if (g.fuse % every != 0) return;
            g.beat = _ctx.Clock.Frame;
            Sound(g.Centre, "arena_bomb_tick", SfxKind.Clang, Mathf.Lerp(1f, .7f, g.Left), 1f + .55f * (1f - g.Left));
        }

        /// <summary>It comes off a floor or a wall and goes on, lower each time. False: it lies there.</summary>
        bool Bounces(ArenaThing g, Projectile p, Vector2 at, bool wall)
        {
            if (g.Kind != RoadThing.Bomb || g.struck || g.bounced >= T.bombBounces || Mathf.Abs(p.Velocity.y) < 2.4f && !wall) return false;
            g.bounced++;
            var v = wall ? new Vector2(-p.Velocity.x * .45f, Mathf.Max(1.5f, p.Velocity.y * .5f)) : new Vector2(p.Velocity.x * .58f, Mathf.Min(5.5f, Mathf.Abs(p.Velocity.y) * .46f));
            int bounced = g.bounced;
            var by = g.thrower;
            Fly(g, by, at + Vector2.up * .04f + new Vector2(Mathf.Sign(v.x) * (wall ? .12f : 0f), 0f), v, null);
            g.bounced = bounced;
            Sound(at, "kind_thud", SfxKind.Thud, .55f, 1.25f);
            if (Shown) Vfx.I?.Dust(at, .4f, 0f);
            return true;
        }

        // ---------------------------------------------------------------- the streams
        ArenaStream Breathes(Vector2 mouth, float way, float floor, int warns, int burns, Fighter by)
        {
            var t = T;
            var s = new ArenaStream { mouth = mouth, way = way, floor = floor, length = Reaches(mouth, way, t.streamLength), high = t.streamHigh, warns = warns, burns = burns, by = by };
            _streams.Add(s);
            if (Shown) Vfx.I?.ArenaStreams(s, _ctx);
            Sound(mouth, "arena_flame_spark", SfxKind.Whoosh, .8f);
            return s;
        }

        /// <summary>As far as the wall, and not a hand further.</summary>
        float Reaches(Vector2 mouth, float way, float far) => Mathf.Clamp(way > 0f ? _ctx.Bounds.Right + .5f - mouth.x : mouth.x - _ctx.Bounds.Left + .5f, .6f, far);

        void TickStreams()
        {
            for (int i = _streams.Count - 1; i >= 0; i--)
            {
                var s = _streams[i];
                if (++s.age > s.warns + s.burns + ArenaStream.Shuts) { s.over = true; _streams.RemoveAt(i); continue; }
                if (s.age == s.warns + 1) Sound(s.mouth, "arena_flame_jet", SfxKind.Whoosh, 1f);
                if (!s.Burns) continue;
                float from = s.length * s.Shut, to = s.length * s.Open;
                if (to - from < .2f) continue;
                Scalds(s, from, to);
                // what lies in it catches or breaks
                for (int k = _all.Count - 1; k >= 0; k--)
                {
                    var g = _all[k];
                    if (!g.Lies || g.Burns || g.stream == s) continue;
                    float ahead = (g.Centre.x - s.mouth.x) * s.way;
                    if (ahead < from || ahead > to || Mathf.Abs(g.Feet.y - s.floor) > .3f) continue;
                    if (g.Explodes) { if (g.thrower == null) g.thrower = s.by; if (g.Kind == RoadThing.Bomb) { Arm(g); g.fuse = Mathf.Min(g.fuse, InFire); } else Light(g, InFire); }
                    else if (g.Kind == RoadThing.Lantern) { g.thrower = s.by; Break(g); }
                }
            }
        }

        /// <summary>Everybody who stands in it between two distances from its mouth. His own side is spared by the one who threw it; an arena's spares nobody.</summary>
        void Scalds(ArenaStream s, float from, float to)
        {
            int now = _ctx.Clock.Frame;
            foreach (var f in _ctx.Fighters.ToArray())
            {
                if (f == null || !f.isActiveAndEnabled || f.state == FState.KO || f.Vanished || s.by != null && s.by.team == f.team) continue;
                float ahead = (f.Pos.x - s.mouth.x) * s.way, high = Mathf.Lerp(.35f, s.high, Mathf.Clamp01(ahead / s.length));
                if (ahead < from - .2f || ahead > to + .15f || f.Pos.y > s.floor + high || f.Pos.y < s.floor - .4f) continue;
                if (s.burned.TryGetValue(f, out int at) && now < at) continue;
                var by = s.by != null ? s.by : f;
                var w = Scald(by != f || f.IsGuarding && f.facing * s.way < 0f);
                var info = new HitInfo
                {
                    attacker = by, w = w, dmg = DamageCalc.For(by == f ? null : by, f, w.dmg, false, false), kb = new Vector2(w.kb.x * s.way, 0f), zone = HitZone.Legs, contact = f.Pos + Vector2.up * .45f,
                    moveId = "thing.flamer.stream", window = -1, origin = HitOrigin.Hazard,
                };
                bool met = true;
                if (by != f) met = ExternalHit.Deliver(by, f, info, out _) != ExternalHit.Outcome.Missed;
                else if (w.level == HitLevel.Mid) { info.dmg = 1; if (f.HittableBy(w)) f.ReceiveHit(info); }        // his guard before him takes the most of it
                else if (f.HittableBy(w)) f.ReceiveHit(info);
                else met = false;
                if (met) s.burned[f] = now + T.streamEvery;
            }
        }

        /// <summary>A dragon's head that has come to lie breathes the way it flew, and is burnt out after it.</summary>
        void Spews(ArenaThing g)
        {
            if (g.Kind != RoadThing.Flamer || g.Gone || !g.still) return;
            if (g.stream != null)
            {
                if (g.stream.over) { g.stream = null; Break(g); }
                return;
            }
            if (!g.spent) return;
            float floor = _ctx.Floors?.FloorUnder(g.Feet + Vector2.up * .1f) ?? 0f;
            Unlink(g);
            g.stream = Breathes(new Vector2(g.Feet.x + g.way * MouthAhead, g.Feet.y + MouthUp), g.way, floor, T.thrownWarns, T.thrownBurns, g.thrower);
        }

        void TickSpouts(int encounter)
        {
            foreach (var s in _spouts)
            {
                if (s.encounter != encounter) { s.wait = Mathf.Max(s.wait, 60); continue; }
                if (s.stream != null) { if (s.stream.over) s.stream = null; continue; }
                if (--s.wait > 0) continue;
                s.wait = s.data.Every - T.streamWarns - T.streamBurns;
                float floor = (float)(s.data.On?.Top ?? 0.0);
                if (s.data.On != null && Out(s.data.On.Id, encounter)) continue;
                s.stream = Breathes(new Vector2((float)s.data.X, floor + MouthUp), s.data.Way, floor, T.streamWarns, T.streamBurns, null);
            }
        }
    }
}
