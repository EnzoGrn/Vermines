using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using Fusion;

namespace Vermines.UI.Screen {

    using Vermines.Gameplay.Cards.Effect;
    using Vermines.GameDesign.Courtyard;
    using Vermines.CardSystem.Data.Effect;
    using Vermines.ShopSystem.Enumerations;
    using Vermines.ShopSystem.Data;
    using Vermines.CardSystem.Elements;
    using Vermines.UI.Courtyard;
    using Vermines.UI.Utils;
    using Vermines.Player;

    /// <summary>
    /// Screen shown when the camera reaches the courtyard: the bard invites the player to click the signboard.
    /// </summary>
    /// <remarks>
    /// When one of the player's cards lowers the courtyard prices (Mercator, Dracoleon...), that partisan speaks instead of the bard.
    /// A click on the signboard (<see cref="CourtyardSignboard"/>) moves the camera to it, then opens <see cref="GameplayUICourtyard"/>.
    /// Without a signboard in the loaded environment, the courtyard screen opens at once.
    /// </remarks>
    public partial class GameplayUICourtyardEntrance : GameplayUIScreen {

        #region Attributes

        /// <summary>
        /// The view of the entrance (speaker, bubble, click area).
        /// </summary>
        [Header("References")]
        [SerializeField]
        private PUI_CourtyardEntrance _Entrance;

        /// <summary>
        /// Part of the camera travel after which the courtyard screen opens (0 = at the click, 1 = once framed).
        /// </summary>
        [Header("Signboard")]
        [SerializeField, Range(0f, 1f)]
        private float _OpenAtProgress = 0.8f;

        /// <summary>
        /// Longest wait for the camera before the courtyard screen opens anyway, in seconds.
        /// </summary>
        [SerializeField]
        private float _MaxCameraWait = 4f;

        /// <summary>
        /// Frames in a row the camera must stand still before the speaker comes.
        /// </summary>
        [SerializeField]
        private int _StillFrames = 4;

        /// <summary>
        /// Largest move of the camera in one frame that still counts as standing still, in meters.
        /// </summary>
        [SerializeField]
        private float _StillDistance = 0.003f;

        /// <summary>
        /// Largest turn of the camera in one frame that still counts as standing still, in degrees.
        /// </summary>
        [SerializeField]
        private float _StillAngle = 0.05f;

        /// <summary>
        /// Text of the partisan who offers a card when the localization has none.
        /// </summary>
        [Header("Fallback texts")]
        [SerializeField, TextArea]
        private string _FreeText = "Grâce à moi, un Partisan vous est offert ! Cliquez sur le panneau pour le choisir.";

        /// <summary>
        /// The view of the entrance, for the tutorial targets.
        /// </summary>
        public PUI_CourtyardEntrance Entrance => _Entrance;

        private Coroutine _Opening;

        private Coroutine _Intro;

        #endregion

        #region Partial Methods

        partial void ShowUser();

        partial void HideUser();

        #endregion

        #region Override Methods

        public override void Init()
        {
            base.Init();

            if (_Entrance == null) {
                Debug.LogError($"[{nameof(GameplayUICourtyardEntrance)}] The entrance view is not set.", this);

                return;
            }
            _Entrance.BoardClicked += OnBoardClicked;
            _Entrance.BoardHovered += OnBoardHovered;
        }

        public override void Show()
        {
            base.Show();

            StopOpening();
            StopIntro();

            CourtyardSignboard board = CourtyardSignboard.Current;

            if (board == null || _Entrance == null) {
                // No signboard in this environment: straight to the courtyard.
                StartCoroutine(OpenCourtyardNextFrame());

                return;
            }
            board.Release();
            board.Refresh();

            // The speaker comes once the camera stands still at the courtyard (back from the board, or after its travel).
            _Entrance.HideInstant();
            _Intro = StartCoroutine(IntroWhenSettled(board));

            ShowUser();
        }

        public override void Hide()
        {
            StopOpening();
            StopIntro();

            if (CourtyardSignboard.Current != null)
                CourtyardSignboard.Current.SetHighlighted(false);
            base.Hide();

            HideUser();
        }

        #endregion

        #region Unity Methods

        private void LateUpdate()
        {
            if (IsShowing && _Opening == null)
                UpdateHitArea();
        }

        #endregion

        #region Methods

        /// <summary>
        /// Keeps the click area on the signboard (the camera may still settle after its travel).
        /// </summary>
        private void UpdateHitArea()
        {
            CourtyardSignboard board = CourtyardSignboard.Current;

            if (_Entrance == null)
                return;
            if (board == null) {
                _Entrance.PlaceHitArea(default, false);

                return;
            }
            bool visible = board.TryGetScreenRect(board.GetViewCamera(), out Rect rect);

            _Entrance.PlaceHitArea(rect, visible);
        }

        private IEnumerator IntroWhenSettled(CourtyardSignboard board)
        {
            Camera     camera   = board != null ? board.GetViewCamera() : null;
            Transform  view     = camera != null ? camera.transform : null;
            Vector3    position = view != null ? view.position : Vector3.zero;
            Quaternion rotation = view != null ? view.rotation : Quaternion.identity;
            float      waited   = 0f;
            int        still    = 0;

            // Still = no blend and the view moved less than a few millimeters for several frames in a row.
            while (board != null && view != null && waited < _MaxCameraWait && still < _StillFrames) {
                yield return null;

                waited += Time.unscaledDeltaTime;

                bool moved = (view.position - position).sqrMagnitude > _StillDistance * _StillDistance || Quaternion.Angle(view.rotation, rotation) > _StillAngle;

                still    = board.IsCameraBlending() || moved ? 0 : still + 1;
                position = view.position;
                rotation = view.rotation;
            }
            _Intro = null;

            PlayIntro();
        }

        private void PlayIntro()
        {
            ICard speaker = FindReductionSource(out bool free);

            if (speaker != null)
                _Entrance.PlayIntro(GetPortrait(speaker), GetSpeakerText(free));
            else
                _Entrance.PlayIntro(_Entrance.DefaultSpeaker, CourtyardLocalization.Get(CourtyardLocalization.EntranceHintKey, _Entrance.DefaultText));
            UpdateHitArea();
        }

        private void StopIntro()
        {
            if (_Intro == null)
                return;
            StopCoroutine(_Intro);

            _Intro = null;
        }

        private IEnumerator OpenCourtyardNextFrame()
        {
            // Opening another screen from inside Show would confuse the controller's active screen.
            yield return null;

            OpenCourtyard();
        }

        private IEnumerator OpenWhenFramed(CourtyardSignboard board)
        {
            float waited = 0f;

            while (board != null && waited < _MaxCameraWait && board.GetFocusProgress() < _OpenAtProgress) {
                waited += Time.unscaledDeltaTime;

                yield return null;
            }
            _Opening = null;

            OpenCourtyard();
        }

        private void OpenCourtyard()
        {
            if (Controller != null)
                Controller.Show<GameplayUICourtyard>(this);
        }

        private void StopOpening()
        {
            if (_Opening == null)
                return;
            StopCoroutine(_Opening);

            _Opening = null;
        }

        /// <summary>
        /// The first card of the local player (played cards, then equipments) whose effect lowers the courtyard prices
        /// or offers a courtyard card, during the player's turn.
        /// </summary>
        /// <param name="free">True when the effect offers a card.</param>
        private static ICard FindReductionSource(out bool free)
        {
            free = false;

            PlayerController player = PlayerController.Local;

            if (player == null || player.Object == null || !GameplayUICourtyard.CanBuy())
                return null;
            PlayerRef me             = player.Object.InputAuthority;
            ICard     reductionCard  = null;
            ICard     freeCard       = null;
            int       reductionRank  = int.MaxValue;
            int       freeRank       = int.MaxValue;
            bool      courtyardFree  = IsCourtyardFree();

            // Only the discounts really applied now (a passive starts with the turn), copied ones included (Dracoleon, Proles Caduca).
            foreach (CourtyardDiscountTracker.Discount discount in CourtyardDiscountTracker.Discounts) {
                if (discount.Player != me || discount.Runner != player.Runner)
                    continue;
                int rank = GetTableRank(player, discount.Source);

                if (rank < 0)
                    continue;
                if (discount.Free) {
                    if (!courtyardFree)
                        continue;
                    if (rank < freeRank) {
                        freeCard = discount.Source;
                        freeRank = rank;
                    }
                } else if (discount.Amount > 0) {
                    if (rank < reductionRank) {
                        reductionCard = discount.Source;
                        reductionRank = rank;
                    }
                }
            }
            if (freeCard != null) {
                free = true;

                return freeCard;
            }

            return reductionCard;
        }

        /// <summary>
        /// Position of a card on the player's table (played cards first, then equipments), -1 when it is not there.
        /// </summary>
        private static int GetTableRank(PlayerController player, ICard card)
        {
            if (card == null)
                return -1;
            IReadOnlyList<ICard>[] lists = { player.PlayedCards, player.Equipments };

            for (int list = 0; list < lists.Length; list++) {
                if (lists[list] == null)
                    continue;
                for (int i = 0; i < lists[list].Count; i++) {
                    if (lists[list][i] != null && lists[list][i].ID == card.ID)
                        return list * 1000 + i;
                }
            }

            return -1;
        }

        private static bool IsCourtyardFree()
        {
            var section = GameplayUICourtyard.GetSection();

            if (section == null)
                return false;
            foreach (int level in CourtyardSection.Levels) {
                foreach (ICard card in section.GetVisibleCards(level)) {
                    if (card?.Data != null && card.Data.IsFree)
                        return true;
                }
            }

            return false;
        }

        private static Sprite GetPortrait(ICard card)
        {
            var data = card.Data;

            return data.Sprite != null ? data.Sprite : UISpriteLoader.GetDefaultSprite(data.Type, data.Family, data.SpriteName);
        }

        /// <summary>
        /// Text of the speaker: the usual invitation, or the free card offer (the amount of the discounts is not told,
        /// one partisan speaks for all of them).
        /// </summary>
        private string GetSpeakerText(bool free)
        {
            if (free)
                return CourtyardLocalization.Get(CourtyardLocalization.EntranceFreeKey, _FreeText);
            return CourtyardLocalization.Get(CourtyardLocalization.EntranceHintKey, _Entrance.DefaultText);
        }

        #endregion

        #region Events

        private void OnBoardClicked()
        {
            CourtyardSignboard board = CourtyardSignboard.Current;

            if (_Opening != null)
                return;
            if (board == null) {
                OpenCourtyard();

                return;
            }
            board.SetHighlighted(false);
            board.Focus();

            if (_Entrance != null)
                _Entrance.PlayExit();
            _Opening = StartCoroutine(OpenWhenFramed(board));
        }

        private void OnBoardHovered(bool hovered)
        {
            if (CourtyardSignboard.Current != null && _Opening == null)
                CourtyardSignboard.Current.SetHighlighted(hovered);
        }

        #endregion
    }
}
