using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The owner's review sheet of the campaign map's right-hand card pictures: for every stage, the picture its card shows, drawn by
    /// <see cref="ProfileKage"/> exactly as the card asks for it (the stage card's location strip, or a sub-boss standing in his location),
    /// at the card's size, one tile per stage, into one PNG. Explicit: run it on purpose (writes to <c>KAGE_REVIEW_DIR</c>, else the
    /// project's Temp folder). Edit mode only.
    /// </summary>
    [Explicit("renders review images")]
    public class CampaignCardPlaceReviewRender
    {
        // the card's picture sizes (stage px): a stage card's strip over its body, a sub-boss card's portrait; drawn at twice that
        const float StripW = 440f, StripH = 420f, PortW = 408f, PortH = 360f, Scale = 2f;

        [Test]
        public void Render_the_card_pictures()
        {
            Assert.IsFalse(Application.isPlaying, "edit mode only");
            var stages = new List<CampaignStage>();
            foreach (var ch in GameRules.Chapters) stages.AddRange(ch.Stages);
            const int cols = 4;
            int tileW = Mathf.RoundToInt(StripW * Scale), tileH = Mathf.RoundToInt(StripH * Scale);
            int rows = (stages.Count + cols - 1) / cols;
            var sheet = new Texture2D(tileW * cols, tileH * rows, TextureFormat.RGB24, false);
            var fill = new Color[sheet.width * sheet.height];
            for (int i = 0; i < fill.Length; i++) fill[i] = new Color(0.08f, 0.05f, 0.05f);
            sheet.SetPixels(fill);
            var root = new GameObject("CardPlaceReview");
            var owner = new GameObject("Owner", typeof(RectTransform)).GetComponent<RectTransform>();
            owner.SetParent(root.transform, false);
            var camField = typeof(ProfileKage).GetField("cam", BindingFlags.NonPublic | BindingFlags.Instance);
            var log = new System.Text.StringBuilder();
            try
            {
                for (int s = 0; s < stages.Count; s++)
                {
                    var st = stages[s];
                    if (!Screenplay.TryLocationOf(st.Id, out var location)) continue;
                    var card = CampaignView.Build(GameRules.DefaultSave(false), st.Chapter, st.Id).Card;
                    bool sub = card.PortraitFoe != null && CharacterCatalog.Get(card.PortraitFoe) != null;
                    float w = sub ? PortW : StripW, h = sub ? PortH : StripH;
                    ProfileKage k = null;
                    if (sub) ProfileKage.EnsureFoe(ref k, root.transform, owner, card.PortraitFoe, w, h, location);
                    else ProfileKage.EnsurePlace(ref k, root.transform, owner, location, w, h);
                    Assert.IsNotNull(k, st.Id);
                    if (k.Fighter != null && k.Fighter.rig != null)
                    {
                        k.Fighter.rig.Apply(PoseLib.Stance());
                        k.Fighter.rig.Secondary(1f / 60f, Vector2.zero);
                    }
                    foreach (var fx in k.GetComponentsInChildren<WeatherFx>()) for (int i = 0; i < 120; i++) fx.Tick(1f / 60f);

                    // the card's own texture is sized to the screen; draw the same camera at a fixed review size instead
                    var cam = (Camera)camField.GetValue(k);
                    int pw = Mathf.RoundToInt(w * Scale), ph = Mathf.RoundToInt(h * Scale);
                    var rt = new RenderTexture(pw, ph, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                    var was = cam.targetTexture;
                    cam.targetTexture = rt;
                    cam.aspect = pw / (float)ph;
                    cam.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(pw, ph, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, pw, ph), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    cam.targetTexture = was;
                    int col = s % cols, row = s / cols;
                    int x0 = col * tileW + (tileW - pw) / 2, y0 = (rows - 1 - row) * tileH + (tileH - ph) / 2;
                    sheet.SetPixels(x0, y0, pw, ph, tex.GetPixels());
                    Object.DestroyImmediate(tex);
                    Object.DestroyImmediate(rt);
                    log.AppendLine($"{s}: {st.Id} ({st.Kind}) -> {Screenplay.NameOf(location)}{(sub ? " with " + card.PortraitFoe : "")}");
                    Object.DestroyImmediate(k.gameObject);
                }
                sheet.Apply();
                string dir = System.Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
                if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Temp");
                Directory.CreateDirectory(dir);
                File.WriteAllBytes(Path.Combine(dir, "campaign_card_places.png"), sheet.EncodeToPNG());
                File.WriteAllText(Path.Combine(dir, "campaign_card_places.txt"), log.ToString());
            }
            finally
            {
                Object.DestroyImmediate(sheet);
                Object.DestroyImmediate(root);
            }
        }
    }
}
