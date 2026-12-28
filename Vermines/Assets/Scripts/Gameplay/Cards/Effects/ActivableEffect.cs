using System.Collections.Generic;
using UnityEngine;

namespace Vermines.Gameplay.Cards.Effect {

    using Vermines.CardSystem.Data.Effect;
    using Vermines.CardSystem.Enumerations;

    [CreateAssetMenu(fileName = "New Activable Effect", menuName = "Vermines/Card System/Card/Effects/Activable Effect.")]
    public class ActivableEffect : AEffect {

        #region Informations

        [SerializeField]
        private EffectType _Type = EffectType.Activate;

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

        #region UI Elements

        public Sprite PlayedIcon = null;

        #endregion

        protected override void UpdateDescription()
        {
            base.UpdateDescription();

            if (SubEffect != null)
                Description += ".";
        }

        public override List<(string, Sprite)> Draw()
        {
            List<(string, Sprite)> elements = new() {
                { (null, PlayedIcon) }
            };

            if (SubEffect != null) {
                elements.Add((":", null));
                elements.AddRange(SubEffect.Draw());
            }

            return elements;
        }

        private void OnEnable()
        {
            UpdateDescription();

            if (PlayedIcon == null)
                PlayedIcon = Resources.Load<Sprite>("Sprites/UI/Effects/Card");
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
