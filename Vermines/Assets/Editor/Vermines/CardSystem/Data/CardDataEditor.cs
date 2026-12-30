using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Vermines.CardSystem.Data {

    using Vermines.CardSystem.Enumerations;

    [CustomEditor(typeof(CardData))]
    public class CardDataEditor : UnityEditor.Editor {

        private bool _ShowProperties = true;
        private bool _ShowStats      = true;

        public override void OnInspectorGUI()
        {
            if (target == null || target is not CardData)
                return;
            CardData cardData = (CardData)target;

            // -- Title
            GUILayout.Label("Card Configuration", EditorStyles.boldLabel);
            GUILayout.Space(10);

            // -- [Header("Card Information")]
            GUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Card Information", EditorStyles.boldLabel);

            // [Tooltip("The name of the card.")]
            cardData.Name = EditorGUILayout.TextField(new GUIContent("Card Name", "The localization key of the name of the card."), cardData.Name);

            // [Tooltip("The description of every action that the card can perform.")]
            string description = string.Empty;

            if (cardData.Effects != null) {
                for (int i = 0; i < cardData.Effects.Count; i++) {
                    if (cardData.Effects[i] == null)
                        continue;
                    description += cardData.Effects[i].LocalizedDescription + (i + 1 == cardData.Effects.Count ? "" : "\n");
                }
            }

            GUILayout.Space(5);
            Vermines.Editor.Utils.DescriptionUtils.DrawDescriptionPreview(description);
            GUILayout.Space(5);

            if (cardData.Effects.Count > 0) {
                EditorGUILayout.LabelField("Effect Preview :", EditorStyles.boldLabel);

                Vermines.Editor.Gameplay.Cards.Effect.EffectGlyphPreview.Draw(cardData.GetGlyphs(), 130f);

                GUILayout.Space(5);
            }

            // [Tooltip("Number of exemplars of the card in shop.")]
            cardData.Exemplars = EditorGUILayout.IntField(new GUIContent("Exemplars", "Number of exemplars of the card in shop."), cardData.Exemplars);

            // [Tooltip("Is the card in the default deck of players?")]
            cardData.IsStartingCard = EditorGUILayout.Toggle(new GUIContent("Is Starting Card", "Is the card in the default deck of players?"), cardData.IsStartingCard);

            if (cardData.IsStartingCard) {
                // [Tooltip("Number of exemplars of the card in the starting deck of players.")]
                cardData.DeckExemplars = EditorGUILayout.IntField(new GUIContent("Deck Exemplars", "Number of exemplars of the card in the starting deck of players."), cardData.DeckExemplars);
            } else
                cardData.DeckExemplars = 0;

            GUILayout.EndVertical();
            GUILayout.Space(10);
            // -- EOF --

            // -- [Header("Card Properties")]
            _ShowProperties = EditorGUILayout.Foldout(_ShowProperties, "Card Properties", true);

            if (_ShowProperties) {
                GUILayout.BeginVertical(EditorStyles.helpBox);

                // [Tooltip("The type of the card.")]
                cardData.Type = (CardType)EditorGUILayout.EnumPopup(new GUIContent("Type", "The type of the card."), cardData.Type);

                if (cardData.Type == CardType.Partisan) {
                    // [Tooltip("Did the card belongs to a family of a player?")]
                    cardData.IsFamilyCard = EditorGUILayout.Toggle(new GUIContent("Is Family Card", "Did the card belongs to a family of a player?"), cardData.IsFamilyCard);
                } else {
                    cardData.IsFamilyCard = false;
                }

                if (cardData.Type == CardType.Partisan) {
                    if (cardData.IsFamilyCard == false) {
                        // [Tooltip("Family of the card.")]
                        cardData.Family = (CardFamily)EditorGUILayout.EnumPopup(new GUIContent("Family", "Family of the card."), cardData.Family);
                    } else {
                        cardData.Family = CardFamily.None;
                    }

                    // [Tooltip("Level of the card, only available for partisan cards.")]
                    // [Range(1, 2)]
                    cardData.Level = EditorGUILayout.IntSlider(new GUIContent("Level", "Level of the card, only available for partisan cards."), cardData.Level, 1, 2);
                } else {
                    cardData.Family = CardFamily.None;
                    cardData.Level  = 0;
                }

                GUILayout.EndVertical();
            }
            // -- EOF --

            // -- [Header("Card Effects")]
            GUILayout.Space(10);
            GUILayout.BeginVertical(EditorStyles.helpBox);

            // [Tooltip("The effects of the card.")]
            SerializedProperty effects = serializedObject.FindProperty("Effects");

            EditorGUILayout.PropertyField(effects, new GUIContent("Effects"), true);

            GUILayout.EndVertical();

            serializedObject.ApplyModifiedProperties();
            // -- EOF --

            // -- [Header("Card Stats")]
            _ShowStats = EditorGUILayout.Foldout(_ShowStats, "Card Stats", true);

            if (_ShowStats) {
                GUILayout.BeginVertical(EditorStyles.helpBox);

                // -- A card without exemplar in the shop (and not in the starting deck) can't be bought: it costs nothing.
                if (cardData.Exemplars > 0 || cardData.IsStartingCard)
                    cardData.Eloquence = EditorGUILayout.IntField(new GUIContent("Eloquence (cost)", "The cost of the card (with Eloquence as the currency)."), cardData.Eloquence);
                else
                    cardData.Eloquence = 0;

                if (cardData.Type == CardType.Partisan) {
                    // [Tooltip("The souls of the card (souls represent the points system of the game).")]
                    cardData.Souls = EditorGUILayout.IntField(new GUIContent("Souls", "The souls of the card (souls represent the points system of the game)."), cardData.Souls);
                } else
                    cardData.Souls = 0;

                if (cardData.Type == CardType.Tools && cardData.Exemplars > 0) {
                    // [Tooltip("The amount of eloquence gained when the card is recycled.")]
                    cardData.RecycleEloquence = EditorGUILayout.IntField(new GUIContent("Recycle Eloquence", "The amount of eloquence gained when the card is recycled."), cardData.RecycleEloquence);
                } else
                    cardData.RecycleEloquence = 0;
                GUILayout.EndVertical();
            }

            // -- EOF --

            // -- [Header("UI Elements")]
            GUILayout.Space(10);
            GUILayout.BeginVertical(EditorStyles.helpBox);

            if (cardData.IsFamilyCard == false) {
                DrawSpritePreview(cardData.Sprite, cardData.Type, cardData.Family);

                // [Tooltip("The visual representation of the card. (Character, object, etc.)")]
                cardData.Sprite     = (Sprite)EditorGUILayout.ObjectField(new GUIContent("Card Visual", "The visual representation of the card. (Character, object, etc.)"), cardData.Sprite, typeof(Sprite), false);
                cardData.SpriteName = string.Empty;
            } else {
                // [Tooltip("The sprite name of the visual, an item, or a character that represents the card.")]
                cardData.SpriteName = EditorGUILayout.TextField(new GUIContent("Sprite Name", "The sprite name of the visual, an item, or a character that represents the card."), cardData.SpriteName);
                cardData.Sprite     = null;

                DrawAllSpritePreview(cardData.SpriteName);
            }
            GUILayout.EndVertical();
            // -- EOF --

            // -- Refresh the UI, if it has changed
            if (GUI.changed)
                EditorUtility.SetDirty(cardData);
        }

        /// <summary>
        /// The card rendered with the Card prefab like in game (see EffectGlyphPreview.DrawCard), with <paramref name="sprite"/>
        /// as its visual and, for a family card, the background and icon of <paramref name="family"/>.
        /// </summary>
        private void DrawSpritePreview(Sprite sprite, CardType type, CardFamily family)
        {
            CardData cardData = (CardData)target;

            GUILayout.BeginVertical(EditorStyles.helpBox);
            GUILayout.Label("Card Visual Preview", EditorStyles.boldLabel);

            if (sprite == null)
                EditorGUILayout.HelpBox("No visual yet\nDrag and drop a sprite on the box below", MessageType.Info);
            Vermines.Editor.Gameplay.Cards.Effect.EffectGlyphPreview.DrawCard(cardData, sprite, cardData.IsFamilyCard ? family : null);

            GUILayout.EndVertical();
        }

        private void DrawAllSpritePreview(string spriteName)
        {
            if (spriteName.Equals(string.Empty)) {
                return;
            } else {
                GUILayout.BeginVertical(EditorStyles.helpBox);
                GUILayout.Label("Family Sprite Previews", EditorStyles.boldLabel);

                foreach (CardFamily family in System.Enum.GetValues(typeof(CardFamily))) {
                    if (family == CardFamily.None || family == CardFamily.Count)
                        continue;
                    string   folderPath  = $"Assets/Resources/Sprites/Card/{family}";
                    string[] spritePaths = Directory.GetFiles(folderPath, "*.png", SearchOption.AllDirectories);

                    foreach (string path in spritePaths) {
                        if (!path.Contains(spriteName))
                            continue;
                        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);

                        if (sprite != null) {
                            GUILayout.Space(10);
                            GUILayout.Label($"Family: {family}", EditorStyles.boldLabel);

                            DrawSpritePreview(sprite, CardType.Partisan, family);

                            break;
                        }
                    }
                }

                GUILayout.EndVertical();
            }
        }
    }
}
