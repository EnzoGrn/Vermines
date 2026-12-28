using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Fusion;

namespace Vermines.Player {

    using Vermines.CardSystem.Elements;
    using Vermines.CardSystem.Data;
    using Vermines.UI.Screen;
    using Vermines.UI;

    /// <summary>
    /// Cards that an effect puts in the game of a player, or removes from it (e.g. Maledictus Aurum, placed by the god Scortopheles).
    /// </summary>
    public partial class PlayerController {

        #region Getters

        /// <summary>
        /// Every card of the player: hand, deck, discard, tool discard, played cards and equipments (not the graveyard).
        /// On a client the networked piles are used, so the result can be one tick late: the state authority checks again.
        /// </summary>
        public IEnumerable<ICard> CardsInGame()
        {
            return _HandCache
                .Concat(_DeckCache)
                .Concat(_DiscardCache)
                .Concat(_ToolDiscardCache)
                .Concat(_PlayedCardsCache)
                .Concat(_EquipmentsCache)
                .Where(card => card != null);
        }

        /// <summary>
        /// Number of cards with this name in the game of the player (see CardsInGame).
        /// </summary>
        public int CountCardsInGame(string cardName)
        {
            return CardsInGame().Count(card => card.Data != null && card.Data.Name == cardName);
        }

        /// <summary>
        /// True when the card is in any pile of the player, graveyard included.
        /// </summary>
        public bool HoldsCard(ICard card)
        {
            return card != null && (CardsInGame().Contains(card) || _GraveyardCache.Contains(card));
        }

        #endregion

        #region Methods

        /// <summary>
        /// State authority only: removes the card from every pile of the player, it leaves the game.
        /// </summary>
        public void RemoveCardFromGame(ICard card)
        {
            if (!HasStateAuthority || card == null)
                return;
            if (_HandCache.Contains(card))
                WriteHand(_HandCache.Where(c => c != card).ToList());
            if (_DeckCache.Contains(card))
                WriteDeck(_DeckCache.Where(c => c != card).ToList());
            if (_DiscardCache.Contains(card))
                WriteDiscard(_DiscardCache.Where(c => c != card).ToList());
            if (_ToolDiscardCache.Contains(card))
                WriteToolDiscard(_ToolDiscardCache.Where(c => c != card).ToList());
            if (_PlayedCardsCache.Contains(card))
                WritePlayedCards(_PlayedCardsCache.Where(c => c != card).ToList());
            if (_EquipmentsCache.Contains(card))
                WriteEquipments(_EquipmentsCache.Where(c => c != card).ToList());
            if (_GraveyardCache.Contains(card))
                WriteGraveyard(_GraveyardCache.Where(c => c != card).ToList());
        }

        /// <summary>
        /// State authority only: places a card in the discard of this player, given by another player.
        /// </summary>
        public void ReceiveGivenCard(ICard card, PlayerRef giver)
        {
            if (!HasStateAuthority || card == null)
                return;
            AddCardToDiscard(card);

            RPC_CardGiven(card.ID, giver.RawEncoded);
        }

        /// <summary>
        /// Opens the screen to choose a player (owner of the request only).
        /// </summary>
        public void ShowPlayerChoice(PlayerChoiceRequest request)
        {
            GameplayUIController uiController = GameplayUI;

            if (uiController == null || request == null)
                return;
            uiController.GetActiveScreen(out GameplayUIScreen origin);
            uiController.ShowWithParams<GameplayUIChoosePlayer, PlayerChoiceRequest>(request, origin is GameplayUIChoosePlayer ? null : origin);
        }

        /// <summary>
        /// Closes the screen to choose a player, if it's open.
        /// </summary>
        public void HidePlayerChoice()
        {
            GameplayUIController uiController = GameplayUI;

            if (uiController != null)
                uiController.Hide<GameplayUIChoosePlayer>();
        }

        #endregion

        #region RPCs

        /// <summary>
        /// Every peer learns who gave the card (the state authority already wrote the discard).
        /// </summary>
        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        public void RPC_CardGiven(int cardId, int giverRaw)
        {
            ICard card = CardSetDatabase.Instance.GetCardByID(cardId);

            if (card == null) {
                Debug.LogError($"[SERVER]: Player {Object.InputAuthority} received a card that doesn't exist ({cardId}).");

                return;
            }

            PlayerRef giver = PlayerRef.FromEncoded(giverRaw);

            card.Owner   = Object.InputAuthority;
            card.GivenBy = giver;

            GameEvents.OnPlayerUpdated.Invoke(this);
            GameEvents.OnCardGiven.Invoke(card, giver);
        }

        #endregion
    }
}
