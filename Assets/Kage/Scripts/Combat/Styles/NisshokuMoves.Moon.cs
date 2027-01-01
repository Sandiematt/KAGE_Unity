using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    public sealed partial class NisshokuMoves
    {
        public const string OrbitId = "nisshoku.orbit", ImplodeId = "nisshoku.implode", HomeId = "nisshoku.home";
        /// <summary>What it cuts out there has a name of its own.</summary>
        public const string OrbitCutId = "nisshoku.orbit.cut";
        /// <summary>The frame of the throw on which the moon leaves his hand: the first drawing without it (kage_nisshoku.py, off_carry).</summary>
        public const int LetsGo = 10;
        /// <summary>Metres a second on its way out and home, how far it goes when it meets nobody, and how far past the first it meets.</summary>
        public const float MoonSpeed = 13f, HomeSpeed = 20f, OrbitFar = 2.9f, OrbitPast = 0.3f;
        /// <summary>How high it wheels over the deck, how wide it cuts there, how often, and for how long it stays out.</summary>
        public const float OrbitHigh = 1f, OrbitReach = 0.66f;
        public const int OrbitEvery = 20, OrbitFor = 240;
        /// <summary>The Total Eclipse out of his hands: from this frame on whoever is between the two is drawn to the middle, and on this one the moon is home and the place between shuts.</summary>
        public const int DrawsIn = 7, Shuts = 17;
        public const float ShutsWide = 0.95f;
        /// <summary>The flight home: the frame on which he calls it, and the first drawing with it in his hand again.</summary>
        public const int CallsHome = 8, HomeHas = 24;

        static readonly HitPoint[] Wheel = { HitPoint.BladeN };

        /// <summary>The moon out there: light and often. Each time it cuts somebody it stores a charge, as in his hand.</summary>
        public static readonly HitWindow OrbitCut = new()
        {
            points = Wheel, radius = OrbitReach, dmg = 4, level = HitLevel.Mid, kb = new Vector2(0.05f, 0f), stun = 17, hitstop = 3, shake = 0.06f, sword = true, postureMul = 0.6f, strikeVector = StrikeVector.Mid,
        };

        /// <summary>The place between him and the moon shuts.</summary>
        public static readonly HitWindow Implosion = new()
        {
            points = Wheel, radius = ShutsWide, dmg = 36, level = HitLevel.Mid, kb = new Vector2(1.2f, 8.6f), stun = 42, hitstop = 15, shake = 0.62f, launch = true, bounce = true, heavy = true, sword = true, postureMul = 2.8f,
            strikeVector = StrikeVector.Upward,
        };

        /// <summary>The moon struck it: in his hand or out there.</summary>
        internal static bool OfTheMoon(string id) => id == OrbitCutId || System.Array.IndexOf(Moon, id) >= 0;

        /// <summary>The three that send the moon, call it or shut the two: their own drawings know where it is.</summary>
        internal static bool HandlesMoon(MoveDef m) => m != null && m.id is OrbitId or ImplodeId or HomeId;

        /// <summary>
        /// What he plays instead of a blow that needs the moon while it is out there: the sun's, a leg, or the eclipse that brings it back. The blow itself when it does not need it.
        /// </summary>
        internal MoveDef WithoutMoon(MoveDef m)
        {
            if (m == hook || m == eclipse || m == corona) return implode;
            if (m == retreat) return home;
            if (m == ankle || m == dip) return press;
            if (m == tap || m == pin || m == au) return flare;
            if (m == dive || m == swat) return airKick;
            return m != null && (m == turningKick || m.id.StartsWith("kage.", System.StringComparison.Ordinal)) ? heel : m;
        }
    }

    /// <summary>
    /// The moon of Nisshoku out of his hand (docs/weapon-moves/nisshoku.md, "The moon in the air"): it goes out, wheels where it stopped and cuts whoever is there, and he fights on with the sun and his
    /// legs, until he shuts the two together on whatever is between them, calls it home, or its time is up. Nothing here depends on what is drawn (<see cref="Vfx.ThrownFx"/> draws it).
    /// </summary>
    public partial class Fighter
    {
        bool _moonOut, _moonStays, _moonHome, _moonHidden;
        Vector2 _moonAt;
        float _moonWay = 1f, _moonGone;
        int _moonAge;
        static readonly List<(Vector2 from, Vector2 to)> MoonLine = new();
        readonly List<Fighter> _moonMet = new();

        /// <summary>The moon is not in his hand.</summary>
        public bool MoonAway => _moonOut;
        /// <summary>It wheels in one place, out there.</summary>
        public bool MoonStays => _moonOut && _moonStays;
        internal Vector2 MoonAt => _moonAt;
        internal float MoonWay => _moonWay;
        /// <summary>Weapon or Special would shut the two now.</summary>
        internal bool EclipseReady => MoonStays && state is not (FState.Hitstun or FState.Blockstun);
        /// <summary>He is drawn without it: not in the three moves whose own drawings know where it is.</summary>
        internal bool MoonGoneShown => _moonOut && !(state == FState.Attack && NisshokuMoves.HandlesMoon(move));

        void ResetMoon()
        {
            bool was = _moonOut;
            _moonOut = _moonStays = _moonHome = false;
            _moonMet.Clear();
            if (was) WatchMoonHand();
        }

        void WatchMoonHand()
        {
            bool gone = MoonGoneShown;
            if (gone == _moonHidden) return;
            _moonHidden = gone;
            RefreshSprites();
        }

        /// <summary>It leaves his hand.</summary>
        internal void LetMoonGo()
        {
            if (_moonOut || SwordBroken) return;
            (_moonOut, _moonStays, _moonHome, _moonWay, _moonGone, _moonAge) = (true, false, false, facing, 0f, 0);
            _moonAt = new Vector2(Pos.x + facing * 0.7f, Floor + NisshokuMoves.OrbitHigh);
            _moonMet.Clear();
            if (PresentsCombat) CombatAudio?.PlayAt(_moonAt, "swing_nisshoku_moon", SfxKind.SwordWhoosh);
        }

        /// <summary>It wheels at a place already, for a check or a picture.</summary>
        public void LetMoonGo(Vector2 at)
        {
            LetMoonGo();
            (_moonAt, _moonStays, _moonAge) = (at, true, 0);
        }

        /// <summary>Wherever it is, out or on its way home: it wheels there now, until the two shut.</summary>
        internal void StopMoon()
        {
            if (_moonOut && !_moonStays) (_moonStays, _moonHome, _moonAge) = (true, false, 0);
        }

        /// <summary>He calls it home: through whoever is on its way.</summary>
        internal void CallMoon()
        {
            if (!_moonOut || _moonHome) return;
            (_moonHome, _moonStays, _moonAge) = (true, false, 0);
            _moonMet.Clear();
            if (PresentsCombat) CombatAudio?.PlayAt(_moonAt, "swing_nisshoku_moon", SfxKind.SwordWhoosh);
        }

        void MoonInHand()
        {
            (_moonOut, _moonStays, _moonHome) = (false, false, false);
            WatchMoonHand();
            if (PresentsCombat) CombatAudio?.PlayAt(Pos + Vector2.up, "wpn_nisshoku_store", SfxKind.Counter);
        }

        /// <summary>One frame of it, after his own. Only with this weapon.</summary>
        void MoonTick()
        {
            if (moves is not NisshokuMoves) return;
            if (_moonOut)
            {
                // off his feet or in somebody's hands he does not hold on to it: it is simply his again
                if (state is FState.Launched or FState.Down or FState.Thrown or FState.KO or FState.Ultimate or FState.Victory) MoonInHand();
                else MoonMoves();
            }
            WatchMoonHand();
        }

        void MoonMoves()
        {
            _moonAge++;
            Vector2 from = _moonAt;
            if (_moonHome)
            {
                Vector2 hand = new(Pos.x + facing * 0.3f, Floor + 1.15f), way = hand - _moonAt;
                float back = NisshokuMoves.HomeSpeed / 60f;
                bool here = way.magnitude <= back || _moonAge > 50;
                _moonAt = here ? hand : _moonAt + way.normalized * back;
                if (Mathf.Abs(way.x) > 0.05f) _moonWay = Mathf.Sign(way.x);
                MoonCuts(from, _moonAt, 0.34f);
                // in the flight home his hand opens for it late: until then it wheels beside him
                if (here && !(state == FState.Attack && move?.id == NisshokuMoves.HomeId && moveFrame < NisshokuMoves.HomeHas)) MoonInHand();
                return;
            }
            if (!_moonStays)
            {
                float step = NisshokuMoves.MoonSpeed / 60f;
                _moonAt.x = Mathf.Clamp(_moonAt.x + _moonWay * step, StageMin, StageMax);
                _moonGone += step;
                bool met = MoonCuts(from + Vector2.left * (_moonWay * (_moonAge == 1 ? 0.6f : 0f)), _moonAt, 0.34f);
                if (met) _moonGone = Mathf.Max(_moonGone, NisshokuMoves.OrbitFar - NisshokuMoves.OrbitPast);
                if (_moonGone < NisshokuMoves.OrbitFar && _moonAt.x > StageMin && _moonAt.x < StageMax) return;
                (_moonStays, _moonAge) = (true, 0);
                _moonMet.Clear();
                OwnsTrait("orbit", _moonAt, new Vector2(_moonWay, 0f), NisshokuMoves.OrbitReach);
                return;
            }
            _moonAt.y = Mathf.MoveTowards(_moonAt.y, FloorAt(_moonAt.x, _moonAt.y) + NisshokuMoves.OrbitHigh, 0.05f);
            if (_moonAge % NisshokuMoves.OrbitEvery == 8)
            {
                _moonMet.Clear();
                MoonCuts(_moonAt, _moonAt, NisshokuMoves.OrbitReach);
            }
            // in the middle of the blow that shuts them it does not go home by itself
            if (!(state == FState.Attack && move?.id == NisshokuMoves.ImplodeId) && (_moonAge >= NisshokuMoves.OrbitFor || Mathf.Abs(_moonAt.x - Pos.x) > 7f)) CallMoon();
        }

        /// <summary>It cuts whoever is between two places, each once until it comes round again, and the moon that cuts stores a charge.</summary>
        bool MoonCuts(Vector2 from, Vector2 to, float radius)
        {
            if (ctx == null) return false;
            bool any = false;
            MoonLine.Clear();
            MoonLine.Add((from, to));
            for (int i = 0; i < ctx.Fighters.Count; i++)
            {
                var foe = ctx.Fighters[i];
                if (foe == null || foe == this || !foe.isActiveAndEnabled || foe.health <= 0f || _moonMet.Contains(foe) || !ExternalHit.CanTarget(this, foe)) continue;
                if (!ExternalHit.FindContact(ctx.Physics, foe, MoonLine, radius, out var zone, out var contact)) continue;
                var w = NisshokuMoves.OrbitCut;
                if (ExternalHit.Deliver(this, foe, MoonHit(w, foe, w.dmg, zone, contact, _moonWay, NisshokuMoves.OrbitCutId), out var how) == ExternalHit.Outcome.Missed) continue;
                _moonMet.Add(foe);
                any = true;
                if (how == HitResult.Hit && Style != null && _charge < Style.chargeMax)
                {
                    _charge++;
                    OwnsTrait("charge", contact, new Vector2(facing, 0f), _charge / (float)Style.chargeMax);
                }
            }
            return any;
        }

        HitInfo MoonHit(HitWindow w, Fighter foe, int dmg, HitZone zone, Vector2 contact, float way, string id) => new()
        {
            attacker = this, w = w, dmg = StyleScale(DamageCalc.For(this, foe, dmg, false, !w.fixedDamage), Style?.damageMul ?? 1f), kb = new Vector2(w.kb.x * way, w.kb.y),
            zone = zone, contact = contact, moveId = id, window = -1, origin = HitOrigin.Projectile, strikeVector = w.strikeVector,
        };

        /// <summary>The place halfway between him and the moon.</summary>
        internal Vector2 Between => new((Pos.x + facing * 0.4f + _moonAt.x) * 0.5f, Floor + 1f);

        /// <summary>One frame before the two shut: he turns to the moon, and whoever stands between them, or close behind it, is drawn to the middle.</summary>
        internal void DrawBetween()
        {
            if (!_moonOut || ctx == null) return;
            if (Mathf.Abs(_moonAt.x - Pos.x) > 0.3f) SetFacing(_moonAt.x - Pos.x, true);
            float lo = Mathf.Min(Pos.x, _moonAt.x) - 0.3f, hi = Mathf.Max(Pos.x, _moonAt.x) + 0.9f;
            if (_moonAt.x < Pos.x) (lo, hi) = (lo - 0.6f, hi - 0.6f);
            for (int i = 0; i < ctx.Fighters.Count; i++)
            {
                var foe = ctx.Fighters[i];
                if (foe == null || foe == this || foe.team == team || !foe.isActiveAndEnabled || foe.health <= 0f || foe.PassesThrough || foe.Pos.x < lo || foe.Pos.x > hi || Mathf.Abs(foe.Pos.y - Pos.y) > 1.6f) continue;
                float give = Mathf.Min(1f, ReferenceMass / foe.rb.mass * foe.KnockbackTaken), to = Between.x - foe.Pos.x;
                // never into his own chest: the middle may be nearer than a body's width
                if (Mathf.Abs(Between.x - Pos.x) < PushWidth) to = Pos.x + facing * PushWidth - foe.Pos.x;
                foe.rb.linearVelocity = new Vector2(Mathf.Clamp(to * 9f, -5f, 5f) * give, foe.rb.linearVelocity.y);
            }
        }

        /// <summary>The two are shut: the moon is in his hand, and everything between them has been where they met. Each charge he had makes it stronger by an eighth.</summary>
        internal void ShutTheTwo()
        {
            if (!_moonOut) return;
            Vector2 mid = Between, far = _moonAt;
            int spent = _charge;
            _charge = 0;
            MoonInHand();
            OwnsTrait("implode", mid, far - mid, NisshokuMoves.ShutsWide);
            if (PresentsCombat) { CombatAudio?.PlayAt(mid, "wpn_nisshoku_hit_eclipse", SfxKind.Counter); GameFeel.Shake(0.5f); }
            if (ctx == null) return;
            MoonLine.Clear();
            MoonLine.Add((mid, mid));
            MoonLine.Add((far, mid));
            var w = NisshokuMoves.Implosion;
            foreach (var foe in ctx.Fighters.ToArray())
            {
                if (foe == null || foe == this || !foe.isActiveAndEnabled || foe.health <= 0f || !ExternalHit.CanTarget(this, foe)) continue;
                if (!ExternalHit.FindContact(ctx.Physics, foe, MoonLine, w.radius, out var zone, out var contact)) continue;
                ExternalHit.Deliver(this, foe, MoonHit(w, foe, Mathf.RoundToInt(w.dmg * (1f + 0.125f * spent)), zone, contact, facing, NisshokuMoves.ImplodeId), out _);
            }
        }
    }
}
