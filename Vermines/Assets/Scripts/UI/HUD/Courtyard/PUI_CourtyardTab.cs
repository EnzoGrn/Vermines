using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine;
using DG.Tweening;

namespace Vermines.UI.Courtyard {

    /// <summary>
    /// Tab of a courtyard row, stuck to the left strap of the board.
    /// The open tab is bigger, hovering grows it a little and a click squashes it, its colors never change.
    /// </summary>
    /// <remarks>
    /// The root is the static hit area (and the button), only <see cref="_Visual"/> moves:
    /// give it a pivot on its right side so it grows out of the board.
    /// </remarks>
    public class PUI_CourtyardTab : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler {

        #region Attributes

        /// <summary>
        /// Button of the tab.
        /// </summary>
        [Header("References")]
        [SerializeField]
        private Button _Button;

        /// <summary>
        /// Image and label of the tab, scaled by the animations.
        /// </summary>
        [SerializeField]
        private RectTransform _Visual;

        /// <summary>
        /// Scale of the tab of the open row.
        /// </summary>
        [Header("Animation")]
        [SerializeField]
        private float _OpenScale = 1.12f;

        /// <summary>
        /// Extra scale while hovered.
        /// </summary>
        [SerializeField]
        private float _HoverScale = 0.05f;

        /// <summary>
        /// Scale while pressed, relative to the current one.
        /// </summary>
        [SerializeField]
        private float _PressScale = 0.92f;

        /// <summary>
        /// Angle of the small wiggle played when the pointer enters.
        /// </summary>
        [SerializeField]
        private float _WiggleAngle = 2.5f;

        /// <summary>
        /// Duration of the tweens.
        /// </summary>
        [SerializeField]
        private float _Duration = 0.16f;

        /// <summary>
        /// The button of the tab.
        /// </summary>
        public Button Button => _Button;

        /// <summary>
        /// True when the tab is the one of the open row.
        /// </summary>
        public bool IsOpen { get; private set; }

        private bool _Hovered;

        private bool _Pressed;

        private Tween _Wiggle;

        #endregion

        #region Unity Methods

        private void OnDisable()
        {
            _Hovered = false;
            _Pressed = false;

            Apply(true);
        }

        private void OnDestroy()
        {
            Kill();
        }

        #endregion

        #region Methods

        /// <summary>
        /// Shows the tab as the one of the open row (bigger, drawn in front).
        /// </summary>
        public void SetOpen(bool open, bool instant = false)
        {
            IsOpen = open;

            if (open)
                transform.SetAsLastSibling();
            Apply(instant);
        }

        private void Apply(bool instant)
        {
            if (_Visual == null)
                return;
            float scale = IsOpen ? _OpenScale : 1f;

            if (_Hovered && IsInteractable())
                scale += _HoverScale;
            if (_Pressed)
                scale *= _PressScale;
            _Visual.DOKill(false);

            if (instant) {
                _Visual.localScale    = Vector3.one * scale;
                _Visual.localRotation = Quaternion.identity;
            } else {
                _Visual.DOScale(scale, _Duration).SetEase(_Pressed ? Ease.OutQuad : Ease.OutBack).SetUpdate(true).SetLink(gameObject);

                if (!_Hovered)
                    _Visual.DOLocalRotate(Vector3.zero, _Duration).SetUpdate(true).SetLink(gameObject);
            }
        }

        private bool IsInteractable()
        {
            return _Button == null || _Button.IsInteractable();
        }

        private void Kill()
        {
            _Wiggle?.Kill();
            _Wiggle = null;

            if (_Visual != null)
                _Visual.DOKill(false);
        }

        #endregion

        #region Pointer Events

        public void OnPointerEnter(PointerEventData eventData)
        {
            _Hovered = true;

            Apply(false);

            if (_Visual == null || _WiggleAngle <= 0f || !IsInteractable())
                return;
            _Wiggle?.Kill();
            _Visual.localRotation = Quaternion.identity;
            _Wiggle = _Visual.DOPunchRotation(new Vector3(0f, 0f, _WiggleAngle), 0.4f, 6, 0.5f).SetUpdate(true).SetLink(gameObject);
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
