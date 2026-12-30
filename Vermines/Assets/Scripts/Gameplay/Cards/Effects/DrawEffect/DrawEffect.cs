using System.Collections.Generic;
using System.Linq;
using OMGG.DesignPattern;
using UnityEngine;
using Fusion;

namespace Vermines.Gameplay.Cards.Effect {

    using Vermines.CardSystem.Data.Effect;
    using Vermines.Gameplay.Commands.Deck;
    using Vermines.Player;

    [CreateAssetMenu(fileName = "New Effect", menuName = "Vermines/Card System/Card/Effects/Draw/Draw cards.")]
    public class DrawEffect : AEffect {

        #region Constants

        private static readonly string drawTemplate = "Draw {0} card";
        private static readonly string everyoneDrawTemplate = "Everyone draws {0} card";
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
        private bool _Everyone = false;

        public bool Everyone
        {
            get => _Everyone;
            set
            {
                _Everyone = value;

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

        private void Draw(PlayerController player, int amount)
        { 
            for (int i = 0; i < amount; i++)
                CommandInvoker.ExecuteCommand(new DrawCommand(player));
        }

        public override void Play(PlayerRef playerRef)
        {
            PlayerController originPlayer = Context.NetworkGame.GetPlayer(playerRef);

            if (Everyone) { // Except you
                List<PlayerController> players = Context.Runner.GetAllBehaviours<PlayerController>();

                foreach (PlayerController player in players) {
                    if (playerRef == player.Object.InputAuthority)
                        continue;
                    Draw(player, Amount);
                }
            } else {
                Draw(originPlayer, Amount);
            }

            base.Play(playerRef);
        }

        #region Visual

        public override void BuildGlyphs(EffectGlyphBuilder builder)
        {
            if (Everyone)
                builder.Icon(EffectIcon.OtherPlayer);
            builder.Icon(EffectIcon.Draw).Number(Amount).Effect(SubEffect, true);
        }

        public override string BuildText()
        {
            string key = Everyone ? "effect.draw.others" : "effect.draw";

            key += Amount > 1 ? ".other" : ".one";

            return WithSubText(EffectLocalization.Format(key, ("count", Amount.ToString())));
        }

        #endregion

        protected override void UpdateDescription()
        {
            if (Everyone)
                Description = $"{string.Format(everyoneDrawTemplate, Amount)}";
            else
                Description = $"{string.Format(drawTemplate, Amount)}";

            if (Amount > 1)
                Description += "s";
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
    }
}
