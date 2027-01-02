using System.Collections.Generic;
using UnityEngine;
using static Kage.CorruptedRemMoves;

namespace Kage
{
    /// <summary>
    /// Phase II: what crawls out of the deck when he calls it. The moves that call are here, the goblins themselves are <see cref="RemGoblin"/>, and his <see cref="RemMind"/> keeps them. Who cuts one is rid of it;
    /// who parries one has thrown it back into him, and that is the best answer to this whole phase.
    /// </summary>
    public static partial class RemAbilities
    {
        /// <summary>He calls none while this many are about, and there are never more than <see cref="MostGoblins"/>.</summary>
        internal const int EnoughGoblins = 3, MostGoblins = 4;
        /// <summary>Metres from Kage a goblin may be for him to come out of its back.</summary>
        internal const float BlinkWithin = 4f;
        /// <summary>Frames of <see cref="AriseAmbush"/>: the pool opens, and the hands are out of it from, to. And how long they hold him.</summary>
        internal const int SnareOpens = 20, SnareFrom = 46, SnareTo = 54, SnareFor = 34;

        static partial void RegisterGoblins()
        {
            // what he calls comes later than the move is over: that it has touched nobody is no miss
            void Later(AbilityDef a, float weight, System.Func<Fighter, bool> may = null) => (a.landsLater, a.weight, a.mayStart) = (true, weight, may);

            Later(Art(Arise, Pack(), 24, 9, 1.2f, 9f, 1f, (f, _) => Goblins(f) < EnoughGoblins), 1.5f);
            Later(Art(Arise, Surge(), 30, 18, 1.5f, 9f, 1f, (f, _) => Goblins(f) < 2), 1.15f);
            Later(Art(Arise, Snare(), 20, 9, 1f, 8f, 1f, (_, k) => k.Grounded), 1f, f => RemMind.Of(f).Open(SnareFrom, SnareTo));
            Art(Arise, OutOfTheShadow(), 26, 7, 1f, 9f, 1f, (f, _) => RemMind.Peek(f)?.Carrier() != null).weight = 1.5f;
        }

        static int Goblins(Fighter f) => RemMind.Peek(f)?.Alive ?? 0;
        static bool UnderHalf(Fighter f) => f.maxHealth > 0f && f.health < f.maxHealth * ThirdBelow;

        // ================================================================ Arise
        /// <summary>Arise: Pack. His hand comes up as if it lifted them: one before him, one behind Kage, and under half of his health a third.</summary>
        static MoveDef Pack() => new MoveDef(AriseWave, "Arise: Pack", 78)
            .Key(10, Hands(Deep(), .44f, .52f, -.20f, .80f), Ease.OutQuad).Key(20, Hands(Deep(), .46f, .48f, -.20f, .78f)).Key(24, Hands(Tall(), .52f, 1.34f, -.30f, 1.06f), Ease.OutExpo).Key(48, Hands(Tall(), .48f, 1.52f, -.30f, 1.10f))
            .Key(60, Hands(Wide(), .70f, 1.36f, -.24f, .90f), Ease.OutExpo).Key(68, Hands(Wide(), .68f, 1.34f, -.24f, .90f)).Key(78, Stands(Arise), Ease.InOutQuad)
            .Step(1, TurnsToHim).Mark(24, RemCues.PackCalls)
            .Step(28, f => Calls(f, f.Pos.x + f.facing * 1.15f)).Step(38, f => Calls(f, BehindKage(f, 1.9f)))
            .Step(48, f => { if (UnderHalf(f)) Calls(f, f.Pos.x + f.facing * 2.2f); })
            .Gust(24, new Vector2(0f, 9f), .24f);

        /// <summary>Arise: Swarm Surge. Four of them, one after another, now on this side of Kage and now on the other.</summary>
        static MoveDef Surge() => new MoveDef(AriseStampede, "Arise: Swarm Surge", 96)
            .Key(14, Hands(Tall(), .58f, 1.42f, -.58f, 1.40f), Ease.OutQuad).Key(26, Hands(Tall().Chest(13f), .54f, 1.56f, -.60f, 1.52f)).Key(30, Hands(Driven(), .64f, 1.10f, .58f, 1.20f), Ease.OutExpo)
            .Key(40, Hands(Driven(), .62f, 1.04f, .56f, 1.14f)).Key(44, Hands(Driven(), .66f, 1.26f, .40f, 1.00f), Ease.OutExpo).Key(58, Hands(Driven(), .50f, 1.02f, .66f, 1.28f), Ease.OutExpo).Key(72, Hands(Deep(), .66f, .92f, .60f, .98f), Ease.OutExpo)
            .Key(82, Hands(Deep(), .62f, .88f, .56f, .94f)).Key(96, Stands(Arise), Ease.InOutQuad)
            .Step(1, TurnsToHim).Mark(30, RemCues.PackCalls).Mark(44, RemCues.PackCalls).Mark(58, RemCues.PackCalls).Mark(72, RemCues.PackCalls)
            .Step(30, f => Calls(f, BeforeKage(f, 2.5f))).Step(44, f => Calls(f, BehindKage(f, 2.1f))).Step(58, f => Calls(f, BeforeKage(f, 3.1f))).Step(72, f => Calls(f, BehindKage(f, 2.8f)))
            .Gust(30, new Vector2(8f, 2f), .24f);

        static void Calls(Fighter f, float x) => RemMind.Of(f)?.Calls(x);
        static float Side(Fighter f) => f.opponent != null && Mathf.Abs(f.opponent.Pos.x - f.Pos.x) > .05f ? Mathf.Sign(f.opponent.Pos.x - f.Pos.x) : f.facing;
        /// <summary>A place on the far side of Kage, seen from him, and one on the near side. Where a wall is in the way, the other.</summary>
        static float BehindKage(Fighter f, float away) => About(f, away, Side(f));
        static float BeforeKage(Fighter f, float away) => About(f, away, -Side(f));
        static float About(Fighter f, float away, float side)
        {
            float k = (f.opponent ?? f).Pos.x, x = Standing(f, k + side * away);
            return Mathf.Abs(x - k) >= 1.1f ? x : Standing(f, k - side * away);
        }

        // ================================================================ Arise: Snare
        /// <summary>
        /// The pool, and the hands out of it. It stays where Kage stood when the foot came down. Nothing stops it, so it is magenta; but whoever is off the deck, or in a roll, or has walked on is not held, and the
        /// hands can be cut as they come (<see cref="RemSnare"/>).
        /// </summary>
        static readonly HazardDef Hands_ = new()
        {
            id = "rem.ariseAmbush.hands", telegraphFrames = SnareFrom - SnareOpens, withMove = true, endsWithMove = true, strikeFrames = SnareTo - SnareFrom + 1, size = new Vector2(1.10f, .35f),
            telegraphCue = RemCues.SnarePool, strikeCue = RemCues.SnareHands,
            hit = new HitWindow { level = HitLevel.Unblockable, dmg = 3, stun = SnareFor, trueStun = true, keepsFeet = true, hitstop = 4, shake = .10f },
            canHit = (_, t) => t is Fighter { Grounded: true },
            onHit = (h, t, r) => { if (r == HitResult.Hit && t is Fighter k) Shows(h.Owner, RemCues.SnareHolds, k.Pos, SnareFor / 60f, h.Def.size, k.transform); },
        };

        static MoveDef Snare() => new MoveDef(AriseAmbush, "Arise: Snare", 64)
            .Key(8, Hands(Leaning().LegN(74f, -92f, 10f), -.26f, 1.16f, .30f, 1.10f), Ease.OutQuad).Key(16, Hands(Leaning().LegN(80f, -96f, 10f), -.30f, 1.20f, .30f, 1.12f)).Key(20, Hands(Deep(), .40f, .56f, -.20f, .70f), Ease.OutExpo)
            .Key(38, Hands(Deep(), .42f, .46f, -.20f, .66f)).Key(46, Hands(Wide(), .52f, 1.24f, -.24f, .90f), Ease.OutExpo).Key(54, Hands(Wide(), .50f, 1.28f, -.24f, .90f)).Key(64, Stands(Arise), Ease.InOutQuad)
            .Step(1, TurnsToHim).Step(1, f => RemMind.Of(f)?.Plans(SnareFrom, SnareTo))
            .HazardOnTarget(SnareOpens, Hands_).Step(SnareOpens + 1, f => RemMind.Of(f)?.Snares(Hands_))
            .Mark(SnareOpens, RemCues.SnareStamps).Fx(SnareOpens, SnareOpens, FxKind.Dust);

        // ================================================================ out of a goblin's back
        /// <summary>Out of the Shadow: he sinks where he stands, and a goblin near Kage that has flickered pale since then splits open down its back.</summary>
        static MoveDef OutOfTheShadow() => new MoveDef(GoblinBlink, "Out of the Shadow", 78)
            .Key(6, Hands(Deep(), .20f, .40f, -.16f, .44f), Ease.OutQuad).Key(14, Hands(Fours(), .24f, .10f, -.10f, .12f), Ease.InQuad).Key(26, Hands(Fours(), .10f, .30f, -.14f, .30f)).Key(32, Hands(Coiled(), -.56f, 1.30f, .16f, 1.00f), Ease.OutExpo)
            .Key(37, Hands(Coiled(), -.60f, 1.34f, .16f, 1.00f)).Key(40, Claw(Driven(), .66f, 1.15f), Ease.OutExpo).Key(48, Claw(Driven().Chest(-28f), .58f, .96f)).Key(78, Stands(Arise), Ease.InOutQuad)
            .Rend(40, 45, HitLevel.Mid, 11, 1.75f, 1.15f, posture: 1.4f)
            .Vanish(14, 25).Invuln(10, 27).NoPush(8, 30)
            .Step(5, f => RemMind.Of(f)?.Takes()).Step(26, f => RemMind.Of(f)?.ComesOut())
            .Mark(6, RemCues.ShadowSinks).Gust(40, new Vector2(9f, 1f), .2f);
    }

    /// <summary>What a goblin is doing. In the pool nothing touches it; turned aside it is Kage's.</summary>
    internal enum GoblinState { None, Pool, Rises, Crawls, Signs, Leaps, Tumbles, Clings, Turned }

    /// <summary>All of a goblin that is drawn (Vfx.RemGoblins.cs), by value: what is left of one that is gone goes on without it, and its place is free at once.</summary>
    internal struct GoblinLook
    {
        public GoblinState state;
        /// <summary>Frames it has been in this state, frames its pool takes, steps it has made, and what makes it unlike the others.</summary>
        public int age, pool, stride, seed;
        /// <summary>On the deck between its hands and feet; in the air its middle.</summary>
        public Vector2 at;
        /// <summary>Metres a second; of one that was cut, the way the blade went.</summary>
        public Vector2 way;
        public float face, floor;
        /// <summary>Where its pool is.</summary>
        public float well;
        /// <summary>He is about to come out of its back. It is near enough, and waits for its turn.</summary>
        public bool taken, waits;
    }

    /// <summary>
    /// One of the four goblins. A plain object with two hurt circles and no component of its own, made once and used again. It counts its own frames, so a hit-stop holds it and a slowed world slows it.
    /// </summary>
    internal sealed class RemGoblin : IHittable
    {
        internal const int Pool = 18, Rise = 14, Sign = 16, LeapFor = 20, ClingFor = 20, TumbleFor = 26;
        /// <summary>Metres a second it crawls, leaps, and is thrown back with. Metres from Kage it crouches at.</summary>
        internal const float CrawlSpeed = 3.4f, LeapSpeed = 8.5f, BackSpeed = 15f, LeapFrom = 1.9f;
        /// <summary>What one costs him that Kage has thrown back: damage before every multiplier, and the share of his guard. And what a cut one gives Kage: hundredths of his rage, and the share of his own guard.</summary>
        internal const int BackDamage = 14, BackStagger = 26, CutStop = 5, ParryStop = 9;
        internal const float BackPosture = .22f, CutRage = 4f, CutPosture = .03f;
        /// <summary>Frames until one that never came to leap sinks again, and one thrown back that never found him.</summary>
        const int Lives = 900, Seeks = 240;
        const float Radius = .20f, Dt = 1f / 60f, Falls = 9f;
        /// <summary>It moves on threes: this much of an even step on each, nothing for two of them, and then all at once.</summary>
        static readonly float[] Jerks = { 1f, .6f, 1.1f, .3f, 0f, 0f, 3.6f, 1.4f };

        static readonly HitWindow Bite = new() { dmg = 4, level = HitLevel.Mid, kb = new Vector2(.6f, 0f), stun = 16, trueStun = true, keepsFeet = true, hitstop = 4, shake = .08f, strikeVector = StrikeVector.Thrust };
        static readonly HitWindow Back = new() { dmg = BackDamage, level = HitLevel.Unblockable, kb = new Vector2(2.6f, .4f), stun = 30, hitstop = 9, shake = .30f, heavy = true, postureMul = 0f };
        static readonly List<(Vector2 from, Vector2 to)> Way = new(1);

        internal GoblinLook look;
        readonly RemMind _mind;
        readonly Fighter _rem;
        readonly GameObject _go;
        readonly Transform _low, _high;
        int _lived, _strikes, _misses;
        bool _met;
        Vector2 _hold;

        internal RemGoblin(RemMind mind, Fighter rem, int index)
        {
            (_mind, _rem) = (mind, rem);
            _go = new GameObject("RemGoblin" + index);
            _go.transform.SetParent(rem.transform.parent, false);
            Hurtbox.AddCarrier(_go);
            // taller than it is drawn: Kage's jab is at 1.27 m and .7 m in front of him, over what crawls, and he would swear that it had met it
            _low = Hurtbox.Add(_go.transform, new Vector2(0f, .28f), .30f, HitZone.Body, 0, this).transform;
            _high = Hurtbox.Add(_go.transform, new Vector2(.10f, 1f), .42f, HitZone.Body, 1, this).transform;
            _go.SetActive(false);
        }

        internal bool Gone => look.state == GoblinState.None;
        /// <summary>It is his still, and may yet do something.</summary>
        internal bool Alive => look.state is not (GoblinState.None or GoblinState.Turned or GoblinState.Clings);
        /// <summary>Out of the pool, and not in the air.</summary>
        internal bool Afoot => look.state is GoblinState.Rises or GoblinState.Crawls or GoblinState.Signs or GoblinState.Tumbles;
        bool InTheAir => look.state is GoblinState.Leaps or GoblinState.Tumbles or GoblinState.Clings or GoblinState.Turned;
        Fighter Kage => _rem.opponent;
        Vector2 Middle => InTheAir ? look.at : look.at + new Vector2(0f, .30f);

        // ---------------------------------------------------------------- it comes and goes
        internal void Comes(float x, int pool, int seed)
        {
            look = new GoblinLook { pool = pool, seed = seed, at = new Vector2(x, _rem.Floor), floor = _rem.Floor, well = x, face = Kage != null && Kage.Pos.x < x ? -1f : 1f };
            (_lived, _misses, _met) = (0, 0, false);
            _go.SetActive(true);
            To(GoblinState.Pool);
            Place();
            RemAbilities.Shows(_rem, RemCues.GoblinPool, look.at, pool / 60f);
        }

        /// <summary>It is no more, and this is what is seen of it (null: nothing).</summary>
        internal void Ends(string cue = null)
        {
            if (Gone) return;
            _mind.Unbooks(this);
            _mind.Last = look;
            Vector2 at = Middle;
            look.state = GoblinState.None;
            look.taken = false;
            if (_go != null) _go.SetActive(false);
            if (cue != null) RemAbilities.Shows(_rem, cue, at);
        }

        void To(GoblinState state) => (look.state, look.age, look.waits) = (state, 0, false);

        void Place()
        {
            if (_go == null) return;
            Vector2 p = InTheAir ? look.at - new Vector2(0f, .28f) : look.at;
            _go.transform.position = p;
            // in the air the two of them lie on one another, and it can be met as soon as its head is out of the deck
            float up = InTheAir ? .36f : look.state == GoblinState.Rises ? Mathf.Lerp(.30f, 1f, look.age / 6f) : 1f;
            _high.localPosition = new Vector3(.10f * look.face, up, 0f);
        }

        // ---------------------------------------------------------------- a frame of it
        internal void Tick()
        {
            if (Gone || _rem.ctx == null || Kage == null) return;
            // thrown back it is Kage's: a world he has slowed does not slow it
            if (!_rem.ctx.Clock.Advances(look.state == GoblinState.Turned ? Kage : _rem)) return;
            look.age++;
            _lived++;
            switch (look.state)
            {
                case GoblinState.Pool:
                    if (look.age < look.pool) break;
                    To(GoblinState.Rises);
                    RemAbilities.Shows(_rem, RemCues.GoblinRises, look.at);
                    break;
                case GoblinState.Rises:
                    if (look.age >= Rise) To(GoblinState.Crawls);
                    break;
                case GoblinState.Crawls: Crawls(); break;
                case GoblinState.Signs:
                    if (!_mind.MayLeap) { _mind.Unbooks(this); To(GoblinState.Crawls); break; }
                    if (Mathf.Abs(Kage.Pos.x - look.at.x) > .1f) look.face = Mathf.Sign(Kage.Pos.x - look.at.x);
                    if (look.age >= Sign) Leaps();
                    break;
                case GoblinState.Leaps: Flies(); break;
                case GoblinState.Tumbles:
                    look.way = new Vector2(look.way.x * .90f, look.way.y - 22f * Dt);
                    look.at += look.way * Dt;
                    if (look.at.y < look.floor + .22f) (look.at.y, look.way.y) = (look.floor + .22f, 0f);
                    look.at.x = RemAbilities.Standing(_rem, look.at.x);
                    if (look.age < TumbleFor) break;
                    if (_misses > 1) { Ends(RemCues.GoblinFades); return; }
                    look.at.y = look.floor;
                    To(GoblinState.Crawls);
                    break;
                case GoblinState.Clings:
                    look.at = Kage.Pos + _hold;
                    if (look.age >= ClingFor) { Ends(RemCues.GoblinFades); return; }
                    break;
                case GoblinState.Turned: FliesBack(); break;
            }
            if (!Gone) Place();
        }

        void Crawls()
        {
            if (_lived > Lives && !look.taken) { Ends(RemCues.GoblinFades); return; }
            float to = Kage.Pos.x - look.at.x, off = Mathf.Abs(to);
            int beat = look.stride / 3 % Jerks.Length, third = look.stride % 3;
            if (third == 0 && off > .15f) look.face = Mathf.Sign(to);
            look.waits = off <= (look.taken ? 1.4f : LeapFrom);
            if (look.waits)
            {
                if (!look.taken) Crouches(off);
                // it has to wait for its turn: the hands and the head go on, and it stays where it is
                look.stride++;
                return;
            }
            look.stride++;
            float even = CrawlSpeed * Dt * Jerks[beat];
            float step = Jerks[beat] > 2f ? even : third == 0 ? even * 3f : 0f;
            if (_mind.InItsWay(this, look.at.x + look.face * step)) return;
            look.at.x = RemAbilities.Standing(_rem, look.at.x + look.face * step);
        }

        /// <summary>The pale star, if there is a frame on which it may strike and Kage could do something about it.</summary>
        void Crouches(float off)
        {
            if (!_mind.MayLeap) return;
            int flight = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(.2f, off - .30f) / LeapSpeed * 60f), 5, LeapFor), at = _mind.Frame + Sign + flight;
            if (!_mind.Free(at, this)) return;
            _mind.Unbooks(this);
            _mind.Books(at, this);
            _strikes = at;
            To(GoblinState.Signs);
            RemAbilities.Shows(_rem, RemCues.GoblinSigns, look.at + new Vector2(0f, .5f));
        }

        /// <summary>At where his chest is now, as fast as it must be to be there on the frame it has said.</summary>
        void Leaps()
        {
            float off = Mathf.Max(.2f, Mathf.Abs(Kage.Pos.x - look.at.x) - .30f);
            float speed = Mathf.Clamp(off / Mathf.Max(5, _strikes - _mind.Frame) * 60f, 6.5f, 10.5f), t = Mathf.Min(off / speed, LeapFor * Dt);
            To(GoblinState.Leaps);
            look.at += new Vector2(0f, .32f);
            look.way = new Vector2(look.face * speed, Mathf.Clamp((look.floor + 1.18f - look.at.y) / t + .5f * Falls * t, 1f, 7.5f));
            _met = false;
            RemAbilities.Shows(_rem, RemCues.GoblinLeaps, look.at);
        }

        void Flies()
        {
            Vector2 from = look.at;
            look.way.y -= Falls * Dt;
            look.at += look.way * Dt;
            if (!_met && Touches(Kage, from, out var zone, out var at))
            {
                Bites(zone, at);
                if (look.state != GoblinState.Leaps) return;
            }
            bool past = (look.at.x - Kage.Pos.x) * look.face > .5f;
            if (look.age < LeapFor && !past && look.at.y > look.floor + .2f) return;
            _mind.Unbooks(this);
            _misses++;
            To(GoblinState.Tumbles);
        }

        bool Touches(Fighter him, Vector2 from, out HitZone zone, out Vector2 at)
        {
            Hurtbox.SyncAll();
            Way.Clear();
            Way.Add((from, look.at));
            return ExternalHit.FindContact(ExternalHit.PhysicsOf(_rem.ctx), him, Way, Radius, out zone, out at);
        }

        /// <summary>Its teeth, as something thrown that can be parried: the parry is the game's own, and staggers nobody but it.</summary>
        void Bites(HitZone zone, Vector2 at)
        {
            Vector2 d = look.way.normalized;
            var info = new HitInfo
            {
                attacker = _rem, w = Bite, dmg = DamageCalc.For(_rem, Kage, Bite.dmg, false, false), kb = new Vector2(Bite.kb.x * look.face, 0f), zone = zone, contact = at, moveId = "rem.goblin", window = -1,
                origin = HitOrigin.Projectile, parryable = true, strikeVector = StrikeVector.Thrust, hasStrikeGeometry = true, strikePoint = HitPoint.Fist, strikeBase = look.at - d * .34f, strikeTip = look.at + d * .30f,
                swingDir = d, strikeTime = -1f,
            };
            var outcome = ExternalHit.Deliver(_rem, Kage, info, out var result);
            if (outcome == ExternalHit.Outcome.Missed || Gone) return;
            _met = true;
            if (outcome == ExternalHit.Outcome.Dodged) return;
            _mind.Unbooks(this);
            switch (result)
            {
                case HitResult.Parried or HitResult.Countered: Turns(); break;
                case HitResult.Blocked: Ends(RemCues.GoblinGuarded); break;
                default:
                    _hold = new Vector2(Mathf.Clamp(look.at.x - Kage.Pos.x, -.24f, .24f), Mathf.Clamp(look.at.y - Kage.Pos.y, .95f, 1.35f));
                    To(GoblinState.Clings);
                    RemAbilities.Shows(_rem, RemCues.GoblinBites, at);
                    break;
            }
        }

        // ---------------------------------------------------------------- thrown back
        void Turns()
        {
            // to where he is, and not to where it came from: one that leaps from behind Kage goes past him
            look.face = Mathf.Abs(_rem.Pos.x - look.at.x) > .05f ? Mathf.Sign(_rem.Pos.x - look.at.x) : -look.face;
            look.way = new Vector2(look.face, .30f).normalized * BackSpeed;
            To(GoblinState.Turned);
            GameFeel.Hitstop(ParryStop);
            RemAbilities.Shows(_rem, RemCues.GoblinTurned, look.at);
        }

        /// <summary>After him wherever he goes. While nothing touches him, or he is not there, it goes round the place.</summary>
        void FliesBack()
        {
            if (look.age > Seeks) { Ends(RemCues.GoblinFades); return; }
            Vector2 from = look.at, to = _rem.Pos + new Vector2(0f, 1.20f) - look.at;
            bool open = !_rem.Vanished && _rem.HittableBy(Back);
            Vector2 want = open || to.magnitude > 1.5f ? to.normalized : new Vector2(-to.y, to.x).normalized;
            look.way = KMath.Dir(Mathf.MoveTowardsAngle(KMath.Ang(look.way), KMath.Ang(want), 9f + 1.5f * look.age)) * BackSpeed;
            look.at += look.way * Dt;
            look.at.y = Mathf.Max(look.at.y, look.floor + .22f);
            if (Mathf.Abs(look.way.x) > .5f) look.face = Mathf.Sign(look.way.x);
            if (open && Touches(_rem, from, out var zone, out var at)) Bursts(zone, at);
        }

        void Bursts(HitZone zone, Vector2 at)
        {
            var kage = Kage;
            float side = look.way.x >= 0f ? 1f : -1f;
            var info = new HitInfo
            {
                attacker = kage, w = Back, dmg = DamageCalc.For(kage, _rem, Back.dmg, false, false), kb = new Vector2(Back.kb.x * side, Back.kb.y), zone = zone, contact = at, moveId = "rem.goblin.turned", window = -1,
                origin = HitOrigin.Projectile, swingDir = look.way.normalized, strikeTime = -1f,
            };
            if (ExternalHit.Deliver(kage, _rem, info, out _) == ExternalHit.Outcome.Missed) return;
            // it may have been the last of him, and then the goblins are gone already
            if (_rem.state != FState.KO && _rem.health > 0f)
            {
                if (_rem.IsAttacking && !RemAbilities.Plays(_rem, RemAbilities.AriseEntry) && !RemAbilities.InTenfold(_rem)) _rem.Stagger(BackStagger);
                _rem.AddPosture(_rem.PostureMax * BackPosture, kage, info.moveId);
                _rem.FlushGuardBreak();
            }
            if (!Gone) Ends(RemCues.GoblinBursts);
        }

        // ---------------------------------------------------------------- cut
        public bool HittableBy(HitWindow w) => look.state is not (GoblinState.None or GoblinState.Pool or GoblinState.Turned);

        public bool Overlap(Vector2 p, float r, HitWindow w, out HitZone zone, out Vector2 contact)
        {
            (zone, contact) = (HitZone.Body, Middle);
            return HittableBy(w) && (p - Middle).magnitude < r + .32f;
        }

        /// <summary>Whatever blow of Kage's touches it cuts it in two. His own blows, bolts and pools go over it.</summary>
        public HitResult ReceiveHit(HitInfo info)
        {
            var by = info.attacker;
            if (!HittableBy(info.w) || by == null || by.team == _rem.team) return HitResult.Whiff;
            // a blow that lands gives him rage by itself: take that off, so that what he has of it in the end is what a goblin is worth
            var t = Tuning.Get<CombatTuning>();
            by.meter += (CutRage - t.rageDealtBase - info.dmg * t.rageDealtPerDamage) * by.RageMul;
            by.EasePosture(by.PostureMax * CutPosture);
            GameFeel.Hitstop(CutStop);
            if (!InTheAir) look.at.y = look.floor;
            look.way = info.swingDir.sqrMagnitude > 1e-4f ? info.swingDir.normalized : new Vector2(by.facing, -.3f).normalized;
            Ends(RemCues.GoblinCut);
            return HitResult.Hit;
        }
    }

    /// <summary>The hands of <see cref="RemAbilities.AriseAmbush"/> as something that can be cut, from a dozen frames before they close.</summary>
    internal sealed class RemSnare : IHittable
    {
        const int Early = 12;
        readonly Fighter _rem;
        readonly GameObject _go;
        Hazard _pool;

        internal RemSnare(Fighter rem)
        {
            _rem = rem;
            _go = new GameObject("RemSnare");
            _go.transform.SetParent(rem.transform.parent, false);
            Hurtbox.AddCarrier(_go);
            // as tall as his jab goes, like the goblins
            Hurtbox.Add(_go.transform, new Vector2(-.34f, .86f), .52f, HitZone.Body, 0, this);
            Hurtbox.Add(_go.transform, new Vector2(.34f, .86f), .52f, HitZone.Body, 1, this);
            _go.SetActive(false);
        }

        internal void Of(Hazard pool) => _pool = pool;
        internal bool There => _go != null && _go.activeSelf;
        internal void Tick()
        {
            bool there = _pool != null && _pool.Alive && _pool.Age >= _pool.TelegraphFrames - Early;
            if (there) _go.transform.position = _pool.transform.position;
            if (_go != null && _go.activeSelf != there) _go.SetActive(there);
            if (_pool == null || !_pool.Alive) _pool = null;
        }

        public bool HittableBy(HitWindow w) => _pool != null && _pool.Alive;
        public bool Overlap(Vector2 p, float r, HitWindow w, out HitZone zone, out Vector2 contact)
        {
            zone = HitZone.Body;
            contact = _go.transform.position + Vector3.up * .3f;
            return HittableBy(w) && (p - contact).magnitude < r + .5f;
        }
        public HitResult ReceiveHit(HitInfo info)
        {
            if (!HittableBy(info.w) || info.attacker == null || info.attacker.team == _rem.team) return HitResult.Whiff;
            var at = (Vector2)_pool.transform.position;
            _pool.Kill();
            _pool = null;
            GameFeel.Hitstop(RemGoblin.CutStop);
            RemAbilities.Shows(_rem, RemCues.SnareCut, at);
            return HitResult.Hit;
        }
    }

    public sealed partial class RemMind
    {
        RemGoblin[] _goblins;
        RemSnare _snare;
        RemGoblin _carrier;
        MoveDef _plan;
        int _called;

        /// <summary>The one that has just gone, for what is drawn of its end.</summary>
        internal GoblinLook Last;
        internal int Frame => Now;
        /// <summary>The four, gone or not; null before the second phase.</summary>
        internal RemGoblin[] Pack => _goblins;
        /// <summary>How many of them may still do something.</summary>
        internal int Alive
        {
            get
            {
                int n = 0;
                if (_goblins != null) foreach (var g in _goblins) if (g.Alive) n++;
                return n;
            }
        }

        /// <summary>One of them is this near to Kage, in its leap or on the deck, or the hands of the snare are there: for whoever shows the fight (RemPhasesReview).</summary>
        public bool Nears(bool leaps, float metres)
        {
            if (_goblins == null || Kage == null) return false;
            foreach (var g in _goblins) if ((leaps ? g.look.state == GoblinState.Leaps : g.Afoot) && Mathf.Abs(g.look.at.x - Kage.Pos.x) < metres) return true;
            return !leaps && _snare.There;
        }

        /// <summary>A goblin may crouch: Kage can answer, and he neither holds him nor is still rising.</summary>
        internal bool MayLeap => Kage != null && !Kage.GuardBroken && !Kage.Pinned && !RemAbilities.Plays(_f, RemAbilities.AriseEntry) && !(_f.IsAttacking && _f.move.isThrow)
            && Kage.state is not (FState.Hitstun or FState.Launched or FState.Down or FState.Thrown or FState.KO or FState.Ultimate or FState.Intro or FState.Victory);

        /// <summary>Another is there already and nearer to Kage: it stays behind that one.</summary>
        internal bool InItsWay(RemGoblin it, float x)
        {
            foreach (var g in _goblins)
                if (g != it && g.Afoot && Mathf.Abs(g.look.at.x - x) < .62f && Mathf.Abs(g.look.at.x - Kage.Pos.x) < Mathf.Abs(it.look.at.x - Kage.Pos.x)) return true;
            return false;
        }

        void MakesGoblins()
        {
            if (_goblins != null) return;
            _goblins = new RemGoblin[RemAbilities.MostGoblins];
            for (int i = 0; i < _goblins.Length; i++) _ctx.Props.Add(_goblins[i] = new RemGoblin(this, _f, i));
            _ctx.Props.Add(_snare = new RemSnare(_f));
        }

        /// <summary>A pool opens here, or beside it where there is one already. Nothing when all four are about.</summary>
        internal void Calls(float x, int pool = RemGoblin.Pool)
        {
            MakesGoblins();
            RemGoblin free = null;
            foreach (var g in _goblins) if (g.Gone) { free = g; break; }
            if (free == null || Kage == null) return;
            x = RemAbilities.Standing(_f, x);
            foreach (var g in _goblins)
                if (g.look.state == GoblinState.Pool && Mathf.Abs(g.look.at.x - x) < .7f) x = RemAbilities.Standing(_f, g.look.at.x + (x >= g.look.at.x ? .8f : -.8f));
            free.Comes(x, pool, ++_called * 37 + 11);
        }

        internal void Snares(HazardDef hands)
        {
            MakesGoblins();
            foreach (var h in _ctx.Hazards) if (h != null && h.Owner == _f && h.Def == hands && h.Alive) _snare.Of(h);
        }

        // ---------------------------------------------------------------- the one he comes out of
        /// <summary>The goblin nearest to Kage whose back he could come out of; null when there is none within reach.</summary>
        internal RemGoblin Carrier()
        {
            RemGoblin best = null;
            if (_goblins == null || Kage == null) return null;
            foreach (var g in _goblins)
                if (g.Afoot && Mathf.Abs(g.look.at.x - Kage.Pos.x) < RemAbilities.BlinkWithin && (best == null || Mathf.Abs(g.look.at.x - Kage.Pos.x) < Mathf.Abs(best.look.at.x - Kage.Pos.x))) best = g;
            return best;
        }

        internal void Takes()
        {
            _carrier = Carrier();
            if (_carrier == null) return;
            _carrier.look.taken = true;
            if (_carrier.look.state != GoblinState.Signs) return;
            Unbooks(_carrier);
            (_carrier.look.state, _carrier.look.age) = (GoblinState.Crawls, 0);
        }

        /// <summary>Out of the back of the one he has taken. Has Kage cut it, out of another; and is there none, he comes up where he went down.</summary>
        internal void ComesOut()
        {
            var g = _carrier is { Afoot: true } ? _carrier : Carrier();
            _carrier = null;
            float k = Kage != null ? Kage.Pos.x : _f.Pos.x, x = _f.Pos.x;
            if (g != null)
            {
                float side = Mathf.Abs(g.look.at.x - k) > .05f ? Mathf.Sign(g.look.at.x - k) : -_f.facing, away = Mathf.Clamp(Mathf.Abs(g.look.at.x - k), .95f, 1.55f);
                x = RemAbilities.Standing(_f, k + side * away);
                if (Mathf.Abs(x - k) < .8f) x = RemAbilities.Standing(_f, k - side * away);
                g.Ends();
            }
            _f.Warp(new Vector2(x, _f.Pos.y), k);
            RemAbilities.Shows(_f, RemCues.ShadowBursts, new Vector2(x, _f.Floor));
        }

        // ---------------------------------------------------------------- what of a move strikes by itself
        /// <summary>Nothing of his strikes yet near these frames of a move he might begin now. For moves whose blows are no blows of his own: <see cref="Fair"/> sees only those.</summary>
        internal bool Open(params int[] frames)
        {
            float rate = Mathf.Max(.05f, _f.PlaybackRate);
            foreach (int k in frames) if (!FreeOfBooks(Now + Mathf.CeilToInt(k / rate), null)) return false;
            return true;
        }

        /// <summary>The move he is in strikes on these frames of it, by something he throws or lays. Taken back when he is struck out of it.</summary>
        internal void Plans(params int[] frames)
        {
            if (_plan != null) Unbooks(_plan);
            _plan = _f.move;
            foreach (int k in frames) Books(Now + Mathf.Max(0, _f.TicksUntil(k)), _plan);
        }

        // ---------------------------------------------------------------- the phase, the round and the fight
        partial void EntersGoblins(int phase)
        {
            if (_plan != null) Unbooks(_plan);
            (_plan, _carrier) = (null, null);
            _snare?.Of(null);
            // with the phase they sink where they are; with a round nothing is left to be seen
            if (_goblins != null) foreach (var g in _goblins) g.Ends(phase == RemAbilities.Predator ? null : RemCues.GoblinFades);
            if (phase == RemAbilities.Arise) MakesGoblins();
        }

        partial void OverGoblins()
        {
            _snare?.Of(null);
            _snare?.Tick();
            if (_goblins != null) foreach (var g in _goblins) g.Ends(RemCues.GoblinFades);
        }

        partial void TickGoblins()
        {
            if (_plan != null && !(_f.IsAttacking && _f.move == _plan)) { Unbooks(_plan); _plan = null; }
            if (_goblins == null) return;
            if (_carrier != null && !RemAbilities.Plays(_f, RemAbilities.GoblinBlink))
            {
                _carrier.look.taken = false;
                _carrier = null;
            }
            _snare.Tick();
            bool floored = _f.state == FState.Down;
            foreach (var g in _goblins)
            {
                // his fall is theirs, but not that of one that is on its way to him
                if (floored && g.Alive) { g.Ends(RemCues.GoblinFades); continue; }
                g.Tick();
                if (_over) return;
            }
        }
    }
}
