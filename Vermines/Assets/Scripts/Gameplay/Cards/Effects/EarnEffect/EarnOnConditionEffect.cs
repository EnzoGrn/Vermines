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
    public struct EarnCondition {

        public Func<PlayerController, ICard, bool> Condition;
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

    public enum EarnConditionType {
        Sacrifice3ThisCard,

        // TODO: Add more condition if needed
    }

    [CreateAssetMenu(fileName = "New Effect", menuName = "Vermines/Card System/Card/Effects/Earn/Earn data when a condition is completed.")]
    public class EarnOnConditionEffect : AEffect {

        #region Constants

        private static readonly string descriptionTemplate = "earn {0} if {1}";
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
        private EarnCondition _Condition = Sacrifice3ThisCard;

        public EarnCondition Condition
        {
            get => _Condition;
            set
            {
                _Condition = value;

                UpdateDescription();
            }
        }

        [SerializeField]
        private EarnConditionType _ConditionChoice;

        public EarnConditionType ConditionChoice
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

        private void Run(PlayerRef playerRef, bool play = true)
        {
            PlayerController player = Context.NetworkGame.GetPlayer(playerRef);

            if (!Condition.Condition.Invoke(player, Card))
                return;
            ICommand earnCommand = new EarnCommand(player, Amount, DataToEarn);

            CommandInvoker.ExecuteCommand(earnCommand);

            if (play)
                base.Play(playerRef);
            else if (!play)
                base.Stop(playerRef);
        }

        public override void Play(PlayerRef player)
        {
            Run(player);
        }

        public override void Stop(PlayerRef player)
        {
            Run(player, false);
        }

        #region Visual

        public override void BuildGlyphs(EffectGlyphBuilder builder)
        {
            Condition.Glyphs?.Invoke(builder);
            builder.Consequence().Resource(Amount, DataToEarn).Effect(SubEffect, true);
        }

        public override string BuildText()
        {
            string condition = Condition.TextKey != null
                ? EffectLocalization.Format(Condition.TextKey, ("card", EffectLocalization.CardName(Card)))
                : string.Empty;

            return WithSubText(EffectLocalization.Format("effect.condition", ("value", EffectLocalization.Resource(Amount, DataToEarn)), ("condition", condition)));
        }

        #endregion

        protected override void UpdateDescription()
        {
            string cardName = Card != null ? Card.Data.Name : "{card_name}";

            if (DataToEarn == DataType.Eloquence)
                Description = $"{string.Format(descriptionTemplate, $"{string.Format(eloquenceTemplate, Amount)}", $"{string.Format(Condition.Description, cardName)}")}";
            else if (DataToEarn == DataType.Soul)
                Description = $"{string.Format(descriptionTemplate, $"{string.Format(soulTemplate, Amount)}", $"{string.Format(Condition.Description, cardName)}")}";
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

        private void ConditionFactory(EarnConditionType conditionType)
        {
            switch (conditionType) {
                case EarnConditionType.Sacrifice3ThisCard:
                    Condition = Sacrifice3ThisCard;

                    break;
                default:
                    Condition = new();

                    break;
            }
        }

        #region Sacrifice 3 This card

        static public EarnCondition Sacrifice3ThisCard = new() {
            Condition = (player, card) => CheckSacrifice3ThisCard(player, card),
            Glyphs = builder => builder.Number(3).Icon(EffectIcon.SacrificeThis),
            TextKey = "effect.condition.sacrifice3",
            Description = "you have sacrificed 3 <b>{0}</b>"
        };

        static public bool CheckSacrifice3ThisCard(PlayerController player, ICard card)
        {
            List<ICard> sacrificed = player.Graveyard.ToList();
            int count = 0;

            foreach (ICard sacrificeCard in sacrificed) {
                if (sacrificeCard?.Data.Name == card?.Data.Name)
                    count++;
            }

            return count >= 3;
        }

        #endregion

        #endregion
    }
}
