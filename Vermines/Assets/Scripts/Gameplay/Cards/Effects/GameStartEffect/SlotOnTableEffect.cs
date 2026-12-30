using System.Collections.Generic;
using UnityEngine;
using Fusion;

namespace Vermines.Gameplay.Cards.Effect {

    using Vermines.CardSystem.Data.Effect;
    using Vermines.Player;

    [CreateAssetMenu(fileName = "New Effect", menuName = "Vermines/Card System/Card/Effects/On Game Start Effects/Change slot on table.")]
    public class SlotOnTableEffect : AEffect {

        #region Constants

        private static readonly string template = "You can play up to {0} partisans in your partisans zone";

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
        private int _Amount = 3;

        public int Amount
        {
            get => _Amount;
            set
            {
                _Amount = value;

                UpdateDescription();
            }
        }

        #endregion

        #region Visual

        public override void BuildGlyphs(EffectGlyphBuilder builder)
        {
            builder.Number(Amount).Icon(EffectIcon.PartisanZone);
        }

        public override string BuildText()
        {
            return EffectLocalization.Format("effect.slot_on_table", ("count", Amount.ToString()));
        }

        #endregion

        protected override void UpdateDescription()
        {
            Description = string.Format(template, Amount);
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
