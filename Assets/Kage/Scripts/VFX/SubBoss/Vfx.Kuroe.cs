using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kuroe, the Ink Censor: what her cues, her aura and her change of phase show, and where and for how long (docs/act1-subbosses-vfx.md §3). The pieces themselves are drawn in Vfx.KuroeArt.cs
    /// and Vfx.KuroeShapes.cs, the cut of her brush needs no cue (<see cref="KuroeBrushTrail"/>).
    /// </summary>
    public partial class Vfx
    {
        delegate void KuroeArt(Ribbon ink, Ribbon hot, float t);
        delegate void KuroeRideArt(Ribbon ink, Ribbon hot, float frame);

        /// <summary>Every named moment of Kuroe's moves, drawn. <see cref="KuroeAbilities.RegisterCues"/> registers each cue id to this one method. An id it does not know draws nothing.</summary>
        public void KuroeCue(string cue, Vector2 p, in CueArgs a)
        {
            var f = a.owner;
            if (f != null && f.rig != null) ActOnePlaces.Now(f);
            float face = f != null ? f.facing : a.dir.x < 0f ? -1f : 1f;
            switch (cue)
            {
                case KuroeAbilities.SealGlintCue:
                    if (f == null || f.move == null) break;
                    if (f.move.counterFrom >= 0) KuroeCensure(f, f.move);
                    else KuroeNibGlint(f, f.move);
                    break;
                case KuroeAbilities.InkSoakCue: if (f != null && f.move != null && !a.muteSound) KuroeSoak(f, f.move); break;      // the second, silent one falls while the first still runs
                case KuroeAbilities.InkArcDownCue: KuroeFlick(f, new Vector2(face * 0.95f, -0.25f)); break;
                case KuroeAbilities.InkArcUpCue: KuroeFlick(f, new Vector2(face * 0.55f, 0.85f)); break;
                // Ink Undertow rakes it back to her feet; every other low stroke goes forward along the deck
                case KuroeAbilities.InkSweepCue: KuroeFlick(f, new Vector2(f != null && f.move != null && f.move.id == KuroeAbilities.InkUndertowId ? -face : face, 0.22f)); break;
                case KuroeAbilities.InkPunishCue: KuroeNibOpens(f); KuroeFlick(f, new Vector2(face, 0.05f)); break;
                case KuroeAbilities.InkSlamCue: KuroeSlam(f, face); break;
                case KuroeAbilities.InkWaveFlightCue: KuroeWaveTail(p, a); break;
                case KuroeAbilities.InkWaveHitCue: KuroeWaveBreaks(p, a.dir.x < 0f ? -1f : 1f); break;
                case KuroeAbilities.InkLineMarkCue: KuroeLineMark(a); break;
                case KuroeAbilities.InkLineStrikeCue: KuroeLineBurst(f, p, a); break;
                case KuroeAbilities.RedactionMarkCue: KuroeSealMark(a); break;
                case KuroeAbilities.RedactionBoltCue: KuroeRedaction(f, p, a); break;
            }
        }

        // ------------------------------------------------------------------------------------------ clocks

        /// <summary>A piece that lives by itself for <paramref name="frames"/> frames: its flat ink, and its added gold one step over it when it has any.</summary>
        void KuroePiece(string name, int order, float frames, bool unscaled, bool lit, KuroeArt art)
        {
            float life = frames * KuroeFrame;
            Dyn(name, MeshKit.Alpha, order, life, unscaled, (rib, u) => art(rib, null, u * life));
            if (lit) Dyn(name + "Light", AddHDR(1.5f), order + 1, life, unscaled, (rib, u) => art(null, rib, u * life));
        }

        /// <summary>A piece that belongs to a move: it runs <paramref name="frames"/> frames of the move's own clock and is gone when the move is, however it ends.</summary>
        void KuroeRide(string name, Fighter f, MoveDef m, float frames, int order, bool lit, KuroeRideArt art)
        {
            float from = f.MoveTime;
            for (int k = 0; k < (lit ? 2 : 1); k++)
            {
                bool hot = k == 1;
                Track(hot ? name + "Light" : name, hot ? AddHDR(1.6f) : MeshKit.Alpha, order + k, 4f, (rib, u) =>
                {
                    if (!ActOnePlaces.Playing(f, m) || f.MoveTime - from >= frames) return false;
                    art(hot ? null : rib, hot ? rib : null, f.MoveTime - from);
                    return true;
                });
            }
        }

        /// <summary>
        /// A mark on the deck that rides its hazard: <paramref name="art"/> gets the seconds it has been there and how much of the warning has run, 0 to 1. It goes with the hazard's object, so a
        /// hazard that is killed takes it along, and it stops as the strike begins.
        /// </summary>
        void KuroeMark(string name, in CueArgs a, System.Action<Ribbon, Hazard, Vector2, float, float> art)
        {
            var on = a.follow;
            if (on == null) return;
            var hazard = on.GetComponent<Hazard>();
            float seconds = Mathf.Max(0.05f, a.seconds), life = seconds * 4f + 1f;       // a slowed world warns for longer; the hazard's own count ends it
            Track(name, MeshKit.Alpha, Order - 12, life, (rib, u) =>
            {
                if (on == null) return false;
                float t = u * life, q = hazard != null ? hazard.Age / Mathf.Max(1f, hazard.TelegraphFrames) : t / seconds;
                if (hazard != null ? hazard.Phase != HazardPhase.Telegraph : q >= 1f) return false;
                art(rib, hazard, on.position, t, Mathf.Clamp01(q));
                return true;
            });
        }

        // ------------------------------------------------------------------------------------------ before a blow

        /// <summary>The nib catches the light: four gold corners shut on the point of the brush.</summary>
        void KuroeNibGlint(Fighter f, MoveDef m)
        {
            if (f == null || f.rig == null) return;
            const float Frames = 15f;
            KuroeRide("KuroeNibGlint", f, m, Frames, Order + 62, true, (ink, hot, t) =>
            {
                Vector2 tip = ActOnePlaces.Weapon(f, 0.96f);
                KuroeTellArt(ink, hot, tip, KMath.Ang(tip - ActOnePlaces.Weapon(f, 0.5f)) * 0.25f, 0.19f, t / Frames);
            });
        }

        /// <summary>The brush drinks before a heavy stroke or a cast.</summary>
        void KuroeSoak(Fighter f, MoveDef m)
        {
            if (f == null || f.rig == null) return;
            const float Frames = 22f;
            float seed = Random.value;
            KuroeRide("KuroeInkSoak", f, m, Frames, Order + 44, false, (ink, hot, t) =>
                KuroeSoakArt(ink, ActOnePlaces.Weapon(f, 0.6f), ActOnePlaces.Weapon(f, 1f), t * KuroeFrame, t / Frames, seed));
        }

        /// <summary>
        /// Censure: the open seal before her palm for as long as the stance catches a blow, its border running out with the frames that are left. Whoever strikes into it is signed for: the seal
        /// shuts black where it hangs and is struck out while her answer comes (<see cref="KuroeAbilities.InkPunishCue"/> and her cut). Broken off, it is gone at once.
        /// </summary>
        void KuroeCensure(Fighter f, MoveDef m)
        {
            if (f == null || f.rig == null) return;
            const float Half = 0.25f;
            float signed = -1f, life = 6f, left = 1f;
            Vector2 at = default;
            KuroeNibGlint(f, m);
            Track("KuroeCensureSeal", MeshKit.Alpha, Order + 48, life, (rib, u) =>
            {
                float now = u * life;
                if (signed < 0f)
                {
                    if (ActOnePlaces.Playing(f, m))
                    {
                        if (f.MoveTime > m.counterTo + 0.5f) return false;
                        at = KuroePalm(f);
                        left = 1f - Mathf.InverseLerp(m.counterFrom, m.counterTo, f.MoveTime);
                        KuroeWardArt(rib, at, Half, (f.MoveTime - m.counterFrom) * KuroeFrame, left);
                        return true;
                    }
                    if (m.counterAnswer == null || !ActOnePlaces.Playing(f, m.counterAnswer)) return false;
                    signed = now;
                }
                float t = now - signed;
                if (t > 17f * KuroeFrame) return false;
                KuroeSeal(rib, at, Half * Mathf.Lerp(1.55f, 1.12f, KuroeSpan(t, 0f, 2f)), -7f * f.facing, 1f, KuroeSpan(t, 6f, 17f), 0.3f);
                return true;
            });
        }

        /// <summary>
        /// The open hand she holds out in her stance. Her set names no hands, so on the drawing it is measured from where the staff is planted: the palm is two thirds of the staff's drawn length ahead
        /// of it and half of it up, and the seal hangs a hand's breadth further out.
        /// </summary>
        static Vector2 KuroePalm(Fighter f)
        {
            if (f.Sprites == null) return f.rig.World(B.HandN, Vector2.zero) + new Vector2(f.facing * 0.2f, 0.1f);
            Vector2 hand = ActOnePlaces.Weapon(f, 0f);
            float staff = (ActOnePlaces.Weapon(f, 1f) - hand).magnitude;
            return hand + new Vector2(f.facing * staff * 0.86f, staff * 0.42f);
        }

        // ------------------------------------------------------------------------------------------ the blow

        /// <summary>Ink that leaves the brush where it turns: a handful of drops the way the stroke goes. They have left it, and fall by themselves.</summary>
        void KuroeFlick(Fighter f, Vector2 dir)
        {
            if (f == null || f.rig == null) return;
            var w = ActOnePlaces.Window(f, 2f);
            if (w != null && w.strikeVector == StrikeVector.Thrust) dir = new Vector2(f.facing, 0.05f);
            Vector2 p = ActOnePlaces.Weapon(f, 0.92f);
            float floor = ActOnePlaces.Floor(f), seed = Random.value, speed = 3.6f + 1.2f * Random.value;
            dir.Normalize();
            KuroePiece("KuroeInkFlick", Order + 36, 21f, false, false, (ink, hot, t) => KuroeSpatter(ink, p, dir, 62f, 6, speed, t, 0.35f, floor, seed, 0.034f));
        }

        /// <summary>The split nib opens on the point of a stroke that goes straight through.</summary>
        void KuroeNibOpens(Fighter f)
        {
            if (f == null || f.rig == null || f.move == null) return;
            KuroeRide("KuroeNib", f, f.move, 9f, Order + 52, false, (ink, hot, t) =>
            {
                float s = t / 9f, open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(s * 2.2f + 0.25f)), thin = 1f - KMath.Smooth01((s - 0.3f) / 0.7f);
                Vector2 tip = ActOnePlaces.Weapon(f, 1f), dir = tip - ActOnePlaces.Weapon(f, 0.5f);
                if (dir.sqrMagnitude < 1e-4f) dir = new Vector2(f.facing, 0f);
                KuroeNib(ink, tip + dir.normalized * (0.16f + 0.3f * open), dir, 0.62f * open, 0.075f * thin, 0.05f + 0.1f * open);
            });
        }

        /// <summary>The brush comes down on the deck: a crown of ink where its head struck.</summary>
        void KuroeSlam(Fighter f, float face)
        {
            if (f == null || f.rig == null) return;
            Vector2 g = new(ActOnePlaces.Weapon(f, 0.86f).x, ActOnePlaces.Floor(f));
            float seed = Random.value;
            KuroePiece("KuroeInkCrown", Order + 34, 26f, false, false, (ink, hot, t) => KuroeSlamArt(ink, g, face, t, 0.92f, seed));
            GameFeel.Shake(0.1f);
        }

        // ------------------------------------------------------------------------------------------ the wave

        /// <summary>The ink wave in the air. Its body is the projectile's own (<see cref="KuroeWaveBody"/>); this is the dry tail it drags, for as long as it flies.</summary>
        void KuroeWaveTail(Vector2 p, in CueArgs a)
        {
            var on = a.follow;
            if (on == null) return;
            float dir = a.dir.x < 0f ? -1f : 1f, life = Mathf.Max(0.1f, a.seconds) * 4f, seed = Random.value;
            Track("KuroeWaveTail", MeshKit.Alpha, Order + 29, life, (rib, u) =>
            {
                if (on == null) return false;
                KuroeWaveTailArt(rib, on.position, dir, u * life, seed);
                return true;
            });
        }

        DynFx _kuroeSplat;
        Vector2 _kuroeSplatAt;

        /// <summary>Where the wave breaks: on somebody, or in the air at the end of its flight. A wave that lands asks for both in one frame, and gets one.</summary>
        void KuroeWaveBreaks(Vector2 p, float dir)
        {
            if (_kuroeSplat != null && _kuroeSplat.t < 0.05f && (p - _kuroeSplatAt).sqrMagnitude < 1.5f) return;
            float seed = Random.value;
            Vector2 way = new(dir, 0.12f);
            _kuroeSplatAt = p;
            _kuroeSplat = Dyn("KuroeInkSplat", MeshKit.Alpha, Order + 45, 22f * KuroeFrame, false, (rib, u) =>
            {
                float t = u * 22f * KuroeFrame;
                KuroeBlot(rib, p, 0.48f, way, KuroeSpan(t, 2f, 20f), seed);
                KuroeSpatter(rib, p, way, 150f, 7, 4.2f, t, 0.36f, p.y - 1.2f, seed + 0.4f, 0.034f);
            });
        }

        // ------------------------------------------------------------------------------------------ the deck

        void KuroeLineMark(in CueArgs a)
        {
            float wide = a.size.x, seed = Random.value;
            KuroeMark("KuroeLineMark", a, (rib, hazard, g, t, q) => KuroeLineMarkArt(rib, g, wide, t, q, seed));
        }

        void KuroeLineBurst(Fighter f, Vector2 g, in CueArgs a)
        {
            float wide = a.size.x, seed = Random.value;
            KuroePiece("KuroeLineBurst", KuroeBehind(f, 14), 24f, false, true, (ink, hot, t) => KuroeLineBurstArt(ink, hot, g, wide, t, seed));
            GameFeel.Shake(0.16f);
        }

        void KuroeSealMark(in CueArgs a)
        {
            float wide = a.size.x, seed = Random.value;
            KuroeMark("KuroeSealMark", a, (rib, hazard, g, t, q) =>
            {
                float stood = hazard != null ? (hazard.Age - hazard.Def.followFrames) * KuroeFrame : t;
                KuroeSealMarkArt(rib, g, wide, t, stood, q, seed);
            });
        }

        void KuroeRedaction(Fighter f, Vector2 g, in CueArgs a)
        {
            Vector2 box = a.size;
            float seed = Random.value;
            KuroePiece("KuroeRedaction", KuroeBehind(f, 16), 26f, false, true, (ink, hot, t) => KuroeRedactionArt(ink, hot, g, box.x, box.y, t, seed));
            KuroePiece("KuroeRedactionInk", Order + 33, 24f, false, false, (ink, hot, t) => KuroeSpatter(ink, g + Vector2.up * 0.1f, Vector2.up, 150f, 8, 4.4f, t, 0.4f, g.y, seed + 0.2f, 0.032f));
            GameFeel.Shake(0.26f);
        }

        /// <summary>Behind the two who fight, whoever struck last; without a fighter, behind everything of the effects.</summary>
        static int KuroeBehind(Fighter f, int under) => f != null && f.rig != null ? BehindBoth(f, under) : Order - under;

        // ------------------------------------------------------------------------------------------ contact

        /// <summary>A blow of hers landed at <paramref name="p"/>, along <paramref name="dir"/>.</summary>
        public void KuroeContact(Fighter f, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            if (w == KuroeAbilities.InkWave?.hit) return;                 // the wave breaks where it lands (KuroeWaveBreaks)
            p = ActOnePlaces.Lands(f, w, p);
            dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : new Vector2(f != null ? f.facing : 1f, 0f);
            float seed = Random.value;
            bool strong = crit || w != null && (w.heavy || w.knockdown || w.launch);
            // the seal is in her left palm: where that lands it leaves its print and no blot
            bool palm = w != null && w.points is { Length: > 0 } && w.points[0] == HitPoint.Fist;
            if (palm)
                KuroePiece("KuroePalmSeal", Order + 47, 19f, true, false, (ink, hot, t) =>
                    KuroeSeal(ink, p, 0.17f * Mathf.Lerp(1.6f, 1f, KuroeSpan(t, 0f, 2f)), 9f, 1f, KuroeSpan(t, 8f, 19f), seed, 0.013f));
            else
                KuroePiece("KuroeBlot", Order + 46, 19f, true, true, (ink, hot, t) => KuroeHitArt(ink, hot, p, dir, t, strong ? 0.52f : 0.36f, seed));
            if (!strong || w == KuroeAbilities.RedactionSeal?.hit) return;                 // that one has brought a seal of its own
            Vector2 set = p + dir * 0.16f + Vector2.up * 0.08f;
            float half = crit || w != null && w.knockdown ? 0.52f : 0.42f, lean = -8f * Mathf.Sign(dir.x == 0f ? 1f : dir.x);
            KuroePiece("KuroeHitSeal", KuroeBehind(f, 12), 24f, true, false, (ink, hot, t) =>
                KuroeSeal(ink, set, half * Mathf.Lerp(1.35f, 1f, KuroeSpan(t, 0f, 2.5f)), lean, 1f, KuroeSpan(t, 9f, 24f), seed));
        }

        /// <summary>A blow of hers was stopped by a guard at <paramref name="p"/>.</summary>
        public void KuroeGuarded(Fighter f, Vector2 p, Vector2 dir, HitWindow w)
        {
            dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : new Vector2(f != null ? f.facing : 1f, 0f);
            float seed = Random.value, size = w != null && w.heavy ? 0.5f : 0.38f;
            KuroePiece("KuroeGuardBar", Order + 46, 12f, true, true, (ink, hot, t) => KuroeGuardArt(ink, hot, p, dir, t, size, seed));
        }

        // ------------------------------------------------------------------------------------------ between moves

        /// <summary>
        /// The standing motif between moves (<see cref="SubBossAura"/>). A drop falls from her brush now and then. In "Redacted" (<paramref name="level"/> 1) short bars of the censor also strike
        /// out the air behind her, one at a time.
        /// </summary>
        public void KuroeAura(Fighter f, int level)
        {
            if (f == null || f.rig == null || f.state is not (FState.Idle or FState.Walk or FState.Crouch)) return;
            float seed = Random.value, floor = ActOnePlaces.Floor(f);
            if (level == 0 || seed < 0.4f)
            {
                Vector2 p = ActOnePlaces.Weapon(f, 0.9f);
                KuroePiece("KuroeDrip", Order - 14, 34f, false, false, (ink, hot, t) =>
                {
                    float fallen = 4.9f * t * t, lands = Mathf.Sqrt(Mathf.Max(0.01f, p.y - floor) / 4.9f);
                    if (t < lands) KuroeDrop(ink, p + Vector2.down * fallen, Vector2.down, 0.04f + 0.09f * t, 0.02f);
                    else
                    {
                        float s = (t - lands) / 0.14f, w = 0.075f * (0.6f + 0.6f * s) * (1f - s * s);
                        if (s < 1f) KuroeStroke(ink, null, new Vector2(p.x - w, floor + 0.016f), new Vector2(p.x + w, floor + 0.016f), 0f, 0.022f * (1f - 0.6f * s), 0f, 1f, 0f, seed, true, 0.006f);
                    }
                });
                if (level == 0) return;
            }
            float side = Random.value < 0.5f ? -1f : 1f, len = Random.Range(0.13f, 0.24f);
            Vector2 c = new(f.Pos.x + Random.Range(-0.62f, 0.62f), floor + Random.Range(0.35f, 2.05f));
            KuroePiece("KuroeStruckOut", KuroeBehind(f, 8), 26f, false, false, (ink, hot, t) =>
                KuroeStroke(ink, null, c - new Vector2(side * len, 0f), c + new Vector2(side * len, 0f), 0f, 0.062f, KMath.Apply(Ease.InQuad, KuroeSpan(t, 13f, 26f)),
                    KMath.Apply(Ease.OutExpo, KuroeSpan(t, 0f, 7f)), 0.5f * KuroeSpan(t, 10f, 26f), seed, true, 0.008f));
        }

        /// <summary>The second phase begins, "Redacted": three bars strike out the air behind her and her seal is set on them.</summary>
        public void KuroePhaseBurst(Fighter f)
        {
            if (f == null || f.rig == null) return;
            Vector2 feet = new(f.Pos.x, ActOnePlaces.Floor(f));
            float face = f.facing;
            KuroePiece("KuroeRedacted", KuroeBehind(f, 18), 31f, false, true, (ink, hot, t) => KuroePhaseArt(ink, hot, feet, t, face));
        }
    }
}
