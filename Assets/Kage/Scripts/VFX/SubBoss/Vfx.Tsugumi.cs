using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Tsugumi, the Memory Courier (Act II sub-boss I): <b>sealed glass</b> (docs/act2-subbosses-vfx.md). She carries stored memories sealed in glass,
    /// and her light is the light of the soul vials on her hat: sakura pink with a porcelain core, rose-gold sparks. The Courier's Fan glint builds at
    /// her throwing hand into each release and every kunai trails a short pink streak; the high, mid and low throws read by order and height alone, and
    /// the low kunai also marks the floor. Her knife cuts each leave one thin pink arc, and Courier Step curls wine-coloured smoke at her feet where she
    /// leaves and again where she stops (her tip's "second puff"). A heavy hit cracks two tiny pink glass chips off the contact. Nothing of Akari's.
    /// </summary>
    public partial class Vfx
    {
        public static readonly Color TsugumiGlintCore = TsugumiPalette.Hot;      // porcelain, the glass's hot core
        public static readonly Color TsugumiGlint = TsugumiPalette.Eye;          // soul-vial pink, lit
        public static readonly Color TsugumiGlintDeep = TsugumiPalette.Accent;   // soul-vial pink
        public static readonly Color TsugumiSpark = TsugumiPalette.RoseGold;     // her rose-gold filigree (sparks burn at 2.6: drawn at under half alpha)
        public static readonly Color TsugumiSmoke = KMath.Hex("#7A4A5C").WithA(0.45f); // wine silk gone to ash: mid-value, so it reads on dark and light stages

        const float KunaiTrailLength = 0.92f;    // stays below the 1.8 m spacing of the closest throws

        // =========================================================================================== Courier's Fan

        /// <summary>
        /// Courier's Fan, from its tell frame: a pink glint rides the throwing hand and builds into each release, from the tell for the first kunai and
        /// over the last 8 frames for the next two, then goes out on the release frame as the kunai's own trail takes over. The release frames come
        /// from the move (<see cref="MoveDef.projectileFrame"/>, <see cref="MoveDef.extraThrows"/>).
        /// </summary>
        public void TsugumiFanGlint(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null) return;
            var releases = new List<int>(3);
            if (m.projectile != null && m.projectileFrame >= 0) releases.Add(m.projectileFrame);
            foreach (var t in m.extraThrows) releases.Add(t.frame);
            if (releases.Count == 0) return;
            releases.Sort();
            float start = f.MoveTime;
            float life = (m.total + 6) / 60f;
            Track("TsugumiFanGlint", AddHDR(1.7f), Order + 64, life, (rib, u) =>
            {
                if (f == null || f.rig == null || f.state != FState.Attack || f.move != m) return false;
                float t = f.MoveTime;
                int i = 0;
                while (i < releases.Count && t >= releases[i]) i++;
                if (i >= releases.Count) return false;
                float from = i == 0 ? start : Mathf.Max(releases[i - 1] + 1f, releases[i] - 8f);
                float k = Mathf.Clamp01((t - from) / Mathf.Max(1f, releases[i] - 1f - from));
                k *= k;
                if (k <= 0.01f) return true;
                Vector2 hand = f.rig.World(B.HandN, f.NearBladeBaseLocal);
                float size = Mathf.Lerp(0.05f, 0.16f, k), rot = 14f + 22f * k;
                GlintShape(rib, hand, size, rot, TsugumiGlint.WithA(0.7f * (0.4f + 0.6f * k)), TsugumiGlintDeep.WithA(0f));
                GlintShape(rib, hand, size * 0.45f, rot, TsugumiGlintCore.WithA(0.5f + 0.5f * k), TsugumiGlintCore.WithA(0f));
                return true;
            });
        }

        /// <summary>
        /// One thrown kunai's trail (the fan's flight cue, riding the projectile): a short tapered pink streak behind the grip with a porcelain core,
        /// no longer than the distance flown. A <see cref="HitLevel.Low"/> kunai also draws a faint pink line on the floor under its trail.
        /// Ends on the frame the kunai is gone.
        /// </summary>
        public void TsugumiKunaiTrail(Vector2 pos, in CueArgs a)
        {
            var follow = a.follow;
            if (follow == null) return;
            var proj = follow.GetComponent<Projectile>();
            bool low = proj != null && proj.Def != null && proj.Def.hit != null && proj.Def.hit.level == HitLevel.Low;
            float travel = a.dir.x < 0f ? -1f : 1f;
            Vector2 spawn = pos;
            float floor = (a.owner != null && a.owner.rig != null ? a.owner.rig.groundY : 0f) + 0.02f;
            float life = Mathf.Max(0.25f, a.seconds) + 0.2f;
            Track("TsugumiKunaiTrail", AddHDR(1.5f), Order + 31, life, (rib, u) =>
            {
                if (follow == null) return false;
                Vector2 p = follow.position;
                Vector2 back = new(-travel, 0f);
                Vector2 head = p + back * 0.17f;                          // the grip end of the knife
                float len = Mathf.Min(KunaiTrailLength, Mathf.Max(0f, Mathf.Abs(head.x - spawn.x)));
                if (len < 0.02f) return true;
                Vector2 tail = head + back * len;
                Streak(rib, tail, head, 0.054f, TsugumiGlintDeep.WithA(0.82f));
                for (int i = 0; i < 3; i++)
                {
                    Vector2 chip = head + back * (len * (0.23f + i * 0.28f));
                    chip.y += (i == 1 ? -1f : 1f) * len * 0.066f;
                    GlassQuill(rib, chip + back * (0.22f * len), chip, 0.023f * len, 0.8f, 0.8f);
                }
                Streak(rib, tail + back * (-len * 0.35f), head, 0.008f, TsugumiGlintCore.WithA(0.95f));
                if (low) Streak(rib, new Vector2(tail.x, floor) + back * (len * 0.25f), new Vector2(head.x, floor), 0.008f, TsugumiGlintDeep.WithA(0.45f));
                return true;
            });
        }

        // =========================================================================================== her knife

        /// <summary>
        /// The tell of a knife move (Courier Step, Dash Cut, Rising Knife, Return to Sender): the pink glint, once, riding the knife about to cut (up to
        /// nine frames, out before the knife turns into the blow), and one thin pink arc for each of the move's blows.
        /// </summary>
        public void TsugumiKnifeGlint(Fighter f, Vector2 pos, bool heavy)
        {
            var m = f != null ? f.move : null;
            if (f == null || f.rig == null || m == null) return;
            float from = f.MoveTime, to = from + 9f;
            if (m.hits.Count > 0) to = Mathf.Min(to, m.hits[0].from - 3f);
            BladeGlint(f, m, from, Mathf.Max(from + 3f, to), heavy ? 0.17f : 0.13f, TsugumiGlint.WithA(0.75f), TsugumiGlintCore, false, "TsugumiKnifeGlint");
            CutArcs(f, TsugumiGlintDeep.WithA(0.9f), TsugumiGlintCore.WithA(0.95f), heavy ? 0.05f : 0.045f, 2f, 100f);
            TsugumiPrismCuts(f, heavy);
            if (heavy && m.hits.Count > 0) TsugumiMantle(f, false);
        }

        /// <summary>
        /// Courier Step leaves (its tell, and again where she stops): a small curl of wine-coloured smoke at her feet with one pink vial mote, the
        /// smoke her tip tells the player to watch for.
        /// </summary>
        public void TsugumiStepSmoke(Fighter f, Vector2 pos)
        {
            Vector2 feet = f != null && f.rig != null ? new Vector2(f.Pos.x, f.rig.groundY) : pos;
            SmokeCurl(feet, f != null ? f.facing : 1f, TsugumiSmoke, TsugumiGlint.WithA(0.8f), 3, 1);
        }

        // =========================================================================================== contact & guard

        /// <summary>
        /// A kunai or knife landed: a small pink nick across the line of the blow, a porcelain glint and a few rose-gold sparks along it. A heavy hit
        /// also breaks a vial on the target (<see cref="TsugumiVialBurst"/>, the signature pass), its shards landing on <paramref name="floorY"/>
        /// (by default a body's height below the contact).
        /// </summary>
        public void TsugumiNick(Vector2 p, Vector2 dir, bool heavy, float floorY = float.NaN)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            Vector2 across = new(-d.y, d.x);
            MotifGlint(p, heavy ? 0.22f : 0.16f, TsugumiGlint.WithA(0.75f), TsugumiGlintCore, heavy ? 0.12f : 0.1f);
            Needle(p - across * 0.15f - d * 0.03f, p + across * 0.15f + d * 0.03f, 0.008f, TsugumiGlintDeep, TsugumiGlintCore, 0.12f, 2.2f);
            float ang = KMath.Ang(d);
            for (int i = 0; i < (heavy ? 5 : 3); i++)
                Spark(p, KMath.Dir(ang + Random.Range(-35f, 35f)) * Random.Range(3f, 6f), TsugumiSpark.WithA(0.45f), 0.02f, 0.18f);
            if (heavy) TsugumiVialBurst(p, d, float.IsNaN(floorY) ? p.y - 1.1f : floorY);
        }

        /// <summary>A kunai or knife was guarded: a porcelain glint on the guard and a few rose-gold sparks flicked back.</summary>
        public void TsugumiGuardFlick(Vector2 p, Vector2 dir)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            MotifGlint(p, 0.14f, TsugumiGlint.WithA(0.65f), TsugumiGlintCore, 0.09f);
            float back = KMath.Ang(-d);
            for (int i = 0; i < 3; i++)
                Spark(p, KMath.Dir(back + Random.Range(-50f, 50f)) * Random.Range(2.5f, 5f), TsugumiSpark.WithA(0.45f), 0.018f, 0.16f);
        }

        // =========================================================================================== presence & phase 2

        /// <summary>The two soul vials hanging from her hat brim, in world space: one in front of the face, one behind.</summary>
        static void TsugumiVials(Fighter f, out Vector2 front, out Vector2 back)
        {
            Vector2 head = f.rig.World(B.Head, Vector2.zero);
            front = head + new Vector2(f.facing * 0.3f, 0.04f);
            back = head + new Vector2(-f.facing * 0.3f, 0.04f);
        }

        /// <summary>
        /// Between moves: nothing in Delivery; in Return to Sender, now and then one faint pink mote rises off a memory vial on her hat, or a cracked
        /// vial catches the light.
        /// </summary>
        public void TsugumiAura(Fighter f, int level)
        {
            if (level < 1 || Random.value > 0.5f) return;
            TsugumiVials(f, out var front, out var back);
            Vector2 vial = Random.value < 0.5f ? front : back;
            if (Random.value < 0.3f) MotifGlint(vial, 0.07f, TsugumiGlint.WithA(0.6f), TsugumiGlintCore, 0.14f, 1.6f, Random.Range(0f, 45f));
            else Embers(vial, new Vector2(-f.facing * 0.15f, Random.Range(0.25f, 0.45f)), TsugumiGlint.WithA(0.65f), 0.026f, 0.5f);
        }

        /// <summary>
        /// Return to Sender begins: one hexagonal glass ring off her chest, a glint at the throwing hand, and both vials on her hat crack and leak
        /// (<see cref="TsugumiVialCrack"/>).
        /// </summary>
        public void TsugumiPhaseBurst(Fighter f)
        {
            Vector2 c = f.Pos + Vector2.up * 0.95f;
            Dyn("TsugumiPhaseRing", AddHDR(2f), Order + 20, 0.34f, false, (rib, u) =>
            {
                float r = Mathf.Lerp(0.1f, 0.9f, KMath.Apply(Ease.OutExpo, u)), w = Mathf.Lerp(0.035f, 0f, KMath.Apply(Ease.InQuad, u));
                PolyOutline(rib, c, r, 6, 30f + 20f * u, w, TsugumiGlintDeep.WithA(0.75f * (1f - u)));
            });
            MotifGlint(f.rig.World(B.HandN, f.NearBladeBaseLocal), 0.2f, TsugumiGlint.WithA(0.75f), TsugumiGlintCore, 0.24f);
            TsugumiVialCrack(f);
            TsugumiMantle(f, true);
        }
    }

    /// <summary>
    /// Tsugumi's combat look: small pink nicks and guard flicks; a heavy blow breaks a vial (the signature pass). Her moves open no trail window;
    /// her knife cues draw their own arcs.
    /// </summary>
    public sealed class TsugumiLook : CombatLook
    {
        public override bool Hit(Fighter a, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            var v = Vfx.I;
            if (v == null) return false;
            v.TsugumiNick(p, dir, w.heavy || w.knockdown || w.launch || crit, a != null && a.rig != null ? a.rig.groundY : float.NaN);
            return true;
        }

        public override bool Block(Fighter a, Vector2 p, Vector2 dir, HitWindow w)
        {
            var v = Vfx.I;
            if (v == null) return false;
            v.TsugumiGuardFlick(p, dir);
            return true;
        }
    }
}
