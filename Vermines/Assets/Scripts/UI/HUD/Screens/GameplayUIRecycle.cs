using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Vermines.CardSystem.Enumerations;
using Vermines.CardSystem.Elements;
using Vermines.Player;
using Vermines.UI.Card;
using Vermines.UI.Utils;

namespace Vermines.UI.Screen
{

    public class GameplayUIRecycle : GameplayUIScreen
    {
        #region Attributes

        private ICardClickHandler _previousClickHandler;
        private RecycleClickHandler _recycleHandler;

        [SerializeField] private Button validateButton;
        [SerializeField] private Button cancelButton;

        [SerializeField] private TMP_Text eloquenceText;
        [SerializeField] private TMP_Text soulsText;
        [SerializeField] private TMP_Text cardCountText;

        // Merchant Image depends on the player faction
        [SerializeField] private Image merchantImage;
        private bool _merchantImageInitialized = false;

        #endregion

        #region Override Methods

        /// <summary>
        /// The Unity awake method.
        /// </summary>
        public override void Awake()
        {
            base.Awake();
        }

        /// <summary>
        /// The screen init method.
        /// </summary>
        public override void Init()
        {
            base.Init();

            _recycleHandler = new RecycleClickHandler();
        }

        /// <summary>
        /// The screen show method.
        /// </summary>
        public override void Show()
        {
            base.Show();

            _recycleHandler.OnSelectionChanged += RefreshUI;

            List<GameObject> playerCards = PlayerController.Local.Context.HandManager.HandCards;

            // Get the previous click handler to restore it later
            if (playerCards.Count > 0)
                _previousClickHandler = playerCards[0].GetComponent<CardDisplay>().GetClickHandler();

            foreach (var cardGO in playerCards)
            {
                if (!cardGO.TryGetComponent<CardDisplay>(out var card)) continue;

                if (card.Card?.Data.Type == CardType.Tools && card.Card?.Data.CanBeRecycled() == true)
                    card.SetClickHandler(_recycleHandler);
                else // Tutorial: a click on a card that cannot be recycled is explained (null outside a lesson).
                    card.SetClickHandler(Vermines.Tutorial.Integration.TutorialGameHooks.RefusedRecycleClickHandler(card.Card));
            }

            validateButton.onClick.AddListener(OnButtonValidate);
            cancelButton.onClick.AddListener(OnButtonCancel);

            RefreshUI();
        }

        /// <summary>
        /// The screen hide method.
        /// </summary>
        public override void Hide()
        {
            base.Hide();

            validateButton.onClick.RemoveListener(OnButtonValidate);
            cancelButton.onClick.RemoveListener(OnButtonCancel);
        }

        #endregion

        #region Methods

        private void RefreshUI()
        {
            if (!_merchantImageInitialized)
            {
                CardFamily family = PlayerController.Local.Statistics.Family;
                merchantImage.sprite = UISpriteLoader.GetDefaultSprite(CardType.Partisan, family, "Merchant");
                _merchantImageInitialized = true;
            }

            // Update totals
            int totalEloquence = _recycleHandler.GetTotalEloquence();
            int totalSouls = _recycleHandler.GetTotalSouls();
            int cardCount = _recycleHandler.SelectedCards.Count;

            // Skip a text that isn't assigned instead of stopping the screen.
            if (cardCountText)
                cardCountText.text = cardCount.ToString();
            if (eloquenceText)
                eloquenceText.text = totalEloquence.ToString();
            if (soulsText)
                soulsText.text = totalSouls.ToString();
        }

        private void CleanupAndClose()
        {
            List<GameObject> playerCards = PlayerController.Local.Context.HandManager.HandCards;
            foreach (var cardGO in playerCards)
            {
                CardDisplay card = cardGO.GetComponent<CardDisplay>();
                card.SetSelected(false);
                card.SetClickHandler(_previousClickHandler);
            }
            _recycleHandler.ClearSelection();
            _recycleHandler.OnSelectionChanged -= RefreshUI;

            Controller.Hide();
        }

        #endregion

        #region Events

        private void OnButtonValidate()
        {
            // Closes the screen before sending the requests: on the host (and in a lesson) a recycle is processed at once,
            // and a screen opened by a recycle effect (choice, prompt) must not be the one closed here.
            List<ICard> selectedCards = new(_recycleHandler.SelectedCards);

            CleanupAndClose();

            foreach (ICard card in selectedCards)
                PlayerController.Local.OnRecycle(card.ID);
        }

        private void OnButtonCancel()
        {
            CleanupAndClose();
        }

        #endregion
    }
}
