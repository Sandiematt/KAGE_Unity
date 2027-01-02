using System.Collections.Generic;
using UnityEngine;
using static Kage.CorruptedRemMoves;
using static Kage.RemAbilities;

namespace Kage
{
    /// <summary>Phase III: what was Takashi's.</summary>
    public static partial class RemAbilities
    {
        static partial void RegisterSeverance()
        {
            var threads = new MoveDef(VoidThreads, "Void Threads", 112).TrueTime()
                .Key(10, Claw(Tall(), .7f, 1.4f)).Key(20, Claw(Wide(), .7f, 1.65f)).Key(28, Claw(Wide(), .7f, 1.26f))
                .Key(36, Claw(Wide(), .7f, .9f)).Key(59, Claw(Wide(), .7f, .9f)).Key(60, Coiled(), Ease.OutExpo).Key(112, Hangs())
                .NoPush(20, 62).Step(20, f => RemMind.Of(f)?.HangThread(0)).Step(28, f => RemMind.Of(f)?.HangThread(1))
                .Step(36, f => RemMind.Of(f)?.HangThread(2)).Silence(38, 60).Mark(60, RemCues.ThreadSnap)
                .Step(60, f => RemMind.Of(f)?.SnapThreads());
            Art(Eclipse, threads, 20, 16, 0f, 10f, .84f).weight = 1.04f;

            var spires = new MoveDef(ShatteredAbyss, "Shattered Abyss", 104).TrueTime()
                .Key(12, Tall().FootN(.35f, .77f)).Key(20, Deep(), Ease.OutExpo).Key(48, Wide()).Key(84, Driven()).Key(104, Hangs())
                .Step(20, f => Shows(f, RemCues.AbyssVeins, f.Pos, 64f / 60f)).NoPush(24, 85)
                .Step(24, f => RemMind.Of(f)?.Spire(48)).Step(42, f => RemMind.Of(f)?.Spire(66)).Step(60, f => RemMind.Of(f)?.Spire(84));
            Art(Eclipse, spires, 20, 16, 0f, 11f, 1f);

            var rain = new MoveDef(VoidRain, "Void Rain", 168).TrueTime()
                .Key(18, Hands(Tall(), .3f, 1.9f, -.15f, 1.85f)).Key(44, Hands(Tall(), .3f, 1.9f, -.15f, 1.85f))
                .Key(48, Claw(Driven(), .7f, 1.3f), Ease.OutExpo).Key(130, Claw(Wide(), .65f, 1.3f)).Key(158, Deep()).Key(168, Hangs())
                .Step(18, f => RemMind.Of(f)?.CallRain()).Mark(48, RemCues.RainComes);
            for (int i = 0; i <= 5; i++)
            {
                int pair = i, at = i == 5 ? TakashiAbilities.RushGreat : TakashiAbilities.RushFirst + i * TakashiAbilities.RushEvery;
                rain.Step(at - (pair == 5 ? TakashiVoid.GreatFixed : TakashiVoid.Fixed), f => RemMind.Of(f)?.AimRain(pair, at));
            }
            Art(Eclipse, rain, 48, 26, .6f, 13f, .78f, SetPiece).weight = .78f;

            var five = new MoveDef(FivefoldVerdict, "Fivefold Verdict", 176).TrueTime()
                .Key(14, Coiled()).Key(36, Hangs()).Key(48, Claw(Afloat(), .7f, 1.25f)).Key(122, Claw(Afloat(), .7f, 1.15f))
                .Key(140, Deep()).Key(176, Hangs())
                .Floats((14, 0f), (36, 2.20f), (128, 2.20f), (140, 0f)).NoPush(14, 140)
                .Step(14, f => RemMind.Of(f)?.RiseToJudge()).Step(140, f => RemMind.Of(f)?.EndFive());
            for (int i = 0; i < TakashiAbilities.Judgments.Length; i++)
            {
                int n = i, at = 64 + TakashiAbilities.Judgments[i] - TakashiAbilities.Judgments[0];
                // One pale line at a time, even on the last two beats.
                five.Step(at - RemLines.PaleWarns, f => RemMind.Of(f)?.Judge(n, at));
            }
            Art(Eclipse, five, 48, 26, .6f, 12f, .76f, SetPiece).weight = .76f;

            var titan = new MoveDef(ShadowTitanClaw, "The Arms Behind Him", 110).TrueTime()
                .Key(18, Coiled()).Key(28, Claw(Driven(), 1.60f, 1.20f)).Key(40, Hands(Tall(), .5f, 1.62f, -.54f, 1.6f))
                .Key(62, Claw(Deep(), .6f, .5f)).Key(84, Claw(Driven(), .6f, .3f)).Key(110, Hangs())
                .Travel(18, 28, .40f).Rend(28, 32, HitLevel.Mid, 8, 1.60f, 1.20f, push: 1.8f, stun: 12)
                .Step(40, f => RemMind.Of(f)?.RaiseArms()).Step(63, f => RemMind.Of(f)?.Sweep());
            Art(Eclipse, titan, 18, 15, 0f, 4.7f, 1f);
        }
    }

    public sealed partial class RemMind
    {
        // Positions and lengths in world metres, directions unit vectors, times on the fight clock.
        public readonly struct ThreadLine
        {
            public readonly Vector2 Centre, Direction;
            public readonly float Length, HalfWidth;
            public readonly int From, Opens;
            internal ThreadLine(Vector2 deck, float angle, int now, int opens)
            {
                Direction = KMath.Dir(angle);
                // All three cross chest height on their mark. At a wall a single step clears the fan.
                (Centre, Length, HalfWidth, From, Opens) = (deck + Vector2.up + Direction * .8f, 3.6f, .15f, now, opens);
            }
        }

        readonly List<ThreadLine> _threads = new(3);
        public IReadOnlyList<ThreadLine> Threads => _threads;

        void Directed(string cue, Vector2 centre, Vector2 dir, Vector2 size, int frames, bool doom = false, Transform follow = null)
        {
            if (_f.PresentsCombat) EffectCues.Play(cue, centre, new CueArgs
            {
                owner = _f, dir = dir, scale = 1f, size = size, seconds = frames / 60f, noGuard = doom, follow = follow,
            });
        }

        internal void HangThread(int n)
        {
            if (Kage == null || _over) return;
            if (n == 0)
            {
                _threads.Clear();
                // One opening, even where all three cross. A step past the outside thread always clears the cut.
                Lay(60, Across, Whole, EclipseHit(13, true, 20, 2f), null, null, canHit: InThreads);
            }
            float x = Mathf.Clamp(Kage.Pos.x, _f.StandMin, _f.StandMax);
            var line = new ThreadLine(Deck(x), 82f + n * 8f, Now, Now + _f.TicksUntil(60));
            _threads.Add(line);
            Directed(RemCues.ThreadHangs, line.Centre, line.Direction, new Vector2(line.Length, 2f * line.HalfWidth), line.Opens - Now, true);
        }

        bool InThreads(Hazard h, IHittable t)
        {
            if (t is not Fighter k) return false;
            foreach (var line in _threads)
            {
                var d = line.Direction;
                float y = Mathf.Clamp(k.Pos.y + 1f, h.transform.position.y, h.transform.position.y + line.Length);
                float x = line.Centre.x + (y - line.Centre.y) * d.x / d.y;
                if (Mathf.Abs(k.Pos.x - x) <= line.HalfWidth + .20f) return true;
            }
            return false;
        }

        internal void SnapThreads()
        {
            foreach (var line in _threads)
                Directed(RemCues.ThreadOpens, line.Centre, line.Direction, new Vector2(line.Length, 2f * line.HalfWidth), 1, true);
        }

        internal void Spire(int at)
        {
            if (Kage == null) return;
            // Tick one is the frame the mark is laid. It follows through at - 16, then stays put.
            Lay(at, Deck(Kage.Pos.x), new Vector2(.46f, 2.7f), EclipseHit(7, true, 5, .45f, StrikeVector.Upward),
                RemCues.SpireMark, RemCues.SpireStands, 9, canHit: FeetInside);
        }

        public sealed class RainSpear
        {
            public int Number { get; internal set; }
            public bool Great => Number == 10;
            public Vector2 Waits { get; internal set; }
            public Vector2 Ground { get; internal set; }
            public int Born { get; internal set; }
            public int Falls { get; internal set; }
            public int Strikes { get; internal set; }
            public bool Parried { get; internal set; }
            public float HalfWidth => Great ? .64f : .36f;
            internal int StrikeFrame => Great ? TakashiAbilities.RushGreat : TakashiAbilities.RushFirst + Number / 2 * TakashiAbilities.RushEvery;
        }
        readonly List<RainSpear> _spears = new(11);
        public IReadOnlyList<RainSpear> Spears => _spears;

        internal void CallRain()
        {
            if (Kage == null || _over) return;
            _spears.Clear();
            float mid = CentreFor((_f.Pos.x + Kage.Pos.x) * .5f, 3.2f);
            for (int i = 0; i < 11; i++)
            {
                int strike = Now + _f.TicksUntil(i == 10 ? TakashiAbilities.RushGreat : TakashiAbilities.RushFirst + i / 2 * TakashiAbilities.RushEvery);
                float dx = i == 10 ? 0f : (i * 7 % 10 - 4.5f) * .68f;
                _spears.Add(new RainSpear
                {
                    Number = i, Waits = Deck(mid + dx) + Vector2.up * (i == 10 ? 3.8f : 3.4f - Mathf.Abs(dx) * .22f),
                    Ground = Deck(Kage.Pos.x), Born = Now + 2 * i, Falls = strike - (i == 10 ? TakashiVoid.GreatFixed : TakashiVoid.Fixed), Strikes = strike,
                });
            }
            Shows(_f, RemCues.RainCalls, Deck(mid), 140f / 60f, new Vector2(6.8f, 3.8f));
        }

        float BesideRain(float x, int pair)
        {
            float off = (pair % 2 == 0 ? 1f : -1f) * _f.facing * 1.9f;
            return x + off < _f.StandMin || x + off > _f.StandMax ? x - off : x + off;
        }

        internal void AimRain(int pair, int at)
        {
            if (_spears.Count != 11 || Kage == null || _over) return;
            int index = pair * 2;
            bool great = pair == 5;
            for (int i = index; i <= (great ? index : index + 1); i++)
            {
                var s = _spears[i];
                s.Ground = Deck(i == index ? Kage.Pos.x : BesideRain(Kage.Pos.x, pair));
                Directed(RemCues.SpearFalls, s.Ground, (s.Ground - s.Waits).normalized, new Vector2(2f * s.HalfWidth, s.Waits.y - s.Ground.y), at - _f.moveFrame);
            }
            // The exit and the place he stood are the two prongs of one blow. He can never take both.
            var h = Lay(at, Across, Whole, EclipseHit(great ? 11 : 5, stun: great ? 18 : 5, way: StrikeVector.HighOverhead), null, null, touch: RainHits);
            if (h != null) h.Tag = _spears[index];
        }

        void RainHits(Hazard h, Fighter who)
        {
            if (who != Kage || h.Tag is not RainSpear spear || _spears.Count != 11) return;
            if (Mathf.Abs(who.Pos.x - spear.Ground.x) > spear.HalfWidth && !spear.Great) spear = _spears[spear.Number + 1];
            if (Mathf.Abs(who.Pos.x - spear.Ground.x) > spear.HalfWidth) return;
            if (Pale(h, who, Vector2.down) != HitResult.Parried) return;
            spear.Parried = true;
            Shows(_f, RemCues.SpearTurned, who.LastParryContact);
        }

        void RainMoves()
        {
            if (!Plays(_f, VoidRain) || Kage == null) { _spears.Clear(); return; }
            foreach (var s in _spears)
            {
                int left = s.StrikeFrame - _f.moveFrame;
                if (left < 0) continue;
                s.Strikes = Now + left;
                s.Falls = s.Strikes - (s.Great ? TakashiVoid.GreatFixed : TakashiVoid.Fixed);
                if (Now < s.Falls) s.Ground = Deck(s.Number % 2 == 0 ? Kage.Pos.x : BesideRain(Kage.Pos.x, s.Number / 2));
                if (left == 0 && _ctx.Clock.Advances(_f) && !s.Parried)
                    Directed(s.Great ? RemCues.PillarFalls : RemCues.SpearStrikes, s.Ground, Vector2.down, new Vector2(2f * s.HalfWidth, s.Waits.y - s.Ground.y), 1);
            }
        }

        public int RendsParried { get; private set; }
        static readonly float[] Rends = { -14f, 31f, -58f, 62f, 0f };
        internal void RiseToJudge()
        {
            RendsParried = 0;
            Shows(_f, RemCues.VerdictRises, _f.Pos, 22f / 60f, follow: _f.transform);
        }
        internal void Judge(int n, int at)
        {
            if (Kage == null || _over) return;
            var dir = KMath.Dir(Rends[n]);
            dir.x *= _f.facing;
            var centre = TakashiVoid.ChestOf(Kage);
            var h = Lay(at, Deck(centre.x), new Vector2(8f, 6f), EclipseHit(5, way: StrikeVector.Thrust), null, RemCues.RendOpens, touch: JudgeHit);
            if (h == null) return;
            h.Tag = (centre, dir);
            Directed(RemCues.RendShown, centre, dir, new Vector2(8f, .2f), h.TelegraphFrames, follow: h.transform);
        }
        void JudgeHit(Hazard h, Fighter who)
        {
            var (centre, dir) = ((Vector2, Vector2))h.Tag;
            Vector2 offset = TakashiVoid.ChestOf(who) - centre;
            // Project his trunk and the stroke onto the normal of the line. He can leave the mark after it shows.
            if (Mathf.Abs(Vector2.Dot(offset, dir)) > 4f || Mathf.Abs(offset.x * dir.y - offset.y * dir.x) > .32f + .5f * Mathf.Abs(dir.x)) return;
            if (Pale(h, who, dir) == HitResult.Parried) RendsParried++;
        }
        internal void EndFive()
        {
            bool broken = RendsParried == Rends.Length;
            Shows(_f, RemCues.VerdictEnds, Deck(_f.Pos.x), (broken ? 60 : 36) / 60f);
            if (broken)
            {
                _f.Warp(Deck(_f.Pos.x));
                _f.Stagger(60);
            }
        }

        public readonly struct TitanArm
        {
            public readonly Vector2 Ground, Size;
            public readonly int From, Strikes;
            public readonly bool Sweeps;
            internal TitanArm(Vector2 ground, Vector2 size, int from, int strikes, bool sweep)
            {
                (Ground, Size, From, Strikes, Sweeps) = (ground, size, from, strikes, sweep);
            }
        }
        readonly List<TitanArm> _arms = new(2);
        public IReadOnlyList<TitanArm> Arms => _arms;
        internal void RaiseArms()
        {
            if (_over) return;
            _arms.Clear();
            _arms.Add(new TitanArm(Deck(_f.Pos.x + _f.facing * 2.4f), new Vector2(1.85f, 3.5f), Now, Now + _f.TicksUntil(62), false));
            _arms.Add(new TitanArm(Deck(_f.Pos.x + _f.facing * 2.25f), new Vector2(5.5f, .48f), Now, Now + _f.TicksUntil(84), true));
            Shows(_f, RemCues.TitanRises, _f.Pos, 44f / 60f, follow: _f.transform);
            var a = _arms[0];
            Lay(62, a.Ground, a.Size, EclipseHit(9, stun: 7, way: StrikeVector.HighOverhead), RemCues.TitanMark, RemCues.TitanSlams,
                touch: (h, who) => Pale(h, who, Vector2.down));
        }

        internal void Sweep()
        {
            if (_arms.Count < 2) return;
            var a = _arms[1];
            Lay(84, a.Ground, a.Size, EclipseHit(10, true, 18, 2f, StrikeVector.Low), RemCues.TitanMark, RemCues.TitanSweeps);
        }

        partial void TickSeverance()
        {
            if (!Plays(_f, VoidThreads)) _threads.Clear();
            if (!Plays(_f, ShadowTitanClaw)) _arms.Clear();
            if (_spears.Count > 0) RainMoves();
        }

        partial void EntersSeverance(int phase)
        {
            _threads.Clear();
            _spears.Clear();
            _arms.Clear();
            RendsParried = 0;
        }
    }
}
