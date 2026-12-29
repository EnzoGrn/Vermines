using UnityEngine.EventSystems;
using UnityEngine.UI;
using DG.Tweening;
using UnityEngine;
using TMPro;

namespace Vermines.UI.Courtyard {

    using Text = TMPro.TMP_Text;

    /// <summary>
    /// Text button of the courtyard (buy, cancel): on hover a light and an ornament fade in behind the label
    /// and the label lights up (brighter color + glow), a click squashes the label.
    /// </summary>
    /// <remarks>
    /// The colors of the light and ornament are set in the prefab (gold for buy, red for cancel).
    /// The glow needs a font material with GLOW_ON (Resources/Font/Materials/Oswald Bold SDF - Glow),
    /// otherwise only the color of the label changes. A disabled button gets no hover.
    /// </remarks>
    public class PUI_CourtyardTextButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler {

        #region Attributes

        /// <summary>
        /// The button.
        /// </summary>
        [Header("References")]
        [SerializeField]
        private Button _Button;

        /// <summary>
        /// Light and ornament shown on hover.
        /// </summary>
        [SerializeField]
        private CanvasGroup _Hover;

        /// <summary>
        /// Label, scaled by the animations.
        /// </summary>
        [SerializeField]
        private RectTransform _Label;

        /// <summary>
        /// Text of the label, lit up on hover. Taken on the label when empty.
        /// </summary>
        [SerializeField]
        private Text _Text;

        /// <summary>
        /// Scale of the label while hovered.
        /// </summary>
        [Header("Animation")]
        [SerializeField]
        private float _HoverScale = 1.06f;

        /// <summary>
        /// Scale of the label while pressed.
        /// </summary>
        [SerializeField]
        private float _PressScale = 0.94f;

        /// <summary>
        /// Duration of the tweens.
        /// </summary>
        [SerializeField]
        private float _Duration = 0.14f;

        /// <summary>
        /// How much the label color goes toward white while hovered (0 = unchanged, 1 = white).
        /// </summary>
        [Header("Highlight")]
        [SerializeField, Range(0f, 1f)]
        private float _Brighten = 0.45f;

        /// <summary>
        /// Glow power of the label while hovered.
        /// </summary>
        [SerializeField, Range(0f, 1f)]
        private float _GlowPower = 0.85f;

        /// <summary>
        /// Glow size of the label.
        /// </summary>
        [SerializeField, Range(0f, 1f)]
        private float _GlowOuter = 0.6f;

        /// <summary>
        /// Alpha of the glow (its color is the label color).
        /// </summary>
        [SerializeField, Range(0f, 1f)]
        private float _GlowAlpha = 0.85f;

        private Material _Material;

        private Color _BaseColor;

        private Color _LastColor;

        private float _Highlight;

        private Tween _HighlightTween;

        private bool _Hovered;

        private bool _Pressed;

        #endregion

        #region Unity Methods

        private void Awake()
        {
            SetupHighlight();
            Apply(true);
        }

        private void OnDisable()
        {
            _Hovered = false;
            _Pressed = false;

            Apply(true);
        }

        private void Update()
        {
            // The button can be disabled while hovered (the player spends their eloquence elsewhere).
            if (_Hovered && !IsInteractable() && _Hover != null && _Hover.alpha > 0f && !DOTween.IsTweening(_Hover))
                Apply(false);
        }

        private void OnDestroy()
        {
            if (_Hover != null)
                _Hover.DOKill(false);
            if (_Label != null)
                _Label.DOKill(false);
            _HighlightTween?.Kill(false);

            if (_Material != null)
                Destroy(_Material);
        }

        #endregion

        #region Methods

        private void Apply(bool instant)
        {
            bool  active = _Hovered && IsInteractable();
            float scale  = _Pressed && active ? _PressScale : (active ? _HoverScale : 1f);
            float alpha  = active ? 1f : 0f;

            if (_Hover != null) {
                _Hover.DOKill(false);

                if (instant)
                    _Hover.alpha = alpha;
                else
                    _Hover.DOFade(alpha, _Duration).SetUpdate(true).SetLink(gameObject);
            }
            if (_Label != null) {
                _Label.DOKill(false);

                if (instant)
                    _Label.localScale = Vector3.one * scale;
                else
                    _Label.DOScale(scale, _Duration).SetEase(_Pressed ? Ease.OutQuad : Ease.OutBack).SetUpdate(true).SetLink(gameObject);
            }
            _HighlightTween?.Kill(false);

            if (instant)
                SetHighlight(alpha);
            else
                _HighlightTween = DOTween.To(() => _Highlight, SetHighlight, alpha, _Duration).SetUpdate(true).SetLink(gameObject);
        }

        /// <summary>
        /// Gives the label its own material, so its glow can be animated without touching the other texts.
        /// </summary>
        private void SetupHighlight()
        {
            if (_Text == null && _Label != null)
                _Text = _Label.GetComponent<Text>();
            if (_Text == null)
                return;
            _BaseColor = _Text.color;
            _LastColor = _BaseColor;
            _Material  = _Text.fontMaterial;

            if (_Material == null || !_Material.HasProperty(ShaderUtilities.ID_GlowPower))
                return;
            Color glow = _BaseColor;

            glow.a = _GlowAlpha;

            _Material.EnableKeyword(ShaderUtilities.Keyword_Glow);
            _Material.SetColor(ShaderUtilities.ID_GlowColor, glow);
            _Material.SetFloat(ShaderUtilities.ID_GlowOuter, _GlowOuter);
            _Material.SetFloat(ShaderUtilities.ID_GlowPower, 0f);

            ShaderUtilities.UpdateShaderRatios(_Material);

            _Text.UpdateMeshPadding();
        }

        /// <summary>
        /// Lights the label up, from 0 (rest) to 1 (hovered).
        /// </summary>
        private void SetHighlight(float value)
        {
            _Highlight = value;

            if (_Text == null)
                return;
            // The color was changed elsewhere (e.g. the buy label greyed out): it becomes the rest color.
            if (_Text.color != _LastColor)
                _BaseColor = _Text.color;
            _LastColor  = Color.Lerp(_BaseColor, Color.Lerp(_BaseColor, Color.white, _Brighten), value);
            _Text.color = _LastColor;

            if (_Material != null && _Material.HasProperty(ShaderUtilities.ID_GlowPower))
                _Material.SetFloat(ShaderUtilities.ID_GlowPower, _GlowPower * value);
        }

        private bool IsInteractable()
        {
            return _Button == null || _Button.IsInteractable();
        }

        #endregion

        #region Pointer Events

        public void OnPointerEnter(PointerEventData eventData)
        {
            _Hovered = true;

            Apply(false);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _Hovered = false;
            _Pressed = false;

            Apply(false);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _Pressed = true;

            Apply(false);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _Pressed = false;

            Apply(false);
        }

        #endregion
    }
}
