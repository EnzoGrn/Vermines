using System.Collections.Generic;
using UnityEngine;

namespace Vermines.CardSystem.Utilities {

    using Vermines.CardSystem.Enumerations;
    using Vermines.CardSystem.Elements;
    using Vermines.CardSystem.Data;
    using Vermines.CardSystem.Data.Effect;
    using Vermines.Core.Scene;

    public class CardLoader {

        private int _NumberOfPlayerToLoad;

        private SceneContext Context;

        private List<CardFamily> _FamiliesToLoad;

        /// <summary>
        /// Reserve cards found while loading (CardData.IsReserveCard): created after every other card,
        /// so the ids of the shop and deck cards don't change.
        /// </summary>
        private readonly List<CardData> _ReserveCards = new();

        /// <summary>
        /// Function to initialize the card loader.
        /// For that we need every family that will be used in the game.
        /// </summary>
        /// <param name="families">Families used in the current game</param>
        public void Initialize(List<CardFamily> families, SceneContext context)
        {
            Context = context;

            _NumberOfPlayerToLoad = families.Count;
            _FamiliesToLoad       = families;
        }

        /// <summary>
        /// Load the card for the current game.
        /// Don't forget to call 'Initialize' before.
        /// </summary>
        public List<ICard> Load()
        {
            if (_FamiliesToLoad == null || _NumberOfPlayerToLoad == 0)
                return null;
            List<ICard>       cards       = new();
            List<List<ICard>> playerDecks = new();

            for (int p = 0; p < _NumberOfPlayerToLoad; p++)
                playerDecks.Add(new List<ICard>());
            _ReserveCards.Clear();

            cards = Merge(cards, LoadFromPath("ScriptableObject/Cards/Partisans/Bee"     , playerDecks));
            cards = Merge(cards, LoadFromPath("ScriptableObject/Cards/Partisans/Firefly" , playerDecks));
            cards = Merge(cards, LoadFromPath("ScriptableObject/Cards/Partisans/Mosquito", playerDecks));

            foreach (CardFamily family in _FamiliesToLoad)
                cards = Merge(cards, LoadFamilyFromPath("ScriptableObject/Cards/Partisans/Family", family, playerDecks));
            cards = Merge(cards, LoadFromPath("ScriptableObject/Cards/Items/Tools"    , playerDecks));
            cards = Merge(cards, LoadFromPath("ScriptableObject/Cards/Items/Equipment", playerDecks));

            foreach (List<ICard> deck in playerDecks)
                cards.AddRange(deck);
            cards.AddRange(CreateReserveCards());

            return cards;
        }

        #region Loading Functions

        private List<ICard> LoadFromPath(string path, List<List<ICard>> playerDecks)
        {
            List<ICard> cards = new();

            CardData[] cardDataArray = Resources.LoadAll<CardData>(path);

            if (cardDataArray == null || cardDataArray.Length == 0)
                return null;
            foreach (CardData data in cardDataArray)
                HandleCardData(data, CardFamily.None, null, cards, playerDecks);
            return cards;
        }

        private List<ICard> LoadFamilyFromPath(string path, CardFamily family, List<List<ICard>> playerDecks)
        {
            List<ICard> cards = new();

            CardData[] cardDataArray = Resources.LoadAll<CardData>(path);

            if (cardDataArray == null || cardDataArray.Length == 0)
                return null;
            foreach (CardData data in cardDataArray) {
                Sprite sprite = Resources.Load<Sprite>($"Sprites/Card/{family.ToString()}/{data.SpriteName}.png");

                HandleCardData(data, family, sprite, cards, playerDecks, true);
            }

            return cards;
        }

        #endregion

        #region Helpers

        private void HandleCardData(CardData data, CardFamily family, Sprite sprite, List<ICard> shopCards, List<List<ICard>> playerDecks, bool isFamilyCard = false)
        {
            // -- Reserve cards: neither in the shop nor in a deck, created at the end of the loading.
            if (data.IsReserveCard) {
                if (!_ReserveCards.Contains(data))
                    _ReserveCards.Add(data);
                return;
            }

            // -- Exemplars
            for (int i = 0; i < data.Exemplars; i++) {
                CardData copy = CreateCopy(data, family, sprite);

                copy.IsStartingCard = false;

                ICard card = SetIdentity(CardFactory.CreateCard(copy));

                shopCards.Add(card);
            }

            // -- Starting Cards
            if (data.IsStartingCard && data.DeckExemplars > 0) {
                if (!isFamilyCard) {
                    for (int p = 0; p < _NumberOfPlayerToLoad; p++) {
                        for (int i = 0; i < data.DeckExemplars; i++) {
                            CardData copy = CreateCopy(data, family, sprite);

                            ICard card = SetIdentity(CardFactory.CreateCard(copy));

                            playerDecks[p].Add(card);
                        }
                    }
                } else {
                    for (int i = 0; i < data.DeckExemplars; i++) {
                        CardData copy = CreateCopy(data, family, sprite);

                        ICard card = SetIdentity(CardFactory.CreateCard(copy));

                        playerDecks[0].Add(card);
                    }
                }
            }
        }

        /// <summary>
        /// Creates ReserveExemplarsPerPlayer copies of every reserve card for each player.
        /// Same order on every peer (Resources.LoadAll order), so the ids are the same everywhere.
        /// </summary>
        private List<ICard> CreateReserveCards()
        {
            List<ICard> cards = new();

            foreach (CardData data in _ReserveCards) {
                int count = data.ReserveExemplarsPerPlayer * _NumberOfPlayerToLoad;

                for (int i = 0; i < count; i++) {
                    CardData copy = CreateCopy(data);

                    copy.IsStartingCard = false;

                    ICard card = SetIdentity(CardFactory.CreateCard(copy));

                    if (card != null)
                        cards.Add(card);
                }
            }

            return cards;
        }

        private CardData CreateCopy(CardData data, CardFamily family = CardFamily.None, Sprite sprite = null)
        {
            CardData copy = Object.Instantiate(data);

            if (family != CardFamily.None)
                copy.Family = family;
            if (sprite != null)
                copy.Sprite = sprite;
            for (int i = 0; i < copy.Effects.Count; i++) {
                AEffect effect = CloneEffect(copy.Effects[i]);

                effect.Initialize(Context, null);

                copy.Effects[i] = effect;
            }

            return copy;
        }

        /// <summary>
        /// Copies an effect and its whole chain of sub effects. Object.Instantiate only copies the first level:
        /// the sub effect asset was shared by every copy of the card, so its Card was the last copy initialized
        /// (e.g. the Royal Missive asked the server to run the effect of another player's missive: "CardWrongOwner").
        /// </summary>
        private static AEffect CloneEffect(AEffect source)
        {
            if (source == null)
                return null;
            AEffect clone = Object.Instantiate(source);

            if (clone.SubEffect != null)
                clone.SubEffect = CloneEffect(clone.SubEffect);
            return clone;
        }

        private ICard SetIdentity(ICard card)
        {
            if (card == null)
                return null;
            card.ID        = CardFactory.CardCount;
            card.IsAnonyme = false;

            foreach (AEffect effect in card.Data.Effects)
                effect.Initialize(Context, card);
            return card;
        }

        private List<ICard> Merge(List<ICard> cards, List<ICard> newCards)
        {
            cards ??= new List<ICard>();

            if (newCards == null)
                return cards;
            cards.AddRange(newCards);

            return cards;
        }

        #endregion
    }
}
