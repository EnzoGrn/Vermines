using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using Fusion;

namespace Vermines.Gameplay.Cards.Effect {

    using Vermines.ShopSystem.Enumerations;
    using Vermines.Tutorial.Integration;
    using Vermines.CardSystem.Data.Effect;
    using Vermines.ShopSystem.Data;
    using Vermines.UI.Screen;
    using Vermines.Player;

    /// <summary>
    /// Reveals the next card of a courtyard pile (rule of the two piles: pile I and pile II, 4 slots max per row).
    /// The player chooses the pile, then, when its row is full, the card to cover (GameplayUICourtyardChoice).
    /// An empty pile can't be chosen; when both piles are empty nothing opens and the sub effect is played.
    /// Flow: Play (owner: choice screen) -> OnRequestNewCardInCourtyard (state authority adds the card on every peer)
    /// -> NetworkEventCardEffect -> NetworkEventFunction (sub effect on every peer, e.g. draw 1 card).
    /// A scripted tutorial opponent chooses by itself on the state authority (CourtyardSection.TryChooseDefaultTarget).
    /// </summary>
    [CreateAssetMenu(fileName = "New Effect", menuName = "Vermines/Card System/Card/Effects/Shop/Add card in Courtyard.")]
    public class AddCardInCourtyardEffect : AEffect {

        #region Constants

        private static readonly string replaceTemplate = "Add a card to the courtyard";
        private static readonly string linkerTemplate = " then ";

        #endregion

        #region Properties

        [SerializeField]
        private string _Description;

        public override string Description
        {
            get => _Description;
            set
            {
                _Description = value;
            }
        }

        [SerializeField]
        private AEffect _SubEffect = null;

        public override AEffect SubEffect
        {
            get => _SubEffect;
            set
            {
                _SubEffect = value;

                UpdateDescription();
            }
        }

        #endregion

        #region UI Elements

        public Sprite AddCardIcon   = null;
        public Sprite CourtyardIcon = null;
        public Sprite ThenIcon      = null;

        #endregion

        #region Effect

        /// <summary>
        /// Data sent with the network event when no card could be added (both piles empty).
        /// </summary>
        private const string NoCardData = "none";

        public override void Play(PlayerRef player)
        {
            CourtyardSection courtyard = GetCourtyard();

            if (IsScriptedOpponent(player)) {
                PlayForScriptedOpponent(player, courtyard);

                return;
            }
            if (player != Context.Runner.LocalPlayer)
                return;
            PlayerController owner = Context.NetworkGame.GetPlayer(player);

            if (owner == null)
                return;
            if (courtyard == null || !courtyard.CanAddAnyCard()) {
                Context.Runner.StartCoroutine(SendWithoutCard(owner));

                return;
            }

            GameEvents.OnTurnTimerExpired.AddListener(CancelChoice);

            owner.ShowCourtyardChoice(new CourtyardChoiceRequest {
                Courtyard = courtyard,
                Card      = Card,
                OnChosen  = OnTargetChosen
            });
        }

        /// <summary>
        /// The state authority plays the opponent's choice, then the sub effect goes through the same network event as a player's.
        /// </summary>
        private void PlayForScriptedOpponent(PlayerRef player, CourtyardSection courtyard)
        {
            string data = NoCardData;

            if (courtyard != null && courtyard.TryChooseDefaultTarget(out int level, out int coverSlot)) {
                Context.GameplayMode.OnCardAddInCourtyard(player, level, coverSlot);

                data = $"{level}:{coverSlot}";
            }

            Context.GameplayMode.OnNetworkEventCardEffect(player, Card == null ? -1 : Card.ID, data);
        }

        /// <summary>
        /// Sends the network event of the sub effect when no card could be added.
        /// </summary>
        private IEnumerator SendWithoutCard(PlayerController owner)
        {
            yield return null;

            if (owner != null)
                owner.NetworkEventCardEffect(Card == null ? -1 : Card.ID, NoCardData);
        }

        private void OnTargetChosen(int level, int coverSlot)
        {
            GameEvents.OnTurnTimerExpired.RemoveListener(CancelChoice);

            PlayerController owner = PlayerController.Local;

            if (owner == null)
                return;
            owner.HideCourtyardChoice();
            owner.OnRequestNewCardInCourtyard(level, coverSlot);
            owner.NetworkEventCardEffect(Card == null ? -1 : Card.ID, $"{level}:{coverSlot}");
        }

        /// <summary>
        /// The turn ended before the choice: the screen closes, no card is added.
        /// </summary>
        private void CancelChoice()
        {
            GameEvents.OnTurnTimerExpired.RemoveListener(CancelChoice);

            if (PlayerController.Local != null)
                PlayerController.Local.HideCourtyardChoice();
        }

        public override void NetworkEventFunction(PlayerRef playerRef, string data)
        {
            Debug.Log($"[AddCardInCourtyardEffect] {Card?.Data?.Name} of player {playerRef} ({data}): play the sub effect.");

            base.Play(playerRef);
        }

        private CourtyardSection GetCourtyard()
        {
            if (Context?.GameplayMode?.Shop?.Sections == null)
                return null;
            return Context.GameplayMode.Shop.Sections.TryGetValue(ShopType.Courtyard, out var section) ? section as CourtyardSection : null;
        }

        /// <summary>
        /// True for a scripted tutorial opponent, on the state authority only (nobody can answer the screen for it).
        /// </summary>
        private bool IsScriptedOpponent(PlayerRef playerRef)
        {
            return TutorialMatch.IsActive && Context.Runner.IsServer && playerRef != TutorialMatch.HumanRef && playerRef != Context.Runner.LocalPlayer;
        }

        #endregion

        public override List<(string, Sprite)> Draw()
        {
            List<(string, Sprite)> elements = new() {
                { (null, AddCardIcon  ) },
                { (null, CourtyardIcon) }
            };

            if (SubEffect != null) {
                elements.Add((null, ThenIcon));
                elements.AddRange(SubEffect.Draw());
            }

            return elements;
        }

        protected override void UpdateDescription()
        {
            string description = replaceTemplate;

            if (SubEffect != null) {
                string subDescription = SubEffect.Description;

                if (subDescription.Length > 0)
                    subDescription = char.ToLower(subDescription[0]) + subDescription[1..];
                description += $"{linkerTemplate}{subDescription}";
            }

            Description = description;
        }

        private void OnEnable()
        {
            UpdateDescription();

            if (AddCardIcon == null)
                AddCardIcon = Resources.Load<Sprite>("Sprites/UI/Effects/AddCard");
            if (CourtyardIcon == null)
                CourtyardIcon = Resources.Load<Sprite>("Sprites/UI/Effects/Courtyard");
            if (ThenIcon == null)
                ThenIcon = Resources.Load<Sprite>("Sprites/UI/Effects/Then");
        }

        #region Editor Editor

        public override void OnValidate()
        {
            UpdateDescription();
        }

        #endregion
    }
}
