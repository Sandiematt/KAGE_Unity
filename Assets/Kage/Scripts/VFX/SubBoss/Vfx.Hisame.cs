using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Hisame, the Rain Courier: what her cues, her aura and her change of phase show, and where and for how long (docs/act1-subbosses-vfx.md §3). The pieces themselves are drawn in
    /// Vfx.HisameArt.cs and Vfx.HisameShapes.cs, the cuts of her two fans need no cue (<see cref="HisameFanTrail"/>).
    /// </summary>
    public partial class Vfx
    {
        delegate void HisameArt(Ribbon ink, Ribbon hot, float t);

        /// <summary>Every named moment of Hisame's moves, drawn. <see cref="HisameAbilities.RegisterCues"/> registers each cue id to this one method. An id it does not know draws nothing.</summary>
        public void HisameCue(string cue, Vector2 p, in CueArgs a)
        {
            var f = a.owner;
            bool there = f != null && f.rig != null;
            if (there) ActOnePlaces.Now(f);
            switch (cue)
            {
                case HisameAbilities.KochoGlintCue: HisameTell(f, 0.22f); break;
                case HisameAbilities.CutGlintCue: HisameTell(f, 0.31f); break;
                case HisameAbilities.CrackleCue: HisameCrackle(f); break;
                case HisameAbilities.AtemiCue: HisameAtemi(f); break;
                case HisameAbilities.FanSlashCue: HisameRainOff(f); break;
                case HisameAbilities.StormFanSlashCue: HisameThunderFan(f); break;
                case HisameAbilities.FanWheelCue: if (!a.muteSound) HisameWheel(f); break;       // the silent second one falls while the first still turns
                // Leaving and arriving have the same cue. Inazuma Mist Step asks three times for one slide: where she leaves, nothing in the middle, and where she comes out.
                case HisameAbilities.RainGhostCue:
                    if (!there) break;
                    if (a.muteSound && f.move != null && f.moveFrame < 29) break;
                    HisameStep(f, f.facing, a.muteSound ? 0.8f : 1f);
                    break;
                case HisameAbilities.KochoSmokeCue: if (there) HisameStep(f, 0f, 0.95f); break;
                case HisameAbilities.SmokeBombCue: HisameBombFlight(a); break;
                case HisameAbilities.SmokeBurstCue: HisameScreen(f, p); break;
                case HisameAbilities.RainGustFlightCue: HisameGustTail(a); break;
                case HisameAbilities.RainGustHitCue: HisameGustBreaks(p, a.dir.x < 0f ? -1f : 1f); break;
                case HisameAbilities.InazumaMarkCue: HisameLateMark(a); break;
                case HisameAbilities.InazumaDetonateCue: HisameLateCut(f, p, a); break;
            }
        }

        // ------------------------------------------------------------------------------------------ clocks

        /// <summary>A piece that lives by itself for <paramref name="frames"/> frames: flat colour, and added light one step over it when it has any.</summary>
        void HisamePiece(string name, int order, float frames, bool unscaled, bool lit, HisameArt art)
        {
            float life = frames / 60f;
            Dyn(name, MeshKit.Alpha, order, life, unscaled, (rib, u) => art(rib, null, u * life));
            if (lit) Dyn(name + "Light", AddHDR(1.7f), order + 1, life, unscaled, (rib, u) => art(null, rib, u * life));
        }

        /// <summary>A piece that belongs to the move she is playing: it runs on the move's own clock (<c>t</c> in seconds of it) and is gone when the move is, however it ends.</summary>
        void HisameRide(string name, Fighter f, float frames, int order, bool lit, HisameArt art)
        {
            var m = f.move;
            float from = f.MoveTime;
            for (int k = 0; k < (lit ? 2 : 1); k++)
            {
                bool hot = k == 1;
                Track(hot ? name + "Light" : name, hot ? AddHDR(1.7f) : MeshKit.Alpha, order + k, 4f, (rib, u) =>
                {
                    if (!ActOnePlaces.Playing(f, m) || f.MoveTime - from >= frames) return false;
                    art(hot ? null : rib, hot ? rib : null, (f.MoveTime - from) / 60f);
                    return true;
                });
            }
        }

        static bool HisameMoving(Fighter f) => f != null && f.rig != null && f.move != null && f.IsAttacking;
        static int HisameBehind(Fighter f, int under) => f != null && f.rig != null ? BehindBoth(f, under) : Order - under;

        // ------------------------------------------------------------------------------------------ before a blow

        /// <summary>A bead of water runs up the fan that strikes next and its point glints: both fans, when both will.</summary>
        internal void HisameTell(Fighter f, float size)
        {
            if (!HisameMoving(f)) return;
            var w = HisameFans.Next(f);
            bool far = HisameFans.Strikes(w, false), near = HisameFans.Strikes(w, true) || !far;
            HisameRide("HisameGlint", f, 15f, Order + 62, true, (ink, hot, t) =>
            {
                if (near) HisameGlintArt(ink, hot, HisameFans.At(f, true, 0f), HisameFans.At(f, true, 1f), size, t * 4f);
                if (far) HisameGlintArt(ink, hot, HisameFans.At(f, false, 0f), HisameFans.At(f, false, 1f), size, t * 4f);
            });
        }

        /// <summary>Static on her fans while she crouches for the slide: one short spark, on one or the other.</summary>
        void HisameCrackle(Fighter f)
        {
            if (!HisameMoving(f)) return;
            float seed = Random.value;
            bool near = seed < 0.5f;
            HisameRide("HisameCrackle", f, 6f, Order + 56, true, (ink, hot, t) => HisameCrackleArt(ink, hot, HisameFans.At(f, near, 0f), HisameFans.At(f, near, 1f), t, 0.1f, seed));
        }

        // ------------------------------------------------------------------------------------------ the blow

        /// <summary>A shut fan jabbed, or her elbow: the air it drives ahead of it, on whatever strikes in the drawing.</summary>
        void HisameAtemi(Fighter f)
        {
            if (!HisameMoving(f)) return;
            var w = ActOnePlaces.Window(f, 2f);
            HisameRide("HisameAtemi", f, 10f, Order + 50, true, (ink, hot, t) => HisameAtemiArt(ink, hot, ActOnePlaces.Contact(f, w), new Vector2(f.facing, 0f), t));
        }

        /// <summary>Rain leaves the edge of the fan that cuts, the way the cut goes. A cast throws it forward.</summary>
        void HisameRainOff(Fighter f)
        {
            if (!HisameMoving(f)) return;
            var w = ActOnePlaces.Window(f, 2f);
            bool near = w == null || HisameFans.Strikes(w, true);
            Vector2 p = HisameFans.At(f, near, 0.95f), dir = w == null ? new Vector2(f.facing, 0.12f) : w.strikeVector switch
            {
                StrikeVector.Upward => new Vector2(f.facing * 0.4f, 1f),
                StrikeVector.HighOverhead => new Vector2(f.facing * 0.6f, -0.8f),
                StrikeVector.Low => new Vector2(f.facing, 0.18f),
                _ => new Vector2(f.facing, -0.2f),
            };
            float seed = Random.value;
            dir.Normalize();
            HisamePiece("HisameRainOff", Order + 36, 18f, false, false, (ink, hot, t) => HisameRainOffArt(ink, p, dir, 64f, 6, 4.6f, t, 0.3f, seed));
        }

        /// <summary>The thunder-fan, what she kept of Raikon's Thunder Swing: it bursts open behind the fan that cuts, largest in Lightning Cut.</summary>
        void HisameThunderFan(Fighter f)
        {
            if (!HisameMoving(f)) return;
            var w = ActOnePlaces.Window(f, 3f) ?? HisameFans.Next(f);
            bool near = w == null || HisameFans.Strikes(w, true);
            float r = f.move.id == HisameLightning ? 0.72f : 0.6f, seed = Random.value;
            HisameRide("HisameThunderFan", f, 12f, HisameBehind(f, 10), true, (ink, hot, t) =>
            {
                Vector2 hand = HisameFans.At(f, near, 0f), d = HisameFans.At(f, near, 1f) - hand;
                d = d.sqrMagnitude > 1e-4f ? d.normalized : new Vector2(f.facing, 0f);
                HisameThunderFanArt(ink, hot, hand + d * 0.17f, KMath.Ang(d), r, t, seed);
            });
            HisameRainOff(f);
        }

        /// <summary>The id of the move the slot <see cref="HisameAbilities.LightningCutId"/> plays.</summary>
        const string HisameLightning = "hisame.lightningCut";

        /// <summary>The end of a whole turn, or both fans scooped up: ribs of water run round her hand the way she turned, and rain flies off them.</summary>
        void HisameWheel(Fighter f)
        {
            if (!HisameMoving(f)) return;
            var w = ActOnePlaces.Window(f, 3f);
            bool near = w == null || HisameFans.Strikes(w, true), rises = w != null && w.strikeVector == StrikeVector.Upward;
            float turn = f.facing * (rises ? 1f : -1f), at = f.facing > 0f ? (rises ? -70f : 75f) : (rises ? 250f : 105f), seed = Random.value;
            HisameRide("HisameFanWheel", f, 20f, Order + 40, false, (ink, hot, t) => HisameWheelArt(ink, HisameFans.At(f, near, 0f), 0.72f, at, turn, t, seed));
        }

        // ------------------------------------------------------------------------------------------ her steps

        /// <summary>
        /// Mist on the deck where she leaves or arrives. <paramref name="way"/>: where she goes, 0 for a landing. It is the deck's, and stays when she is gone. Under a landing it is quicker: she
        /// strikes out of it a moment later, and nothing of it may be left if she is struck first.
        /// </summary>
        void HisameStep(Fighter f, float way, float size)
        {
            Vector2 feet = ActOnePlaces.Feet(f);
            float seed = Random.value;
            float pace = way == 0f ? 1.8f : 1f;
            HisamePiece("HisameMistStep", Order - 16, 26f / pace, false, false, (ink, hot, t) => HisameStepArt(ink, feet, way, size, t * pace, seed));
        }

        // ------------------------------------------------------------------------------------------ what she throws

        /// <summary>The smoke bomb in the air: its fuse spits, and small puffs stay behind where it has been.</summary>
        void HisameBombFlight(in CueArgs a)
        {
            var on = a.follow;
            if (on == null) return;
            const int Kept = 8;
            var been = new Vector3[Kept];           // x, y, and when
            int next = 0;
            float life = Mathf.Max(0.1f, a.seconds) * 4f, last = -1f;
            Track("HisameBombTrail", MeshKit.Alpha, Order + 28, life, (rib, u) =>
            {
                if (on == null) return false;
                float t = u * life;
                Vector2 p = on.position;
                if (t - last >= 0.032f)
                {
                    been[next % Kept] = new Vector3(p.x, p.y, t);
                    next++;
                    last = t;
                }
                int n = 0;
                for (int i = 0; i < Mathf.Min(next, Kept); i++)
                {
                    var b = been[i];
                    float old = (t - b.z) / 0.25f;
                    if (old < 0.1f || old >= 1f) continue;
                    HisamePuffs[n++] = new Vector3(b.x, b.y + 0.05f * old, 0.066f * Mathf.Sin(Mathf.Lerp(0.3f, 1f, old) * Mathf.PI));
                }
                HisameCloud(rib, n, 0.009f);
                float spit = 0.5f + 0.5f * Hash(Mathf.FloorToInt(t * 30f), 0.3f);
                GlintShape(rib, p + Vector2.up * 0.18f, 0.12f * spit, 90f * spit, HisameEdge, HisameEdge);
                return true;
            });
        }

        DynFx _hisameScreen, _hisameGust;
        Vector2 _hisameScreenAt, _hisameGustAt;

        /// <summary>A throw that lands asks for its end twice in one frame, where it touched and where it was. One picture is enough.</summary>
        static bool HisameJustPlayed(DynFx fx, Vector2 at, Vector2 p) => fx != null && fx.t < 0.05f && (p - at).sqrMagnitude < 1.5f;

        /// <summary>The bomb bursts: a flat cloud behind the two of them for half a second, and in front of them no more than a few puffs at their feet.</summary>
        void HisameScreen(Fighter f, Vector2 p)
        {
            if (HisameJustPlayed(_hisameScreen, _hisameScreenAt, p)) return;
            float seed = Random.value, floor = f != null && f.rig != null ? ActOnePlaces.Floor(f) : p.y;
            Vector2 c = new(p.x, Mathf.Max(p.y, floor + 0.62f));
            _hisameScreenAt = p;
            _hisameScreen = Dyn("HisameSmokeScreen", MeshKit.Alpha, HisameBehind(f, 20), 0.5f, false, (rib, u) => HisameScreenArt(rib, c, u * 0.5f, seed));
            HisamePiece("HisameSmokeFlash", Order + 32, 25f, false, true, (ink, hot, t) => HisameScreenFrontArt(ink, hot, c, floor, t, seed));
        }

        /// <summary>The rain gust in the air. The blade is the projectile's own body (<see cref="HisameGustBody"/>); this is the rain it drags after it.</summary>
        void HisameGustTail(in CueArgs a)
        {
            var on = a.follow;
            if (on == null) return;
            var flies = on.GetComponent<Projectile>();
            float dir = a.dir.x < 0f ? -1f : 1f, life = Mathf.Max(0.1f, a.seconds) * 4f, seed = Random.value;
            Track("HisameGustTail", MeshKit.Alpha, Order + 29, life, (rib, u) =>
            {
                if (on == null) return false;
                HisameGustTailArt(rib, on.position, flies != null ? flies.Velocity : new Vector2(dir, 0f), u * life, seed);
                return true;
            });
        }

        void HisameGustBreaks(Vector2 p, float dir)
        {
            if (HisameJustPlayed(_hisameGust, _hisameGustAt, p)) return;
            const float Life = 18f / 60f;
            float seed = Random.value;
            _hisameGustAt = p;
            _hisameGust = Dyn("HisameGustBreak", MeshKit.Alpha, Order + 45, Life, false, (rib, u) => HisameGustBreakArt(rib, null, p, dir, u * Life, seed));
        }

        // ------------------------------------------------------------------------------------------ the cut that comes late

        /// <summary>The mark of <c>InazumaDelayedSlash</c>. It rides the hazard and goes with it, and it is out as the cut arrives.</summary>
        void HisameLateMark(in CueArgs a)
        {
            var on = a.follow;
            if (on == null) return;
            var hazard = on.GetComponent<Hazard>();
            Vector2 box = a.size;
            float seconds = Mathf.Max(0.05f, a.seconds), life = seconds * 4f + 1f, seed = Random.value;       // a slowed world warns for longer; the hazard's own count ends it
            Track("HisameLateMark", MeshKit.Alpha, Order - 12, life, (rib, u) =>
            {
                if (on == null) return false;
                float t = u * life, q = hazard != null ? hazard.Age / Mathf.Max(1f, hazard.TelegraphFrames) : t / seconds;
                if (hazard != null ? hazard.Phase != HazardPhase.Telegraph : q >= 1f) return false;
                HisameLateMarkArt(rib, on.position, box.x, box.y, t, Mathf.Clamp01(q), seed);
                return true;
            });
        }

        void HisameLateCut(Fighter f, Vector2 g, in CueArgs a)
        {
            Vector2 box = a.size;
            float seed = Random.value;
            HisamePiece("HisameLateCut", HisameBehind(f, 14), 27f, false, true, (ink, hot, t) => HisameLateCutArt(ink, hot, g, box.x, box.y, t, seed));
            HisamePiece("HisameLateEdge", Order + 47, 11f, false, false, (ink, _, t) => HisameLateEdgeArt(ink, g, box.x, box.y, t));
            GameFeel.Shake(0.18f);
        }

        // ------------------------------------------------------------------------------------------ contact

        /// <summary>A blow of hers landed at <paramref name="p"/>, along <paramref name="dir"/>.</summary>
        public void HisameContact(Fighter f, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            // what she throws breaks where it lands and shows that itself; its hit has no point of her body
            bool late = w != null && w == HisameAbilities.InazumaDelayedSlash?.hit;
            if (w != null && w.points == null && !late) return;
            p = ActOnePlaces.Lands(f, w, p);
            dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : new Vector2(f != null ? f.facing : 1f, 0f);
            bool strong = crit || w != null && (w.heavy || w.knockdown || w.launch);
            float seed = Random.value;
            HisamePiece("HisameSplinters", Order + 46, 14f, true, true, (ink, hot, t) => HisameHitArt(ink, hot, p, dir, strong ? 0.5f : 0.34f, t, seed));
            if (!strong || late) return;
            Vector2 hand = p - dir * 0.42f;
            float mid = KMath.Ang(dir), r = crit ? 1.05f : 0.92f;
            HisamePiece("HisameHitFan", HisameBehind(f, 12), 13f, true, true, (ink, hot, t) => HisameThunderFanArt(ink, hot, hand, mid, r, t, seed));
        }

        /// <summary>A blow of hers was stopped by a guard at <paramref name="p"/>.</summary>
        public void HisameGuarded(Fighter f, Vector2 p, Vector2 dir, HitWindow w)
        {
            dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : new Vector2(f != null ? f.facing : 1f, 0f);
            float seed = Random.value, size = w != null && w.heavy ? 0.46f : 0.34f;
            HisamePiece("HisameGuardSplit", Order + 46, 14f, true, true, (ink, hot, t) => HisameGuardArt(ink, hot, p, dir, size, t, seed));
        }

        // ------------------------------------------------------------------------------------------ between moves

        /// <summary>
        /// The standing motif between moves (<see cref="SubBossAura"/>). A drop falls off a fan now and then and rings on the deck. In "Downpour" (<paramref name="level"/> 1) it rains where she
        /// stands: three thin needles behind her at a time, and sometimes a low curl of mist at her feet.
        /// </summary>
        public void HisameAura(Fighter f, int level)
        {
            if (f == null || f.rig == null || f.state is not (FState.Idle or FState.Walk or FState.Crouch)) return;
            float seed = Random.value, floor = ActOnePlaces.Floor(f);
            if (level == 0)
            {
                Vector2 p = HisameFans.At(f, seed < 0.5f, 0.98f);
                HisamePiece("HisameDrip", Order - 14, 36f, false, false, (ink, hot, t) =>
                {
                    float lands = Mathf.Sqrt(Mathf.Max(0.01f, p.y - floor) / 4.9f);
                    if (t < lands) HisameNeedle(ink, p + Vector2.down * Mathf.Max(0f, 4.9f * t * t - 0.06f - 0.12f * t), p + Vector2.down * (4.9f * t * t), 0.01f, HisameEdge);
                    else HisameRipple(ink, new Vector2(p.x, floor + 0.02f), 0.02f + 0.6f * (t - lands), 0.016f * (1f - (t - lands) / 0.18f), HisameWater);
                });
                return;
            }
            float x = f.Pos.x;
            HisamePiece("HisameDownpour", HisameBehind(f, 8), 20f, false, false, (ink, hot, t) =>
            {
                for (int i = 0; i < 3; i++)
                {
                    float h = Hash(i, seed), s = t * 3f - 0.16f * i, y = Mathf.Lerp(2.3f, 0.3f, s) + 0.2f * h;
                    if (s <= 0f || s >= 1f) continue;
                    Vector2 at = new(x + 1.5f * (Hash(i + 5, seed) - 0.5f) - 0.12f * s, floor + y);
                    HisameNeedle(ink, at + new Vector2(0.05f, 0.34f + 0.16f * h), at, 0.0095f * Mathf.Sin(s * Mathf.PI), HisamePale);
                }
            });
            if (seed > 0.8f) HisameStep(f, 0f, 0.55f);
        }

        /// <summary>The second phase begins, "Downpour": a war fan of rain opens behind her from side to side, and falls.</summary>
        public void HisamePhaseBurst(Fighter f)
        {
            if (f == null || f.rig == null) return;
            Vector2 feet = new(f.Pos.x, ActOnePlaces.Floor(f));
            float seed = Random.value;
            HisamePiece("HisameDownpourFan", HisameBehind(f, 18), 31f, false, true, (ink, hot, t) => HisamePhaseArt(ink, hot, feet, t, seed));
        }
    }
}
