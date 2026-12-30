using System.Collections.Generic;
using System.Text;

namespace Vermines.CardSystem.Data.Effect {

    using Vermines.CardSystem.Enumerations;

    /// <summary>
    /// Builds the effect line of a card, element by element (see <see cref="AEffect.BuildGlyphs"/>).
    /// </summary>
    /// <example>
    /// Imperatrix: [PassiveZone] : [DiscardPartisan] = +2 [Eloquence] [Then] +3 [Souls]
    /// </example>
    public class EffectGlyphBuilder {

        #region Attributes

        /// <summary>
        /// Elements already added, in reading order.
        /// </summary>
        public readonly List<EffectGlyph> Glyphs = new();

        #endregion

        #region Getters

        /// <summary>
        /// Number of elements already added.
        /// </summary>
        public int Count => Glyphs.Count;

        #endregion

        #region Methods

        public EffectGlyphBuilder Icon(EffectIcon icon)
        {
            if (icon != EffectIcon.None)
                Glyphs.Add(EffectGlyph.FromIcon(icon));
            return this;
        }

        public EffectGlyphBuilder Number(string value)
        {
            if (!string.IsNullOrEmpty(value))
                Glyphs.Add(EffectGlyph.FromNumber(value));
            return this;
        }

        public EffectGlyphBuilder Number(int value)
        {
            return Number(value.ToString());
        }

        public EffectGlyphBuilder Symbol(string symbol)
        {
            if (!string.IsNullOrEmpty(symbol))
                Glyphs.Add(EffectGlyph.FromSymbol(symbol));
            return this;
        }

        public EffectGlyphBuilder Text(string text)
        {
            if (!string.IsNullOrEmpty(text))
                Glyphs.Add(EffectGlyph.FromText(text));
            return this;
        }

        public EffectGlyphBuilder Banner(EffectIcon banner, string value)
        {
            Glyphs.Add(EffectGlyph.FromBanner(banner, value));
            return this;
        }

        /// <summary>
        /// ":" between the trigger of an effect and what it does.
        /// </summary>
        public EffectGlyphBuilder Colon()
        {
            return Symbol(":");
        }

        /// <summary>
        /// "Puis, et" icon between two actions.
        /// </summary>
        public EffectGlyphBuilder Then()
        {
            return Icon(EffectIcon.Then);
        }

        /// <summary>
        /// "=" icon: the consequence of what comes before.
        /// </summary>
        public EffectGlyphBuilder Consequence()
        {
            return Icon(EffectIcon.Consequence);
        }

        /// <summary>
        /// "/" icon: per.
        /// </summary>
        public EffectGlyphBuilder Per()
        {
            return Icon(EffectIcon.Per);
        }

        /// <summary>
        /// "||" icon: the card has several effects.
        /// </summary>
        public EffectGlyphBuilder Or()
        {
            return Icon(EffectIcon.Or);
        }

        /// <summary>
        /// "+2 [Eloquence]" or "-2 [Souls]", the sign is written for positive values when <paramref name="signed"/> is true.
        /// </summary>
        public EffectGlyphBuilder Resource(int amount, DataType data, bool signed = true)
        {
            Number(signed && amount >= 0 ? $"+{amount}" : amount.ToString());

            return Icon(ResourceIcon(data));
        }

        /// <summary>
        /// "+X [Eloquence]" for a value chosen by the player.
        /// </summary>
        public EffectGlyphBuilder Resource(string amount, DataType data)
        {
            Number(amount);

            return Icon(ResourceIcon(data));
        }

        /// <summary>
        /// Adds the elements of <paramref name="effect"/>, after the "Then" icon when <paramref name="linkWithThen"/> is true.
        /// </summary>
        public EffectGlyphBuilder Effect(AEffect effect, bool linkWithThen = false)
        {
            if (effect == null)
                return this;
            if (linkWithThen)
                Then();
            effect.BuildGlyphs(this);

            return this;
        }

        public static EffectIcon ResourceIcon(DataType data)
        {
            return data == DataType.Soul ? EffectIcon.Souls : EffectIcon.Eloquence;
        }

        public override string ToString()
        {
            StringBuilder builder = new();

            foreach (EffectGlyph glyph in Glyphs)
                builder.Append(glyph.ToString()).Append(' ');
            return builder.ToString().TrimEnd();
        }

        #endregion
    }
}
