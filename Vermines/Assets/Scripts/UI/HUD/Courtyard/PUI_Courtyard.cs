using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine;
using DG.Tweening;
using System;

namespace Vermines.UI.Courtyard {

    using Vermines.CardSystem.Elements;
    using Vermines.ShopSystem.Data;

    using Text = TMPro.TMP_Text;

    /// <summary>
    /// The courtyard board: one row at a time (row I = common partisans, row II = noble partisans),
    /// up to <see cref="CourtyardSection.MaxSlotsPerRow"/> pennants, the tabs to change row on the left,
    /// and the detail of the chosen card on the right.
    /// </summary>
    /// <remarks>
    /// The view only shows a <see cref="CourtyardSection"/> and raises <see cref="BuyRequested"/>:
    /// the caller (network screen, tutorial, test scene) decides what a purchase does, then calls <see cref="Refresh"/>.
    /// </remarks>
    public class PUI_Courtyard : MonoBehaviour {

        #region Attributes

        /// <summary>
        /// The pennants of the open row, in slot order.
        /// </summary>
        [Header("References")]
        [SerializeField]
        private List<PUI_CourtyardBanner> _Banners = new();

        /// <summary>
        /// Holder of the pennants, faded when the row changes.
        /// </summary>
        [SerializeField]
        private CanvasGroup _RowGroup;

        /// <summary>
        /// Detail of the chosen card.
        /// </summary>
        [SerializeField]
        private PUI_CourtyardCardDetail _Detail;

        /// <summary>
        /// Tab of row I.
        /// </summary>
        [SerializeField]
        private PUI_CourtyardTab _Row1Tab;

        /// <summary>
        /// Tab of row II (golden outline, the nobility).
        /// </summary>
        [SerializeField]
        private PUI_CourtyardTab _Row2Tab;

        /// <summary>
        /// Optional button closing the courtyard.
        /// </summary>
        [SerializeField]
        private Button _CloseButton;

        /// <summary>
        /// Shown under the buttons when it is not the player's turn (fallback of the Courtyard table).
        /// </summary>
        [Header("Texts")]
        [SerializeField]
        private string _NotYourTurnText = "Ce n'est pas ton tour.";

        /// <summary>
        /// Shown under the buttons when the player can't pay, {0} = missing eloquence (fallback of the Courtyard table).
        /// </summary>
        [SerializeField]
        private string _NotEnoughEloquenceText = "Il te manque {0} d'éloquence.";

        /// <summary>
        /// Distance the pennants slide in when the row changes.
        /// </summary>
        [Header("Animation")]
        [SerializeField]
        private float _RowSlide = 40f;

        /// <summary>
        /// Duration of the row change.
        /// </summary>
        [SerializeField]
        private float _RowDuration = 0.22f;

        /// <summary>
        /// Raised when the player confirms the purchase of a card.
        /// </summary>
        public event Action<ICard> BuyRequested;

        /// <summary>
        /// Raised when the close button is pressed.
        /// </summary>
        public event Action CloseRequested;

        /// <summary>
        /// Raised when the open row changes, with its level.
        /// </summary>
        public event Action<int> RowOpened;

        /// <summary>
        /// Raised when a card is chosen (null when the choice is cancelled).
        /// </summary>
        public event Action<ICard> CardChosen;

        /// <summary>
        /// The open row (1 or 2).
        /// </summary>
        public int OpenLevel { get; private set; } = 1;

        /// <summary>
        /// The chosen card, or null.
        /// </summary>
        public ICard ChosenCard { get; private set; }

        /// <summary>
        /// The pennants of the open row.
        /// </summary>
        public IReadOnlyList<PUI_CourtyardBanner> Banners => _Banners;

        /// <summary>
        /// The detail panel.
        /// </summary>
        public PUI_CourtyardCardDetail Detail => _Detail;

        /// <summary>
        /// The tab button of a row, for the tutorial targets.
        /// </summary>
        public Button GetTabButton(int level)
        {
            PUI_CourtyardTab tab = level == 2 ? _Row2Tab : _Row1Tab;

            return tab != null ? tab.Button : null;
        }

        private CourtyardSection _Section;

        private int _Eloquence = -1;

        private bool _CanBuy = true;

        private RectTransform _RowRect;

        private Vector2 _RowRest;

        /// <summary>
        /// Card id of the visible card of every slot, per level, as last shown (to animate the new ones).
        /// </summary>
        private readonly Dictionary<int, int[]> _ShownIds = new();


        #endregion

        #region Unity Methods

        private void Awake()
        {
            if (_RowGroup != null) {
                _RowRect = _RowGroup.transform as RectTransform;
                _RowRest = _RowRect != null ? _RowRect.anchoredPosition : Vector2.zero;
            }
            if (_Row1Tab != null && _Row1Tab.Button != null)
                _Row1Tab.Button.onClick.AddListener(() => OpenRow(1));
            if (_Row2Tab != null && _Row2Tab.Button != null)
                _Row2Tab.Button.onClick.AddListener(() => OpenRow(2));
            if (_CloseButton != null)
                _CloseButton.onClick.AddListener(() => CloseRequested?.Invoke());
            foreach (PUI_CourtyardBanner banner in _Banners) {
                if (banner == null)
                    continue;
                banner.Clicked += OnBannerClicked;
                banner.Hovered += OnBannerHovered;
            }
            if (_Detail != null) {
                _Detail.BuyClicked    += OnBuyClicked;
                _Detail.CancelClicked += CancelChoice;
            }
            RefreshTabs(true);

            CourtyardLocalization.LanguageChanged += RefreshChoice;
        }

        private void OnDestroy()
        {
            CourtyardLocalization.LanguageChanged -= RefreshChoice;

            if (_RowGroup != null)
                _RowGroup.DOKill(false);
            if (_RowRect != null)
                _RowRect.DOKill(false);
        }

        #endregion

        #region Methods

        /// <summary>
        /// Shows the courtyard. New visible cards play their arrival.
        /// </summary>
        /// <param name="section">The courtyard to show.</param>
        /// <param name="eloquence">Eloquence of the player (negative = don't check the costs).</param>
        /// <param name="canBuy">False when the player can't buy now (not their turn, spectator...).</param>
        public void Refresh(CourtyardSection section, int eloquence, bool canBuy)
        {
            _Section   = section;
            _Eloquence = eloquence;
            _CanBuy    = canBuy;

            ShowRow(true);
            RefreshTabs(false);
            RefreshChoice();
        }

        /// <summary>
        /// Forgets the shown cards: the next <see cref="Refresh"/> shows every card without arrival (opening the screen).
        /// </summary>
        public void ResetAnimations()
        {
            _ShownIds.Clear();
        }

        /// <summary>
        /// Opens a row.
        /// </summary>
        public void OpenRow(int level, bool animate = true)
        {
            level = level == 2 ? 2 : 1;

            if (level == OpenLevel && animate)
                return;
            OpenLevel = level;

            CancelChoice();
            ShowRow(false);
            RefreshTabs(!animate);

            if (animate)
                PlayRowChange();
            RowOpened?.Invoke(level);
        }

        /// <summary>
        /// Chooses the card of a slot of the open row (shown in the detail with its buttons).
        /// </summary>
        public void Choose(PUI_CourtyardBanner banner)
        {
            if (banner?.Card == null) {
                CancelChoice();

                return;
            }
            ChosenCard = banner.Card;

            foreach (PUI_CourtyardBanner other in _Banners) {
                if (other != null)
                    other.SetSelected(other == banner);
            }
            RefreshChoice();

            CardChosen?.Invoke(ChosenCard);
        }

        /// <summary>
        /// Cancels the chosen card.
        /// </summary>
        public void CancelChoice()
        {
            bool had = ChosenCard != null;

            ChosenCard = null;

            foreach (PUI_CourtyardBanner banner in _Banners) {
                if (banner != null)
                    banner.SetSelected(false);
            }
            if (_Detail != null)
                _Detail.Clear();
            if (had)
                CardChosen?.Invoke(null);
        }

        /// <summary>
        /// The pennant showing a card in the open row, or null.
        /// </summary>
        public PUI_CourtyardBanner FindBanner(int cardId)
        {
            foreach (PUI_CourtyardBanner banner in _Banners) {
                if (banner != null && banner.Card != null && banner.Card.ID == cardId)
                    return banner;
            }

            return null;
        }

        /// <summary>
        /// Why the player can't buy a card, or null when they can.
        /// </summary>
        public string GetBuyBlocker(ICard card)
        {
            if (card?.Data == null)
                return string.Empty;
            if (!_CanBuy)
                return CourtyardLocalization.Get(CourtyardLocalization.NotYourTurnKey, _NotYourTurnText);
            int cost = PUI_CourtyardBanner.GetCost(card.Data);

            if (_Eloquence >= 0 && cost > _Eloquence)
                return CourtyardLocalization.Format(CourtyardLocalization.NotEnoughEloquenceKey, _NotEnoughEloquenceText, cost - _Eloquence);
            return null;
        }

        private void ShowRow(bool animateNew)
        {
            List<List<ICard>> row = _Section != null ? _Section.GetRow(OpenLevel) : null;

            if (!_ShownIds.TryGetValue(OpenLevel, out int[] shown)) {
                shown = null;

                // First time this row is shown: no arrival.
                animateNew = false;
            }
            int[] ids = new int[_Banners.Count];

            for (int i = 0; i < _Banners.Count; i++) {
                PUI_CourtyardBanner banner = _Banners[i];
                List<ICard>         stack  = row != null && i < row.Count ? row[i] : null;
                ICard               top    = stack != null && stack.Count > 0 ? stack[^1] : null;

                ids[i] = top != null ? top.ID : -1;

                if (banner == null)
                    continue;
                bool isNew = animateNew && top != null && (shown == null || i >= shown.Length || shown[i] != top.ID);

                banner.Bind(OpenLevel, i, stack, _Eloquence, isNew);
            }
            _ShownIds[OpenLevel] = ids;

            // The other row is remembered too, so its new cards are animated when it opens.
            int other = OpenLevel == 2 ? 1 : 2;

            if (_Section != null && !_ShownIds.ContainsKey(other))
                _ShownIds[other] = SnapshotIds(other);
        }

        private int[] SnapshotIds(int level)
        {
            List<List<ICard>> row = _Section.GetRow(level);
            int[]             ids = new int[_Banners.Count];

            for (int i = 0; i < ids.Length; i++) {
                List<ICard> stack = i < row.Count ? row[i] : null;

                ids[i] = stack != null && stack.Count > 0 ? stack[^1].ID : -1;
            }

            return ids;
        }

        private void RefreshChoice()
        {
            if (ChosenCard != null) {
                PUI_CourtyardBanner banner = FindBanner(ChosenCard.ID);

                // The chosen card left the row (bought, covered).
                if (banner == null) {
                    CancelChoice();

                    return;
                }
                foreach (PUI_CourtyardBanner other in _Banners) {
                    if (other != null)
                        other.SetSelected(other == banner, true);
                }
                string blocker = GetBuyBlocker(ChosenCard);

                if (_Detail != null)
                    _Detail.Choose(ChosenCard, blocker == null, blocker);
                return;
            }
            PUI_CourtyardBanner hovered = _Banners.Find(banner => banner != null && banner.IsHovered && banner.Card != null);

            if (_Detail == null)
                return;
            if (hovered != null)
                _Detail.Preview(hovered.Card);
            else
                _Detail.Clear(true);
        }

        private void RefreshTabs(bool instant)
        {
            RefreshTab(_Row1Tab, 1, instant);
            RefreshTab(_Row2Tab, 2, instant);
        }

        private void RefreshTab(PUI_CourtyardTab tab, int level, bool instant)
        {
            if (tab != null)
                tab.SetOpen(level == OpenLevel, instant);
        }

        private void PlayRowChange()
        {
            if (_RowGroup == null)
                return;
            _RowGroup.DOKill(false);
            _RowGroup.alpha = 0f;
            _RowGroup.DOFade(1f, _RowDuration).SetUpdate(true).SetLink(gameObject);

            if (_RowRect != null) {
                _RowRect.DOKill(false);
                _RowRect.anchoredPosition = _RowRest + Vector2.down * _RowSlide;
                _RowRect.DOAnchorPos(_RowRest, _RowDuration).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
            }
        }

        #endregion

        #region Events

        private void OnBannerClicked(PUI_CourtyardBanner banner)
        {
            if (banner.Card != null && ChosenCard != null && banner.Card.ID == ChosenCard.ID)
                CancelChoice();
            else
                Choose(banner);
        }

        private void OnBannerHovered(PUI_CourtyardBanner banner, bool entered)
        {
            if (ChosenCard != null || _Detail == null)
                return;
            if (entered && banner.Card != null)
                _Detail.Preview(banner.Card);
            else if (!entered)
                _Detail.Clear();
        }

        private void OnBuyClicked(ICard card)
        {
            if (card == null || GetBuyBlocker(card) != null)
                return;
            BuyRequested?.Invoke(card);
        }

        #endregion
    }
}
