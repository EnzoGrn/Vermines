using System.Collections.Generic;
using UnityEngine;
using Fusion;

namespace Vermines.Gameplay.Cards.Effect {

    using Vermines.CardSystem.Enumerations;
    using Vermines.CardSystem.Data.Effect;
    using Vermines.CardSystem.Elements;
    using Vermines.Player;

    [CreateAssetMenu(fileName = "New Effect", menuName = "Vermines/Card System/Card/Effects/Silenced/Reduced to silence a card.")]
    public class SilencedEffect : AEffect {

        #region Constants

        private static readonly string silencedTemplate = "Cancel the next activation of another partisan's effects, that partisan returns to <b><color=red>0A</color></b> until the next turn.";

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

        private ICard _CardToReduced = null;
        private int _SoulsOfTheCardReducedBeforeReduction = 0;

        #endregion

        public override void Play(PlayerRef player)
        {
            if (player != Context.Runner.LocalPlayer)
                return;
            // TODO: Subscribe to the function for reduced in silence the partisan's effect
        }

        public override void Stop(PlayerRef playerRef)
        {
            if (playerRef != Context.Runner.LocalPlayer)
                return;
            PlayerController player = Context.NetworkGame.GetPlayer(playerRef);

            player.RemoveReducedInSilenced(_CardToReduced, _SoulsOfTheCardReducedBeforeReduction);
        }

        private void ReducedInSilenced(ICard card)
        {
            // TODO: Unsubscribe the function for reduced in silence the partisan's effect

            _CardToReduced = card;
            _SoulsOfTheCardReducedBeforeReduction = _CardToReduced.Data.CurrentSouls;

            RoundEventDispatcher.RegisterEvent(PlayerController.Local.Object.InputAuthority, Stop);

            PlayerController player = Context.NetworkGame.GetPlayer(Context.Runner.LocalPlayer);

            player.OnReducedInSilenced(_CardToReduced);
        }

        #region Visual

        public override void BuildGlyphs(EffectGlyphBuilder builder)
        {
            builder.Icon(EffectIcon.Partisan).Consequence().Icon(EffectIcon.ActivatePartisan).Then().Banner(EffectIcon.SoulsBanner, "0");
        }

        public override string BuildText()
        {
            return EffectLocalization.Format("effect.silence", ("value", EffectLocalization.Resource(0, DataType.Soul)));
        }

        #endregion

        protected override void UpdateDescription()
        {
            Description = silencedTemplate;
        }

        private void OnEnable()
        {
            UpdateDescription();
        }

        #region Editor Editor

        public override void OnValidate()
        {
            UpdateDescription();
        }

        #endregion
    }
}
