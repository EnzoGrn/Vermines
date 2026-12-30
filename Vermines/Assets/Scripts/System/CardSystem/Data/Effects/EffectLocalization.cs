using System.Collections.Generic;
using System.Text;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization;
using UnityEngine;
using System;

namespace Vermines.CardSystem.Data.Effect {

    using Vermines.CardSystem.Enumerations;
    using Vermines.CardSystem.Elements;

    /// <summary>
    /// Texts of the card effects, read from the "CardEffects" string table (Resources/Localization/Tables/CardEffects).
    /// </summary>
    /// <remarks>
    /// Each effect builds its sentence from the entries of the table (see <see cref="AEffect.BuildText"/>), the placeholders
    /// are written {name} and replaced by <see cref="Format"/>. A missing table or entry falls back to the English text
    /// written here, so the editor and an unlocalized build still show a readable sentence.
    /// </remarks>
    public static class EffectLocalization {

        #region Constants

        /// <summary>
        /// Name of the string table.
        /// </summary>
        public const string TableName = "CardEffects";

        /// <summary>
        /// English text of every entry, used when the table can't be read.
        /// </summary>
        private static readonly Dictionary<string, string> _Fallbacks = new() {
            { "effect.trigger.play",                   "When played: {sub}" },
            { "effect.trigger.activate",               "Activate: {sub}" },
            { "effect.trigger.passive",                "While in your partisan area: {sub}" },
            { "effect.trigger.discard",                "Discard {card}: {sub}" },
            { "effect.trigger.sacrifice",              "Sacrifice {card}: {sub}" },
            { "effect.trigger.recycle",                "Recycle {card}: {sub}" },
            { "effect.trigger.play_or_discard",        "Play or discard {card}: {sub}" },
            { "effect.trigger.destroy",                "When discarded, {card} is removed from the game: {sub}" },
            { "effect.trigger.game_start",             "At the start of the game: {sub}" },
            { "effect.trigger.other_discard",          "while in your partisan area, each time you discard another {target}: {sub}" },
            { "effect.trigger.other_discard.god",      "the first time each turn you discard another {target}: {sub}" },
            { "effect.trigger.other_sacrifice",        "Sacrifice another partisan: {sub}" },
            { "effect.trigger.other_sacrifice.god",    "On your first sacrifice each turn: {sub}" },
            { "effect.trigger.other_recycle",          "Recycle an item: {sub}" },
            { "effect.trigger.card_added_courtyard",   "while in your partisan area, each time a card is added to the courtyard: {sub}" },
            { "effect.trigger.card_drawn",             "each time you draw a card, {sub}" },
            { "effect.trigger.card_played",            "{sub} each time you play a partisan" },
            { "effect.link.then",                      "{a}, then {b}" },
            { "effect.link.and",                       "{a} and {b}" },
            { "effect.link.or",                        "{a}\nor: {b}" },
            { "effect.resource.eloquence",             "{amount} Eloquence" },
            { "effect.resource.souls.one",             "{amount} Soul" },
            { "effect.resource.souls.other",           "{amount} Souls" },
            { "effect.target.partisan",                "partisan" },
            { "effect.target.item",                    "item" },
            { "effect.target.equipment",               "equipment" },
            { "effect.earn",                           "earn {value}" },
            { "effect.earn.others",                    "the other players earn {value}" },
            { "effect.draw.one",                       "draw {count} card" },
            { "effect.draw.other",                     "draw {count} cards" },
            { "effect.draw.others.one",                "the other players draw {count} card" },
            { "effect.draw.others.other",              "the other players draw {count} cards" },
            { "effect.discard_card",                   "discard {count} card" },
            { "effect.add_courtyard",                  "add a card to the courtyard" },
            { "effect.sacrifice_partisan",             "sacrifice a partisan" },
            { "effect.for_each",                       "earn {value} per {what}" },
            { "effect.what.partisan.play",             "partisan in your partisan area" },
            { "effect.what.partisan.graveyard",        "partisan you have sacrificed" },
            { "effect.what.equipment.play",            "equipment in play" },
            { "effect.what.equipment.graveyard",       "equipment you have sacrificed" },
            { "effect.what.tools.play",                "item in play" },
            { "effect.what.tools.graveyard",           "item you have sacrificed" },
            { "effect.what.courtyard",                 "slot of the courtyard holding a partisan" },
            { "effect.what.bee_sacrificed",            "other bee you have sacrificed" },
            { "effect.condition",                      "earn {value} if {condition}" },
            { "effect.condition.sacrifice3",           "you have sacrificed 3 {card}" },
            { "effect.shop_reduction",                 "your purchases cost {value} less" },
            { "effect.shop_reduction.market",          "your purchases in the market cost {value} less" },
            { "effect.shop_reduction.courtyard",       "your purchases in the courtyard cost {value} less" },
            { "effect.free_card.market",               "once per turn, take {count} card of the market for free" },
            { "effect.free_card.courtyard",            "once per turn, take {count} card of the courtyard for free" },
            { "effect.spend",                          "spend {value}: {sub}" },
            { "effect.spend.alone",                    "spend {value}" },
            { "effect.spend_to_earn",                  "spend {spend}: earn {earn}" },
            { "effect.copy_partisan",                  "play the effect of a partisan visible in the courtyard or in a partisan area" },
            { "effect.copy_tool",                      "play the effect of an item of the market" },
            { "effect.play_sacrificed",                "play the effect of one of your sacrificed partisans" },
            { "effect.reborn",                         "bring back a sacrificed partisan into play" },
            { "effect.silence",                        "cancel the next activation of another partisan's effect, that partisan is worth {value} until the next turn" },
            { "effect.slot_on_table",                  "you can have up to {count} partisans in your partisan area" },
            { "effect.give_card",                      "place 1 {name} in the discard pile of another player ({max} max per opponent)" },
            { "effect.giver_earns",                    "{god} earns {value}" },
            { "effect.giver_earns.player",             "the player who gave you this card earns {value}" },
            { "effect.remove_to_earn",                 "sacrifice 1 {target} from your hand or discard pile: {sub}" },
            { "effect.this_card",                      "this card" },
        };

        #endregion

        #region Attributes

        /// <summary>
        /// Color of the eloquence amounts in the texts.
        /// </summary>
        public static string EloquenceColor = "#7B3F9E";

        /// <summary>
        /// Color of the soul amounts in the texts.
        /// </summary>
        public static string SoulsColor = "#C62828";

        /// <summary>
        /// Writes the eloquence and the souls as their icon in the texts ("2 [icon]") instead of their name ("2 Eloquence").
        /// The icons are the TMP sprite assets Resources/Sprite Assets/Eloquence and Souls (made from Sprites/UI/Icons),
        /// their size and height on the line are set in those assets (Sprite Glyph Table: Scale, BY).
        /// </summary>
        public static bool InlineIcons = true;

        /// <summary>
        /// Tags of the eloquence and souls icons, usable in any TMP text.
        /// </summary>
        public const string EloquenceIcon = "<sprite=\"Eloquence\" index=0>";
        public const string SoulsIcon     = "<sprite=\"Souls\" index=0>";

        /// <summary>
        /// Texts already read for the current language.
        /// </summary>
        private static readonly Dictionary<string, string> _Cache = new();

        private static bool _ListeningLocale = false;

        #endregion

        #region Events

        /// <summary>
        /// Raised when the player changes the language.
        /// </summary>
        public static event Action LanguageChanged {
            add {
                ListenLocale();
                _LanguageChanged += value;
            }
            remove {
                _LanguageChanged -= value;
            }
        }

        private static Action _LanguageChanged;

        #endregion

        #region Getters

        /// <summary>
        /// Every key of the table with its English text.
        /// </summary>
        public static IReadOnlyDictionary<string, string> Fallbacks => _Fallbacks;

        #endregion

        #region Methods

        /// <summary>
        /// Text of <paramref name="key"/> for the current language, its English text when missing.
        /// </summary>
        public static string Get(string key)
        {
            ListenLocale();

            if (_Cache.TryGetValue(key, out string cached))
                return cached;
            string fallback = _Fallbacks.TryGetValue(key, out string english) ? english : key;
            string value    = fallback;

            try {
                if (Application.isPlaying && LocalizationSettings.HasSettings) {
                    string localized = new LocalizedString(TableName, key).GetLocalizedString();

                    if (!string.IsNullOrEmpty(localized) && !localized.StartsWith("No translation found"))
                        value = localized;
                }
            } catch (Exception exception) {
                Debug.LogWarning($"[EffectLocalization] Cannot localize '{key}': {exception.Message}");
            }

            if (Application.isPlaying)
                _Cache[key] = value;
            return value;
        }

        /// <summary>
        /// Text of <paramref name="key"/> with its {name} placeholders replaced.
        /// </summary>
        public static string Format(string key, params (string Name, string Value)[] arguments)
        {
            return Replace(Get(key), arguments);
        }

        /// <summary>
        /// Replaces the {name} placeholders of <paramref name="format"/>.
        /// </summary>
        public static string Replace(string format, params (string Name, string Value)[] arguments)
        {
            if (string.IsNullOrEmpty(format) || arguments == null)
                return format;
            StringBuilder builder = new(format);

            foreach ((string name, string value) in arguments)
                builder.Replace("{" + name + "}", value ?? string.Empty);
            return builder.ToString();
        }

        /// <summary>
        /// "2 Eloquence" or "3 Souls", in bold with the color of the resource.
        /// </summary>
        public static string Resource(int amount, DataType data)
        {
            return Resource(amount.ToString(), data, Math.Abs(amount) > 1);
        }

        /// <summary>
        /// "X Eloquence" or "2X Souls" for an amount chosen by the player.
        /// </summary>
        public static string Resource(string amount, DataType data, bool plural = true)
        {
            if (InlineIcons)
                return ResourceIcon(amount, data);
            string key = data == DataType.Soul
                ? (plural ? "effect.resource.souls.other" : "effect.resource.souls.one")
                : "effect.resource.eloquence";
            string color = data == DataType.Soul ? SoulsColor : EloquenceColor;

            return $"<b><color={color}>{Format(key, ("amount", amount))}</color></b>";
        }

        /// <summary>
        /// The amount in bold with the color of the resource, followed by the icon of the resource (on the same line).
        /// </summary>
        public static string ResourceIcon(string amount, DataType data)
        {
            string color = data == DataType.Soul ? SoulsColor : EloquenceColor;
            string icon  = data == DataType.Soul ? SoulsIcon : EloquenceIcon;

            return $"<b><color={color}>{amount}</color></b>\u00A0{icon}";
        }

        /// <summary>
        /// Name of the card in bold, or "this card" when the effect isn't linked to a card yet.
        /// </summary>
        public static string CardName(ICard card)
        {
            if (card?.Data == null || string.IsNullOrEmpty(card.Data.Name))
                return Get("effect.this_card");
            return $"<b>{card.Data.Name}</b>";
        }

        /// <summary>
        /// Name of a card type ("partisan", "item"...).
        /// </summary>
        public static string Target(CardType type)
        {
            return type switch {
                CardType.Partisan  => Get("effect.target.partisan"),
                CardType.Equipment => Get("effect.target.equipment"),
                _                  => Get("effect.target.item")
            };
        }

        /// <summary>
        /// "a, then b", or the non empty one of the two.
        /// </summary>
        public static string Then(string first, string second)
        {
            if (string.IsNullOrEmpty(second))
                return first;
            if (string.IsNullOrEmpty(first))
                return second;
            return Format("effect.link.then", ("a", first), ("b", second));
        }

        /// <summary>
        /// Upper case on the first letter (rich text tags are skipped) and a final period.
        /// </summary>
        public static string Sentence(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;
            text = SetFirstLetter(text.Trim(), true);

            char last = LastVisibleChar(text);

            if (last != '.' && last != '!' && last != '?' && last != ':')
                text += ".";
            return text;
        }

        /// <summary>
        /// Lower case on the first letter (rich text tags are skipped).
        /// </summary>
        public static string Lower(string text)
        {
            return SetFirstLetter(text, false);
        }

        private static string SetFirstLetter(string text, bool upper)
        {
            if (string.IsNullOrEmpty(text))
                return text;
            bool inTag = false;

            for (int i = 0; i < text.Length; i++) {
                char c = text[i];

                if (c == '<') {
                    inTag = true;
                } else if (c == '>') {
                    inTag = false;
                } else if (!inTag && char.IsLetter(c)) {
                    char changed = upper ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c);

                    return text[..i] + changed + text[(i + 1)..];
                } else if (!inTag && !char.IsWhiteSpace(c)) {
                    return text;
                }
            }
            return text;
        }

        private static char LastVisibleChar(string text)
        {
            bool inTag = false;

            for (int i = text.Length - 1; i >= 0; i--) {
                char c = text[i];

                if (c == '>') {
                    inTag = true;
                } else if (c == '<') {
                    inTag = false;
                } else if (!inTag && !char.IsWhiteSpace(c)) {
                    return c;
                }
            }
            return '\0';
        }

        private static void ListenLocale()
        {
            if (_ListeningLocale || !Application.isPlaying)
                return;
            try {
                LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
                _ListeningLocale = true;
            } catch (Exception exception) {
                Debug.LogWarning($"[EffectLocalization] Cannot follow the language: {exception.Message}");
            }
        }

        private static void OnLocaleChanged(Locale locale)
        {
            _Cache.Clear();
            _LanguageChanged?.Invoke();
        }

        #endregion
    }
}
