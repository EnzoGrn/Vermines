using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine;
using TMPro;

namespace Vermines.UI.Card {

    using Vermines.CardSystem.Data.Effect;
    using Vermines.CardSystem.Elements;
    using Vermines.CardSystem.Data;

    /// <summary>
    /// Draws the effects of a card as a line of icons, like on the physical cards
    /// (for example "[Partisan zone] : +2 [Eloquence] [Then] +3 [Souls]").
    /// </summary>
    /// <remarks>
    /// The elements come from <see cref="CardData.GetGlyphs"/> and the sprites from <see cref="EffectIconLibrary"/>.
    /// The line is centered in this RectTransform and shrunk to fit it. When it would get too small, it's written on
    /// several lines instead (one per effect at the "||" icon, then at the "then" arrow), whichever layout stays the biggest.
    /// The children are created at runtime and reused, nothing has to be set up in the prefab but this component.
    /// </remarks>
    [RequireComponent(typeof(RectTransform))]
    public class CardEffectView : MonoBehaviour {

        #region Types

        /// <summary>
        /// One element placed in the line.
        /// </summary>
        private class Item {

            public EffectGlyph   Glyph;
            public RectTransform Rect;

            /// <summary>
            /// Width taken in the line at scale 1.
            /// </summary>
            public float Width;

            /// <summary>
            /// Height taken in the line at scale 1.
            /// </summary>
            public float Height;

            /// <summary>
            /// Offset between the visible part of the element and the center of its RectTransform, at scale 1.
            /// </summary>
            public Vector2 Offset;

            /// <summary>
            /// Size of the RectTransform at scale 1.
            /// </summary>
            public Vector2 Size;
        }

        #endregion

        #region Attributes

        [Header("Layout")]

        /// <summary>
        /// Height of a card icon (the reference size of the line), in units of this RectTransform.
        /// </summary>
        [SerializeField, Min(0.1f)]
        private float _LineHeight = 7f;

        /// <summary>
        /// Gap between two elements, relative to <see cref="_LineHeight"/>.
        /// </summary>
        [SerializeField, Min(0f)]
        private float _Spacing = 0.12f;

        /// <summary>
        /// Gap between two lines, relative to <see cref="_LineHeight"/>.
        /// </summary>
        [SerializeField, Min(0f)]
        private float _LineSpacing = 0.25f;

        /// <summary>
        /// Grows the icons to fill this RectTransform, like the auto size of a text (up to <see cref="_MaxScale"/>).
        /// When off, the line keeps its size (<see cref="_LineHeight"/>) and is only shrunk when it doesn't fit.
        /// </summary>
        [SerializeField]
        private bool _AutoSize = true;

        /// <summary>
        /// Biggest scale of the line with <see cref="_AutoSize"/> (1 = <see cref="_LineHeight"/>).
        /// </summary>
        [SerializeField, Min(1f)]
        private float _MaxScale = 1.6f;

        /// <summary>
        /// A layout on several lines is only used when the single line would be drawn smaller than this scale.
        /// </summary>
        [SerializeField, Range(0.1f, 1f)]
        private float _MinScaleBeforeWrap = 0.95f;

        /// <summary>
        /// Gain of scale a layout with one more line must bring to be chosen (1.1 = 10 % bigger).
        /// </summary>
        [SerializeField, Min(1f)]
        private float _WrapGain = 1.1f;

        /// <summary>
        /// Writes a long line on several lines (each effect on its own line, then a long effect cut at its "then" arrow).
        /// </summary>
        [SerializeField]
        private bool _WrapEffects = true;

        [Header("Text")]

        /// <summary>
        /// Font of the values ("+2", "1", "-X") and words, Berry Rotunda like on the physical cards.
        /// </summary>
        [SerializeField]
        private TMP_FontAsset _Font = null;

        /// <summary>
        /// Color of the values, symbols and words.
        /// </summary>
        [SerializeField]
        private Color _TextColor = new(0.12f, 0.09f, 0.08f, 1f);

        /// <summary>
        /// Font size of the values, relative to <see cref="_LineHeight"/>.
        /// </summary>
        [SerializeField, Min(0.1f)]
        private float _NumberSize = 0.8f;

        /// <summary>
        /// Font size of the symbols (":"), relative to <see cref="_LineHeight"/>.
        /// </summary>
        [SerializeField, Min(0.1f)]
        private float _SymbolSize = 0.8f;

        /// <summary>
        /// Font size of the words (name of a god), relative to <see cref="_LineHeight"/>.
        /// </summary>
        [SerializeField, Min(0.1f)]
        private float _WordSize = 0.42f;

        /// <summary>
        /// Font size of the value written on a banner, relative to the visible height of the banner.
        /// </summary>
        [SerializeField, Min(0.05f)]
        private float _BannerValueSize = 0.38f;

        /// <summary>
        /// Height of the center of the value written on a banner, relative to the visible part of the banner (0 = bottom).
        /// </summary>
        [SerializeField, Range(0f, 1f)]
        private float _BannerValueHeight = 0.32f;

        private readonly List<Item>              _Items  = new();
        private readonly List<Image>             _Images = new();
        private readonly List<TextMeshProUGUI>   _Texts  = new();
        private readonly List<EffectGlyph>       _Glyphs = new();

        private RectTransform _Rect;
        private Vector2       _LastSize;
        private bool          _Dirty;

        #endregion

        #region Getters

        /// <summary>
        /// True when the view shows at least one element.
        /// </summary>
        public bool HasContent => _Glyphs.Count > 0;

        private RectTransform Rect => _Rect != null ? _Rect : (_Rect = (RectTransform)transform);

        #endregion

        #region Methods

        /// <summary>
        /// Shows the effects of <paramref name="card"/>, nothing when it has none.
        /// </summary>
        public void Display(ICard card)
        {
            Display(card?.Data);
        }

        /// <summary>
        /// Shows the effects of <paramref name="data"/>, nothing when it has none.
        /// </summary>
        public void Display(CardData data)
        {
            Display(data != null ? data.GetGlyphs() : null);
        }

        /// <summary>
        /// Shows the effect line of <paramref name="effect"/> alone.
        /// </summary>
        public void Display(AEffect effect)
        {
            Display(effect != null ? effect.GetGlyphs() : null);
        }

        /// <summary>
        /// Shows <paramref name="glyphs"/>, nothing when it's null or empty.
        /// </summary>
        public void Display(IReadOnlyList<EffectGlyph> glyphs)
        {
            _Glyphs.Clear();

            if (glyphs != null)
                _Glyphs.AddRange(glyphs);
            Rebuild();
        }

        public void Clear()
        {
            Display((IReadOnlyList<EffectGlyph>)null);
        }

        private void Rebuild()
        {
            BuildItems();
            Layout();
        }

        private void BuildItems()
        {
            _Items.Clear();

            int imageIndex = 0;
            int textIndex  = 0;

            foreach (EffectGlyph glyph in _Glyphs) {
                Item item = glyph.Kind switch {
                    EffectGlyphKind.Icon   => CreateIcon(glyph, ref imageIndex),
                    EffectGlyphKind.Banner => CreateBanner(glyph, ref imageIndex, ref textIndex),
                    _                      => CreateText(glyph, ref textIndex)
                };

                if (item != null)
                    _Items.Add(item);
            }

            for (int i = imageIndex; i < _Images.Count; i++)
                _Images[i].gameObject.SetActive(false);
            for (int i = textIndex; i < _Texts.Count; i++)
                _Texts[i].gameObject.SetActive(false);
        }

        private Item CreateIcon(EffectGlyph glyph, ref int imageIndex)
        {
            EffectIconLibrary.Entry entry = EffectIconLibrary.Instance.Get(glyph.Icon);

            if (entry == null || entry.Sprite == null)
                return null;
            Image image = GetImage(imageIndex++);

            image.transform.SetParent(Rect, false);
            image.sprite = entry.Sprite;

            return MeasureIcon(glyph, entry, image.rectTransform);
        }

        private Item CreateBanner(EffectGlyph glyph, ref int imageIndex, ref int textIndex)
        {
            Item item = CreateIcon(glyph, ref imageIndex);

            if (item == null)
                return CreateText(glyph, ref textIndex);
            EffectIconLibrary.Entry entry = EffectIconLibrary.Instance.Get(glyph.Icon);
            TextMeshProUGUI         label = GetText(textIndex++);
            float                   fullH = item.Size.y;

            // -- The value is a child of the banner, placed on the lower part of its visible area.
            label.transform.SetParent(item.Rect, false);
            label.text     = glyph.Text;
            label.fontSize = item.Height * _BannerValueSize;

            RectTransform rect = label.rectTransform;

            rect.anchorMin        = new Vector2(0.5f, 0f);
            rect.anchorMax        = new Vector2(0.5f, 0f);
            rect.pivot            = new Vector2(0.5f, 0.5f);
            rect.sizeDelta        = new Vector2(item.Width, item.Height * _BannerValueSize * 1.4f);
            rect.anchoredPosition = new Vector2(item.Offset.x, (entry.Trim.y + entry.Trim.height * _BannerValueHeight) * fullH);
            rect.localScale       = Vector3.one;

            return item;
        }

        private Item MeasureIcon(EffectGlyph glyph, EffectIconLibrary.Entry entry, RectTransform rect)
        {
            Rect  trim         = entry.Trim.width > 0f && entry.Trim.height > 0f ? entry.Trim : new Rect(0f, 0f, 1f, 1f);
            float visibleH     = entry.Height * _LineHeight;
            float fullH        = visibleH / trim.height;
            float spriteAspect = entry.Sprite.rect.height > 0f ? entry.Sprite.rect.width / entry.Sprite.rect.height : 1f;
            float fullW        = fullH * spriteAspect;

            // -- Center of the visible part, from the center of the sprite.
            Vector2 offset = new(
                (trim.x + trim.width  * 0.5f - 0.5f) * fullW,
                (trim.y + trim.height * 0.5f - 0.5f) * fullH
            );

            return new Item {
                Glyph  = glyph,
                Rect   = rect,
                Width  = fullW * trim.width,
                Height = visibleH,
                Offset = offset,
                Size   = new Vector2(fullW, fullH)
            };
        }

        private Item CreateText(EffectGlyph glyph, ref int textIndex)
        {
            if (string.IsNullOrEmpty(glyph.Text))
                return null;
            TextMeshProUGUI label = GetText(textIndex++);
            float           size  = glyph.Kind switch {
                EffectGlyphKind.Number => _NumberSize,
                EffectGlyphKind.Symbol => _SymbolSize,
                _                      => _WordSize
            } * _LineHeight;

            label.transform.SetParent(Rect, false);
            label.text     = glyph.Text;
            label.fontSize = size;

            Vector2 preferred = label.GetPreferredValues(glyph.Text, float.PositiveInfinity, float.PositiveInfinity);
            float   width     = Mathf.Max(preferred.x, size * 0.2f);

            return new Item {
                Glyph  = glyph,
                Rect   = label.rectTransform,
                Width  = width,
                Height = Mathf.Min(preferred.y, size),
                Offset = Vector2.zero,
                Size   = new Vector2(width, Mathf.Max(preferred.y, size))
            };
        }

        private void Layout()
        {
            _Dirty    = false;
            _LastSize = Rect.rect.size;

            if (_Items.Count == 0)
                return;
            float            available = Mathf.Max(1f, Rect.rect.width);
            List<List<Item>> lines     = ChooseLines(available, out float scale);

            // -- Hide everything, then show the elements of the lines (the "||" removed by the split stay hidden).
            foreach (Item item in _Items)
                item.Rect.gameObject.SetActive(false);
            float   spacing    = _Spacing * _LineHeight;
            float   lineGap    = _LineSpacing * _LineHeight;
            float[] heights    = new float[lines.Count];
            float   totalH     = 0f;

            for (int i = 0; i < lines.Count; i++) {
                heights[i] = LineHeight(lines[i]);
                totalH    += heights[i] + (i > 0 ? lineGap : 0f);
            }

            Vector2 center = Rect.rect.center;
            float   y      = center.y + totalH * scale * 0.5f;

            for (int i = 0; i < lines.Count; i++) {
                List<Item> line  = lines[i];
                float      width = LineWidth(line, spacing);
                float      x     = center.x - width * scale * 0.5f;
                float      lineY = y - heights[i] * scale * 0.5f;

                foreach (Item item in line) {
                    RectTransform rect = item.Rect;

                    rect.gameObject.SetActive(true);
                    rect.anchorMin        = new Vector2(0.5f, 0.5f);
                    rect.anchorMax        = new Vector2(0.5f, 0.5f);
                    rect.pivot            = new Vector2(0.5f, 0.5f);
                    rect.sizeDelta        = item.Size;
                    rect.localScale       = new Vector3(scale, scale, 1f);
                    rect.localRotation    = Quaternion.identity;
                    rect.anchoredPosition = new Vector2(
                        x + item.Width * scale * 0.5f - item.Offset.x * scale,
                        lineY - item.Offset.y * scale
                    ) - center;

                    x += (item.Width + spacing) * scale;
                }
                y -= (heights[i] + lineGap) * scale;
            }
        }

        /// <summary>
        /// The layout drawn the biggest: one line, one line per effect, or those lines cut again at their "then" arrow.
        /// A layout with more lines must be <see cref="_WrapGain"/> times bigger than the one with fewer lines.
        /// </summary>
        private List<List<Item>> ChooseLines(float available, out float scale)
        {
            List<List<Item>> best = SplitLines(false);

            scale = ComputeScale(best, available);
            if (!_WrapEffects || scale >= _MinScaleBeforeWrap)
                return best;
            List<List<List<Item>>> candidates = new();
            List<List<Item>>       byEffect   = SplitLines(true);

            if (byEffect.Count > 1)
                candidates.Add(byEffect);
            candidates.Add(SplitAtThen(best, available));
            if (byEffect.Count > 1)
                candidates.Add(SplitAtThen(byEffect, available));
            candidates.Sort((a, b) => a.Count.CompareTo(b.Count));

            foreach (List<List<Item>> candidate in candidates) {
                if (candidate.Count <= best.Count)
                    continue;
                float candidateScale = ComputeScale(candidate, available);

                if (candidateScale >= scale * _WrapGain) {
                    best  = candidate;
                    scale = candidateScale;
                }
            }
            return best;
        }

        /// <summary>
        /// Copy of <paramref name="lines"/> where each line too wide for <paramref name="available"/> is cut in two at the
        /// "then" arrow that gives the most balanced halves (the arrow ends the first half).
        /// </summary>
        private List<List<Item>> SplitAtThen(List<List<Item>> lines, float available)
        {
            float            spacing = _Spacing * _LineHeight;
            List<List<Item>> result  = new();

            foreach (List<Item> line in lines) {
                float width = LineWidth(line, spacing);
                int   cut   = -1;
                float worst = float.MaxValue;

                if (width > available) {
                    for (int i = 0; i < line.Count - 1; i++) {
                        if (line[i].Glyph.Kind != EffectGlyphKind.Icon || line[i].Glyph.Icon != EffectIcon.Then)
                            continue;
                        float left  = LineWidth(line.GetRange(0, i + 1), spacing);
                        float right = LineWidth(line.GetRange(i + 1, line.Count - i - 1), spacing);
                        float max   = Mathf.Max(left, right);

                        if (max < worst) {
                            worst = max;
                            cut   = i;
                        }
                    }
                }
                if (cut < 0) {
                    result.Add(line);
                    continue;
                }
                result.Add(line.GetRange(0, cut + 1));
                result.Add(line.GetRange(cut + 1, line.Count - cut - 1));
            }
            return result;
        }

        /// <summary>
        /// Lines of the view: one line, or one line per effect when <paramref name="wrap"/> is true (the "||" are removed).
        /// </summary>
        private List<List<Item>> SplitLines(bool wrap)
        {
            List<List<Item>> lines = new() { new List<Item>() };

            foreach (Item item in _Items) {
                bool isOr = item.Glyph.Kind == EffectGlyphKind.Icon && item.Glyph.Icon == EffectIcon.Or;

                if (wrap && isOr) {
                    if (lines[^1].Count > 0)
                        lines.Add(new List<Item>());
                    continue;
                }
                lines[^1].Add(item);
            }
            if (lines[^1].Count == 0 && lines.Count > 1)
                lines.RemoveAt(lines.Count - 1);
            return lines;
        }

        private float ComputeScale(List<List<Item>> lines, float available)
        {
            float spacing   = _Spacing * _LineHeight;
            float lineGap   = _LineSpacing * _LineHeight;
            float maxWidth  = 0f;
            float totalH    = 0f;

            for (int i = 0; i < lines.Count; i++) {
                maxWidth = Mathf.Max(maxWidth, LineWidth(lines[i], spacing));
                totalH  += LineHeight(lines[i]) + (i > 0 ? lineGap : 0f);
            }
            float scale = maxWidth > 0f ? available / maxWidth : 1f;
            float height = Rect.rect.height;

            if (height > 0f && totalH > 0f)
                scale = Mathf.Min(scale, height / totalH);
            return Mathf.Min(_AutoSize ? _MaxScale : 1f, scale);
        }

        private static float LineWidth(List<Item> line, float spacing)
        {
            float width = 0f;

            for (int i = 0; i < line.Count; i++)
                width += line[i].Width + (i > 0 ? spacing : 0f);
            return width;
        }

        private float LineHeight(List<Item> line)
        {
            float height = _LineHeight;

            foreach (Item item in line)
                height = Mathf.Max(height, item.Height);
            return height;
        }

        private Image GetImage(int index)
        {
            while (_Images.Count <= index) {
                GameObject go    = CreateChild($"Icon {_Images.Count}", typeof(Image));
                Image      image = go.GetComponent<Image>();

                image.raycastTarget  = false;
                image.preserveAspect = true;
                _Images.Add(image);
            }
            Image result = _Images[index];

            result.gameObject.SetActive(true);
            result.transform.SetAsLastSibling();

            return result;
        }

        /// <summary>
        /// New child of this view holding <paramref name="graphic"/>, on the layer and in the scene of the view.
        /// </summary>
        private GameObject CreateChild(string childName, System.Type graphic)
        {
            GameObject go = new(childName, typeof(RectTransform), typeof(CanvasRenderer), graphic);

            go.layer = gameObject.layer;

            #if UNITY_EDITOR
            // -- In the editor preview, the card lives in a preview scene: the child is moved there before being parented,
            //    a text parented across scenes keeps no visible geometry.
            if (!Application.isPlaying && go.scene != gameObject.scene && gameObject.scene.IsValid())
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, gameObject.scene);
            #endif
            go.transform.SetParent(Rect, false);

            return go;
        }

        private TextMeshProUGUI GetText(int index)
        {
            while (_Texts.Count <= index) {
                GameObject      go    = CreateChild($"Text {_Texts.Count}", typeof(TextMeshProUGUI));
                TextMeshProUGUI label = go.GetComponent<TextMeshProUGUI>();

                label.raycastTarget     = false;
                label.alignment         = TextAlignmentOptions.Center;
                label.textWrappingMode  = TextWrappingModes.NoWrap;
                label.overflowMode      = TextOverflowModes.Overflow;
                label.richText          = true;
                _Texts.Add(label);
            }
            TextMeshProUGUI result = _Texts[index];

            if (_Font != null)
                result.font = _Font;
            result.color = _TextColor;
            result.gameObject.SetActive(true);
            result.transform.SetAsLastSibling();

            return result;
        }

        #endregion

        #region Unity

        private void OnRectTransformDimensionsChange()
        {
            _Dirty = true;
        }

        private void LateUpdate()
        {
            if (_Dirty && Rect.rect.size != _LastSize)
                Layout();
            _Dirty = false;
        }

        private void OnValidate()
        {
            if (isActiveAndEnabled && _Glyphs.Count > 0)
                _Dirty = true;
        }

        #endregion
    }
}
