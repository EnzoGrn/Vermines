using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

#region Vermines Namespaces

using Vermines.CardSystem.Enumerations;
using Vermines.CardSystem.Data.Effect;
using Vermines.Gameplay.Cards.Effect;
using Vermines.CardSystem.Utilities;
using Vermines.CardSystem.Elements;
using Vermines.CardSystem.Data;
using Vermines.Core.Scene;

#endregion

namespace Test.Vermines.CardSystem {

    /// <summary>
    /// Proles Caduca and its effect: play the effect of one of your sacrificed partisans.
    /// Checks the card's data and which effects of a sacrificed partisan can be played again (EffectCandidates).
    /// </summary>
    public class TestPlaySacrificedEffect {

        #region Attributes

        private int Seed => 0x015;

        private const string CardName = "Proles Caduca";

        #endregion

        #region Setup

        [SetUp]
        public void Setup()
        {
            CardSetDatabase.Instance.Initialize(FamilyUtils.GenerateFamilies(Seed, 2), new SceneContext());
        }

        private static List<ICard> Cards(string name)
        {
            return CardSetDatabase.Instance.GetEveryCardWith(card => card.Data.Name == name);
        }

        private static bool HasPlaySacrificedEffect(ICard card)
        {
            foreach (AEffect effect in card.Data.Effects) {
                for (AEffect current = effect; current != null; current = current.SubEffect) {
                    if (current is PlaySacrificedPartisanEffect)
                        return true;
                }
            }

            return false;
        }

        #endregion

        #region Card

        [Test]
        public void ProlesCaduca_HasTheRightData()
        {
            List<ICard> cards = Cards(CardName);

            Assert.AreEqual(1, cards.Count, "One exemplar.");

            CardData data = cards[0].Data;

            Assert.AreEqual(CardType.Partisan, data.Type);
            Assert.AreEqual(CardFamily.Bee, data.Family);
            Assert.AreEqual(10, data.Eloquence);
            Assert.AreEqual(13, data.Souls);
        }

        [Test]
        public void ProlesCaduca_EffectIsActivatedFromTheTable()
        {
            ICard card = Cards(CardName).Single();

            Assert.AreEqual(1, card.Data.Effects.Count);
            Assert.AreNotEqual(EffectType.None, card.Data.Effects[0].Type & EffectType.Activate, "Activable effect (click on the card during the gain phase).");
            Assert.IsTrue(HasPlaySacrificedEffect(card));
        }

        #endregion

        #region Candidates

        [Test]
        public void ProlesCaduca_IsNotReplayable()
        {
            // Its own effect is never played again from the graveyard: no chain from a sacrificed card to another.
            Assert.IsFalse(EffectCandidates.IsReplayable(Cards(CardName).Single()));
        }

        [Test]
        public void PartisanWithAStartOfTurnEffect_IsReplayable()
        {
            ICard card = Cards("Nuntius Regius").FirstOrDefault();

            Assume.That(card, Is.Not.Null, "Nuntius Regius not in the card set.");

            Assert.IsTrue(EffectCandidates.IsReplayable(card));
            Assert.AreEqual(card.Data.Effects.Count, EffectCandidates.ReplayableEffects(card).Count);
        }

        [Test]
        public void ReplayableEffects_AreNeverTriggers()
        {
            foreach (ICard card in CardSetDatabase.Instance.GetEveryCardWith(c => c.Data.Type == CardType.Partisan)) {
                foreach (AEffect effect in EffectCandidates.ReplayableEffects(card)) {
                    Assert.AreNotEqual(EffectType.None, effect.Type & EffectCandidates.ReplayableTypes, $"{card.Data.Name}: {effect.Type}");
                    Assert.IsFalse(effect is PlaySacrificedPartisanEffect, card.Data.Name);
                }
            }
        }

        [Test]
        public void PartisanWithOnlyTriggers_IsNotReplayable()
        {
            List<ICard> triggersOnly = CardSetDatabase.Instance.GetEveryCardWith(c => c.Data.Type == CardType.Partisan
                && c.Data.Effects.Count > 0
                && c.Data.Effects.All(e => e != null && (e.Type & EffectCandidates.ReplayableTypes) == 0));

            Assume.That(triggersOnly.Count, Is.GreaterThan(0), "No partisan with only trigger effects in the card set.");

            foreach (ICard card in triggersOnly)
                Assert.IsFalse(EffectCandidates.IsReplayable(card), card.Data.Name);
        }

        [Test]
        public void CardWithoutEffect_IsNotReplayable()
        {
            ICard card = CardSetDatabase.Instance.GetEveryCardWith(c => c.Data.Type == CardType.Partisan && c.Data.Effects.Count == 0).FirstOrDefault();

            Assume.That(card, Is.Not.Null, "Every partisan has an effect.");

            Assert.IsFalse(EffectCandidates.IsReplayable(card));
            Assert.IsFalse(EffectCandidates.IsReplayable(null));
        }

        #endregion
    }
}
