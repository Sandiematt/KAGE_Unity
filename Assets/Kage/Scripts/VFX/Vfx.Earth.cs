using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Earth and legendary effects (docs/weapon-styles.md): Iwakudaki's ground (stomps, fractured basalt)
    /// and the legendary tier's prism (sparks whose hue runs round the colour wheel). On the effekseer-vfx craft rules as the rest of <see cref="Vfx"/>: the earth element is heavy and ground-up
    /// (matter first: dust, rock, cracks; the gold is the light in the cracks), the prism is only ever an accent over an
    /// element's own body, never the body itself.
    /// </summary>
    public partial class Vfx
    {
        static readonly Color Gold = new(1f, 0.71f, 0.12f, 1f), GoldHot = new(1f, 0.945f, 0.75f, 1f), RockLit = new(0.42f, 0.34f, 0.24f, 1f);

        /// <summary>A hammer meeting the floor: a gold contact star at the head, a flattened shock ring as wide as the tremor, cracks, dust and thrown rock.</summary>
        public void QuakeStomp(Vector2 at, float radius)
        {
            Star(at + Vector2.up * 0.15f, 0.7f, GoldHot, Gold, 0.1f, 6, true, Order + 60);
            Ring(new Vector2(at.x, 0.03f), 0.1f, radius, 0.09f, Gold, 0.4f, true, 0.16f, 2f);
            Ring(new Vector2(at.x, 0.03f), 0.05f, radius * 0.55f, 0.05f, GoldHot, 0.28f, true, 0.16f, 1.6f);
            GroundCracks(at.x, 6, 0.4f, radius * 0.6f, Gold, GoldHot, 0.9f);
            for (int i = 0; i < 10; i++)
                Emit(_sparks, at + new Vector2(Random.Range(-0.3f, 0.3f), 0.04f), new Vector2(Random.Range(-3f, 3f), Random.Range(2f, 6f)), Random.Range(0.04f, 0.07f), Random.Range(0.4f, 0.8f), i % 3 == 0 ? GoldHot : RockLit);
            Dust(at, 1.4f, 0f);
        }

        // Each group owns its transforms. The Tripo mesh and the material are
        // shared.
        sealed class BasaltFx : Fx
        {
            static readonly int Fault = Shader.PropertyToID("_Fault");
            readonly MaterialPropertyBlock paint = new();
            readonly MeshRenderer[] rocks;
            public System.Action<BasaltFx, float> draw;

            public BasaltFx(Transform parent, string name, int count, int order)
            {
                go = new GameObject(name);
                go.transform.SetParent(parent, false);
                var mesh = Resources.Load<Mesh>("Kage/IwakudakiBasalt");
                var mat = Resources.Load<Material>("Kage/IwakudakiGold");
                rocks = new MeshRenderer[count];
                for (int i = 0; i < count; i++)
                {
                    rocks[i] = MeshKit.MakeRenderer("Basalt", go.transform, mesh, mat, order);
                    rocks[i].enabled = false;
                }
            }

            public override void Tick(float u) => draw(this, u);

            public void Place(int i, Vector2 centre, Vector3 scale, Quaternion rotation, float heat)
            {
                var rock = rocks[i];
                rock.enabled = scale.y > .005f;
                if (!rock.enabled) return;
                // Self-occlusion lives behind the z=0 ink plane. Keep the rear rank
                // farther away so foreground fragments can pass in front of it.
                float depth = rock.sortingOrder < FightBuilder.FoeSortOrder ? 5 : 2;
                rock.transform.SetPositionAndRotation(new Vector3(centre.x, centre.y, depth), rotation);
                rock.transform.localScale = scale;
                paint.SetVector(Fault, new Vector4(heat, Mathf.Repeat(i * .618f, 1), 0, 0));
                rock.SetPropertyBlock(paint);
            }
        }

        // =====================================================================================
        //  THE PRISM (the legendary tier)
        // =====================================================================================
        /// <summary>Sparks whose hues run round the wheel (the legendary accent), bursting from p and hanging.</summary>
        public void PrismSparks(Vector2 p, int n, float speed = 1f)
        {
            float h0 = Random.value;
            for (int i = 0; i < n; i++)
            {
                Color c = Color.HSVToRGB(Mathf.Repeat(h0 + i / (float)Mathf.Max(1, n), 1f), 0.55f, 1f);
                Emit(_sparks, p, KMath.Dir(Random.Range(0f, 360f)) * Random.Range(1.5f, 5f) * speed, Random.Range(0.025f, 0.045f), Random.Range(0.3f, 0.6f), c);
            }
        }
    }
}
