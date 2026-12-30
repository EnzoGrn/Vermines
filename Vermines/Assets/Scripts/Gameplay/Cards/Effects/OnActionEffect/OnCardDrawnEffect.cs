using System.Collections.Generic;
using UnityEngine;
using Fusion;

namespace Vermines.Gameplay.Cards.Effect {

    using Vermines.Gameplay.Phases.Enumerations;
    using Vermines.Gameplay.Commands.Deck;
    using Vermines.CardSystem.Data.Effect;
    using Vermines.CardSystem.Elements;
    using Vermines.Player;

    /// <summary>
    /// Each time the owner draws a card, plays the sub effect (e.g. Bellator: earn 2A then 1E).
    /// Wrapped in a passive effect: listens from Play (start of the owner's turn) to Stop (end of the turn, card sacrificed).
    /// Only the state authority listens, as it is the only peer that draws (DrawCommand) and changes the statistics.
    /// The end of turn draw (resolution phase, refilling the hand) does not count.
    /// </summary>
    [CreateAssetMenu(fileName = "New Effect", menuName = "Vermines/Card System/Card/Effects/Action/On Card Drawn.")]
    public class OnCardDrawnEffect : AEffect {

        #region Constants

        private static readonly string Template = "Each time you draw a card, ";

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

        #region Attributes

        /// <summary>
        /// The player whose draws are listened to, PlayerRef.None when the effect is not listening.
        /// </summary>
        private PlayerRef _Listened = PlayerRef.None;

        #endregion

        #region UI Elements

        /// <summary>
        /// Icon of a card draw.
        /// </summary>
        public Sprite DrawIcon = null;

        #endregion

        #region Effect

        public override void Play(PlayerRef player)
        {
            if (Context?.Runner == null || !Context.Runner.IsServer)
                return;
            Stop(player);

            _Listened = player;

            DrawCommand.CardDrawn += OnCardDrawn;
        }

        public override void Stop(PlayerRef player)
        {
            if (_Listened == PlayerRef.None)
                return;
            DrawCommand.CardDrawn -= OnCardDrawn;

            _Listened = PlayerRef.None;
        }

        private void OnCardDrawn(PlayerController player, ICard card)
        {
            if (player == null || player.Object == null || player.Object.InputAuthority != _Listened)
                return;
            if (Context.GameplayMode.PhaseManager.CurrentPhase == PhaseType.Resolution)
                return;
            if (SubEffect != null)
                SubEffect.Play(_Listened);
        }

        #endregion

        public override List<(string, Sprite)> Draw()
        {
            List<(string, Sprite)> elements = new() {
                { (null, DrawIcon) },
                { (":", null) }
            };

            if (SubEffect != null)
                elements.AddRange(SubEffect.Draw());
            return elements;
        }

        protected override void UpdateDescription()
        {
            string subDescription = SubEffect != null ? SubEffect.Description : string.Empty;

            if (subDescription.Length > 0)
                subDescription = char.ToLower(subDescription[0]) + subDescription[1..];
            Description = $"{Template}{subDescription}";
        }

        private void OnEnable()
        {
            UpdateDescription();

            if (DrawIcon == null)
                DrawIcon = Resources.Load<Sprite>("Sprites/UI/Effects/Draw");
        }

        #region Editor

        public override void OnValidate()
        {
            UpdateDescription();
        }

        #endregion
    }
}
