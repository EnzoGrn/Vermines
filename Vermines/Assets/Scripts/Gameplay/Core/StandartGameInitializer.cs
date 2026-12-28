using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Fusion;
using UnityEngine;

namespace Vermines.Gameplay {

    using Vermines.CardSystem.Data;
    using Vermines.CardSystem.Elements;
    using Vermines.CardSystem.Enumerations;
    using Vermines.CardSystem.Utilities;
    using Vermines.Characters;
    using Vermines.Core;
    using Vermines.Core.Player;
    using Vermines.Player;
    using Vermines.ShopSystem.Data;
    using Vermines.ShopSystem.Enumerations;

    public class StandartGameInitializer : GameModeInitializer {

        #region Constructor

        public StandartGameInitializer(GameplayMode mode) : base(mode) {}

        #endregion

        #region Methods

        private List<PlayerRef> InitializePlayerTurnOrder(List<PlayerRef> players)
        {
            NetworkGame.Random = new(NetworkGame.Seed);

            for (int i = players.Count - 1; i > 0; i--) {
                int k = NetworkGame.Random.Next(i + 1);

                (players[i], players[k]) = (players[k], players[i]);
            }

            Mode.SetPlayerTurnOrder(players);

            return players;
        }

        private void InitializePlayers(List<PlayerRef> players)
        {
            God[] gods = Global.Settings.Gods.GetAllGods();

            foreach (PlayerRef playerRef in players) {
                PlayerController player = NetworkGame.GetPlayer(playerRef);

                if (player) {
                    PlayerStatistics stats = player.Statistics;

                    stats.Eloquence           = 0;
                    stats.Souls               = 0;
                    stats.NumberOfSlotInTable = 3;

                    player.UpdateStatistics(stats);

                    int randomIndex = NetworkGame.Random.Next(0, gods.Length);
                    int randomGodID = gods[randomIndex].ID;

                    Debug.Log($"Player {playerRef} has the {gods[randomIndex].Name} divinity.");

                    Mode.RPC_InitializeGod(player.Object.InputAuthority.RawEncoded, randomGodID);
                }
            }
        }

        private void InitializeCards(List<CardFamily> families)
        {
            int[] familyIds = FamilyUtils.FamiliesListToIds(families);

            Mode.RPC_InitializeCards(familyIds);
        }

        private void InitializePlayerDecks(List<PlayerRef> players)
        {
            List<ICard> starterCards = CardSetDatabase.Instance.GetEveryCardWith(card => card.Data.IsStartingCard && !card.Data.IsReserveCard);
            Dictionary<PlayerRef, List<ICard>> decks = new();

            foreach (PlayerRef playerRef in players)
            {
                PlayerController player = NetworkGame.GetPlayer(playerRef);

                if (player)
                    decks[playerRef] = new List<ICard>();
            }

            foreach (ICard card in starterCards.ToList())
            {
                if (card.Data.IsFamilyCard)
                {
                    foreach (PlayerRef playerRef in players)
                    {
                        PlayerController player = NetworkGame.GetPlayer(playerRef);

                        if (player && player.Statistics.Family == card.Data.Family)
                        {
                            decks[playerRef].Add(card);
                            starterCards.Remove(card);

                            break;
                        }
                    }
                }
            }

            int starterDeckLength = starterCards.Count / players.Count;

            foreach (PlayerRef playerRef in players)
            {
                PlayerController player = NetworkGame.GetPlayer(playerRef);

                if (player)
                {
                    List<ICard> deck = decks[playerRef];

                    for (int i = 0; i < starterDeckLength; i++)
                    {
                        ICard card = starterCards[NetworkGame.Random.Next(starterDeckLength - deck.Count)];

                        deck.Add(card);
                        starterCards.Remove(card);
                    }

                    deck.Shuffle(NetworkGame.Seed);

                    player.InitializeDeck(NetworkGame.Seed, deck);
                }
            }
        }

        private void InitializeShop()
        {
            List<ICard> everyBuyableCard = CardSetDatabase.Instance.GetEveryCardWith(card => !card.Data.IsStartingCard && !card.Data.IsReserveCard);

            InitializeCourtyard(everyBuyableCard.Where(card => card.Data.Type == CardType.Partisan).ToList());
            InitializeMarket(everyBuyableCard.Where(card => card.Data.Type == CardType.Tools).ToList());
        }

        private void InitializeCourtyard(List<ICard> cards)
        {
            int level1Slot = 3;
            int level2Slot = 2;

            CourtyardSection section = new(level1Slot, level2Slot);

            List<ICard> partisan1Cards = cards.Where(card => card.Data.Level == 1).ToList();
            List<ICard> partisan2Cards = cards.Where(card => card.Data.Level == 2).ToList();

            partisan1Cards.Shuffle(NetworkGame.Seed);
            partisan2Cards.Shuffle(NetworkGame.Seed);

            section.Deck1 = partisan1Cards;
            section.Deck2 = partisan2Cards;

            for (int i = 0; i < level1Slot; i++)
                section.AddCard(1);
            for (int i = 0; i < level2Slot; i++)
                section.AddCard(2);

            Mode.Shop.AddSection(ShopType.Courtyard, section);
            Mode.RPC_InitializeShop(ShopType.Courtyard, Mode.Shop.SerializeSection(ShopType.Courtyard));
        }

        private void InitializeMarket(List<ICard> cards)
        {
            var groupedByName = cards.GroupBy(c => c.Data.Name).ToDictionary(g => g.Key, g => g.ToList());
            int index = 0;

            MarketSection section = new(groupedByName.Count);

            cards.Shuffle(NetworkGame.Seed);

            foreach (var kvp in groupedByName) {
                foreach (ICard card in kvp.Value)
                    section.CardPiles[index].Add(card);
                index++;
            }

            Mode.Shop.AddSection(ShopType.Market, section);
            Mode.RPC_InitializeShop(ShopType.Market, Mode.Shop.SerializeSection(ShopType.Market));
            Debug.Log($"It's how the market has been initialized : {Mode.Shop.SerializeSection(ShopType.Market)}");
        }

        private void InitializeDeck(List<PlayerRef> playerRefs)
        {
            int baseCardsToDraw = 3;
            bool isFirst = true;

            foreach (PlayerRef playerRef in playerRefs) {
                PlayerController player = NetworkGame.GetPlayer(playerRef);

                if (player) {
                    int cardsToDraw = isFirst ? baseCardsToDraw - 1 : baseCardsToDraw;

                    player.DrawAuthoritative(cardsToDraw);
                }

                isFirst = false;
            }
        }

        #endregion

        #region Events

        protected override void OnInitialize(string data)
        {
            Dictionary<int, CardFamily> json = JsonConvert.DeserializeObject<Dictionary<int, CardFamily>>(data);
            Dictionary<PlayerRef, CardFamily> playerFamilies = new();

            foreach (var kvp in json)
                playerFamilies[PlayerRef.FromEncoded(kvp.Key)] = kvp.Value;
            List<PlayerRef> players = InitializePlayerTurnOrder(playerFamilies.Select(kvp => kvp.Key).ToList());

            InitializePlayers(players);
            InitializeCards(playerFamilies.Select(kvp => kvp.Value).ToList());
            InitializePlayerDecks(players);
            InitializeShop();
            InitializeDeck(players);

            Mode.RPC_Initialized();
        }

        protected override void OnActivate() {}

        #endregion
    }
}
