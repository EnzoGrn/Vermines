using System.Collections.Generic;
using System.Linq;
using OMGG.DesignPattern;
using UnityEngine;
using Fusion;

namespace Vermines.Gameplay.Cards.Effect {

    using Vermines.Gameplay.Commands.Cards.Effects;
    using Vermines.CardSystem.Data.Effect;
    using Vermines.CardSystem.Enumerations;
    using Vermines.Characters;
    using Vermines.Player;

    /// <summary>
    /// The player who gave the card (ICard.GivenBy, e.g. the Scortopheles player who placed a Maledictus Aurum) earns the amount.
    /// Several players can have the same god: GivenBy says which one gave this copy.
    /// When GivenBy is unknown (card put by a tutorial script), the only player whose god can give this card earns it.
    /// Like on the physical card, the giver is shown as his god (name in the description, god icon in Draw).
    /// </summary>
    [CreateAssetMenu(fileName = "New Effect", menuName = "Vermines/Card System/Card/Effects/Earn/Giver earns data.")]
    public class EarnForCardGiverEffect : AEffect {

        #region Constants

        private static readonly string eloquenceTemplate   = "<b><color=purple>{0}E</color></b>";
        private static readonly string soulTemplate        = "<b><color=red>{0}A</color></b>";
        private static readonly string descriptionTemplate = "the player who gave you this card earns ";
        private static readonly string godTemplate         = "<b>{0}</b> earns ";
        private static readonly string linkerTemplate      = " then ";

        #endregion

        #region Properties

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
        /// The amount earned by the giver.
        /// </summary>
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

        /// <summary>
        /// What the giver earns.
        /// </summary>
        [SerializeField]
        private DataType _DataToEarn = DataType.Soul;

        public DataType DataToEarn
        {
            get => _DataToEarn;
            set
            {
                _DataToEarn = value;

                UpdateDescription();
            }
        }

        /// <summary>
        /// Effect played after the gain (for the player who triggered the effect).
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

        /// <summary>
        /// The god whose effect gives this card (e.g. Scortopheles for Maledictus Aurum).
        /// Shown on the card as the one who earns: its name in the description and its icon in Draw.
        /// In game, the god of the player who really gave the card (ICard.GivenBy) is shown when known.
        /// </summary>
        [SerializeField]
        private God _GiverGod = null;

        public God GiverGod
        {
            get => _GiverGod;
            set
            {
                _GiverGod = value;

                UpdateDescription();
            }
        }

        #endregion

        #region UI Elements

        public Sprite EloquenceIcon = null;
        public Sprite SoulIcon      = null;
        public Sprite GiverIcon     = null;

        #endregion

        #region Effect

        public override void Play(PlayerRef playerRef)
        {
            PlayerController giver = FindGiver();

            if (giver != null) {
                ICommand earnCommand = new EarnCommand(giver, Amount, DataToEarn);

                CommandInvoker.ExecuteCommand(earnCommand);
            } else {
                Debug.LogWarning($"[EarnForCardGiverEffect] Nobody gave the card {(Card != null ? Card.Data.Name : "null")}: no gain.");
            }

            base.Play(playerRef);
        }

        /// <summary>
        /// The player who gave the card, or the only player whose god can give it.
        /// </summary>
        private PlayerController FindGiver()
        {
            if (Card != null && Card.GivenBy.IsRealPlayer) {
                PlayerController giver = Context.NetworkGame.GetPlayer(Card.GivenBy);

                if (giver != null)
                    return giver;
            }

            if (Card == null || Card.Data == null)
                return null;
            List<PlayerController> candidates = Context.Runner.GetAllBehaviours<PlayerController>().Where(player => player != null && player.God != null && GodGivesCard(player.God.Effects, Card.Data.Name)).ToList();

            return candidates.Count == 1 ? candidates[0] : null;
        }

        private static bool GodGivesCard(List<AEffect> effects, string cardName)
        {
            if (effects == null)
                return false;
            foreach (AEffect effect in effects) {
                for (AEffect current = effect; current != null; current = current.SubEffect) {
                    if (current is GiveCardToOpponentEffect give && give.CardName == cardName)
                        return true;
                }
            }

            return false;
        }

        #endregion

        #region Draw

        public override List<(string, Sprite)> Draw()
        {
            List<(string, Sprite)> elements = new();

            if (DataToEarn == DataType.Eloquence) {
                elements.Add(($"+{Amount}E", null));
                elements.Add((null, EloquenceIcon));
            } else if (DataToEarn == DataType.Soul) {
                elements.Add(($"+{Amount}A", null));
                elements.Add((null, SoulIcon));
            }

            elements.Add((null, GetGiverGodIcon()));

            if (SubEffect != null) {
                elements.Add((linkerTemplate, null));
                elements.AddRange(SubEffect.Draw());
            }

            return elements;
        }

        /// <summary>
        /// The icon of the god who earns: the god of the player who gave the card when known, else GiverGod, else GiverIcon.
        /// </summary>
        private Sprite GetGiverGodIcon()
        {
            God god = GiverGod;

            if (Card != null && Card.GivenBy.IsRealPlayer && Context != null && Context.NetworkGame != null) {
                PlayerController giver = Context.NetworkGame.GetPlayer(Card.GivenBy);

                if (giver != null && giver.God != null)
                    god = giver.God;
            }

            if (god == null)
                return GiverIcon;
            if (god.BannerIcon != null)
                return god.BannerIcon;
            return god.DivinitySprite != null ? god.DivinitySprite : GiverIcon;
        }

        protected override void UpdateDescription()
        {
            string giverText = GiverGod != null && !string.IsNullOrEmpty(GiverGod.Name) ? string.Format(godTemplate, GiverGod.Name) : descriptionTemplate;

            if (DataToEarn == DataType.Eloquence)
                Description = $"{giverText}{string.Format(eloquenceTemplate, Amount)}";
            else if (DataToEarn == DataType.Soul)
                Description = $"{giverText}{string.Format(soulTemplate, Amount)}";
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

            if (EloquenceIcon == null)
                EloquenceIcon = Resources.Load<Sprite>("Sprites/UI/Icons/Eloquence");
            if (SoulIcon == null)
                SoulIcon = Resources.Load<Sprite>("Sprites/UI/Icons/Souls");
            if (GiverIcon == null)
                GiverIcon = Resources.Load<Sprite>("Sprites/UI/Effects/Everyone");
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
