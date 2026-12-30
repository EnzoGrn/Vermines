namespace Vermines.Player {

    using Vermines.UI.Screen;
    using Vermines.UI;

    /// <summary>
    /// Courtyard screens of the local player (e.g. choose the pile and the card to cover when an effect adds a card).
    /// </summary>
    public partial class PlayerController {

        #region Courtyard

        /// <summary>
        /// Opens the screen to choose where the card goes in the courtyard (owner of the request only).
        /// </summary>
        public void ShowCourtyardChoice(CourtyardChoiceRequest request)
        {
            GameplayUIController uiController = GameplayUI;

            if (uiController == null || request == null)
                return;
            uiController.GetActiveScreen(out GameplayUIScreen origin);
            uiController.ShowWithParams<GameplayUICourtyardChoice, CourtyardChoiceRequest>(request, origin is GameplayUICourtyardChoice ? null : origin);
        }

        /// <summary>
        /// Closes the courtyard choice screen, if it's open.
        /// </summary>
        public void HideCourtyardChoice()
        {
            GameplayUIController uiController = GameplayUI;

            if (uiController != null)
                uiController.Hide<GameplayUICourtyardChoice>();
        }

        #endregion
    }
}
