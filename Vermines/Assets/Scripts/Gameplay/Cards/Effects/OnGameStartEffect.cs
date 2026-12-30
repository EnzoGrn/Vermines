using System.Collections.Generic;
using UnityEngine;

namespace Vermines.Gameplay.Cards.Effect {

    using Vermines.CardSystem.Data.Effect;
    using Vermines.CardSystem.Enumerations;

    [CreateAssetMenu(fileName = "New Game Start Effect", menuName = "Vermines/Card System/Card/Effects/Game start Effect.")]
    public class OnGameStartEffect : AEffect {

        #region Informations

        [SerializeField]
        private EffectType _Type = EffectType.OnGameStart;

        public override EffectType Type
        {
            get => _Type;
            set
            {
                _Type = value;
            }
        }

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

        #region Visual

        public override string BuildText()
        {
            return EffectLocalization.Format("effect.trigger.game_start", ("sub", SubText()));
        }

        #endregion

        protected override void UpdateDescription()
        {
            base.UpdateDescription();

            if (SubEffect != null)
                Description += ".";
        }

        private void OnEnable()
        {
            UpdateDescription();
        }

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
