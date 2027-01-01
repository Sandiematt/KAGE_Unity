using UnityEngine;
using static Kage.TakashiMoves;

namespace Kage
{
    /// <summary>
    /// Sovereign Eclipse: how his own rage art comes (the art itself is <see cref="TakashiRageArt"/>). It has a meter of its own (<see cref="TakashiVoid.Rage"/>), which fills by the blows he lands and takes.
    /// With a full one, in phase I-B from 74 % down or in the last phase between 30 and 18 %, he coils behind his shoulder and the ring of his guard blazes for 20 frames. Then he runs. Caught, Kage is in the
    /// art. Jumped over, perfectly dodged or parried, he runs past and has his back open for 42 frames. It lands once in a fight.
    /// </summary>
    public static partial class TakashiAbilities
    {
        static MoveDef _rageCatch;
        public static MoveDef RageCatchMove => _rageCatch;
        /// <summary>Health fractions between which it may come: in <see cref="MastersFlow"/>, and in <see cref="InfiniteSilence"/>.</summary>
        internal const float RageFlowFrom = .74f, RageDomainFrom = .30f, RageDomainTo = .18f;
        internal const int RageRuns = 22, RageSpent = 54;

        static MoveDef Catches()
        {
            var m = new MoveDef(RageCatch, "Sovereign Eclipse", 96).TrueTime()
                .Key(6, One(Deep().Hip(-.10f, -.36f, 9f), -.30f, 1.12f, 168f, .30f, 1.22f), Ease.OutExpo).Key(20, One(Deep().Hip(-.12f, -.40f, 11f), -.34f, 1.10f, 170f, .32f, 1.24f))
                .Key(24, One(Driven().Hip(.22f, -.22f, -16f), -.36f, 1.04f, 186f, .30f, 1.06f), Ease.OutExpo).Key(34, One(Driven().Hip(.24f, -.22f, -18f), -.38f, 1.02f, 188f, .30f, 1.04f))
                .Key(44, One(Deep(), -.20f, .98f, 200f, .40f, .78f), Ease.OutQuad).Key(74, One(Deep().Chest(-20f), -.18f, .98f, 200f, .38f, .78f)).Key(96, Drawn(), Ease.InOutQuad)
                .Travel(22, 34, 3.80f).NoPush(20, 60).Unflinching(34)
                .Blow(24, 34, HitLevel.Mid, 0, .60f, 1.28f, StrikeVector.Thrust, posture: 0f, push: .1f, radius: .20f).NoGuard()
                .Step(1, f => { FacesHim(f); TakashiVoid.Of(f)?.RageCoils(); })
                .Mark(2, TakashiCues.RageCoils).Mark(RageRuns, TakashiCues.RageRuns).Mark(RageSpent, TakashiCues.RageSpent).Fx(RageRuns, RageRuns, FxKind.Dust).Fx(RageRuns, 34, FxKind.AfterImage)
                .Gust(RageRuns, new Vector2(14f, 0f), .3f).Sword();
            // over his shoulder there is nobody to catch: a jump clears him, though the line of the blow is as high as it is
            for (int k = 24; k <= 34; k++)
                m.Step(k, f => { if (f.opponent != null && !f.opponent.Grounded && f.opponent.Pos.y - f.Floor > .70f) f.CountAsStruck(f.opponent); });
            // turned aside he reels as long as he would have been open
            m.hits[0].parriedStun = 42;
            return m;
        }

        /// <summary>
        /// The first beat of the art as a move, for the drawings and whatever times them. Nobody starts it: <see cref="TakashiRageArt"/> plays its clip by its own clock and strikes the blows, on these frames.
        /// </summary>
        internal static readonly MoveDef RageLaunchMove = new MoveDef(RageLaunch, "Sovereign Eclipse, the war hero", 86).TrueTime()
            .Key(4, One(Tall(), -.24f, 1.00f, 200f, .52f, 1.36f), Ease.OutExpo).Key(12, One(Coiled(), -.20f, 1.10f, 196f, .40f, 1.34f), Ease.InOutQuad).Key(16, One(Driven().Chest(-28f), .24f, 1.24f, 190f, .20f, 1.20f), Ease.OutExpo)
            .Key(26, One(Coiled(), -.18f, 1.06f, 198f, .44f, 1.22f), Ease.InOutQuad).Key(30, One(Leaning(), -.22f, 1.02f, 200f, .40f, 1.14f).LegN(112f, -96f, 10f), Ease.OutExpo)
            .Key(38, One(Coiled(), -.18f, 1.06f, 198f, .44f, 1.22f), Ease.InOutQuad).Key(42, One(Leaning(), -.22f, 1.02f, 200f, .40f, 1.14f).LegN(112f, -96f, 10f), Ease.OutExpo)
            .Key(50, One(Deep(), -.20f, .94f, 200f, .20f, .72f), Ease.InOutQuad).Key(54, One(Tall().Head(-16f), -.20f, 1.06f, 200f, .40f, 1.86f), Ease.OutExpo).Key(60, One(Deep(), -.20f, .96f, 200f, .24f, .80f), Ease.InOutQuad)
            .Key(66, One(P().Hip(0f, .1f, 6f).Chest(14f), -.24f, 1.20f, 196f, -.10f, 1.20f).LegN(104f, -4f, 14f).LegF(30f, -84f), Ease.OutExpo).Key(82, One(Deep(), -.10f, 1.00f, 190f), Ease.InQuad).Key(86, Drawn(), Ease.InOutQuad).Sword();

        static partial void RegisterRageArt()
        {
            _rageCatch = Catches();
            var a = Art(MastersFlow, _rageCatch, RageRuns - 2, 6.0, .5f, 4.0f, 1f, (_, kage) => kage != null && kage.Grounded && !kage.IsDown && kage.state is not FState.Hitstun);
            a.mayStart = f => TakashiVoid.Of(f) is { RageReady: true };
            a.weight = 6f;
            Also(InfiniteSilence, a.id);
        }
    }

    public sealed partial class TakashiVoid
    {
        /// <summary>What fills it: each blow he lands or takes, and each point of health that goes with it. Full at 100, which a fight has made it by 74 % of his health: slower than Kage's, who has his three or four times in a fight.</summary>
        const float PerBlow = .8f, PerDealt = .35f, PerTaken = .20f;

        float _rage;
        bool _landed, _caught;
        int _triedIn = -1, _ripe;
        /// <summary>So many frames he has stood free with a full one and Kage before him: then it comes, whatever else he had in mind. Phase I-B leaves it some twenty seconds.</summary>
        const int Patience = 40;

        /// <summary>His rage, 0 to 1 (for the HUD and for how he chooses).</summary>
        public float Rage => Mathf.Clamp01(_rage / 100f);
        /// <summary>He coils, runs, or has Kage in the art.</summary>
        internal bool InRage => _f.Art != null || Plays(_f, TakashiAbilities.RageCatchMove);

        /// <summary>He may coil now: full, in one of the two places of the fight for it, not yet landed, not tried in this phase, and the verdict is not near.</summary>
        public bool RageReady
        {
            get
            {
                if (_over || _landed || _rage < 100f || _f.Phases == null || !_f.Phases.InStance || _triedIn == _f.Phases.Index || _f.ForcedMove != null || _owed || SinceVerdict < AfterTheArt || _silence > .85f) return false;
                float left = _f.health / Mathf.Max(1f, _f.maxHealth);
                return _f.Phases.Index switch
                {
                    TakashiAbilities.MastersFlow => left <= TakashiAbilities.RageFlowFrom,
                    TakashiAbilities.InfiniteSilence => left <= TakashiAbilities.RageDomainFrom && left > TakashiAbilities.RageDomainTo,
                    _ => false,
                };
            }
        }

        /// <summary>Made in the middle of a fight: the blows he has taken until then count.</summary>
        void SeedRage() => _rage = Mathf.Min(100f, (_f.maxHealth - _f.health) * PerTaken * 1.6f);

        void BeginsRage() => (_rage, _landed, _caught, _triedIn) = (0f, false, false, -1);

        void Struck(in CombatEvent e)
        {
            if (e.MoveId == TakashiAbilities.RageCatch) { _caught = true; return; }
            if (_f.Art == null) _rage = Mathf.Min(100f, _rage + PerBlow + e.Damage * PerDealt);
        }

        void TookOne(in CombatEvent e)
        {
            _rage = Mathf.Min(100f, _rage + PerBlow + e.Damage * PerTaken);
            if (e.Source == _f.opponent) RingEmpties();
        }

        /// <summary>He coils: the meter is gone, whatever comes of it.</summary>
        internal void RageCoils()
        {
            (_rage, _triedIn) = (0f, _f.Phases != null ? _f.Phases.Index : 0);
            Clear();
            TakashiDomain.Flare(_f, 1f, 40);
            _f.ArtHud?.TakashiRageWarning(.42f);
        }

        /// <summary>The shoulder has met him, in this very frame: the world stops, and the art begins.</summary>
        void TickRage()
        {
            if (_f.Art != null) _artEnded = Now;
            if (RageReady && _f.state is FState.Idle or FState.Walk or FState.Run or FState.Crouch && _f.opponent is { Grounded: true, IsDown: false, controlEnabled: true } k && _f.controlEnabled
                && k.state is not (FState.Hitstun or FState.Thrown or FState.Ultimate) && Mathf.Abs(k.Pos.x - _f.Pos.x) is > .5f and < 4f)
            {
                if (++_ripe >= Patience) _f.QueueForcedMove(TakashiAbilities.RageCatchMove);
            }
            else if (!RageReady) _ripe = 0;
            if (!_caught) return;
            _caught = false;
            if (_f.opponent == null || !Plays(_f, TakashiAbilities.RageCatchMove)) return;
            if (!_f.CastArt(new TakashiRageArt(), _f.opponent)) return;
            _landed = true;
            _silence = 0f;
        }
    }
}
