using Fusion;
using System.Collections.Generic;
using UnityEngine;

namespace Vermines.Gameplay.Cards.Effect {

    using Vermines.CardSystem.Data.Effect;
    using Vermines.CardSystem.Elements;
    using Vermines.CardSystem.Enumerations;
    using Vermines.Tutorial.Integration;
    using Vermines.Player;

    [CreateAssetMenu(fileName = "New Effect", menuName = "Vermines/Card System/Card/Effects/Sacrifice/Sacrifice cards.")]
    public class SacrificeACard : AEffect {

        #region Constants

        private static readonly string sacrificeTemplate = "Sacrifice a <b>Partisan</b>";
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

        public Sprite SacrificedIcon = null;
        public Sprite Then           = null;

        #endregion

        #region Source

        /// <summary>
        /// The card that plays this effect while its prompt is open: a copying card (Dracoleon, Proles Caduca) plays
        /// the effect of another card, and it is the one that cannot be sacrificed.
        /// </summary>
        private ICard _Source;

        /// <summary>
        /// The card that plays this effect: the one of the open prompt, else the current play source, else the card carrying it.
        /// </summary>
        public ICard GetSource()
        {
            return _Source ?? EffectPlaySource.Of(this);
        }

        #endregion

        #region Targets

        /// <summary>
        /// The partisans this effect can sacrifice: the partisans on the player's table, except the card playing the effect
        /// (the effect asks for another partisan, see <see cref="GetSource"/>).
        /// </summary>
        public List<ICard> GetTargets(PlayerController player)
        {
            List<ICard> targets = new List<ICard>();

            if (player == null)
                return targets;
            foreach (ICard card in player.PlayedCards) {
                if (card?.Data != null && card.Data.Type == CardType.Partisan && !IsSource(card))
                    targets.Add(card);
            }

            return targets;
        }

        /// <summary>
        /// True when the card is the one playing this effect: it cannot sacrifice itself.
        /// </summary>
        public bool IsSource(ICard card)
        {
            ICard source = GetSource();

            return card != null && source != null && card.ID == source.ID;
        }

        #endregion

        /// <summary>
        /// Without a partisan to sacrifice, the effect is still played when it has a sub effect (it goes straight to it).
        /// </summary>
        public override bool CanBePlayed(PlayerRef player, out string reasonKey)
        {
            PlayerController controller = Context.NetworkGame.GetPlayer(player);

            if (GetTargets(controller).Count > 0) {
                reasonKey = null;

                return true;
            }
            if (SubEffect != null)
                return SubEffect.CanBePlayed(player, out reasonKey);
            reasonKey = "skipped.remove_no_target";

            return false;
        }

        public override void Play(PlayerRef playerRef)
        {
            PlayerController player = Context.NetworkGame.GetPlayer(playerRef);

            _Source = null;

            if (IsScriptedOpponent(playerRef)) {
                PlayForScriptedOpponent(playerRef, player);

                return;
            }

            // Only the owner answers the effect; the other peers get the result through the network event.
            if (playerRef != Context.Runner.LocalPlayer)
                return;
            if (!CanBePlayed(playerRef, out string reasonKey)) {
                GameEvents.OnEffectSkipped.Invoke(Card, reasonKey);

                return;
            }

            // Nobody to sacrifice: no sacrifice prompt, the sub effect is played on every peer.
            if (GetTargets(player).Count == 0) {
                player.NetworkEventCardEffect(Card == null ? -1 : Card.ID);

                return;
            }

            // Kept until the choice: the click on the table comes after the copy effect that played this one.
            _Source = GetSource();

            GameEvents.OnEffectPromptRequested.Invoke(new EffectPrompt(EffectPromptKind.Sacrifice, CardType.None, _Source));
            GameEvents.OnCardSacrificedRequested.AddListener(OnSacrificed);
            GameEvents.OnTurnTimerExpired.AddListener(CancelPrompt);
        }

        public void OnSacrificed(ICard card)
        {
            PlayerController player = Context.NetworkGame.GetPlayer(Context.Runner.LocalPlayer);

            // The table refuses the card carrying the effect (GameplayUITable.OnCardClicked): the prompt stays open.
            if (card == null || IsSource(card))
                return;
            GameEvents.OnCardSacrificedRequested.RemoveListener(OnSacrificed);
            GameEvents.OnTurnTimerExpired.RemoveListener(CancelPrompt);

            _Source = null;

            // Sent before the prompt closes: closing it can end the gain phase (GameplayUIGainSummary).
            player.OnCardSacrificed(card.ID);
            player.NetworkEventCardEffect(Card == null ? -1 : Card.ID);

            GameEvents.OnEffectPromptClosed.Invoke(EffectPromptKind.Sacrifice);
        }

        /// <summary>
        /// The state authority answers for a scripted tutorial opponent: it sacrifices its partisan worth the most souls,
        /// then the sub effect goes through the same network event as a player's (alone when there is nobody to sacrifice).
        /// </summary>
        private void PlayForScriptedOpponent(PlayerRef playerRef, PlayerController player)
        {
            ICard best = null;

            foreach (ICard card in GetTargets(player)) {
                if (best == null || card.Data.CurrentSouls > best.Data.CurrentSouls)
                    best = card;
            }

            if (best != null)
                Context.GameplayMode.OnCardSacrificed(playerRef, best.ID);
            if (best != null || SubEffect != null)
                Context.GameplayMode.OnNetworkEventCardEffect(playerRef, Card == null ? -1 : Card.ID, string.Empty);
        }

        /// <summary>
        /// True for a scripted tutorial opponent, on the state authority only (nobody can answer the table for it).
        /// </summary>
        private bool IsScriptedOpponent(PlayerRef playerRef)
        {
            return TutorialMatch.IsActive && Context.Runner.IsServer && playerRef != TutorialMatch.HumanRef && playerRef != Context.Runner.LocalPlayer;
        }

        private void CancelPrompt()
        {
            GameEvents.OnCardSacrificedRequested.RemoveListener(OnSacrificed);
            GameEvents.OnTurnTimerExpired.RemoveListener(CancelPrompt);

            _Source = null;
        }

        public override void NetworkEventFunction(PlayerRef player, string data)
        {
            base.Play(player);
        }

        public override List<(string, Sprite)> Draw()
        {
            List<(string, Sprite)> elements = new() {
                { (null  , SacrificedIcon) }
            };

            if (SubEffect != null) {
                elements.Add((null, Then));
                elements.AddRange(SubEffect.Draw());
            }

            return elements;
        }

        protected override void UpdateDescription()
        {
            Description = $"{sacrificeTemplate}";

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

            if (SacrificedIcon == null)
                SacrificedIcon = Resources.Load<Sprite>("Sprites/UI/Effects/Sacrificed_Other_Partisan_Card");
            if (Then == null)
                Then = Resources.Load<Sprite>("Sprites/UI/Effects/Then");
        }

        #region Editor Editor

        public override void OnValidate()
        {
            UpdateDescription();
        }

        #endregion
    }
}
