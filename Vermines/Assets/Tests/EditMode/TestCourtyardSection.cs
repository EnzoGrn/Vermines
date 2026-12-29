using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

#region Vermines namespaces

using Vermines.CardSystem.Enumerations;
using Vermines.CardSystem.Utilities;
using Vermines.CardSystem.Elements;
using Vermines.CardSystem.Data;
using Vermines.ShopSystem.Enumerations;
using Vermines.ShopSystem.Data;
using Vermines.Core.Scene;

#endregion

namespace Test.Vermines.ShopSystem {

    /// <summary>
    /// Rules of the courtyard (cour): two piles (I and II), 3 + 2 cards revealed at the start,
    /// 4 slots max per row, a card added to a full row covers a card chosen by the player,
    /// the covered card comes back when the card on top is bought, an empty pile can't give a card.
    /// </summary>
    public class TestCourtyardSection {

        #region Attributes

        private int Seed => 0x015;

        private List<ICard> _Level1;
        private List<ICard> _Level2;

        #endregion

        #region Setup

        [SetUp]
        public void Setup()
        {
            CardSetDatabase.Instance.Initialize(FamilyUtils.GenerateFamilies(Seed, 2), new SceneContext());

            List<ICard> partisans = CardSetDatabase.Instance.GetEveryCardWith(card => !card.Data.IsStartingCard && card.Data.Type == CardType.Partisan);

            _Level1 = partisans.Where(card => card.Data.Level == 1).ToList();
            _Level2 = partisans.Where(card => card.Data.Level == 2).ToList();

            Assume.That(_Level1.Count, Is.GreaterThanOrEqualTo(8), "Not enough level 1 partisans in the card set.");
            Assume.That(_Level2.Count, Is.GreaterThanOrEqualTo(6), "Not enough level 2 partisans in the card set.");
        }

        /// <summary>
        /// A courtyard set up like StandartGameInitializer: 3 cards of pile I and 2 cards of pile II revealed.
        /// </summary>
        private CourtyardSection CreateCourtyard(int level1Cards = -1, int level2Cards = -1)
        {
            CourtyardSection courtyard = new(3, 2) {
                Deck1 = level1Cards < 0 ? new List<ICard>(_Level1) : _Level1.Take(level1Cards).ToList(),
                Deck2 = level2Cards < 0 ? new List<ICard>(_Level2) : _Level2.Take(level2Cards).ToList()
            };

            for (int i = 0; i < courtyard.Level1Slots; i++)
                courtyard.AddCard(1);
            for (int i = 0; i < courtyard.Level2Slots; i++)
                courtyard.AddCard(2);
            return courtyard;
        }

        /// <summary>
        /// Fills the row of a level up to CourtyardSection.MaxSlotsPerRow.
        /// </summary>
        private static void FillRow(CourtyardSection courtyard, int level)
        {
            while (!courtyard.IsRowFull(level))
                Assert.IsNotNull(courtyard.AddCard(level));
        }

        #endregion

        #region Setup of the game

        [Test]
        public void StartRevealsThreeCardsOfPileIAndTwoOfPileII()
        {
            CourtyardSection courtyard = CreateCourtyard();

            Assert.AreEqual(3, courtyard.GetSlotCount(1));
            Assert.AreEqual(2, courtyard.GetSlotCount(2));
            Assert.AreEqual(_Level1.Count - 3, courtyard.Deck1.Count);
            Assert.AreEqual(_Level2.Count - 2, courtyard.Deck2.Count);
            Assert.IsTrue(courtyard.GetVisibleCards(1).All(card => card.Data.Level == 1));
            Assert.IsTrue(courtyard.GetVisibleCards(2).All(card => card.Data.Level == 2));
        }

        [Test]
        public void DisplayLayoutHasOneEntryPerPossibleSlot()
        {
            CourtyardSection courtyard = CreateCourtyard();
            Dictionary<int, ICard> layout = courtyard.GetDisplayLayout();

            Assert.AreEqual(2 * CourtyardSection.MaxSlotsPerRow, layout.Count);

            for (int i = 0; i < 3; i++)
                Assert.AreEqual(courtyard.GetTopCard(1, i), layout[CourtyardSection.SlotKey(1, i)]);
            Assert.IsNull(layout[CourtyardSection.SlotKey(1, 3)]);
            Assert.AreEqual(courtyard.GetTopCard(2, 1), layout[CourtyardSection.SlotKey(2, 1)]);
            Assert.IsNull(layout[CourtyardSection.SlotKey(2, 2)]);
            Assert.AreEqual(2, CourtyardSection.LevelOfKey(CourtyardSection.SlotKey(2, 3)));
            Assert.AreEqual(3, CourtyardSection.SlotOfKey(CourtyardSection.SlotKey(2, 3)));
        }

        #endregion

        #region Add a card

        [Test]
        public void AddCardInRowWithRoomTakesANewSlot()
        {
            CourtyardSection courtyard = CreateCourtyard();
            ICard next = courtyard.NextCard(1);

            ICard added = courtyard.AddCard(1);

            Assert.AreEqual(next, added);
            Assert.AreEqual(4, courtyard.GetSlotCount(1));
            Assert.AreEqual(added, courtyard.GetTopCard(1, 3));
            Assert.AreEqual(2, courtyard.GetSlotCount(2), "Pile II must not change.");
        }

        [Test]
        public void AddCardInFullRowWithoutCardToCoverDoesNothing()
        {
            CourtyardSection courtyard = CreateCourtyard();

            FillRow(courtyard, 1);

            int deckCount = courtyard.Deck1.Count;

            Assert.IsFalse(courtyard.IsValidTarget(1, CourtyardSection.NoSlot));
            Assert.IsNull(courtyard.AddCard(1));
            Assert.IsNull(courtyard.AddCard(1, CourtyardSection.MaxSlotsPerRow));
            Assert.AreEqual(deckCount, courtyard.Deck1.Count);
            Assert.AreEqual(CourtyardSection.MaxSlotsPerRow, courtyard.GetSlotCount(1));
        }

        [Test]
        public void AddCardInFullRowCoversTheChosenCard()
        {
            CourtyardSection courtyard = CreateCourtyard();

            FillRow(courtyard, 1);

            ICard covered = courtyard.GetTopCard(1, 2);
            ICard   added = courtyard.AddCard(1, 2);

            Assert.IsNotNull(added);
            Assert.AreEqual(CourtyardSection.MaxSlotsPerRow, courtyard.GetSlotCount(1), "A 5th card never makes a 5th slot.");
            Assert.AreEqual(added, courtyard.GetTopCard(1, 2));
            Assert.AreEqual(1, courtyard.GetCoveredCount(1, 2));
            Assert.IsFalse(courtyard.HasCard(covered.ID), "A covered card can't be bought.");
            Assert.IsTrue(courtyard.HasCard(added.ID));
        }

        [Test]
        public void EmptyPileCantGiveACard()
        {
            CourtyardSection courtyard = CreateCourtyard(3, 2);

            Assert.IsFalse(courtyard.CanAddCard(1));
            Assert.IsFalse(courtyard.CanAddCard(2));
            Assert.IsFalse(courtyard.CanAddAnyCard());
            Assert.IsNull(courtyard.AddCard(1));
            Assert.IsNull(courtyard.AddCard(2));
            Assert.AreEqual(3, courtyard.GetSlotCount(1));
            Assert.AreEqual(2, courtyard.GetSlotCount(2));
        }

        [Test]
        public void InvalidLevelIsRefused()
        {
            CourtyardSection courtyard = CreateCourtyard();

            Assert.IsFalse(courtyard.IsValidTarget(0, CourtyardSection.NoSlot));
            Assert.IsFalse(courtyard.IsValidTarget(3, CourtyardSection.NoSlot));
            Assert.IsNull(courtyard.AddCard(3));
        }

        #endregion

        #region Buy a card

        [Test]
        public void BuyingACoveringCardRevealsTheCardBelow()
        {
            CourtyardSection courtyard = CreateCourtyard();

            FillRow(courtyard, 1);

            ICard covered = courtyard.GetTopCard(1, 0);
            ICard   added = courtyard.AddCard(1, 0);

            Assert.AreEqual(added, courtyard.BuyCard(added.ID));
            Assert.AreEqual(covered, courtyard.GetTopCard(1, 0));
            Assert.AreEqual(0, courtyard.GetCoveredCount(1, 0));
            Assert.AreEqual(CourtyardSection.MaxSlotsPerRow, courtyard.GetSlotCount(1));
            Assert.IsTrue(courtyard.HasCard(covered.ID));
        }

        [Test]
        public void BuyingALonelyCardFreesItsSlot()
        {
            CourtyardSection courtyard = CreateCourtyard();
            ICard first  = courtyard.GetTopCard(1, 0);
            ICard second = courtyard.GetTopCard(1, 1);

            Assert.AreEqual(first, courtyard.BuyCard(first.ID));
            Assert.AreEqual(2, courtyard.GetSlotCount(1));
            Assert.IsNull(courtyard.GetTopCard(1, 0), "The emptied slot stays in place.");
            Assert.AreEqual(second, courtyard.GetTopCard(1, 1), "The other cards don't move.");
            Assert.IsFalse(courtyard.HasCard(first.ID));
            Assert.IsNull(courtyard.BuyCard(first.ID));
        }

        [Test]
        public void ANewCardFillsTheFirstEmptySlot()
        {
            CourtyardSection courtyard = CreateCourtyard();
            ICard first = courtyard.GetTopCard(1, 0);
            ICard third = courtyard.GetTopCard(1, 2);

            courtyard.BuyCard(first.ID);

            ICard added = courtyard.AddCard(1);

            Assert.AreEqual(added, courtyard.GetTopCard(1, 0));
            Assert.AreEqual(third, courtyard.GetTopCard(1, 2));
            Assert.AreEqual(3, courtyard.GetSlotCount(1));
        }

        [Test]
        public void AnEmptySlotKeepsTheRowOpen()
        {
            CourtyardSection courtyard = CreateCourtyard();

            FillRow(courtyard, 1);
            courtyard.BuyCard(courtyard.GetTopCard(1, 1).ID);

            Assert.IsFalse(courtyard.IsRowFull(1));
            Assert.IsFalse(courtyard.AvailableCards.ContainsKey(CourtyardSection.SlotKey(1, 1)));

            ICard added = courtyard.AddCard(1);

            Assert.AreEqual(added, courtyard.GetTopCard(1, 1));
            Assert.IsTrue(courtyard.IsRowFull(1));
        }

        [Test]
        public void BuyingTheLastCardRemovesTheEmptySlotsAtTheEnd()
        {
            CourtyardSection courtyard = CreateCourtyard();
            ICard last = courtyard.GetTopCard(1, 2);

            courtyard.BuyCard(last.ID);

            Assert.AreEqual(2, courtyard.Row1.Count);
            Assert.AreEqual(2, courtyard.GetSlotCount(1));
        }

        [Test]
        public void TheCourtyardIsNotRefilledAfterABuy()
        {
            CourtyardSection courtyard = CreateCourtyard();
            int deckCount = courtyard.Deck2.Count;

            courtyard.BuyCard(courtyard.GetTopCard(2, 0).ID);

            Assert.AreEqual(1, courtyard.GetSlotCount(2));
            Assert.AreEqual(deckCount, courtyard.Deck2.Count);
        }

        #endregion

        #region Default choice (scripted opponent)

        [Test]
        public void DefaultChoicePrefersPileI()
        {
            CourtyardSection courtyard = CreateCourtyard();

            Assert.IsTrue(courtyard.TryChooseDefaultTarget(out int level, out int coverSlot));
            Assert.AreEqual(1, level);
            Assert.AreEqual(CourtyardSection.NoSlot, coverSlot);
        }

        [Test]
        public void DefaultChoiceUsesPileIIWhenPileIIsEmpty()
        {
            CourtyardSection courtyard = CreateCourtyard(3, -1);

            Assert.IsTrue(courtyard.TryChooseDefaultTarget(out int level, out _));
            Assert.AreEqual(2, level);
        }

        [Test]
        public void DefaultChoiceCoversTheCardWorthTheFewestSouls()
        {
            CourtyardSection courtyard = CreateCourtyard();

            FillRow(courtyard, 1);

            int expected = Enumerable.Range(0, courtyard.GetSlotCount(1))
                .OrderBy(slot => courtyard.GetTopCard(1, slot).Data.CurrentSouls)
                .First();

            Assert.IsTrue(courtyard.TryChooseDefaultTarget(out int level, out int coverSlot));
            Assert.AreEqual(1, level);
            Assert.AreEqual(expected, coverSlot);
            Assert.IsTrue(courtyard.IsValidTarget(level, coverSlot));
        }

        [Test]
        public void NoDefaultChoiceWhenBothPilesAreEmpty()
        {
            CourtyardSection courtyard = CreateCourtyard(3, 2);

            Assert.IsFalse(courtyard.TryChooseDefaultTarget(out _, out _));
        }

        #endregion

        #region Network copy

        [Test]
        public void SerializationKeepsRowsCoveredCardsAndPiles()
        {
            CourtyardSection courtyard = CreateCourtyard();

            FillRow(courtyard, 1);
            courtyard.AddCard(1, 1);

            ShopData shop = ScriptableObject.CreateInstance<ShopData>();

            shop.AddSection(ShopType.Courtyard, courtyard);

            string json = shop.SerializeSection(ShopType.Courtyard);

            ShopData copy = ScriptableObject.CreateInstance<ShopData>();

            copy.DeserializeSection(ShopType.Courtyard, json);

            CourtyardSection result = copy.Sections[ShopType.Courtyard] as CourtyardSection;

            Assert.IsNotNull(result);

            foreach (int level in CourtyardSection.Levels) {
                Assert.AreEqual(courtyard.GetSlotCount(level), result.GetSlotCount(level));

                for (int slot = 0; slot < courtyard.GetSlotCount(level); slot++) {
                    Assert.AreEqual(courtyard.GetTopCard(level, slot)?.ID, result.GetTopCard(level, slot)?.ID);
                    Assert.AreEqual(courtyard.GetCoveredCount(level, slot), result.GetCoveredCount(level, slot));
                }
                CollectionAssert.AreEqual(courtyard.GetDeck(level).Select(card => card.ID), result.GetDeck(level).Select(card => card.ID));
            }

            Object.DestroyImmediate(shop);
            Object.DestroyImmediate(copy);
        }

        [Test]
        public void DeepCopyDoesNotShareStacks()
        {
            CourtyardSection courtyard = CreateCourtyard();
            CourtyardSection copy = courtyard.DeepCopy() as CourtyardSection;

            copy.AddCard(1);
            copy.BuyCard(copy.GetTopCard(2, 0).ID);

            Assert.AreEqual(3, courtyard.GetSlotCount(1));
            Assert.AreEqual(2, courtyard.GetSlotCount(2));
        }

        #endregion
    }
}
