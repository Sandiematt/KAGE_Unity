using System.Collections.Generic;
using UnityEngine;
using static Kage.TakashiMoves;

namespace Kage
{
    public static partial class TakashiAbilities
    {
        /// <summary>The frames of <see cref="SwordRush"/>: the sky answers, he points and they come, the first strikes, how far apart those are that are meant for Kage, and the great one.</summary>
        public const int RushCalls = 18, RushComes = 48, RushFirst = 78, RushEvery = 13, RushGreat = 158;

        /// <summary>
        /// Sword Rush: the burning sword goes up, and the swords that hang in the domain's sky gather over the two of them. Then he points it at Kage, and they come down on him, one after the other, and a great one last
        /// (<see cref="TakashiVoid.Rallies"/>). He stands still for all of it. Whoever gets to him after he has pointed and strikes him out of it has stopped the rest.
        /// </summary>
        static MoveDef Rushes() => new MoveDef(SwordRush, "Sword Rush", 168).TrueTime()
            .Key(10, One(Tall(), .10f, 1.46f, 62f, .26f, .90f), Ease.OutQuad).Key(RushCalls, One(Tall().Chest(13f).Head(-14f), .12f, 1.80f, 88f, .30f, .88f), Ease.OutQuad).Key(44, One(Tall().Chest(15f).Head(-15f), .10f, 1.82f, 100f, .30f, .88f))
            .Key(RushComes + 1, Point(Driven(), 2.60f, 1.40f, 3f), Ease.OutExpo).Key(146, Point(Driven(), 2.58f, 1.38f, 2f)).Key(168, Drawn(), Ease.InOutQuad)
            .Step(0, FacesHim).Step(RushCalls, f => TakashiVoid.Of(f)?.Rallies())
            .Armour(6, RushComes + 2).Mark(RushCalls, TakashiCues.RushCalls).Mark(RushComes, TakashiCues.RushComes).Fx(5, 5, FxKind.Glint)
            .Gust(RushCalls, new Vector2(0f, 9f), .3f).Gust(RushComes, new Vector2(9f, -6f), .3f).Sword();

        /// <summary>What one of them strikes with. Light: it is there to move Kage. And the great one, which floors him.</summary>
        internal static readonly HitWindow SwordFalls = new()
        {
            dmg = 5, level = HitLevel.Mid, kb = new Vector2(1.1f, 0f), stun = 18, hitstop = 5, shake = .16f, sword = true, postureMul = .5f, keepsFeet = true, strikeVector = StrikeVector.HighOverhead,
        };
        internal static readonly HitWindow GreatSwordFalls = new()
        {
            dmg = 11, level = HitLevel.Mid, kb = new Vector2(3.0f, 1.6f), stun = 28, hitstop = 10, shake = .38f, sword = true, heavy = true, knockdown = true, postureMul = .8f, strikeVector = StrikeVector.HighOverhead,
        };
    }

    /// <summary>One sword of a <see cref="TakashiAbilities.SwordRush"/>.</summary>
    internal sealed class TakashiSkySword
    {
        public int number;
        public bool great;
        /// <summary>In his own time: it is over them, and it strikes.</summary>
        public int born, strikes;
        /// <summary>Where it waits, and how far beside Kage it comes down: 0 for one that is meant for him.</summary>
        public Vector2 waits;
        public float beside;
        /// <summary>World x it comes down on. One that is meant for him goes with him until it is fixed.</summary>
        public float x;
        /// <summary>Its point, and the way from there to its hilt.</summary>
        public Vector2 tip, up = Vector2.up;
        /// <summary>From its mark on the deck to its blow: 0 to 1. How far it has come down, the same.</summary>
        public float near, falls;
        public bool called, marked, locked, struck, parried, met;
        /// <summary>Frames since it struck.</summary>
        public int stands;
        /// <summary>Metres to either side that it strikes, how wide its mark is, and how long it is.</summary>
        public float Half => great ? .36f : .17f;
        public float Ring => great ? .98f : .46f;
        public float Long => great ? 2.5f : 1.3f;
        public int Warns => great ? TakashiVoid.GreatWarns : TakashiVoid.Warns;
        public int Fixed => great ? TakashiVoid.GreatFixed : TakashiVoid.Fixed;
    }

    /// <summary>
    /// What <see cref="TakashiAbilities.SwordRush"/> brings down. Five swords are meant for Kage, five more fall beside him into the ways out, and a great one ends it.
    /// <list type="bullet">
    /// <item>Each is heard and seen as it joins the row over them, a third of a second and more before he points.</item>
    /// <item>Each has a mark on the mirror for <see cref="Warns"/> frames. One that is meant for Kage goes where he walks, and for the last <see cref="Fixed"/> it is fixed, ring and all: a step is out of it, and so is a dash.</item>
    /// <item>A guard holds it. A parry breaks it and costs Takashi posture; they are far enough apart for a fresh press each.</item>
    /// <item>One that has struck him lets him go: none of the small ones does again until he can move. The great one always counts, and leaves him the time to raise his guard.</item>
    /// </list>
    /// Nothing falls out of this sky by itself (the owner, 2027-01-02: "one of his abilities, not just random swords coming").
    /// </summary>
    public sealed partial class TakashiVoid
    {
        internal const int Warns = 34, Fixed = 16, GreatWarns = 46, GreatFixed = 20;
        const int Falling = 6, Strikes_ = 4, Spares = 26;
        /// <summary>How long one stands in the mirror, for its effects.</summary>
        internal const int Stays = 54;
        /// <summary>It keeps up with a walk, not with a run.</summary>
        const float Follows = 3.1f / 60f;
        /// <summary>Of his posture, what one that is turned aside costs him, and the great one.</summary>
        const float ParryCosts = .05f, GreatParryCosts = .14f;
        /// <summary>Which place of the row each has, so that they come from everywhere and not from one end to the other, and how far beside Kage those fall that are not meant for him.</summary>
        static readonly int[] Places = { 5, 1, 7, 3, 9, 0, 4, 8, 2, 6 };
        static readonly float[] Beside = { 1.75f, -1.9f, -1.35f, 2.3f, 1.45f };

        /// <summary>The swords of the rush he has called, until each has struck.</summary>
        internal readonly List<TakashiSkySword> Rush = new();
        int _sparedTo;
        CameraRig _opened;

        /// <summary>The frames since he called them, -1 without any.</summary>
        public int RushAge { get; private set; } = -1;

        bool Calls => Plays(_f, AbilityCatalog.Get(TakashiAbilities.SwordRush)?.move);

        bool MayRush(Fighter kage) => TakashiAbilities.In(_f, TakashiAbilities.InfiniteSilence) && !TakashiAbilities.InVerdict(_f) && !TakashiAbilities.InBroken(_f) && !InRage && _f.ForcedMove == null &&
            kage != null && kage.controlEnabled && kage.state is not (FState.KO or FState.Victory or FState.Intro or FState.Thrown or FState.Ultimate);

        /// <summary>He has called them.</summary>
        internal void Rallies()
        {
            var kage = _f.opponent;
            if (_over || !MayRush(kage)) return;
            Rush.Clear();
            (RushAge, _sparedTo) = (0, 0);
            float middle = (_f.Pos.x + kage.Pos.x) * .5f, wide = Mathf.Clamp(Mathf.Abs(_f.Pos.x - kage.Pos.x) + 1.8f, 5.2f, 9f);
            for (int n = 0; n <= Places.Length; n++)
            {
                bool great = n == Places.Length, his = n % 2 == 0;
                float place = great ? .5f : Places[n] / (Places.Length - 1f);
                int at = great ? TakashiAbilities.RushGreat : TakashiAbilities.RushFirst + n / 2 * TakashiAbilities.RushEvery + (his ? 0 : TakashiAbilities.RushEvery / 2 + 1);
                Rush.Add(new TakashiSkySword
                {
                    number = n, great = great, born = Now + 2 * n, strikes = Now + at - TakashiAbilities.RushCalls, beside = great || his ? 0f : Beside[n / 2] * _f.facing,
                    waits = new Vector2(middle + (place - .5f) * wide, _f.Floor + (great ? 3.15f : 2.60f + .38f * Mathf.Sin(Mathf.PI * place) + (n % 2 == 0 ? .12f : 0f))),
                });
            }
            TakashiDomain.Rally(_f, true);
            if (Shown) Vfx.I.TakashiSwordRush(_f, this);
        }

        /// <summary>None of them comes any more: what is in the air goes out.</summary>
        void RushStops()
        {
            if (Rush.Count > 0 && Shown) foreach (var s in Rush) GoesOut(s);
            Rush.Clear();
            RushAge = -1;
            TakashiDomain.Rally(_f, false);
            FrameRush();
        }

        void GoesOut(TakashiSkySword s) { if (Shown && s.called && !s.struck) Vfx.I.TakashiSwordGoesOut(s); }

        void TickRush(bool runs, bool kagesArt)
        {
            if (Rush.Count == 0) { if (_opened != null) FrameRush(); return; }
            var kage = _f.opponent;
            if (kagesArt || !MayRush(kage)) { RushStops(); return; }
            if (!runs) return;
            RushAge++;
            bool calls = Calls;
            for (int i = 0; i < Rush.Count; i++)
            {
                var s = Rush[i];
                // he was struck out of it: what is not fixed yet stays in the sky
                if (!calls && !s.locked) { GoesOut(s); Rush.RemoveAt(i--); continue; }
                if (Now < s.born) continue;
                if (!s.struck) Comes(s, kage);
                if (!s.struck) continue;
                if (++s.stands <= Strikes_ && !s.met) Meets(s, kage);
                if (s.stands >= Strikes_) Rush.RemoveAt(i--);
            }
            if (Rush.Count == 0) { RushStops(); return; }
            FrameRush();
        }

        void Comes(TakashiSkySword s, Fighter kage)
        {
            float floor = _f.Floor;
            int left = s.strikes - Now;
            if (!s.called)
            {
                s.called = true;
                TakashiDomain.Detach(_f, s.waits.x);
                Sound(s.waits, "boss_takashi_domain_gathers", s.great ? 1f : .8f, s.great ? .7f : 1f + .05f * s.number);
            }
            s.near = Mathf.Clamp01(1f - left / (float)s.Warns);
            if (left <= s.Warns)
            {
                if (!s.marked)
                {
                    s.marked = true;
                    s.x = Mathf.Clamp(kage.Pos.x + s.beside, _f.StageLeft, _f.StageRight);
                }
                if (!s.locked && left > s.Fixed) { if (s.beside == 0f) s.x = Mathf.Clamp(Mathf.MoveTowards(s.x, kage.Pos.x, Follows), _f.StageLeft, _f.StageRight); }
                else if (!s.locked)
                {
                    s.locked = true;
                    Sound(new Vector2(s.x, floor), "boss_takashi_domain_dives", s.great ? 1f : .85f, s.great ? .72f : 1f + .03f * s.number);
                }
            }
            // over them, its point down; once it has a mark it is over that, a little to the side it came from, and looks at it
            float age = Now - s.born, comes = 1f - Mathf.Pow(1f - Mathf.Clamp01(age / 14f), 3f);
            Vector2 foot = new(s.x, floor), over = s.waits + Vector2.up * (2.6f * (1f - comes) + .05f * Mathf.Sin(Now * .09f + s.number * 1.7f));
            if (s.marked)
            {
                float aims = KMath.Smooth01(Mathf.Clamp01((s.Warns - left) / (float)(s.Warns - s.Fixed)));
                over.x = Mathf.Lerp(s.waits.x, s.x + Mathf.Clamp(s.waits.x - s.x, -.95f, .95f) * (s.great ? .5f : 1f), aims);
                over.y += .28f * Mathf.Clamp01(1f - (left - Falling) / 10f);       // it draws back before it comes
                s.up = Vector2.Lerp(Vector2.up, (over - foot).normalized, aims).normalized;
            }
            s.falls = Mathf.Clamp01(1f - left / (float)Falling);
            s.tip = Vector2.Lerp(over, foot - s.up * .22f, s.falls * s.falls);
            if (left > 0) return;
            s.struck = true;
            if (Shown) Vfx.I.TakashiSwordStrikes(_f, s);
            Sound(foot, s.great ? "boss_takashi_domain_deck" : "boss_takashi_domain_sticks", 1f, s.great ? .9f : 1f + .03f * (s.number % 3));
            TakashiDomain.Ripple(_f, s.x, s.great ? 1f : .6f);
            GameFeel.Shake(s.great ? .36f : .09f);
        }

        void Meets(TakashiSkySword s, Fighter kage)
        {
            if (!s.great && Now < _sparedTo || kage.IsDown || kage.state == FState.Launched) return;
            Vector2 foot = new(s.x, _f.Floor);
            var result = Strikes(s.great ? TakashiAbilities.GreatSwordFalls : TakashiAbilities.SwordFalls, TakashiAbilities.SwordRush, foot + s.up * 2.3f, foot + s.up * .1f, s.Half);
            if (result == null) return;
            s.met = true;
            if (result == HitResult.Hit) _sparedTo = Now + Spares;
            if (result is not (HitResult.Parried or HitResult.Countered)) return;
            s.parried = true;
            _f.AddPosture(_f.PostureMax * (s.great ? GreatParryCosts : ParryCosts), kage, TakashiAbilities.SwordRush);
            if (Shown) Vfx.I.TakashiSwordBreaks(_f, s);
        }

        /// <summary>The picture opens far enough for the whole row over them, and comes home after the last.</summary>
        void FrameRush()
        {
            var kage = _f.opponent;
            if (Rush.Count == 0 || kage == null || !_f.PresentsCombat || _ctx.Camera == null)
            {
                if (_opened != null) _opened.LetGo(this);
                _opened = null;
                return;
            }
            _opened = _ctx.Camera;
            _opened.Contain(this, Mathf.Min(_f.Pos.x, kage.Pos.x) - 1.3f, Mathf.Max(_f.Pos.x, kage.Pos.x) + 1.3f, _f.Floor + 4.3f);
        }
    }
}
