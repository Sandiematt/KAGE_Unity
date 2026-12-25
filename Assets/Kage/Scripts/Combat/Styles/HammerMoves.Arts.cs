using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The three moves Iwakudaki has in Kage's hands alone (docs/legendary-arts.md has the frames, the drawings and the effects). What they do on their
    /// frames is in HammerMoves.Fighter.cs.
    /// <list type="bullet">
    /// <item><b>Tremor Drag</b> (Weapon held): the smash's haul falls into the deck behind him and he ploughs three heavy steps forward with it, the ground
    /// shaking harder at each; then the head rips up out of the furrow. Letting go after the first or the second step brings the swing early and weaker.</item>
    /// <item><b>Meteor Vault</b> (Forward + Weapon out of a run or a dash): he plants the head, goes over it, and it comes round after him and down.</item>
    /// <item><b>Piledriver</b> (Weapon again as a landed Rising Anvil throws the foe up): the hammer round under it once more, up after it, and down on top of it.</item>
    /// </list>
    /// </summary>
    public sealed partial class HammerMoves
    {
        public const string TremorDragId = "iwakudaki.tremorDrag", MeteorVaultId = "iwakudaki.meteorVault", PiledriverId = "iwakudaki.piledriver";

        // The cues 46 draws (docs/legendary-arts.md, "Cues for the effects").
        public const string FurrowCue = "VFX_Iwakudaki_Furrow", TremorCue = "VFX_Iwakudaki_Tremor", DragSwingCue = "VFX_Iwakudaki_DragSwing",
            CraterCue = "VFX_Iwakudaki_Crater", ColumnCue = "VFX_Iwakudaki_Column", CrownCue = "VFX_Iwakudaki_Crown";

        // ---- the drag ----
        /// <summary>The smash's frame that asks whether the button is still down.</summary>
        public const int HoldFrame = 10;
        /// <summary>The head meets the deck behind him; the coil that every length of drag ends in; the swing's first frame and its last.</summary>
        public const int DragBite = 8, DragCoil = 68, DragSwing = 80, DragSwingEnd = 87;
        /// <summary>The end of the first haul and of the second, where he can let go, and the footfall of each.</summary>
        public static readonly int[] DragHauls = { 28, 48 }, DragSteps = { 16, 36, 56 };
        /// <summary>How far each footfall is felt, metres, and how long the last one staggers.</summary>
        public static readonly float[] DragTremors = { 1.6f, 2.2f, 2.8f };
        public const int DragStagger = 24;
        /// <summary>One haul as it is drawn: how far his hips go in each of its five exposures of four frames, metres. The lead foot is nailed from its footfall on.</summary>
        static readonly float[] DragPull = { 0.08f, 0.12f, 0.08f, 0.09f, 0.07f };

        // ---- the vault ----
        /// <summary>The head planted and his feet leaving the deck, his feet on it again, and the head in it.</summary>
        public const int VaultPlant = 9, VaultDown = 40, VaultImpact = 43;
        /// <summary>
        /// His flight as it is drawn: metres ahead of the plant and up, at each exposure from the plant (3) to the slam (13). Up to 7 it keeps the head of the
        /// hammer where it stands in the deck; then it is torn out and he comes down.
        /// </summary>
        static readonly Vector2[] VaultPath =
        {
            new(0f, 0f), new(0.06f, 0.15f), new(0.12f, 0.67f), new(0.47f, 1.34f), new(VaultPlanted, 1.32f), new(1.28f, 1.40f), new(1.59f, 1.30f),
            new(1.88f, 1.04f), new(2.15f, 0.68f), new(2.39f, 0.27f), new(VaultMetres, 0f),
        };
        /// <summary>The part of it over the planted head, the whole, and the reach of the head ahead of his feet as it comes down.</summary>
        public const float VaultPlanted = 0.95f, VaultMetres = 2.59f, VaultReach = 1.25f;
        public const float VaultPlantRadius = 1.2f, VaultRadius = 2.8f;

        // ---- the piledriver ----
        /// <summary>The Rising Anvil's frames that take the second press.</summary>
        public const int PileLinkFrom = 18, PileLinkTo = 30;
        /// <summary>The foe is on the head from here; he leaves the deck; the top, and the end of the hang; the head in the deck.</summary>
        public const int PileCatch = 20, PileOff = 23, PileTop = 41, PileDrop = 45, PileImpact = 57;
        /// <summary>The foe is let go for the last blow to take it.</summary>
        public const int PileRelease = 54;
        public const float PileHeight = 1.8f, PileReach = 0.55f, PileRadius = 2.6f;
        /// <summary>How long the vault's slam and the piledriver's stagger whoever stands near.</summary>
        public const int SlamStagger = 26;

        /// <summary>
        /// The drag that has gone <paramref name="hauls"/> hauls: one timeline and one drawing, with the blow it has earned. A shorter one is taken up at the
        /// coil (<see cref="Fighter.LetGoOfDrag"/>).
        /// </summary>
        static MoveDef Drag(int hauls)
        {
            int i = hauls - 1;
            int dmg = new[] { 36, 48, 62 }[i];
            float up = new[] { 5f, 6.5f, 8f }[i], posture = new[] { 1.9f, 2.2f, 2.6f }[i];
            // the head in the deck behind him: bent into the haul with the lead foot out, and upright again as the rear foot comes up
            static Pose Lean() => Hold(P().Hip(0.04f, -0.24f, -8f).Chest(-28f).Head(16f).FootN(0.46f, 0.13f).FootF(-0.36f, 0.15f, -26f), -0.24f, 0.80f, -152f);
            static Pose Drawn() => Hold(P().Hip(0.02f, -0.18f, -4f).Chest(-20f).Head(12f).Feet(0.32f, -0.30f), -0.22f, 0.84f, -152f);
            static Pose Through() => P().Hip(0.10f, -0.12f, -6f).Chest(-6f).Head(4f).Feet(0.40f, -0.28f);

            var m = new MoveDef(TremorDragId, "Tremor Drag", 128)
                .Key(DragBite, Hold(P().Hip(-0.10f, -0.18f, 6f).Chest(4f).Head(-2f).Feet(0.30f, -0.32f), -0.24f, 0.88f, -150f), Ease.InQuad)
                .Key(11, Drawn())
                .Key(DragSteps[0], Lean()).Key(27, Drawn(), Ease.InOutQuad)
                .Key(DragSteps[1], Lean()).Key(47, Drawn(), Ease.InOutQuad)
                .Key(DragSteps[2], Lean()).Key(67, Drawn(), Ease.InOutQuad)
                .Key(76, Hold(P().Hip(-0.06f, -0.26f, 4f).Chest(-18f).Head(12f).Feet(0.32f, -0.32f), -0.18f, 0.94f, -152f), Ease.InOutQuad)
                .Key(DragSwing, Hold(P().Hip(0.04f, -0.14f, -4f).Chest(-10f).Head(6f).Feet(0.36f, -0.30f), 0.04f, 0.91f, -22f), Ease.OutQuad)
                .Key(81, Hold(P().Hip(0.04f, -0.14f, -4f).Chest(-10f).Head(6f).Feet(0.36f, -0.30f), 0.04f, 0.91f, -22f), Ease.Linear)
                .Key(82, Hold(Through(), 0.18f, 1.00f, -6f), Ease.Linear).Key(83, Hold(Through(), 0.22f, 1.16f, 21f), Ease.Linear)
                .Key(84, Hold(Through(), 0.14f, 1.33f, 44f), Ease.Linear).Key(85, Hold(Through(), 0.14f, 1.33f, 44f), Ease.Linear)
                .Key(DragSwingEnd + 1, Hold(P().Hip(0.12f, -0.04f, 8f).Chest(16f).Head(-10f).FootN(0.38f, 0.13f).FootF(-0.22f, 0.15f, -14f), -0.24f, 1.59f, 90f), Ease.Linear)
                .Key(104, Hold(P().Hip(-0.04f, -0.16f, 4f).Chest(6f).Head(-2f).Feet(0.34f, -0.32f), -0.22f, 1.02f, -156f), Ease.InOutQuad)
                .Key(128, Guard(), Ease.InOutQuad)
                .Armour(4, DragSwingEnd)
                .Hit(DragSwing, DragSwingEnd, Blade, dmg, HitLevel.Mid, new Vector2(2.4f, up), stun: 34, hitstop: 12 + hauls, shake: 0.4f + 0.08f * hauls, launch: true, heavy: true, radius: 0.13f, postureMul: posture)
                .Vector(StrikeVector.Upward).Segment(0.3f, 1f)
                .Gust(DragSwing, new Vector2(8.5f, 9.5f), 0.2f)
                .Step(DragSwing, k => k.DragRips(hauls))
                .Fx(78, 88, FxKind.TrailBlade).Sword();
            for (int s = 0; s < 3; s++)
            {
                int step = s + 1;
                m.Step(DragSteps[s], k => k.DragTremor(step));
                for (int e = 0; e < DragPull.Length; e++) m.Travel(4 + 20 * s + 4 * e, 7 + 20 * s + 4 * e, DragPull[e]);
            }
            // he goes into the swing with a long step, and it pulls him on after it
            m.Travel(68, 71, 0.16f).Travel(72, 75, 0.46f).Travel(76, 79, 0.08f).Travel(84, 87, 0.1f).Travel(88, 103, 0.3f);
            for (int f = DragBite; f < DragCoil; f += 3) m.Step(f, k => k.Furrow());
            // three hauls, and the furrow runs on ahead of the swing
            if (hauls == 3) m.Throw(DragSwing + 2, Fissure, new Vector2(1.05f, 0.22f));
            return m;
        }

        static MoveDef Vault()
        {
            static Pose Slam() => P().Hip(0.16f, -0.28f, -10f).Chest(-38f).Head(18f).FootN(0.42f, 0.13f).FootF(-0.28f, 0.15f, -26f);
            var m = new MoveDef(MeteorVaultId, "Meteor Vault", 88)
                .Key(5, Hold(P().Hip(0.06f, -0.10f, -4f).Chest(-6f).Head(4f).Feet(0.42f, -0.32f), 0.22f, 1.62f, 78f), Ease.OutQuad)
                .Key(VaultPlant, Hold(P().Hip(0.14f, -0.24f, -12f).Chest(-34f).Head(16f).FootN(0.44f, 0.13f).FootF(-0.28f, 0.15f, -26f), 0.5f, 0.78f, -36f), Ease.InCubic)
                .Key(13, Hold(P().Hip(0.18f, -0.10f, -14f).Chest(-30f).Head(14f).LegN(40f, -60f).LegF(-10f, -30f), 0.44f, 0.86f, -52f), Ease.OutQuad)
                .Key(20, Hold(P().Hip(0.10f, 0f, -20f).Chest(-24f).Head(12f).LegN(80f, -110f).LegF(60f, -100f), 0.16f, 0.66f, -94f), Ease.InOutQuad)
                .Key(30, Hold(P().Hip(0.04f, 0f, 2f).Chest(6f).Head(-4f).LegN(70f, -100f).LegF(48f, -88f), -0.20f, 1.30f, -170f), Ease.InOutQuad)
                .Key(37, Hold(P().Hip(0.06f, 0f, 8f).Chest(22f).Head(-12f).LegN(64f, -94f).LegF(44f, -84f), -0.20f, 1.76f, 100f), Ease.OutQuad)
                .Key(VaultDown, Hold(Slam(), 0.56f, 0.94f, -14f), Ease.InCubic)
                .Key(44, Hold(Slam(), 0.57f, 0.71f, -34f), Ease.Linear)
                .Key(62, Hold(Slam(), 0.55f, 0.71f, -34f))
                .Key(88, Guard(), Ease.InOutQuad)
                .Travel(1, 8, 0.15f)
                .Armour(4, 47).NoPush(VaultPlant, VaultDown)
                .Hit(40, 47, Blade, 40, HitLevel.Overhead, new Vector2(1.8f, -4.0f), stun: 38, hitstop: 14, shake: 0.62f, knockdown: true, otg: true, heavy: true, radius: 0.14f, postureMul: 2.1f)
                .Vector(StrikeVector.HighOverhead).Segment(0.3f, 1f)
                .Gust(VaultImpact, new Vector2(4.5f, -13.0f), 0.24f)
                .Fx(1, 9, FxKind.AfterImage).Fx(34, 47, FxKind.TrailBlade)
                .Step(VaultPlant, k => { k.PlantHead(); k.TakeOff(); })
                .Step(VaultImpact, k => k.SlamHead(CraterCue, VaultRadius)).Sword();
            for (int f = VaultPlant; f <= VaultDown; f++) m.Step(f, k => k.VaultFlight());
            return m;
        }

        static MoveDef Pile()
        {
            static Pose Astride() => P().Hip(0.06f, -0.34f, -8f).Chest(-24f).Head(14f).FootN(0.40f, 0.13f).FootF(-0.30f, 0.15f, -24f);
            var m = new MoveDef(PiledriverId, "Piledriver", 108)
                .Key(5, Hold(P().Hip(-0.04f, -0.12f, 4f).Chest(8f).Head(-4f).Feet(0.32f, -0.30f), -0.20f, 1.30f, 168f), Ease.InQuad)
                .Key(11, Hold(P().Hip(-0.06f, -0.24f, 4f).Chest(-16f).Head(12f).Feet(0.32f, -0.32f), -0.18f, 0.96f, -152f), Ease.InOutQuad)
                .Key(14, Hold(P().Hip(0.04f, -0.14f, -4f).Chest(-10f).Head(6f).Feet(0.36f, -0.30f), 0.18f, 1.07f, -14f), Ease.OutQuad)
                .Key(17, Hold(P().Hip(0.10f, -0.12f, -6f).Chest(-6f).Head(4f).Feet(0.40f, -0.28f), 0.09f, 1.31f, 48f), Ease.Linear)
                .Key(20, Hold(P().Hip(0.12f, 0f, 8f).Chest(16f).Head(-10f).FootN(0.38f, 0.13f).FootF(-0.22f, 0.15f, -14f), -0.07f, 1.41f, 84f), Ease.Linear)
                .Key(28, Hold(P().Hip(0.06f, 0f, 6f).Chest(12f).Head(-8f).LegN(12f, -24f).LegF(-14f, -30f), -0.20f, 1.80f, 98f))
                .Key(PileTop, Hold(P().Hip(0.02f, 0f, -4f).Chest(-8f).Head(6f).LegN(86f, -116f).LegF(66f, -104f), 0.24f, 1.46f, -88f), Ease.InOutQuad)
                .Key(PileRelease, Hold(P().Hip(0.04f, 0f, -8f).Chest(-16f).Head(10f).LegN(70f, -100f).LegF(50f, -90f), 0.60f, 1.34f, -90f), Ease.InOutQuad)
                .Key(56, Hold(Astride(), 0.55f, 0.99f, -90f), Ease.Linear)
                .Key(84, Hold(Astride(), 0.55f, 0.99f, -90f))
                .Key(108, Guard(), Ease.InOutQuad)
                .Travel(4, 7, 0.14f).Travel(8, 14, 0.12f).Travel(17, 20, 0.09f)
                .Armour(0, 63).Invuln(PileCatch, 47).NoPush(14, 60)
                .Hit(14, 19, Blade, 10, HitLevel.Mid, new Vector2(0.4f, 7.2f), stun: 34, hitstop: 9, shake: 0.4f, launch: true, heavy: true, radius: 0.14f, postureMul: 1.2f)
                .Vector(StrikeVector.Upward).Segment(0.3f, 1f)
                .Hit(56, 63, Blade, 32, HitLevel.Overhead, new Vector2(0.6f, -9f), stun: 38, hitstop: 15, shake: 0.68f, knockdown: true, otg: true, heavy: true, radius: 0.16f, postureMul: 2.2f)
                .Vector(StrikeVector.HighOverhead).Segment(0.2f, 1f)
                .Gust(15, new Vector2(3.5f, 11.5f), 0.18f).Gust(PileImpact, new Vector2(1.5f, -14f), 0.24f)
                .Fx(12, 20, FxKind.TrailBlade).Fx(48, 60, FxKind.TrailBlade)
                .Step(16, k => k.PileRises())
                .Step(PileCatch, k => k.PileCatches())
                .Step(PileOff, k => k.TakeOff())
                .Step(PileImpact, k => k.SlamHead(CrownCue, PileRadius)).Sword();
            for (int f = PileCatch; f <= PileRelease; f++) m.Step(f, k => k.PileCarries());
            for (int f = PileOff; f < PileImpact; f++) m.Step(f, k => k.PileFlight());
            return m;
        }

        /// <summary>
        /// Metres ahead of the plant and up in a vault <paramref name="metres"/> long, at a time of the move. A shorter one comes down sooner once the head is
        /// torn out; under a metre there is no room for that, and it is shorter all the way.
        /// </summary>
        internal static Vector2 VaultAt(float t, float metres)
        {
            const float slam = 13f, plant = 3f;             // the exposures: the windup spreads them evenly up to the slam
            float at = Mathf.Clamp(t * slam / VaultDown - plant, 0f, VaultPath.Length - 1);
            int i = Mathf.Min((int)at, VaultPath.Length - 2);
            var p = Vector2.Lerp(VaultPath[i], VaultPath[i + 1], at - i);
            float over = Mathf.Min(VaultPlanted, metres * 0.9f);
            p.x = p.x <= VaultPlanted ? p.x * over / VaultPlanted : Mathf.Lerp(over, metres, Mathf.InverseLerp(VaultPlanted, VaultMetres, p.x));
            return p;
        }

        /// <summary>Metres above the deck in the piledriver: up after the hammer, a hang while he turns it, and down faster and faster.</summary>
        internal static float PileUp(float t)
        {
            if (t < PileDrop) return PileHeight * Mathf.Sin(Mathf.PI * 0.5f * Mathf.InverseLerp(PileOff, PileTop, t));
            return PileHeight * (1f - Mathf.Pow(Mathf.InverseLerp(PileDrop, PileImpact - 1, t), 1.35f));      // on the deck as the next frame begins
        }
    }
}
