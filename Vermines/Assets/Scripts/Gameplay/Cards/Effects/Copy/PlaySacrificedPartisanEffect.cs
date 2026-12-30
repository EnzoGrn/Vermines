using System.Collections.Generic;
using Newtonsoft.Json;
using OMGG.Chronicle;
using UnityEngine;
using System;
using Fusion;

namespace Vermines.Gameplay.Cards.Effect {

    using Vermines.Tutorial.Integration;
    using Vermines.CardSystem.Enumerations;
    using Vermines.CardSystem.Data.Effect;
    using Vermines.Gameplay.Chronicle;
    using Vermines.CardSystem.Elements;
    using Vermines.CardSystem.Data;
    using Vermines.Player;

    /// <summary>
    /// Plays the effect of one of the player's sacrificed partisans (Proles Caduca).
    /// The owner chooses the partisan in the graveyard (GameplayUIPlaySacrificedEffect), the choice goes to every peer
    /// with the card's network event, then each peer plays the effects of that partisan (see EffectCandidates.IsReplayable).
    /// A scripted tutorial opponent takes the first candidate.
    /// </summary>
    [CreateAssetMenu(fileName = "New Effect", menuName = "Vermines/Card System/Card/Effects/Copy/Play the effect of a sacrificed partisan.")]
    public class PlaySacrificedPartisanEffect : AEffect {

        #region Constants

        /// <summary>
        /// Description of the effect (the played effect that wraps it adds the final dot).
        /// </summary>
        private static readonly string Template = "Play the effect of one of your sacrificed partisans";

        /// <summary>
        /// Reason shown when the graveyard has no partisan with an effect to play (same text as the reborn effect).
        /// </summary>
        private const string NoTargetReason = "skipped.reborn_no_target";

        #endregion

        #region Properties

        /// <summary>
        /// Description of the effect, rebuilt from the template.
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
        /// Partisan whose effects were played this turn: its passive effects are stopped at the end of the turn.
        /// </summary>
        private ICard _PlayedCard = null;

        #endregion

        #region UI Elements

        public Sprite PartisanEffectIcon = null;
        public Sprite SacrificedPartisanIcon = null;

        #endregion

        #region Effect

        public override bool CanBePlayed(PlayerRef player, out string reasonKey)
        {
            PlayerController controller = Context.NetworkGame.GetPlayer(player);

            if (controller == null || EffectCandidates.ForPlaySacrificed(controller, Card).Count == 0) {
                reasonKey = NoTargetReason;

                return false;
            }

            reasonKey = null;

            return true;
        }

        public override void Play(PlayerRef player)
        {
            if (IsScriptedOpponent(player)) {
                PlayForScriptedOpponent(player);

                return;
            }
            if (player != Context.Runner.LocalPlayer)
                return;
            if (!CanBePlayed(player, out string reasonKey)) {
                GameEvents.OnEffectSkipped.Invoke(Card, reasonKey);

                return;
            }

            GameEvents.OnEffectPromptRequested.Invoke(new EffectPrompt(EffectPromptKind.PlaySacrificed, CardType.Partisan, Card));
            GameEvents.OnEffectSelectCard.AddListener(OnPartisanChosen);
            GameEvents.OnTurnTimerExpired.AddListener(CancelPrompt);
        }

        /// <summary>
        /// The state authority answers for the scripted opponent: the first partisan of its graveyard with an effect to play.
        /// </summary>
        private void PlayForScriptedOpponent(PlayerRef player)
        {
            PlayerController controller = Context.NetworkGame.GetPlayer(player);
            List<ICard>      candidates = controller != null ? EffectCandidates.ForPlaySacrificed(controller, Card) : new List<ICard>();

            if (candidates.Count == 0)
                return;
            Context.GameplayMode.OnNetworkEventCardEffect(player, Card == null ? -1 : Card.ID, candidates[0].ID.ToString());
        }

        private void OnPartisanChosen(ICard card)
        {
            GameEvents.OnEffectSelectCard.RemoveListener(OnPartisanChosen);
            GameEvents.OnTurnTimerExpired.RemoveListener(CancelPrompt);

            PlayerController player = PlayerController.Local;

            // The choice is sent before the prompt closes: closing it can end the gain phase (GameplayUIGainSummary).
            if (player != null && card?.Data != null && card.Data.Type == CardType.Partisan)
                player.NetworkEventCardEffect(Card == null ? -1 : Card.ID, card.ID.ToString());
            GameEvents.OnEffectPromptClosed.Invoke(EffectPromptKind.PlaySacrificed);
        }

        private void CancelPrompt()
        {
            GameEvents.OnEffectSelectCard.RemoveListener(OnPartisanChosen);
            GameEvents.OnTurnTimerExpired.RemoveListener(CancelPrompt);
        }

        /// <summary>
        /// Every peer: plays the chosen partisan's effects, if it's still a valid choice (a partisan of the player's graveyard).
        /// </summary>
        public override void NetworkEventFunction(PlayerRef playerRef, string data)
        {
            PlayerController player = Context.NetworkGame.GetPlayer(playerRef);
            ICard            card   = CardSetDatabase.Instance.GetCardByID(data);

            if (player == null || card == null || !EffectCandidates.ForPlaySacrificed(player, Card).Exists(c => c.ID == card.ID)) {
                Debug.LogWarning($"[PlaySacrificedPartisanEffect] Card '{data}' is not a sacrificed partisan of the player with an effect to play.");

                return;
            }

            _PlayedCard = card;

            RoundEventDispatcher.RegisterEvent(playerRef, Stop);

            // The replayed effects are this card's: a replayed courtyard discount comes from Proles Caduca.
            using (CourtyardDiscountTracker.PlayFor(Card)) {
                foreach (AEffect effect in EffectCandidates.ReplayableEffects(card))
                    effect.Play(playerRef);
            }

            AddChronicle(player, card);
        }

        /// <summary>
        /// End of the turn: stops the passive effects of the partisan played this turn.
        /// </summary>
        public override void Stop(PlayerRef player)
        {
            if (_PlayedCard == null)
                return;
            foreach (AEffect effect in _PlayedCard.Data.Effects) {
                if (effect != null && (effect.Type & EffectType.Passive) != 0)
                    effect.Stop(player);
            }

            _PlayedCard = null;
        }

        private void AddChronicle(PlayerController player, ICard card)
        {
            ChronicleEntry entry = new() {
                Id              = $"played-sacrificed-{(Card == null ? -1 : Card.ID)}-{card.ID}-{DateTime.UtcNow.Ticks}",
                TimestampUtc    = DateTime.UtcNow.Ticks,
                EventType       = new VerminesLogEventType(VerminesLogsType.CopiedEffect),
                TitleKey        = $"T_CardReplaced",
                MessageKey      = $"D_CardReplaced",
                IconKey         = $"Partisan_Card_Effect",
                DescriptionArgs = new string[] {
                    "ST_CardReplaced",
                    player.Nickname,
                    Card != null ? Card.Data.Name : string.Empty,
                    card.Data.Name
                }
            };

            var payloadObject = new {
                DescriptionArgs = entry.DescriptionArgs,
                CardId          = Card != null ? Card.ID : -1,
                copiedCardId    = card.ID
            };

            string payloadJson = JsonConvert.SerializeObject(payloadObject);

            ChroniclePayloadStorage.Add(entry.Id, payloadJson);

            entry.PayloadJson = payloadJson;

            player.AddChronicle(entry);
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
                { (null, PartisanEffectIcon) },
                { (null, SacrificedPartisanIcon) }
            };

            return elements;
        }

        protected override void UpdateDescription()
        {
            Description = Template;
        }

        private void OnEnable()
        {
            UpdateDescription();

            if (PartisanEffectIcon == null)
                PartisanEffectIcon = Resources.Load<Sprite>("Sprites/UI/Effects/Partisan_Card_Effect");
            if (SacrificedPartisanIcon == null)
                SacrificedPartisanIcon = Resources.Load<Sprite>("Sprites/UI/Effects/Already_sacrified_card");
        }

        #region Editor

        public override void OnValidate()
        {
            UpdateDescription();
        }

        #endregion
    }
}
