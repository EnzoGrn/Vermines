using System.Collections.Generic;
using UnityEngine;

namespace Vermines.CardSystem.Data.Effect {

    /// <summary>
    /// Sprites of the effect icons (see <see cref="EffectIcon"/>) and how big they are drawn in an effect line.
    /// </summary>
    /// <remarks>
    /// The asset is loaded from Resources/ScriptableObject/UI/EffectIconLibrary. An icon missing from the asset is
    /// loaded from its default sprite (Sprites/UI/Effects or Sprites/UI/Icons), so the asset only has to list the overrides.
    /// </remarks>
    [CreateAssetMenu(fileName = "EffectIconLibrary", menuName = "Vermines/Card System/Card/Effects/Effect Icon Library")]
    public class EffectIconLibrary : ScriptableObject {

        #region Types

        /// <summary>
        /// Sprite and drawing size of one icon.
        /// </summary>
        [System.Serializable]
        public class Entry {

            /// <summary>
            /// Icon described by this entry.
            /// </summary>
            public EffectIcon Icon = EffectIcon.None;

            /// <summary>
            /// Sprite of the icon.
            /// </summary>
            public Sprite Sprite = null;

            /// <summary>
            /// Height of the visible part of the sprite, relative to the height of a card icon (1 = a card icon).
            /// </summary>
            [Min(0.01f)]
            public float Height = 1f;

            /// <summary>
            /// Visible part of the sprite, normalized in the sprite rect (x, y from the bottom left, width, height).
            /// The transparent margin around it is ignored when the icons are placed side by side.
            /// </summary>
            public Rect Trim = new(0f, 0f, 1f, 1f);
        }

        /// <summary>
        /// Default sprite and size of an icon, used when the asset doesn't list it.
        /// </summary>
        private readonly struct Default {

            public readonly string Path;
            public readonly float  Height;
            public readonly Rect   Trim;

            public Default(string path, float height, Rect trim)
            {
                Path   = path;
                Height = height;
                Trim   = trim;
            }
        }

        #endregion

        #region Constants

        /// <summary>
        /// Path of the asset in a Resources folder.
        /// </summary>
        public const string ResourcePath = "ScriptableObject/UI/EffectIconLibrary";

        /// <summary>
        /// Default sprites (path in Resources), heights and visible parts, measured on the sprites of the project.
        /// </summary>
        private static readonly Dictionary<EffectIcon, Default> _Defaults = new() {
            { EffectIcon.Eloquence,          new Default("Sprites/UI/Icons/Eloquence_transparent", 0.72f, new Rect(0.000f, 0.069f, 0.934f, 0.890f)) },
            { EffectIcon.Souls,              new Default("Sprites/UI/Icons/Souls_transparent", 0.72f, new Rect(0.000f, 0.000f, 1.000f, 1.000f)) },
            { EffectIcon.Market,             new Default("Sprites/UI/Effects/Market", 0.95f, new Rect(0.122f, 0.134f, 0.756f, 0.733f)) },
            { EffectIcon.Courtyard,          new Default("Sprites/UI/Effects/Courtyard", 0.86f, new Rect(0.071f, 0.116f, 0.859f, 0.770f)) },
            { EffectIcon.PartisanZone,       new Default("Sprites/UI/Effects/Partisan_Zone", 0.75f, new Rect(0.202f, 0.301f, 0.596f, 0.398f)) },
            { EffectIcon.PassiveZone,        new Default("Sprites/UI/Effects/CardPlayedPassive", 0.75f, new Rect(0.202f, 0.301f, 0.593f, 0.398f)) },
            { EffectIcon.Card,               new Default("Sprites/UI/Effects/Card", 1.00f, new Rect(0.240f, 0.188f, 0.519f, 0.628f)) },
            { EffectIcon.Partisan,           new Default("Sprites/UI/Effects/Partisan_Card", 1.00f, new Rect(0.240f, 0.188f, 0.519f, 0.628f)) },
            { EffectIcon.Item,               new Default("Sprites/UI/Effects/Item_Card", 1.00f, new Rect(0.244f, 0.188f, 0.516f, 0.628f)) },
            { EffectIcon.Tool,               new Default("Sprites/UI/Effects/Tool_Card", 1.00f, new Rect(0.240f, 0.188f, 0.519f, 0.628f)) },
            { EffectIcon.Equipment,          new Default("Sprites/UI/Effects/Equipment_Card", 1.00f, new Rect(0.240f, 0.188f, 0.519f, 0.628f)) },
            { EffectIcon.DottedCard,         new Default("Sprites/UI/Effects/DottedCard", 1.00f, new Rect(0.240f, 0.188f, 0.519f, 0.628f)) },
            { EffectIcon.ActivatePartisan,   new Default("Sprites/UI/Effects/Partisan_Card_Effect", 1.30f, new Rect(0.032f, 0.003f, 0.933f, 0.997f)) },
            { EffectIcon.ActivateTool,       new Default("Sprites/UI/Effects/Tool_Card_Effect", 1.30f, new Rect(0.032f, 0.003f, 0.933f, 0.997f)) },
            { EffectIcon.AlreadySacrificed,  new Default("Sprites/UI/Effects/Already_sacrified_card", 1.00f, new Rect(0.154f, 0.165f, 0.689f, 0.670f)) },
            { EffectIcon.DiscardThis,        new Default("Sprites/UI/Effects/Discard_This_Card", 1.00f, new Rect(0.240f, 0.188f, 0.516f, 0.628f)) },
            { EffectIcon.DiscardPartisan,    new Default("Sprites/UI/Effects/DiscardPartisan", 1.00f, new Rect(0.240f, 0.185f, 0.519f, 0.628f)) },
            { EffectIcon.DiscardTool,        new Default("Sprites/UI/Effects/DiscardTool", 1.00f, new Rect(0.240f, 0.182f, 0.519f, 0.634f)) },
            { EffectIcon.DiscardCard,        new Default("Sprites/UI/Effects/Discard_A_Card", 1.05f, new Rect(0.151f, 0.142f, 0.699f, 0.719f)) },
            { EffectIcon.SacrificeThis,      new Default("Sprites/UI/Effects/Sacrificed_This_Card", 1.00f, new Rect(0.154f, 0.170f, 0.689f, 0.668f)) },
            { EffectIcon.SacrificeOther,     new Default("Sprites/UI/Effects/Sacrificed_Other_Partisan_Card", 1.00f, new Rect(0.154f, 0.168f, 0.689f, 0.670f)) },
            { EffectIcon.SacrificeTool,      new Default("Sprites/UI/Effects/Sacrificed_Tool_Card", 1.00f, new Rect(0.154f, 0.165f, 0.689f, 0.673f)) },
            { EffectIcon.RecycleThis,        new Default("Sprites/UI/Effects/Replace_Card", 1.00f, new Rect(0.240f, 0.188f, 0.519f, 0.628f)) },
            { EffectIcon.Recycle,            new Default("Sprites/UI/Effects/Replace", 0.85f, new Rect(0.189f, 0.165f, 0.622f, 0.670f)) },
            { EffectIcon.RemoveThisTool,     new Default("Sprites/UI/Effects/Remove_Tool_Card", 1.00f, new Rect(0.157f, 0.162f, 0.686f, 0.673f)) },
            { EffectIcon.Draw,               new Default("Sprites/UI/Effects/Draw", 0.68f, new Rect(0.003f, 0.196f, 0.997f, 0.608f)) },
            { EffectIcon.AddCard,            new Default("Sprites/UI/Effects/AddCard", 1.00f, new Rect(0.173f, 0.179f, 0.593f, 0.645f)) },
            { EffectIcon.OtherPlayer,        new Default("Sprites/UI/Effects/Everyone", 0.75f, new Rect(0.337f, 0.341f, 0.340f, 0.304f)) },
            { EffectIcon.EloquenceBanner,    new Default("Sprites/UI/Effects/Eloquence_Banner", 1.45f, new Rect(0.199f, 0.045f, 0.599f, 0.909f)) },
            { EffectIcon.SoulsBanner,        new Default("Sprites/UI/Effects/Soul_banner", 1.45f, new Rect(0.199f, 0.045f, 0.599f, 0.909f)) },
            { EffectIcon.ValueBanner,        new Default("Sprites/UI/Effects/Value_Changed", 1.45f, new Rect(0.199f, 0.045f, 0.599f, 0.909f)) },
            { EffectIcon.Then,               new Default("Sprites/UI/Effects/Then", 0.42f, new Rect(0.391f, 0.344f, 0.218f, 0.312f)) },
            { EffectIcon.Consequence,        new Default("Sprites/UI/Effects/Consequence", 0.36f, new Rect(0.295f, 0.381f, 0.407f, 0.241f)) },
            { EffectIcon.Or,                 new Default("Sprites/UI/Effects/Or", 0.95f, new Rect(0.429f, 0.287f, 0.138f, 0.426f)) },
            { EffectIcon.Per,                new Default("Sprites/UI/Effects/Per", 0.85f, new Rect(0.404f, 0.301f, 0.189f, 0.401f)) },
            { EffectIcon.Separator,          new Default("Sprites/UI/Effects/Separator", 0.04f, new Rect(0.000f, 0.483f, 1.000f, 0.017f)) },
            { EffectIcon.BeeFamily,          new Default("Sprites/Card/Bee/Icon", 0.75f, new Rect(0.000f, 0.000f, 1.000f, 1.000f)) },
        };

        #endregion

        #region Attributes

        /// <summary>
        /// Icons whose sprite or size differ from the defaults.
        /// </summary>
        [SerializeField]
        private List<Entry> _Entries = new();

        /// <summary>
        /// Every icon, defaults included, built on first use.
        /// </summary>
        private Dictionary<EffectIcon, Entry> _Cache;

        private static EffectIconLibrary _Instance;

        #endregion

        #region Getters

        /// <summary>
        /// Library of the project, or an empty one using the default sprites when the asset is missing.
        /// </summary>
        public static EffectIconLibrary Instance
        {
            get
            {
                if (_Instance == null) {
                    _Instance = Resources.Load<EffectIconLibrary>(ResourcePath);

                    if (_Instance == null) {
                        _Instance           = CreateInstance<EffectIconLibrary>();
                        _Instance.hideFlags = HideFlags.DontSave;
                    }
                }
                return _Instance;
            }
        }

        /// <summary>
        /// Every icon that has a default sprite, in declaration order.
        /// </summary>
        public static IEnumerable<EffectIcon> DefaultIcons => _Defaults.Keys;

        #endregion

        #region Methods

        /// <summary>
        /// Sprite and size of <paramref name="icon"/>, or null when no sprite exists for it.
        /// </summary>
        public Entry Get(EffectIcon icon)
        {
            _Cache ??= BuildCache();

            return _Cache.TryGetValue(icon, out Entry entry) ? entry : null;
        }

        /// <summary>
        /// Sprite of <paramref name="icon"/>, or null when no sprite exists for it.
        /// </summary>
        public Sprite GetSprite(EffectIcon icon)
        {
            return Get(icon)?.Sprite;
        }

        /// <summary>
        /// Forgets the resolved sprites, to apply a change made to the asset.
        /// </summary>
        public void ClearCache()
        {
            _Cache = null;
        }

        private Dictionary<EffectIcon, Entry> BuildCache()
        {
            Dictionary<EffectIcon, Entry> cache = new();

            foreach (Entry entry in _Entries) {
                if (entry == null || entry.Icon == EffectIcon.None || entry.Sprite == null)
                    continue;
                cache[entry.Icon] = entry;
            }

            foreach (KeyValuePair<EffectIcon, Default> pair in _Defaults) {
                if (cache.ContainsKey(pair.Key))
                    continue;
                Sprite sprite = Resources.Load<Sprite>(pair.Value.Path);

                if (sprite == null) {
                    Debug.LogWarning($"[EffectIconLibrary] Sprite not found for {pair.Key}: Resources/{pair.Value.Path}");

                    continue;
                }
                cache[pair.Key] = new Entry {
                    Icon   = pair.Key,
                    Sprite = sprite,
                    Height = pair.Value.Height,
                    Trim   = pair.Value.Trim
                };
            }
            return cache;
        }

        private void OnValidate()
        {
            ClearCache();
        }

        #endregion
    }
}
