using System;
using System.Collections.Generic;
using Kage.Rules;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Kage
{
    /// <summary>
    /// The speakers' portraits in the dialogue box (SAN-135, GLOSSARY: story scene). A <see cref="PortraitKind.Rig"/> portrait is a
    /// head-and-shoulders render of the speaker's in-game character: the same rig the fights build (<see cref="FightBuilder.Spawn"/>, so Kage
    /// wears his loadout), stood in its reference pose in a studio far off every stage, drawn once by a small camera into a transparent
    /// texture and put away. Any character can have one. A <see cref="PortraitKind.Card"/> portrait is a UI image (Raikon's painted card);
    /// a <see cref="PortraitKind.Machine"/> portrait has no picture yet, only its waveform colour (the recordings, a later ticket).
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
        readonly Dictionary<string, Texture> _textures = new();

        /// <param name="defOf">The character a rig portrait draws, by catalog id (the stage world gives Kage's loadout); null: the catalog's.</param>
        public StoryPortraits(StoryScript script, Func<string, CharacterDef> defOf = null)
        {
            _script = script;
            _defOf = defOf;
        }

        /// <summary>The speaker's portrait picture, drawn on first use; null when it has none (an unknown speaker, a machine, a missing character).</summary>
        public Texture Get(string speakerId)
        {
            if (string.IsNullOrEmpty(speakerId)) return null;
            if (_textures.TryGetValue(speakerId, out var t)) return t;
            var sp = _script?.Speaker(speakerId);
            t = null;
            if (sp != null && sp.portrait != null)
            {
                switch (sp.portrait.kind)
                {
                    case PortraitKind.Rig:
                        var def = _defOf?.Invoke(sp.portrait.character) ?? DefOf(sp.portrait.character);
                        if (def != null) t = Render(def, sp.Left ? 1f : -1f);
                        break;
                    case PortraitKind.Card:
                        t = Ui.Tex(sp.portrait.card);
                        break;
                }
            }
            _textures[speakerId] = t;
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
        /// A fighter stands in its reference pose (<see cref="Fighter.ResetForRound"/>) for the one frame of the render; a speaker who never
        /// fights (<see cref="CharacterFlags.NonFighter"/>) stands as a <see cref="StoryActor"/>.
        /// </summary>
        public static RenderTexture Render(CharacterDef def, float face)
        {
            var rt = new RenderTexture(Width, Height, 16, RenderTextureFormat.ARGB32) { name = "StoryPortrait_" + def.id, antiAliasing = 4 };
            rt.Create();
            var root = new GameObject("StoryPortraitStudio");
            root.transform.position = new Vector3(StudioX, 0f, 0f);
            GameObject camGo = null;
            try
            {
                Transform head;
                GameObject drawn;
                if ((def.flags & CharacterFlags.NonFighter) != 0)
                {
                    var a = StoryActor.Spawn(root.transform, def, StudioX, 0f, face);
                    head = a.Rig != null ? a.Rig.Bone(B.Head) : null;
                    drawn = a.gameObject;
                }
                else
                {
                    var fight = new FightBuilder(root.transform, 3, manualClock: false);
                    fight.Context.SpriteFighters = false;
                    fight.Context.Bounds.Set(StudioX - StageBounds.DefaultHalf, StudioX + StageBounds.DefaultHalf);
                    var f = fight.Spawn(def, 0, HeldInput.Instance);
                    f.ResetForRound(StudioX, face);
                    if (f.rb != null) f.rb.simulated = false;
                    head = f.rig != null ? f.rig.Bone(B.Head) : null;
                    drawn = f.gameObject;
                }
                foreach (var r in drawn.GetComponentsInChildren<Renderer>(true)) r.gameObject.layer = Layer;

                camGo = new GameObject("StoryPortraitCamera") { hideFlags = HideFlags.HideAndDontSave };
                var cam = camGo.AddComponent<Camera>();
                cam.enabled = false;
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                cam.cullingMask = 1 << Layer;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 50f;
                cam.targetTexture = rt;
                cam.aspect = Width / (float)Height;
                var data = cam.GetUniversalAdditionalCameraData();
                if (data != null) { data.renderPostProcessing = false; data.antialiasing = AntialiasingMode.None; data.renderShadows = false; }
                float scale = Mathf.Max(0.8f, def.bodyScale);
                cam.orthographicSize = HalfHeight * scale;
                // the head bone is at the neck: the hair just inside the top, the shoulders and chest below
                Vector2 h = head != null ? (Vector2)head.position : new Vector2(StudioX, 1.6f * scale);
                cam.transform.position = new Vector3(h.x - face * 0.02f * scale, h.y + 0.1f * scale, -10f);
                cam.Render();
            }
            finally
            {
                CleanupCamera(camGo);
                UnityEngine.Object.DestroyImmediate(root);
            }
            return rt;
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
            foreach (var t in _textures.Values)
                if (t is RenderTexture rt && rt != null)
                {
                    rt.Release();
                    if (Application.isPlaying) UnityEngine.Object.Destroy(rt); else UnityEngine.Object.DestroyImmediate(rt);
                }
            _textures.Clear();
        }
    }
}
