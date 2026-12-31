using System.Collections.Generic;
using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The weapon merchant's roadside stall for the Act III prelude (SAN-316): a low display table, a light-yellow awning
    /// (#E8C766 / #FFF1C2), and a two-row timber weapon rack with room for nine weapons. Cosmetic only: no collider, no gameplay.
    /// Scenes inspect <see cref="RackPlaces"/> (nine child transforms, upper row of five then lower row of four, left to right in
    /// local stall space) or <see cref="RackWorldPosition"/> to hang or place the nine Act III weapons on the rack.
    /// </summary>
    public sealed class MerchantStall : StageProp
    {
        /// <summary>Story prop id for staging cues.</summary>
        public const string PropId = "merchant_stall", OpenState = "open", ClosedState = "closed";

        /// <summary>Draw order: behind the actors (<see cref="StoryActor.SortOrder"/>) and fighters, in front of the backdrop.</summary>
        public const int SortOrder = 700;

        /// <summary>Number of weapon cradles on the stall's rack (all nine Act III weapons).</summary>
        public const int RackCapacity = 9;

        /// <summary>Local-space midpoint height of the two-row weapon rack (metres above ground).</summary>
        public const float RackCenterY = 1.25f;

        /// <summary>Horizontal span from the stall centre to where the merchant stands beside it (metres).</summary>
        public const float MerchantStandOffset = 1.75f;

        const float UpperRowY = 1.54f, LowerRowY = 0.96f;
        const float WeaponMaxWidth = 0.45f, WeaponMaxHeight = 0.29f;
        const int WeaponSortOffset = 5;
        static readonly float[] UpperRowXs = { -0.92f, -0.46f, 0f, 0.46f, 0.92f };
        static readonly float[] LowerRowXs = { -0.69f, -0.23f, 0.23f, 0.69f };

        static readonly Color Awning = KMath.Hex("#E8C766");
        static readonly Color AwningLight = KMath.Hex("#FFF1C2");
        static readonly Color AwningShade = KMath.Hex("#A88630");
        static readonly Color AwningUnder = KMath.Hex("#4A3A14");
        static readonly Color Wood = KMath.Hex("#3B2A1E");
        static readonly Color WoodLit = KMath.Hex("#5E432C");
        static readonly Color WoodDeep = KMath.Hex("#211710");
        static readonly Color BackCloth = KMath.Hex("#BFA270");
        static readonly Color BackClothShade = KMath.Hex("#846940");
        static readonly Color RackPlaque = KMath.Hex("#D2B887");
        static readonly Color Iron = KMath.Hex("#3A3D45");
        static readonly Color Brass = KMath.Hex("#E8C766");
        static readonly Color GroundShadow = new Color(0.06f, 0.04f, 0.02f, 0.52f);

        readonly List<Transform> _rackPlaces = new(RackCapacity);
        readonly List<Vector2> _rackLocalPositions = new(RackCapacity);
        string _state = OpenState;

        public override string Id => PropId;
        public override string State => _state;

        /// <summary>+1 facing right, -1 facing left.</summary>
        public float Facing { get; private set; } = 1f;

        /// <summary>
        /// The nine places on the weapon rack (0..8: upper row 0..4, lower row 5..8, left to right), each a child <see cref="Transform"/>
        /// positioned at its cradle centre. Parent weapon visuals directly to these transforms or read their world <c>position</c>.
        /// </summary>
        public IReadOnlyList<Transform> RackPlaces => _rackPlaces;

        /// <summary>The nine rack cradle centres in stall-local coordinates (metres from the stall's ground centre).</summary>
        public IReadOnlyList<Vector2> RackLocalPositions => _rackLocalPositions;

        /// <summary>World-space position of rack place <paramref name="index"/> (0..8), accounting for stall position and <see cref="Facing"/>.</summary>
        public Vector2 RackWorldPosition(int index) => (Vector2)_rackPlaces[index].position;

        /// <summary>Where the merchant stands beside the stall (world-space ground position, behind the facing side).</summary>
        public Vector2 MerchantSpot => (Vector2)transform.TransformPoint(new Vector3(-MerchantStandOffset, 0f, 0f));

        public override void SetState(string state, bool instant)
        {
            if (string.IsNullOrEmpty(state)) return;
            _state = state;
        }

        /// <summary>Builds the merchant's stall on the ground at (<paramref name="x"/>, <paramref name="groundY"/>), facing <paramref name="facing"/>.</summary>
        public static MerchantStall Build(Transform parent, float x, float groundY = 0f, float facing = 1f)
        {
            var go = new GameObject("MerchantStall");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, groundY, 0f);
            var s = go.AddComponent<MerchantStall>();
            s.Facing = facing >= 0f ? 1f : -1f;
            go.transform.localScale = new Vector3(s.Facing, 1f, 1f);
            s.Draw();
            return s;
        }

        void Draw()
        {
            // Ground contact shadow beneath the stall.
            MeshKit.MakeRenderer("GroundShadow", transform,
                MeshKit.Disc(new Vector2(0f, 0.01f), 1.65f, GroundShadow, GroundShadow.WithA(0f), 28, 1f, 0.06f),
                MeshKit.Alpha, SortOrder - 4);

            DrawBackFrameAndRack();
            DrawLowTable();
            DrawAwning();
        }

        void DrawBackFrameAndRack()
        {
            // Warm pale backing board behind the weapon rack so dark weapon silhouettes read crisply.
            Poly("BackCloth", new[]
            {
                new Vector2(-1.30f, 0.62f), new Vector2(1.30f, 0.62f),
                new Vector2(1.30f, 2.08f), new Vector2(-1.30f, 2.08f),
            }, BackCloth, -3);
            Poly("BackClothShade", new[]
            {
                new Vector2(-1.30f, 1.84f), new Vector2(1.30f, 1.84f),
                new Vector2(1.30f, 2.08f), new Vector2(-1.30f, 2.08f),
            }, BackClothShade, -2);

            // Outer vertical timber posts rising to support the awning.
            foreach (float px in new[] { -1.34f, 1.34f })
            {
                string side = px < 0f ? "L" : "R";
                Poly("Post" + side, new[]
                {
                    new Vector2(px - 0.06f, 0f), new Vector2(px + 0.06f, 0f),
                    new Vector2(px + 0.055f, 2.42f), new Vector2(px - 0.055f, 2.42f),
                }, Wood, -1);
                Poly("PostLit" + side, new[]
                {
                    new Vector2(px - 0.055f, 0f), new Vector2(px - 0.02f, 0f),
                    new Vector2(px - 0.02f, 2.40f), new Vector2(px - 0.05f, 2.40f),
                }, WoodLit, 0);
                // Timber foot block.
                Poly("Foot" + side, new[]
                {
                    new Vector2(px - 0.11f, 0f), new Vector2(px + 0.11f, 0f),
                    new Vector2(px + 0.08f, 0.09f), new Vector2(px - 0.08f, 0.09f),
                }, WoodDeep, 0);
            }

            // Diagonal corner braces under the eaves.
            Bar("BraceL", new Vector2(-1.32f, 1.76f), new Vector2(-0.98f, 2.12f), 0.045f, WoodDeep, 0);
            Bar("BraceR", new Vector2(1.32f, 1.76f), new Vector2(0.98f, 2.12f), 0.045f, WoodDeep, 0);

            // Two-row weapon rack: side stiles, upper row of five (y = 1.54) and lower row of four (y = 0.96).
            foreach (float rx in new[] { -1.18f, 1.18f })
                Poly("RackUpright" + (rx < 0f ? "L" : "R"), new[]
                {
                    new Vector2(rx - 0.04f, 0.62f), new Vector2(rx + 0.04f, 0.62f),
                    new Vector2(rx + 0.038f, 1.86f), new Vector2(rx - 0.038f, 1.86f),
                }, WoodDeep, 1);

            _rackPlaces.Clear();
            _rackLocalPositions.Clear();
            int index = 0;
            DrawRackRow("Upper", UpperRowY, UpperRowXs, ref index, topTrim: true);
            DrawRackRow("Lower", LowerRowY, LowerRowXs, ref index, topTrim: false);
            HangWeapons();
        }

        void HangWeapons()
        {
            if (!CoreContent.Ready()) return;
            var ids = GameRules.SecondPhaseWeapons;
            int count = Mathf.Min(ids.Length, _rackPlaces.Count);
            for (int i = 0; i < count; i++)
            {
                string id = ids[i];
                var tex = CoreContent.Load<Texture2D>("UI/Img/icon_w_" + id);
                if (tex == null || tex.width <= 0 || tex.height <= 0) continue;
                float scale = Mathf.Min(WeaponMaxWidth / tex.width, WeaponMaxHeight / tex.height);
                var mr = MeshKit.MakeRenderer("Weapon_" + id, _rackPlaces[i],
                    MeshKit.Quad(tex.width * scale, tex.height * scale, Color.white, uv: true),
                    MeshKit.Textured(tex), SortOrder + WeaponSortOffset);
                mr.transform.localScale = new Vector3(Facing, 1f, 1f);
            }
        }

        void DrawRackRow(string rowName, float centerY, float[] slotXs, ref int index, bool topTrim)
        {
            float lowerRailBot = centerY - 0.20f, lowerRailTop = centerY - 0.14f;
            float upperRailBot = centerY + 0.14f, upperRailTop = centerY + 0.20f;
            float lowerRailMid = (lowerRailBot + lowerRailTop) * 0.5f;

            Poly("Rack" + rowName + "LowerRail", new[]
            {
                new Vector2(-1.20f, lowerRailBot), new Vector2(1.20f, lowerRailBot),
                new Vector2(1.20f, lowerRailTop), new Vector2(-1.20f, lowerRailTop),
            }, WoodLit, 2);
            Poly("Rack" + rowName + "UpperRail", new[]
            {
                new Vector2(-1.20f, upperRailBot), new Vector2(1.20f, upperRailBot),
                new Vector2(1.20f, upperRailTop), new Vector2(-1.20f, upperRailTop),
            }, WoodLit, 2);
            if (topTrim)
            {
                // Subtle brass trim rule along the top rail.
                Poly("RackTrim", new[]
                {
                    new Vector2(-1.16f, upperRailTop - 0.01f), new Vector2(1.16f, upperRailTop - 0.01f),
                    new Vector2(1.16f, upperRailTop + 0.015f), new Vector2(-1.16f, upperRailTop + 0.015f),
                }, Brass.WithA(0.85f), 3);
            }

            // Evenly spaced weapon places across this row, each with lower peg, upper fork, backing slat and anchor Transform.
            for (int i = 0; i < slotXs.Length; i++, index++)
            {
                float sx = slotXs[i];
                var local = new Vector2(sx, centerY);
                _rackLocalPositions.Add(local);

                var slot = Node("RackPlace_" + index);
                slot.localPosition = new Vector3(local.x, local.y, 0f);
                _rackPlaces.Add(slot);

                // Backing vertical slat behind each weapon place.
                Poly("RackSlat" + index, new[]
                {
                    new Vector2(sx - 0.13f, lowerRailTop), new Vector2(sx + 0.13f, lowerRailTop),
                    new Vector2(sx + 0.13f, upperRailBot), new Vector2(sx - 0.13f, upperRailBot),
                }, RackPlaque, 0);

                // Upper iron fork / cradle.
                Poly("UpperCradle" + index, new[]
                {
                    new Vector2(sx - 0.055f, upperRailBot - 0.01f), new Vector2(sx + 0.055f, upperRailBot - 0.01f),
                    new Vector2(sx + 0.045f, upperRailTop + 0.03f), new Vector2(sx + 0.02f, upperRailTop + 0.03f),
                    new Vector2(sx + 0.015f, upperRailBot + 0.02f), new Vector2(sx - 0.015f, upperRailBot + 0.02f),
                    new Vector2(sx - 0.02f, upperRailTop + 0.03f), new Vector2(sx - 0.045f, upperRailTop + 0.03f),
                }, Iron, 3);

                // Lower support rest peg and brass rivet.
                Poly("LowerPeg" + index, new[]
                {
                    new Vector2(sx - 0.06f, lowerRailBot + 0.005f), new Vector2(sx + 0.06f, lowerRailBot + 0.005f),
                    new Vector2(sx + 0.05f, lowerRailTop + 0.015f), new Vector2(sx - 0.05f, lowerRailTop + 0.015f),
                }, Iron, 3);
                MeshKit.MakeRenderer("Pin" + index, transform,
                    MeshKit.Disc(new Vector2(sx, lowerRailMid), 0.018f, AwningLight, Brass, 10),
                    MeshKit.Alpha, SortOrder + 4);
            }
        }

        void DrawLowTable()
        {
            // Splayed sturdy table legs.
            Poly("TableLegL", new[]
            {
                new Vector2(-1.18f, 0f), new Vector2(-1.09f, 0f),
                new Vector2(-1.05f, 0.58f), new Vector2(-1.14f, 0.58f),
            }, WoodDeep, 4);
            Poly("TableLegR", new[]
            {
                new Vector2(1.09f, 0f), new Vector2(1.18f, 0f),
                new Vector2(1.14f, 0.58f), new Vector2(1.05f, 0.58f),
            }, WoodDeep, 4);

            // Lower storage shelf between the table legs.
            Poly("TableShelf", new[]
            {
                new Vector2(-1.10f, 0.19f), new Vector2(1.10f, 0.19f),
                new Vector2(1.10f, 0.245f), new Vector2(-1.10f, 0.245f),
            }, Wood, 4);

            // Table apron and thick timber tabletop (low merchant counter, y = 0.56..0.63).
            Poly("TableApron", new[]
            {
                new Vector2(-1.16f, 0.49f), new Vector2(1.16f, 0.49f),
                new Vector2(1.16f, 0.57f), new Vector2(-1.16f, 0.57f),
            }, Wood, 5);
            Poly("TableTop", new[]
            {
                new Vector2(-1.26f, 0.56f), new Vector2(1.26f, 0.56f),
                new Vector2(1.24f, 0.635f), new Vector2(-1.24f, 0.635f),
            }, WoodLit, 6);
            Poly("TableTopEdge", new[]
            {
                new Vector2(-1.25f, 0.62f), new Vector2(1.25f, 0.62f),
                new Vector2(1.24f, 0.64f), new Vector2(-1.24f, 0.64f),
            }, AwningLight.WithA(0.35f), 7);

            // Light-yellow cloth runner draped over the middle of the low table.
            Poly("TableRunner", new[]
            {
                new Vector2(-0.46f, 0.34f), new Vector2(0.46f, 0.34f),
                new Vector2(0.49f, 0.635f), new Vector2(-0.49f, 0.635f),
            }, Awning, 7);
            Poly("TableRunnerTrim", new[]
            {
                new Vector2(-0.46f, 0.34f), new Vector2(0.46f, 0.34f),
                new Vector2(0.465f, 0.385f), new Vector2(-0.465f, 0.385f),
            }, AwningLight, 8);
            Poly("TableRunnerShade", new[]
            {
                new Vector2(-0.485f, 0.56f), new Vector2(0.485f, 0.56f),
                new Vector2(0.485f, 0.585f), new Vector2(-0.485f, 0.585f),
            }, AwningShade, 8);

            // Small wares on the left corner of the table: a folded cloth roll and a merchant's coin box.
            Poly("TableRoll", new[]
            {
                new Vector2(-1.08f, 0.635f), new Vector2(-0.74f, 0.635f),
                new Vector2(-0.74f, 0.72f), new Vector2(-1.08f, 0.72f),
            }, AwningShade, 7);
            MeshKit.MakeRenderer("TableRollEnd", transform,
                MeshKit.Disc(new Vector2(-0.74f, 0.678f), 0.042f, AwningLight, Awning, 12),
                MeshKit.Alpha, SortOrder + 8);
            Poly("CoinBox", new[]
            {
                new Vector2(0.76f, 0.635f), new Vector2(1.06f, 0.635f),
                new Vector2(1.05f, 0.75f), new Vector2(0.77f, 0.75f),
            }, WoodDeep, 7);
            Poly("CoinBoxBand", new[]
            {
                new Vector2(0.765f, 0.71f), new Vector2(1.055f, 0.71f),
                new Vector2(1.055f, 0.728f), new Vector2(0.765f, 0.728f),
            }, Brass, 8);
        }

        void DrawAwning()
        {
            // Deep shaded underside beneath the eaves.
            Poly("AwningUnder", new[]
            {
                new Vector2(-1.54f, 2.04f), new Vector2(1.54f, 2.04f),
                new Vector2(1.42f, 2.20f), new Vector2(-1.42f, 2.20f),
            }, AwningUnder, 7);

            // Main sloped light-yellow cloth canopy (#E8C766).
            Poly("AwningRoof", new[]
            {
                new Vector2(-1.58f, 2.10f), new Vector2(1.58f, 2.10f),
                new Vector2(1.40f, 2.50f), new Vector2(-1.40f, 2.50f),
            }, Awning, 8);

            // Alternating pale-yellow (#FFF1C2) roof panels for a crisp market-stall look.
            const int stripes = 7;
            for (int i = 0; i < stripes; i++)
            {
                float t0 = i / (float)stripes, t1 = (i + 1) / (float)stripes;
                float bx0 = Mathf.Lerp(-1.56f, 1.56f, t0), bx1 = Mathf.Lerp(-1.56f, 1.56f, t1);
                float tx0 = Mathf.Lerp(-1.38f, 1.38f, t0), tx1 = Mathf.Lerp(-1.38f, 1.38f, t1);
                if (i % 2 == 1)
                {
                    Poly("AwningStripe" + i, new[]
                    {
                        new Vector2(bx0, 2.10f), new Vector2(bx1, 2.10f),
                        new Vector2(tx1, 2.49f), new Vector2(tx0, 2.49f),
                    }, AwningLight, 9);
                }

                // Hanging scalloped valance tabs along the front eaves.
                float mid = (bx0 + bx1) * 0.5f;
                Poly("Valance" + i, new[]
                {
                    new Vector2(bx0, 2.10f), new Vector2(bx1, 2.10f),
                    new Vector2(bx1 - 0.03f, 1.96f), new Vector2(mid, 1.92f),
                    new Vector2(bx0 + 0.03f, 1.96f),
                }, i % 2 == 0 ? Awning : AwningLight, 10);
            }

            // Ridge pole and eaves trim bar.
            Poly("RidgePole", new[]
            {
                new Vector2(-1.46f, 2.48f), new Vector2(1.46f, 2.48f),
                new Vector2(1.46f, 2.54f), new Vector2(-1.46f, 2.54f),
            }, WoodDeep, 10);
            Poly("EavesTrim", new[]
            {
                new Vector2(-1.58f, 2.085f), new Vector2(1.58f, 2.085f),
                new Vector2(1.58f, 2.12f), new Vector2(-1.58f, 2.12f),
            }, AwningShade, 11);

            // Small hanging paper lantern on the left eaves corner with a warm light-yellow glow.
            Bar("LanternCord", new Vector2(-1.42f, 2.08f), new Vector2(-1.42f, 1.90f), 0.015f, WoodDeep, 9);
            MeshKit.MakeRenderer("LanternGlow", transform,
                MeshKit.Disc(new Vector2(-1.42f, 1.80f), 0.34f, AwningLight.WithA(0.32f), Awning.WithA(0f), 20),
                MeshKit.Additive, SortOrder + 12);
            MeshKit.MakeRenderer("LanternBody", transform,
                MeshKit.Disc(new Vector2(-1.42f, 1.80f), 0.095f, AwningLight, Awning, 14, 0.85f, 1.15f),
                MeshKit.Alpha, SortOrder + 11);
            Poly("LanternCapTop", new[]
            {
                new Vector2(-1.47f, 1.89f), new Vector2(-1.37f, 1.89f),
                new Vector2(-1.37f, 1.92f), new Vector2(-1.47f, 1.92f),
            }, WoodDeep, 12);
            Poly("LanternCapBot", new[]
            {
                new Vector2(-1.46f, 1.68f), new Vector2(-1.38f, 1.68f),
                new Vector2(-1.38f, 1.705f), new Vector2(-1.46f, 1.705f),
            }, WoodDeep, 12);
        }

        void Poly(string name, Vector2[] pts, Color c, int order) =>
            MeshKit.MakeRenderer(name, transform, MeshKit.Poly(pts, c, name), MeshKit.Alpha, SortOrder + order);

        void Bar(string name, Vector2 a, Vector2 b, float w, Color c, int order)
        {
            Vector2 n = Vector2.Perpendicular((b - a).normalized) * (w * 0.5f);
            Poly(name, new[] { a - n, b - n, b + n, a + n }, c, order);
        }

        Transform Node(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            return t;
        }
    }
}
