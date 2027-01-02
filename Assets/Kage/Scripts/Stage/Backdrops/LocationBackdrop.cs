using System.Collections.Generic;
using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The layers every location's background is built from (SAN-138), back to front. Each has its own draw order and parallax factor, so a
    /// location only says what goes in each one. Backgrounds have no collision and never cover the fighters: only <see cref="Foreground"/>
    /// draws in front of them, and only in sparse pieces at the bottom edge.
    /// </summary>
    public enum BackdropLayer
    {
        /// <summary>The sky's gradient: fixed to the camera.</summary>
        Sky,
        /// <summary>Far weather: the sun or moon, cloud banks, distant flashes. Almost fixed to the camera.</summary>
        FarWeather,
        /// <summary>Far silhouettes: mountain ranges, a far city. Slow.</summary>
        Far,
        /// <summary>Mid silhouettes: treelines, walls, roofs. Half speed.</summary>
        Mid,
        /// <summary>Near props standing on the ground behind the fighters: houses, posts, banners. They move with the world.</summary>
        Near,
        /// <summary>The ground the fighters stand on (its top is y = 0).</summary>
        Floor,
        /// <summary>Sparse occluders in front of the fighters at the bottom of the screen, passing faster than the world.</summary>
        Foreground,
        /// <summary>Weather in the air: ash, smoke, drizzle, rain. Moves with the camera; <see cref="WeatherFx"/> animates it.</summary>
        Particles,
    }

    /// <summary>A location's painter (SAN-138): fills the layers of a <see cref="BackdropCanvas"/>. One per location, in <see cref="LocationLooks"/>.</summary>
    public interface ILocationPainter
    {
        /// <summary>The look's name, for logs and the review sheet.</summary>
        string Name { get; }
        void Paint(BackdropCanvas c);
    }

    /// <summary>
    /// One background being built (SAN-138): the camera's span over the stage, the seed for the location's shapes, and a group per
    /// <see cref="BackdropLayer"/>, registered with the camera at the layer's parallax. A layer moving at factor f against the camera needs
    /// content over <see cref="From"/>..<see cref="To"/>: the span scaled by (1 - f), plus the widest view.
    /// </summary>
    public sealed class BackdropCanvas
    {
        /// <summary>Half the widest view (metres): the group framing zooms out to an orthographic size of about 4.2.</summary>
        public const float ViewHalf = 12f;

        public readonly Transform Root;
        public readonly float SpanStart, SpanEnd;
        public readonly int Seed;
        readonly CameraRig _cam;
        readonly Dictionary<BackdropLayer, Transform> _layers = new();

        public BackdropCanvas(Transform root, CameraRig cam, float spanStart, float spanEnd, int seed)
        {
            Root = root;
            _cam = cam;
            SpanStart = spanStart;
            SpanEnd = spanEnd;
            Seed = seed;
        }

        /// <summary>Base draw order of a layer, back to front; a layer's pieces add a small sub-order.</summary>
        public static int OrderOf(BackdropLayer l) => l switch
        {
            BackdropLayer.Sky => -3000,
            BackdropLayer.FarWeather => -2960,
            BackdropLayer.Far => -2900,
            BackdropLayer.Mid => -2700,
            BackdropLayer.Floor => -1250,
            BackdropLayer.Near => -1150,
            BackdropLayer.Particles => -1100,
            BackdropLayer.Foreground => 6000,
            _ => -3000,
        };

        /// <summary>How far a layer moves with the camera (1 = fixed to it, 0 = fixed to the world, below 0 = faster than the world).</summary>
        public static float FactorOf(BackdropLayer l) => l switch
        {
            BackdropLayer.Sky => 1f,
            BackdropLayer.FarWeather => 0.94f,
            BackdropLayer.Far => 0.84f,
            BackdropLayer.Mid => 0.55f,
            BackdropLayer.Near => 0f,
            BackdropLayer.Floor => 0f,
            BackdropLayer.Foreground => -0.25f,
            BackdropLayer.Particles => 1f,
            _ => 0f,
        };

        /// <summary>How far a layer follows the camera up and down.</summary>
        public static float YFactorOf(BackdropLayer l) => l switch
        {
            BackdropLayer.Sky => 1f,
            BackdropLayer.FarWeather => 0.9f,
            BackdropLayer.Far => 0.6f,
            BackdropLayer.Mid => 0.25f,
            BackdropLayer.Particles => 1f,
            _ => 0f,
        };

        /// <summary>The group of a layer, made (and registered with the camera) the first time it is asked for.</summary>
        public Transform Layer(BackdropLayer l)
        {
            if (_layers.TryGetValue(l, out var t)) return t;
            t = new GameObject(((int)l) + "_" + l).transform;
            t.SetParent(Root, false);
            bool camFixed = l == BackdropLayer.Sky || l == BackdropLayer.Particles;
            // what stands in front was painted for the foot of the closest view, 0.36 of its 2.25 m under the floor. It went down with it when the camera went back.
            t.position = new Vector3(0f, camFixed ? 1.4f : l == BackdropLayer.Foreground ? -0.36f * 2.25f * (CameraRig.PullBack - 1f) : 0f, 0f);
            if (_cam != null) _cam.AddParallax(t, FactorOf(l), YFactorOf(l));
            _layers[l] = t;
            return t;
        }

        /// <summary>True when the location put anything in the layer.</summary>
        public bool Has(BackdropLayer l) => _layers.ContainsKey(l);

        /// <summary>Follow a distant light horizontally while keeping its reflection on the floor.</summary>
        internal void TrackReflection(Transform reflection, BackdropLayer source) =>
            _cam?.AddParallax(reflection, FactorOf(source));

        /// <summary>The left end of the content a layer needs (its own coordinates).</summary>
        public float From(BackdropLayer l) => FactorOf(l) >= 1f ? -ViewHalf * 2.5f : SpanStart * (1f - FactorOf(l)) - ViewHalf;
        /// <summary>The right end of the content a layer needs (its own coordinates).</summary>
        public float To(BackdropLayer l) => FactorOf(l) >= 1f ? ViewHalf * 2.5f : SpanEnd * (1f - FactorOf(l)) + ViewHalf;

        /// <summary>A flat polygon in a layer.</summary>
        public MeshRenderer Poly(BackdropLayer l, string name, IList<Vector2> pts, Color c, int sub = 0) =>
            MeshKit.MakeRenderer(name, Layer(l), MeshKit.Poly(pts, c, name), MeshKit.Alpha, OrderOf(l) + sub);

        /// <summary>Many flat polygons in a layer, one mesh.</summary>
        public MeshRenderer Multi(BackdropLayer l, string name, List<(Vector2[] pts, Color col)> polys, int sub = 0) =>
            polys.Count == 0 ? null : MeshKit.MakeRenderer(name, Layer(l), MeshKit.PolyMulti(polys, Vector2.zero, name), MeshKit.Alpha, OrderOf(l) + sub);

        public MeshRenderer Ink(BackdropLayer layer, string name, List<(Vector2[], Color)> faces, int sub = 0) =>
            Multi(layer, name, SceneryInk.Draw(faces, layer == BackdropLayer.Near ? 0.023f : 0.016f), sub);

        /// <summary>A vertical gradient band in a layer, <paramref name="bottom"/> colour at y0 to <paramref name="top"/> at y1.</summary>
        public MeshRenderer Band(BackdropLayer l, string name, float x0, float x1, float y0, float y1, Color bottom, Color top, int sub = 0) =>
            MeshKit.MakeRenderer(name, Layer(l), MeshKit.PolyGradient(new[] { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1) }, bottom, top),
                MeshKit.Alpha, OrderOf(l) + sub);

        /// <summary>A soft glow (additive) in a layer.</summary>
        public MeshRenderer Glow(BackdropLayer l, string name, Vector2 at, float r, Color inner, float sx = 1f, float sy = 1f, int sub = 0) =>
            MeshKit.MakeRenderer(name, Layer(l), MeshKit.Disc(at, r, inner, inner.WithA(0f), 32, sx, sy), MeshKit.Additive, OrderOf(l) + sub);

        /// <summary>The sky: a gradient of colours at heights (camera-relative metres, the camera's middle is about 1.4 above the floor).</summary>
        public void Sky(float[] heights, Color[] colours)
        {
            var mesh = new Mesh { name = "SkyGradient" };
            var v = new List<Vector3>(); var cs = new List<Color>(); var tri = new List<int>();
            for (int i = 0; i < heights.Length; i++)
            {
                v.Add(new Vector3(-40f, heights[i] - 1.4f)); v.Add(new Vector3(40f, heights[i] - 1.4f));
                cs.Add(MeshKit.L(colours[i])); cs.Add(MeshKit.L(colours[i]));
                if (i > 0) { int k = i * 2; tri.AddRange(new[] { k - 2, k, k - 1, k - 1, k, k + 1 }); }
            }
            mesh.SetVertices(v); mesh.SetColors(cs); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds();
            MeshKit.MakeRenderer("SkyMesh", Layer(BackdropLayer.Sky), mesh, MeshKit.Alpha, OrderOf(BackdropLayer.Sky));
        }

        /// <summary>A hash in 0..1 of the location's seed and <paramref name="i"/>: shapes are fixed per location, never random per run.</summary>
        public float H(int i) => KMath.Hash(Seed * 7919 + i);
    }

    /// <summary>
    /// Builds a location's background (SAN-138, ADR-0011): one builder for roads and boss arenas. The road gives its length as the span, an arena
    /// its floor; the location's painter (<see cref="LocationLooks.For"/>) fills the layers.
    /// </summary>
    public static class LocationBackdrop
    {
        /// <summary>Builds the background of <paramref name="location"/> over <paramref name="spanStart"/>..<paramref name="spanEnd"/> under <paramref name="root"/>.</summary>
        public static Transform Build(Transform root, CameraRig cam, Location? location, float spanStart, float spanEnd)
        {
            var painter = LocationLooks.For(location);
            var top = new GameObject("Backdrop_" + painter.Name.Replace(" ", "")).transform;
            top.SetParent(root, false);
            int seed = 17;
            foreach (char ch in painter.Name) seed = (seed * 31 + ch) & 0x7fff;
            painter.Paint(new BackdropCanvas(top, cam, spanStart, spanEnd, seed));
            if (location is Location.Fortress or Location.HollowPoint) top.gameObject.AddComponent<BrightSky>();
            return top;
        }
    }

    /// <summary>
    /// The background a campaign stage is fought before: its location's (<see cref="LocationBackdrop"/>), or the look the stage has of its own, as every stage of Act II has. The one place
    /// that chooses, for the road, the arena and the picture on the stage's card alike.
    /// </summary>
    public static class StageBackdrop
    {
        /// <summary>Builds it over <paramref name="start"/>..<paramref name="end"/> under <paramref name="root"/>. A road's own props stand <paramref name="shift"/> metres further back (a card shows a piece of the road's middle).</summary>
        public static Transform Build(Transform root, CameraRig cam, string stageId, Location? location, float start, float end, float shift = 0f)
        {
            var stage = GameRules.Stage(stageId);
            if (stage == null || location != Location.CityOfEchoes) return LocationBackdrop.Build(root, cam, location, start, end);
            if (stage.Enemy == Akari.Id) return AkariCourt.Build(root, cam, start, end);
            var props = StretchData.FromStage(stageId)?.Props;
            if (props == null || props.Length == 0)
                return (stage.Kind == StageKind.SubBoss ? SpringBackdrop.Build(root, cam, stageId, start, end) : null) ?? LocationBackdrop.Build(root, cam, location, start, end);

            // City of Echoes roads carry their per-stretch JS prop layout (echo houses, lantern posts, fixed signs, bridge shrine; SAN-161).
            var cityProps = new List<CityOfEchoesProp>(props.Length);
            foreach (var p in props)
            {
                float x = (float)p.X - shift;
                if (shift != 0f && (x < start || x > end)) continue;
                cityProps.Add(p.Type switch
                {
                    "lantern_post" => CityOfEchoesProp.LanternPost(x),
                    "sign" => CityOfEchoesProp.Sign(x, p.Text),
                    "shrine" => CityOfEchoesProp.BridgeShrine(x),
                    _ => CityOfEchoesProp.House(x, alt: p.Alt, unfinished: p.Unfinished),
                });
            }
            return SpringBackdrop.Build(root, cam, stageId, start, end, cityProps) ?? CityOfEchoesBackdrop.Build(root, cam, start, end, cityProps);
        }
    }

    /// <summary>The painter of each location (SAN-138). A location whose look isn't built yet paints the neutral <see cref="FallbackBackdrop"/>.</summary>
    public static class LocationLooks
    {
        static readonly ILocationPainter Fallback = new FallbackBackdrop();

        /// <summary>The painter of <paramref name="location"/>: its own, or the fallback (also for a stage with no location, like the dev road).</summary>
        public static ILocationPainter For(Location? location) => location switch
        {
            Location.Hoshimura => HoshimuraBackdrop.Instance,
            Location.OuterDistricts => OuterDistrictsBackdrop.Instance,
            Location.CheckpointRow => CheckpointRowBackdrop.Instance,
            Location.ArchiveOutskirts => ArchiveOutskirtsBackdrop.Instance,
            Location.MilitaryArchive => MilitaryArchiveBackdrop.Instance,
            Location.GateBridge => GateBridgeBackdrop.Instance,
            Location.CityOfEchoes => CityOfEchoesBackdrop.Instance,
            Location.TrainingYard => TrainingYardBackdrop.Instance,
            Location.Fortress => FortressBackdrop.Instance,
            Location.HollowPoint => HollowPointBackdrop.Instance,
            _ => Fallback,
        };

        /// <summary>True when the location has a look of its own (not the fallback).</summary>
        public static bool HasOwnLook(Location location) => For(location) != Fallback;
    }
}
