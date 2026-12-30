using System.Collections.Generic;
using UnityEngine;
using Fusion;

namespace Vermines.Gameplay.Cards.Effect {

    using Vermines.CardSystem.Data.Effect;
    using Vermines.CardSystem.Enumerations;
    using Vermines.CardSystem.Elements;
    using Vermines.Player;

    /// <summary>
    /// When the card is discarded, it's destroyed: removed from every pile of the player, it goes back to the reserve (it can be given again, see GiveCardToOpponentEffect).
    /// Then the sub effect is played (e.g. earn 2E, then the giver earns 3A).
    ///
    /// The discard is forced: a discard "without effect" still destroys the card (IsForcedOnDiscard).
    /// </summary>
    [CreateAssetMenu(fileName = "New Destroy Card Effect", menuName = "Vermines/Card System/Card/Effects/Give/Destroy this card.")]
        public class DestroyCardEffect : AEffect {

        #region Constants

        private static readonly string descriptionTemplate = "When discarded, this card is destroyed";
        private static readonly string linkerTemplate      = " then ";

        #endregion

        #region Properties

        /// <summary>
        /// The type of effect (Discard by default).
        /// </summary>
        [SerializeField]
        private EffectType _Type = EffectType.Discard;

        public override EffectType Type
        {
            get => _Type;
            set
            {
                _Type = value;
            }
        }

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
        /// Effect played once the card is destroyed.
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

        public override bool IsForcedOnDiscard => true;

        #endregion

        #region UI Elements

        /// <summary>
        /// Icon drawn on the card.
        /// </summary>

        #endregion

        #region Effect

        public override void Play(PlayerRef playerRef)
        {
            if (Card == null) {
                Debug.LogWarning("[DestroyCardEffect] The effect has no card.");

                return;
            }

            PlayerController holder = Context.NetworkGame.GetPlayer(playerRef);

            if (holder != null && holder.HasStateAuthority)
                holder.RemoveCardFromGame(Card);
            base.Play(playerRef);

            ICard card = Card;

            card.Owner   = PlayerRef.None;
            card.GivenBy = PlayerRef.None;

            GameEvents.OnCardDestroyed.Invoke(card, playerRef);

            if (holder != null)
                GameEvents.OnPlayerUpdated.Invoke(holder);
        }

        #endregion

        #region Draw

        #region Visual

        public override void BuildGlyphs(EffectGlyphBuilder builder)
        {
            builder.Icon(EffectIcon.RemoveThisTool);

            if (SubEffect == null)
                return;
            if (!SubEffect.StartsWithCost)
                builder.Colon();
            SubEffect.BuildGlyphs(builder);
        }

        public override string BuildText()
        {
            return EffectLocalization.Format("effect.trigger.destroy", ("card", EffectLocalization.CardName(Card)), ("sub", SubText()));
        }

        #endregion

        protected override void UpdateDescription()
        {
            Description = descriptionTemplate;

            if (SubEffect != null) {
                string subDescription = SubEffect.Description;

                if (subDescription.Length > 0)
                    subDescription = char.ToLower(subDescription[0]) + subDescription[1..];
                Description += $"{linkerTemplate}{subDescription}";
            }

            Description += ".";
        }

        private void OnEnable()
        {
            UpdateDescription();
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
