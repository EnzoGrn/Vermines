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

        #region UI Elements

        public Sprite AlreadySacrifiedPartisan = null;
        public Sprite PartisanIcon = null;
        public Sprite EquipmentIcon = null;
        public Sprite EloquenceIcon = null;
        public Sprite SoulIcon = null;
        public Sprite ThenIcon = null;
        public Sprite CourtyardIcon = null;
        public Sprite PartisanCardIcon = null;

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

        public override List<(string, Sprite)> Draw()
        {
            List<(string, Sprite)> elements = new();

            if (EarnBoth) {
                elements.Add(($"+{Amount}", null));
                elements.Add((null, EloquenceIcon));
                elements.Add((null, SoulIcon));
            } else if (DataToEarn == DataType.Eloquence) {
                elements.Add(($"+{Amount}E", null));
                elements.Add((null, EloquenceIcon));
            } else if (DataToEarn == DataType.Soul) {
                elements.Add(($"+{Amount}A", null));
                elements.Add((null, SoulIcon));
            }

            elements.Add(("/", null));

            if (Area == ZoneType.Courtyard) {
                elements.Add((null, PartisanCardIcon));
                elements.Add((null, CourtyardIcon));
            } else if (CardType == CardType.Partisan) {
                if (Area == ZoneType.Graveyard)
                    elements.Add((null, AlreadySacrifiedPartisan));
                else
                    elements.Add((null, PartisanIcon));
            } else if (CardType == CardType.Equipment) {
                elements.Add((null, EquipmentIcon));
            }

            if (SubEffect != null) {
                elements.Add((null, ThenIcon));
                elements.AddRange(SubEffect.Draw());
            }

            return elements;
        }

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

            if (AlreadySacrifiedPartisan == null)
                AlreadySacrifiedPartisan = Resources.Load<Sprite>("Sprites/UI/Effects/Already_sacrified_card");
            if (PartisanIcon == null)
                PartisanIcon = Resources.Load<Sprite>("Sprites/UI/Effects/Partisan_Card_Played");
            if (EquipmentIcon == null)
                EquipmentIcon = Resources.Load<Sprite>("Sprites/UI/Effects/Equipment_Card");
            if (EloquenceIcon == null)
                EloquenceIcon = Resources.Load<Sprite>("Sprites/UI/Icons/Eloquence");
            if (SoulIcon == null)
                SoulIcon = Resources.Load<Sprite>("Sprites/UI/Icons/Souls");
            if (ThenIcon == null)
                ThenIcon = Resources.Load<Sprite>("Sprites/UI/Effects/Then");
            if (CourtyardIcon == null)
                CourtyardIcon = Resources.Load<Sprite>("Sprites/UI/Effects/Courtyard");
            if (PartisanCardIcon == null)
                PartisanCardIcon = Resources.Load<Sprite>("Sprites/UI/Effects/Partisan_Card");
        }

        #region Editor Editor

        public override void OnValidate()
        {
            UpdateDescription();
        }

        #endregion
    }
}
