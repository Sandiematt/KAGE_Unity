using System;
using System.Collections.Generic;
using Kage.CombatLab;
using Kage.Rules;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Kage
{
    /// <summary>
    /// The speakers' portraits in the dialogue box (SAN-135, GLOSSARY: story scene). A <see cref="PortraitKind.Rig"/> portrait is a
    /// head-and-shoulders render of the speaker's in-game character, built as the fights build it (<see cref="FightBuilder.Spawn"/>) in a studio
    /// far off every stage, drawn once by a small camera into a transparent texture and put away. Kage and every sprite fighter (Act I and Act II
    /// foes) are drawn from their current sprite sets (<see cref="Shoot"/>, which takes Kage's HUD medal too), with Kage wearing his equipped
    /// armour and headwear. Non-fighting speakers (<see cref="StoryActor"/>) and part-set characters (Akari, young Kage, young Rem) stand as
    /// their part sets in their reference pose. A <see cref="PortraitKind.Card"/> portrait is a UI image (Raikon's boss card);
    /// a <see cref="PortraitKind.Machine"/> portrait has no picture yet, only its waveform colour.
    /// Render on the main thread outside a camera's render (an Update), as <see cref="HudPortrait"/> does.
    /// </summary>
    public sealed class StoryPortraits : IDisposable
    {
        public const int Width = 256, Height = 304;
        /// <summary>Half the framed height, metres: the head and the shoulders down to the chest.</summary>
        public const float HalfHeight = 0.46f;
        /// <summary>Where the studio stands: further along than the profile and foe studios (<see cref="ProfileKage"/>).</summary>
        public const float StudioX = 6200f;
        const int Layer = HudPortrait.Layer;

        readonly StoryScript _script;
        readonly Func<string, CharacterDef> _defOf;
        readonly StageSprites _sprites;
        readonly Dictionary<string, Texture> _textures = new();
        /// <summary>What the speakers drawn from the stage world's own characters wore for their picture.</summary>
        readonly Dictionary<string, (string armor, string head, string weapon)> _worn = new();

        /// <param name="defOf">The character a rig portrait draws, by catalog id (the stage world gives Kage's loadout); null: the catalog's.</param>
        /// <param name="sprites">The stage's loaded sprite bank so portraits reuse already-loaded sets without reloading; null outside a stage.</param>
        public StoryPortraits(StoryScript script, Func<string, CharacterDef> defOf = null, StageSprites sprites = null)
        {
            _script = script;
            _defOf = defOf;
            _sprites = sprites;
        }

        /// <summary>
        /// The speaker's portrait picture, drawn on first use and again when the armour, hair, helmet or weapon has changed; null when it has none (an
        /// unknown speaker, a machine, a missing character).
        /// </summary>
        public Texture Get(string speakerId)
        {
            if (string.IsNullOrEmpty(speakerId)) return null;
            var sp = _script?.Speaker(speakerId);
            var own = sp?.portrait != null && sp.portrait.kind == PortraitKind.Rig ? _defOf?.Invoke(sp.portrait.character) : null;
            if (_textures.TryGetValue(speakerId, out var t))
            {
                if (own == null || (_worn.TryGetValue(speakerId, out var was) && was.armor == own.armor && was.head == own.hairstyle && was.weapon == own.weaponId)) return t;
                Free(t);
            }
            t = null;
            if (sp != null && sp.portrait != null)
            {
                switch (sp.portrait.kind)
                {
                    case PortraitKind.Rig:
                        var def = own ?? DefOf(sp.portrait.character);
                        if (def != null) t = Render(def, sp.Left ? 1f : -1f, _sprites);
                        break;
                    case PortraitKind.Card:
                        t = Ui.Tex(sp.portrait.card);
                        break;
                }
            }
            _textures[speakerId] = t;
            if (own != null) _worn[speakerId] = (own.armor, own.hairstyle, own.weaponId);
            return t;
        }

        /// <summary>The character a rig portrait draws: the fight catalog's, or a speaker who never fights (the Survivor, checkpoint NPCs).</summary>
        public static CharacterDef DefOf(string characterId) =>
            CharacterCatalog.Get(characterId) ?? (characterId == Survivor.Id ? Survivor.Def() : CheckpointNpc.TryDef(characterId));

        /// <summary>True for a speaker heard over the radio (<see cref="SpeakerTextStyle.Radio"/>): the dialogue box tints the portrait.</summary>
        public bool IsRadio(string speakerId) => _script?.Speaker(speakerId)?.style == SpeakerTextStyle.Radio;

        /// <summary>A machine portrait's waveform colour, or null for any other speaker.</summary>
        public Color? MachineColour(string speakerId)
        {
            var sp = _script?.Speaker(speakerId);
            if (sp == null || sp.portrait == null || sp.portrait.kind != PortraitKind.Machine) return null;
            return ColorUtility.TryParseHtmlString(sp.portrait.colour, out var c) ? c : (Color?)Ui.Gold;
        }

        /// <summary>
        /// Draws <paramref name="def"/> head and shoulders, facing <paramref name="face"/> (Kage on the left looks right, into the box).
        /// </summary>
        public static RenderTexture Render(CharacterDef def, float face, StageSprites sprites = null)
        {
            var rt = new RenderTexture(Width, Height, 16, RenderTextureFormat.ARGB32) { name = "StoryPortrait_" + def.id, antiAliasing = 4 };
            rt.Create();
            Shoot(def, face, rt, KageBust, sprites: sprites);
            return rt;
        }

        /// <summary>
        /// The part of Kage a picture shows, in metres from his drawn eyes: how far down it goes, the highest and the furthest back and ahead it
        /// must hold, and the room round them. Up and Back are for the hair in his own sheets; with a head piece on him the picture closes in on that, and
        /// holds LeastUp and LeastBack.
        /// </summary>
        internal struct Crop
        {
            public float Down, Up, Back, Ahead, LeastUp, LeastBack, Margin;
            /// <summary>The picture is seen as a disc: its corners are not.</summary>
            public bool Round;
            /// <summary>His gear is drawn at twice the sheets' density, for a picture that shows him larger than they do.</summary>
            public bool Sharp;
            /// <summary>What lies behind him, from the middle to the edge; clear for nothing.</summary>
            public Color Middle, Edge;
        }

        // His hair in the Idle: .39 m above his eyes, .46 behind them and .12 ahead. The chest and both shoulder guards end .55 below.
        static readonly Crop KageBust = new() { Down = .55f, Up = .39f, Back = .46f, Ahead = .24f, LeastUp = .36f, LeastBack = .42f, Margin = .03f, Sharp = true };

        // Eye cell UV (u left-to-right, v bottom-to-top) in Idle frame 0 for sprite sets whose manifests have no eyes point:
        // Kage's two hair-in-sheet sets (SpriteRoster.WithHair) and Act I's roster sheets (measured on their 768x768 Idle cells).
        static readonly Dictionary<string, float[]> IdleEyesUv = new()
        {
            ["KageTachi"] = new[] { .5395f, .6305f },
            ["KageYari"] = new[] { .5193f, .6352f },
            ["Kuroe"] = new[] { .540f, .765f },
            ["Garan"] = new[] { .575f, .735f },
            ["Hisame"] = new[] { .560f, .755f },
            ["Shiden"] = new[] { .545f, .765f },
            ["HollowShade"] = new[] { .570f, .580f },
            ["HollowHusk"] = new[] { .590f, .630f },
            ["HollowFlicker"] = new[] { .595f, .520f },
            ["OrderFootman"] = new[] { .570f, .585f },
            ["OrderRunner"] = new[] { .595f, .535f },
            ["OrderShieldbearer"] = new[] { .545f, .595f },
            ["OrderChainthrower"] = new[] { .565f, .545f },
            ["OrderIronclad"] = new[] { .570f, .655f },
        };

        /// <summary>
        /// Eye/head anchor of <paramref name="clip"/> frame <paramref name="index"/> in local coordinates relative to <paramref name="feet"/>:
        /// uses the manifest's eyes point when present, the measured cell UV for Act I sets, or the upper-center of the sprite bounds as fallback.
        /// </summary>
        internal static Vector2 IdleEyes(SpriteFighterSet set, SpriteClip clip, int index, Vector2 feet, float face, float scale)
        {
            var image = clip.images[index];
            if (image.Point(SpritePoint.Eyes, out _, out _))
                return SpriteFighterView.Anchor(clip, image.eyes, feet, face, scale);
            string libId = set?.Library?.id;
            if (libId != null && IdleEyesUv.TryGetValue(libId, out var uv))
                return SpriteFighterView.Anchor(clip, uv, feet, face, scale);
            var sprite = clip.sprites[index];
            return feet + new Vector2(sprite.bounds.center.x * face, sprite.bounds.max.y - sprite.bounds.size.y * .2f) * scale;
        }

        const float LightAt = 1.4f;                 // seconds into the light of a Legendary armour that are shown
        // The middle of the halo (ArmorAura's middle of his head) from his eyes, and how far from them the picture may go for what he wears on it, metres.
        const float HaloBehindEyes = .05f, HaloOverEyes = .02f, MostUp = .85f, MostBack = .7f, MostAhead = .5f;
        const float Flames = .09f;                  // how far the fire of a Legendary helmet stands out over it and behind it in the still

        /// <summary>
        /// Takes the picture of <paramref name="def"/> into <paramref name="into"/>. A fighter stands in its reference pose
        /// (<see cref="Fighter.ResetForRound"/>) for the one frame of it, Kage and every sprite foe in their Idle as the fights draw them;
        /// <paramref name="kage"/> is what of Kage it shows. A speaker who never fights (<see cref="CharacterFlags.NonFighter"/>) stands as a
        /// <see cref="StoryActor"/>.
        /// </summary>
        /// <param name="weapon">The weapon Kage holds now, when it may not be the one of his loadout: only a set that is on show already is read.</param>
        internal static void Shoot(CharacterDef def, float face, RenderTexture into, Crop kage, string weapon = null, StageSprites sprites = null)
        {
            var root = new GameObject("StoryPortraitStudio");
            root.transform.position = new Vector3(StudioX, 0f, 0f);
            GameObject camGo = null;
            Mesh ground = null;
            // A fight on a manual clock runs its own physics steps. The studio's builder would put Unity's back on for good.
            var physics = Physics2D.simulationMode;
            if (physics == SimulationMode2D.Script) Physics2D.simulationMode = SimulationMode2D.FixedUpdate;
            try
            {
                Transform head;
                Fighter dressed = null;
                Fighter spriteFoe = null;
                if ((def.flags & CharacterFlags.NonFighter) != 0)
                {
                    var a = StoryActor.Spawn(root.transform, def, StudioX, 0f, face);
                    head = a.Rig != null ? a.Rig.Bone(B.Head) : null;
                }
                else
                {
                    var fight = new FightBuilder(root.transform, 3, manualClock: false);
                    fight.Context.SpriteFighters = false;
                    fight.Context.Bounds.Set(StudioX - StageBounds.DefaultHalf, StudioX + StageBounds.DefaultHalf);
                    bool isKage = def.id == KageCharacter.Id, drawn = isKage || SpriteRoster.SetId(def.id) != null;
                    bool other = isKage && weapon != null && weapon != def.weaponId;
                    // drawn from his set from the start, so nothing of his hidden rig is built for one picture; with another weapon he is spawned plain, or
                    // his own weapon's sheets would be read for nothing
                    if (drawn && !other)
                    {
                        string own = isKage ? (SpriteRoster.KageSet(def.weaponId ?? WeaponFamilies.Get(def.family)?.referenceWeapon) ?? SpriteRoster.KageBare) : SpriteRoster.SetId(def.id);
                        if (sprites != null && sprites.Get(own) != null) fight.Context.StageSprites = sprites;
                        fight.Context.SpriteFighters = true;
                    }
                    var f = fight.Spawn(def, 0, HeldInput.Instance);
                    if (drawn && other)
                    {
                        f.EquipWeapon(weapon, 1);
                        string setId = isKage ? (SpriteRoster.KageSet(f.WeaponId) ?? SpriteRoster.KageBare) : SpriteRoster.SetId(def.id);
                        if (sprites != null && setId != null && sprites.Get(setId) != null) fight.Context.StageSprites = sprites;
                        fight.Context.SpriteFighters = true;
                        f.RefreshSprites();
                    }
                    f.ResetForRound(StudioX, face);
                    if (f.rb != null) f.rb.simulated = false;
                    head = f.rig != null ? f.rig.Bone(B.Head) : null;
                    if (f.Sprites != null)
                    {
                        if (isKage)
                        {
                            dressed = f;
                            if (kage.Sharp) f.Sprites.Density = 2;
                            f.Sprites.Draw(0f);
                            if (f.TryGetComponent<ArmorAura>(out var light)) light.Still(LightAt);
                            LegendaryHelmetFire.Still(f);
                        }
                        else
                        {
                            spriteFoe = f;
                            f.Sprites.Draw(0f);
                        }
                    }
                }

                float scale = Mathf.Max(0.8f, def.bodyScale), aspect = into.width / (float)into.height, half = HalfHeight * scale;
                // the head bone is at the neck: the hair just inside the top, the shoulders and chest below
                Vector2 h = head != null ? (Vector2)head.position : new Vector2(StudioX, 1.6f * scale);
                var at = new Vector2(h.x - face * 0.02f * scale, h.y + 0.1f * scale);
                if (dressed != null)
                {
                    at = Frame(dressed, face, kage, aspect, out half);
                    if (kage.Middle.a > 0f)
                    {
                        ground = MeshKit.Disc(Vector2.zero, half * 1.42f * Mathf.Max(1f, aspect), kage.Middle, kage.Edge, 48);
                        MeshKit.MakeRenderer("PortraitGround", root.transform, ground, MeshKit.Alpha, -3000).transform.position = at;
                    }
                }
                else if (spriteFoe != null && spriteFoe.Sprites.Clip != null)
                {
                    var s = spriteFoe.Sprites;
                    var eyes = IdleEyes(s.Set.Whole, s.Clip, s.Clip.At(0), s.Stands, s.Facing, s.Scale);
                    at = new Vector2(eyes.x - face * 0.04f * scale, eyes.y - 0.08f * scale);
                }
                foreach (var r in root.GetComponentsInChildren<Renderer>(true)) r.gameObject.layer = Layer;

                camGo = new GameObject("StoryPortraitCamera") { hideFlags = HideFlags.HideAndDontSave };
                var cam = camGo.AddComponent<Camera>();
                cam.enabled = false;
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                cam.cullingMask = 1 << Layer;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 50f;
                cam.targetTexture = into;
                cam.aspect = aspect;
                var data = cam.GetUniversalAdditionalCameraData();
                if (data != null) { data.renderPostProcessing = false; data.antialiasing = AntialiasingMode.None; data.renderShadows = false; }
                cam.orthographicSize = half;
                cam.transform.position = new Vector3(at.x, at.y, -10f);
                cam.Render();
            }
            finally
            {
                CleanupCamera(camGo);
                UnityEngine.Object.DestroyImmediate(root);
                if (ground != null) UnityEngine.Object.DestroyImmediate(ground);
                Physics2D.simulationMode = physics;
            }
        }

        /// <summary>
        /// Where the camera stands, and half the height it sees, for <paramref name="crop"/> of the dressed Kage: a tall helmet and a halo are held whole.
        /// </summary>
        static Vector2 Frame(Fighter f, float face, Crop crop, float aspect, out float half)
        {
            if (!f.Sprites.Point(SpritePoint.Eyes, out var eyes, out _))
                eyes = IdleEyes(f.Sprites.Set.Whole, f.Sprites.Clip, f.Sprites.Clip.At(0), f.Sprites.Stands, f.Sprites.Facing, f.Sprites.Scale);
            string worn = Hairstyles.Resolve(f.Character?.hairstyle);
            float up = crop.Up, back = crop.Back, ahead = crop.Ahead, fire = Hairstyles.HelmetTier(worn) == "legendary" ? Flames : 0f;
            void Hold(float x, float y)
            {
                up = Mathf.Max(up, Mathf.Min(y, MostUp));
                back = Mathf.Max(back, Mathf.Min(-x, MostBack));
                ahead = Mathf.Max(ahead, Mathf.Min(x, MostAhead));
            }
            var piece = f.Sprites.Dressed ? GearModel.Head(worn) : null;
            if (piece != null && piece.Boxes[(int)GearBone.Head] is { any: true } box)
            {
                (up, back) = (crop.LeastUp, crop.LeastBack);
                for (int i = 0; i < 4; i++)
                {
                    var corner = new Vector3(box.middle.x, box.middle.y + box.half.y * ((i & 1) * 2 - 1), box.middle.z + box.half.z * ((i & 2) - 1));
                    if (f.Sprites.Gear(GearBone.Head, corner, out var world)) Hold((world.x - eyes.x) * face - ((i & 1) == 1 ? fire : 0f), world.y - eyes.y + fire);
                }
            }
            if (f.Sprites.Armor != null && f.TryGetComponent<ArmorAura>(out var light) && light.Kind != ArmorAuraKind.None)
            {
                float reach = ArmorAura.HaloReach * (f.Character?.bodyScale ?? 1f) - crop.Margin;     // its glow may run out of the picture
                Hold(-HaloBehindEyes - reach, HaloOverEyes + reach);
                Hold(-HaloBehindEyes + reach, HaloOverEyes);
            }
            float high = up + crop.Down, wide = back + ahead;
            half = (crop.Round ? Mathf.Max(high, wide) * .5f : Mathf.Max(high * .5f, wide * .5f / aspect)) + crop.Margin;
            return eyes + new Vector2(face * (ahead - back) * .5f, (up - crop.Down) * .5f);
        }

        static void CleanupCamera(GameObject camGo)
        {
            if (camGo == null) return;
            var cam = camGo.GetComponent<Camera>();
            if (cam != null) cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(camGo);
        }

        public void Dispose()
        {
            foreach (var t in _textures.Values) Free(t);
            _textures.Clear();
            _worn.Clear();
        }

        // a card's picture is an asset, and stays
        static void Free(Texture t)
        {
            if (t is not RenderTexture rt || rt == null) return;
            rt.Release();
            if (Application.isPlaying) UnityEngine.Object.Destroy(rt); else UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
