namespace Kage
{
    /// <summary>
    /// What the flow's 3D worlds are when the screen is about to change, as plain values: the stage world (the loadout's tableau, a fight, the
    /// results' fighters) and the Armory's studio. <see cref="FlowLoads.NeedsWorldWork"/> reads it.
    /// </summary>
    public struct FlowWorlds
    {
        /// <summary>A stage world is built.</summary>
        public bool Stage;
        /// <summary>It is still in its tableau (Kage and the foe standing by, the fight not begun) for the controller's stage and the save's loadout.</summary>
        public bool FitsTableau;
        /// <summary>It is the world of the controller's stage and current attempt (a fight in play, paused or over).</summary>
        public bool IsThisAttempt;
        /// <summary>The Armory's studio is built.</summary>
        public bool Armory;
        /// <summary>The controller has a stage in play (loadout, fight or results).</summary>
        public bool HasStageId;
    }

    /// <summary>
    /// Which screen changes build or tear down a 3D world. The flow makes those under a held ink stroke (<see cref="ScreenWipe.BeginHold"/>),
    /// so the few hundredths of a second they take (the splash's <see cref="GamePreload"/> did the slow part) never freeze a screen in view.
    /// Everything else changes under the plain ink wipe.
    /// Mirrors what <see cref="GameFlow"/> creates and destroys for each screen.
    /// </summary>
    public static class FlowLoads
    {
        public static bool NeedsWorldWork(FlowScreen screen, FlowWorlds w)
        {
            if (screen != FlowScreen.Armory && w.Armory) return true;     // the studio is put away
            switch (screen)
            {
                case FlowScreen.Title:
                case FlowScreen.Campaign:
                case FlowScreen.Settings:
                    return w.Stage;                                         // the stage world is put away
                case FlowScreen.Loadout:
                    return !w.FitsTableau;                                  // a new tableau for this stage and loadout
                case FlowScreen.Stage:
                    return !w.FitsTableau && !w.IsThisAttempt;              // a retry or a fresh fight; the loadout's tableau just begins
                case FlowScreen.Results:
                    return !w.Stage && w.HasStageId;                        // back from the Armory: the fighters stand up again
                case FlowScreen.Armory:
                    return w.Stage || !w.Armory;
            }
            return false;
        }
    }
}
