using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The rings of Nagi's bell (docs/act3-sprite-moves/nagi.md, "The rings"). Where the bell hangs is where the ring goes, and each height has its own answer: jump, parry, duck. They are projectiles as
    /// any other of the game, and fly straight.
    /// <list type="bullet">
    /// <item><b>A ring he parries goes back</b>, at the height it came on, and is Kage's from then on. It strikes Nagi and costs posture.</item>
    /// <item><b>The Answer.</b> From <see cref="NagiTuning.answersFrom"/> on Nagi may send it to him once more, faster. Whoever parries that one too has won the exchange.</item>
    /// <item><b>Never two things at once.</b> <see cref="Fair"/> holds back a blow or a ring that would arrive too soon after the one on its way, and <see cref="MayToll"/> the same height a third
    /// time.</item>
    /// </list>
    /// One for each fighter, made when it is first asked for.
    /// </summary>
    sealed class NagiRings : ILateTick
    {
        internal enum Height { Low, Mid, High, Man }

        /// <summary>What a ring is, kept on it (<see cref="Projectile.Tag"/>).</summary>
        internal sealed class Ring
        {
            public Height height;
            /// <summary>How often he has sent it back.</summary>
            public int back;
            /// <summary>It makes no sound until it arrives, and one that is parried rings aloud.</summary>
            public bool silent;
            /// <summary>Nagi will meet it on the way.</summary>
            public bool met;
        }

        internal const string LowId = "nagi.ring.low", MidId = "nagi.ring.mid", HighId = "nagi.ring.high", NoteId = "nagi.ring.note", BackId = "nagi.ring.back", NoteBackId = "nagi.ring.noteBack";

        /// <summary>Metres ahead of Nagi that a ring is born, and over the deck that its middle flies.</summary>
        internal const float Born = 0.8f, LowUp = 0.16f, MidUp = 1.175f, HighUp = 1.715f, NoteUp = 1.70f;

        static NagiTuning T => Tuning.Get<NagiTuning>();

        // ---------------------------------------------------------------- what they are
        static ProjectileDef Def(string id, HitWindow hit, float speed, float radius, Vector2[] samples, int life) => new()
        {
            id = id, hit = hit, speed = speed, radius = radius, samples = samples, lifeFrames = life, parryable = true, flightCue = id, hitCue = NagiCues.RingMeets, endCue = NagiCues.RingFades,
        };

        static HitWindow Blow(HitLevel level, StrikeVector way, int dmg, Vector2 push, int stun, bool heavy = false, float posture = 1f) =>
            new() { dmg = dmg, level = level, kb = push, stun = stun, hitstop = 6, shake = 0.14f, heavy = heavy, postureMul = posture, strikeVector = way };

        static readonly Vector2[] Deck = { Vector2.zero }, Breast = { new(0f, -0.22f), new(0f, 0f), new(0f, 0.22f) }, Brow = { new(0f, -0.10f), new(0f, 0.10f) },
            Whole = { new(0f, -1.45f), new(0f, -1.0f), new(0f, -0.55f), new(0f, -0.1f), new(0f, 0.35f), new(0f, 0.8f), new(0f, 1.25f), new(0f, 1.7f) };

        /// <summary>One ring of the bell. Low strikes between 0.01 and 0.31 m, mid 0.80 to 1.55, high 1.48 to 1.95, where a Kage who crouches is under it.</summary>
        internal static ProjectileDef Of(Height at, int dmg, float speed, int life = 150)
        {
            var d = at switch
            {
                Height.Low => Def(LowId, Blow(HitLevel.Low, StrikeVector.Low, dmg, new Vector2(1.4f, 1.0f), 22), speed, 0.15f, Deck, life),
                Height.Mid => Def(MidId, Blow(HitLevel.Mid, StrikeVector.Thrust, dmg, new Vector2(2.2f, 0.3f), 23), speed, 0.155f, Breast, life),
                Height.High => Def(HighId, Blow(HitLevel.High, StrikeVector.Mid, dmg, new Vector2(1.8f, 0.2f), 24), speed, 0.135f, Brow, life),
                _ => Def(NoteId, Blow(HitLevel.Mid, StrikeVector.Thrust, dmg, new Vector2(4.2f, 2.2f), 32, heavy: true, posture: 3.2f), speed, 0.24f, Whole, life),
            };
            d.groundWave = at == Height.Low;
            d.onHit = Met;
            return d;
        }

        internal static float UpOf(Height at) => at switch { Height.Low => LowUp, Height.Mid => MidUp, Height.High => HighUp, _ => NoteUp };

        static Height HeightOf(string id) => id switch { LowId => Height.Low, HighId => Height.High, NoteId or NoteBackId => Height.Man, _ => Height.Mid };

        /// <summary>The same ring on its way back to Nagi. His now, so it strikes with his strength; no guard of Nagi's stops it, because it is Nagi's own.</summary>
        static ProjectileDef Back(Height at, bool note)
        {
            var w = Blow(HitLevel.Mid, StrikeVector.Thrust, note ? T.backDamage * 3 : T.backDamage, new Vector2(1.6f, 0.4f), note ? 40 : 22, heavy: note);
            w.unguardable = true;
            var like = Of(at, w.dmg, T.backSpeed);
            return new ProjectileDef
            {
                id = note ? NoteBackId : BackId, hit = w, speed = T.backSpeed, radius = like.radius, samples = like.samples, lifeFrames = 150, groundWave = like.groundWave,
                flightCue = note ? NoteBackId : BackId, hitCue = NagiCues.RingMeets, endCue = NagiCues.RingFades, canHit = (p, t) => t is Fighter f && MayStrike(f, p), onHit = Home,
            };
        }

        // ---------------------------------------------------------------- one for each
        readonly Fighter _f;
        readonly List<(Fighter kage, Vector2 at, float dir, Ring ring)> _turned = new();
        Projectile _meets;
        int _kneel = -1, _lands = -9999, _clear = -9999, _row;
        Height _last = Height.Man;

        NagiRings(Fighter f)
        {
            _f = f;
            f.ctx.LateTicks.Add(this);
        }

        /// <summary>Nagi's, or null outside a fight.</summary>
        internal static NagiRings Of(Fighter f)
        {
            if (f?.ctx == null) return null;
            foreach (var t in f.ctx.LateTicks) if (t is NagiRings r && r._f == f) return r;
            return new NagiRings(f);
        }

        int Now => _f.ctx.Clock.Frame;

        // ---------------------------------------------------------------- sending one
        /// <summary>Sends a ring from <paramref name="ahead"/> of Nagi, <paramref name="way"/> +1 ahead or -1 behind, as far as <paramref name="metres"/> (0: to the end of the arena).</summary>
        internal void Send(Height at, int dmg, float speed, float ahead = Born, int way = 1, float metres = 0f, bool silent = false)
        {
            int life = metres > 0f ? Mathf.Max(1, Mathf.CeilToInt(metres / speed * 60f)) : 150;
            var from = new Vector2(_f.Pos.x + _f.facing * ahead, _f.Pos.y + UpOf(at));
            Launch(new Ring { height = at, silent = silent }, Of(at, dmg, speed, life), from, _f.facing * way);
            if (way < 0) return;
            _row = at == _last ? _row + 1 : 1;
            _last = at;
        }

        void Launch(Ring ring, ProjectileDef def, Vector2 from, float dir)
        {
            var p = Projectile.Spawn(_f.ctx, _f, def, from, dir);
            p.Tag = ring;
            var kage = _f.opponent;
            if (kage == null) return;
            float gap = (kage.Pos.x - from.x) * dir;
            if (gap < 0f) return;
            int lands = Now + Mathf.CeilToInt(gap / def.speed * 60f);
            if (lands < _lands) return;
            _lands = lands;
            _clear = lands + (ring.height == Height.Low ? T.afterLow : T.afterOther);
        }

        /// <summary>The blow of a move begun now comes late enough after the ring that is on its way: he has landed from his jump, or got up from his crouch.</summary>
        internal static bool Fair(Fighter f, int firstBlow) => Of(f) is not { } r || r.Now + firstBlow / Mathf.Max(0.05f, f.MoveRate) >= r._clear;

        /// <summary>Not the same height a third time running.</summary>
        internal static bool MayToll(Fighter f, Height at) => Of(f) is not { } r || r._last != at || r._row < 2;

        // ---------------------------------------------------------------- what becomes of one
        /// <summary>A ring of Nagi's has met Kage. The callback only notes it: what comes of it is done in <see cref="LateTick"/>.</summary>
        static void Met(Projectile p, IHittable t, HitResult r)
        {
            if (p.Owner == null || p.Tag is not Ring ring || Of(p.Owner) is not { } rings) return;
            if (ring.silent || ring.height == Height.Man) NagiHush.Of(p.Owner)?.RingsAloud();
            if (r == HitResult.Parried && t is Fighter kage) rings._turned.Add((kage, p.Position, -p.Dir, ring));
        }

        /// <summary>Of a ring that goes back: it strikes only Nagi, and not while Nagi has the palm up for it.</summary>
        static bool MayStrike(Fighter f, Projectile p) => f.CharacterId == Nagi.Id && !(p.Tag is Ring { met: true } && Answering(f));

        static bool Answering(Fighter f) => f.IsAttacking && f.move != null && f.move.id == NagiAbilities.Answer && f.moveFrame <= NagiAbilities.AnswerAt;

        /// <summary>It has come home.</summary>
        static void Home(Projectile p, IHittable t, HitResult r)
        {
            if (t is not Fighter nagi || p.Tag is not Ring ring || r is not (HitResult.Hit or HitResult.Blocked)) return;
            if (ring.height == Height.Man) { if (Of(nagi) is { } rings) rings._kneel = 1; return; }
            nagi.AddPosture(nagi.PostureMax * (ring.back > 1 ? T.backTwicePosture : T.backPosture), p.Owner, p.Def.id);
            nagi.FlushGuardBreak();
        }

        /// <summary>The palm meets the ring that came back (<see cref="NagiAbilities.Answer"/>): it goes to him once more, faster.</summary>
        internal void Meet()
        {
            var p = _meets;
            _meets = null;
            if (p == null || !p.Alive || p.Tag is not Ring ring) return;
            var from = new Vector2(_f.Pos.x + _f.facing * Born, p.Position.y);
            p.Kill();
            Launch(new Ring { height = ring.height, back = ring.back }, Of(ring.height, T.backDamage, T.backSpeed), from, _f.facing);
        }

        public void LateTick()
        {
            if (_f == null || _f.ctx == null) return;
            foreach (var (kage, at, dir, ring) in _turned) Return(kage, at, dir, ring);
            _turned.Clear();
            if (_kneel > 0)
            {
                _kneel = -1;
                NagiHush.Of(_f)?.Forbid(T.noHushAfterNote);
                if (_f.health > 0f && _f.Grounded) _f.StartMove(NagiAbilities.Silenced);
            }
            MeetIt();
        }

        void Return(Fighter kage, Vector2 at, float dir, Ring ring)
        {
            var hush = NagiHush.Of(_f);
            var next = new Ring { height = ring.height, back = ring.back + 1 };
            bool note = ring.height == Height.Man;
            // It rings aloud in Nagi's own silence.
            if (ring.silent) hush?.Deafen(T.deaf);
            else if (!note && ring.back == 0 && !Second && Mathf.Abs(at.x - _f.Pos.x) >= T.answersFrom)
                next.met = _f.ctx.Random.Stream("nagi/answer").Value() < T.answers;
            var p = Projectile.Spawn(_f.ctx, kage, Back(ring.height, note), at, dir);
            p.Tag = next;
            if (next.met) _meets = p;
            _clear = Now;           // nothing is on its way to him any more
        }

        bool Second => _f.Phases != null && _f.Phases.Index > 0;

        /// <summary>The Answer begins when the ring will be there as the palm comes down. Out of a toll that is over, or from standing; never out of a blow or a reel.</summary>
        void MeetIt()
        {
            if (_meets == null) return;
            if (!_meets.Alive || _meets.Tag is not Ring) { _meets = null; return; }
            if (_f.IsAttacking && _f.move?.id == NagiAbilities.Answer) return;
            float far = Mathf.Abs(_meets.Position.x - _f.Pos.x) - Born;
            float lead = NagiAbilities.AnswerAt / Mathf.Max(0.05f, _f.MoveRate) / 60f * T.backSpeed;
            if (far > lead + 0.15f) return;
            if (far > lead * 0.6f && _f.Grounded && _f.health > 0f && FreeToAnswer)
            {
                if ((_meets.Position.x - _f.Pos.x) * _f.facing < 0f) _f.SetFacing(-_f.facing, true);
                _f.StartMove(NagiAbilities.TheAnswer);
                return;
            }
            // too late, or caught in something else: it comes home
            ((Ring)_meets.Tag).met = false;
            _meets = null;
        }

        bool FreeToAnswer => _f.state is FState.Idle or FState.Walk or FState.Run or FState.Crouch ||
            _f.IsAttacking && _f.move != null && _f.move.hits.Count == 0 && _f.move.steps.Count > 0 && _f.moveFrame > _f.move.steps[^1].frame + 6;

        /// <summary>Every ring that is still in the air goes out: a phase opens, or a round.</summary>
        internal void Clear()
        {
            _turned.Clear();
            _meets = null;
            _kneel = -1;
            (_lands, _clear, _row, _last) = (-9999, -9999, 0, Height.Man);
            if (_f.ctx == null) return;
            foreach (var p in _f.ctx.Projectiles.ToArray())
                if (p != null && p.Tag is Ring) p.Kill();
        }
    }
}
