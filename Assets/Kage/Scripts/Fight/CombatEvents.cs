using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Kage
{
    /// <summary>Combat event types (ADR-0003). New types go at the end so earlier values never change.</summary>
    public enum CombatEventType
    {
        FightStarted,     // Index = seed
        MoveStarted,      // Source started MoveId
        Hit,              // Source's MoveId hit Target
        Blocked,          // Target guarded Source's MoveId
        Countered,        // Target's counter window caught Source's MoveId (Mirror Guard, Censure, Redline Counter)
        Parried,          // Target parried Source's MoveId (SAN-91)
        Clashed,          // Source's and Target's blades met (SAN-93)
        GuardBroken,      // Target's posture filled (SAN-86)
        PerfectDodged,    // Target perfect-dodged Source's MoveId (SAN-92)
        KnockedOut,       // Target was knocked out; Source landed the last hit
        BossPhaseChanged = 11, // Target entered phase Index (Name = JS phase name) (SAN-102). 10 was the rage arts' event (removed, SAN-172)
        WaveStarted,      // Index = wave number in the stretch, Name = encounter id (SAN-89)
        WaveCleared,      // same fields (SAN-89)
        StageCleared,     // Name = stage id
        StageFailed,      // Name = stage id
        CounterHit,       // Source's MoveId was a counter hit on Target, the fighter Source parried (after the Hit; Damage = the Hit's)
        SceneStarted,     // a story scene began: Name = scene id (SAN-135, StoryDirector)
        SceneEnded,       // a story scene ended: Name = scene id, Index = 1 when it was skipped, 0 when it played to its end (SAN-135)
        FightLineSaid,    // a foe said a fight line: Source = the speaking fighter, SourceId = the speaker id, Name = the text, MoveId = the voice clip id (null until voice), Index = the line's number in the script (SAN-140, FightLines)
        ChainStarted,     // Source (Kage) began a chained execution on Target with MoveId; Index = 1
        ChainLinked,      // the chain went over to Target with MoveId; Index = the link, from 2
        ChainEnded        // the chain is over; Index = its links, Name = how (ChainEnd), Target = the last victim
    }

    /// <summary>
    /// One thing that happened in a fight. A flat read-only struct, so a log is easy to filter,
    /// store and compare, and publishing allocates nothing. Build it with the factory methods.
    /// </summary>
    public readonly struct CombatEvent
    {
        public readonly int Frame;               // ctx.Clock.Frame when it happened
        public readonly CombatEventType Type;
        public readonly Fighter Source;          // the actor (attacker); null for stage events
        public readonly Fighter Target;          // the one acted on; null for props and stage events
        public readonly string SourceId, TargetId; // FighterId or prop id ("bag")
        public readonly string MoveId;           // move, projectile, hazard or ability id
        public readonly int Window;              // index of the hit window in the move; -1 when not a window
        public readonly float Damage;            // health removed from Target after every multiplier, crit and defence
        public readonly float Posture;           // posture added: to Target (Hit, Blocked); the filled bar (GuardBroken) (SAN-86)
        public readonly bool Crit;
        public readonly HitLevel Level;
        public readonly HitZone Zone;
        public readonly Vector2 Contact;
        public readonly Vector2 Knockback;       // world velocity or impulse given to Target
        public readonly int Index;               // seed, phase index, wave number; 0 when unused
        public readonly string Name;             // phase name, encounter id, stage id; null when unused

        CombatEvent(int frame, CombatEventType type, Fighter source, Fighter target, string sourceId, string targetId,
            string moveId, int window = -1, float damage = 0f, float posture = 0f, bool crit = false,
            HitLevel level = HitLevel.Mid, HitZone zone = HitZone.Body, Vector2 contact = default, Vector2 knockback = default,
            int index = 0, string name = null)
        {
            Frame = frame; Type = type; Source = source; Target = target;
            SourceId = sourceId ?? (source != null ? source.FighterId : null);
            TargetId = targetId ?? (target != null ? target.FighterId : null);
            MoveId = moveId; Window = window; Damage = damage; Posture = posture; Crit = crit;
            Level = level; Zone = zone; Contact = contact; Knockback = knockback; Index = index; Name = name;
        }

        public static CombatEvent FightStarted(int frame, int seed) =>
            new(frame, CombatEventType.FightStarted, null, null, null, null, null, index: seed);

        public static CombatEvent MoveStarted(int frame, Fighter source, string moveId) =>
            new(frame, CombatEventType.MoveStarted, source, null, null, null, moveId);

        /// <summary>
        /// A hit result: <paramref name="type"/> is Hit, Blocked or Countered (later Parried, PerfectDodged).
        /// <paramref name="posture"/> is the posture the target took (SAN-86): damage x factor on Blocked, a little on Hit.
        /// </summary>
        public static CombatEvent HitResolved(int frame, CombatEventType type, Fighter source, Fighter target, string targetId,
            string moveId, int window, float damage, bool crit, HitLevel level, HitZone zone, Vector2 contact, Vector2 knockback, float posture = 0f) =>
            new(frame, type, source, target, null, targetId, moveId, window, damage, posture, crit, level, zone, contact, knockback);

        /// <summary>
        /// Target's posture filled and its guard broke (SAN-86). Source is the fighter whose hit (or parry, or clash) filled it;
        /// MoveId and Window are that hit's; Posture is the bar that filled (the target's posture maximum).
        /// </summary>
        public static CombatEvent GuardBroken(int frame, Fighter source, Fighter target, string moveId, int window, float postureMax, Vector2 contact) =>
            new(frame, CombatEventType.GuardBroken, source, target, null, null, moveId, window, posture: postureMax, contact: contact);

        /// <summary>
        /// Two blades clashed (SAN-93), once for the pair. Source is the fighter earlier in fight order, Target the other;
        /// MoveId and Window are Source's, <paramref name="targetMoveId"/> (written to Name) is Target's move. No damage.
        /// Posture is what each fighter gained (the clash's posture loss, after the cap on Source's bar). Contact is where the blades crossed.
        /// </summary>
        public static CombatEvent Clashed(int frame, Fighter source, Fighter target, string moveId, int window, string targetMoveId, float posture, Vector2 contact) =>
            new(frame, CombatEventType.Clashed, source, target, null, null, moveId, window, posture: posture, contact: contact, name: targetMoveId);

        /// <summary>
        /// Source's blow on Target was a counter hit (Target was reeling from Source's parry). Published right after that blow's Hit;
        /// Damage is the Hit's (the counter bonus included).
        /// </summary>
        public static CombatEvent CounterHit(int frame, Fighter source, Fighter target, string moveId, int window, float damage, Vector2 contact) =>
            new(frame, CombatEventType.CounterHit, source, target, null, null, moveId, window, damage, contact: contact);

        public static CombatEvent KnockedOut(int frame, Fighter source, Fighter target, string moveId, Vector2 contact, Vector2 impulse) =>
            new(frame, CombatEventType.KnockedOut, source, target, null, null, moveId, contact: contact, knockback: impulse);

        /// <summary>A stretch wave arrived (SAN-89): <paramref name="wave"/> is its number in the whole stretch (1-based), <paramref name="encounterId"/> the encounter's id.</summary>
        public static CombatEvent WaveStarted(int frame, int wave, string encounterId) =>
            new(frame, CombatEventType.WaveStarted, null, null, null, null, null, index: wave, name: encounterId);

        /// <summary>The last foe of a stretch wave is down (SAN-89); same fields as <see cref="WaveStarted"/>.</summary>
        public static CombatEvent WaveCleared(int frame, int wave, string encounterId) =>
            new(frame, CombatEventType.WaveCleared, null, null, null, null, null, index: wave, name: encounterId);

        /// <summary>The boss <paramref name="boss"/> entered phase <paramref name="index"/> (0 = the first, published when the fight begins); <paramref name="phaseName"/> is the JS phase name (SAN-102).</summary>
        public static CombatEvent BossPhaseChanged(int frame, Fighter boss, int index, string phaseName) =>
            new(frame, CombatEventType.BossPhaseChanged, null, boss, null, null, null, index: index, name: phaseName);

        /// <summary>The same event for a boss known only by its fighter id (<c>TargetId</c>, no <see cref="Target"/>): what a recorded stream or a HUD test replays (SAN-108).</summary>
        public static CombatEvent BossPhaseChanged(int frame, string bossFighterId, int index, string phaseName) =>
            new(frame, CombatEventType.BossPhaseChanged, null, null, null, bossFighterId, null, index: index, name: phaseName);

        /// <summary>A stage fight ended with Kage the winner; Name = the stage id (SAN-102, FightSession).</summary>
        public static CombatEvent StageCleared(int frame, string stageId) =>
            new(frame, CombatEventType.StageCleared, null, null, null, null, null, name: stageId);

        /// <summary>A stage fight ended with Kage beaten; Name = the stage id (SAN-102, FightSession).</summary>
        public static CombatEvent StageFailed(int frame, string stageId) =>
            new(frame, CombatEventType.StageFailed, null, null, null, null, null, name: stageId);

        /// <summary>A story scene began (SAN-135): <paramref name="sceneId"/> in Name. Every fighter's input is held until it ends.</summary>
        public static CombatEvent SceneStarted(int frame, string sceneId) =>
            new(frame, CombatEventType.SceneStarted, null, null, null, null, null, name: sceneId);

        /// <summary>A story scene ended (SAN-135): <paramref name="sceneId"/> in Name, Index 1 when it was skipped.</summary>
        public static CombatEvent SceneEnded(int frame, string sceneId, bool skipped) =>
            new(frame, CombatEventType.SceneEnded, null, null, null, null, null, index: skipped ? 1 : 0, name: sceneId);

        /// <summary>
        /// <paramref name="speaker"/> (the speaker id; <paramref name="who"/> is its fighter, null in a recorded stream) said a fight line (SAN-140):
        /// <paramref name="text"/> in Name, the reserved <paramref name="voice"/> clip id in MoveId, its number in the script (1-based) in Index.
        /// Nothing in the fight reads it: the HUD shows it as a popup and the fight goes on.
        /// </summary>
        public static CombatEvent FightLineSaid(int frame, Fighter who, string speaker, string text, string voice, int line) =>
            new(frame, CombatEventType.FightLineSaid, who, null, speaker, null, voice, index: line, name: text);

        /// <summary>
        /// Kage's chained execution <paramref name="moveId"/> takes hold of <paramref name="victim"/>: ChainStarted for the first <paramref name="link"/> of a
        /// chain, ChainLinked for each after it. The kill itself is the KnockedOut that follows.
        /// </summary>
        public static CombatEvent ChainLink(int frame, Fighter kage, Fighter victim, string moveId, int link) =>
            new(frame, link > 1 ? CombatEventType.ChainLinked : CombatEventType.ChainStarted, kage, victim, null, null, moveId, index: link);

        /// <summary>The chain is over after <paramref name="links"/> links: it ran out, he broke off, or he was struck out of it.</summary>
        public static CombatEvent ChainEnded(int frame, Fighter kage, Fighter victim, string moveId, int links, ChainEnd how) =>
            new(frame, CombatEventType.ChainEnded, kage, victim, null, null, moveId, index: links, name: how.ToString());

        /// <summary>
        /// The canonical line: the baseline replay format and every "identical event log" check.
        /// <c>{Frame} {Type} {SourceId}&gt;{TargetId} {MoveId}#{Window} dmg={Damage:0.###} pos={Posture:0.###} crit={0|1} lvl={Level} zone={Zone} i={Index} n={Name}</c>
        /// Missing ids and names are written as "-". Numbers use the invariant culture.
        /// </summary>
        public string ToLine()
        {
            var ci = CultureInfo.InvariantCulture;
            return string.Format(ci, "{0} {1} {2}>{3} {4}#{5} dmg={6} pos={7} crit={8} lvl={9} zone={10} i={11} n={12}",
                Frame, Type, SourceId ?? "-", TargetId ?? "-", MoveId ?? "-", Window,
                Damage.ToString("0.###", ci), Posture.ToString("0.###", ci), Crit ? 1 : 0, Level, Zone, Index, Name ?? "-");
        }

        public override string ToString() => ToLine();
    }

    /// <summary>
    /// The fight's event stream (ctx.Events). Dispatch is synchronous, in publish order, on the fight
    /// loop. Listeners only read: they never change fight state inside the callback.
    /// </summary>
    public sealed class CombatEvents
    {
        public event Action<CombatEvent> Published;
        public void Publish(in CombatEvent e) => Published?.Invoke(e);
    }

    /// <summary>Records a fight's events, for tests and debugging.</summary>
    public sealed class CombatEventLog : IDisposable
    {
        readonly CombatEvents _source;
        readonly List<CombatEvent> _all = new();

        public CombatEventLog(CombatEvents source)
        {
            _source = source;
            _source.Published += Add;
        }

        public IReadOnlyList<CombatEvent> All => _all;

        public int Count(CombatEventType t)
        {
            int n = 0;
            foreach (var e in _all) if (e.Type == t) n++;
            return n;
        }

        /// <summary>Canonical text, one event per line (<see cref="CombatEvent.ToLine"/>).</summary>
        public IEnumerable<string> Lines()
        {
            foreach (var e in _all) yield return e.ToLine();
        }

        public void Dispose() => _source.Published -= Add;

        void Add(CombatEvent e) => _all.Add(e);
    }
}
