using UnityEngine.Localization.Settings;
using UnityEngine.Localization;
using UnityEngine;
using System;

namespace Vermines.UI.Courtyard {

    using Text = TMPro.TMP_Text;

    /// <summary>
    /// Texts of the courtyard, read from the "Courtyard" string table (Resources/Localization/Tables/Courtyard).
    /// </summary>
    /// <remarks>
    /// A missing table or entry falls back to the text given by the caller (the French text of the prefab),
    /// so the courtyard still shows something readable.
    /// </remarks>
    public static class CourtyardLocalization {

        #region Constants

        /// <summary>
        /// Name of the string table.
        /// </summary>
        public const string TableName = "Courtyard";

        /// <summary>
        /// Text shown on the support when no card is chosen.
        /// </summary>
        public const string HintKey = "courtyard.hint";

        /// <summary>
        /// Label of the buy button.
        /// </summary>
        public const string BuyKey = "courtyard.buy";

        /// <summary>
        /// Label of the cancel button.
        /// </summary>
        public const string CancelKey = "courtyard.cancel";

        /// <summary>
        /// Reason shown under the buttons when it is not the player's turn.
        /// </summary>
        public const string NotYourTurnKey = "courtyard.not_your_turn";

        /// <summary>
        /// Reason shown under the buttons when the player can't pay, {0} = missing eloquence.
        /// </summary>
        public const string NotEnoughEloquenceKey = "courtyard.not_enough_eloquence";

        /// <summary>
        /// Speech bubble of the bard at the entrance of the courtyard.
        /// </summary>
        public const string EntranceHintKey = "courtyard.entrance.hint";

        /// <summary>
        /// Speech bubble of the partisan whose effect lowers the courtyard prices, {0} = eloquence saved.
        /// </summary>
        public const string EntranceReductionKey = "courtyard.entrance.reduction";

        /// <summary>
        /// Speech bubble of the partisan whose effect offers a card of the courtyard.
        /// </summary>
        public const string EntranceFreeKey = "courtyard.entrance.free";

        #endregion

        #region Events

        /// <summary>
        /// Raised when the player changes the language.
        /// </summary>
        public static event Action LanguageChanged {
            add {
                if (_LanguageChanged == null)
                    LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
                _LanguageChanged += value;
            }
            remove {
                _LanguageChanged -= value;

                if (_LanguageChanged == null)
                    LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
            }
        }

        private static Action _LanguageChanged;

        #endregion

        #region Methods

        /// <summary>
        /// Text of <paramref name="key"/> for the current language, or <paramref name="fallback"/> when missing.
        /// </summary>
        public static string Get(string key, string fallback)
        {
            try {
                string value = new LocalizedString(TableName, key).GetLocalizedString();

                if (string.IsNullOrEmpty(value) || value.StartsWith("No translation found"))
                    return fallback;
                return value;
            } catch (Exception exception) {
                Debug.LogWarning($"[CourtyardLocalization] Cannot localize '{key}': {exception.Message}");

                return fallback;
            }
        }

        /// <summary>
        /// Text of <paramref name="key"/> with its arguments, or <paramref name="fallback"/> formatted the same way.
        /// </summary>
        public static string Format(string key, string fallback, params object[] arguments)
        {
            string format = Get(key, fallback);

            try {
                return string.Format(format, arguments);
            } catch (FormatException) {
                Debug.LogWarning($"[CourtyardLocalization] Bad format for '{key}': {format}");

                return string.Format(fallback, arguments);
            }
        }

        /// <summary>
        /// Writes the text of <paramref name="key"/> in <paramref name="label"/>, <paramref name="fallback"/> when missing.
        /// </summary>
        public static void Apply(Text label, string key, string fallback)
        {
            if (label != null)
                label.text = Get(key, fallback);
        }

        private static void OnLocaleChanged(Locale locale)
        {
            _LanguageChanged?.Invoke();
        }

        #endregion
    }
}
