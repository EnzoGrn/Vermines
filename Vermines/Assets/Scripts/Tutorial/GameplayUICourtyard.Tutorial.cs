namespace Vermines.UI.Screen {

    using Vermines.Tutorial.Integration;
    using Vermines.CardSystem.Elements;

    using CelticEdge.Tutorial;

    public partial class GameplayUICourtyard {

        /// <summary>
        /// "shop_opened" / "shop_closed" with the arg courtyard, as the market screen does.
        /// </summary>
        partial void ShowUser()
        {
            if (TutorialMatch.IsActive)
                TutorialEventBus.Publish(VerminesTutorialEvents.ShopOpened, "courtyard");
        }

        partial void HideUser()
        {
            if (TutorialMatch.IsActive)
                TutorialEventBus.Publish(VerminesTutorialEvents.ShopClosed, "courtyard");
        }

        /// <summary>
        /// "card_clicked" with the card: choosing a pennant is the click on a courtyard card of the old shop.
        /// </summary>
        partial void CardChosenUser(ICard card)
        {
            if (card != null && TutorialMatch.IsActive)
                TutorialEventBus.Publish(VerminesTutorialEvents.CardClicked, TutorialCardIds.Key(card), card.ID);
        }
    }
}
