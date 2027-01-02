using System.Collections.Generic;
using UnityEngine;
using static Kage.RemAbilities;

namespace Kage
{
    /// <summary>
    /// Corrupted Rem, Kage's brother, boss of Act IV (docs/act4-sprite-moves/corrupted_rem.md). He has no sword. One <see cref="Fighter"/> in three <see cref="PhaseDef"/>s:
    /// <list type="number">
    /// <item><b>The Hollow Predator</b> (100 to 65 %): fists, elbows, knees, heels, and a claw that reaches further than it should. RemAbilities.Predator.cs.</item>
    /// <item><b>Arise</b> (65 to 30 %): the same, longer, and what crawls out of the deck when he calls it. RemAbilities.Arise.cs and .Goblins.cs.</item>
    /// <item><b>Hollow Eclipse</b> (30 to 0 %): the last phases of Raikon (.Storm.cs), Akari (.Rings.cs) and Takashi (.Severance.cs), made his own. Once, at 15 %: Tenfold Eclipse, .Finale.cs.</item>
    /// </list>
    /// Every frame, reach and height is in Tools/kage_combat/characters/corrupted_rem_contract.py, by which his drawings are made too. Run it after a change: it says where this code and the table differ.
    /// What he keeps in mind from one move to the next is a <see cref="RemMind"/>.
    /// </summary>
    public static partial class RemAbilities
    {
        // ---------------------------------------------------------------- ids. Clips, cues and sounds go by them.
        /// <summary>Phase I. <see cref="ChokeHold"/> and <see cref="TakedownSlam"/> are only ever come to out of the grab before them.</summary>
        public const string ClawRend = "rem.clawRend", QuadFlurry = "rem.quadFlurry", ElbowRush = "rem.elbowRush", KneeExecution = "rem.kneeExecution", ChokeSlam = "rem.chokeSlam", ChokeHold = "rem.chokeHold",
            Takedown = "rem.takedown", TakedownSlam = "rem.takedownSlam", FlyingKnee = "rem.flyingKnee", SpiderSweep = "rem.spiderSweep", MmaChain = "rem.mmaChain", BackflipUpper = "rem.backflipUpper",
            FlipCrush = "rem.flipCrush", Headbutt = "rem.headbutt", PhantomStep = "rem.phantomStep";
        /// <summary>Phase II.</summary>
        public const string AriseEntry = "rem.ariseEntry", AriseWave = "rem.ariseWave", AriseAmbush = "rem.ariseAmbush", AriseStampede = "rem.ariseStampede", GoblinBlink = "rem.goblinBlink",
            WispVolley = "rem.wispVolley", WispMaw = "rem.wispMaw", MutantPunch = "rem.mutantPunch", ShadowLeap = "rem.shadowLeap", VoidRoar = "rem.voidRoar", TwinImpale = "rem.twinImpale";
        /// <summary>Phase III: Raikon's five, Akari's five and Takashi's five.</summary>
        public const string EclipseDomain = "rem.eclipseDomain",
            VoidBlinkFlurry = "rem.voidBlinkFlurry", EclipseVerdict = "rem.eclipseVerdict", VoidSpearCage = "rem.voidSpearCage", AbyssalGuillotine = "rem.abyssalGuillotine", HollowMirage = "rem.hollowMirage",
            EclipsePrison = "rem.eclipsePrison", VoidNodeBlitz = "rem.voidNodeBlitz", VoidCyclone = "rem.voidCyclone", HollowUpper = "rem.hollowUpper", EclipseCollapse = "rem.eclipseCollapse",
            VoidThreads = "rem.voidThreads", ShatteredAbyss = "rem.shatteredAbyss", VoidRain = "rem.voidRain", FivefoldVerdict = "rem.fivefoldVerdict", ShadowTitanClaw = "rem.shadowTitanClaw";
        /// <summary>Once, at 15 %: he rises, the ten, and then one of two: over, or all ten turned aside and the mask broken.</summary>
        public const string TenfoldEclipse = "rem.tenfoldEclipse", TenfoldBeats = "rem.tenfoldBeats", TenfoldSpent = "rem.tenfoldSpent", TenfoldBroken = "rem.tenfoldBroken";

        /// <summary>His phases by index, and the stances of the last two (<see cref="PhaseDef.stance"/>).</summary>
        public const int Predator = 0, Arise = 1, Eclipse = 2;
        public const string AriseStance = "arise", EclipseStance = "eclipse";
        /// <summary>Health fractions: the two later phases, the third goblin of a pack, and Tenfold Eclipse.</summary>
        public const float AriseAt = .65f, ThirdBelow = .50f, EclipseAt = .30f, TenfoldAt = .15f;

        // ---------------------------------------------------------------- what the phases are opened and closed with. Each is set by the Register of its file, null until somebody has written it.
        public static MoveDef AriseMove { get; private set; }
        public static MoveDef EclipseMove { get; private set; }
        public static MoveDef TenfoldMove { get; private set; }

        static readonly List<string>[] Kits = { new(), new(), new() };
        static bool _registered;

        /// <summary>The ids he may use in a phase.</summary>
        public static string[] Kit(int phase) { Register(); return Kits[phase].ToArray(); }
        public static IEnumerable<string> AllIds
        {
            get
            {
                Register();
                var seen = new HashSet<string>();
                foreach (var kit in Kits) foreach (var id in kit) if (seen.Add(id)) yield return id;
            }
        }

        /// <summary>Which phase he is in, 0 to 2, whatever he is seen in yet.</summary>
        public static int PhaseOf(Fighter f) => f?.Phases != null ? f.Phases.Index : 0;
        /// <summary>He is in <paramref name="phase"/> and its entry has begun.</summary>
        public static bool In(Fighter f, int phase) => f?.Phases != null && f.Phases.Index == phase && f.Phases.InStance;
        public static bool IsRem(Fighter f) => f != null && f.CharacterId == CorruptedRem.Id;
        /// <summary>He is in a move with this id.</summary>
        public static bool Plays(Fighter f, string id) => f != null && f.IsAttacking && f.move != null && f.move.id == id;
        /// <summary>The ten are coming: nothing Kage turns aside ends it, and only the last of it is open to him.</summary>
        public static bool InTenfold(Fighter f) => Plays(f, TenfoldEclipse) || Plays(f, TenfoldBeats);

        // ---------------------------------------------------------------- how an ability of his is registered
        /// <summary>
        /// One of his arts in a phase: its beats (.windup on frame 1, .release on <paramref name="release"/>, .contact, .contact2 ... on each blow, .fade after the last), and when he may want it. The same move may be
        /// given to more than one phase with <see cref="Also"/>.
        /// </summary>
        static AbilityDef Art(int phase, MoveDef move, int release, double cd, float near, float far, float chance, System.Func<Fighter, Fighter, bool> when = null)
        {
            var a = BossAbility.Reg(GonryuCues.Beats(move, release).id, move, cd, near, far, chance, when);
            Also(phase, a.id);
            return a;
        }

        /// <summary>A close-range shove of his in a phase (<see cref="PushAway"/>).</summary>
        static AbilityDef Shove(int phase, MoveDef move, int release, float far)
        {
            var a = PushAway.Reg(GonryuCues.Beats(move, release).id, move, far);
            Also(phase, a.id);
            return a;
        }

        /// <summary>An ability that is registered already is his in this phase too.</summary>
        static void Also(int phase, params string[] ids) { foreach (string id in ids) if (!Kits[phase].Contains(id)) Kits[phase].Add(id); }

        /// <summary>Builds and registers everything he has, once. The order is the order of his slots.</summary>
        public static void Register()
        {
            if (_registered) return;
            _registered = true;
            RemCues.Register();
            RegisterPredator();
            RegisterArise();
            RegisterGoblins();
            RegisterStorm();
            RegisterRings();
            RegisterSeverance();
            RegisterFinale();
            RegisterStrings();
        }

        static partial void RegisterPredator();
        static partial void RegisterArise();
        static partial void RegisterGoblins();
        static partial void RegisterStorm();
        static partial void RegisterRings();
        static partial void RegisterSeverance();
        static partial void RegisterFinale();

        /// <summary>A phase opens, or with the first one a round begins (<see cref="PhaseDef.onEnter"/>).</summary>
        internal static void Enters(Fighter f, int phase)
        {
            if (f?.ctx == null) return;
            Clear(f);
            RemMind.Of(f).Enters(phase);
        }

        /// <summary>Nothing of his lies on the deck, hangs in the air or flies any more. What is striking on this very frame may be what has won it for him: it ends by itself, and has nobody left to strike.</summary>
        internal static void Clear(Fighter f)
        {
            if (f?.ctx == null) return;
            bool won = f.opponent != null && f.opponent.state == FState.KO;
            foreach (var h in new List<Hazard>(f.ctx.Hazards)) if (h != null && h.Owner == f && !(won && h.Phase == HazardPhase.Strike)) h.Kill();
            foreach (var p in new List<Projectile>(f.ctx.Projectiles)) if (p != null && p.Owner == f) p.Kill();
        }

        // ---------------------------------------------------------------- what moves of more than one phase need
        /// <summary>Metres he keeps from a wall wherever he puts himself.</summary>
        const float FromTheWall = .40f;
        /// <summary>A place on the floor he stands on, never in a wall or past the edge of a ledge.</summary>
        internal static float Standing(Fighter f, float x)
        {
            float lo = f.StandMin + FromTheWall, hi = f.StandMax - FromTheWall;
            return lo > hi ? (lo + hi) * .5f : Mathf.Clamp(x, lo, hi);
        }

        /// <summary>To the other side of Kage, <paramref name="away"/> metres off and looking at him, or back to his own where a wall is. True when he is behind him.</summary>
        internal static bool Beside(Fighter f, float away)
        {
            var kage = f.opponent;
            if (kage == null) return false;
            float side = Mathf.Abs(kage.Pos.x - f.Pos.x) > .02f ? Mathf.Sign(kage.Pos.x - f.Pos.x) : f.facing, x = Standing(f, kage.Pos.x + side * away);
            bool behind = (x - kage.Pos.x) * side >= .70f;
            if (!behind) x = Standing(f, kage.Pos.x - side * away);
            f.Warp(new Vector2(x, f.Pos.y), kage.Pos.x);
            return behind;
        }

        internal static void TurnsToHim(Fighter f)
        {
            if (f.opponent != null && Mathf.Abs(f.opponent.Pos.x - f.Pos.x) > .05f) f.SetFacing(f.opponent.Pos.x - f.Pos.x, true);
        }

        /// <summary>His feet follow these heights over the deck, in metres at these frames of the move, and gravity waits. Whatever ends the move lets him fall.</summary>
        static MoveDef Floats(this MoveDef m, params (int frame, float up)[] way)
        {
            int from = way[0].frame, to = way[^1].frame;
            m.Hang(from, to);
            for (int k = from; k <= to; k++) m.Step(k, f => TakashiAbilities.FliesAt(f, HeightAt(way, f.MoveTime)));
            return m;
        }

        /// <summary>Fastest off the deck, slowest at the top, and faster and faster down.</summary>
        static float HeightAt((int frame, float up)[] way, float t)
        {
            for (int i = 1; i < way.Length; i++)
            {
                if (t > way[i].frame) continue;
                float u = Mathf.InverseLerp(way[i - 1].frame, way[i].frame, t), a = way[i - 1].up, b = way[i].up;
                return Mathf.Lerp(a, b, b > a ? 1f - (1f - u) * (1f - u) : u * u);
            }
            return way[^1].up;
        }

        /// <summary>A step that does not run past Kage: he stops this far before him.</summary>
        static MoveDef NoNearer(this MoveDef m, int from, int to, float metres)
        {
            for (int k = from; k <= to; k++)
                m.Step(k, f =>
                {
                    if (f.opponent == null || f.rb == null) return;
                    float ahead = (f.opponent.Pos.x - f.Pos.x) * f.facing;
                    if (ahead > 0f && ahead < metres) f.rb.linearVelocity = new Vector2(0f, f.rb.linearVelocity.y);
                });
            return m;
        }

        /// <summary>Dead silence from one frame of the move to another: nothing of the fight sounds (KageAudio.Vacuum, which lets go by itself after a moment).</summary>
        static MoveDef Silence(this MoveDef m, int from, int to)
        {
            for (int k = from; k <= to - 4; k += 6) m.Step(k, f => { if (f.PresentsCombat) f.CombatAudio?.Vacuum(); });
            return m;
        }

        /// <summary>A cue of his at a place, for what no move plays by itself.</summary>
        internal static void Shows(Fighter f, string cue, Vector2 at, float seconds = 0f, Vector2 size = default, Transform follow = null)
        {
            if (f != null && f.PresentsCombat) EffectCues.Play(cue, at, new CueArgs { owner = f, dir = new Vector2(f.facing, 0f), scale = 1f, seconds = seconds, size = size, follow = follow });
        }
    }

    /// <summary>
    /// What he keeps in mind from one move to the next, one for each Rem and fight, in the fight's late tick: his goblins (RemAbilities.Goblins.cs), what of the three bosses' he has hung in the air or laid on the
    /// deck (.Storm.cs, .Rings.cs, .Severance.cs), and the ten (.Finale.cs). Each of those files has its own part of this class: fields of its own, and the partial methods below it needs.
    /// </summary>
    public sealed partial class RemMind : ILateTick
    {
        readonly Fighter _f;
        readonly FightContext _ctx;
        bool _over;

        RemMind(Fighter f)
        {
            (_f, _ctx) = (f, f.ctx);
            _ctx.LateTicks.Add(this);
            _ctx.Events.Published += Hears;
        }

        public static RemMind Peek(Fighter f)
        {
            if (f?.ctx == null) return null;
            var ticks = f.ctx.LateTicks;
            for (int i = 0; i < ticks.Count; i++) if (ticks[i] is RemMind m && m._f == f) return m;
            return null;
        }
        /// <summary>His, made when it is first asked for; null outside a fight.</summary>
        internal static RemMind Of(Fighter f) => f?.ctx == null ? null : Peek(f) ?? new RemMind(f);

        /// <summary>The fight's frame.</summary>
        int Now => _ctx.Clock.Frame;
        Fighter Kage => _f.opponent;

        /// <summary>A phase opens; with <see cref="RemAbilities.Predator"/> a round does.</summary>
        internal void Enters(int phase)
        {
            _over = false;
            EntersGoblins(phase);
            EntersStorm(phase);
            EntersRings(phase);
            EntersSeverance(phase);
            EntersFinale(phase);
        }

        void Hears(CombatEvent e)
        {
            if (_f == null) return;
            if (e.Type == CombatEventType.KnockedOut && (e.Target == _f || e.Target == _f.opponent))
            {
                _over = true;
                RemAbilities.Clear(_f);
                Enters_Over();
                return;
            }
            HearsGoblins(e);
            HearsStorm(e);
            HearsRings(e);
            HearsSeverance(e);
            HearsFinale(e);
        }

        /// <summary>Somebody has won: as a phase that opens, but nothing may begin again.</summary>
        void Enters_Over()
        {
            OverGoblins();
            OverEclipse();
            OverFinale();
        }

        public void LateTick()
        {
            if (_f == null || _f.ctx == null) return;
            MakesRoom();
            if (_over || _f.state == FState.KO || _f.health <= 0f) return;
            TickGoblins();
            TickStorm();
            TickRings();
            TickSeverance();
            TickFinale();
        }

        CameraRig _opened;

        /// <summary>Metres over the deck that have to be in the picture for what he does now: himself where he hangs, and whatever he has put into the sky. 0: as ever.</summary>
        float Tall() => !_f.IsAttacking || _f.move == null || _over ? 0f : _f.move.id switch
        {
            TenfoldEclipse or TenfoldBeats => 5.9f, TenfoldSpent or TenfoldBroken => _f.MoveTime < 30f ? 5.9f : 0f, FivefoldVerdict => 4.8f, VoidRain or EclipseVerdict => 4.9f, AbyssalGuillotine => 4.7f,
            ShadowTitanClaw => 4.3f, ShadowLeap => 4.4f, EclipseCollapse => 3.9f, VoidSpearCage => 3.4f, _ => 0f,
        };

        /// <summary>The camera goes back for the tall ones, as it does for Takashi's swords, and lets go of itself when the move is over, however it ended.</summary>
        void MakesRoom()
        {
            float tall = _ctx.Camera != null && Kage != null ? Tall() : 0f;
            if (tall > 0f)
            {
                _opened = _ctx.Camera;
                float left = Mathf.Min(_f.Pos.x, Kage.Pos.x) - 1.5f, right = Mathf.Max(_f.Pos.x, Kage.Pos.x) + 1.5f;
                if (CageFrom >= 0) (left, right) = (Mathf.Min(left, CageCentre.x - 3.1f), Mathf.Max(right, CageCentre.x + 3.1f));
                _opened.Contain(this, left, right, _f.Floor + tall);
            }
            else if (_opened != null)
            {
                _opened.LetGo(this);
                _opened = null;
            }
        }

        // ---- RemAbilities.Goblins.cs
        partial void EntersGoblins(int phase);
        partial void HearsGoblins(CombatEvent e);
        partial void TickGoblins();
        partial void OverGoblins();
        // ---- RemAbilities.Storm.cs, .Rings.cs, .Severance.cs
        partial void EntersStorm(int phase);
        partial void EntersRings(int phase);
        partial void EntersSeverance(int phase);
        partial void HearsStorm(CombatEvent e);
        partial void HearsRings(CombatEvent e);
        partial void HearsSeverance(CombatEvent e);
        partial void TickStorm();
        partial void TickRings();
        partial void TickSeverance();
        partial void OverEclipse();
        // ---- RemAbilities.Finale.cs
        partial void EntersFinale(int phase);
        partial void HearsFinale(CombatEvent e);
        partial void TickFinale();
        partial void OverFinale();
    }
}
