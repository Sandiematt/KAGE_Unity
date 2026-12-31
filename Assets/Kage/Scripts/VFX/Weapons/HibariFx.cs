namespace Kage
{
    /// <summary>Hibari, the jitte. Nothing of its own yet: a hook that is not overridden leaves the shared effect in place (<see cref="WeaponFx"/>).</summary>
    public sealed class HibariFx : WeaponFx
    {
        public override string WeaponId => "hibari";
    }
}
