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
    /// New effects of Cruce Signatus (activable: add a card to the courtyard then earn 1E and 1A per courtyard slot with a partisan),
    /// Dracoleon (copy a visible partisan of the courtyard) and Bellator (passive: each time you draw a card, earn 2A then 1E).
    /// Checks the effect chains of the real card set.
    /// </summary>
    public class TestReworkedCardEffects {

        #region Attributes

        /// <summary>
        /// Seed used to generate the families of the card set.
        /// </summary>
        private int Seed => 0x017;

        #endregion

        #region Setup

        [SetUp]
        public void Setup()
        {
            CardSetDatabase.Instance.Initialize(FamilyUtils.GenerateFamilies(Seed, 2), new SceneContext());
        }

        private static AEffect SingleEffect(string name)
        {
            List<ICard> cards = CardSetDatabase.Instance.GetEveryCardWith(card => card.Data.Name == name);

            Assert.IsNotEmpty(cards, $"{name} exists.");
            Assert.AreEqual(1, cards[0].Data.Effects.Count, $"{name} has one effect.");

            return cards[0].Data.Effects[0];
        }

        private static List<AEffect> Chain(AEffect effect)
        {
            List<AEffect> chain = new List<AEffect>();

            for (AEffect current = effect; current != null; current = current.SubEffect)
                chain.Add(current);
            return chain;
        }

        #endregion

        #region Cruce Signatus

        [Test]
        public void CruceSignatus_IsActivable()
        {
            Assert.AreEqual(EffectType.Activate, SingleEffect("Cruce Signatus").Type);
        }

        [Test]
        public void CruceSignatus_AddsACardThenEarnsPerCourtyardSlot()
        {
            List<AEffect> chain = Chain(SingleEffect("Cruce Signatus"));

            Assert.AreEqual(3, chain.Count);
            Assert.IsInstanceOf<AddCardInCourtyardEffect>(chain[1], "A card is added first.");

            EarnForEachEffect earn = chain[2] as EarnForEachEffect;

            Assert.IsNotNull(earn);
            Assert.AreEqual(EarnForEachEffect.ZoneType.Courtyard, earn.Area);
            Assert.AreEqual(CardType.Partisan, earn.CardType);
            Assert.AreEqual(1, earn.Amount);
            Assert.IsTrue(earn.EarnBoth, "One effect earns both eloquence and souls.");
        }

        #endregion

        #region Dracoleon

        [Test]
        public void Dracoleon_CopiesAPartisan()
        {
            AEffect effect = SingleEffect("Dracoleon");

            Assert.AreEqual(EffectType.Activate, effect.Type);
            Assert.IsTrue(Chain(effect).Any(e => e is CopyPartisanEffect));
        }

        #endregion

        #region Bellator

        [Test]
        public void Bellator_EarnsTwoSoulsThenOneEloquenceOnEachDraw()
        {
            AEffect effect = SingleEffect("Bellator");

            Assert.AreEqual(EffectType.Passive, effect.Type);

            List<AEffect> chain = Chain(effect);

            Assert.AreEqual(4, chain.Count);
            Assert.IsInstanceOf<OnCardDrawnEffect>(chain[1]);

            EarnEffect souls     = chain[2] as EarnEffect;
            EarnEffect eloquence = chain[3] as EarnEffect;

            Assert.IsNotNull(souls);
            Assert.IsNotNull(eloquence);
            Assert.AreEqual(2, souls.Amount);
            Assert.AreEqual(DataType.Soul, souls.DataToEarn);
            Assert.AreEqual(1, eloquence.Amount);
            Assert.AreEqual(DataType.Eloquence, eloquence.DataToEarn);
        }

        #endregion
    }
}
