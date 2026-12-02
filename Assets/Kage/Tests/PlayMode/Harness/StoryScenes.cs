namespace Kage.Tests
{
    /// <summary>
    /// A stage's story scenes hold its fighters until the player moves them on (SAN-141: every visit plays them again), so a test that
    /// waits for the fight or for the results skips them, with the same call as the skip-scene control.
    /// </summary>
    public static class StoryScenes
    {
        public static void Skip(GameFlow flow)
        {
            var story = flow != null && flow.World != null ? flow.World.Story : null;
            if (story != null && story.SceneRunning) story.Skip();
        }
    }
}
