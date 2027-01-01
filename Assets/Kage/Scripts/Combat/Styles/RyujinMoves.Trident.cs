using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>Where Ryūjin's trident is.</summary>
    public enum TridentIs { InHand, Thrown, Planted, ComingBack }

    public sealed partial class RyujinMoves
    {
        public const string HarpoonId = "ryujin.harpoon", RecallId = "ryujin.recall", BlinkId = "ryujin.blink";
        /// <summary>The frame of the throw on which it leaves his hand: the first drawing without it (kage_ryujin.py, carry).</summary>
        public const int LetsFly = 18;
        /// <summary>Metres a second out and back, and how far it flies when it meets nobody.</summary>
        public const float ThrowSpeed = 18f, RecallSpeed = 25f, ThrowFar = 6.2f;
        /// <summary>Where it leaves his hand, metres ahead of his feet and over the deck, and how long it is from there to the middle point.</summary>
        public const float HandAhead = 0.55f, HandHigh = 1.05f, ThrownLength = 1.05f;
        /// <summary>It stands this long at most before it comes back by itself, and the lightning strikes round it after so many frames the first time and then every so many.</summary>
        public const int StandsFor = 330, FirstBolt = 34, BoltEvery = 52;
        public const float BoltReach = 1.45f;
        /// <summary>The recall: the frame he waits on with his hand out until it is there, the frame of the first drawing with it in his fist, and the one on which he goes into the fork when it has brought somebody.</summary>
        public const int RecallWaits = 18, RecallHas = 20, RecallForks = 23;
        /// <summary>The blink: out of sight from the first frame until this one, on which he is there with both fists on the shaft.</summary>
        public const int BlinkThere = 8;
        /// <summary>How short of it he comes out, metres.</summary>
        public const float BlinkShort = 0.85f;

        static readonly HitPoint[] Points = { HitPoint.Blade };

        /// <summary>The trident itself, on its way out: it goes through him and stands in the deck behind him, and he with it.</summary>
        public static readonly HitWindow Skewer = new()
        {
            points = Points, radius = 0.24f, dmg = 26, level = HitLevel.Mid, kb = new Vector2(1.8f, 0.2f), stun = 62, hitstop = 13, shake = 0.44f, heavy = true, sword = true, postureMul = 2.2f,
            strikeVector = StrikeVector.Thrust,
        };

        /// <summary>What strikes round it while it stands. It holds a foe for a moment and moves nobody.</summary>
        public static readonly HitWindow Spark = new()
        {
            points = Points, radius = BoltReach, dmg = 7, level = HitLevel.Mid, kb = new Vector2(0.1f, 0f), stun = 20, hitstop = 4, shake = 0.14f, postureMul = 0.8f, strikeVector = StrikeVector.HighOverhead,
        };

        /// <summary>On its way back, butt first and the horns behind: it hooks whoever is between and brings him along, off his feet.</summary>
        public static readonly HitWindow Drag = new()
        {
            points = Points, radius = 0.42f, dmg = 17, level = HitLevel.Mid, kb = new Vector2(5.2f, 9.6f), stun = 34, hitstop = 9, shake = 0.34f, launch = true, heavy = true, sword = true, postureMul = 1.6f,
            strikeVector = StrikeVector.Upward,
        };

        /// <summary>The fists he has while it is gone: bare hands, as after a sword break.</summary>
        readonly FistsMoves _bare;

        /// <summary>One of the three that send it, call it or go to it: his own drawings have it in them, or not, as they go.</summary>
        internal static bool Handles(MoveDef m) => m != null && m.id is HarpoonId or RecallId or BlinkId;

        /// <summary>With empty hands: the three that are about the trident stay what they are, the rest as the fists have it.</summary>
        public override MoveDef BareHanded(MoveDef m) => Handles(m) ? m : _bare.BareHanded(m);

        /// <summary>What a press does while the trident is out of his hands.</summary>
        MoveDef Without(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            bool stands = self.Trident == TridentIs.Planted;
            if (b == Btn.S || b == Btn.X) return air ? _bare.Select(Btn.K, fwd, dy, true, self) : stands && dy == 0 && (b == Btn.X || fwd > 0) ? blink : recall;
            return _bare.Select(b, fwd, dy, air, self);
        }
    }

    /// <summary>
    /// Ryūjin's trident out of his hands (docs/weapon-moves/ryujin.md, "The throw"): thrown, standing in the deck with lightning round it, and on its way back. While it is gone he has his bare hands, as he
    /// does when he has left a weapon in a foe (<see cref="WeaponLeft"/>), but for the three moves that are about it. Nothing here depends on what is drawn (<see cref="Vfx.ThrownFx"/> draws it).
    /// </summary>
    public partial class Fighter
    {
        TridentIs _trident;
        Vector2 _tridentAt;
        float _tridentWay = 1f, _tridentGone;
        int _tridentAge;
        bool _tridentBrought, _tridentHidden;
        Fighter _skewered;
        readonly List<Fighter> _tridentMet = new();
        static readonly List<(Vector2 from, Vector2 to)> TridentLine = new();

        /// <summary>Where the trident is.</summary>
        public TridentIs Trident => _trident;
        /// <summary>It is not in his hands.</summary>
        public bool TridentAway => _trident != TridentIs.InHand;
        /// <summary>He is drawn with empty hands for it: not in the three moves whose own drawings know where it is.</summary>
        internal bool TridentGoneShown => TridentAway && !(state == FState.Attack && RyujinMoves.Handles(move));
        /// <summary>For its picture: the middle point of it in the air, the place on the deck where it stands; and the way it goes, 1 or -1.</summary>
        internal Vector2 TridentAt => _tridentAt;
        internal float TridentWay => _tridentWay;
        public int TridentAge => _tridentAge;
        /// <summary>The foe it has gone through and holds, or null.</summary>
        public Fighter Skewered => _trident == TridentIs.Planted ? _skewered : null;

        void ResetTrident()
        {
            bool was = TridentAway;
            (_trident, _skewered, _tridentBrought) = (TridentIs.InHand, null, false);
            _tridentMet.Clear();
            if (was) TakeTrident();
        }

        /// <summary>It is in his hands again, on the rig and in his drawing.</summary>
        void TakeTrident()
        {
            _strikeReach.Clear();
            if (rig == null || SwordBroken) return;
            rig.SetSwordVisible(true);
            Family?.visual?.Attach(rig, WeaponId);
            WatchTridentHands();
        }

        /// <summary>His set of drawings goes with his hands: asked each frame and again before he is drawn, so that no picture shows it twice.</summary>
        void WatchTridentHands()
        {
            bool gone = TridentGoneShown;
            if (gone == _tridentHidden) return;
            _tridentHidden = gone;
            RefreshSprites();
        }

        /// <summary>It leaves his hand, on the frame of the throw that says so.</summary>
        internal void LetTridentFly()
        {
            if (TridentAway || SwordBroken) return;
            _trident = TridentIs.Thrown;
            (_tridentWay, _tridentGone, _tridentAge, _skewered, _tridentBrought) = (facing, 0f, 0, null, false);
            _tridentAt = new Vector2(Pos.x + facing * (RyujinMoves.HandAhead + RyujinMoves.ThrownLength), Floor + RyujinMoves.HandHigh);
            _tridentMet.Clear();
            _strikeReach.Clear();
            rig?.SetSwordVisible(false);
            if (PresentsCombat) CombatAudio?.PlayAt(_tridentAt, "swing_ryujin_claim", SfxKind.SwordWhoosh);
            GameFeel.Shake(0.12f);
        }

        /// <summary>He calls it: out of the deck, or out of the air, and back to him.</summary>
        internal void CallTrident()
        {
            if (_trident is TridentIs.InHand or TridentIs.ComingBack) return;
            if (_trident == TridentIs.Planted) _tridentAt.y = FloorAt(_tridentAt.x, _tridentAt.y) + RyujinMoves.HandHigh;
            _trident = TridentIs.ComingBack;
            (_tridentAge, _skewered, _tridentBrought) = (0, null, false);
            _tridentMet.Clear();
            if (PresentsCombat) CombatAudio?.PlayAt(_tridentAt, "swing_ryujin_heavy", SfxKind.SwordWhoosh);
        }

        /// <summary>He goes to it: out of sight, and there on <see cref="RyujinMoves.BlinkThere"/> with both fists on the shaft.</summary>
        internal void BlinkToTrident()
        {
            if (!TridentAway) return;
            float from = Pos.x, way = Mathf.Sign(_tridentAt.x - Pos.x);
            if (way == 0f) way = facing;
            Vector2 was = Pos;
            float x = Mathf.Clamp(_tridentAt.x - way * RyujinMoves.BlinkShort, StandMin, StandMax);
            // not past a foe who stands between him and it, unless it is through that foe
            Warp(new Vector2(x, FloorAt(x, Mathf.Max(Pos.y, _tridentAt.y)) + 0.02f), _tridentAt.x + way * 0.01f);
            (_trident, _skewered) = (TridentIs.InHand, null);
            TakeTrident();
            OwnsTrait("blink", was, new Vector2(Pos.x - from, 0f), 1f);
            if (PresentsCombat) CombatAudio?.PlayAt(Pos, "wpn_ryujin_hit_claim", SfxKind.Counter);
            GameFeel.Shake(0.24f);
        }

        /// <summary>One frame of it, after his own. Only with this weapon.</summary>
        void TridentTick()
        {
            if (moves is not RyujinMoves set) return;
            switch (_trident)
            {
                case TridentIs.Thrown: TridentFlies(); break;
                case TridentIs.Planted: TridentStands(); break;
                case TridentIs.ComingBack: TridentComes(); break;
            }
            if (state == FState.Attack && move == set.recall) RecallWaitsForIt(set);
            WatchTridentHands();
        }

        void TridentFlies()
        {
            _tridentAge++;
            float step = RyujinMoves.ThrowSpeed / 60f;
            Vector2 from = _tridentAt;
            _tridentAt.x += _tridentWay * step;
            _tridentGone += step;
            if (ctx != null)
                foreach (var foe in ctx.Fighters.ToArray())
                {
                    // the points and the shaft behind them: a foe who stood in his face is met as well
                    if (!TridentMeets(foe, from + Vector2.left * (_tridentWay * (_tridentAge == 1 ? 1f : 0.2f)), _tridentAt, RyujinMoves.Skewer, _tridentWay, RyujinMoves.HarpoonId, out var how)) continue;
                    bool through = how == HitResult.Hit && !foe._absorbedHit;
                    _skewered = through && foe.health > 0f ? foe : null;
                    PlantTrident(foe.Pos.x + _tridentWay * (through ? 0.18f : -0.6f));
                    return;
                }
            if (_tridentGone >= RyujinMoves.ThrowFar || _tridentAt.x <= StageMin || _tridentAt.x >= StageMax) PlantTrident(_tridentAt.x);
        }

        void PlantTrident(float x)
        {
            x = Mathf.Clamp(x, StageMin + 0.1f, StageMax - 0.1f);
            _trident = TridentIs.Planted;
            _tridentAge = 0;
            _tridentAt = new Vector2(x, FloorAt(x, _tridentAt.y));
            OwnsTrait("planted", _tridentAt, new Vector2(_tridentWay, 0f), 1f);
            if (PresentsCombat) CombatAudio?.PlayAt(_tridentAt, "wpn_ryujin_hit_heavy", SfxKind.Thud);
            GameFeel.Shake(0.22f);
        }

        /// <summary>It stands: whoever it went through is held to it while he reels, and the lightning strikes round it, again and again, until he calls it, goes to it, or its time is up.</summary>
        void TridentStands()
        {
            _tridentAge++;
            if (_skewered != null)
            {
                if (_skewered.state != FState.Hitstun || _skewered.health <= 0f) _skewered = null;
                else _skewered.rb.linearVelocity = new Vector2(Mathf.Clamp((_tridentAt.x - _tridentWay * 0.18f - _skewered.Pos.x) * 12f, -3f, 3f), _skewered.rb.linearVelocity.y);
            }
            int since = _tridentAge - RyujinMoves.FirstBolt;
            if (since >= 0 && since % RyujinMoves.BoltEvery == 0) TridentSparks();
            if (_tridentAge >= RyujinMoves.StandsFor || Mathf.Abs(_tridentAt.x - Pos.x) > 11f) CallTrident();
        }

        void TridentSparks()
        {
            OwnsTrait("spark", _tridentAt, Vector2.up, RyujinMoves.BoltReach);
            if (PresentsCombat) CombatAudio?.PlayAt(_tridentAt, "wpn_ryujin_catch", SfxKind.Counter);
            if (ctx == null) return;
            foreach (var foe in ctx.Fighters.ToArray())
            {
                float side = foe != null && foe.Pos.x < _tridentAt.x ? -1f : 1f;
                TridentMeets(foe, _tridentAt + Vector2.up * 0.5f, _tridentAt + Vector2.up * 0.9f, RyujinMoves.Spark, side, "ryujin.conduit", out _, once: false);
            }
        }

        void TridentComes()
        {
            _tridentAge++;
            var hand = new Vector2(Pos.x + facing * 0.35f, Floor + RyujinMoves.HandHigh);
            Vector2 from = _tridentAt, way = hand - _tridentAt;
            float step = RyujinMoves.RecallSpeed / 60f;
            bool here = way.magnitude <= step || _tridentAge > 60;
            _tridentAt = here ? hand : _tridentAt + way.normalized * step;
            if (Mathf.Abs(way.x) > 0.05f) _tridentWay = Mathf.Sign(way.x);
            if (ctx != null)
                foreach (var foe in ctx.Fighters.ToArray())
                    if (TridentMeets(foe, from, _tridentAt, RyujinMoves.Drag, _tridentWay, RyujinMoves.RecallId, out var how) && how == HitResult.Hit && !foe._absorbedHit) _tridentBrought = true;
            // nobody takes it out of the air who is on his back, and it does not go on without him: it is his again the moment he stands
            if (!here || state is FState.Launched or FState.Down or FState.Thrown or FState.KO or FState.Hitstun) return;
            _trident = TridentIs.InHand;
            TakeTrident();
            if (PresentsCombat) CombatAudio?.PlayAt(_tridentAt, "wpn_ryujin_butt", SfxKind.Thud);
        }

        /// <summary>His hand is out and it is not there yet: he waits for it. And when it has brought somebody, off his feet and in reach of the horns, he goes straight on into the fork.</summary>
        void RecallWaitsForIt(RyujinMoves set)
        {
            if (TridentAway && moveFrame >= RyujinMoves.RecallWaits)
            {
                moveFrame = RyujinMoves.RecallWaits;
                _moveTime = RyujinMoves.RecallWaits - _moveRateNow;
                return;
            }
            if (!TridentAway && _tridentBrought && moveFrame >= RyujinMoves.RecallForks && SkyPrey)
            {
                _tridentBrought = false;
                FaceTargetForAttack();
                StartMove(set.fork);
            }
        }

        /// <summary>The thrown trident, or what strikes round it, meets <paramref name="foe"/> between two places: it goes through his defence as a thrown thing does.</summary>
        bool TridentMeets(Fighter foe, Vector2 from, Vector2 to, HitWindow w, float way, string id, out HitResult how, bool once = true)
        {
            how = HitResult.Whiff;
            if (foe == null || foe == this || !foe.isActiveAndEnabled || foe.health <= 0f || once && _tridentMet.Contains(foe) || !ExternalHit.CanTarget(this, foe)) return false;
            TridentLine.Clear();
            TridentLine.Add((from, to));
            if (!ExternalHit.FindContact(ctx.Physics, foe, TridentLine, w.radius, out var zone, out var contact)) return false;
            var outcome = ExternalHit.Deliver(this, foe, new HitInfo
            {
                attacker = this, w = w, dmg = StyleScale(DamageCalc.For(this, foe, w.dmg, false, !w.fixedDamage), Style?.damageMul ?? 1f), kb = new Vector2(w.kb.x * way, w.kb.y),
                posture = _levelPosture != 1f ? _levelPosture : 0f, zone = zone, contact = contact, moveId = id, window = -1, origin = HitOrigin.Projectile, strikeVector = w.strikeVector,
            }, out how);
            if (outcome == ExternalHit.Outcome.Missed) return false;
            _tridentMet.Add(foe);
            return true;
        }
    }
}
