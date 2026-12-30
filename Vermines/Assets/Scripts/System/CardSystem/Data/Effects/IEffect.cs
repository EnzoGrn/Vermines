using System.Collections.Generic;
using UnityEngine;
using Fusion;

namespace Vermines.CardSystem.Data.Effect {
    using System;
    using Vermines.CardSystem.Elements;
    using Vermines.CardSystem.Enumerations;
    using Vermines.Core.Scene;

    public interface IEffect {

        /// <summary>
        /// The reference of the card.
        /// </summary>
        ICard Card { get; set; }

        /// <summary>
        /// The description of the effect.
        /// </summary>
        string Description { get; }

        /// <summary>
        /// The type of effect.
        /// </summary>
        EffectType Type { get; }

        AEffect SubEffect { get; set; }

        #region Methods

        /// <summary>
        /// Initialize the effect with the card.
        /// </summary>
        /// <param name="card">The card to link to the effect</param>
        void Initialize(SceneContext context, ICard card);

        /// <summary>
        /// Function for played the effect.
        /// </summary>
        void Play(PlayerRef player);

        /// <summary>
        /// Function that stop an effect, for example stoping a reduction in market.
        /// </summary>
        void Stop(PlayerRef player);

        /// <summary>
        /// Function called after an RPC, if needed.
        /// </summary>
        void NetworkEventFunction(PlayerRef player, string data);

        void OnAction(string ActionMessage, PlayerRef player, ICard card);

        /// <summary>
        /// Function for draw the effect.
        /// </summary>
        List<(string, Sprite)> Draw();

        /// <summary>
        /// Icons of the effect line, in reading order (see the "Lexique des symboles" of the game aid).
        /// </summary>
        List<EffectGlyph> GetGlyphs();

        /// <summary>
        /// Sentence of the effect in the current language.
        /// </summary>
        string LocalizedDescription { get; }

        #endregion
    }

    [System.Serializable]
    public abstract class AEffect : ScriptableObject, IEffect {

        public SceneContext Context;

        /// <summary>
        /// The reference of the card.
        /// </summary>
        virtual public ICard Card { get; set; }

        /// <summary>
        /// The description of the effect.
        /// </summary>
        virtual public string Description { get; set; }

        /// <summary>
        /// The type of effect.
        /// </summary>
        virtual public EffectType Type { get; set; } = EffectType.None;

        /// <summary>
        /// The sub effect of the effect.
        /// </summary>
        virtual public AEffect SubEffect { get; set; }

        #region Methods

        public void Initialize(SceneContext context, ICard card)
        {
            Context = context;
            Card    = card;

            if (SubEffect != null)
                SubEffect.Initialize(context, card);
            UpdateDescription();
        }

        /// <summary>
        /// True when this Discard effect must run even when the card is discarded without effect (see CardData.HasForcedDiscardEffect).
        /// </summary>
        public virtual bool IsForcedOnDiscard => false;

        public virtual void Play(PlayerRef player)
        {
            if (SubEffect != null)
                SubEffect.Play(player);
        }

        public virtual void Stop(PlayerRef player)
        {
            if (SubEffect != null)
                SubEffect.Stop(player);
        }

        public virtual void NetworkEventFunction(PlayerRef player, string data)
        {
            if (SubEffect != null)
                SubEffect.NetworkEventFunction(player, data);
        }

        public virtual void OnAction(string ActionMessage, PlayerRef player, ICard card)
        {
            if (SubEffect != null)
                SubEffect.OnAction(ActionMessage, player, card);
        }

        /// <summary>
        /// Legacy view of <see cref="GetGlyphs"/>: an icon gives (null, sprite), anything else (text, null).
        /// </summary>
        public List<(string, Sprite)> Draw()
        {
            List<(string, Sprite)> elements = new();
            EffectIconLibrary      library  = EffectIconLibrary.Instance;

            foreach (EffectGlyph glyph in GetGlyphs()) {
                if (glyph.Kind == EffectGlyphKind.Icon)
                    elements.Add((null, library.GetSprite(glyph.Icon)));
                else if (glyph.Kind == EffectGlyphKind.Banner)
                    elements.Add((glyph.Text, library.GetSprite(glyph.Icon)));
                else
                    elements.Add((glyph.Text, null));
            }
            return elements;
        }

        /// <summary>
        /// Icons of the effect line, in reading order.
        /// </summary>
        public List<EffectGlyph> GetGlyphs()
        {
            EffectGlyphBuilder builder = new();

            BuildGlyphs(builder);

            return builder.Glyphs;
        }

        /// <summary>
        /// Adds the icons of this effect (and of its sub-effect chain) to <paramref name="builder"/>.
        /// </summary>
        /// <remarks>
        /// A trigger (played, discarded, passive...) adds its icon then ":" then the icons of its sub-effect.
        /// An action (earn, draw...) adds its icons then, when it has a sub-effect, the "then" icon and the sub-effect.
        /// </remarks>
        public virtual void BuildGlyphs(EffectGlyphBuilder builder)
        {
            if (SubEffect != null)
                SubEffect.BuildGlyphs(builder);
        }

        /// <summary>
        /// True when the line of this effect starts with a cost written before ":" (for example "-X [Eloquence] : +X [Souls]"),
        /// so the trigger that contains it doesn't write its own ":".
        /// </summary>
        public virtual bool StartsWithCost => false;

        /// <summary>
        /// Sentence of this effect (and of its sub-effect chain) in the current language, without final period.
        /// The texts come from the "CardEffects" table, see <see cref="EffectLocalization"/>.
        /// </summary>
        public virtual string BuildText()
        {
            return SubEffect != null ? SubEffect.BuildText() : string.Empty;
        }

        /// <summary>
        /// Sentence of the sub-effect chain, empty when there is none.
        /// </summary>
        protected string SubText()
        {
            return SubEffect != null ? SubEffect.BuildText() : string.Empty;
        }

        /// <summary>
        /// "<paramref name="text"/>, then (sub-effect)", or <paramref name="text"/> alone when there is no sub-effect.
        /// </summary>
        protected string WithSubText(string text)
        {
            return EffectLocalization.Then(text, SubText());
        }

        /// <summary>
        /// Sentence of the effect in the current language, <see cref="Description"/> when the effect has no text.
        /// </summary>
        public string LocalizedDescription
        {
            get
            {
                string text = BuildText();

                return string.IsNullOrWhiteSpace(text) ? Description : EffectLocalization.Sentence(text);
            }
        }

        /// <summary>
        /// Whether this effect (and its sub-effect chain) currently has something to act on.
        /// Used by the UI to hide unavailable choices, and by Play() as a safety net.
        /// </summary>
        public virtual bool CanBePlayed(PlayerRef player, out string reasonKey)
        {
            reasonKey = null;

            return SubEffect == null || SubEffect.CanBePlayed(player, out reasonKey);
        }

        #endregion

        #region Editor

        protected virtual void UpdateDescription()
        {
            if (SubEffect != null)
                Description = SubEffect.Description;
        }

        virtual public void OnValidate() {}

        #endregion

        #region Comparator

        public override bool Equals(object obj)
        {
            if (obj is not AEffect other)
                return false;
            bool cardEqual = (Card == null && other.Card == null) || (Card != null && other.Card != null && Card.ID == other.Card.ID);

            return Type == other.Type && Description == other.Description && cardEqual;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Type, Description, Card?.ID ?? 0);
        }

        #endregion
    }
}
