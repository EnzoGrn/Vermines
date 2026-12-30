using System.Collections.Generic;
using UnityEngine;
using Fusion;

namespace Vermines.Gameplay.Cards.Effect {

    using Vermines.CardSystem.Enumerations;
    using Vermines.CardSystem.Data.Effect;
    using Vermines.ShopSystem.Data;
    using Vermines.ShopSystem.Enumerations;

    [CreateAssetMenu(fileName = "New Effect", menuName = "Vermines/Card System/Card/Effects/Shop/Reduction on Shop.")]
    public class ShopReductionEffect : AEffect {

        #region Constants

        private static readonly string shopTemplate = "Your purchases {0} cost <b><color=purple>{1}E</color></b> less";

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
        private int _Amount = 1;

        public int Amount
        {
            get => _Amount;
            set
            {
                _Amount = value;

                UpdateDescription();
            }
        }

        [SerializeField]
        public List<ShopType> _ShopTarget = new() {
            ShopType.Market, ShopType.Courtyard
        };

        public List<ShopType> ShopTarget
        {
            get => _ShopTarget;
            set
            {
                _ShopTarget = value;

                UpdateDescription();
            }
        }

        #endregion

        public override void Play(PlayerRef player)
        {
            foreach (var shopTarget in _ShopTarget)
                Context.GameplayMode.Shop.ApplyReduction(shopTarget, _Amount);
            if (_ShopTarget.Contains(ShopType.Courtyard))
                CourtyardDiscountTracker.Register(player, this, _Amount, false);
            base.Play(player);
        }

        public override void Stop(PlayerRef player)
        {
            foreach (var shopTarget in _ShopTarget)
                Context.GameplayMode.Shop.RemoveReduction(shopTarget, _Amount);
            CourtyardDiscountTracker.Unregister(player, this);
            base.Stop(player);
        }

        #region Visual

        public override void BuildGlyphs(EffectGlyphBuilder builder)
        {
            foreach (ShopType shop in _ShopTarget)
                builder.Icon(shop == ShopType.Courtyard ? EffectIcon.Courtyard : EffectIcon.Market);
            builder.Consequence().Banner(EffectIcon.EloquenceBanner, $"-{Amount}");
        }

        public override string BuildText()
        {
            string key = "effect.shop_reduction";

            if (_ShopTarget.Count == 1)
                key += _ShopTarget[0] == ShopType.Courtyard ? ".courtyard" : ".market";
            return EffectLocalization.Format(key, ("value", EffectLocalization.Resource(Amount, DataType.Eloquence)));
        }

        #endregion

        protected override void UpdateDescription()
        {
            Description = string.Empty;

            if (_ShopTarget.Count == 1)
                Description = $"{string.Format(shopTemplate, $"at the {_ShopTarget[0]} ", _Amount)}";
            else
                Description = $"{string.Format(shopTemplate, "", Amount)}";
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
