namespace Kage
{
    /// <summary>
    /// What a foe does about a Kage on another level of a climbing arena (SAN-340, docs/foes-on-ledges.md). It is one line of his character data
    /// (<see cref="CharacterDef.ledgeWay"/>), and the shared AI does the rest (AIInputSource.Ledges.cs). On a stage without ledges nobody reads it.
    /// <para>When Kage is below him, every one of them goes down to him.</para>
    /// </summary>
    public enum LedgeWay
    {
        /// <summary>The heavy ones, and whoever has no line: he stays below, and strikes up at the ledge with whatever blow of his reaches so high. Else he waits out of reach.</summary>
        Knocks,
        /// <summary>Goes after him by whatever leads there, a jump or a climb.</summary>
        Climbs,
        /// <summary>Jumps up and across, and never takes hold of a climb. Where only a climb leads up he does as <see cref="Knocks"/>.</summary>
        Leaps,
        /// <summary>Stays below, further off, and throws. What he throws comes with SAN-339 (<c>AIInputSource.ThrowsUp</c>); until then he does as <see cref="Knocks"/> from there.</summary>
        Throws,
        /// <summary>Stays below and breaks the ledge. That comes with SAN-339 too (<c>AIInputSource.BreaksDeck</c>); until then he does as <see cref="Knocks"/>.</summary>
        Breaks,
        /// <summary>
        /// Lives up there (SAN-350, the Eaves Stalker; AIInputSource.Hunts.cs): goes after Kage as <see cref="Climbs"/> does, and goes up over him as well when he stands
        /// below, to throw at him and to fall on him. Never out of his reach for three seconds.
        /// </summary>
        Hunts,
    }
}
