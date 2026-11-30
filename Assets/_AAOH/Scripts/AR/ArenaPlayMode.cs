namespace AAOH.AR
{
    /// <summary>
    /// Execution mode governing whether the battle arena uses AR Foundation tracking
    /// or Non-AR Tabletop fallback in the Unity Editor / unsupported mobile devices.
    /// </summary>
    public enum ArenaPlayMode
    {
        Auto = 0,
        ARFoundation = 1,
        NonARTabletop = 2
    }

    /// <summary>
    /// Lifecycle stages of AR/Tabletop arena placement prior to and during combat.
    /// </summary>
    public enum ArenaPlacementState
    {
        SearchingPlane = 0,
        ReadyToPlace = 1,
        PlacedAdjustable = 2,
        Locked = 3
    }
}
