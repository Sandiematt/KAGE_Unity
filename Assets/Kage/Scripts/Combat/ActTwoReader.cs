using System.Collections.Generic;

namespace Kage
{
    /// <summary>
    /// The Act II reader (ADR-0012): how a foe with a style watches Kage. Every frame its AI hands it Kage (<see cref="Observe"/>), and it keeps
    /// <list type="bullet">
    /// <item><b>the mash count</b>: the attacks Kage started in the last <see cref="WindowFrames"/> (4 s). A player who mixes, waits and moves
    /// rarely passes <see cref="NormalPlay"/> (6); a masher sits at 9 to 12 (<see cref="Mashing"/>);</item>
    /// <item><b>the seen moves</b>: which of Kage's moves it has seen start, how often over the fight, and his last <see cref="RecentKept"/> starts in order;</item>
    /// <item><b>the timed answer</b>: a <see cref="BlowRead"/> the style chose for the attack now running, held until the blow is close enough
    /// (<see cref="LeadFrames"/>), then handed to the AI to carry out: a guard pressed so the blow lands inside the parry window, a plain guard,
    /// or a back step whose invulnerable frames meet the blow. The AI supplies the delay and timing error.</item>
    /// </list>
    /// One per foe that has a style; the four Act II sub-boss styles and Young Rem's read Kage through it. It rolls no dice.
    /// </summary>
    public sealed class ActTwoReader
    {
        /// <summary>The mash window: 4 s of fight-clock frames.</summary>
        public static int WindowFrames => Tuning.Get<AiTuning>().mashWindowFrames;
        /// <summary>About this many attacks in the window is ordinary play; a style that reads a flurry usually asks for at least this many.</summary>
        public static int NormalPlay => Tuning.Get<AiTuning>().normalPlay;
        /// <summary>From this many attacks in the window Kage is mashing.</summary>
        public static int Mashing => Tuning.Get<AiTuning>().mashing;
        /// <summary>How many of Kage's latest attack starts the reader keeps in order.</summary>
        public static int RecentKept => Tuning.Get<AiTuning>().recentKept;
        /// <summary>A plain guard goes up this many frames before the blow.</summary>
        public static int GuardLead => Tuning.Get<AiTuning>().guardLead;
        /// <summary>The back step starts this many frames before the blow (its invulnerability runs from its 2nd to its 16th frame).</summary>
        public static int DodgeLead => Tuning.Get<AiTuning>().dodgeLead;

        readonly List<int> _starts = new();                 // fight-clock frames of Kage's attack starts, oldest first
        readonly Dictionary<string, int> _seen = new();
        readonly List<string> _recent = new();              // ids of his latest starts, oldest first
        MoveDef _watch;
        int _watchFrame = -1, _now, _serial;
        int _armedSerial = -1;
        BlowRead _armed;
        bool _fired;
        int _timingError;
        public MoveDef LastAttack { get; private set; }

        /// <summary>The attack Kage started on this frame (as first seen by the foe), or null.</summary>
        public MoveDef NewAttack { get; private set; }

        /// <summary>The strike being read. A later window gets its own answer without adding a move to the history.</summary>
        public HitWindow CurrentWindow { get; private set; }
        public bool NewBlow { get; private set; }

        /// <summary>The attacks Kage started in the last <see cref="WindowFrames"/>.</summary>
        public int Mash => AttacksWithin(WindowFrames);

        /// <summary>Distinct attack starts in the last few ticks, up to the retained mash window.</summary>
        public int AttacksWithin(int frames)
        {
            int n = 0;
            foreach (int f in _starts) if (_now - f < frames) n++;
            return n;
        }

        /// <summary>Kage is mashing (<see cref="Mash"/> at least <see cref="Mashing"/>).</summary>
        public bool IsMashing => Mash >= Mashing;

        /// <summary>Every attack start the reader has seen this fight.</summary>
        public int AttacksSeen { get; private set; }

        /// <summary>How often Kage has started move <paramref name="moveId"/> this fight (the one running now included).</summary>
        public int TimesSeen(string moveId) => moveId != null && _seen.TryGetValue(moveId, out int n) ? n : 0;

        /// <summary>
        /// How many of the <paramref name="lookback"/> attacks Kage started before his latest were <paramref name="moveId"/>: asked on the frame a
        /// new attack is seen, "has he just been doing this?" (a cut seen in the last two, a cut seen twice in the last four).
        /// </summary>
        public int Repeats(string moveId, int lookback)
        {
            int n = 0, last = _recent.Count - 2;
            for (int i = last; i >= 0 && i > last - lookback; i--) if (_recent[i] == moveId) n++;
            return n;
        }

        /// <summary>Kage's latest attack starts, oldest first (at most <see cref="RecentKept"/>).</summary>
        public IReadOnlyList<string> Recent => _recent;

        /// <summary>
        /// Watches Kage for one frame at fight-clock frame <paramref name="frame"/>: a new attack move (one with a blow, a throw, a projectile or a
        /// counter window, <see cref="Fighter.InAttackMove"/>) is counted and remembered, and <see cref="NewAttack"/> is it for this frame.
        /// </summary>
        public void Observe(Fighter kage, int frame, HitWindow window = null)
        {
            _now = frame;
            NewAttack = null;
            NewBlow = false;
            while (_starts.Count > 0 && _now - _starts[0] >= WindowFrames) _starts.RemoveAt(0);
            if (kage == null || !kage.InAttackMove) { _watch = null; CurrentWindow = null; _watchFrame = -1; return; }
            var m = kage.move;
            bool fresh = m != _watch || kage.moveFrame < _watchFrame;
            NewBlow = fresh || (window != null && window != CurrentWindow);
            CurrentWindow = window;
            if (NewBlow) _serial++;
            _watch = m;
            _watchFrame = kage.moveFrame;
            if (!fresh) return;
            LastAttack = NewAttack = m;
            AttacksSeen++;
            _starts.Add(frame);
            _seen[m.id] = TimesSeen(m.id) + 1;
            _recent.Add(m.id);
            if (_recent.Count > RecentKept) _recent.RemoveAt(0);
        }

        // ---------------------------------------------------------------- the timed answer

        /// <summary>Holds the answer for the current blow. Pass leaves it to the shared AI.</summary>
        public void Arm(BlowRead read, int timingError = 0)
        {
            _timingError = timingError;
            _armedSerial = _serial;
            _armed = read;
            _fired = false;
        }

        /// <summary>True while the attack now running is one the style answers itself (armed or already answered): the shared AI leaves it alone.</summary>
        public bool OwnsCurrentAttack => _watch != null && _armedSerial == _serial && _armed != BlowRead.Pass;

        /// <summary>The armed answer when its moment has come: the running attack's next blow lands in <paramref name="framesToBlow"/> frames, no more than
        /// the answer's <see cref="LeadFrames"/>. Each answer is handed over once. Pass otherwise.</summary>
        public BlowRead TakeDue(int framesToBlow)
        {
            if (!OwnsCurrentAttack || _fired || framesToBlow < 0 || framesToBlow > LeadFrames(_armed) + _timingError) return BlowRead.Pass;
            _fired = true;
            return _armed;
        }

        /// <summary>
        /// How many frames before the blow each answer is made: the parry press half a parry window ahead (so the blow lands in the middle of the
        /// window), the plain guard <see cref="GuardLead"/>, the back step <see cref="DodgeLead"/>.
        /// </summary>
        public static int LeadFrames(BlowRead read) => read switch
        {
            BlowRead.Parry => Tuning.Get<ParryTuning>().windowFrames / 2,
            BlowRead.Guard => GuardLead,
            BlowRead.Dodge => DodgeLead,
            _ => -1,
        };
    }
}
