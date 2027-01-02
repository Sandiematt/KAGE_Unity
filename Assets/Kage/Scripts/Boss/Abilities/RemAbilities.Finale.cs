using UnityEngine;
using static Kage.CorruptedRemMoves;
using static Kage.RemAbilities;

namespace Kage
{
    /// <summary>Tenfold Eclipse, once, at 15 %. The phase controller calls the first move and remembers when it took hold.</summary>
    public static partial class RemAbilities
    {
        public static MoveDef BeatsMove { get; private set; }
        public static MoveDef SpentMove { get; private set; }
        public static MoveDef BrokenMove { get; private set; }

        static partial void RegisterFinale()
        {
            TenfoldMove = new MoveDef(TenfoldEclipse, "Tenfold Eclipse", 90).TrueTime()
                .Key(9, Deep()).Key(24, Hands(Afloat(), .5f, 1.6f, -.45f, 1.5f)).Key(36, Hangs()).Key(90, Hangs())
                .Floats((9, 0f), (30, 2.60f), (90, 2.60f)).Armour(0, 23).Invuln(24, 90).NoPush(9, 90)
                .Step(0, TurnsToHim).Step(9, f => Shows(f, RemCues.TenfoldRises, f.Pos, 21f / 60f, follow: f.transform))
                .Step(36, f => Shows(f, RemCues.TenfoldShuts, f.Pos, 304f / 60f));

            BeatsMove = new MoveDef(TenfoldBeats, "Tenfold Eclipse, the ten", 250).TrueTime()
                .Key(12, Hangs()).Floats((0, 2.60f), (250, 2.60f)).Invuln(0, 250).NoPush(0, 250)
                .Step(AkariFight.JudgmentFloorAt, f => RemMind.Of(f)?.TenthGround())
                // Branch per fighter. Never change the shared definition of the next move.
                .Step(250, f => { if (RemMind.Peek(f)?.TenAnswered == true && f.opponent != null && f.opponent.health > 0f) f.StartMove(BrokenMove); });
            for (int i = 0; i < AkariFight.Beats.Length; i++)
            {
                int n = i, at = AkariFight.BeatFrame(i);
                BeatsMove.Key(at - 6, Hands(Afloat(), .38f, 1.72f, -.28f, 1.68f))
                    .Key(at, n % 2 == 0 ? Claw(Afloat(), .7f, .75f) : Fist(Afloat(), .7f, .75f), Ease.OutExpo)
                    .Step(at - AkariFight.BeatShown, f => RemMind.Of(f)?.SendBeat(n, at));
            }
            BeatsMove.Key(250, Hangs());

            SpentMove = new MoveDef(TenfoldSpent, "Tenfold Eclipse, over", 110).TrueTime()
                .Key(14, Deep()).Key(60, Deep()).Key(98, Hangs()).Key(110, Hangs())
                .Floats((0, 2.60f), (14, 0f)).Invuln(0, 13).NoPush(0, 14)
                .Step(14, f => RemMind.Of(f)?.Lands(false));

            BrokenMove = new MoveDef(TenfoldBroken, "The Mask Breaks", 170).TrueTime()
                .Key(2, Leaning().Head(30f), Ease.OutExpo).Key(16, Leaning()).Key(30, Deep().Head(-22f))
                .Key(150, Deep().Head(-14f)).Key(170, Hangs())
                .Floats((0, 2.60f), (16, 2.60f), (30, 0f)).Invuln(0, 29).NoPush(0, 30).Unflinching(30, 149)
                .Mark(2, RemCues.MaskBreaks).Step(30, f => RemMind.Of(f)?.Lands(true));

            GonryuCues.Beats(TenfoldMove, 36).ThenAgainst(BeatsMove);
            GonryuCues.Beats(BeatsMove, AkariFight.FirstBeat).ThenAgainst(SpentMove);
            GonryuCues.Beats(SpentMove, 14);
            GonryuCues.Beats(BrokenMove, 2);

            // Forced escapes and the shared AI also ask AbilityReady. Keep the full opening even if he takes a string on his knees.
            foreach (string id in Kits[Eclipse])
            {
                var art = AbilityCatalog.Get(id);
                var allowed = art.mayStart;
                bool longMove = id is EclipsePrison or EclipseCollapse or VoidRain or FivefoldVerdict;
                art.mayStart = f => !InTenfold(f) && !Plays(f, TenfoldBroken) && (allowed == null || allowed(f))
                    && (RemMind.Peek(f) is not { } mind || mind.Fair(art.move) && (!longMove || !mind.LastWasLong));
            }
        }
    }

    public sealed partial class RemMind
    {
        /// <summary>Bit 0 is the first. Standing on ivory answers the tenth but isn't a parry.</summary>
        public int TenfoldParries { get; private set; }
        public bool TenthSpared { get; private set; }
        public bool TenAnswered => (TenfoldParries & 511) == 511 && (TenthSpared || (TenfoldParries & 512) != 0);
        public bool MaskBroken { get; private set; }
        float _beforeTenfold, _heldForTen;
        bool _tenStarted;
        int _lastBeat;

        partial void EntersFinale(int phase)
        {
            if (phase == Predator) OverFinale();
            // A heavy blow cannot skip the last stand. A floor set by the story stays its own.
            if (_heldForTen > 0f || _f.maxHealth <= 0f) return;
            float floor = _f.maxHealth * TenfoldAt;
            if (_f.healthFloor >= floor || _f.health < floor) return;
            _beforeTenfold = _f.healthFloor;
            _f.healthFloor = _heldForTen = floor;
        }

        void LetGo()
        {
            if (_heldForTen > 0f && Mathf.Approximately(_f.healthFloor, _heldForTen)) _f.healthFloor = _beforeTenfold;
            _heldForTen = 0f;
        }

        partial void HearsFinale(CombatEvent e)
        {
            if (e.Source != _f || e.Type != CombatEventType.MoveStarted) return;
            if (e.MoveId == TenfoldEclipse)
            {
                Clear(_f);
                _tenStarted = true;
                (TenfoldParries, TenthSpared, MaskBroken) = (0, false, false);
                _f.EasePosture(_f.PostureMax);
            }
            if (e.MoveId == TenfoldBroken) MaskBroken = true;
            if (e.MoveId == TenfoldBeats) _lastBeat = 0;
        }

        internal void TenthGround() => Ivory(RemCues.TenfoldGround, AkariFight.BeatFrame(9));

        internal void SendBeat(int n, int frame)
        {
            if (Kage == null || _over) return;
            // The arms keep Akari's rhythm. The two eleven-frame intervals each give the incoming strike one more frame of flight.
            var h = Lay(Mathf.Max(frame, _lastBeat + Apart), Deck(Kage.Pos.x), new Vector2(n == 9 ? 3f : 1.5f, 6f), EclipseHit(n == 9 ? 11 : 4, way: StrikeVector.HighOverhead),
                null, RemCues.TenfoldStrikes, 24, MeetsBeat);
            if (h == null) return;
            _lastBeat = _f.moveFrame + h.TelegraphFrames;
            h.Tag = n;
            Vector2 from = _f.Pos + new Vector2((n % 2 == 0 ? .45f : -.45f) * _f.facing, 1.45f);
            Directed(RemCues.TenfoldComes, from, (TakashiVoid.ChestOf(Kage) - from).normalized, h.Def.size, h.TelegraphFrames, follow: h.transform);
        }

        void MeetsBeat(Hazard h, Fighter who)
        {
            if (who != Kage || h.Tag is not int n) return;
            if (n == 9 && OnIvory(who)) { TenthSpared = true; return; }
            if (Pale(h, who, Vector2.down) != HitResult.Parried) return;
            TenfoldParries |= 1 << n;
            Shows(_f, RemCues.TenfoldTurned, who.LastParryContact);
        }

        internal void Lands(bool broken)
        {
            _tenStarted = false;
            LetGo();
            if (broken) _f.KneelsForTenfold(Kage, 120);
            Shows(_f, RemCues.TenfoldLands, Deck(_f.Pos.x), (broken ? 120f : 46f) / 60f);
            Shows(_f, RemCues.TenfoldEnds, _f.Pos);
        }

        partial void TickFinale()
        {
            if (!_tenStarted || InTenfold(_f) || Plays(_f, TenfoldSpent) || Plays(_f, TenfoldBroken)) return;
            // The phase controller retries a wind-up interrupted before 24. Once spent, never leave a health floor behind.
            if (_f.Phases?.LastStandSpent == true) LetGo();
            _tenStarted = false;
            Shows(_f, RemCues.TenfoldEnds, _f.Pos);
        }

        partial void OverFinale()
        {
            LetGo();
            (TenfoldParries, TenthSpared, MaskBroken, _tenStarted) = (0, false, false, false);
        }
    }

    public partial class Fighter
    {
        // The break has its own 120-frame kneeling clip. Ordinary BreakGuard would replace that move with Hitstun.
        internal void KneelsForTenfold(Fighter by, int frames)
        {
            Posture = PostureMax * Mathf.Clamp01(Tuning.Get<GuardTuning>().postureAfterBreak);
            _postureIdle = 0;
            _guardBreakLeft = frames;
            ctx.Events.Publish(CombatEvent.GuardBroken(ctx.Clock.Frame, by, this, TenfoldBeats, -1, PostureMax, Pos + Vector2.up));
        }
    }
}
