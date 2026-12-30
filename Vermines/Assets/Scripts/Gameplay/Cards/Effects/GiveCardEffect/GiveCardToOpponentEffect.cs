using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Fusion;

namespace Vermines.Gameplay.Cards.Effect {

    using Vermines.Tutorial.Integration;
    using Vermines.CardSystem.Data.Effect;
    using Vermines.CardSystem.Elements;
    using Vermines.CardSystem.Data;
    using Vermines.UI.Screen;
    using Vermines.Player;

    /// <summary>
    /// Places a reserve card (CardData.IsReserveCard, e.g. Maledictus Aurum) in the discard of another player chosen by the player.
    /// A player can't hold more than MaxPerOpponent copies at the same time: when nobody can receive one, nothing opens.
    /// Flow: Play (owner: player choice screen) -> NetworkEventCardEffect -> NetworkEventFunction (state authority gives the card).
    /// A scripted tutorial opponent chooses by itself on the state authority.
    /// </summary>
    [CreateAssetMenu(fileName = "New Give Card Effect", menuName = "Vermines/Card System/Card/Effects/Give/Give a card to an opponent.")]
    public class GiveCardToOpponentEffect : AEffect {

        #region Constants

        private static readonly string descriptionTemplate = "Place 1 <b>{0}</b> in the discard of another player ({1} max per opponent)";
        private static readonly string linkerTemplate      = " then ";

        #endregion

        #region Properties

        /// <summary>
        /// The description of the effect.
        /// </summary>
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

        /// <summary>
        /// Name (CardData.Name) of the reserve card to give.
        /// </summary>
        [SerializeField]
        private string _CardName = "Maledictus Aurum";

        public string CardName
        {
            get => _CardName;
            set
            {
                _CardName = value;

                UpdateDescription();
            }
        }

        /// <summary>
        /// Maximum copies of the card that an opponent can hold at the same time.
        /// </summary>
        [SerializeField]
        private int _MaxPerOpponent = 1;

        public int MaxPerOpponent
        {
            get => _MaxPerOpponent;
            set
            {
                _MaxPerOpponent = Mathf.Max(1, value);

                UpdateDescription();
            }
        }

        /// <summary>
        /// Effect played after the card has been given.
        /// </summary>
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

        public Sprite EveryoneIcon = null;
        public Sprite ObjectIcon = null;
        public Sprite ChoicePortrait = null;

        #endregion

        #region Effect

        public override bool CanBePlayed(PlayerRef player, out string reasonKey)
        {
            reasonKey = null;

            if (GetEligibleTargets(player).Count == 0) {
                reasonKey = "Effect_NoValidTarget";

                return false;
            }

            return base.CanBePlayed(player, out reasonKey);
        }

        public override void Play(PlayerRef playerRef)
        {
            // A scripted tutorial opponent has no client: the state authority chooses for it.
            if (IsScriptedOpponent(playerRef)) {
                PlayerController target = GetEligibleTargets(playerRef).FirstOrDefault();

                if (target != null)
                    GiveCard(playerRef, target.Object.InputAuthority);
                return;
            }

            if (playerRef != Context.Runner.LocalPlayer)
                return;
            List<PlayerController> targets = GetEligibleTargets(playerRef);

            // Every opponent already holds the card (or no copy left): no screen.
            if (targets.Count == 0)
                return;
            PlayerController owner = Context.NetworkGame.GetPlayer(playerRef);

            if (owner == null)
                return;
            GameEvents.OnTurnTimerExpired.AddListener(CancelChoice);

            owner.ShowPlayerChoice(new PlayerChoiceRequest {
                Players  = targets,
                Card     = FindFreeCopy(),
                Portrait = ChoicePortrait != null ? ChoicePortrait : owner.God?.DivinitySprite,
                OnChosen = OnTargetChosen
            });
        }

        public override void NetworkEventFunction(PlayerRef playerRef, string data)
        {
            PlayerController giver = Context.NetworkGame.GetPlayer(playerRef);

            // Only the state authority writes the piles; the other peers learn it with PlayerController.RPC_CardGiven.
            if (giver == null || !giver.HasStateAuthority)
                return;
            if (!int.TryParse(data, out int targetRaw)) {
                Debug.LogWarning($"[GiveCardToOpponentEffect] Invalid target '{data}' sent by {playerRef}.");

                return;
            }

            GiveCard(playerRef, PlayerRef.FromEncoded(targetRaw));
        }

        #endregion

        #region Methods

        /// <summary>
        /// The other players who can receive the card now: holding less than MaxPerOpponent copies.
        /// Empty when no free copy is left.
        /// </summary>
        public List<PlayerController> GetEligibleTargets(PlayerRef giverRef)
        {
            List<PlayerController> targets = new();

            if (Context == null || Context.Runner == null || FindFreeCopy() == null)
                return targets;
            foreach (PlayerController player in Context.Runner.GetAllBehaviours<PlayerController>()) {
                if (player == null || player.Object == null || !player.Object.InputAuthority.IsRealPlayer || player.Object.InputAuthority == giverRef)
                    continue;
                if (player.CountCardsInGame(_CardName) >= _MaxPerOpponent)
                    continue;
                targets.Add(player);
            }

            return targets.OrderBy(player => player.Object.InputAuthority.RawEncoded).ToList();
        }

        /// <summary>
        /// A copy of the card that no player holds (same result on every peer, the first one by id).
        /// </summary>
        public ICard FindFreeCopy()
        {
            if (Context == null || Context.Runner == null || CardSetDatabase.Instance.Size == 0)
                return null;
            List<PlayerController> players = Context.Runner.GetAllBehaviours<PlayerController>();
            List<ICard>              copies = CardSetDatabase.Instance.GetEveryCardWith(card => card.Data != null && card.Data.IsReserveCard && card.Data.Name == _CardName);

            return copies
                .OrderBy(card => card.ID)
                .FirstOrDefault(card => !players.Any(player => player != null && player.HoldsCard(card)));
        }

        /// <summary>
        /// State authority only: checks the target again, then places a free copy in its discard.
        /// </summary>
        private void GiveCard(PlayerRef giverRef, PlayerRef targetRef)
        {
            PlayerController target = Context.NetworkGame.GetPlayer(targetRef);

            if (target == null || !target.HasStateAuthority)
                return;
            if (!GetEligibleTargets(giverRef).Contains(target)) {
                Debug.LogWarning($"[GiveCardToOpponentEffect] {targetRef} can't receive a {_CardName} from {giverRef}.");

                return;
            }

            ICard card = FindFreeCopy();

            if (card == null)
                return;
            target.ReceiveGivenCard(card, giverRef);

            Debug.Log($"[SERVER]: {giverRef} placed {_CardName} ({card.ID}) in the discard of {targetRef}.");

            base.Play(giverRef);
        }

        private void OnTargetChosen(PlayerController target)
        {
            GameEvents.OnTurnTimerExpired.RemoveListener(CancelChoice);

            PlayerController owner = PlayerController.Local;

            if (owner == null || target == null)
                return;
            owner.HidePlayerChoice();
            owner.NetworkEventCardEffect(Card == null ? -1 : Card.ID, target.Object.InputAuthority.RawEncoded.ToString());
        }

        private void CancelChoice()
        {
            GameEvents.OnTurnTimerExpired.RemoveListener(CancelChoice);

            if (PlayerController.Local != null)
                PlayerController.Local.HidePlayerChoice();
        }

        /// <summary>
        /// A tutorial opponent: played by the state authority, without a client.
        /// </summary>
        private bool IsScriptedOpponent(PlayerRef playerRef)
        {
            return TutorialMatch.IsActive && Context.Runner.IsServer && playerRef != TutorialMatch.HumanRef && playerRef != Context.Runner.LocalPlayer;
        }

        #endregion

        #region Draw

        public override List<(string, Sprite)> Draw()
        {
            List<(string, Sprite)> elements = new() {
                (null, EveryoneIcon),
                (null, ObjectIcon)
            };

            if (SubEffect != null) {
                elements.Add((linkerTemplate, null));
                elements.AddRange(SubEffect.Draw());
            }

            return elements;
        }

        protected override void UpdateDescription()
        {
            Description = string.Format(descriptionTemplate, _CardName, _MaxPerOpponent);

            if (SubEffect != null) {
                string subDescription = SubEffect.Description;

                if (subDescription.Length > 0)
                    subDescription = char.ToLower(subDescription[0]) + subDescription[1..];
                Description += $"{linkerTemplate}{subDescription}";
            }
        }

        private void OnEnable()
        {
            UpdateDescription();

            if (ObjectIcon == null)
                ObjectIcon = Resources.Load<Sprite>("Sprites/UI/Effects/Tool_Card");
            if (EveryoneIcon == null)
                EveryoneIcon = Resources.Load<Sprite>("Sprites/UI/Effects/Everyone");
        }

        #endregion

        #region Editor

        public override void OnValidate()
        {
            if (SubEffect != null)
                SubEffect.OnValidate();
            UpdateDescription();
        }

        #endregion
    }
}
