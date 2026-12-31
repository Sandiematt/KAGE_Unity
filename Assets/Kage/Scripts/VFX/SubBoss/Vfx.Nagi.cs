using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;
using static Kage.GonryuCues;
using static Kage.NagiAbilities;
using static Kage.NagiCues;

namespace Kage
{
    /// <summary>Nagi, the Stilled Bell: rings of bronze, and in the second phase the want of them (docs/act3-subbosses-vfx.md). What is heard of Nagi has a picture of its own everywhere.</summary>
    public sealed class NagiLook : CombatLook
    {
        public override bool SpriteTrail => true;
        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) => slot == TrailSlot.Blade ? new BellTrail(f, parent) : new QuietTrail();
        public override bool Charge(Fighter f) => true;
        public override bool Glint(Fighter f) { Vfx.I?.BellGlint(f); return true; }
        public override bool Hit(Fighter f, Vector2 p, Vector2 dir, HitWindow w, bool crit) { Vfx.I?.BellBlow(Lands(f, w, p), dir, crit || w.heavy ? .82f : .52f, PhaseTwo(f)); return true; }
        public override bool Block(Fighter f, Vector2 p, Vector2 dir, HitWindow w) { Vfx.I?.BellBlow(Lands(f, w, p), -dir, .34f, PhaseTwo(f)); return true; }
    }

    public partial class Vfx
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterNagi()
        {
            foreach (string id in new[] { TheWeight, Threshold, Nightfall, Swallows, EveningBell, ByTheEar, MakeRoom, DeadCalm, Plummet, Undertow, WhereYouStood, Updraught, BeStill }) WardenBeats(Bind, id);
            foreach (string id in new[] { ColdRim, SlackWater, TheTongue, LowTide }) WardenBeats(Bind, id, 2);
            WardenBeats(Bind, LongBreath, 3);
            // these have no blow of their own: the ring is it
            foreach (string id in new[] { TollLow, TollMid, TollHigh, TwoTolls, Answer, UnheardLow, Unheard, TheVow, OneNote, OneNoteLow, OneNoteMid, OneNoteHigh, OneNoteLast, SilencedId, Listen })
                foreach (string beat in new[] { Windup, Release }) Bind(id + beat);
            foreach (string cue in new[] { PalmStrikes, PalmUnheard, RingMeets, RingFades, HushLaid, HushLifted, LostHim, FoundHim, Deafened, BellOnStone, EveningOpens, EveningHome, ByTheEarRings, CalmStills,
                CalmTurns, CalmSpent, PalmCloses, BreathHeld, PalmPoints, EarToDeck, IronDrawn, VowLift, VowDown, VowRunsOut, VowCloth, VowSling, NoteBares, NoteTongue, NoteLifts, NoteRings, NoteHome })
                Bind(cue);
            foreach (string ring in new[] { NagiRings.LowId, NagiRings.MidId, NagiRings.HighId, NagiRings.NoteId, NagiRings.BackId, NagiRings.NoteBackId })
                EffectCues.Register(ring, (Vector2 pos, in CueArgs a) => I?.BellFlies(a));

            static void Bind(string cue)
            {
                string sound = cue switch
                {
                    PalmStrikes => "boss_nagi_toll",
                    PalmUnheard => "boss_nagi_palm",
                    RingMeets => "boss_nagi_meets",
                    BellOnStone or VowDown => "boss_nagi_stone",
                    EveningOpens or VowSling => "boss_nagi_cord",
                    EveningHome or VowLift or NoteLifts => "boss_nagi_rim",
                    ByTheEarRings => "boss_nagi_ear",
                    IronDrawn or NoteTongue => "boss_nagi_iron",
                    VowRunsOut => "boss_nagi_hush",
                    HushLifted => "boss_nagi_lifts",
                    FoundHim => "boss_nagi_found",
                    LostHim => "boss_nagi_lost",
                    Deafened => "boss_nagi_deaf",
                    VowCloth or NoteBares => "boss_nagi_cloth",
                    CalmStills or BreathHeld => "boss_nagi_still",
                    NoteRings => "boss_nagi_note",
                    NoteHome => "boss_nagi_home",
                    EarToDeck or PalmPoints or PalmCloses => "boss_nagi_sleeve",
                    // The ring is laid by HushLaid as well, and by the vow's own cue; a ring that has only flown its way says nothing.
                    HushLaid or RingFades or CalmTurns or CalmSpent => null,
                    _ when cue.EndsWith(Windup, System.StringComparison.Ordinal) => cue.StartsWith(OneNote, System.StringComparison.Ordinal) || cue is TheVow + Windup or SilencedId + Windup ? null : "boss_nagi_sleeve",
                    ColdRim + GonryuCues.Contact or TheWeight + GonryuCues.Contact or Threshold + GonryuCues.Contact or Swallows + GonryuCues.Contact or EveningBell + GonryuCues.Contact or Nightfall + GonryuCues.Contact => "boss_nagi_rim",
                    TheTongue + GonryuCues.Contact or TheTongue + GonryuCues.Contact + "2" => "boss_nagi_iron",
                    ColdRim + GonryuCues.Contact + "2" or ByTheEar + GonryuCues.Contact or Plummet + Fade or Nightfall + Fade => null,
                    // the palm has the word on the frame after
                    TollLow + Release or TollMid + Release or TollHigh + Release or TwoTolls + Release or Answer + Release or UnheardLow + Release or Unheard + Release or TheVow + Release or OneNote + Release
                        or OneNoteLow + Release or OneNoteMid + Release or OneNoteHigh + Release or OneNoteLast + Release or SilencedId + Release or Listen + Release => null,
                    MakeRoom + Release or BeStill + Release or WhereYouStood + Release or LowTide + Release or TheTongue + Release => "boss_nagi_sleeve",
                    _ when cue.EndsWith(Release, System.StringComparison.Ordinal) => "boss_nagi_swing",
                    _ when cue.EndsWith(Fade, System.StringComparison.Ordinal) => "boss_nagi_cord",
                    _ => "boss_nagi_thud",
                };
                EffectCues.Register(cue, (Vector2 pos, in CueArgs a) =>
                {
                    if (sound != null) a.owner?.CombatAudio?.PlayAt(pos, sound);
                    I?.NagiCue(cue, pos, a);
                });
            }
        }

        // ---------------------------------------------------------------- where things are on Nagi
        static Vector2 Bell(Fighter f) => Weapon(f, .55f);
        static Vector2 NagiEnd(Fighter f, HitWindow w)
        {
            Vector2 p = BrushBlade(w) || w == null ? Bell(f) : ActOnePlaces.Contact(f, w);
            return p.y > Floor(f) + 3.2f ? HandL(f) : p;
        }

        /// <summary>The rings a move sends, and when. The bell hangs at the height of each long before.</summary>
        static (int frame, BellShape shape)[] RingsOf(string id) => id switch
        {
            TollLow => OneLow, TollMid => OneMid, TollHigh => OneHigh, TwoTolls => Two, EveningBell => Three, UnheardLow or OneNoteLow => QuietLow, Unheard or OneNoteMid => QuietMid, OneNoteHigh => QuietHigh,
            _ => None,
        };
        static readonly (int, BellShape)[] None = { }, OneLow = { (30, BellShape.Plate) }, OneMid = { (30, BellShape.Hoop) }, OneHigh = { (30, BellShape.Brow) }, Two = { (30, BellShape.Plate), (74, BellShape.Brow) },
            Three = { (92, BellShape.Brow), (120, BellShape.Hoop), (148, BellShape.Plate) }, QuietLow = { (28, BellShape.Plate) }, QuietMid = { (28, BellShape.Hoop) }, QuietHigh = { (28, BellShape.Brow) };
        static float HeightOf(BellShape s) => s switch { BellShape.Plate => NagiRings.LowUp, BellShape.Hoop => NagiRings.MidUp, BellShape.Brow => NagiRings.HighUp, _ => NagiRings.NoteUp };

        /// <summary>The ring itself. It rides its projectile and goes with it.</summary>
        void BellFlies(in CueArgs a)
        {
            var p = a.follow != null ? a.follow.GetComponent<Projectile>() : null;
            if (p == null) return;
            bool his = p.Def.id is NagiRings.BackId or NagiRings.NoteBackId;
            var ring = p.Tag as NagiRings.Ring;
            float age = 0f;
            Track("NagiRing", MeshKit.Alpha, Order + 30, a.seconds + 1f, (r, u) =>
            {
                if (p == null || !p.Alive) return false;
                // the tag is put on it after it has been sent
                ring ??= p.Tag as NagiRings.Ring;
                age = p.Age / 60f;
                var shape = ring == null ? BellShape.Hoop : ring.height switch { NagiRings.Height.Low => BellShape.Plate, NagiRings.Height.Mid => BellShape.Hoop, NagiRings.Height.High => BellShape.Brow, _ => BellShape.Note };
                BellRing(r, shape, p.Position, p.Dir, age, ring is { silent: true }, his);
                return true;
            });
        }

        internal void BellGlint(Fighter f)
        {
            if (f?.move == null || f.rig == null) return;
            Now(f);
            WardenRide("NagiGlint", f, f.MoveTime + 9, (r, u) => Brush.Spark(r, NagiEnd(f, Coming(f)), 40f + 16f * u, .34f * (1f - u * u), BellInk, CombatLook.PhaseTwo(f) ? Still : Patina));
        }

        void NagiCue(string cue, Vector2 pos, in CueArgs a)
        {
            if (cue is RingMeets or RingFades) { BellBroken(pos, a.dir.x >= 0f ? 1f : -1f, cue == RingMeets); return; }
            var f = a.owner;
            if (f?.rig == null) return;
            float way = f.facing, deck = Floor(f);
            switch (cue)
            {
                case HushLaid: return;                                                  // NagiHushView draws the hush, and how it runs out
                case HushLifted: return;
                case LostHim: Listens(f, false); return;
                case FoundHim: Listens(f, true); return;
                case Deafened: Deafening(f); return;
            }
            if (f.move == null) return;
            Now(f);
            var m = f.move;
            Vector2 feet = Feet(f), bell = Bell(f);
            bool bound = CombatLook.PhaseTwo(f);
            switch (cue)
            {
                case PalmStrikes: BellStruck(bell, HandR(f), way, m.id == ColdRim ? .74f : .44f, true, m.id == ColdRim ? 112f : 52f); return;
                case PalmUnheard: Muffled(bell, HandR(f), way); return;
                case BellOnStone: case VowDown: BellStone(new Vector2(bell.x, deck), cue == VowDown ? .8f : 1.15f, bound && cue != VowDown); return;
                case EveningOpens: CordLoops(f); return;
                case EveningHome: BellGlint(f); return;
                case ByTheEarRings: Hums(f); return;
                case CalmStills: Calm(f, m.hits[0].from, 1f); return;
                case CalmTurns: Muffled(bell, bell, way); return;
                case CalmSpent: BrushScuff(new Vector2(bell.x, deck), .7f, way); return;
                case PalmCloses: Gathers(f, true, 12f, .30f); return;
                case BreathHeld: Calm(f, m.hits[^1].from, .8f); return;
                case PalmPoints: Points(f); return;
                case EarToDeck: Listening(f); return;
                case IronDrawn: WardenRide("NagiIron", f, f.MoveTime + 9f, (r, u) => Brush.Spark(r, HandL(f), 70f, .30f * (1f - u * u), BellInk, Still)); return;
                case VowLift: BellGlint(f); Gathers(f, false, 26f, .8f); return;
                case VowRunsOut: BellStruck(new Vector2(bell.x, deck + .2f), new Vector2(bell.x, deck + .5f), way, .6f, true); return;
                case VowCloth: case NoteBares: Cloth(bell, -way, cue == NoteBares); return;
                case VowSling: BellGlint(f); return;
                case NoteTongue: BellStruck(Weapon(f, .8f), HandR(f), way, .34f, false); return;
                case NoteLifts: Gathers(f, false, 27f, 1f); return;
                case NoteRings: Rung(f); return;
                case NoteHome: ComesHome(f); return;
            }
            if (cue.EndsWith(Windup, System.StringComparison.Ordinal))
            {
                if (RingsOf(m.id).Length > 0) Hints(f);
                if (m.hits.Count > 0 && m.id != WhereYouStood) BellWarns(f);
            }
            else if (cue.EndsWith(Release, System.StringComparison.Ordinal)) { if (m.hits.Count > 0) BrushScuff(feet, .5f, -way); }
            else if (cue.EndsWith(Fade, System.StringComparison.Ordinal)) { if (!bound && m.id != MakeRoom) BellFlakes(bell, way, 3, .6f); }
            else
            {
                var w = Window(f, 1f);
                if (w != null && w.level == HitLevel.Low) BrushScuff(new Vector2(NagiEnd(f, w).x, deck), .8f, way);
            }
        }
    }
}
