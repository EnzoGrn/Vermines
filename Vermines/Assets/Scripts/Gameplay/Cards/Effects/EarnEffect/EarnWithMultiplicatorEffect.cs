using System.Collections.Generic;
using System;
using OMGG.DesignPattern;
using UnityEngine;
using Fusion;

namespace Vermines.Gameplay.Cards.Effect {
    using System.Linq;
    using Vermines.CardSystem.Data.Effect;
    using Vermines.CardSystem.Elements;
    using Vermines.CardSystem.Enumerations;
    using Vermines.Gameplay.Commands.Cards.Effects;
    using Vermines.Player;

    [System.Serializable]
    public struct EarnWithMultiplicatorCondition {

        public Func<PlayerController, int> Condition;
        /// <summary>
        /// Adds the icons of the condition to an effect line.
        /// </summary>
        public Action<EffectGlyphBuilder> Glyphs;

        /// <summary>
        /// Key of the text of the condition in the "CardEffects" table.
        /// </summary>
        public string TextKey;

        public string Description;
    }

    public enum EarnWithMultiplicatorConditionType {
        ScaleOnBeeSacrificed,

        // TODO: Add more condition if needed
    }

    [CreateAssetMenu(fileName = "New Effect", menuName = "Vermines/Card System/Card/Effects/Earn/Earn data with a multiplicator function.")]
    public class EarnWithMultiplicatorEffect : AEffect {

        #region Constants

        private static readonly string descriptionTemplate = "Earn {0} {1}";

        private static readonly string eloquenceTemplate = "<b><color=purple>{0}E</color></b>";
        private static readonly string soulTemplate = "<b><color=red>{0}A</color></b>";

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
        private EarnWithMultiplicatorCondition _Condition = ScaleOnBeeSacrificed;

        public EarnWithMultiplicatorCondition Condition
        {
            get => _Condition;
            set
            {
                _Condition = value;

                UpdateDescription();
            }
        }

        [SerializeField]
        private EarnWithMultiplicatorConditionType _ConditionChoice;

        public EarnWithMultiplicatorConditionType ConditionChoice
        {
            get => _ConditionChoice;
            set
            {
                _ConditionChoice = value;

                ConditionFactory(_ConditionChoice);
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

        public override void Play(PlayerRef playerRef)
        {
            PlayerController player = Context.NetworkGame.GetPlayer(playerRef);

            int amount = Amount * Condition.Condition.Invoke(player);

            ICommand earnCommand = new EarnCommand(player, amount, DataToEarn);

            CommandInvoker.ExecuteCommand(earnCommand);

            base.Play(playerRef);
        }

        #region Visual

        public override void BuildGlyphs(EffectGlyphBuilder builder)
        {
            builder.Resource(Amount, DataToEarn);
            Condition.Glyphs?.Invoke(builder);
            builder.Effect(SubEffect, true);
        }

        public override string BuildText()
        {
            string what = Condition.TextKey != null ? EffectLocalization.Get(Condition.TextKey) : string.Empty;

            return WithSubText(EffectLocalization.Format("effect.for_each", ("value", EffectLocalization.Resource(Amount, DataToEarn)), ("what", what)));
        }

        #endregion

        protected override void UpdateDescription()
        {
            if (DataToEarn == DataType.Eloquence)
                Description = $"{string.Format(descriptionTemplate, $"{string.Format(eloquenceTemplate, Amount)}", Condition.Description)}";
            else if (DataToEarn == DataType.Soul)
                Description = $"{string.Format(descriptionTemplate, $"{string.Format(soulTemplate, Amount)}", Condition.Description)}";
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
        }

        #region Editor Editor

        public override void OnValidate()
        {
            UpdateDescription();
        }

        #endregion

        #region Conditions

        private void ConditionFactory(EarnWithMultiplicatorConditionType conditionType)
        {
            switch (conditionType) {
                case EarnWithMultiplicatorConditionType.ScaleOnBeeSacrificed:
                    Condition = ScaleOnBeeSacrificed;

                    break;
                default:
                    Condition = new();

                    break;
            }
        }

        #region Scale on bee sacrificed

        static public EarnWithMultiplicatorCondition ScaleOnBeeSacrificed = new() {
            Condition = (player) => ScaleOnBeeSacrificedCondition(player),
            Glyphs = builder => builder.Per().Icon(EffectIcon.SacrificeOther).Icon(EffectIcon.BeeFamily),
            TextKey = "effect.what.bee_sacrificed",
            Description = "for each additional bee sacrificed",
        };

        static public int ScaleOnBeeSacrificedCondition(PlayerController player)
        {
            List<ICard> sacrificed = player.Graveyard.ToList();
            int count = 0;

            foreach (ICard card in sacrificed) {
                if (card.Data.Family == CardFamily.Bee)
                    count++;
            }

            return count;
        }

        #endregion

        #endregion
    }
}
