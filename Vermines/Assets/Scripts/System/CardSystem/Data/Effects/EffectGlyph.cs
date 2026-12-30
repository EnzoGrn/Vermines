namespace Vermines.CardSystem.Data.Effect {

    /// <summary>
    /// Every icon that can be drawn in the effect line of a card (see the "Lexique des symboles" of the game aid).
    /// </summary>
    /// <remarks>
    /// The sprite of each icon is given by <see cref="EffectIconLibrary"/>. Append new values at the end, the values are serialized.
    /// </remarks>
    public enum EffectIcon {
        None = 0,

        // -- Resources
        Eloquence = 1,
        Souls     = 2,

        // -- Places
        Market       = 10,
        Courtyard    = 11,
        PartisanZone = 12,
        PassiveZone  = 13,

        // -- Cards
        Card              = 20,
        Partisan          = 21,
        Item              = 22,
        Tool              = 23,
        Equipment         = 24,
        DottedCard        = 25,
        ActivatePartisan  = 26,
        ActivateTool      = 27,
        AlreadySacrificed = 28,

        // -- Actions
        DiscardThis     = 40,
        DiscardPartisan = 41,
        DiscardTool     = 42,
        DiscardCard     = 43,
        SacrificeThis   = 44,
        SacrificeOther  = 45,
        SacrificeTool   = 46,
        RecycleThis     = 47,
        Recycle         = 48,
        RemoveThisTool  = 49,
        Draw            = 50,
        AddCard         = 51,
        OtherPlayer     = 52,

        // -- Banners (a number is written on them)
        EloquenceBanner = 60,
        SoulsBanner     = 61,
        ValueBanner     = 62,

        // -- Linkers
        Then        = 80,
        Consequence = 81,
        Or          = 82,
        Per         = 83,
        Separator   = 84,

        // -- Families
        BeeFamily = 100,
    }

    /// <summary>
    /// Kind of an element of the effect line.
    /// </summary>
    public enum EffectGlyphKind {

        /// <summary>
        /// A sprite of <see cref="EffectIconLibrary"/>.
        /// </summary>
        Icon,

        /// <summary>
        /// A value written with the card font, for example "+2", "1" or "-X".
        /// </summary>
        Number,

        /// <summary>
        /// A punctuation written with the card font, for example ":".
        /// </summary>
        Symbol,

        /// <summary>
        /// A word written with the card font, for example the name of a god.
        /// </summary>
        Text,

        /// <summary>
        /// A banner icon with a value written on it, for example the "-1" eloquence banner.
        /// </summary>
        Banner,
    }

    /// <summary>
    /// One element of the effect line of a card: an icon, a value or a word.
    /// </summary>
    [System.Serializable]
    public readonly struct EffectGlyph {

        #region Attributes

        /// <summary>
        /// Kind of the element.
        /// </summary>
        public readonly EffectGlyphKind Kind;

        /// <summary>
        /// Icon drawn (Icon and Banner kinds).
        /// </summary>
        public readonly EffectIcon Icon;

        /// <summary>
        /// Text drawn (Number, Symbol, Text and Banner kinds).
        /// </summary>
        public readonly string Text;

        #endregion

        #region Constructors

        public EffectGlyph(EffectGlyphKind kind, EffectIcon icon, string text)
        {
            Kind = kind;
            Icon = icon;
            Text = text;
        }

        #endregion

        #region Factories

        public static EffectGlyph FromIcon(EffectIcon icon)
        {
            return new EffectGlyph(EffectGlyphKind.Icon, icon, null);
        }

        public static EffectGlyph FromNumber(string value)
        {
            return new EffectGlyph(EffectGlyphKind.Number, EffectIcon.None, value);
        }

        public static EffectGlyph FromSymbol(string symbol)
        {
            return new EffectGlyph(EffectGlyphKind.Symbol, EffectIcon.None, symbol);
        }

        public static EffectGlyph FromText(string text)
        {
            return new EffectGlyph(EffectGlyphKind.Text, EffectIcon.None, text);
        }

        public static EffectGlyph FromBanner(EffectIcon banner, string value)
        {
            return new EffectGlyph(EffectGlyphKind.Banner, banner, value);
        }

        #endregion

        public override string ToString()
        {
            return Kind switch {
                EffectGlyphKind.Icon   => $"[{Icon}]",
                EffectGlyphKind.Banner => $"[{Icon}:{Text}]",
                _                      => Text
            };
        }
    }
}
