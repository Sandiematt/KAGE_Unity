namespace Kage
{
    /// <summary>One still purple sky and floor for every road and duel in Hollow Point.</summary>
    public sealed class HollowPointBackdrop : ILocationPainter
    {
        public static readonly HollowPointBackdrop Instance = new();
        public string Name => "Hollow Point";

        public void Paint(BackdropCanvas c)
        {
            var look = ActLook.HollowPoint;
            c.Sky(new[] { -9f, .25f, 2.4f, 5f, 14f },
                new[] { look.SkyLow, look.SkyLow, look.SkyMid, look.SkyTop, look.SkyTop });
            c.Band(BackdropLayer.Floor, "Ground", c.SpanStart - 25f, c.SpanEnd + 25f, -9f, 0f,
                look.Ground, KMath.Hex("#695282"));
        }
    }
}
