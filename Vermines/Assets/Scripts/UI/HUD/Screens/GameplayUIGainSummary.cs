using Fusion;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using Vermines.CardSystem.Enumerations;
using Vermines.Gameplay.Phases.Data;
using Vermines.Player;
using Vermines.CardSystem.Elements;
using Vermines.Core.Player;
using Vermines.Gameplay.Cards.Effect;
using System.Linq;

namespace Vermines.UI.Screen
{
    using Text = TMPro.TMP_Text;

    public partial class GameplayUIGainSummary : GameplayUIScreen, IParamReceiver<GainSummaryData>
    {
        #region Attributes

        [Header("Navigation Buttons")]

        /// <summary>
        /// The turn button.
        /// </summary>
        [InlineHelp, SerializeField]
        protected UnityEngine.UI.Button _CloseButton;

        [Header("Message Source")]

        /// <summary>
        /// The config of the summary message.
        /// </summary>
        [InlineHelp, SerializeField]
        private CardFamily _raceName;

        [Header("Message Text")]

        /// <summary>
        /// The text component of the message.
        /// </summary>
        [InlineHelp, SerializeField]
        protected Text _MessageText;

        private GainSummaryData _summary;

        #endregion

        partial void AwakeUser();
        partial void InitUser();
        partial void ShowUser();
        partial void HideUser();

        #region Override Methods

        /// <summary>
        /// The Unity awake method.
        /// Calls partial method <see cref="AwakeUser"/> to be implemented on the SDK side.
        /// </summary>
        public override void Awake()
        {
            base.Awake();

            AwakeUser();
        }

        private void OnDestroy()
        {
            GameEvents.OnGainPhaseResolved.RemoveListener(OnGainPhaseResolved);
        }

        /// <summary>
        /// The screen init method.
        /// Calls partial method <see cref="InitUser"/> to be implemented on the SDK side.
        /// </summary>
        public override void Init()
        {
            base.Init();

            InitUser();

            GameEvents.OnGainPhaseResolved.AddListenerAndReplay(OnGainPhaseResolved);
        }

        /// <summary>
        /// The screen show method.
        /// Calls partial method <see cref="ShowUser"/> to be implemented on the SDK side.
        /// Will check is the session code is compatible with the party code to toggle the session UI part.
        /// </summary>
        public override void Show()
        {
            base.Show();

            if (Controller.GetLastScreen(out GameplayUIScreen turnScreen) && turnScreen is GameplayUITurn)
            {
                Controller.RemoveLastScreen();
            }

            ShowUser();

            LoadAndAnnounce();
        }

        /// <summary>
        /// The screen hide method.
        /// Calls partial method <see cref="HideUser"/> to be implemented on the SDK side.
        /// </summary>
        public override void Hide()
        {
            base.Hide();

            HideUser();
        }

        #endregion

        #region Methods

        public void SetParam(GainSummaryData param)
        {
            _summary = param;
        }

        public void LoadAndAnnounce()
        {
            _raceName = PlayerController.Local.Statistics.Family;

            LocalizedString localized = new("CultistMessages", _raceName.ToString());

            string msg = localized.GetLocalizedString();

            msg = msg
                .Replace("{baseValue}", _summary.BaseValue.ToString())
                .Replace("{followerValue}", _summary.FollowerValue.ToString())
                .Replace("{total}", _summary.Total.ToString());

            _MessageText.text = msg;
        }

        #endregion

        #region Events

        /// <summary>
        /// Is called when the <see cref="_CloseButton"/> is pressed using SendMessage() from the UI object.
        /// </summary>
        protected virtual void OnCloseButtonPressed()
        {
            Controller.RemoveLastScreen();
            Controller.Hide();

            // An effect of the gain phase (e.g. Proles Caduca) asked for a choice before this summary hid its screen:
            // its screen comes back, and the turn goes on once the choice is made.
            if (EffectPromptState.TryGetCurrent(out EffectPrompt prompt)) {
                WaitForPendingPrompt();

                GameEvents.OnEffectPromptRequested.Invoke(prompt);

                return;
            }

            ContinueTurn();
        }

        /// <summary>
        /// What closing the summary does: next phase, or the table when a played card has an effect to activate.
        /// </summary>
        private void ContinueTurn()
        {
            List<ICard> playedCards = PlayerController.Local.PlayedCards.ToList();

            if (playedCards.Find(c => c.Data.HasEffectOfType(EffectType.Activate)) == null)
            {
                GameEvents.OnAttemptNextPhase.Invoke();

                Controller.Hide<GameplayUIGainSummary>();
            }
            else
                Controller.Show<GameplayUITable>();
        }

        private void WaitForPendingPrompt()
        {
            StopWaitingForPrompt();

            GameEvents.OnEffectPromptClosed.AddListener(OnPendingPromptClosed);
            GameEvents.OnTurnTimerExpired.AddListener(StopWaitingForPrompt);
            GameEvents.OnPhaseChanged.AddListener(OnPhaseChangedWhileWaiting);
        }

        private void StopWaitingForPrompt()
        {
            GameEvents.OnEffectPromptClosed.RemoveListener(OnPendingPromptClosed);
            GameEvents.OnTurnTimerExpired.RemoveListener(StopWaitingForPrompt);
            GameEvents.OnPhaseChanged.RemoveListener(OnPhaseChangedWhileWaiting);
        }

        private void OnPendingPromptClosed(EffectPromptKind kind)
        {
            StopWaitingForPrompt();
            ContinueTurn();
        }

        private void OnPhaseChangedWhileWaiting(Vermines.Gameplay.Phases.Enumerations.PhaseType phase)
        {
            StopWaitingForPrompt();
        }

        private void OnGainPhaseResolved(PlayerRef player, GainSummaryData summary)
        {
            if (Controller == null)
            {
                Debug.LogError("[GameplayUIGainSummary] Controller not assigned.");
                return;
            }

            Controller.GetActiveScreen(out GameplayUIScreen lastScreen);

            // Over the turn banner: come back to the screen the banner hid (courtyard, market...), not to the banner.
            if (lastScreen is GameplayUITurn && !Controller.GetLastScreen(out lastScreen))
                lastScreen = null;
            Controller.ShowWithParams<GameplayUIGainSummary, GainSummaryData>(summary, lastScreen);
        }

        #endregion
    }
}
