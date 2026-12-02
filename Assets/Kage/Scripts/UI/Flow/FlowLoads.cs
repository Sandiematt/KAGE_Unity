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
    /// Which screen changes build or tear down a 3D world. Those take long enough to freeze a frame (fighters, arena, HUD, the Armory's
    /// fighters), so the flow shows them under a held ink cover with a loading mark (<see cref="ScreenWipe.BeginHold"/>) instead of
    /// stopping on the old screen with the button still pressed. Everything else changes under the plain ink wipe.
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

    /// <summary>What the loading card says about where a load is going: a small line over a large one, and a line under it.</summary>
    public struct LoadCard
    {
        public string Kicker, Title, Sub;
    }

    public static class FlowLoadCards
    {
        /// <summary>
        /// The card for a load to <paramref name="screen"/> with <paramref name="stageId"/> in play: a fight names the act and the
        /// place over the foe and the foe's title (ACT I · THE GATE BRIDGE / RAIKON / the Lightning Ascendant); a road names the act
        /// and the place over the stage and the chapter's title; the Armory and the menus name themselves.
        /// </summary>
        public static LoadCard For(FlowScreen screen, string stageId)
        {
            switch (screen)
            {
                case FlowScreen.Armory: return new LoadCard { Kicker = "Kage  影", Title = "The Armory", Sub = "Steel, lacquer and cloth" };
                case FlowScreen.Title: return new LoadCard { Kicker = "", Title = "Kage", Sub = "" };
                case FlowScreen.Campaign: return new LoadCard { Kicker = "The road so far", Title = "Campaign", Sub = "" };
                case FlowScreen.Settings: return new LoadCard { Kicker = "", Title = "Settings", Sub = "" };
            }
            var st = Kage.Rules.GameRules.Stage(stageId);
            if (st == null) return new LoadCard { Kicker = "", Title = "", Sub = "" };
            var ch = Kage.Rules.GameRules.Chapter(st.Chapter);
            string place = Kage.Rules.Screenplay.NameOf(st.Location);
            string kicker = ch != null && !string.IsNullOrEmpty(ch.Name) ? ch.Name + "  ·  " + place : place;
            if (st.Kind == Kage.Rules.StageKind.Stretch)
                return new LoadCard { Kicker = kicker, Title = st.Name, Sub = ch != null ? ch.Title ?? "" : "" };
            return new LoadCard { Kicker = kicker, Title = string.IsNullOrEmpty(st.Foe) ? st.Name : st.Foe, Sub = st.FoeTitle ?? "" };
        }

        /// <summary>
        /// What the loading card says is being built while step <paramref name="step"/> of a stage world's stepped build runs
        /// (<see cref="StageWorld.CreateStepped"/>: 0 the camera and effects, 1 the arena, 2 the HUD, 3 Kage, 4 the foe, 5 the fight).
        /// </summary>
        public static string Step(int step, string stageId)
        {
            var st = Kage.Rules.GameRules.Stage(stageId);
            bool road = st == null || st.Kind == Kage.Rules.StageKind.Stretch;
            switch (step)
            {
                case 0: return "Grinding the ink";
                case 1: return st != null ? "Raising " + Lower(Kage.Rules.Screenplay.NameOf(st.Location)) : "Raising the arena";
                case 2: return "Setting the field";
                case 3: return "Kage steps in";
                case 4: return road ? "The road ahead" : (string.IsNullOrEmpty(st.Foe) ? "The foe" : st.Foe) + " approaches";
                default: return "Drawing steel";
            }
        }

        /// <summary>The step after a world is built: the new screen is drawn under the stroke.</summary>
        public const string Ready = "Ready";

        /// <summary>A place name inside a sentence: "The Gate Bridge" reads "the Gate Bridge".</summary>
        static string Lower(string place) => place.StartsWith("The ", System.StringComparison.Ordinal) ? "the " + place.Substring(4) : place;
    }
}
