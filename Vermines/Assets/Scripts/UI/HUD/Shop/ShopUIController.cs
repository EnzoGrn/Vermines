using UnityEngine;
using TMPro;
using UnityEngine.UI;
using Vermines.ShopSystem.Enumerations;
using System.Collections.Generic;
using Vermines.UI.Plugin;
using Vermines.UI.Card;
using Vermines.ShopSystem.Data;
using Vermines.Player;

namespace Vermines.UI.Shop
{
    public class ShopUIController : GameplayScreenPlugin
    {
        [Header("UI Texts")]
        public TMP_Text areaName;
        public TMP_Text areaDescription;

        [Header("Portraits")]
        public Image portraitLeft;
        public Image portraitRight;

        [Header("Dialogue Bubbles")]
        [SerializeField] private DialogueBubble bubbleLeft;
        [SerializeField] private DialogueBubble bubbleRight;

        [Header("Common UI")]
        public Transform cardSlotRoot;

        [Header("Pagination")]
        [SerializeField] private Button _PrevButton;
        [SerializeField] private Button _NextButton;
        [SerializeField] private TMP_Text _PageIndicator;

        [Header("Courtyard")]

        /// <summary>
        /// Root of the two courtyard rows, shown instead of cardSlotRoot for the courtyard.
        /// When it is not set, the courtyard uses cardSlotRoot like the market.
        /// </summary>
        [SerializeField] private GameObject _CourtyardRoot;

        /// <summary>
        /// Where the revealed cards of pile I (level 1 partisans) are placed.
        /// </summary>
        [SerializeField] private Transform _Row1Root;

        /// <summary>
        /// Where the revealed cards of pile II (level 2 partisans) are placed.
        /// </summary>
        [SerializeField] private Transform _Row2Root;

        /// <summary>
        /// Number of cards left in pile I. Optional.
        /// </summary>
        [SerializeField] private TMP_Text _Pile1Count;

        /// <summary>
        /// Number of cards left in pile II. Optional.
        /// </summary>
        [SerializeField] private TMP_Text _Pile2Count;

        /// <summary>
        /// Text of the pile counters, {0} = cards left, {1} = the pile (I or II).
        /// </summary>
        [SerializeField] private string _PileCountFormat = "{1}\n{0}";

        [Header("Dependencies")]
        private CardSlotPool _CardPool;

        /// <summary>
        /// True when the courtyard is shown as two rows (pile I and pile II).
        /// </summary>
        private bool UseCourtyardRows => ShopType == ShopType.Courtyard && _Row1Root != null && _Row2Root != null;

        public ShopType ShopType { get; private set; }

        private ShopUIConfig _config;

        private List<ShopCardEntry> _currentEntries = new();
        private List<ShopCardSlot> _activeSlots = new();

        private int _currentPage = 0;
        private int SlotsPerPage => _config?.slotsPerPage ?? 5;
        private int TotalPages => UseCourtyardRows || _currentEntries.Count == 0
            ? 1
            : Mathf.CeilToInt((float)_currentEntries.Count / SlotsPerPage);

        #region Override Methods

        /// <summary>
        /// Shows the parent screen.
        /// </summary>
        /// <param name="screen">The parent screen that this plugin is attached to.</param>
        public override void Show(GameplayUIScreen screen)
        {
            base.Show(screen);
        }

        /// <summary>
        /// Hides the parent screen.
        /// </summary>
        public override void Hide()
        {
            base.Hide();
            GameEvents.OnShopUpdated.RemoveListener(HandleShopUpdate);
        }

        #endregion

        public void Init(List<ShopCardEntry> entries, ShopUIConfig configSet)
        {
            _config = configSet;
            _CardPool = CardSlotPool.Instance;

            if (_config == null)
            {
                Debug.LogErrorFormat(
                    gameObject,
                    "[{0}] Init called but config is null.",
                    nameof(ShopUIController)
                );
                return;
            }

            ShopType = _config.shopType;

            _currentPage = 0;

            if (_CourtyardRoot != null)
                _CourtyardRoot.SetActive(UseCourtyardRows);
            if (cardSlotRoot != null)
                cardSlotRoot.gameObject.SetActive(!UseCourtyardRows);

            SetupUI();

            GameEvents.OnShopUpdated.RemoveListener(HandleShopUpdate);
            GameEvents.OnShopUpdated.AddListener(HandleShopUpdate);

            SetEntries(entries);
        }

        private void SetupUI()
        {
            areaName.text = _config.shopName;
            areaDescription.text = _config.shopDescription;

            SetupDialogueBubbles();
            SetupPortrait(portraitLeft, _config.portraitLeft, _config.flipLeft);
            SetupPortrait(portraitRight, _config.portraitRight, _config.flipRight);

            // Pagination buttons
            if (_PrevButton != null)
            {
                _PrevButton.onClick.RemoveAllListeners();
                _PrevButton.onClick.AddListener(GoToPreviousPage);
            }

            if (_NextButton != null)
            {
                _NextButton.onClick.RemoveAllListeners();
                _NextButton.onClick.AddListener(GoToNextPage);
            }
        }

        private void SetupDialogueBubbles()
        {
            if (bubbleLeft != null)
            {
                bool hasLeft = !string.IsNullOrWhiteSpace(_config.leftDialogue)
                    && _config.portraitLeft != null;
                bubbleLeft.gameObject.SetActive(false);
                if (hasLeft)
                {
                    bubbleLeft.SetText(_config.leftDialogue);
                    bubbleLeft.SetVisible(true);
                }
            }

            if (bubbleRight != null)
            {
                bool hasRight = !string.IsNullOrWhiteSpace(_config.rightDialogue)
                    && _config.portraitRight != null;
                bubbleRight.gameObject.SetActive(false);
                if (hasRight)
                {
                    bubbleRight.SetText(_config.rightDialogue);
                    bubbleRight.SetVisible(true);
                }
            }
        }

        private void SetupPortrait(Image image, Sprite sprite, bool flip)
        {
            if (image == null) return;

            if (sprite == null)
            {
                image.gameObject.SetActive(false);
                return;
            }

            image.sprite = sprite;
            image.gameObject.SetActive(true);
            image.SetNativeSize();

            Vector3 scale = image.transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (flip ? -1 : 1);
            image.transform.localScale = scale;
        }

        private void HandleShopUpdate(ShopType type, List<ShopCardEntry> entries)
        {
            if (type != ShopType) return;
            SetEntries(entries);
        }

        public void SetEntries(List<ShopCardEntry> entries)
        {
            _currentEntries = entries ?? new List<ShopCardEntry>();

            if (_currentPage >= TotalPages)
                _currentPage = 0;

            PopulateCurrentPage();
            RefreshPaginationUI();
        }

        private void GoToNextPage()
        {
            if (_currentPage >= TotalPages - 1) return;
            _currentPage++;
            PopulateCurrentPage();
            RefreshPaginationUI();
        }

        private void GoToPreviousPage()
        {
            if (_currentPage <= 0) return;
            _currentPage--;
            PopulateCurrentPage();
            RefreshPaginationUI();
        }

        private void RefreshPaginationUI()
        {
            if (_PageIndicator != null)
            {
                _PageIndicator.text = TotalPages > 1
                    ? $"{_currentPage + 1} / {TotalPages}"
                    : string.Empty;

                if (_PageIndicator.transform.parent != null)
                    _PageIndicator.transform.parent.gameObject.SetActive(TotalPages > 1);
            }

            if (_PrevButton != null)
                _PrevButton.gameObject.SetActive(_currentPage > 0);

            if (_NextButton != null)
                _NextButton.gameObject.SetActive(_currentPage < TotalPages - 1);
        }

        public void SetDialogueVisible(bool visible)
        {
            if (bubbleLeft != null
                && _config.portraitLeft != null
                && !string.IsNullOrWhiteSpace(_config.leftDialogue))
                bubbleLeft.SetVisible(visible);

            if (bubbleRight != null
                && _config.portraitRight != null
                && !string.IsNullOrWhiteSpace(_config.rightDialogue))
                bubbleRight.SetVisible(visible);
        }

        /// <summary>
        /// True when the display belongs to one of the card areas of this shop (cardSlotRoot or a courtyard row).
        /// </summary>
        public bool ContainsSlot(Transform display)
        {
            if (display == null)
                return false;
            return (cardSlotRoot != null && display.IsChildOf(cardSlotRoot))
                || (_Row1Root != null && display.IsChildOf(_Row1Root))
                || (_Row2Root != null && display.IsChildOf(_Row2Root));
        }

        /// <summary>
        /// Courtyard: entry i is the slot CourtyardSection.SlotKey (0-3 = pile I, 4-7 = pile II), a null card = no slot.
        /// A slot covering other cards shows their total count (x2, x3...).
        /// </summary>
        private void PopulateCourtyardRows()
        {
            ReturnAllSlots();

            for (int i = 0; i < _currentEntries.Count; i++)
            {
                var entry = _currentEntries[i];

                if (entry?.Data == null)
                    continue;
                int level = CourtyardSection.LevelOfKey(i);
                Transform root = level == 2 ? _Row2Root : _Row1Root;
                var slot = _CardPool.GetSlot(root);

                if (slot == null)
                {
                    Debug.LogErrorFormat(
                        gameObject,
                        "[{0}] Failed to get slot from pool for the courtyard.",
                        nameof(ShopUIController)
                    );
                    continue;
                }

                slot.ResetSlot();
                slot.gameObject.SetActive(true);
                slot.transform.SetParent(root, false);
                slot.SetIndex(i);
                slot.transform.SetAsLastSibling();
                slot.Init(entry.Data, entry.IsNew, CreateClickHandler(i));
                slot.ShowStackCount(entry.CoveredCount + 1);

                _activeSlots.Add(slot);
            }

            RefreshPileCounts();
        }

        private void RefreshPileCounts()
        {
            CourtyardSection courtyard = null;
            var shop = PlayerController.Local != null ? PlayerController.Local.Context?.GameplayMode?.Shop : null;

            if (shop != null && shop.Sections != null && shop.Sections.TryGetValue(ShopType.Courtyard, out var section))
                courtyard = section as CourtyardSection;

            if (_Pile1Count != null)
                _Pile1Count.text = string.Format(_PileCountFormat, courtyard?.GetDeck(1).Count ?? 0, "I");
            if (_Pile2Count != null)
                _Pile2Count.text = string.Format(_PileCountFormat, courtyard?.GetDeck(2).Count ?? 0, "II");
        }

        protected virtual void PopulateCurrentPage()
        {
            if (UseCourtyardRows)
            {
                PopulateCourtyardRows();
                return;
            }

            ReturnAllSlots();

            int startIndex = _currentPage * SlotsPerPage;

            for (int i = 0; i < SlotsPerPage; i++)
            {
                var slot = _CardPool.GetSlot(cardSlotRoot);

                if (slot == null)
                {
                    Debug.LogErrorFormat(
                        gameObject,
                        "[{0}] Failed to get slot from pool for shop {1}.",
                        nameof(ShopUIController),
                        ShopType
                    );
                    continue;
                }

                slot.ResetSlot();
                slot.gameObject.SetActive(true);
                slot.transform.SetParent(cardSlotRoot, false);
                slot.SetIndex(i);
                slot.transform.SetSiblingIndex(i);

                int entryIndex = startIndex + i;
                bool hasEntry = entryIndex < _currentEntries.Count;
                var entry = hasEntry ? _currentEntries[entryIndex] : null;

                if (entry?.Data != null)
                {
                    slot.Init(entry.Data, entry.IsNew, CreateClickHandler(entryIndex));

                    if (ShopType == ShopType.Market)
                    {
                        slot.ShowStackCount(entry.StackCount);
                    }
                }

                _activeSlots.Add(slot);
            }
        }

        private void ReturnAllSlots()
        {
            foreach (var slot in _activeSlots)
            {
                // FIX: was `return` here - a single null slot mid-list
                // silently aborted the ENTIRE method, skipping cleanup of
                // every slot after it AND skipping _activeSlots.Clear()
                // below, leaking stale references. Same class of bug already
                // found once in GameplayUITable.OnCardClicked.
                if (slot == null) continue;

                slot.gameObject.SetActive(false);
                slot.transform.SetParent(_CardPool.transform, false);
                _CardPool.ReturnSlot(slot);
            }
            _activeSlots.Clear();
        }

        protected virtual ICardClickHandler CreateClickHandler(int slotIndex)
        {
            return new ShopCardClickHandler(slotIndex);
        }
    }
}
