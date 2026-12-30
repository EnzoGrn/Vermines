using Fusion;
using System;
using System.Collections.Generic;
using Vermines.CardSystem.Elements;
using Vermines.Gameplay.Cards.Effect;
using Vermines.Gameplay.Errors;
using Vermines.Gameplay.Phases.Data;
using Vermines.Gameplay.Phases.Enumerations;
using Vermines.Player;
using Vermines.ShopSystem.Enumerations;
using Vermines.UI.Shop;

public static class GameEvents
{
    // --- Initialize ---
    public static readonly LatestValueEvent OnGameInitialized = new("OnGameInitialized");
    // --- GENERAL ---
    public static readonly TrackedEvent OnAttemptNextPhase = new("OnAttemptNextPhase");
    public static readonly TrackedEvent<ICard> OnCardDrawn = new("OnCardDrawn");
    public static readonly TrackedEvent<PhaseType> OnPhaseChanged = new("OnPhaseChanged");
    public static readonly TrackedEvent<int> OnTurnChanged = new("OnTurnChanged");
    public static readonly TrackedEvent OnPlayerInitialized = new("OnPlayerInitialized");
    public static readonly TrackedEvent<PlayerController> OnPlayerUpdated = new("OnPlayerUpdated");
    public static readonly TrackedEvent<PlayerRef, PlayerRef> OnPlayerWin = new("OnPlayerWin");
    public static readonly LatestValueEvent<PlayerRef, GainSummaryData> OnGainPhaseResolved = new("OnGainPhaseResolved");
    public static readonly TrackedEvent<GameActionError, string> OnActionRefused = new("OnActionRefused");

    /// <summary>Whole seconds left in the current turn. -1 = no timer running.</summary>
    public static readonly TrackedEvent<int> OnTurnTimerChanged = new("OnTurnTimerChanged");

    /// <summary>Raised on every client when the turn is ended by the timer.</summary>
    public static readonly TrackedEvent OnTurnTimerExpired = new("OnTurnTimerExpired");

    // --- CARD PLAYING ---
    public static readonly TrackedEvent<ICard> OnCardPlayedRequested = new("OnCardPlayedRequested");
    public static readonly TrackedEvent<ICard> OnCardPlayed = new("OnCardPlayed");

    // --- CARD SACRIFICE ---
    public static readonly TrackedEvent<ICard> OnCardSacrificedRequested = new("OnCardSacrificedRequested");

    public static readonly TrackedEvent<ICard> OnCardSacrificed = new("OnCardSacrificed");

    // --- CARD RECYCLING ---
    public static readonly TrackedEvent<ICard> OnCardRecycled = new("OnCardRecycled");

    // --- CARD DISCARD ---
    public static readonly TrackedEvent<ICard> OnCardDiscarded = new("OnCardDiscarded");

    // --- Given / destroyed cards (Maledictus Aurum) ---
    // Raised on every peer: card (its Owner is the receiver), giver.
    public static readonly TrackedEvent<ICard, PlayerRef> OnCardGiven = new("OnCardGiven");
    // Raised on every peer when a card is removed from the game by an effect: card, player who held it.
    public static readonly TrackedEvent<ICard, PlayerRef> OnCardDestroyed = new("OnCardDestroyed");

    // --- CARD UI EVENTS ---
    public static readonly TrackedEvent<ICard, int> OnCardClicked = new("OnCardClicked");
    public static readonly TrackedEvent<ShopType, int> OnShopSlotClicked = new("OnShopSlotClicked");

    // --- SHOP EVENTS ---
    public static readonly Dictionary<ShopType, TrackedEvent<int, ICard>> OnShopsEvents = new();
    public static readonly TrackedEvent<ShopType, int> OnCardPurchaseRequested = new("OnCardPurchaseRequested");
    public static readonly TrackedEvent<ShopType, int> OnCardPurchased = new("OnCardPurchased");
    public static readonly TrackedEvent<ICard> OnEquipmentCardPurchased = new("OnEquipmentCardPurchased");
    public static readonly TrackedEvent<ShopType, int> OnShopCardReplaced = new("OnShopCardReplaced");
    public static readonly TrackedEvent<ShopType, List<ShopCardEntry>> OnShopUpdated = new("OnShopUpdated");
    public static readonly TrackedEvent<ShopType, Dictionary<int, ICard>> OnShopRefilled = new("OnShopRefilled");

    // --- CARD EFFECTS ---
    public static readonly TrackedEvent<ICard> OnEffectSelectCard = new("OnEffectSelectCard");

    /// <summary>
    /// Raised when an effect resolves without doing anything because it has no
    /// valid target. Arguments: the card whose effect was skipped, and the
    /// EffectTable localization key of the reason.
    /// </summary>
    public static readonly TrackedEvent<ICard, string> OnEffectSkipped = new("OnEffectSkipped");

    /// <summary>
    /// Raised by an effect that needs a choice from the local player.
    /// The UI (EffectPromptPresenter) decides which screen to show.
    /// </summary>
    public static readonly TrackedEvent<EffectPrompt> OnEffectPromptRequested = new("OnEffectPromptRequested");

    /// <summary>
    /// Raised by an effect once its choice is made, so the UI can close the prompt.
    /// </summary>
    public static readonly TrackedEvent<EffectPromptKind> OnEffectPromptClosed = new("OnEffectPromptClosed");

    /// <summary>
    /// Raised by the Spend screen when the player presses Done, with the amount
    /// typed. The effect validates it (the prompt stays open if it is invalid).
    /// </summary>
    public static readonly TrackedEvent<int> OnEffectSpendSubmitted = new("OnEffectSpendSubmitted");

    /// <summary>
    /// Raised by an effect that wants the local player to see a shop section
    /// (e.g. a free card). Non-blocking: the player can leave the shop.
    /// </summary>
    public static readonly TrackedEvent<ShopType> OnShopOpenRequested = new("OnShopOpenRequested");


    public static readonly TrackedEvent<ICard> OnCardReborned = new("OnCardReborned");

    // --- DISCARD PILE ---
    public static readonly TrackedEvent OnDiscardShuffled = new("OnDiscardShuffled");

    static GameEvents()
    {
        foreach (ShopType shopType in Enum.GetValues(typeof(ShopType)))
        {
            OnShopsEvents[shopType] = new TrackedEvent<int, ICard>($"OnShopsEvents[{shopType}]");
        }
    }

    // --- HELPERS / INVOKERS ---

    public static void InvokeOnDrawCard(ICard card)
    {
        OnCardDrawn.Invoke(card);
    }

    public static void InvokeOnCardPurchaseRequested(ShopType shopType, int cardId)
    {
        OnCardPurchaseRequested.Invoke(shopType, cardId);
    }

    public static void InvokeOnPlayerWin(PlayerRef winnerRef, PlayerRef localPlayerRef)
    {
        OnPlayerWin.Invoke(winnerRef, localPlayerRef);
    }
}
