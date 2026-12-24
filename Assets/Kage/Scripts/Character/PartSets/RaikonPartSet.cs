namespace Kage
{
    /// <summary>Raikon's gameplay skeleton. His sprite set draws both the fighter and his tachi (ADR-0015).</summary>
    public sealed class RaikonPartSet : IPartSet
    {
        /// <summary>Guard to tip in Sword-bone units. Keep SAN-107's original measurement for every hit and clash.</summary>
        public const float PaintedBladeLength = 0.87721705f;

        public string Id => Raikon.Id;

        public RigDef Build(CharacterDef c)
        {
            var d = KageModel.Skeleton("RAIKON");
            d.scarf = false;
            return d;
        }
    }
}
