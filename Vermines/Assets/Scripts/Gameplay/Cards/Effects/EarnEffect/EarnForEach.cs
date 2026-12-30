using System.Collections.Generic;
using UnityEngine;
using Fusion;

namespace Vermines.Gameplay.Cards.Effect {

    using Vermines.CardSystem.Enumerations;
    using Vermines.CardSystem.Data.Effect;
    using Vermines.CardSystem.Elements;
    using Vermines.Gameplay.Commands.Cards.Effects;
    using OMGG.DesignPattern;
    using Vermines.ShopSystem.Enumerations;
    using Vermines.ShopSystem.Data;
    using Vermines.Player;
    using System.Linq;

    [CreateAssetMenu(fileName = "New Effect", menuName = "Vermines/Card System/Card/Effects/Earn/Earn data for each ...")]
    public class EarnForEachEffect : AEffect {

        public enum ZoneType {
            PlayArea,
            Graveyard,
            Courtyard,
        }

        #region Constants

        private static readonly string template = "Earn {0} for each {1}";
        private static readonly string eloquenceTemplate = "<b><color=purple>{0}E</color></b>";
        private static readonly string soulTemplate = "<b><color=red>{0}A</color></b>";
        private static readonly string partisanTemplate = "<b>Partisan</b> card";
        private static readonly string equipmentTemplate = "<b>Equipment</b> card";
        private static readonly string playTemplate = " played";
        private static readonly string graveyardTemplate = " in the graveyard";
        private static readonly string courtyardTemplate = "Earn {0} for each slot of the courtyard with a {1}";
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
        private DataType _DataToEarn = DataType.Eloquence;

        public DataType DataToEarn
        {
            get => _DataToEarn;
            set
            {
                _DataToEarn = value;

                UpdateDescription();
            }
        }

        [SerializeField]
        private bool _EarnBoth = false;

        /// <summary>
        /// When set, the effect earns the amount in both resources (eloquence and souls), e.g. Cruce Signatus: 1E and 1A per slot.
        /// </summary>
        public bool EarnBoth
        {
            get => _EarnBoth;
            set
            {
                _EarnBoth = value;

                UpdateDescription();
            }
        }

        /// <summary>
        /// The resource earned besides DataToEarn when EarnBoth is set.
        /// </summary>
        private DataType OtherData => DataToEarn == DataType.Eloquence ? DataType.Soul : DataType.Eloquence;

        [SerializeField]
        private CardType _CardType = CardType.Partisan;

        public CardType CardType
        {
            get => _CardType;
            set
            {
                _CardType = value;

                UpdateDescription();
            }
        }

        [SerializeField]
        private ZoneType _Area = ZoneType.PlayArea;

        public ZoneType Area
        {
            get => _Area;
            set
            {
                _Area = value;

                UpdateDescription();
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

        /// <summary>
        /// Number of courtyard slots (both rows) holding at least one card of the effect's type (any card for CardType.None).
        /// </summary>
        public int CountCourtyardSlots()
        {
            if (Context?.GameplayMode?.Shop?.Sections == null || !Context.GameplayMode.Shop.Sections.TryGetValue(ShopType.Courtyard, out var section))
                return 0;
            if (section is not CourtyardSection courtyard)
                return 0;
            int count = 0;

            foreach (int level in CourtyardSection.Levels) {
                foreach (List<ICard> stack in courtyard.GetRow(level)) {
                    if (stack != null && stack.Any(card => card?.Data != null && (CardType == CardType.None || card.Data.Type == CardType)))
                        count++;
                }
            }

            return count;
        }

        public override void Play(PlayerRef playerRef)
        {
            PlayerController player = Context.NetworkGame.GetPlayer(playerRef);

            Earn(player, Count(player));

            base.Play(playerRef);
        }

        /// <summary>
        /// Number of times the effect earns its amount: cards of the type in the zone, or courtyard slots holding one.
        /// </summary>
        private int Count(PlayerController player)
        {
            if (Area == ZoneType.Courtyard)
                return CountCourtyardSlots();
            if (CardType == CardType.Equipment)
                return player.Equipments.Count();
            List<ICard> cards = Area == ZoneType.Graveyard ? player.Graveyard.ToList() : player.PlayedCards.ToList();

            if (CardType == CardType.Partisan)
                return cards.Count(card => card.Data.Type == CardType.Partisan);
            if (CardType == CardType.None)
                return cards.Count;
            return 0;
        }

        /// <summary>
        /// Earns the amount count times, in the effect's resource, and in the other one too when EarnBoth is set.
        /// </summary>
        private void Earn(PlayerController player, int count)
        {
            if (count <= 0)
                return;
            CommandInvoker.ExecuteCommand(new EarnCommand(player, Amount * count, DataToEarn));

            if (EarnBoth)
                CommandInvoker.ExecuteCommand(new EarnCommand(player, Amount * count, OtherData));
        }

        #region Visual

        public override void BuildGlyphs(EffectGlyphBuilder builder)
        {
            if (EarnBoth)
                builder.Number($"+{Amount}").Icon(EffectIcon.Eloquence).Icon(EffectIcon.Souls);
            else
                builder.Resource(Amount, DataToEarn);
            builder.Per();

            if (Area == ZoneType.Courtyard)
                builder.Icon(EffectIcon.Partisan).Icon(EffectIcon.Courtyard);
            else if (CardType == CardType.Partisan)
                builder.Icon(Area == ZoneType.Graveyard ? EffectIcon.AlreadySacrificed : EffectIcon.Partisan);
            else if (CardType == CardType.Equipment)
                builder.Icon(EffectIcon.Equipment);
            else
                builder.Icon(EffectIcon.Item);
            builder.Effect(SubEffect, true);
        }

        public override string BuildText()
        {
            string value = EarnBoth
                ? EffectLocalization.Format("effect.link.and", ("a", EffectLocalization.Resource(Amount, DataType.Eloquence)), ("b", EffectLocalization.Resource(Amount, DataType.Soul)))
                : EffectLocalization.Resource(Amount, DataToEarn);
            string what;

            if (Area == ZoneType.Courtyard) {
                what = EffectLocalization.Get("effect.what.courtyard");
            } else {
                string type = CardType switch {
                    CardType.Partisan  => "partisan",
                    CardType.Equipment => "equipment",
                    _                  => "tools"
                };

                what = EffectLocalization.Get($"effect.what.{type}.{(Area == ZoneType.Graveyard ? "graveyard" : "play")}");
            }
            return WithSubText(EffectLocalization.Format("effect.for_each", ("value", value), ("what", what)));
        }

        #endregion

        protected override void UpdateDescription()
        {
            string amountFormatted = "";

            if (EarnBoth)
                amountFormatted = string.Format(eloquenceTemplate, Amount) + " and " + string.Format(soulTemplate, Amount);
            else if (DataToEarn == DataType.Eloquence)
                amountFormatted = string.Format(eloquenceTemplate, Amount);
            else if (DataToEarn == DataType.Soul)
                amountFormatted = string.Format(soulTemplate, Amount);

            string target = "";

            if (CardType == CardType.Partisan)
                target = partisanTemplate;
            else if (CardType == CardType.Equipment)
                target = equipmentTemplate;

            Description = string.Format(Area == ZoneType.Courtyard ? courtyardTemplate : template, amountFormatted, target);

            if (Area == ZoneType.PlayArea)
                Description += playTemplate;
            else if (Area == ZoneType.Graveyard)
                Description += graveyardTemplate;

            if (SubEffect != null) {
                string subDescription = SubEffect.Description;

                if (!string.IsNullOrEmpty(subDescription))
                    subDescription = char.ToLower(subDescription[0]) + subDescription[1..];
                Description += $"{linkerTemplate}{subDescription}";
            }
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
