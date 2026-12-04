using UnityEngine;

namespace Kage
{
    /// <summary>The web game's layered cut of the owner's painting. Ten four-link seams share five meshes.</summary>
    public sealed class AkariPartSet : IPartSet
    {
        public const string Resource = "Art/SvgRig/Akari";
        public string Id => Akari.Id;

        public RigDef Build(CharacterDef character)
        {
            var rig = KageModel.Skeleton("AKARI");
            var cut = SvgRigData.Load(Resource);
            var style = AkariArt.Style(cut);
            style.Dress(rig);
            SvgRig.Build(rig, cut, style);
            rig.createPainting = r => new AkariMotion(r, SvgRig.Map(rig, cut, new[] { "trunk" }, Id));
            foreach (var p in rig.parts)
            {
                p.angleSprings = Springs(p.name);
                // Web art velocity is 0.55 times the original half-scale Godot rig velocity.
                if (p.angleSprings != null) p.chainFeel.drag = .275f * KageModel.RefScale / cut.fitK;
            }
            return rig;
        }

        // AK_ART_FEEL, in the order of the chain records in rig.json. Last pair is the
        // share of the painted near/far thigh turn carried into the first link.
        static AngleSpring[] Springs(string part) => part switch
        {
            "hair" => new AngleSpring[] {
                new(62,20,.26f,.045f,2.4f,.50f,.00075f,.55f,1.1f,0),
                new(58,18,.24f,.050f,2.4f,.46f,.00080f,.60f,1.2f,1.37f) },
            "scarf" => new AngleSpring[] { new(50,15,.22f,.070f,2.6f,.60f,.00085f,.70f,1.3f,2.74f) },
            "coat" => new AngleSpring[] {
                new(78,28,.30f,.040f,2.2f,.52f,.00042f,.30f,.70f,4.11f,0,.25f),
                new(84,32,.32f,.035f,2f,.55f,.00036f,.26f,.60f,5.48f,0,.45f) },
            "dress" => new AngleSpring[] {
                new(150,70,.40f,.018f,1.8f,.70f,.00030f,.22f,.45f,6.85f,.70f),
                new(120,48,.36f,.022f,2f,.62f,.00028f,.22f,.45f,8.22f,.30f,.30f),
                new(100,40,.32f,.030f,2f,.58f,.00035f,.26f,.50f,9.59f,0,.65f) },
            "ribbon" => new AngleSpring[] {
                new(55,18,.18f,.060f,2.2f,.75f,.00070f,.60f,1.3f,10.96f),
                new(50,16,.18f,.060f,2.2f,.68f,.00070f,.60f,1.3f,12.33f) },
            _ => null
        };
    }
}
