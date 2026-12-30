using System.Text;
using UnityEngine.UI;
using UnityEngine;
using DG.Tweening;
using System;

namespace Vermines.UI.Courtyard {

    using Vermines.CardSystem.Data.Effect;
    using Vermines.CardSystem.Elements;
    using Vermines.CardSystem.Data;
    using Vermines.UI.Card;

    using Text = TMPro.TMP_Text;

    /// <summary>
    /// Right side of the courtyard board: the support holding the chosen card, its effect, its cost and souls,
    /// and the buy / cancel buttons.
    /// </summary>
    /// <remarks>
    /// Three states: nothing chosen (hint), preview of the hovered card (no buttons), chosen card (buttons).
    /// The card itself is the game's card prefab, instantiated once in <see cref="_CardHolder"/> and scaled to fit it.
    /// </remarks>
    public class PUI_CourtyardCardDetail : MonoBehaviour {

        #region Attributes

        /// <summary>
        /// Fades the card and its texts when the shown card changes.
        /// </summary>
        [Header("References")]
        [SerializeField]
        private CanvasGroup _CardGroup;

        /// <summary>
        /// Where the card prefab is placed, its size is the size of the shown card.
        /// </summary>
        [SerializeField]
        private RectTransform _CardHolder;

        /// <summary>
        /// The game's card prefab (with a <see cref="CardDisplay"/>).
        /// </summary>
        [SerializeField]
        private CardDisplay _CardPrefab;

        /// <summary>
        /// Shown when no card is chosen nor hovered.
        /// </summary>
        [SerializeField]
        private GameObject _Hint;

        /// <summary>
        /// Text of <see cref="_Hint"/>, localized.
        /// </summary>
        [SerializeField]
        private Text _HintLabel;

        /// <summary>
        /// Effects of the card.
        /// </summary>
        [SerializeField]
        private Text _Description;

        /// <summary>
        /// Root of the cost and souls line.
        /// </summary>
        [SerializeField]
        private GameObject _StatsRoot;

        /// <summary>
        /// Eloquence spent to recruit the card.
        /// </summary>
        [SerializeField]
        private Text _CostText;

        /// <summary>
        /// Souls earned when the card is sacrificed.
        /// </summary>
        [SerializeField]
        private Text _SoulsText;

        /// <summary>
        /// Root of the buy and cancel buttons.
        /// </summary>
        [SerializeField]
        private GameObject _ButtonsRoot;

        /// <summary>
        /// Buy button.
        /// </summary>
        [SerializeField]
        private Button _BuyButton;

        /// <summary>
        /// Label of the buy button.
        /// </summary>
        [SerializeField]
        private Text _BuyLabel;

        /// <summary>
        /// Cancel button.
        /// </summary>
        [SerializeField]
        private Button _CancelButton;

        /// <summary>
        /// Label of the cancel button, localized.
        /// </summary>
        [SerializeField]
        private Text _CancelLabel;

        /// <summary>
        /// Why the card can't be bought (not your turn, not enough eloquence...).
        /// </summary>
        [SerializeField]
        private Text _Reason;

        /// <summary>
        /// Text of the cost, {0} = cost after reductions.
        /// </summary>
        [Header("Texts")]
        [SerializeField]
        private string _CostFormat = "-{0}";

        /// <summary>
        /// Text of a reduced cost, {0} = cost after reductions, {1} = printed cost.
        /// </summary>
        [SerializeField]
        private string _ReducedCostFormat = "<color=#FFD15C>-{0}</color> <size=70%><color=#B0A49A><s>-{1}</s></color></size>";

        /// <summary>
        /// Text of the souls, {0} = souls.
        /// </summary>
        [SerializeField]
        private string _SoulsFormat = "+{0}";

        /// <summary>
        /// Color of the buy label when the card can be bought.
        /// </summary>
        [SerializeField]
        private Color _BuyColor = new(0.96f, 0.78f, 0.42f, 1f);

        /// <summary>
        /// Color of the buy label when the card can't be bought.
        /// </summary>
        [SerializeField]
        private Color _BuyDisabledColor = new(0.55f, 0.5f, 0.46f, 1f);

        /// <summary>
        /// Duration of the fade when the shown card changes.
        /// </summary>
        [Header("Animation")]
        [SerializeField]
        private float _FadeDuration = 0.15f;

        /// <summary>
        /// Raised when the buy button is pressed, with the shown card.
        /// </summary>
        public event Action<ICard> BuyClicked;

        /// <summary>
        /// Raised when the cancel button is pressed.
        /// </summary>
        public event Action CancelClicked;

        /// <summary>
        /// The card shown, null when the hint is shown.
        /// </summary>
        public ICard Card { get; private set; }

        /// <summary>
        /// True when <see cref="Card"/> is a chosen card (buttons shown), false for a preview.
        /// </summary>
        public bool IsChosen { get; private set; }

        /// <summary>
        /// The buy button, for the tutorial targets.
        /// </summary>
        public Button BuyButton => _BuyButton;

        /// <summary>
        /// The cancel button, for the tutorial targets.
        /// </summary>
        public Button CancelButton => _CancelButton;

        private CardDisplay _CardView;

        private string _HintFallback;

        private string _BuyFallback;

        private string _CancelFallback;

        #endregion

        #region Unity Methods

        private void Awake()
        {
            if (_BuyButton != null)
                _BuyButton.onClick.AddListener(OnBuy);
            if (_CancelButton != null)
                _CancelButton.onClick.AddListener(OnCancel);
            if (Card == null)
                Clear(true);
            // The prefab texts are the fallbacks when the Courtyard table misses an entry.
            _HintFallback   = _HintLabel != null ? _HintLabel.text : string.Empty;
            _BuyFallback    = _BuyLabel != null ? _BuyLabel.text : string.Empty;
            _CancelFallback = _CancelLabel != null ? _CancelLabel.text : string.Empty;

            LocalizeTexts();

            CourtyardLocalization.LanguageChanged += LocalizeTexts;
        }

        private void OnDestroy()
        {
            CourtyardLocalization.LanguageChanged -= LocalizeTexts;

            if (_CardGroup != null)
                _CardGroup.DOKill(false);
        }

        #endregion

        #region Methods

        /// <summary>
        /// Writes the hint and the button labels in the current language.
        /// </summary>
        private void LocalizeTexts()
        {
            CourtyardLocalization.Apply(_HintLabel, CourtyardLocalization.HintKey, _HintFallback);
            CourtyardLocalization.Apply(_BuyLabel, CourtyardLocalization.BuyKey, _BuyFallback);
            CourtyardLocalization.Apply(_CancelLabel, CourtyardLocalization.CancelKey, _CancelFallback);
        }

        /// <summary>
        /// Shows the hint, no card.
        /// </summary>
        public void Clear(bool instant = false)
        {
            Card     = null;
            IsChosen = false;

            if (_Hint != null)
                _Hint.SetActive(true);
            if (_CardHolder != null)
                _CardHolder.gameObject.SetActive(false);
            if (_Description != null)
                _Description.text = string.Empty;
            if (_StatsRoot != null)
                _StatsRoot.SetActive(false);
            if (_ButtonsRoot != null)
                _ButtonsRoot.SetActive(false);
            if (_Reason != null)
                _Reason.gameObject.SetActive(false);
            Fade(instant);
        }

        /// <summary>
        /// Shows the hovered card, without buttons.
        /// </summary>
        public void Preview(ICard card)
        {
            Show(card, false, false, null);
        }

        /// <summary>
        /// Shows the chosen card with its buttons.
        /// </summary>
        /// <param name="card">The chosen card.</param>
        /// <param name="canBuy">True when the buy button is enabled.</param>
        /// <param name="reason">Why the card can't be bought, shown under the buttons. Null or empty = nothing.</param>
        public void Choose(ICard card, bool canBuy, string reason)
        {
            Show(card, true, canBuy, reason);
        }

        private void Show(ICard card, bool chosen, bool canBuy, string reason)
        {
            if (card?.Data == null) {
                Clear();

                return;
            }
            bool changed = Card != card;

            Card     = card;
            IsChosen = chosen;

            if (_Hint != null)
                _Hint.SetActive(false);
            ShowCard(card);
            ShowTexts(card.Data);

            if (_ButtonsRoot != null)
                _ButtonsRoot.SetActive(chosen);
            if (_BuyButton != null)
                _BuyButton.interactable = canBuy;
            if (_BuyLabel != null)
                _BuyLabel.color = canBuy ? _BuyColor : _BuyDisabledColor;
            if (_Reason != null) {
                bool hasReason = chosen && !string.IsNullOrEmpty(reason);

                _Reason.gameObject.SetActive(hasReason);
                _Reason.text = hasReason ? reason : string.Empty;
            }
            if (changed)
                Fade(false);
        }

        private void ShowCard(ICard card)
        {
            if (_CardHolder == null)
                return;
            _CardHolder.gameObject.SetActive(true);

            if (_CardView == null && _CardPrefab != null)
                _CardView = CreateCardView();
            if (_CardView != null)
                _CardView.Display(card, null);
        }

        private CardDisplay CreateCardView()
        {
            CardDisplay   view = Instantiate(_CardPrefab, _CardHolder, false);
            RectTransform rect = view.transform as RectTransform;

            view.name = "Card";

            // The card is only looked at here: no drag, no hover, no click.
            foreach (MonoBehaviour behaviour in view.GetComponents<MonoBehaviour>()) {
                if (behaviour != view && behaviour is not Graphic && behaviour is not Mask)
                    behaviour.enabled = false;
            }
            if (view.TryGetComponent(out CanvasGroup group)) {
                group.blocksRaycasts = false;
                group.interactable   = false;
            }
            if (rect != null) {
                rect.anchorMin        = new Vector2(0.5f, 0.5f);
                rect.anchorMax        = new Vector2(0.5f, 0.5f);
                rect.pivot            = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;

                Vector2 size  = rect.sizeDelta;
                Rect    space = _CardHolder.rect;
                float   scale = size.x > 0f && size.y > 0f ? Mathf.Min(space.width / size.x, space.height / size.y) : 1f;

                rect.localScale = Vector3.one * scale;
            }

            return view;
        }

        private void ShowTexts(CardData data)
        {
            if (_Description != null)
                _Description.text = Describe(data);
            if (_StatsRoot != null)
                _StatsRoot.SetActive(true);
            int cost = PUI_CourtyardBanner.GetCost(data);

            if (_CostText != null) {
                _CostText.text = cost < data.Eloquence
                    ? string.Format(_ReducedCostFormat, cost, data.Eloquence)
                    : string.Format(_CostFormat, cost);
            }
            if (_SoulsText != null)
                _SoulsText.text = string.Format(_SoulsFormat, data.CurrentSouls);
        }

        /// <summary>
        /// The effects of a card, one per line.
        /// </summary>
        public static string Describe(CardData data)
        {
            if (data?.Effects == null)
                return string.Empty;
            StringBuilder builder = new();

            foreach (AEffect effect in data.Effects) {
                string text = effect != null ? effect.LocalizedDescription : null;

                if (string.IsNullOrWhiteSpace(text))
                    continue;
                if (builder.Length > 0)
                    builder.Append('\n');
                builder.Append(text);
            }

            return builder.ToString();
        }

        private void Fade(bool instant)
        {
            if (_CardGroup == null)
                return;
            _CardGroup.DOKill(false);

            if (instant) {
                _CardGroup.alpha = 1f;

                return;
            }
            _CardGroup.alpha = 0.25f;
            _CardGroup.DOFade(1f, _FadeDuration).SetUpdate(true).SetLink(gameObject);
        }

        private void OnBuy()
        {
            if (Card != null && IsChosen)
                BuyClicked?.Invoke(Card);
        }

        private void OnCancel()
        {
            CancelClicked?.Invoke();
        }

        #endregion
    }
}
