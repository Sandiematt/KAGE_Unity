using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The close-quarters set (2026-12-01, owner: "while in close range the raikon's VFX are not being properly shown"; docs/raikon-ascendant-vfx.md,
    /// "Close-quarters set"). Up close he mostly throws his tachi strings (punches, kicks and cuts from the family's set) and his short abilities. Those
    /// carried none of his cues: they drew only a 0.16 s blade trail and a contact spark when they landed, and in phase 1 almost nothing. Now every blow
    /// he throws with Kage inside <see cref="CloseRange"/> plays one of three effects from its first active frame, in every phase
    /// (<see cref="RaikonLook.Strike"/> → <see cref="CloseStrike"/>):
    /// <list type="bullet">
    /// <item><see cref="CloseCutCue"/>: a blade window. The drawn blade's own cut (<see cref="RaikonBladeTrail"/>) sheds sparks and, from phase 2, arcs.</item>
    /// <item><see cref="CloseKickCue"/>: a foot, shin or knee window. A short sharp streak on the boot's own path, gone within 7 frames; a low kick kicks up dust.</item>
    /// <item><see cref="CloseRamCue"/>: the hilt, a fist or the palm. A cone of hard shards behind one bow of force, with sparks.</item>
    /// </list>
    /// Each one grows with the phase like his combat look: phase 1 has steel, air shear, embers and white static (no lightning); phase 2 adds crimson arcs;
    /// phase 3 adds a forked bolt, a shock ring and an arc into the floor. They are frequent by construction, since every close blow carries one, and his
    /// close abilities (<see cref="CloseQuartersIds"/>) come round more often.
    /// </summary>
    public static partial class RaikonAscendant
    {
        public const string CloseCutCue = "VFX_Raikon_Close_Cut", CloseKickCue = "VFX_Raikon_Close_Kick", CloseRamCue = "VFX_Raikon_Close_Ram";

        /// <summary>Every cue id of the close-quarters set (a property: <see cref="CueIds"/> joins it in its own initializer, in another part of the class).</summary>
        public static string[] CloseCueIds => new[] { CloseCutCue, CloseKickCue, CloseRamCue };

        /// <summary>
        /// Foot-to-foot distance (m) inside which a blow of his is a close-quarters blow: the reach of his painted blade (about 1.6 m from his feet) plus
        /// a step. A cut that starts farther off (Crimson Flash's dash, a blink) keeps its own effects only.
        /// </summary>
        public const float CloseRange = 2.0f;

        /// <summary>His close abilities (each one's distance band starts at or under 0.3 m): featured so they come round often when Kage is in close.</summary>
        public static readonly string[] CloseQuartersIds = { PommelKickId, TsubaPressId, StaticPalmId, AscendantRushId, RaijinCoilId };

        /// <summary>The close abilities that make room: the pommel and boot of his first form, and the palm from the second on.</summary>
        public static readonly string[] ShoveIds = { PommelKickId, StaticPalmId };

        /// <summary>
        /// How the close abilities are featured: picked half again as often (<see cref="AbilityDef.weight"/>, on top of their phase's and the expansion's),
        /// a quarter shorter cooldown, and at least a 75 % chance when the AI rolls them.
        /// </summary>
        public const float CloseQuartersWeight = 1.5f, CloseQuartersCooldown = 0.75f, CloseQuartersChance = 0.75f;

        static void FeatureCloseQuarters()
        {
            foreach (var id in CloseQuartersIds)
            {
                var a = AbilityCatalog.Get(id);
                if (a == null) continue;
                a.weight *= CloseQuartersWeight;
                a.cooldownFrames = Mathf.RoundToInt(a.cooldownFrames * CloseQuartersCooldown);
                a.chance = Mathf.Max(a.chance, CloseQuartersChance);
            }
            // the ones that throw Kage back are also his answer to being crowded, or to the same blow over and over (PushAway)
            foreach (var id in ShoveIds) PushAway.Mark(AbilityCatalog.Get(id));
        }

        static void RegisterCloseQuartersCues()
        {
            EffectCues.Register(CloseCutCue, PlayCloseCut);
            EffectCues.Register(CloseKickCue, PlayCloseKick);
            EffectCues.Register(CloseRamCue, PlayCloseRam);
        }

        /// <summary>True when <paramref name="f"/>'s foe stands inside <see cref="CloseRange"/> of him.</summary>
        public static bool InCloseRange(Fighter f) => f != null && f.opponent != null && Mathf.Abs(f.opponent.Pos.x - f.Pos.x) <= CloseRange;

        /// <summary>The close-quarters cue for a blow of <paramref name="w"/>: the cut for a blade, the kick for a foot, shin or knee, the ram for the rest (the hilt, a fist).</summary>
        public static string CloseCueFor(HitWindow w)
        {
            if (w == null) return null;
            if (w.points == null || w.points.Length == 0) return w.sword ? CloseCutCue : CloseRamCue;
            foreach (var p in w.points) if (p is HitPoint.Blade or HitPoint.BladeN) return CloseCutCue;
            foreach (var p in w.points) if (IsLeg(p)) return CloseKickCue;
            return CloseRamCue;
        }

        static bool IsLeg(HitPoint p) => p is HitPoint.FootN or HitPoint.FootF or HitPoint.ShinN or HitPoint.ShinF or HitPoint.KneeN;

        /// <summary>
        /// A blow of <paramref name="f"/>'s opened its active frames (<see cref="CombatLook.Strike"/>, the rig posed on the window's first frame): inside
        /// <see cref="CloseRange"/>, its close-quarters cue, carrying the window.
        /// </summary>
        public static void CloseStrike(Fighter f, HitWindow w)
        {
            if (w == null || !InCloseRange(f)) return;
            string cue = CloseCueFor(w);
            Vector2 at = f.Pos + Vector2.up * 1.05f;
            if (f.rig != null && RaikonAnchors.Strike(f, StrikeKind(w, cue), w, out _, out var tip)) at = tip;
            EffectCues.Play(cue, at, new CueArgs { owner = f, dir = new Vector2(f.facing, 0f), scale = 1f, window = w });
        }

        /// <summary>The window's striking part for <paramref name="cue"/>: its blade, its leg, else its first point.</summary>
        static HitPoint StrikeKind(HitWindow w, string cue)
        {
            if (w.points == null || w.points.Length == 0) return cue == CloseCutCue ? HitPoint.Blade : HitPoint.Fist;
            foreach (var p in w.points)
            {
                if (cue == CloseCutCue && (p is HitPoint.Blade or HitPoint.BladeN)) return p;
                if (cue == CloseKickCue && IsLeg(p)) return p;
            }
            return w.points[0];
        }

        /// <summary>The floor under both fighters (the lower of their feet).</summary>
        static float FloorUnder(Fighter f) => f.opponent != null ? Mathf.Min(f.Pos.y, f.opponent.Pos.y) : f.Pos.y;

        /// <summary>The striking part's live segment for as long as the blow that opened it runs.</summary>
        static Vfx.StrikeSampler Sampler(Fighter f, HitWindow w, HitPoint kind)
        {
            var m = f.move;
            var drawing = RaikonAnchors.Now(f);
            var clip = drawing?.Clip;
            float face = f.facing;
            Vector2 last = f.Pos;
            return (out Vector2 a, out Vector2 b) =>
            {
                a = b = default;
                if (f == null || f.rig == null || !f.IsAttacking || f.move != m || f.moveFrame > w.to + 1) return false;
                if (drawing != null && (f.facing != face || drawing.Clip != clip || (f.Pos - last).sqrMagnitude > 1f)) return false;
                last = f.Pos;
                return RaikonAnchors.Strike(f, kind, w, out a, out b);
            };
        }

        /// <summary>Move frames of the swing before a window that a crescent draws (an eased cut or kick has done most of its travel by then).</summary>
        public const int CloseLeadFrames = 6;

        /// <summary>
        /// The swing that led into window <paramref name="w"/>, oldest first: the striking part's posed segment on each of the last
        /// <see cref="CloseLeadFrames"/> frames, walking back from now until the part stops or turns back (the wind-up's draw-back is not the blow).
        /// </summary>
        static List<(Vector2 inner, Vector2 outer)> LeadOf(Fighter f, HitWindow w, HitPoint kind)
        {
            var lead = new List<(Vector2, Vector2)>();
            if (!RaikonAnchors.Strike(f, kind, w, out _, out var tipNow)) return lead;
            Vector2 next = tipNow, travel = Vector2.zero;
            for (int k = 1; k <= CloseLeadFrames; k++)
            {
                if (!RaikonAnchors.Strike(f, kind, w, out var a, out var b, k)) break;
                Vector2 step = next - b;
                if (step.sqrMagnitude < 0.01f * 0.01f)
                {
                    if (f.Sprites != null) continue;     // A sheet may hold one drawing for two frames.
                    break;
                }
                if (travel != Vector2.zero && Vector2.Dot(step, travel) < 0f) break;   // turned back: the wind-up
                travel = step;
                next = b;
                lead.Add((a, b));
            }
            lead.Reverse();
            return lead;
        }

        public static void PlayCloseCut(Vector2 pos, in CueArgs a)
        {
            var v = V;
            var f = a.owner; var w = a.window;
            if (v == null || f == null || f.rig == null || w == null) return;
            var kind = StrikeKind(w, CloseCutCue);
            v.CloseCrescent(Sampler(f, w, kind), Vfx.CloseKind.Blade, PhaseOf(f), FloorUnder(f), LeadOf(f, w, kind), shape: f.Sprites == null);       // his drawn blade leaves its own cut
            // a thrust runs along the blade, where a cut has nothing to show: the spearhead, for the ordinary thrust that has no cue for it
            if (f.Sprites != null && f.Sprites.Clip.attackType == "thrust" && !f.move.cues.Exists(c => c.cue == NeedleCue))
                v.NeedleFlash(RaikonAnchors.Hilt(f), RaikonAnchors.Blade(f, 1f) - RaikonAnchors.Hilt(f));
        }

        public static void PlayCloseKick(Vector2 pos, in CueArgs a)
        {
            var v = V;
            var f = a.owner; var w = a.window;
            if (v == null || f == null || f.rig == null || w == null) return;
            var kind = StrikeKind(w, CloseKickCue);
            v.CloseCrescent(Sampler(f, w, kind), Vfx.CloseKind.Limb, PhaseOf(f), FloorUnder(f), LeadOf(f, w, kind));
        }

        public static void PlayCloseRam(Vector2 pos, in CueArgs a)
        {
            var v = V;
            var f = a.owner; var w = a.window;
            if (v == null || f == null || f.rig == null || w == null) return;
            if (!RaikonAnchors.Strike(f, StrikeKind(w, CloseRamCue), w, out var root, out var tip)) return;
            Vector2 face = new(f.facing, 0f), along = tip - root;
            Vector2 dir = along.sqrMagnitude > 1e-6f ? (along.normalized + face).normalized : face;    // the limb's line, leaning into the way he faces
            v.CloseRam(tip, dir, PhaseOf(f), w.heavy ? 1.25f : 1f);
        }
    }
}
