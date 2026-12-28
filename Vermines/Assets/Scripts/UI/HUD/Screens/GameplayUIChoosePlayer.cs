using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine;
using System;
using TMPro;

namespace Vermines.UI.Screen {

    using Vermines.CardSystem.Elements;
    using Vermines.Player;

    /// <summary>
    /// What the player choice screen shows, and what happens when a player is picked.
    /// </summary>
    public class PlayerChoiceRequest {

        /// <summary>
        /// The players that can be picked (one button each).
        /// </summary>
        public List<PlayerController> Players = new();

        /// <summary>
        /// The card concerned by the choice (optional, its sprite is shown when there is no portrait).
        /// </summary>
        public ICard Card;

        /// <summary>
        /// The image shown on the screen (optional, e.g. the god of the player).
        /// </summary>
        public Sprite Portrait;

        /// <summary>
        /// Called with the picked player.
        /// </summary>
        public Action<PlayerController> OnChosen;
    }

    /// <summary>
    /// Screen to choose a player of the game (e.g. Scortopheles: who receives the Maledictus Aurum).
    /// The layout is made in the scene (GameObjects); this script only fills the buttons and sends the choice.
    /// One instance of _ButtonPrefab is created in _ButtonContainer per player, its TMP_Text gets the nickname.
    /// </summary>
    public class GameplayUIChoosePlayer : GameplayUIScreen, IParamReceiver<PlayerChoiceRequest> {

        #region Attributes

        /// <summary>
        /// Parent of the player buttons (with a layout group).
        /// </summary>
        [Header("UI References")]
        [SerializeField]
        private Transform _ButtonContainer;

        /// <summary>
        /// Button created for each player.
        /// </summary>
        [SerializeField]
        private Button _ButtonPrefab;

        /// <summary>
        /// Image that shows the portrait of the request (or the card sprite).
        /// </summary>
        [SerializeField]
        private Image _PortraitImage;

        /// <summary>
        /// The request currently shown.
        /// </summary>
        private PlayerChoiceRequest _Request;

        /// <summary>
        /// The buttons created for the current request.
        /// </summary>
        private readonly List<Button> _SpawnedButtons = new();

        #endregion

        #region Override Methods

        public override void Hide()
        {
            base.Hide();

            ClearButtons();

            _Request = null;
        }

        #endregion

        #region Methods

        public void SetParam(PlayerChoiceRequest request)
        {
            _Request = request;

            if (_PortraitImage != null) {
                Sprite sprite = request?.Portrait != null ? request.Portrait : request?.Card?.Data?.Sprite;

                if (sprite != null)
                    _PortraitImage.sprite = sprite;
            }

            GeneratePlayerButtons();
        }

        private void GeneratePlayerButtons()
        {
            ClearButtons();

            if (_Request == null || _Request.Players == null || _ButtonPrefab == null || _ButtonContainer == null) {
                Debug.LogWarning("[UIChoosePlayer] Request or UI references missing.");

                return;
            }

            foreach (PlayerController player in _Request.Players) {
                if (player == null)
                    continue;
                Button button = Instantiate(_ButtonPrefab, _ButtonContainer);

                button.gameObject.SetActive(true);

                TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);

                if (label != null)
                    label.text = player.NetworkedNickname.Value;
                else
                    Debug.LogWarning("[UIChoosePlayer] No TMP_Text found on button prefab.");
                PlayerController target = player;

                button.onClick.AddListener(() => OnButtonPressed(target));

                _SpawnedButtons.Add(button);
            }
        }

        private void ClearButtons()
        {
            foreach (Button button in _SpawnedButtons) {
                if (button != null)
                    Destroy(button.gameObject);
            }

            _SpawnedButtons.Clear();
        }

        #endregion

        #region Events

        /// <summary>
        /// Called by a player button.
        /// </summary>
        public void OnButtonPressed(PlayerController player)
        {
            if (_Request == null || player == null)
                return;
            Action<PlayerController> callback = _Request.OnChosen;

            // Only the first click counts.
            foreach (Button button in _SpawnedButtons) {
                if (button != null)
                    button.interactable = false;
            }

            callback?.Invoke(player);
        }

        #endregion
    }
}
