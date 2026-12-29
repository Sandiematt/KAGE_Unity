using System.Collections.Generic;
using UnityEngine;
using static Kage.KMath;

namespace Kage
{
    /// <summary>
    /// What stands behind the rage art of an Epic or a Rare weapon: the arena itself, darkened from its edges inwards in the weapon's own deep colour, with
    /// a low light of its body behind the fighters so that both stand before it as shapes. The stage stays in sight through it. A world of its own
    /// (<see cref="EarthsplitterScene"/>) is the Legendary weapons' alone. It opens and goes as every <see cref="ArtScene"/> does.
    /// <para>An Epic one is darker and has a few slow motes of its weapon in the air; a Rare one is a thin dimming and nothing else.</para>
    /// </summary>
    public abstract class ArtTint : ArtScene
    {
        protected override float OpenSeconds => .32f;
        protected override float CloseSeconds => .5f;

        /// <summary>How dark the stage gets at the edges of the screen and behind the fighters, 0 to 1.</summary>
        protected abstract float Edges { get; }
        protected abstract float Middle { get; }
        /// <summary>The light of the weapon's body behind the fighters, and how high above the deck its middle is, metres.</summary>
        protected abstract float Light { get; }
        protected virtual float LightAt => 1.25f;
        /// <summary>Motes in the air, and how they drift: metres a second, up is positive.</summary>
        protected virtual int Motes => 0;
        protected virtual float Drift => .2f;

        const int Around = 48;
        const float Aspect = 1.5f;                       // the clear place in the middle is wider than it is high
        Transform _shade;
        Ribbon _dark, _light, _air;
        float _t;

        protected override void Build()
        {
            _shade = Layer("Shade", 1f, 1f);
            Color deep = Color.Lerp(Look.deep, new Color(.012f, .008f, .016f), .35f), body = Look.col;

            _dark = new Ribbon("Dark", _shade, MeshKit.Alpha, Back + 2);
            _dark.Begin();
            // rings from the middle out to past the corners of the widest view
            Ring(_dark, 0f, 1.1f, deep.WithA(Middle), deep.WithA(Middle));
            Ring(_dark, 1.1f, 3.4f, deep.WithA(Middle), deep.WithA(Edges));
            Ring(_dark, 3.4f, 12f, deep.WithA(Edges), deep.WithA(Mathf.Min(1f, Edges + .08f)));
            _dark.End();

            _light = new Ribbon("Light", _shade, MeshKit.Additive, Back + 4);
            _light.Begin();
            float light = Light * (GameFeel.reduceFlash ? .5f : 1f);
            Ring(_light, 0f, .7f, body.WithA(light), body.WithA(light * .8f));
            Ring(_light, .7f, 1.7f, body.WithA(light * .8f), body.WithA(light * .3f));
            Ring(_light, 1.7f, 3.1f, body.WithA(light * .3f), body.WithA(0f));
            _light.End();

            if (Motes > 0) _air = new Ribbon("Motes", _shade, MeshKit.Alpha, Back + 8);
            var litter = Root.gameObject.AddComponent<Litter>();
            litter.all.Add(_dark.mesh);
            litter.all.Add(_light.mesh);
            if (_air != null) litter.all.Add(_air.mesh);
            Frame(0f, 0f);
        }

        void Ring(Ribbon rib, float from, float to, Color inner, Color outer)
        {
            var at = new Vector2(0f, LightAt);
            rib.Break();
            for (int i = 0; i <= Around; i++)
            {
                Vector2 d = Dir(360f * i / Around);
                d.x *= Aspect;
                rib.Add(at + d * to, at + d * from, outer, inner);
            }
        }

        protected override void Frame(float open, float dt)
        {
            _t += dt;
            float u = Mathf.SmoothStep(0f, 1f, open);
            if (_air != null) Air(u);
            Fade(_shade, u);
        }

        void Air(float u)
        {
            _air.Begin();
            Color c = Color.Lerp(Look.col, Look.hot, .35f);
            for (int i = 0; i < Motes; i++)
            {
                float h = Hash(711 + i), h2 = Hash(1931 + i * 3), wide = View.width * .5f + .5f;
                float life = Mathf.Repeat(h2 + _t * (.12f + .1f * h), 1f), x = Mathf.Lerp(-wide, wide, h) + .12f * Mathf.Sin(_t * .9f + 6f * h2);
                float y = Mathf.Lerp(Drift >= 0f ? -.1f : 3.4f, Drift >= 0f ? 3.4f : -.1f, life), size = .012f + .016f * h2;
                Color seen = c.WithA(.55f * Mathf.Sin(Mathf.PI * life) * u);
                _air.Break();
                _air.Add(new Vector2(x, y - size * 2.2f), new Vector2(x, y - size * 2.2f), seen, seen);
                _air.Add(new Vector2(x - size, y), new Vector2(x + size, y), seen, seen);
                _air.Add(new Vector2(x, y + size * 2.2f), new Vector2(x, y + size * 2.2f), seen, seen);
            }
            _air.End();
        }

        /// <summary>Destroys the meshes with the scene.</summary>
        sealed class Litter : MonoBehaviour
        {
            public readonly List<Object> all = new();
            void OnDestroy() { foreach (var o in all) if (o != null) MeshKit.DestroySafe(o); }
        }
    }

    // ---- Epic: the edges go under, the stage is still there ----

    /// <summary>Reaper's Requiem: ink from every side, and motes that sink into it.</summary>
    public sealed class RequiemTint : ArtTint
    {
        public override string WeaponId => "yamigama";
        protected override float Edges => .84f;
        protected override float Middle => .46f;
        protected override float Light => .17f;
        protected override int Motes => 16;
        protected override float Drift => -.2f;
    }

    /// <summary>Silent Moon: the quietest of them. Nothing in the air moves but the art's own petals.</summary>
    public sealed class SilentMoonTint : ArtTint
    {
        public override string WeaponId => "shizuka";
        protected override float Edges => .82f;
        protected override float Middle => .5f;
        protected override float Light => .1f;
    }

    /// <summary>Hell Splitter: the light comes from under the deck.</summary>
    public sealed class HellSplitterTint : ArtTint
    {
        public override string WeaponId => "onikiri";
        protected override float Edges => .8f;
        protected override float Middle => .42f;
        protected override float Light => .2f;
        protected override float LightAt => .25f;
        protected override int Motes => 18;
    }

    /// <summary>Rising Water Dragon: a storm sky, and drops that fall through it.</summary>
    public sealed class WaterDragonTint : ArtTint
    {
        public override string WeaponId => "mizuchi";
        protected override float Edges => .78f;
        protected override float Middle => .4f;
        protected override float Light => .15f;
        protected override float LightAt => 1.6f;
        protected override int Motes => 18;
        protected override float Drift => -.2f;
    }

    // ---- Rare: a thin dimming ----

    /// <summary>Crimson Moon: enough dark for a red moon to stand on.</summary>
    public sealed class CrimsonMoonTint : ArtTint
    {
        public override string WeaponId => "kagetsu";
        protected override float Edges => .56f;
        protected override float Middle => .3f;
        protected override float Light => 0f;
    }

    /// <summary>Thousand Swallows: enough dark for thin bolts to be read.</summary>
    public sealed class ThousandSwallowsTint : ArtTint
    {
        public override string WeaponId => "tsubame";
        protected override float Edges => .56f;
        protected override float Middle => .32f;
        protected override float Light => 0f;
    }
}
