using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>Places on Utsushi's drawing as it is on this frame of its move. The hidden rig supplies them only while it has no sprite set.</summary>
    internal static class UtsushiSeen
    {
        // A move's cues run before LateUpdate, so the picture on show may still be the last frame's: draw this one, without moving its clock on.
        internal static SpriteBridge Now(Fighter f)
        {
            var s = f != null ? f.Sprites : null;
            if (s != null && f.IsAttacking && f.rig != null && !f.rig.PaintingHeld)
            {
                var (clip, exposure) = s.Shows(f.move);
                if (clip != s.Clip || exposure != s.Exposure) s.Draw(0f);
            }
            return s;
        }

        internal static bool HasLeft(SpriteExposure image) => image.Off_Hilt is { Length: 2 } && image.Off_Tip is { Length: 2 };

        /// <summary>A point of the drawing, or <paramref name="bone"/> of the rig, <paramref name="local"/> from it, moved to where the picture stands.</summary>
        static Vector2 Point(Fighter f, SpritePoint point, B bone, Vector2 local)
        {
            var s = Now(f);
            if (s != null && s.Point(point, out var at, out _)) return at;
            Vector2 w = f.rig.World(bone, local);
            return s != null ? w + new Vector2(s.X - f.Pos.x, 0f) : w;
        }

        /// <summary>World x of the body as it is seen.</summary>
        internal static float X(Fighter f) => Now(f) is { } s ? s.X : f.Pos.x;
        /// <summary>The floor under it.</summary>
        internal static Vector2 Floor(Fighter f) => new(X(f), f.rig.groundY);
        internal static Vector2 Eyes(Fighter f) => Point(f, SpritePoint.Eyes, B.Head, new Vector2(0.05f, 0.05f));
        /// <summary>The middle of its head, which has a face on both sides.</summary>
        internal static Vector2 Head(Fighter f) => Eyes(f) + new Vector2(-f.facing * 0.1f, 0.02f);
        internal static Vector2 Chest(Fighter f) => Point(f, SpritePoint.Chest, B.Chest, Vector2.zero);
        internal static Vector2 Hips(Fighter f) => Point(f, SpritePoint.Hips, B.Hips, Vector2.zero);
        /// <summary>A hand: its left one, or the right one that holds the game's main blade.</summary>
        internal static Vector2 Hand(Fighter f, bool left) => left
            ? Point(f, SpritePoint.HandL, B.HandN, f.rig.def.fistLocal) : Point(f, SpritePoint.HandR, B.HandF, f.rig.def.BindLocal(B.Sword));
        /// <summary>A foot: the left one is the game's near one, as with its hands. It kicks with that one.</summary>
        internal static Vector2 Foot(Fighter f, bool left) => left
            ? Point(f, SpritePoint.FootL, B.FootN, Vector2.zero) : Point(f, SpritePoint.FootR, B.FootF, Vector2.zero);

        /// <summary>A place on a drawn crescent, 0 at the grip to 1 at the point. <paramref name="left"/>: the one the game calls its near blade.</summary>
        internal static Vector2 Blade(Fighter f, bool left, float along)
        {
            if (Now(f) is { } s) return left && s.OffWeapon(along, out var off) ? off : s.Weapon(along);
            return left ? f.rig.World(B.HandN, Vector2.LerpUnclamped(f.NearBladeBaseLocal, f.NearBladeTipLocal, along))
                : f.rig.World(B.Sword, Vector2.LerpUnclamped(f.BladeBaseLocal, f.BladeTipLocal - f.BladeDirLocal * f.BladeExtension, along));
        }

        /// <summary>The point of a crescent on another frame of the move it plays, from where the picture stands now. Null on the rig, which has only this frame.</summary>
        internal static Vector2? PointOn(Fighter f, bool left, float frame)
        {
            if (Now(f) is not { } s || !f.IsAttacking) return null;
            var clip = s.Clip;
            var image = clip.images[clip.At(clip.Exposure(f.move, Mathf.Max(0f, frame)))];
            return SpriteFighterView.Anchor(clip, left && HasLeft(image) ? image.Off_Tip : image.Blade_Tip, s.Stands, s.Facing, s.Scale);
        }

        /// <summary>The same for its grip.</summary>
        internal static Vector2? GripOn(Fighter f, bool left, float frame)
        {
            if (Now(f) is not { } s || !f.IsAttacking) return null;
            var clip = s.Clip;
            var image = clip.images[clip.At(clip.Exposure(f.move, Mathf.Max(0f, frame)))];
            return SpriteFighterView.Anchor(clip, left && HasLeft(image) ? image.Off_Hilt : image.Blade_Hilt, s.Stands, s.Facing, s.Scale);
        }

        /// <summary>The part that strikes at a hit point: the blade towards its point, or the place the drawing itself strikes with, the sole of a boot, an elbow, the open palm.</summary>
        internal static Vector2 Striking(Fighter f, HitPoint point) => point switch
        {
            HitPoint.Blade => Blade(f, false, 0.8f), HitPoint.BladeN => Blade(f, true, 0.8f),
            HitPoint.FistF => Hand(f, false),
            _ => f.IsAttacking && Now(f) is { } s ? s.Contact : Strung(f, point),
        };

        /// <summary>
        /// Where a blow of <paramref name="w"/> that landed at <paramref name="p"/> is seen to land: on the last third of the blade that cut, or on the boot, the elbow or the palm. The game's own
        /// place lies between the two bodies, which for a long limb is on its shin or before its face. What strikes by itself, an echo, stays where it landed.
        /// </summary>
        internal static Vector2 Lands(Fighter f, HitWindow w, Vector2 p)
        {
            if (f == null || w == null || !f.IsAttacking || Now(f) is not { } s || !f.move.hits.Contains(w)) return p;
            Vector2 best = p;
            float least = float.MaxValue;
            foreach (var point in w.points)
            {
                if (point != HitPoint.Blade && point != HitPoint.BladeN) continue;
                Vector2 a = Blade(f, point == HitPoint.BladeN, 0.66f), d = Blade(f, point == HitPoint.BladeN, 0.96f) - a;
                Vector2 at = a + d * Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1e-4f, d.sqrMagnitude));
                float far = (at - p).sqrMagnitude;
                if (far < least) (best, least) = (at, far);
            }
            if (least == float.MaxValue) best = s.Contact;
            return (best - p).sqrMagnitude < 1.2f * 1.2f ? best : p;
        }

        /// <summary>
        /// Whether the blow of a fist that comes next, or lands now, is drawn as one of the elbow: in the drawing of that blow the elbow is nearer to the place that strikes than the hand.
        /// </summary>
        static bool ByElbow(Fighter f)
        {
            if (!f.IsAttacking || f.move.hits.Count == 0 || Now(f) is not { } s) return false;
            var hits = f.move.hits;
            int k = 0;
            while (k < hits.Count - 1 && hits[k].to + 1f < f.MoveTime) k++;
            var clip = s.Clip;
            var image = clip.images[clip.At(clip.Exposure(f.move, hits[k].from))];
            if (!image.Point(SpritePoint.HandL, out var hand, out _) || !image.Point(SpritePoint.ElbowL, out var elbow, out _)) return false;
            var at = new Vector2(image.contact[0], image.contact[1]);
            return (elbow - at).sqrMagnitude < (hand - at).sqrMagnitude;
        }

        /// <summary>Where a string is tied for that blow: the wrist behind the blade, the elbow, the ankle, the crown of the head.</summary>
        internal static Vector2 Strung(Fighter f, HitPoint point) => point switch
        {
            HitPoint.Blade or HitPoint.Hilt or HitPoint.FistF => Hand(f, false),
            HitPoint.Fist when ByElbow(f) => Point(f, SpritePoint.ElbowL, B.ArmNL, Vector2.zero),
            HitPoint.BladeN or HitPoint.Fist => Hand(f, true),
            HitPoint.FootF or HitPoint.ShinF => Foot(f, false),
            HitPoint.KneeN => Point(f, SpritePoint.KneeR, B.LegNL, Vector2.zero),
            HitPoint.Head => Head(f) + Vector2.up * 0.12f,
            _ => Foot(f, true),
        };

        /// <summary>The joint a limb's blow swings round.</summary>
        internal static Vector2 Joint(Fighter f, HitPoint point) => point switch
        {
            HitPoint.Hilt or HitPoint.FistF => Point(f, SpritePoint.ElbowR, B.ArmFL, Vector2.zero),
            HitPoint.Fist => ByElbow(f) ? Chest(f) : Point(f, SpritePoint.ElbowL, B.ArmNL, Vector2.zero),
            HitPoint.KneeN => Hips(f),
            HitPoint.Head => Chest(f),
            HitPoint.FootF or HitPoint.ShinF => Point(f, SpritePoint.KneeR, B.LegFL, Vector2.zero),
            _ => Point(f, SpritePoint.KneeL, B.LegNL, Vector2.zero),
        };

        /// <summary>A place on whoever it fights, where he is seen: Kage is drawn from sprites too, and his sheets name few points.</summary>
        internal static Vector2 Foe(Fighter o, B bone)
        {
            var s = o.Sprites;
            if (s == null) return o.rig.World(bone, bone == B.HandF ? o.rig.def.fistLocal : Vector2.zero);
            if (bone == B.HandF) return o.SeenWeapon(0f);
            if (s.Point(bone == B.Head ? SpritePoint.Eyes : SpritePoint.Chest, out var at, out _)) return at;
            return (Vector2)o.rig.World(bone, Vector2.zero) + new Vector2(s.X - o.Pos.x, 0f);
        }
    }

    /// <summary>
    /// Its spectral doubles: copies of the drawing on show (<see cref="FighterRig.Snapshot"/>), lavender with a bright line all round, and a moment later a second one, dark, of which
    /// only the line is left. They are puppets, so they go like puppets: reeled up out of the stage, or pulled into the seam of a tear.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>What becomes of a double.</summary>
        public enum UtsushiPuppet
        {
            /// <summary>It is reeled up on its strings, narrower and narrower.</summary>
            Reeled,
            /// <summary>It is pulled into a tear where it stands: narrower and narrower, till it is the seam.</summary>
            Swallowed,
            /// <summary>It runs from its offset into the body and is gone in it.</summary>
            Joins,
        }

        struct UtsushiDoubleAt { public Vector2 shift, size; public float a; }

        /// <summary>Where a double is at <paramref name="u"/> of its life: moved from the place it was copied at, its width and height, how solid.</summary>
        static UtsushiDoubleAt UtsushiDoublePose(UtsushiPuppet way, float u, Vector2 offset)
        {
            switch (way)
            {
                case UtsushiPuppet.Swallowed:
                {
                    float q = KMath.Apply(Ease.OutQuad, u);
                    return new UtsushiDoubleAt { shift = offset, size = new Vector2(1f - 0.97f * q, 1f + 0.12f * q), a = 1f };
                }
                case UtsushiPuppet.Joins:
                {
                    float q = KMath.Apply(Ease.OutCubic, u);
                    return new UtsushiDoubleAt { shift = offset * (1f - q), size = Vector2.one, a = 1f - KMath.Apply(Ease.InCubic, u) };
                }
                default:
                {
                    float q = KMath.Apply(Ease.InQuad, Mathf.Clamp01((u - 0.15f) / 0.85f));
                    return new UtsushiDoubleAt { shift = offset + Vector2.up * (0.55f * q), size = new Vector2(1f - 0.94f * q, 1f + 0.35f * q), a = 1f };
                }
            }
        }

        /// <summary>
        /// One double of <paramref name="f"/>'s drawing. <paramref name="faint"/>: the second one, a dark shape with the line round it. It comes <paramref name="delay"/> seconds late, but is a copy of
        /// the picture on show now. Nothing is left while the fighter itself is hidden. It lies <paramref name="under"/> steps behind both fighters.
        /// </summary>
        void UtsushiDouble(Fighter f, UtsushiPuppet way, float life, Vector2 offset, bool faint = false, float delay = 0f, int under = 40)
        {
            if (f == null || f.rig == null) return;
            UtsushiSeen.Now(f);
            var root = f.rig.Snapshot(faint ? UtsushiVoid : UtsushiEchoDeep, BehindBoth(f, under), silhouette: faint);
            root.transform.SetParent(transform, true);
            var fx = new UtsushiDoubleFx
            {
                go = root, rs = root.GetComponentsInChildren<MeshRenderer>(), way = way, offset = offset, faint = faint, delay = delay, whole = life, life = life + delay, rush = new UtsushiRush(f),
                feet = new Vector3(UtsushiSeen.X(f), f.rig.groundY, 0f),
            };
            fx.Outline(BehindBoth(f, under + 1));
            _live.Add(fx);
            fx.Tick(0f);
        }

        sealed class UtsushiDoubleFx : Fx
        {
            const int Rim = 8;
            const float Line = 0.022f;

            public MeshRenderer[] rs;
            public UtsushiPuppet way;
            public Vector2 offset;
            public bool faint;
            public float delay, whole;
            public UtsushiRush rush;
            public Vector3 feet;
            MeshRenderer _line;
            readonly MaterialPropertyBlock _mpb = new();

            /// <summary>The line round a sprite fighter's copy: the same picture eight times, each moved the same way out, in one mesh behind it. A part rig's copy has none.</summary>
            internal void Outline(int order)
            {
                if (rs.Length != 1 || !rs[0].TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null) return;
                var source = filter.sharedMesh;
                var points = source.vertices;
                var uvs = source.uv;
                var faces = source.triangles;
                if (points.Length < 3 || uvs.Length != points.Length) return;
                float scale = Mathf.Max(0.01f, Mathf.Abs(rs[0].transform.lossyScale.y));
                var v = new Vector3[points.Length * Rim];
                var uv = new Vector2[v.Length];
                var c = new Color[v.Length];
                var t = new int[faces.Length * Rim];
                for (int k = 0; k < Rim; k++)
                {
                    Vector3 off = KMath.Dir(k * 360f / Rim) * (Line / scale);
                    int at = k * points.Length;
                    for (int i = 0; i < points.Length; i++) { v[at + i] = points[i] + off; uv[at + i] = uvs[i]; c[at + i] = Color.white; }
                    for (int i = 0; i < faces.Length; i++) t[k * faces.Length + i] = faces[i] + at;
                }
                var mesh = new Mesh { name = "UtsushiDoubleLine", vertices = v, uv = uv, colors = c, triangles = t };
                mesh.RecalculateBounds();
                if (!go.TryGetComponent<MeshOwner>(out var owner)) owner = go.AddComponent<MeshOwner>();
                owner.meshes.Add(mesh);
                _line = MeshKit.MakeRenderer("UtsushiDoubleLine", go.transform, mesh, rs[0].sharedMaterial, order);
                _line.transform.SetPositionAndRotation(rs[0].transform.position, rs[0].transform.rotation);
                _line.transform.localScale = rs[0].transform.localScale;
                rs[0].GetPropertyBlock(_mpb);
                _mpb.SetColor(MeshKit.PropFlashColor, faint ? UtsushiEchoDeep : UtsushiEcho);
                _mpb.SetFloat(MeshKit.PropFlash, 1f);
                _line.SetPropertyBlock(_mpb);
            }

            public override void Tick(float u)
            {
                float mine = (rush.At(this, life - t) - delay) / Mathf.Max(0.01f, whole);
                bool on = mine >= 0f && mine < 1f;
                if (mine >= 1f) life = Mathf.Min(life, t);
                if (go.activeSelf != on) go.SetActive(on);
                if (!on) return;
                var at = UtsushiDoublePose(way, Mathf.Clamp01(mine), offset);
                go.transform.localScale = new Vector3(at.size.x, at.size.y, 1f);
                go.transform.position = new Vector3(feet.x * (1f - at.size.x) + at.shift.x, feet.y * (1f - at.size.y) + at.shift.y, 0f);       // it narrows and grows round its feet
                var alpha = new Vector4(1f, 1f, 1f, at.a * (faint ? 0.62f : 0.94f));
                foreach (var r in rs)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetVector(MeshKit.PropColor, alpha);
                    _mpb.SetColor(MeshKit.PropFlashColor, faint ? UtsushiVoid : UtsushiEchoDeep);
                    _mpb.SetFloat(MeshKit.PropFlash, faint ? 1f : 0.74f);        // the lines of its drawing still show in the first
                    r.SetPropertyBlock(_mpb);
                }
                if (_line == null) return;
                _line.GetPropertyBlock(_mpb);
                _mpb.SetVector(MeshKit.PropColor, new Vector4(1f, 1f, 1f, at.a * (faint ? 0.6f : 1f)));
                _line.SetPropertyBlock(_mpb);
            }
        }
    }
}
