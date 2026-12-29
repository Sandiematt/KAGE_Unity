using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Words painted on things in a backdrop (SAN-145: the Order's name on Checkpoint Row's banners): flat text in the game's title face, set
    /// in world metres in a layer, so it moves with its layer's parallax like the cloth it is painted on. Cosmetic: no colliders.
    /// </summary>
    public static class BackdropText
    {
        /// <summary>The face the words are painted in: Cinzel, the game's title font, Roman capitals like a stencil on cloth.</summary>
        public const string FontPath = "UI/Fonts/cinzel_700";

        const int FontSize = 64;

        /// <summary>The height of one line of text per unit of character size at <see cref="FontSize"/> (a TextMesh is a tenth of a unit per font pixel).</summary>
        const float LinePerSize = FontSize * 0.1f;

        static Font _font;

        static Font Face => _font != null ? _font : (_font = CoreContent.Load<Font>(FontPath) is { } face ? face : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        /// <summary>
        /// Paints <paramref name="text"/> (newlines for stacked lines) centred on <paramref name="at"/> in <paramref name="layer"/>, each line
        /// <paramref name="lineHeight"/> metres tall, in <paramref name="c"/>, drawn at sorting <paramref name="order"/>.
        /// </summary>
        public static TextMesh Write(Transform layer, string name, string text, Vector2 at, float lineHeight, Color c, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(layer, false);
            go.transform.localPosition = new Vector3(at.x, at.y, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.font = Face;
            tm.fontSize = FontSize;
            tm.characterSize = lineHeight / LinePerSize;
            tm.lineSpacing = 0.9f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.richText = false;
            tm.color = c;
            tm.text = text;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = tm.font.material;
            r.sortingOrder = order;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return tm;
        }
    }
}
