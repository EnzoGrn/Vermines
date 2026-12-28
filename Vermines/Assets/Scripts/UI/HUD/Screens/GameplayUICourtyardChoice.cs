using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine;
using System;
using TMPro;

namespace Vermines.UI.Screen {

    using Vermines.CardSystem.Elements;
    using Vermines.ShopSystem.Data;
    using Vermines.UI.Card;

    /// <summary>
    /// What the courtyard choice screen shows, and what happens when the choice is made.
    /// </summary>
    public class CourtyardChoiceRequest {

        /// <summary>
        /// The courtyard where the card is added.
        /// </summary>
        public CourtyardSection Courtyard;

        /// <summary>
        /// The card whose effect adds the card (optional, its sprite is shown in the portrait).
        /// </summary>
        public ICard Card;

        /// <summary>
        /// Called with the chosen pile (1 or 2) and the slot to cover (CourtyardSection.NoSlot when the row has room).
        /// </summary>
        public Action<int, int> OnChosen;
    }

    /// <summary>
    /// Screen opened when an effect adds a card to the courtyard.
    /// Step 1: choose pile I or pile II (an empty pile can't be chosen).
    /// Step 2, only when the row of that pile is full: choose the card of the row to cover.
    /// The layout is made in the scene (GameObjects); this script only fills it and sends the choice.
    /// </summary>
    public partial class GameplayUICourtyardChoice : GameplayUIScreen, IParamReceiver<CourtyardChoiceRequest> {

        #region Attributes

        /// <summary>
        /// Instruction of the current step.
        /// </summary>
        [Header("UI References")]
        [SerializeField]
        private TMP_Text _Title;

        /// <summary>
        /// Image that shows the card whose effect adds the card.
        /// </summary>
        [SerializeField]
        private Image _PortraitImage;

        /// <summary>
        /// Root of the pile step (the two pile buttons).
        /// </summary>
        [SerializeField]
        private GameObject _PileStep;

        /// <summary>
        /// Button of pile I.
        /// </summary>
        [SerializeField]
        private Button _Pile1Button;

        /// <summary>
        /// Button of pile II.
        /// </summary>
        [SerializeField]
        private Button _Pile2Button;

        /// <summary>
        /// Root of the cover step (the cards of the full row).
        /// </summary>
        [SerializeField]
        private GameObject _CoverStep;

        /// <summary>
        /// Parent of the card slots of the cover step (with a layout group).
        /// </summary>
        [SerializeField]
        private Transform _CardContainer;

        /// <summary>
        /// Goes back from the cover step to the pile step.
        /// </summary>
        [SerializeField]
        private Button _BackButton;

        [Header("Texts")]

        /// <summary>
        /// Title of the pile step.
        /// </summary>
        [SerializeField]
        private string _PileTitle = "Choose the pile of the card to add to the courtyard";

        /// <summary>
        /// Title of the cover step, {0} = the pile (I or II).
        /// </summary>
        [SerializeField]
        private string _CoverTitle = "Row {0} is full: choose the card to cover";

        /// <summary>
        /// Text of a pile button, {0} = the pile (I or II), {1} = cards left in it.
        /// </summary>
        [SerializeField]
        private string _PileLabel = "Pile {0}\n({1} cards)";

        /// <summary>
        /// The request currently shown.
        /// </summary>
        private CourtyardChoiceRequest _Request;

        /// <summary>
        /// The pile chosen at step 1.
        /// </summary>
        private int _ChosenLevel;

        /// <summary>
        /// True once the choice was sent: next clicks are ignored.
        /// </summary>
        private bool _Done;

        /// <summary>
        /// The card slots of the cover step.
        /// </summary>
        private readonly List<ShopCardSlot> _Slots = new();

        #endregion

        #region Override Methods

        public override void Awake()
        {
            base.Awake();

            if (_Pile1Button != null)
                _Pile1Button.onClick.AddListener(() => OnPilePressed(1));
            if (_Pile2Button != null)
                _Pile2Button.onClick.AddListener(() => OnPilePressed(2));
            if (_BackButton != null)
                _BackButton.onClick.AddListener(OnBackPressed);
        }

        public override void Hide()
        {
            base.Hide();

            ClearSlots();

            _Request = null;
        }

        #endregion

        #region Methods

        public void SetParam(CourtyardChoiceRequest request)
        {
            _Request     = request;
            _ChosenLevel = 0;
            _Done        = false;

            if (_PortraitImage != null && request?.Card?.Data?.Sprite != null)
                _PortraitImage.sprite = request.Card.Data.Sprite;
            ShowPileStep();
        }

        private void ShowPileStep()
        {
            ClearSlots();

            if (_PileStep != null)
                _PileStep.SetActive(true);
            if (_CoverStep != null)
                _CoverStep.SetActive(false);
            if (_BackButton != null)
                _BackButton.gameObject.SetActive(false);
            if (_Title != null)
                _Title.text = _PileTitle;
            SetupPileButton(_Pile1Button, 1);
            SetupPileButton(_Pile2Button, 2);
        }

        private void SetupPileButton(Button button, int level)
        {
            if (button == null)
                return;
            CourtyardSection courtyard = _Request?.Courtyard;
            int                   left = courtyard != null ? courtyard.GetDeck(level).Count : 0;

            button.interactable = courtyard != null && courtyard.CanAddCard(level);

            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);

            if (label != null)
                label.text = string.Format(_PileLabel, ToRoman(level), left);
        }

        private void ShowCoverStep(int level)
        {
            ClearSlots();

            if (_PileStep != null)
                _PileStep.SetActive(false);
            if (_CoverStep != null)
                _CoverStep.SetActive(true);
            if (_BackButton != null)
                _BackButton.gameObject.SetActive(true);
            if (_Title != null)
                _Title.text = string.Format(_CoverTitle, ToRoman(level));
            CardSlotPool pool = CardSlotPool.Instance;

            if (pool == null || _CardContainer == null) {
                Debug.LogWarning("[UICourtyardChoice] Card slot pool or card container missing.");

                return;
            }

            CourtyardSection courtyard = _Request.Courtyard;

            for (int i = 0; i < courtyard.GetSlotCount(level); i++) {
                ICard card = courtyard.GetTopCard(level, i);

                if (card == null)
                    continue;
                ShopCardSlot slot = pool.GetSlot(_CardContainer);

                if (slot == null)
                    continue;
                slot.ResetSlot();
                slot.gameObject.SetActive(true);
                slot.transform.SetParent(_CardContainer, false);
                slot.SetIndex(i);
                slot.Init(card, false, new CoverClickHandler(this, i));
                slot.ShowStackCount(courtyard.GetCoveredCount(level, i) + 1);

                _Slots.Add(slot);
            }
        }

        private void ClearSlots()
        {
            CardSlotPool pool = CardSlotPool.Instance;

            foreach (ShopCardSlot slot in _Slots) {
                if (slot == null)
                    continue;
                slot.gameObject.SetActive(false);

                if (pool != null) {
                    slot.transform.SetParent(pool.transform, false);
                    pool.ReturnSlot(slot);
                }
            }

            _Slots.Clear();
        }

        private void Send(int level, int coverSlot)
        {
            if (_Done || _Request == null)
                return;
            _Done = true;

            _Request.OnChosen?.Invoke(level, coverSlot);
        }

        private static string ToRoman(int level)
        {
            return level == 2 ? "II" : "I";
        }

        #endregion

        #region Events

        /// <summary>
        /// Called by a pile button.
        /// </summary>
        public void OnPilePressed(int level)
        {
            if (_Done || _Request?.Courtyard == null || !_Request.Courtyard.CanAddCard(level))
                return;
            _ChosenLevel = level;

            if (_Request.Courtyard.IsRowFull(level))
                ShowCoverStep(level);
            else
                Send(level, CourtyardSection.NoSlot);
        }

        /// <summary>
        /// Called by a card of the full row.
        /// </summary>
        public void OnCoverPressed(int coverSlot)
        {
            if (_ChosenLevel == 0)
                return;
            Send(_ChosenLevel, coverSlot);
        }

        /// <summary>
        /// Called by the back button of the cover step.
        /// </summary>
        public void OnBackPressed()
        {
            if (_Done)
                return;
            _ChosenLevel = 0;

            ShowPileStep();
        }

        #endregion

        #region Click Handler

        /// <summary>
        /// Click on a card of the cover step (not the shop handler: it must not open the purchase popup).
        /// </summary>
        private class CoverClickHandler : ICardClickHandler {

            private readonly GameplayUICourtyardChoice _Screen;
            private readonly int _Slot;

            public CoverClickHandler(GameplayUICourtyardChoice screen, int slot)
            {
                _Screen = screen;
                _Slot   = slot;
            }

            public void OnCardClicked(ICard card)
            {
                _Screen.OnCoverPressed(_Slot);
            }
        }

        #endregion
    }
}
