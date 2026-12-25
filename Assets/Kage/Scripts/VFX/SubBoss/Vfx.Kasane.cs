using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kasane, the Ledger Warden (Act II sub-boss IV): <b>weight and metal</b> (docs/act2-subbosses-vfx.md, docs/act2-sprite-moves/kasane.md). He kept the ledger of every memory
    /// stored in the City of Echoes. Rose-gold rides the weight, pink the sickle, seal red stands on the stamp and nowhere else, and the red of a blow that no guard stops is the one
    /// seal he opens under Kage.
    /// <para>
    /// Everything hangs on his drawing (<see cref="KasaneAnchors"/>) and runs on his move's clock (<see cref="Fighter.MoveTime"/>): it holds in a hit-stop, keeps pace with a faster
    /// phase and is gone when the move is cut short. What a blow leaves behind stays where it fell and dies by itself. His chain is in the drawing, so no effect draws a second one
    /// along it. The one length the drawing leaves out is the one from his fist to a caught Kage (<see cref="KasaneHaul"/>).
    /// </para>
    /// <para>
    /// The files: flat pieces in <c>Vfx.KasaneShapes.cs</c>, the cut of the iron in <c>Vfx.KasaneCut.cs</c>, tells, blows and the catch in <c>Vfx.KasaneChains.cs</c>, coins, rules, pages and the
    /// floor in <c>Vfx.KasaneLedger.cs</c>, the phase change and the ultimate in <c>Vfx.KasaneAccount.cs</c>, and which cue plays what in <c>Vfx.KasaneCues.cs</c>.
    /// </para>
    /// </summary>
    public partial class Vfx
    {
        public static readonly Color KasaneWeightCore = KasanePartSet.Hot;          // the hot core, porcelain pink
        public static readonly Color KasaneWeightGlow = KMath.Hex("#C98E6E");       // rose-gold: his crown and trim (mid-value, so it stays rose-gold when added)
        public static readonly Color KasaneLedgerRed = KasanePartSet.SealRed;        // the stamp's ink, the one seal red in his fight
        public static readonly Color KasaneLedgerEdge = KasanePartSet.Accent;
        public static readonly Color KasaneSickle = KMath.Hex("#F08AB0");           // the sickle's lit pink edge (his rim light)
        public static readonly Color KasaneSickleCore = KasanePartSet.Hot;
        public static readonly Color KasaneSmoke = KMath.Hex("#6E5E78").WithA(0.55f);  // his obsidian coat, lit: ink smoke that reads on a dark stage

        /// <summary>
        /// An effect that rides his move from frame <paramref name="from"/> to frame <paramref name="to"/> of it, on its clock. It ends at once when the move does: struck, caught, over, or
        /// gone on into the reap.
        /// </summary>
        void KasaneRide(string name, Material mat, int order, Fighter f, float from, float to, System.Action<Ribbon, float> draw)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null || to <= from) return;
            Track(name, mat, order, (m.total + 6) / 30f, (rib, u) =>
            {
                if (f == null || f.rig == null || f.state != FState.Attack || f.move != m || f.MoveTime >= to) return false;
                if (f.MoveTime >= from) draw(rib, f.MoveTime);
                return true;
            });
        }

        /// <summary>
        /// What is left, 1 to 0, of something his move has put into the air. Asked once for every picture: 1 while nobody breaks him off, and 0 a tenth of a second after he is struck, thrown or
        /// guarded out of it, on real time, so that a hit-stop does not hold it there. Over, or gone on into the next move, is not broken off.
        /// </summary>
        static System.Func<float> KasaneHold(Fighter f)
        {
            if (f == null) return () => 1f;
            bool moved = false;
            float since = -1f;
            return () =>
            {
                if (since < 0f)
                {
                    if (f == null || f.rig == null) return 0f;
                    if (f.state == FState.Attack) moved = true;
                    else if (moved && f.state is FState.Hitstun or FState.Blockstun or FState.Launched or FState.Down or FState.Thrown or FState.KO) since = 0f;
                    if (since < 0f) return 1f;
                }
                since += Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Application.isPlaying ? Time.unscaledDeltaTime : 1f / 60f;
                return 1f - Mathf.Clamp01(since / 0.1f);
            };
        }

        /// <summary>
        /// Something loose: it has left him and runs on its own clock for <paramref name="life"/> seconds, but shrinks away at once when his move is broken off (<see cref="KasaneHold"/>).
        /// <paramref name="draw"/> gets its age, 0 to 1, and what is left of it, 1 to 0.
        /// </summary>
        void KasaneLoose(string name, Material mat, int order, Fighter f, float life, System.Action<Ribbon, float, float> draw)
        {
            var hold = KasaneHold(f);
            Track(name, mat, order, life, (rib, u) =>
            {
                float left = hold();
                if (left <= 0f) return false;
                draw(rib, u, left);
                return true;
            });
        }

        /// <summary>A four-point glint with an ink edge: his iron catching the light. Flat, so it reads on a bright stage too.</summary>
        static void KasaneGlintArt(Ribbon rib, Vector2 c, float size, float rot, Color body, bool hot)
        {
            if (size < 0.012f) return;
            Vector2 d = KMath.Dir(rot), n = new Vector2(-d.y, d.x);
            for (int layer = hot ? 2 : 0; layer < (hot ? 3 : 2); layer++)
            {
                float e = layer == 0 ? 0.014f : 0f, s = layer == 2 ? size * 0.62f : size;
                Color col = layer == 0 ? KasaneInk : layer == 1 ? body : KasaneWeightCore;
                float w = s * 0.13f + e;
                Kite(rib, c, d, 0f, s + e * 2f, w, col, 0f, 0.12f);
                Kite(rib, c, -d, 0f, s + e * 2f, w, col, 0f, 0.12f);
                Kite(rib, c, n, 0f, s * 0.55f + e * 2f, w, col, 0f, 0.2f);
                Kite(rib, c, -n, 0f, s * 0.55f + e * 2f, w, col, 0f, 0.2f);
            }
        }

        // =========================================================================================== contact and guard

        /// <summary>
        /// A blow of his landed: hard gold shards along it, the square hole of a mon struck open in the middle, iron sparks. A heavy one knocks a whole mon apart, hole and rim, and that
        /// breaks open behind both fighters: only the shards lie over them, so both faces can be read through the hit-stop. On real time, so it blooms through it.
        /// </summary>
        internal void KasaneContact(Vector2 p, Vector2 dir, bool heavy, float floor = -99f)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            float ang = KMath.Ang(d), s = heavy ? 0.66f : 0.5f;
            var shards = new Shard[heavy ? 7 : 5];
            shards[0] = new Shard { angle = ang, reach = 0.95f * s, half = 0.07f * s };
            shards[1] = new Shard { angle = ang + 180f, reach = 0.38f * s, half = 0.05f * s };
            for (int i = 2; i < shards.Length; i++)
                shards[i] = new Shard { angle = ang + (i % 2 == 0 ? 1f : -1f) * Random.Range(32f, 84f), reach = Random.Range(0.34f, 0.6f) * s, half = Random.Range(0.032f, 0.05f) * s };
            Burst("KasaneContact", p, shards, KasaneCoinRim, (heavy ? 9f : 7f) / 60f, true, 0.6f, Order + 58);
            Dyn("KasaneHoleStruck", MeshKit.Alpha, heavy ? KasaneFloorOrder + 6 : Order + 61, (heavy ? 12f : 8f) / 60f, true, (rib, u) => KasaneStruck(rib, p, (heavy ? 0.31f : 0.15f), ang, u, heavy, floor));
            for (int i = 0; i < (heavy ? 8 : 4); i++)
                Spark(p, KMath.Dir(ang + Random.Range(-48f, 48f)) * Random.Range(3f, 7f), i % 3 == 0 ? KasaneWeightCore : KasaneWeightGlow, 0.022f, Random.Range(0.16f, 0.3f));
        }

        /// <summary>
        /// Iron rings on something that is not Kage: the cue of the Audit Slam's shock, which plays whether or not anybody stands there. Always the small contact, under a metre, whatever
        /// <paramref name="heavy"/> asks for: the great one belongs to a blow that hits (<see cref="KasaneLook.Hit"/>).
        /// </summary>
        public void KasaneIronHit(Vector2 p, Vector2 dir, bool heavy) => KasaneContact(p + (heavy ? Vector2.up * 0.16f : Vector2.zero), dir, false);

        // Nothing of it below floor: a mon broken on an ankle flies up and to the sides.
        static void KasaneStruck(Ribbon rib, Vector2 p, float size, float ang, float u, bool heavy, float floor = -99f)
        {
            float go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.25f + u)), thin = 1f - u * u;
            float r = size * (0.45f + 0.75f * go), w = size * 0.2f * thin;
            for (int i = 0; i < 4; i++)
            {
                // four bars of a square that slide apart
                Vector2 d = KMath.Dir(ang + 45f + i * 90f), n = new Vector2(-d.y, d.x);
                Vector2 a = p + d * r - n * (r * 0.8f), b = p + d * r + n * (r * 0.8f);
                if (w < 0.004f) return;
                if (Mathf.Min(a.y, b.y) < floor) continue;
                KasaneBar(rib, a - n * 0.012f, b + n * 0.012f, w * 0.5f + 0.012f, KasaneInk);
                KasaneBar(rib, a, b, w * 0.5f, KasaneCoinRim);
            }
            if (!heavy) return;
            for (int i = 0; i < 3; i++)
            {
                float r2 = size * (1.1f + 1.5f * go), mid = ang + 30f + i * 120f + 40f * go;
                if (p.y + KMath.Dir(mid).y * r2 > floor + 0.1f) KasaneRimPiece(rib, p, r2, mid, 62f * (1f - 0.45f * u), size * 0.42f * thin);
            }
        }

        /// <summary>A piece of a mon's rim: an arc of <paramref name="span"/> degrees round <paramref name="mid"/>, <paramref name="w"/> metres broad, milled on its outer side.</summary>
        static void KasaneRimPiece(Ribbon rib, Vector2 c, float r, float mid, float span, float w, float squash = 1f, float narrow = 1f)
        {
            if (w < 0.006f || span < 2f) return;
            const int seg = 12;
            for (int layer = 0; layer < 3; layer++)
            {
                float e = layer == 0 ? 0.014f : 0f;
                Color col = layer == 0 ? KasaneInk : layer == 1 ? KasaneWeightGlow : KasaneCoinRim;
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float t = i / (float)seg, taper = Mathf.Min(1f, 6f * Mathf.Min(t, 1f - t) + 0.25f);
                    Vector2 d = KMath.Dir(mid + (t - 0.5f) * span);
                    float outer = r + w * 0.5f * taper * (i % 2 == 0 ? 1f : 0.72f) + e, inner = layer == 2 ? r + w * 0.12f * taper : r - w * 0.5f * taper - e;
                    rib.Add(c + new Vector2(d.x * outer * narrow, d.y * outer * squash), c + new Vector2(d.x * inner * narrow, d.y * inner * squash), col, col);
                }
                rib.Break();
            }
        }

        /// <summary>A blow of his was guarded: two shards run out along the guard, a small square rings off it, and iron sparks come back.</summary>
        public void KasaneGuardSparks(Vector2 p, Vector2 dir)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
            float along = KMath.Ang(new Vector2(-d.y, d.x)), back = KMath.Ang(-d);
            Burst("KasaneGuard", p, new[]
            {
                new Shard { angle = along + Random.Range(4f, 14f), reach = 0.46f, half = 0.042f }, new Shard { angle = along + 180f - Random.Range(4f, 14f), reach = 0.4f, half = 0.04f },
                new Shard { angle = back + Random.Range(-20f, 20f), reach = 0.24f, half = 0.032f },
            }, KasaneCoinRim, 7f / 60f, true, 0.7f);
            Dyn("KasaneHoleStruck", MeshKit.Alpha, Order + 61, 7f / 60f, true, (rib, u) => KasaneStruck(rib, p, 0.13f, back, u, false));
            for (int i = 0; i < 6; i++)
                Spark(p, KMath.Dir(back + Random.Range(-60f, 60f)) * Random.Range(2.5f, 5.5f), i % 3 == 0 ? KasaneWeightCore : KasaneWeightGlow, 0.02f, Random.Range(0.14f, 0.22f));
        }

        // =========================================================================================== presence

        /// <summary>Between moves: nothing in The Ledger. In Balanced Accounts, now and then, one spark falls off the turning weight.</summary>
        public void KasaneAura(Fighter f, int level)
        {
            if (level < 1 || f == null || f.rig == null || f.IsAttacking || Random.value > 0.45f) return;
            if (!KasaneAnchors.Weight(f, out _, out var weight)) weight = KasaneAnchors.ChainFist(f);
            Embers(weight, new Vector2(Random.Range(-0.12f, 0.12f), Random.Range(-0.35f, -0.1f)), KasaneWeightGlow.WithA(0.8f), 0.032f, 0.5f);
        }
    }

    /// <summary>
    /// Kasane's combat look: gold shards and a struck mon where he lands, the cut of his iron along his drawing (<see cref="KasaneBladeTrail"/>), and each blow's own strike whether it
    /// lands or not. The weight's blows and his heavy or critical ones also spill coins.
    /// </summary>
    public sealed class KasaneLook : CombatLook
    {
        public override bool SpriteTrail => true;

        public override WeaponTrail Trail(Fighter f, TrailSlot slot, Transform parent, int order) => slot == TrailSlot.Blade ? new KasaneBladeTrail(parent, order, f) : null;

        public override void Strike(Fighter a, HitWindow w) => Vfx.I?.KasaneStrike(a, w);

        /// <summary>The glint ahead of a blow, on whatever that blow lands with.</summary>
        public override bool Glint(Fighter f)
        {
            Vfx.I?.KasaneTell(f);
            return true;
        }

        public override bool Quake(Fighter f, Vector2 ground)
        {
            // whoever he throws has been hit already, and no Hit tells of it
            if (f != null && f.move != null && f.move.isThrow) Vfx.I?.KasaneCrater(ground, f.facing, 0.8f);
            else Vfx.I?.KasaneGround(f, ground, 0.8f);
            return true;
        }

        public override bool Hit(Fighter a, Vector2 p, Vector2 dir, HitWindow w, bool crit)
        {
            var v = Vfx.I;
            if (v == null) return false;
            bool heavy = w.heavy || w.knockdown || crit;
            Landed(v, a, w, p);
            Vector2 on = Onto(a, p);
            v.KasaneContact(on, dir, heavy, a != null && a.rig != null ? a.rig.groundY : -99f);
            // the seal of the ultimate has enough to show without them, and out of the Audit Slam's crater come coins of its own
            int coins = w.knockdown && a != null && a.move != null && a.move.id is KasaneAbilities.Closed or KasaneAbilities.Slam ? 0 : CoinsFor(a, heavy);
            if (coins > 0) v.KasaneCoinSpill(on, dir, coins, a != null && a.rig != null ? a.rig.groundY : p.y - 1.1f, a);
            if (a != null && a.move != null && a.move.id == KasaneAbilities.Execution && w.knockdown) { v.KasanePaid(a.opponent, on); v.KasaneSplitMon(a); }
            if (a != null && a.move != null && a.move.id == KasaneAbilities.Closed && !w.knockdown) v.KasaneStruckOut(p, a.facing);      // the casts; the seal has a picture of its own
            return true;
        }

        // The game's own point of contact can lie on his wrist or half a metre in front of Kage as the two are drawn. What is shown there goes to the one who was struck.
        // A blow throws his chest and head back from his feet, so the higher it lands, the further away from Kasane: else the light stands on Kasane's own chin.
        static Vector2 Onto(Fighter a, Vector2 p)
        {
            var struck = a != null ? a.opponent : null;
            if (struck == null || struck.rig == null) return p;
            float high = Mathf.Clamp01((p.y - struck.rig.groundY - 0.55f) / 0.65f), near = Mathf.Lerp(0.34f, 0.08f, high);
            float x = (struck.Sprites != null ? struck.SeenHips.x : struck.Pos.x) + a.facing * 0.4f * high;
            return new Vector2(Mathf.Clamp(p.x, x - near, x + near), p.y);
        }

        /// <summary>How many coins a landed blow spills: six for the full Ledger Chain's weight, four for the flick's, nine for the last entry of the ultimate, three for a heavy or critical blow.</summary>
        public static int CoinsFor(Fighter a, bool heavy)
        {
            string id = a != null && a.move != null ? a.move.id : null;
            if (id == KasaneAbilities.Chain || id == KasaneAbilities.Closed) return 6;
            if (id == KasaneAbilities.Flick) return 4;
            if (id == KasaneAbilities.Execution) return heavy ? 9 : 0;
            return heavy ? 3 : 0;
        }

        public override bool Block(Fighter a, Vector2 p, Vector2 dir, HitWindow w)
        {
            var v = Vfx.I;
            if (v == null) return false;
            v.KasaneGuardSparks(p, dir);
            return true;
        }

        // A blow that knocks down breaks the deck only when it hits: not when it misses, not when it is guarded. The ultimate's seal shows its great picture from here, because its cue comes before its hit.
        static void Landed(Vfx v, Fighter a, HitWindow w, Vector2 p)
        {
            if (a == null || a.rig == null || !w.knockdown) return;
            v.KasaneLanded(a);
            if (a.move != null && a.move.id == KasaneAbilities.Closed) v.KasaneSealed(a, p);
        }
    }
}
