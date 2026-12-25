using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// The fire of the two Legendary helmets: the enamel burns on the equipment portrait, on the old rig's head bone and on the head of the sprite
    /// Kage. There it has two parts. The same atlas lies over his picture on the drawn helmet, and flat flame tongues stand behind the picture, so
    /// they lick out of the mane and the ears, lean back with his speed, and can never cover his face.
    /// </summary>
    [DefaultExecutionOrder(245)]        // after the fighter has drawn himself
    public sealed class LegendaryHelmetFire : MonoBehaviour
    {
        // The surface atlas uses the same eye-aligned portrait crop as bake_fire.py.
        const int Left = 64, Top = 16, Width = 384, Height = 336, Columns = 8, Rows = 4;
        static readonly Dictionary<string, Material> materials = new();
        readonly Vector2[] uv = new Vector2[4];
        Mesh quad;
        RawImage image;
        int lastFrame = -1;

        static Texture2D Atlas(string id) => Resources.Load<Texture2D>("Art/Fire_" + id);

        static Material AtlasMaterial(string id)
        {
            if (!materials.TryGetValue(id, out var material) || material == null)
            {
                material = new Material(MeshKit.Alpha) { name = "Helmet Fire " + id, mainTexture = Atlas(id) };
                materials[id] = material;
            }
            return material;
        }

        public static void AddPart(RigDef rig, string id)
        {
            Vector2 Point(float x, float y) => KageModel.P(837 - (x - 341) * .57f, 173 + (y - 248) * .57f);
            rig.parts.Add(new PartDef
            {
                name = "HelmetFire_" + id, helmetFire = id, role = PartRole.Detail,
                bone = B.Head, order = 85, rim = false, color = Color.white, glow = 1.12f,
                pts = new[] { Point(Left, Top + Height), Point(Left + Width, Top + Height),
                    Point(Left + Width, Top), Point(Left, Top) }
            });
        }

        public static void Bind(MeshRenderer renderer, Mesh mesh, string id)
        {
            renderer.sharedMaterial = AtlasMaterial(id);
            var fire = renderer.gameObject.AddComponent<LegendaryHelmetFire>();
            fire.quad = mesh;
            mesh.MarkDynamic();
            fire.Update();
        }

        public static void BindPortrait(RawImage portrait, string id)
        {
            var image = new GameObject("Helmet Fire", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            var rt = image.rectTransform;
            rt.SetParent(portrait.rectTransform, false);
            rt.anchorMin = new Vector2(Left / 480f, 1f - (Top + Height) / 464f);
            rt.anchorMax = new Vector2((Left + Width) / 480f, 1f - Top / 464f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            image.raycastTarget = false;
            image.texture = Atlas(id);
            image.color = portrait.color;
            var fire = image.gameObject.AddComponent<LegendaryHelmetFire>();
            fire.image = image;
            fire.Update();
        }

        void Update()
        {
            int frame = (int)(Time.unscaledTimeAsDouble * 24d % (Columns * Rows));
            if (frame == lastFrame) return;
            lastFrame = frame;
            var rect = new Rect((frame % Columns) / (float)Columns, 1f - (1 + frame / Columns) / (float)Rows,
                1f / Columns, 1f / Rows);
            if (image != null) image.uvRect = rect;
            else if (quad != null)
            {
                uv[0] = rect.min;
                uv[1] = new Vector2(rect.xMax, rect.yMin);
                uv[2] = rect.max;
                uv[3] = new Vector2(rect.xMin, rect.yMax);
                quad.uv = uv;
            }
        }

        // ---- on the sprite Kage ----

        /// <summary>One flame: its root in portrait pixels inside the helmet, where it points (degrees, 0 ahead, 90 up), length, half width, beat.</summary>
        readonly struct Tongue
        {
            public readonly float x, y, degrees, length, half, phase;
            public Tongue(float x, float y, float degrees, float length, float half, float phase) =>
                (this.x, this.y, this.degrees, this.length, this.half, this.phase) = (x, y, degrees, length, half, phase);
        }

        /// <summary>How a helmet sits on the drawn head: scale, tilt and move of its entry in Tools/hair_art/helmets_b.py, or the defaults of helmets.py. Keep them alike.</summary>
        sealed class Seat
        {
            public float scale = 2.9f, tilt;
            public Vector2 move = new(46f, -50f);
            public Tongue[] tongues;
            public float Mm => scale / Units;

            /// <summary>A portrait pixel in the head's frame, mm ahead and up: helmets.py (Fit), then head_point of Tools/kage_combat/dynamics.py.</summary>
            public Vector2 Place(float px, float py)
            {
                float a = -tilt * Mathf.Deg2Rad, x = (px - EyeX) * scale, y = (py - EyeY) * scale;
                float f = (move.x + x * Mathf.Cos(a) - y * Mathf.Sin(a)) / Units, h = -(move.y + x * Mathf.Sin(a) + y * Mathf.Cos(a)) / Units;
                float c = Mathf.Cos(HeadTilt), s = Mathf.Sin(HeadTilt);
                return new Vector2(4.2f + f * c - h * s, 3.7f + f * s + h * c);
            }
        }

        const float EyeX = 341f, EyeY = 248f, Units = 37.5f, HeadTilt = -5f * Mathf.Deg2Rad;
        const int Across = 24, Down = 21;                       // cells of the surface, fine enough to leave out the eye
        const int Links = 7, Ring = 2 * (Links + 1);            // a tongue's cross-sections, and their points
        const float Beat = 1.35f, Lets = .72f;                  // tongues a second, and the part of a beat at which its tip lets go
        const float FullSpeed = 8f;                             // m/s at which the flames lie flattest
        const float Glow = 1.12f, Enamel = .45f;                // how much of the burning enamel lies over the drawn plates
        const float StillAt = 1.12f;                            // seconds into the fire that make a good still

        static readonly Dictionary<string, Seat> seats = new()
        {
            ["cinder_fox"] = new Seat
            {
                tongues = new[]
                {
                    new Tongue(226, 74, 104, 96, 12.9f, 0f), new Tongue(330, 98, 84, 81, 10.6f, 0.37f), new Tongue(190, 176, 152, 81, 14f, 0.61f),
                    new Tongue(158, 214, 176, 91, 15.1f, 0.22f), new Tongue(164, 262, 194, 78, 13.4f, 0.83f), new Tongue(186, 298, 206, 60, 11.1f, 0.48f),
                },
            },
            ["ash_dragon"] = new Seat
            {
                tongues = new[]
                {
                    new Tongue(214, 96, 126, 101, 14f, 0f), new Tongue(184, 120, 136, 104, 15.1f, 0.42f), new Tongue(136, 136, 150, 99, 16.2f, 0.71f),
                    new Tongue(120, 172, 166, 101, 16.2f, 0.28f), new Tongue(126, 222, 180, 91, 15.1f, 0.55f), new Tongue(136, 270, 194, 83, 14f, 0.9f),
                    new Tongue(146, 312, 206, 68, 12.2f, 0.33f),
                },
            },
        };

        // From the back to the front: a dark edge, the body, the hot heart. How much of the tongue's width and length each one fills.
        static readonly (float width, float length, float edge, Color colour)[] Bands =
        {
            (1f, 1f, .26f, new Color32(0x5a, 0x0d, 0x12, 255)), (1f, .93f, 0f, new Color32(0xe2, 0x40, 0x0f, 255)),
            (.55f, .66f, 0f, new Color32(0xff, 0xb0, 0x2a, 255)), (.24f, .4f, 0f, new Color32(0xff, 0xf0, 0xb4, 255)),
        };
        static readonly Color Spark = new Color32(0xff, 0x8a, 0x1e, 255), Dying = new Color32(0xc2, 0x2a, 0x10, 255);
        static readonly int AtlasCell = Shader.PropertyToID("_MainTex_ST");

        string helmet;
        Seat seat;
        Fighter fighter;
        MeshRenderer surface, flames;
        Mesh surfaceMesh, flameMesh;
        MaterialPropertyBlock block;
        Vector2[] surfaceAt;
        Vector3[] surfaceVertices, flameVertices;
        Color[] flameColours;
        readonly Vector3[] spine = new Vector3[Links + 1];      // place in the head's frame and half width
        readonly float[] lean = new float[Links + 1];
        Vector2 at, ahead, up;                                  // the drawn head in the world: its place, and a millimetre ahead and up of it
        Vector2 wind = Vector2.up;
        float burning, life = 1f, seen = 1f, speed;

        /// <summary>
        /// Lights the fire of the head piece <paramref name="head"/> on the picture <paramref name="body"/> of <paramref name="f"/>, or puts it out when that
        /// one has none. For the sprite bridge, each time it gives him a head piece or takes it off.
        /// </summary>
        internal static void Dress(Fighter f, SpriteRenderer body, string head)
        {
            var fire = On(body);
            if (fire != null && fire.helmet == head) return;
            if (fire != null) fire.PutOut();
            if (head == null || !seats.TryGetValue(head, out var seat)) return;
            fire = body.transform.parent.gameObject.AddComponent<LegendaryHelmetFire>();
            (fire.fighter, fire.helmet, fire.seat) = (f, head, seat);
        }

        /// <summary>
        /// Puts the fire on <paramref name="f"/>'s sprite head at once, at one good moment of it, for a picture taken before the next frame. Nothing happens
        /// without a sprite in gear or with another head piece. Works in edit mode.
        /// </summary>
        internal static void Still(Fighter f)
        {
            var fire = On(f?.Sprites?.Body);
            if (fire == null) return;
            (fire.burning, fire.life, fire.seen, fire.wind, fire.speed) = (StillAt, 1f, 1f, Vector2.up, 0f);
            fire.Follow(0f);
        }

        /// <summary>One step of <paramref name="dt"/> seconds by hand, where no LateUpdate runs: a fight stepped in edit mode.</summary>
        internal static void Tick(Fighter f, float dt)
        {
            var fire = On(f?.Sprites?.Body);
            if (fire != null) fire.Follow(dt);
        }

        static LegendaryHelmetFire On(SpriteRenderer body)
        {
            var home = body != null ? body.transform.parent : null;
            if (home == null) return null;
            // one that was just put out is still there until the frame ends
            foreach (var fire in home.GetComponents<LegendaryHelmetFire>())
                if (fire.fighter != null) return fire;
            return null;
        }

        void LateUpdate()
        {
            if (fighter != null) Follow(Time.deltaTime * fighter.WorldTimeScale);
        }

        void Follow(float dt)
        {
            var sprites = fighter.Sprites;
            var rig = fighter.rig;
            if (sprites == null || rig == null || !sprites.Dressed || rig.Tint.alpha <= 0f || !Head(sprites))
            {
                Show(false);
                return;
            }
            Build(sprites);
            Show(true);

            burning += dt;
            life = Mathf.MoveTowards(life, fighter.health <= 0f ? .3f : 1f, dt * 1.4f);
            bool covered = sprites.Point(CombatLab.SpritePoint.Head, out _, out bool hidden) && hidden;
            seen = Mathf.MoveTowards(seen, covered ? 0f : 1f, dt * 14f);
            // Heat rises, and his own way through the air blows it back. A turn lets it swing round.
            Vector2 going = fighter.rb != null ? Vector2.ClampMagnitude(fighter.rb.linearVelocity, FullSpeed * 1.2f) : Vector2.zero;
            float ease = 1f - Mathf.Exp(-9f * dt);
            Vector2 air = rig.wind.At(burning, at.x) * .05f;
            wind = Vector2.Lerp(wind, Vector2.up - going * .24f + Vector2.ClampMagnitude(air, .5f), ease);
            speed = Mathf.Lerp(speed, Mathf.Clamp01(going.magnitude / FullSpeed), ease);

            Burn();
            Cover();
            var (flashed, flash, alpha) = rig.Tint;
            block.Clear();
            block.SetColor(MeshKit.PropFlashColor, flashed);
            block.SetFloat(MeshKit.PropFlash, flash);
            block.SetVector(MeshKit.PropColor, new Vector4(Glow, Glow, Glow, alpha));
            flames.SetPropertyBlock(block);
            int frame = (int)(burning * 24f) % (Columns * Rows);
            block.SetVector(AtlasCell, new Vector4(1f / Columns, 1f / Rows, frame % Columns / (float)Columns, 1f - (1 + frame / Columns) / (float)Rows));
            block.SetVector(MeshKit.PropColor, new Vector4(Glow, Glow, Glow, alpha * Enamel * seen * Mathf.InverseLerp(.1f, 1f, life)));
            surface.SetPropertyBlock(block);
            flames.sortingOrder = rig.baseOrder - 1;
            surface.sortingOrder = rig.baseOrder + 1;
            flames.gameObject.layer = surface.gameObject.layer = sprites.Body.gameObject.layer;
            flames.forceRenderingOff = surface.forceRenderingOff = sprites.Body.forceRenderingOff;        // a blink
        }

        /// <summary>The head's own frame out of three of its points: its lean, the way he faces and his size are all in it.</summary>
        bool Head(SpriteBridge sprites)
        {
            if (!sprites.Gear(GearBone.Head, Vector3.zero, out at) || !sprites.Gear(GearBone.Head, new Vector3(0f, -10f, 0f), out ahead) ||
                !sprites.Gear(GearBone.Head, new Vector3(0f, 0f, 10f), out up)) return false;
            (ahead, up) = ((ahead - at) / 10f, (up - at) / 10f);
            return ahead.sqrMagnitude > 1e-10f && up.sqrMagnitude > 1e-10f;
        }

        Vector3 Local(Transform frame, Vector2 mm)
        {
            Vector3 p = frame.InverseTransformPoint(at + ahead * mm.x + up * mm.y);
            p.z = 0f;
            return p;
        }

        void PutOut()
        {
            Clear();        // edit mode calls no OnDestroy
            fighter = null;
            helmet = null;
            MeshKit.DestroySafe(this);
        }

        void Show(bool on)
        {
            if (surface != null) surface.enabled = on;
            if (flames != null) flames.enabled = on;
        }

        void Build(SpriteBridge sprites)
        {
            if (surface != null && flames != null) return;
            block ??= new MaterialPropertyBlock();
            if (surfaceMesh == null) BuildSurface();
            if (flameMesh == null) BuildFlames();
            // beside his picture, so they go where it goes and end with it
            var parent = sprites.Body.transform.parent;
            if (surface == null) surface = MeshKit.MakeRenderer("HelmetFire_Surface", parent, surfaceMesh, AtlasMaterial(helmet), 0);
            if (flames == null) flames = MeshKit.MakeRenderer("HelmetFire_Flames", parent, flameMesh, MeshKit.Alpha, 0);
        }

        void BuildSurface()
        {
            surfaceAt = new Vector2[(Across + 1) * (Down + 1)];
            surfaceVertices = new Vector3[surfaceAt.Length];
            var (uvs, colours) = (new Vector2[surfaceAt.Length], new Color[surfaceAt.Length]);
            var triangles = new int[Across * Down * 6];
            Vector2 eye = new(4.2f, 3.7f);
            for (int i = 0, t = 0; i < surfaceAt.Length; i++)
            {
                int column = i % (Across + 1), row = i / (Across + 1);
                float u = column / (float)Across, v = row / (float)Down;
                surfaceAt[i] = seat.Place(Left + Width * u, Top + Height * (1f - v));
                // half a texel in from the neighbouring picture of the atlas
                uvs[i] = new Vector2(Mathf.Lerp(.002f, .998f, u), Mathf.Lerp(.0022f, .9978f, v));
                Vector2 off = surfaceAt[i] - eye;
                float clear = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 1.3f, new Vector2(off.x / 2.5f, off.y / 2.9f).magnitude));
                colours[i] = new Color(1f, 1f, 1f, clear);
                if (column == Across || row == Down) continue;
                (triangles[t], triangles[t + 1], triangles[t + 2]) = (i, i + Across + 1, i + 1);
                (triangles[t + 3], triangles[t + 4], triangles[t + 5]) = (i + 1, i + Across + 1, i + Across + 2);
                t += 6;
            }
            surfaceMesh = new Mesh { name = "Helmet Fire Surface" };
            surfaceMesh.MarkDynamic();
            surfaceMesh.vertices = surfaceVertices;
            surfaceMesh.uv = uvs;
            surfaceMesh.colors = colours;
            surfaceMesh.triangles = triangles;
        }

        void BuildFlames()
        {
            int tongues = seat.tongues.Length, first = Bands.Length * tongues * Ring;
            flameVertices = new Vector3[first + tongues * 4];
            flameColours = new Color[flameVertices.Length];
            var triangles = new int[(Bands.Length * tongues * Links + tongues) * 6];
            int t = 0;
            for (int b = 0; b < Bands.Length; b++)
            {
                Color colour = MeshKit.L(Bands[b].colour);
                for (int k = 0; k < tongues; k++)
                {
                    int from = (b * tongues + k) * Ring;
                    for (int i = 0; i < Ring; i++) flameColours[from + i] = colour;
                    for (int i = 0; i < Links; i++) Quad(from + 2 * i, from + 2 * i + 1, from + 2 * i + 3, from + 2 * i + 2);
                }
            }
            for (int k = 0; k < tongues; k++) Quad(first + 4 * k, first + 4 * k + 1, first + 4 * k + 2, first + 4 * k + 3);
            flameMesh = new Mesh { name = "Helmet Fire Flames" };
            flameMesh.MarkDynamic();
            flameMesh.vertices = flameVertices;
            flameMesh.colors = flameColours;
            flameMesh.triangles = triangles;

            void Quad(int a, int b, int c, int d)
            {
                (triangles[t], triangles[t + 1], triangles[t + 2]) = (a, b, c);
                (triangles[t + 3], triangles[t + 4], triangles[t + 5]) = (a, c, d);
                t += 6;
            }
        }

        void Cover()
        {
            var frame = surface.transform;
            for (int i = 0; i < surfaceAt.Length; i++) surfaceVertices[i] = Local(frame, surfaceAt[i]);
            surfaceMesh.vertices = surfaceVertices;
            surfaceMesh.RecalculateBounds();
        }

        void Burn()
        {
            var frame = flames.transform;
            // where the air goes, as the head sees it
            float blown = Mathf.Atan2(Vector2.Dot(wind, up) / up.sqrMagnitude, Vector2.Dot(wind, ahead) / ahead.sqrMagnitude);
            Vector2 drift = new(Mathf.Cos(blown), Mathf.Sin(blown)), side = new(-drift.y, drift.x);
            float gust = Mathf.Sin(burning * 2.3f) + .5f * Mathf.Sin(burning * 5.1f), still = 1f - .45f * speed;
            int tongues = seat.tongues.Length, sparks = Bands.Length * tongues * Ring;
            for (int k = 0; k < tongues; k++)
            {
                var tongue = seat.tongues[k];
                float beat = Mathf.Repeat(burning * Beat + tongue.phase, 1f), turnTime = burning * 2f * Mathf.PI;
                // It reaches up, thins, and lets its tip go: slow out, quick back.
                float grown = Mathf.SmoothStep(0f, 1f, beat < Lets ? beat / Lets : 1f - (beat - Lets) / (1f - Lets));
                float length = tongue.length * seat.Mm * life * (.62f + .38f * grown + .07f * Mathf.Sin(turnTime * 3.1f + tongue.phase * 9f)) * (1f + .35f * speed);
                Vector2 p = seat.Place(tongue.x, tongue.y);
                Vector2 far = seat.Place(tongue.x + Mathf.Cos(tongue.degrees * Mathf.Deg2Rad), tongue.y - Mathf.Sin(tongue.degrees * Mathf.Deg2Rad)) - p;
                float rest = Mathf.Atan2(far.y, far.x);
                // never further round than this, so no flame leans in front of his face when he rolls
                float turn = Mathf.Clamp(Mathf.DeltaAngle(rest * Mathf.Rad2Deg, blown * Mathf.Rad2Deg) * Mathf.Deg2Rad, -1.15f, 1.15f);
                for (int i = 0; i <= Links; i++)
                {
                    float s = i / (float)Links;
                    float angle = rest + turn * Mathf.Min(1f, s * 1.5f) * (.55f + .45f * speed) + gust * s * .25f +
                                  (.12f + .5f * s) * still * .8f * Mathf.Sin(turnTime * 1.7f - s * 5.2f + tongue.phase * 6.283f);
                    float half = tongue.half * seat.Mm * (1.2f + 1.6f * s) * Mathf.Min(1f, .15f + 3.2f * s) * Mathf.Pow(Mathf.Max(0f, 1f - s), .85f) * (1.12f - .3f * grown);
                    spine[i] = new Vector3(p.x, p.y, half * Mathf.Lerp(.6f, 1f, life));
                    lean[i] = angle;
                    p += new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (length / Links);
                }
                for (int b = 0; b < Bands.Length; b++)
                {
                    var (width, reach, edge, _) = Bands[b];
                    int from = (b * tongues + k) * Ring;
                    for (int i = 0; i <= Links; i++)
                    {
                        float share = i / (float)Links, along = share * reach * Links;
                        int j = Mathf.Min(Links - 1, (int)along);
                        Vector3 on = Vector3.Lerp(spine[j], spine[j + 1], along - j);
                        float angle = Mathf.Lerp(lean[j], lean[j + 1], along - j), half = i == Links ? 0f : (on.z * width + edge) * (1f - share * share * share);
                        Vector2 outward = new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle)) * half;
                        flameVertices[from + 2 * i] = Local(frame, (Vector2)on + outward);
                        flameVertices[from + 2 * i + 1] = Local(frame, (Vector2)on - outward);
                    }
                }
                // the tip it let go: a spark that starts fast, slows and goes out
                float age = Mathf.Repeat(beat - Lets, 1f) / .6f, size = age >= 1f ? 0f : .55f * life * Mathf.Pow(1f - age, .7f);
                Vector2 spark = (Vector2)spine[Links] + drift * ((1f - (1f - Mathf.Min(1f, age)) * (1f - Mathf.Min(1f, age))) * (2.6f + 3f * speed));
                int corner = sparks + 4 * k;
                flameVertices[corner] = Local(frame, spark + drift * (1.8f * size));
                flameVertices[corner + 1] = Local(frame, spark + side * size);
                flameVertices[corner + 2] = Local(frame, spark - drift * (1.2f * size));
                flameVertices[corner + 3] = Local(frame, spark - side * size);
                Color colour = MeshKit.L(Color.Lerp(Spark, Dying, age * 1.4f));
                for (int i = 0; i < 4; i++) flameColours[corner + i] = colour;
            }
            flameMesh.vertices = flameVertices;
            flameMesh.colors = flameColours;
            flameMesh.RecalculateBounds();
        }

        void Clear()
        {
            foreach (var layer in new[] { surface, flames })
            {
                if (layer == null) continue;
                layer.enabled = false;
                MeshKit.DestroySafe(layer.gameObject);
            }
            MeshKit.DestroySafe(surfaceMesh);
            MeshKit.DestroySafe(flameMesh);
            (surface, flames, surfaceMesh, flameMesh) = (null, null, null, null);
        }

        void OnDestroy()
        {
            Clear();
            MeshKit.DestroySafe(quad);
        }
    }
}
