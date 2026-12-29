using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine;
using DG.Tweening;
using System;

namespace Vermines.UI.Courtyard {

    using Vermines.CardSystem.Elements;
    using Vermines.CardSystem.Data;
    using Vermines.UI.Utils;

    using Text = TMPro.TMP_Text;

    /// <summary>
    /// One slot of a courtyard row: the visible partisan drawn as a pennant (family background + character),
    /// its cost, and the cards it covers peeking out behind it.
    /// </summary>
    /// <remarks>
    /// The root keeps a static hit area (transparent image) so the hover animation of <see cref="_Content"/>
    /// never makes the pointer leave and re-enter the slot.
    /// </remarks>
    public class PUI_CourtyardBanner : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler {

        #region Types

        /// <summary>
        /// One covered card drawn behind the visible pennant.
        /// </summary>
        [Serializable]
        public class CoveredLayer {

            /// <summary>
            /// Root of the layer, hidden when the slot covers fewer cards.
            /// </summary>
            public GameObject Root;

            /// <summary>
            /// Family background of the covered card.
            /// </summary>
            public Image Background;

            /// <summary>
            /// Character of the covered card.
            /// </summary>
            public Image Character;
        }

        #endregion

        #region Attributes

        /// <summary>
        /// Part of the pennant animated by the hover, the selection and the arrival (pivot at the top, like a hung pennant).
        /// </summary>
        [Header("References")]
        [SerializeField]
        private RectTransform _Content;

        /// <summary>
        /// Fades the content in when a card arrives.
        /// </summary>
        [SerializeField]
        private CanvasGroup _ContentGroup;

        /// <summary>
        /// Family background of the visible card.
        /// </summary>
        [SerializeField]
        private Image _Background;

        /// <summary>
        /// Character of the visible card.
        /// </summary>
        [SerializeField]
        private Image _Character;

        /// <summary>
        /// Dark frame of a common pennant (row I).
        /// </summary>
        [SerializeField]
        private Image _Frame;

        /// <summary>
        /// Golden frame of a noble pennant (row II).
        /// </summary>
        [SerializeField]
        private Image _NobleFrame;

        /// <summary>
        /// Soft glow behind the pennant, shown on hover and selection.
        /// </summary>
        [SerializeField]
        private Image _Glow;

        /// <summary>
        /// Cards covered by the visible one, nearest first.
        /// </summary>
        [SerializeField]
        private List<CoveredLayer> _CoveredLayers = new();

        /// <summary>
        /// Shown instead of the pennant when the slot has no card.
        /// </summary>
        [SerializeField]
        private GameObject _EmptySlot;

        /// <summary>
        /// Number of cards in the slot ("x2"), hidden when it holds a single card.
        /// </summary>
        [SerializeField]
        private GameObject _StackRoot;

        /// <summary>
        /// Text of <see cref="_StackRoot"/>.
        /// </summary>
        [SerializeField]
        private Text _StackText;

        /// <summary>
        /// Cost badge.
        /// </summary>
        [Header("Cost")]
        [SerializeField]
        private GameObject _CostRoot;

        /// <summary>
        /// Current cost of the card.
        /// </summary>
        [SerializeField]
        private Text _CostText;

        /// <summary>
        /// Printed cost, struck through, shown only when a reduction applies.
        /// </summary>
        [SerializeField]
        private Text _BaseCostText;

        /// <summary>
        /// Color of a cost the player can pay.
        /// </summary>
        [SerializeField]
        private Color _CostColor = Color.white;

        /// <summary>
        /// Color of a reduced cost.
        /// </summary>
        [SerializeField]
        private Color _ReducedCostColor = new(1f, 0.82f, 0.36f, 1f);

        /// <summary>
        /// Color of a cost the player can't pay.
        /// </summary>
        [SerializeField]
        private Color _TooExpensiveColor = new(0.93f, 0.33f, 0.27f, 1f);

        /// <summary>
        /// Text format of the stack count, {0} = cards in the slot.
        /// </summary>
        [SerializeField]
        private string _StackFormat = "x{0}";

        /// <summary>
        /// Tint of the art of a card the player can't afford.
        /// </summary>
        [Header("Look")]
        [SerializeField]
        private Color _UnaffordableTint = new(0.62f, 0.62f, 0.62f, 1f);

        /// <summary>
        /// Tint of the covered cards.
        /// </summary>
        [SerializeField]
        private Color _CoveredTint = new(0.42f, 0.38f, 0.36f, 1f);

        /// <summary>
        /// Glow color of a common pennant.
        /// </summary>
        [SerializeField]
        private Color _GlowColor = new(1f, 0.93f, 0.78f, 1f);

        /// <summary>
        /// Glow color of a noble pennant.
        /// </summary>
        [SerializeField]
        private Color _NobleGlowColor = new(1f, 0.78f, 0.3f, 1f);

        /// <summary>
        /// Glow opacity while hovered.
        /// </summary>
        [SerializeField, Range(0f, 1f)]
        private float _HoverGlow = 0.55f;

        /// <summary>
        /// Glow opacity while selected.
        /// </summary>
        [SerializeField, Range(0f, 1f)]
        private float _SelectedGlow = 1f;

        /// <summary>
        /// Scale of the pennant while hovered or selected.
        /// </summary>
        [Header("Animation")]
        [SerializeField]
        private float _HoverScale = 1.06f;

        /// <summary>
        /// Pixels the pennant rises while hovered or selected.
        /// </summary>
        [SerializeField]
        private float _HoverLift = 12f;

        /// <summary>
        /// Angle of the small swing played when the pointer enters (the pennant hangs from its top).
        /// </summary>
        [SerializeField]
        private float _SwingAngle = 3f;

        /// <summary>
        /// Duration of the hover and selection tweens.
        /// </summary>
        [SerializeField]
        private float _HoverDuration = 0.18f;

        /// <summary>
        /// Height the pennant drops from when a card arrives.
        /// </summary>
        [SerializeField]
        private float _ArrivalDrop = 140f;

        /// <summary>
        /// Duration of the fall of the arrival.
        /// </summary>
        [SerializeField]
        private float _ArrivalDuration = 0.5f;

        /// <summary>
        /// Scale of the pennant when its fall starts (it grows to its size while falling).
        /// </summary>
        [SerializeField]
        private float _ArrivalScale = 0.8f;

        /// <summary>
        /// Alpha of the light flash when the pennant lands.
        /// </summary>
        [SerializeField, Range(0f, 1f)]
        private float _ArrivalFlash = 1f;

        /// <summary>
        /// Duration of the light flash and of the bounce played when the pennant lands.
        /// </summary>
        [SerializeField]
        private float _ArrivalLandDuration = 0.6f;

        /// <summary>
        /// Raised when the slot is clicked.
        /// </summary>
        public event Action<PUI_CourtyardBanner> Clicked;

        /// <summary>
        /// Raised when the pointer enters (true) or leaves (false) the slot.
        /// </summary>
        public event Action<PUI_CourtyardBanner, bool> Hovered;

        /// <summary>
        /// Level of the row (1 or 2).
        /// </summary>
        public int Level { get; private set; } = 1;

        /// <summary>
        /// Index of the slot in its row.
        /// </summary>
        public int Slot { get; private set; }

        /// <summary>
        /// The visible card, null for an empty slot.
        /// </summary>
        public ICard Card { get; private set; }

        /// <summary>
        /// Number of cards under the visible one.
        /// </summary>
        public int CoveredCount { get; private set; }

        /// <summary>
        /// True when the player can pay the visible card.
        /// </summary>
        public bool IsAffordable { get; private set; } = true;

        /// <summary>
        /// True while the slot is the selected one.
        /// </summary>
        public bool IsSelected { get; private set; }

        /// <summary>
        /// True while the pointer is over the slot.
        /// </summary>
        public bool IsHovered { get; private set; }

        private Vector2 _RestPosition;

        private bool _RestSaved;

        private Sequence _Arrival;

        private Vector3 _CostScale = Vector3.one;

        private Tween _SwingTween;

        #endregion

        #region Unity Methods

        private void Awake()
        {
            if (_CostRoot != null)
                _CostScale = _CostRoot.transform.localScale;
            SaveRestPosition();
            SetGlow(0f, true);
        }

        private void OnDisable()
        {
            IsHovered = false;

            KillTweens();
            ApplyRest(true);
        }

        private void OnDestroy()
        {
            KillTweens();
        }

        #endregion

        #region Methods

        /// <summary>
        /// Shows a slot of a row.
        /// </summary>
        /// <param name="level">Level of the row (1 or 2).</param>
        /// <param name="slot">Index of the slot in its row.</param>
        /// <param name="stack">Cards of the slot, the last one is visible. Null or empty for an empty slot.</param>
        /// <param name="eloquence">Eloquence of the player, to tell an affordable card. Negative = don't check.</param>
        /// <param name="animateArrival">Plays the arrival of the visible card.</param>
        public void Bind(int level, int slot, IReadOnlyList<ICard> stack, int eloquence, bool animateArrival)
        {
            SaveRestPosition();

            Level        = level;
            Slot         = slot;
            Card         = stack != null && stack.Count > 0 ? stack[^1] : null;
            CoveredCount = stack != null ? Mathf.Max(0, stack.Count - 1) : 0;

            bool hasCard = Card?.Data != null;

            if (_EmptySlot != null)
                _EmptySlot.SetActive(!hasCard);
            if (_Content != null)
                _Content.gameObject.SetActive(hasCard);
            if (_Frame != null)
                _Frame.gameObject.SetActive(level != 2);
            if (_NobleFrame != null)
                _NobleFrame.gameObject.SetActive(level == 2);
            if (_Glow != null)
                _Glow.color = WithAlpha(level == 2 ? _NobleGlowColor : _GlowColor, _Glow.color.a);
            if (!hasCard) {
                IsAffordable = true;

                SetSelected(false, true);
                ShowCovered(null);

                if (_StackRoot != null)
                    _StackRoot.SetActive(false);
                if (_CostRoot != null)
                    _CostRoot.SetActive(false);
                return;
            }

            CardData data = Card.Data;
            int      cost = GetCost(data);

            IsAffordable = eloquence < 0 || cost <= eloquence;

            SetArt(_Background, _Character, data);

            Color tint = IsAffordable ? Color.white : _UnaffordableTint;

            if (_Background != null)
                _Background.color = tint;
            if (_Character != null)
                _Character.color = tint;
            ShowCovered(stack);
            ShowStack(CoveredCount + 1);
            ShowCost(data, cost);

            if (animateArrival)
                PlayArrival();
        }

        /// <summary>
        /// Marks the slot as selected (glow, raised pennant).
        /// </summary>
        public void SetSelected(bool selected, bool instant = false)
        {
            IsSelected = selected;

            ApplyRest(instant);
        }

        /// <summary>
        /// Cost to pay for a card: 0 when it is free, else its eloquence after reductions.
        /// </summary>
        public static int GetCost(CardData data)
        {
            if (data == null)
                return 0;
            return data.IsFree ? 0 : data.CurrentEloquence;
        }

        /// <summary>
        /// Puts the family background and the character of a card on two images.
        /// </summary>
        public static void SetArt(Image background, Image character, CardData data)
        {
            if (data == null)
                return;
            if (background != null) {
                background.sprite  = UISpriteLoader.GetDefaultSprite(data.Type, data.Family, "Background");
                background.enabled = background.sprite != null;
            }
            if (character != null) {
                character.sprite  = data.Sprite != null ? data.Sprite : UISpriteLoader.GetDefaultSprite(data.Type, data.Family, data.SpriteName);
                character.enabled = character.sprite != null;
            }
        }

        private void ShowCovered(IReadOnlyList<ICard> stack)
        {
            for (int i = 0; i < _CoveredLayers.Count; i++) {
                CoveredLayer layer = _CoveredLayers[i];

                if (layer?.Root == null)
                    continue;
                // Layer 0 is the card right under the visible one.
                int   index = stack != null ? stack.Count - 2 - i : -1;
                ICard card  = index >= 0 ? stack[index] : null;

                layer.Root.SetActive(card?.Data != null);

                if (card?.Data == null)
                    continue;
                SetArt(layer.Background, layer.Character, card.Data);

                if (layer.Background != null)
                    layer.Background.color = _CoveredTint;
                if (layer.Character != null)
                    layer.Character.color = _CoveredTint;
            }
        }

        private void ShowStack(int count)
        {
            if (_StackRoot != null)
                _StackRoot.SetActive(count > 1);
            if (_StackText != null && count > 1)
                _StackText.text = string.Format(_StackFormat, count);
        }

        private void ShowCost(CardData data, int cost)
        {
            if (_CostRoot != null)
                _CostRoot.SetActive(true);
            bool reduced = cost < data.Eloquence;

            if (_CostText != null) {
                _CostText.text  = cost.ToString();
                _CostText.color = !IsAffordable ? _TooExpensiveColor : (reduced ? _ReducedCostColor : _CostColor);
            }
            if (_BaseCostText != null) {
                _BaseCostText.gameObject.SetActive(reduced);
                _BaseCostText.text = $"<s>{data.Eloquence}</s>";
            }
        }

        /// <summary>
        /// Appearance of a new card: the pennant falls from above while it grows and fades in, swings, then lands
        /// with a light flash and a small bounce, and its cost pops.
        /// </summary>
        private void PlayArrival()
        {
            if (_Content == null)
                return;
            KillTweens();

            float landing = _ArrivalDuration * 0.85f;

            _Content.anchoredPosition = _RestPosition + Vector2.up * _ArrivalDrop;
            _Content.localRotation    = Quaternion.Euler(0f, 0f, -_SwingAngle * 3f);
            _Content.localScale       = Vector3.one * _ArrivalScale;

            if (_ContentGroup != null)
                _ContentGroup.alpha = 0f;
            _Arrival = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);

            _Arrival.Join(_Content.DOAnchorPos(TargetPosition(), _ArrivalDuration).SetEase(Ease.OutBack));
            _Arrival.Join(_Content.DOScale(1f, _ArrivalDuration).SetEase(Ease.OutQuad));
            _Arrival.Join(_Content.DOLocalRotate(Vector3.zero, _ArrivalDuration * 1.6f).SetEase(Ease.OutElastic));

            if (_ContentGroup != null)
                _Arrival.Join(_ContentGroup.DOFade(1f, _ArrivalDuration * 0.4f));
            // Landing: flash of light and bounce.
            if (_Glow != null) {
                _Arrival.Insert(landing, _Glow.DOFade(_ArrivalFlash, _ArrivalLandDuration * 0.2f).SetEase(Ease.OutQuad));
                _Arrival.Insert(landing + _ArrivalLandDuration * 0.2f, _Glow.DOFade(RestGlow(), _ArrivalLandDuration * 0.8f).SetEase(Ease.InQuad));
            }
            _Arrival.Insert(landing, _Content.DOPunchScale(Vector3.one * 0.08f, _ArrivalLandDuration * 0.6f, 6, 0.5f));

            if (_CostRoot != null && _CostRoot.activeSelf) {
                Transform cost = _CostRoot.transform;

                cost.localScale = Vector3.zero;
                _Arrival.Insert(landing, cost.DOScale(_CostScale, _ArrivalLandDuration * 0.5f).SetEase(Ease.OutBack));
            }
            _Arrival.OnKill(() => {
                if (_CostRoot != null)
                    _CostRoot.transform.localScale = _CostScale;
            });
        }

        /// <summary>
        /// Glow of the pennant out of the animations (selection, hover).
        /// </summary>
        private float RestGlow()
        {
            return IsSelected ? _SelectedGlow : (IsHovered ? _HoverGlow : 0f);
        }

        private void ApplyRest(bool instant)
        {
            if (_Content == null)
                return;
            bool    raised   = IsSelected || IsHovered;
            float   scale    = raised ? _HoverScale : 1f;
            float   glow     = RestGlow();
            Vector2 position = TargetPosition();

            if (_Arrival != null && _Arrival.IsActive() && _Arrival.IsPlaying())
                instant = false;
            _Content.DOKill(false);

            if (instant) {
                _Content.anchoredPosition = position;
                _Content.localScale       = Vector3.one * scale;
                _Content.localRotation    = Quaternion.identity;

                if (_ContentGroup != null)
                    _ContentGroup.alpha = 1f;
            } else {
                _Content.DOAnchorPos(position, _HoverDuration).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
                _Content.DOScale(scale, _HoverDuration).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);

                // The hover swing is replayed on enter, elsewhere the pennant goes back straight.
                if (!IsHovered)
                    _Content.DOLocalRotate(Vector3.zero, _HoverDuration).SetUpdate(true).SetLink(gameObject);
            }

            SetGlow(glow, instant);
        }

        private Vector2 TargetPosition()
        {
            return _RestPosition + Vector2.up * (IsSelected || IsHovered ? _HoverLift : 0f);
        }

        private void SetGlow(float alpha, bool instant)
        {
            if (_Glow == null)
                return;
            _Glow.DOKill(false);

            if (instant)
                _Glow.color = WithAlpha(_Glow.color, alpha);
            else
                _Glow.DOFade(alpha, _HoverDuration).SetUpdate(true).SetLink(gameObject);
        }

        private void Swing()
        {
            if (_Content == null || _SwingAngle <= 0f)
                return;
            _SwingTween?.Kill();
            _Content.localRotation = Quaternion.identity;
            _SwingTween = _Content.DOPunchRotation(new Vector3(0f, 0f, _SwingAngle), 0.5f, 6, 0.6f).SetUpdate(true).SetLink(gameObject);
        }

        private void SaveRestPosition()
        {
            if (_RestSaved || _Content == null)
                return;
            _RestPosition = _Content.anchoredPosition;
            _RestSaved    = true;
        }

        private void KillTweens()
        {
            _Arrival?.Kill();
            _Arrival = null;
            _SwingTween?.Kill();
            _SwingTween = null;

            if (_Content != null)
                _Content.DOKill(false);
            if (_ContentGroup != null)
                _ContentGroup.DOKill(false);
            if (_Glow != null)
                _Glow.DOKill(false);
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;

            return color;
        }

        #endregion

        #region Pointer Events

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (Card?.Data == null)
                return;
            IsHovered = true;

            ApplyRest(false);
            Swing();

            Hovered?.Invoke(this, true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!IsHovered)
                return;
            IsHovered = false;

            ApplyRest(false);

            Hovered?.Invoke(this, false);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (Card?.Data == null)
                return;
            Clicked?.Invoke(this);
        }

        #endregion
    }
}
