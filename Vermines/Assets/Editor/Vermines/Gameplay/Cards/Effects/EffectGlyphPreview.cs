﻿using System.Collections.Generic;
using UnityEngine.UI;
using UnityEditor;
using UnityEngine;
using TMPro;

namespace Vermines.Editor.Gameplay.Cards.Effect {

    using Vermines.CardSystem.Data.Effect;
    using Vermines.CardSystem.Enumerations;
    using Vermines.CardSystem.Data;
    using Vermines.UI.Utils;
    using Vermines.UI.Card;

    /// <summary>
    /// Draws an effect or a whole card in an inspector exactly like in game: the real Card prefab
    /// (Resources/Prefabs/UI/HUD/Card) is instantiated in a preview scene and rendered by a camera,
    /// so the icons, the font and the layout are those of <see cref="CardEffectView"/>.
    /// The whole card preview also shows what the prefab doesn't show yet, on its own instance only (the game is untouched):
    /// the type banner at the top left, the souls banner for a partisan only, the recycle gain of an item,
    /// no cost for a card that can't be bought (no exemplar in the shop), and a character sized like on the physical cards.
    /// </summary>
    public static class EffectGlyphPreview {

        #region Constants

        /// <summary>
        /// Path of the card prefab, in Resources.
        /// </summary>
        private const string CardPrefabPath = "Prefabs/UI/HUD/Card";

        /// <summary>
        /// Name of the text effect description under the lower part of the card, hidden when the icons are shown.
        /// </summary>
        private const string EffectTextName = "ScrollView";

        /// <summary>
        /// Name of the banner holding the card name, under the lower part of the card.
        /// </summary>
        private const string NameBannerName = "NameBanner";

        /// <summary>
        /// Name of the level badge, under the lower part of the card.
        /// </summary>
        private const string LevelName = "Level";

        /// <summary>
        /// Margin around the framed area, relative to its size.
        /// </summary>
        private const float Margin = 0.04f;

        /// <summary>
        /// Scale and position of the character in the card preview (its sprite fills 91 % of its height).
        /// </summary>
        private const float   CharacterScale    = 0.47f;
        private static readonly Vector2 CharacterPosition = new(0f, 8f);

        /// <summary>
        /// Scale of the icon of the type banner, its sprite is the family (or item) symbol.
        /// </summary>
        private const float TypeIconScale = 0.5f;

        /// <summary>
        /// Recycle gain: font size relative to the souls value, icon size relative to that font, gap between them.
        /// </summary>
        private const float RecycleTextScale = 0.7f;
        private const float RecycleIconScale = 0.9f;
        private const float RecycleIconGap   = 0.08f;

        /// <summary>
        /// Recycle symbol, in Resources.
        /// </summary>
        private const string RecycleIconPath = "Sprites/UI/Effects/Replace";

        /// <summary>
        /// Texts (and icons) the effect line of the preview creates in advance.
        /// </summary>
        private const int PrewarmCount = 48;

        /// <summary>
        /// Vertex channels read by the TextMeshPro shaders (TexCoord1, Normal, Tangent), set on the preview canvas.
        /// </summary>
        private const AdditionalCanvasShaderChannels TextShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;

        #endregion

        #region Attributes

        private static PreviewRenderUtility _Preview;
        private static GameObject           _Canvas;
        private static GameObject           _Card;
        private static CardDisplay          _Display;
        private static CardEffectView       _View;
        private static RectTransform        _LowerPart;

        // -- Parts of the card preview (found or created on the preview instance)
        private static RectTransform        _Values;
        private static Vector2              _ValuesPosition;
        private static GameObject           _EloquenceBanner;
        private static GameObject           _SoulsBanner;
        private static Image                _SoulsIcon;
        private static Sprite               _SoulsSprite;
        private static TextMeshProUGUI      _SoulsValue;
        private static float                _SoulsFontSize;
        private static Image                _RecycleEloquence;
        private static Image                _TypeIcon;
        private static RectTransform        _Character;
        private static Image                _CharacterImage;
        private static Image                _Background;

        #endregion

        #region Methods

        /// <summary>
        /// Draws the lower part of a card (the parchment) holding <paramref name="glyphs"/>, as an effect line in game.
        /// </summary>
        public static void Draw(IReadOnlyList<EffectGlyph> glyphs, float height = 110f)
        {
            Rect rect = ReserveRect(height, 100f / 44.78f);

            if (Event.current.type != EventType.Repaint)
                return;
            if (!Prepare()) {
                DrawUnavailable(rect);
                return;
            }
            ShowCardParts(false);
            _View.gameObject.SetActive(true);
            _View.Display(glyphs);
            Render(rect, _LowerPart);
        }

        /// <summary>
        /// Draws the whole card <paramref name="data"/>, as CardDisplay shows it in game, with the banners of the physical cards.
        /// </summary>
        /// <param name="character">Character to show instead of the one of the card (family cards).</param>
        /// <param name="family">Family to show instead of the one of the card (family cards).</param>
        public static void DrawCard(CardData data, Sprite character = null, CardFamily? family = null, float height = 320f)
        {
            Rect rect = ReserveRect(height, 74.51f / 100f);

            if (Event.current.type != EventType.Repaint || data == null)
                return;
            if (!Prepare() || !PrepareCardParts()) {
                DrawUnavailable(rect);
                return;
            }
            CardFamily shownFamily = family ?? data.Family;

            ShowCardParts(true);

            // -- A family card has no sprite of its own: CardDisplay would log an error at each repaint.
            bool logs = Debug.unityLogger.logEnabled;

            Debug.unityLogger.logEnabled = false;
            try {
                _Display.DisplayData(data);
            } finally {
                Debug.unityLogger.logEnabled = logs;
            }
            if (character != null)
                _CharacterImage.sprite = character;
            if (family.HasValue && _Background != null)
                _Background.sprite = UISpriteLoader.GetDefaultSprite(data.Type, shownFamily, "Background");
            ApplyCardLook(data, shownFamily);
            Render(rect, (RectTransform)_Card.transform);
        }

        /// <summary>
        /// Destroys the preview scene (done before each domain reload).
        /// </summary>
        public static void Cleanup()
        {
            if (_Preview != null)
                _Preview.Cleanup();
            _Preview   = null;
            _Canvas    = null;
            _Card      = null;
            _Display   = null;
            _View      = null;
            _LowerPart = null;

            _Values           = null;
            _EloquenceBanner  = null;
            _SoulsBanner      = null;
            _SoulsIcon        = null;
            _SoulsSprite      = null;
            _SoulsValue       = null;
            _RecycleEloquence = null;
            _TypeIcon         = null;
            _Character        = null;
            _CharacterImage   = null;
            _Background       = null;
        }

        private static Rect ReserveRect(float height, float aspect)
        {
            Rect  area  = GUILayoutUtility.GetRect(10f, height, GUILayout.ExpandWidth(true));
            float width = Mathf.Min(area.width, height * aspect);

            return new Rect(area.x + (area.width - width) * 0.5f, area.y, width, width / aspect);
        }

        /// <summary>
        /// Creates the preview scene with a world space canvas holding an instance of the card prefab.
        /// </summary>
        private static bool Prepare()
        {
            if (_Preview != null && _Card != null && _View != null)
                return true;
            Cleanup();

            GameObject prefab = Resources.Load<GameObject>(CardPrefabPath);

            if (prefab == null)
                return false;
            _Preview = new PreviewRenderUtility();
            AssemblyReloadEvents.beforeAssemblyReload -= Cleanup;
            AssemblyReloadEvents.beforeAssemblyReload += Cleanup;

            _Canvas = new GameObject("Effect Preview Canvas", typeof(RectTransform), typeof(Canvas));
            _Canvas.hideFlags = HideFlags.HideAndDontSave;

            Canvas canvas = _Canvas.GetComponent<Canvas>();

            canvas.renderMode               = RenderMode.WorldSpace;
            canvas.worldCamera              = _Preview.camera;
            canvas.additionalShaderChannels = TextShaderChannels;

            // -- The card is created before the canvas goes to the preview scene: TextMeshPro only sets itself up (Awake)
            //    in an open scene, a text created in the preview scene stays without geometry.
            _Card      = Object.Instantiate(prefab, _Canvas.transform, false);
            _Display   = _Card.GetComponentInChildren<CardDisplay>(true);
            _View      = _Card.GetComponentInChildren<CardEffectView>(true);
            _LowerPart = _View != null ? _View.transform.parent as RectTransform : null;

            // -- Same for the texts and icons of the effect line, created by the view and reused afterwards:
            //    a text it creates once the card is in the preview scene is not drawn.
            if (_View != null) {
                _View.Display(PrewarmGlyphs());
                _View.Clear();
            }
            foreach (Transform child in _Card.GetComponentsInChildren<Transform>(true))
                child.gameObject.hideFlags = HideFlags.HideAndDontSave;
            _Preview.AddSingleGO(_Canvas);
            if (_Display == null || _View == null || _LowerPart == null) {
                Cleanup();
                return false;
            }
            Camera camera = _Preview.camera;

            camera.orthographic    = true;
            camera.clearFlags      = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.cullingMask     = ~0;
            camera.nearClipPlane   = 0.01f;
            camera.farClipPlane    = 1000f;

            return true;
        }

        /// <summary>
        /// Enough texts and icons for the longest effect lines, created by the view before the card leaves the open scene.
        /// </summary>
        private static List<EffectGlyph> PrewarmGlyphs()
        {
            List<EffectGlyph> glyphs = new();

            for (int i = 0; i < PrewarmCount; i++) {
                glyphs.Add(EffectGlyph.FromNumber("0"));
                glyphs.Add(EffectGlyph.FromIcon(EffectIcon.Eloquence));
            }
            return glyphs;
        }

        /// <summary>
        /// Finds the banners and the character on the preview instance, and creates the type banner and the recycle icon.
        /// </summary>
        private static bool PrepareCardParts()
        {
            if (_Values != null)
                return true;
            Transform root = _Card.transform;

            _Values         = Find(root, "Values") as RectTransform;
            _Character      = Find(root, "Character") as RectTransform;
            _Background     = Find(root, "Background")?.GetComponent<Image>();
            _CharacterImage = _Character != null ? _Character.GetComponent<Image>() : null;

            Transform eloquence = _Values != null ? _Values.Find("Eloquence") : null;
            Transform souls     = _Values != null ? _Values.Find("Souls") : null;

            if (_Values == null || _Character == null || _CharacterImage == null || eloquence == null || souls == null) {
                _Values = null;
                return false;
            }
            _ValuesPosition  = _Values.anchoredPosition;
            _EloquenceBanner = eloquence.gameObject;
            _SoulsBanner     = souls.gameObject;
            _SoulsIcon       = Find(souls, "Icon")?.GetComponent<Image>();
            _SoulsValue      = souls.GetComponentInChildren<TextMeshProUGUI>(true);
            _SoulsSprite     = _SoulsIcon != null ? _SoulsIcon.sprite : null;
            _SoulsFontSize   = _SoulsValue != null ? _SoulsValue.fontSize : 0f;

            Image eloquenceIcon = Find(eloquence, "Icon")?.GetComponent<Image>();

            // -- Type banner: a copy of the cost banner at the top left, its value hidden.
            GameObject    typeBanner = Object.Instantiate(_EloquenceBanner, root, false);
            RectTransform typeRect   = (RectTransform)typeBanner.transform;

            typeBanner.name      = "TypeBanner (preview)";
            typeRect.anchorMin   = new Vector2(0f, 1f);
            typeRect.anchorMax   = new Vector2(0f, 1f);
            typeRect.pivot       = new Vector2(0f, 1f);
            typeRect.localScale  = _Values.localScale;
            typeRect.SetSiblingIndex(_Values.GetSiblingIndex() + 1);

            foreach (TextMeshProUGUI label in typeBanner.GetComponentsInChildren<TextMeshProUGUI>(true))
                label.gameObject.SetActive(false);
            _TypeIcon = Find(typeBanner.transform, "Icon")?.GetComponent<Image>();
            if (_TypeIcon != null) {
                _TypeIcon.preserveAspect       = true;
                _TypeIcon.transform.localScale = Vector3.one * TypeIconScale;
            }

            // -- Eloquence icon written after the recycle gain ("+4 [Eloquence]").
            if (_SoulsValue != null) {
                GameObject go = new("RecycleEloquence (preview)", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));

                go.layer = _SoulsValue.gameObject.layer;
                go.transform.SetParent(_SoulsValue.transform, false);
                _RecycleEloquence                = go.GetComponent<Image>();
                _RecycleEloquence.sprite         = eloquenceIcon != null ? eloquenceIcon.sprite : null;
                _RecycleEloquence.preserveAspect = true;
                _RecycleEloquence.raycastTarget  = false;
            }

            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                child.gameObject.hideFlags = HideFlags.HideAndDontSave;
            return true;
        }

        /// <summary>
        /// Banners and character of the physical cards, applied on the preview instance after CardDisplay.
        /// </summary>
        private static void ApplyCardLook(CardData data, CardFamily family)
        {
            bool recyclable = data.Type == CardType.Tools && data.CanBeRecycled();

            _EloquenceBanner.SetActive(data.Exemplars > 0);
            _SoulsBanner.SetActive(data.Type == CardType.Partisan || recyclable);

            // -- The banners stay in the top right corner when one is hidden, at the same place when both are shown.
            if (_Values.TryGetComponent(out HorizontalLayoutGroup layout)) {
                RectTransform eloquence = (RectTransform)_EloquenceBanner.transform;
                RectTransform souls     = (RectTransform)_SoulsBanner.transform;
                float         content   = eloquence.rect.width + souls.rect.width + layout.spacing;
                float         shift     = (_Values.rect.width - content) * _Values.localScale.x;

                layout.childAlignment     = TextAnchor.UpperRight;
                _Values.anchoredPosition  = _ValuesPosition - new Vector2(shift, 0f);
                LayoutRebuilder.ForceRebuildLayoutImmediate(_Values);
            }

            // -- Type banner, mirrored on the left.
            Transform typeBanner = _TypeIcon != null ? _TypeIcon.transform.parent.parent : null;

            if (typeBanner is RectTransform typeRect)
                typeRect.anchoredPosition = new Vector2(-_Values.anchoredPosition.x, _Values.anchoredPosition.y);
            if (_TypeIcon != null) {
                string folder = data.Type switch {
                    CardType.Tools     => "Tools",
                    CardType.Equipment => "Equipment",
                    _                  => family == CardFamily.None ? "Bee" : family.ToString()
                };

                _TypeIcon.sprite  = Resources.Load<Sprite>($"Sprites/Card/{folder}/Icon");
                _TypeIcon.enabled = _TypeIcon.sprite != null;
            }

            // -- Souls, or the recycle gain of an item.
            if (_SoulsIcon != null)
                _SoulsIcon.sprite = recyclable ? Resources.Load<Sprite>(RecycleIconPath) : _SoulsSprite;
            if (_SoulsValue != null) {
                _SoulsValue.margin   = Vector4.zero;
                _SoulsValue.fontSize = recyclable ? _SoulsFontSize * RecycleTextScale : _SoulsFontSize;

                if (recyclable)
                    _SoulsValue.text = $"+{data.RecycleEloquence}";
            }
            if (_RecycleEloquence != null) {
                _RecycleEloquence.gameObject.SetActive(recyclable);

                if (recyclable) {
                    float         size  = _SoulsValue.fontSize * RecycleIconScale;
                    float         gap   = _SoulsValue.fontSize * RecycleIconGap;
                    float         width = _SoulsValue.GetPreferredValues(_SoulsValue.text).x;
                    RectTransform icon  = _RecycleEloquence.rectTransform;

                    // -- The text area grows on the left by the icon, the icon is placed right after the text.
                    _SoulsValue.margin    = new Vector4(-(size + gap), 0f, 0f, 0f);
                    icon.anchorMin        = new Vector2(0.5f, 0.5f);
                    icon.anchorMax        = new Vector2(0.5f, 0.5f);
                    icon.pivot            = new Vector2(0f, 0.5f);
                    icon.sizeDelta        = new Vector2(size, size);
                    icon.anchoredPosition = new Vector2(width * 0.5f + gap - (size + gap) * 0.5f, 0f);
                }
            }

            // -- Character sized like on the physical cards.
            _Character.localScale       = Vector3.one * CharacterScale;
            _Character.anchoredPosition = CharacterPosition;
        }

        /// <summary>
        /// First child named <paramref name="name"/> under <paramref name="root"/>, at any depth.
        /// </summary>
        private static Transform Find(Transform root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) {
                if (child != root && child.name == name)
                    return child;
            }
            return null;
        }

        /// <summary>
        /// Shows the name and level for a whole card, hides them for an effect alone; the text description stays hidden.
        /// </summary>
        private static void ShowCardParts(bool card)
        {
            foreach (Transform child in _LowerPart) {
                if (child == _View.transform)
                    continue;
                if (child.name == EffectTextName)
                    child.gameObject.SetActive(false);
                else if (child.name == NameBannerName || child.name == LevelName)
                    child.gameObject.SetActive(card);
            }
        }

        /// <summary>
        /// Renders the preview camera framed on <paramref name="target"/> into <paramref name="rect"/>.
        /// </summary>
        private static void Render(Rect rect, RectTransform target)
        {
            Canvas.ForceUpdateCanvases();
            UpdateTexts();
            Canvas.ForceUpdateCanvases();

            Vector3[] corners = new Vector3[4];

            target.GetWorldCorners(corners);

            Vector3 center = (corners[0] + corners[2]) * 0.5f;
            float   width  = Vector3.Distance(corners[0], corners[3]);
            float   height = Vector3.Distance(corners[0], corners[1]);
            float   aspect = rect.height > 0f ? rect.width / rect.height : 1f;
            Camera  camera = _Preview.camera;

            camera.transform.SetPositionAndRotation(center - _Canvas.transform.forward * 100f, _Canvas.transform.rotation);
            camera.orthographicSize = Mathf.Max(height * 0.5f, width * 0.5f / aspect) * (1f + Margin);

            _Preview.BeginPreview(rect, GUIStyle.none);
            camera.Render();
            _Preview.EndAndDrawPreview(rect);
        }

        /// <summary>
        /// Builds the geometry of every shown text now: in a preview scene TextMeshPro may wait for a frame that never comes.
        /// </summary>
        private static void UpdateTexts()
        {
            foreach (TMP_Text text in _Canvas.GetComponentsInChildren<TMP_Text>(false)) {
                if (!text.isActiveAndEnabled || string.IsNullOrEmpty(text.text))
                    continue;

                // -- The card is clipped by the Mask of its root: drawn in the preview, the texts of the effect line fail
                //    its stencil test (the icons pass it). The preview card is drawn whole anyway, so its texts skip the mask.
                if (text.maskable)
                    text.maskable = false;
                text.ForceMeshUpdate(true, true);
            }
        }

        private static void DrawUnavailable(Rect rect)
        {
            EditorGUI.HelpBox(rect, $"Preview unavailable: the card prefab Resources/{CardPrefabPath} (with a CardEffectView) was not found.", MessageType.Warning);
        }

        #endregion
    }
}
