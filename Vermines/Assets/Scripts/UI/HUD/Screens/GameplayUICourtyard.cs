using System.Collections.Generic;
using UnityEngine;

namespace Vermines.UI.Screen {

    using Vermines.ShopSystem.Enumerations;
    using Vermines.GameDesign.Courtyard;
    using Vermines.CardSystem.Elements;
    using Vermines.ShopSystem.Data;
    using Vermines.UI.Courtyard;
    using Vermines.Player;

    /// <summary>
    /// Screen of the courtyard: shows <see cref="PUI_Courtyard"/> with the courtyard of the game.
    /// </summary>
    /// <remarks>
    /// Opened by the camera when it reaches the courtyard (<see cref="CamManager"/>) and by the effects that open the courtyard
    /// (<see cref="GameEvents.OnShopOpenRequested"/>). A purchase goes through <see cref="GameEvents.InvokeOnCardPurchaseRequested"/>,
    /// like the market: the server checks it, then the courtyard is refreshed by the shop events.
    /// The view is also refreshed when the courtyard, the eloquence of the player or the turn changes (reductions, free cards...).
    /// </remarks>
    public partial class GameplayUICourtyard : GameplayUIScreen {

        #region Attributes

        /// <summary>
        /// The courtyard view.
        /// </summary>
        [Header("References")]
        [SerializeField]
        private PUI_Courtyard _Courtyard;

        /// <summary>
        /// The courtyard view, for the tutorial targets.
        /// </summary>
        public PUI_Courtyard Courtyard => _Courtyard;

        private int _Signature;

        #endregion

        #region Partial Methods

        partial void ShowUser();

        partial void HideUser();

        partial void CardChosenUser(ICard card);

        #endregion

        #region Override Methods

        public override void Init()
        {
            base.Init();

            if (_Courtyard == null) {
                Debug.LogError($"[{nameof(GameplayUICourtyard)}] The courtyard view is not set.", this);

                return;
            }
            _Courtyard.BuyRequested   += OnBuyRequested;
            _Courtyard.CardChosen     += OnCardChosen;
            _Courtyard.CloseRequested += OnCloseRequested;
        }

        public override void Show()
        {
            base.Show();

            // At the courtyard without the signboard framed (given back after a banner, opened by an effect): frame it.
            CourtyardSignboard board = CourtyardSignboard.Current;

            if (board != null && !board.IsFocused && board.IsCameraAtCourtyard())
                board.Focus();

            if (_Courtyard != null) {
                _Courtyard.CancelChoice();
                _Courtyard.ResetAnimations();
            }
            Refresh();

            GameEvents.OnShopRefilled.AddListener(OnShopRefilled);
            GameEvents.OnCardPurchased.AddListener(OnCardPurchased);

            ShowUser();
        }

        public override void Hide()
        {
            GameEvents.OnShopRefilled.RemoveListener(OnShopRefilled);
            GameEvents.OnCardPurchased.RemoveListener(OnCardPurchased);

            if (_Courtyard != null)
                _Courtyard.CancelChoice();
            base.Hide();

            HideUser();
        }

        #endregion

        #region Unity Methods

        private void Update()
        {
            // Reductions, free cards, eloquence and turn changes raise no shop event: refresh when they change.
            if (IsShowing && ComputeSignature() != _Signature)
                Refresh();
        }

        private void OnDestroy()
        {
            GameEvents.OnShopRefilled.RemoveListener(OnShopRefilled);
            GameEvents.OnCardPurchased.RemoveListener(OnCardPurchased);
        }

        #endregion

        #region Methods

        /// <summary>
        /// Shows the current courtyard of the game.
        /// </summary>
        public void Refresh()
        {
            _Signature = ComputeSignature();

            if (_Courtyard == null)
                return;
            CourtyardSection section = GetSection();

            if (section == null)
                return;
            _Courtyard.Refresh(section, GetEloquence(), CanBuy());
        }

        /// <summary>
        /// The courtyard of the game, null outside a game.
        /// </summary>
        public static CourtyardSection GetSection()
        {
            var shop = PlayerController.Local != null ? PlayerController.Local.Context?.GameplayMode?.Shop : null;

            if (shop?.Sections == null || !shop.Sections.TryGetValue(ShopType.Courtyard, out var section))
                return null;
            return section as CourtyardSection;
        }

        /// <summary>
        /// Eloquence of the local player, -1 outside a game.
        /// </summary>
        public static int GetEloquence()
        {
            return PlayerController.Local != null ? PlayerController.Local.Statistics.Eloquence : -1;
        }

        /// <summary>
        /// True during the turn of the local player.
        /// </summary>
        public static bool CanBuy()
        {
            var gameplay = PlayerController.Local != null ? PlayerController.Local.Context?.GameplayMode : null;

            return gameplay != null && gameplay.IsMyTurn;
        }

        /// <summary>
        /// Everything the view shows: cards of each slot, their cost, the eloquence of the player and their turn.
        /// </summary>
        public static int ComputeSignature()
        {
            unchecked {
                int hash = 17;

                hash = hash * 31 + GetEloquence();
                hash = hash * 31 + (CanBuy() ? 1 : 0);

                CourtyardSection section = GetSection();

                if (section == null)
                    return hash;
                foreach (int level in CourtyardSection.Levels) {
                    var row = section.GetRow(level);

                    hash = hash * 31 + (row?.Count ?? -1);

                    if (row == null)
                        continue;
                    foreach (var stack in row) {
                        if (stack == null)
                            continue;
                        hash = hash * 31 + stack.Count;

                        foreach (ICard card in stack) {
                            if (card?.Data == null)
                                continue;
                            hash = hash * 31 + card.ID;
                            hash = hash * 31 + card.Data.CurrentEloquence;
                            hash = hash * 31 + (card.Data.IsFree ? 1 : 0);
                        }
                    }
                }

                return hash;
            }
        }

        #endregion

        #region Events

        private void OnBuyRequested(ICard card)
        {
            if (card == null)
                return;
            GameEvents.InvokeOnCardPurchaseRequested(ShopType.Courtyard, card.ID);
        }

        private void OnCardChosen(ICard card)
        {
            CardChosenUser(card);
        }

        private void OnCloseRequested()
        {
            if (Controller == null)
                return;
            // Opened from the signboard: back to the entrance, the camera leaves the signboard.
            if (CourtyardSignboard.Current != null && CourtyardSignboard.Current.IsFocused)
                Controller.Show<GameplayUICourtyardEntrance>(this);
            else
                Controller.Hide();
        }

        private void OnShopRefilled(ShopType shopType, Dictionary<int, ICard> cards)
        {
            if (shopType == ShopType.Courtyard)
                Refresh();
        }

        private void OnCardPurchased(ShopType shopType, int cardId)
        {
            if (shopType == ShopType.Courtyard)
                Refresh();
        }

        #endregion
    }
}
