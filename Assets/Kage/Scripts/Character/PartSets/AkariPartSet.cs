using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari wears the Memory Blade SVG cut on her side-profile SpriteSkin joints. The painted base, cloth chains and
    /// fan sockets come from <see cref="AkariPsbRig"/>. The SVG locks and panels use the same flow fields as Raikon.
    /// <see cref="AkariPsbMotion"/> poses both sets of parts and her two Crimson Blossom war fans
    /// (<see cref="AkariFans"/>) in the PSB's fan sockets: the far fan between the far forearm's drape and the far fist, the near fan between
    /// the near drape and the near fist, so each hand closes over its own fan's sticks. The gameplay skeleton is the shared one, untouched.
    /// <para>The web game's layered SVG cut (<see cref="Resource"/>, <see cref="AkariMotion"/>) is kept as <see cref="BuildSvg"/> for its
    /// own tests and reviews; the fight no longer draws it.</para>
    /// </summary>
    public sealed class AkariPartSet : IPartSet
    {
        public const string Resource = "Art/SvgRig/Akari";
        public const string OutfitResource = "Art/SvgRig/AkariMemory";
        public string Id => Akari.Id;
        /// <summary>The HDR multiplier on her glowing eye (the PSB's Eye layer).</summary>
        public const float EyeGlow = 1.8f;
        public const string Crown = "AkariCrown";
        public const string BudCrown = "BudCrown";

        // The pin in each SVG map is the sewn end, in the sheet's pixel coordinates.
        static readonly System.Collections.Generic.Dictionary<string, Vector2> Ties = new()
        {
            ["LongLock"] = new(226, 31), ["SilkLock"] = new(493, 38),
            ["RoseTrain"] = new(191, 350), ["WaveBrocade"] = new(34, 353),
            ["PetalSilk"] = new(380, 348), ["CrimsonSash"] = new(630, 319), ["ObiTassel"] = new(133, 187),
        };

        public RigDef Build(CharacterDef character) => BuildPsb();

        /// <summary>Her PSB painting on the shared gameplay skeleton.</summary>
        public static RigDef BuildPsb()
        {
            var rig = KageModel.Skeleton("AKARI");
            var psb = AkariPsbRig.Load();
            var outfit = SvgRigData.Load(OutfitResource);
            var style = AkariArt.Style(outfit);
            style.Dress(rig);
            foreach (var layer in psb.Layers)
            {
                bool eye = layer.name == "Eye";
                rig.parts.Add(new PartDef
                {
                    name = layer.name,
                    bone = layer.bone,
                    mesh = layer.skin.Mesh(layer.name),
                    texture = psb.Texture,
                    // Leave the slot above the torso for its silhouette, below the obi tassel.
                    order = layer.name == "Torso_Full" ? layer.order - 1 : layer.order,
                    rim = false,                      // the painting carries its own rim light
                    color = AkariArt.Body,
                    role = eye ? PartRole.Eye : Role(layer.name),
                    glow = eye ? EyeGlow : 1f,
                    skinned = layer.skin.rigid < 0 || layer.category != null,
                });
            }
            AkariArt.AddProfile(rig, psb);
            SvgRig.Build(rig, outfit, style, Ties);
            // The lined brocade hangs lower than the split silk in a crosswind.
            foreach (var part in rig.parts)
                if (part.name is "WaveBrocade" or "RoseTrain")
                {
                    part.chainFeel.stiffRoot = .34f;
                    part.chainFeel.drag *= .53f;
                    part.chainFeel.breeze *= .74f;
                }
            AkariFans.Add(rig, false, psb.FarFanOrder, AkariArt.Far, AkariArt.Body, foldingMesh: true);
            AkariFans.Add(rig, true, psb.NearFanOrder, AkariArt.Far, AkariArt.Body, foldingMesh: true);
            rig.createPainting = r => new AkariPsbMotion(r, psb);
            Hangings(rig, AkariPsbMotion.DragScale);
            return rig;
        }

        /// <summary>The web game's SVG cut and its painting (<see cref="AkariMotion"/>): no longer her look, kept for its tests.</summary>
        public static RigDef BuildSvg()
        {
            var rig = KageModel.Skeleton("AKARI");
            var cut = SvgRigData.Load(Resource);
            var style = AkariArt.Style(cut);
            style.Dress(rig);
            SvgRig.Build(rig, cut, style);
            AkariFans.Add(rig, false, FarFanSlot * 4, style.far, style.body);
            AkariFans.Add(rig, true, NearFanSlot * 4, style.far, style.body);
            rig.createPainting = r => new AkariMotion(r, cut);
            // Web art velocity is 0.55 times the original half-scale Godot rig velocity.
            Hangings(rig, .275f * KageModel.RefScale / cut.fitK);
            return rig;
        }

        // Ankle targets for the poised forward guard, in the painting's own proportions.
        internal static float StanceAnkleX(Vector2 hip, Vector2 knee, Vector2 ankle, bool near, float stance, float portraitSpread)
        {
            float reach = Vector2.Distance(hip, knee) + Vector2.Distance(knee, ankle);
            // Only the full-width portrait plants the feet out under the two outstretched fans.
            float spread = portraitSpread > 0f ? portraitSpread : near ? .36f : .32f;
            return Mathf.Lerp(ankle.x, hip.x + reach * (near ? spread : -spread), stance);
        }

        internal static float PlantDrop(Vector2 hip, Vector2 goal, float legLength, float stance)
        {
            // Give the planted leg enough vertical room to reach its heel on the diagonal.
            // As the gait takes over, horizontal stride clamping resumes.
            float dx = Mathf.Min(Mathf.Abs(hip.x - goal.x), .8f * legLength) * stance;
            return hip.y - goal.y - Mathf.Sqrt(legLength * legLength - dx * dx) + .0002f + .004f * stance;
        }

        static void Hangings(RigDef rig, float drag)
        {
            foreach (var p in rig.parts)
            {
                p.angleSprings = Springs(p.name);
                if (p.angleSprings != null) p.chainFeel.drag = drag;
            }
        }

        static PartRole Role(string layer) => layer switch
        {
            "Hair_Back" => PartRole.Hair,
            "Boot_Near" or "Boot_Far" => PartRole.Boot,
            "Scarf" or "Pauldron_Capelet" => PartRole.Trim,
            _ => PartRole.Body,
        };

        /// <summary>
        /// The first paint slot of each fan's block in the SVG cut (rig.json leaves seven free slots above each forearm for its fan). The far
        /// arm and fan lie under her hair (slot 11), so a far fan tucked behind her never cuts between her head and her ponytail.
        /// </summary>
        public const int FarFanSlot = 3, NearFanSlot = 26;

        // AK_ART_FEEL, in the order of the chain records in rig.json. Last pair is the
        // share of the painted near/far thigh turn carried into the first link.
        internal static AngleSpring[] Springs(string part) => part switch
        {
            // the two hair seams are tied (couple, spread): the ponytail fans as one mass and never splits between its locks
            "hair" => new AngleSpring[] {
                new(62,20,.26f,.045f,2.4f,.50f,.00075f,.55f,1.1f,0, .30f,.26f, couple: .6f, spread: .09f),
                new(58,18,.24f,.050f,2.4f,.46f,.00080f,.60f,1.2f,1.37f, .36f,.28f, couple: .6f, spread: .09f) },
            "scarf" => new AngleSpring[] { new(50,15,.22f,.070f,2.6f,.60f,.00085f,.70f,1.3f,2.74f, .46f,.32f) },
            "coat" => new AngleSpring[] {
                new(78,28,.30f,.040f,2.2f,.52f,.00042f,.30f,.70f,4.11f, 1.10f,.36f,0,.25f, couple: .6f, spread: .09f),
                new(84,32,.32f,.035f,2f,.55f,.00036f,.26f,.60f,5.48f, 1.25f,.40f,0,.45f, couple: .6f, spread: .09f) },
            "dress" => new AngleSpring[] {
                new(150,70,.40f,.018f,1.8f,.70f,.00030f,.22f,.45f,6.85f, 1.40f,.44f,.38f, couple: .4f, spread: .14f),
                new(120,48,.36f,.022f,2f,.62f,.00028f,.22f,.45f,8.22f, 1.30f,.42f,.18f,.18f, couple: .4f, spread: .14f),
                new(100,40,.32f,.030f,2f,.58f,.00035f,.26f,.50f,9.59f, 1.15f,.38f,0,.45f, couple: .4f, spread: .14f) },
            // the fans' hangings: the ribbons stream with the fan's sweep, the tassels are heavier and swing back under the knot
            "fanN_ribbon" => new AngleSpring[] { new(55,18,.18f,.060f,2.2f,.75f,.00070f,.60f,1.3f,10.96f, .22f,.23f) },
            "fanF_ribbon" => new AngleSpring[] { new(50,16,.18f,.060f,2.2f,.68f,.00070f,.60f,1.3f,12.33f, .24f,.25f) },
            "fanN_tassel0" or "fanF_tassel0" => new AngleSpring[] { new(70,24,.24f,.030f,1.8f,.95f,.00060f,.50f,1.1f,13.70f, .40f,.20f) },
            "fanN_tassel1" or "fanF_tassel1" => new AngleSpring[] { new(72,26,.24f,.030f,1.8f,1.05f,.00060f,.50f,1.1f,15.07f, .40f,.20f) },
            _ => null
        };
    }
}
