using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Takashi's Susanoo: the great spectral samurai of his second phase, put together out of one atlas. It stands on the point of the deck under the middle of his hips, and looks to the right while this
    /// transform is not mirrored. The back of it lies behind his own sprite and the front before it, and the lacquer of the front is thin, so he is seen inside.
    /// <para>This is the figure alone: its pieces on their bones, in the stance they were drawn for. What moves it is in TakashiSusanooView.Motion.cs, in step with the fight. What is where comes from the layout that Tools/kage_combat/takashi_susanoo_proof.py writes beside the atlas; assembled() in there draws the same from the same numbers.</para>
    /// </summary>
    public sealed partial class TakashiSusanooView : MonoBehaviour
    {
        public enum Hand { Fist, Open, Grip }

        /// <summary>Metres of the world to a millimetre of his model: his body scale of 1.24, and 49.24 mm to a metre of the game's skeleton.</summary>
        public const float MetresPerMm = 1.24f / 49.24f;

        [SerializeField] Texture2D atlas;
        [SerializeField] TextAsset layout;
        [Tooltip("Takashi's own sprite. The pieces sort behind and before it.")]
        [SerializeField] SpriteRenderer body;
        [Tooltip("How opaque the lacquer before him is. The gold on it stays as it is.")]
        [SerializeField, Range(0f, 1f)] float frontFill = .45f;
        [Tooltip("The hand on his side of the picture. The one that grips holds the wave blade; where both do, this one has it.")]
        [SerializeField] Hand nearHand = Hand.Grip;
        [SerializeField] Hand farHand = Hand.Fist;

        // The layout as it is written. Millimetres, x ahead and y up; turns are degrees clockwise.
        [System.Serializable] class File { public Group[] groups; public Joint[] bones; public Piece[] sprites; public Part[] parts; }
        [System.Serializable] class Group { public string name; public int sortingOrder; }
        [System.Serializable] class Joint { public string name, parent; public float x, y, turn; }
        [System.Serializable] class Piece { public string name; public float x, y, width, height, pivotX, pivotY, pixelsPerMm; }
        [System.Serializable] class Part { public string sprite, bone, group, hand; public int order; public float turn; }

        struct Drawn
        {
            public SpriteRenderer on;
            public int order;
            public string hand;
            public bool fill, held, front, under;
            public Limb_ limb;
            public Quaternion turn;
        }

        const string Weapon = "WeaponGrip", FillName = "susanoo_torso_front_fill";
        const float Step = .001f;       // metres towards the camera from one piece of a group to the next: they share a sorting order

        readonly Dictionary<string, Transform> _bones = new();
        readonly List<Sprite> _sprites = new();
        Drawn[] _drawn;
        File _file;
        Material _paint;        // one for the whole figure, so that it is one batch and flashes as one
        float _veil = 1f;
        int _baseOrder, _underOrder, _layer;

        /// <summary>A joint by its name: ChestCore, Neck, Hair, Skirt, PauldronL/R, ShoulderL/R, ElbowL/R, WristL/R or WeaponGrip. R is the near arm. Null when there is none, or nothing is built.</summary>
        public Transform Bone(string name) => _bones.TryGetValue(name, out var bone) ? bone : null;

        public float FrontFill
        {
            get => frontFill;
            set { frontFill = Mathf.Clamp01(value); Dress(); }
        }

        /// <summary>What each hand does. The wave blade goes to the one that grips.</summary>
        public void Hold(Hand near, Hand far)
        {
            if (near == nearHand && far == farHand) return;
            nearHand = near;
            farHand = far;
            Dress();
        }

        /// <summary>Puts it together for a sprite of Takashi's, in place of what was there.</summary>
        public void Build(Texture2D picture, TextAsset places, SpriteRenderer his)
        {
            atlas = picture;
            layout = places;
            body = his;
            Build();
        }

        void Awake()
        {
            if (_file == null) Build();
        }

        void Build()
        {
            Clear();
            if (atlas == null || layout == null) return;
            _file = JsonUtility.FromJson<File>(layout.text);

            // A bone is written after its parent, and where it is on the whole figure before anything is turned.
            foreach (var joint in _file.bones)
            {
                var bone = new GameObject(joint.name).transform;
                var parent = Find(joint.parent);
                bone.SetParent(parent != null ? _bones[joint.parent] : transform, false);
                bone.localPosition = Between(parent, joint);
                bone.localRotation = Clockwise(joint.turn);
                _bones[joint.name] = bone;
            }

            var cut = new Dictionary<string, Sprite>();
            foreach (var p in _file.sprites)
            {
                var sprite = Sprite.Create(atlas, new Rect(p.x, p.y, p.width, p.height), new Vector2(p.pivotX, p.pivotY), p.pixelsPerMm / MetresPerMm, 0, SpriteMeshType.FullRect);
                sprite.name = p.name;
                cut[p.name] = sprite;
                _sprites.Add(sprite);
            }

            _paint = Vfx.Own(new Material(Resources.Load<Shader>("Kage/KageTitan")) { name = "Kage Susanoo", mainTexture = atlas, renderQueue = 3000 });
            _drawn = new Drawn[_file.parts.Length];
            for (int i = 0; i < _drawn.Length; i++)
            {
                var part = _file.parts[i];
                var on = new GameObject(part.sprite).AddComponent<SpriteRenderer>();
                on.transform.SetParent(_bones[part.bone], false);
                on.transform.localPosition = new Vector3(0f, 0f, -Step * part.order);
                on.transform.localRotation = Clockwise(part.turn);
                on.sprite = cut[part.sprite];
                on.sharedMaterial = _paint;
                _drawn[i] = new Drawn { on = on, order = Order(part.group), hand = part.hand, fill = part.sprite == FillName, held = part.bone == Weapon, front = part.group == "front" && (part.bone is "ChestCore" or "Skirt"), under = part.group == "back" && part.bone == "ChestCore", turn = on.transform.localRotation,
                    limb = part.bone == Weapon ? Limb_.Blade : part.bone is "ShoulderR" or "ElbowR" or "WristR" ? Limb_.Near : part.bone is "ShoulderL" or "ElbowL" or "WristL" ? Limb_.Far : Limb_.Trunk };
            }

            Measure();
            Dress();
            Sort();
        }

        void Clear()
        {
            foreach (var bone in _bones.Values)
                if (bone != null && bone.parent == transform) MeshKit.DestroySafe(bone.gameObject);
            foreach (var sprite in _sprites) MeshKit.DestroySafe(sprite);
            MeshKit.DestroySafe(_paint);
            _bones.Clear();
            _sprites.Clear();
            _drawn = null;
            _file = null;
            _paint = null;
        }

        void OnDestroy()
        {
            Clear();
            if (_f is not null) SusanooArt.Release();
        }

        void OnValidate()
        {
            if (_drawn != null) Dress();
        }

        /// <summary>The hands it has now, the blade in the one that grips, and the lacquer as thin as it is asked for.</summary>
        void Dress()
        {
            if (_drawn == null) return;
            string near = nearHand switch { Hand.Fist => "near fist", Hand.Open => "near open", _ => "near grip" };
            string far = farHand switch { Hand.Fist => "far fist", Hand.Open => "far open", _ => "far grip" };
            bool nearHolds = nearHand == Hand.Grip;
            foreach (var d in _drawn)
            {
                d.on.enabled = (_out || _f is null) && (d.hand.Length == 0 || d.hand == near || d.hand == far && !(d.held && nearHolds));
                float dark = 1f - Lit(d.limb);         // what is in the shade keeps its warmth
                d.on.color = new Color(1f - dark * .86f, 1f - dark, 1f - dark * 1.10f, (d.fill ? frontFill : 1f) * (d.front ? _veil : 1f));
            }
            if (nearHolds || farHand == Hand.Grip) Grip(nearHolds ? "WristR" : "WristL", nearHolds ? "near grip" : "far grip");
        }

        /// <summary>Lays the joint of the weapon into a closed hand. That hand is turned in its wrist, and the hilt goes round with it.</summary>
        void Grip(string wrist, string hand)
        {
            float turn = 0f;
            foreach (var part in _file.parts)
                if (part.hand == hand && part.bone == wrist) turn = part.turn;
            var joint = Find(Weapon);
            var bone = _bones[Weapon];
            bone.SetParent(_bones[wrist], false);
            bone.localRotation = Clockwise(turn) * Clockwise(joint.turn);
            bone.localPosition = Clockwise(turn) * Between(Find(joint.parent), joint);
        }

        void Sort()
        {
            _baseOrder = HisOrder;
            _underOrder = UnderOrder;
            _layer = body != null ? body.sortingLayerID : 0;
            foreach (var d in _drawn)
            {
                d.on.sortingLayerID = _layer;
                d.on.sortingOrder = d.under ? _underOrder : _baseOrder + d.order;
            }
        }

        int HisOrder => _f != null && _f.rig != null ? _f.rig.baseOrder : body != null ? body.sortingOrder : 0;

        /// <summary>The back of its armour lies behind both of them: a duel lifts whoever strikes over the other one, and Kage would be lost under it.</summary>
        int UnderOrder => _f != null && _f.rig != null ? Vfx.BehindBoth(_f, 5) : HisOrder - 5;

        int Order(string group)
        {
            foreach (var g in _file.groups)
                if (g.name == group) return g.sortingOrder;
            return 0;
        }

        Joint Find(string name)
        {
            foreach (var joint in _file.bones)
                if (joint.name == name) return joint;
            return null;
        }

        static Vector3 Between(Joint from, Joint to) => new Vector3(to.x - (from?.x ?? 0f), to.y - (from?.y ?? 0f), 0f) * MetresPerMm;

        static Quaternion Clockwise(float degrees) => Quaternion.Euler(0f, 0f, -degrees);
    }
}
