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
    /// Lux Dux (earn 5A each time a card is added to the courtyard) and Mortiferum Umbra (play: sacrifice a partisan then earn 5A).
    /// Checks the cards' data and the shape of their effect chains on the real card set.
    /// </summary>
    public class TestLuxDuxMortiferumUmbra {

        #region Attributes

        /// <summary>
        /// Seed used to generate the families of the card set.
        /// </summary>
        private int Seed => 0x016;

        #endregion

        #region Setup

        [SetUp]
        public void Setup()
        {
            CardSetDatabase.Instance.Initialize(FamilyUtils.GenerateFamilies(Seed, 2), new SceneContext());
        }

        private static ICard SingleCard(string name)
        {
            List<ICard> cards = CardSetDatabase.Instance.GetEveryCardWith(card => card.Data.Name == name);

            Assert.AreEqual(1, cards.Count, $"{name} has one exemplar.");

            return cards[0];
        }

        private static void AssertPartisan(CardData data, CardFamily family)
        {
            Assert.AreEqual(CardType.Partisan, data.Type);
            Assert.AreEqual(family, data.Family);
            Assert.AreEqual(2, data.Level);
            Assert.AreEqual(14, data.Eloquence);
            Assert.AreEqual(21, data.Souls);
        }

        private static List<AEffect> Chain(AEffect effect)
        {
            List<AEffect> chain = new List<AEffect>();

            for (AEffect current = effect; current != null; current = current.SubEffect)
                chain.Add(current);
            return chain;
        }

        #endregion

        #region Lux Dux

        [Test]
        public void LuxDux_HasTheRightData()
        {
            AssertPartisan(SingleCard("Lux Dux").Data, CardFamily.Firefly);
        }

        [Test]
        public void LuxDux_EarnsFiveSoulsWhenACardIsAddedToTheCourtyard()
        {
            ICard card = SingleCard("Lux Dux");

            Assert.AreEqual(1, card.Data.Effects.Count);

            AEffect effect = card.Data.Effects[0];

            Assert.AreEqual(EffectType.OnCardAddedToCourtyard, effect.Type);

            List<AEffect> chain = Chain(effect);

            Assert.IsInstanceOf<EarnEffect>(chain.Last());
            Assert.AreEqual(5, ((EarnEffect)chain.Last()).Amount);
            Assert.AreEqual(DataType.Soul, ((EarnEffect)chain.Last()).DataToEarn);
        }

        #endregion

        #region Mortiferum Umbra

        [Test]
        public void MortiferumUmbra_HasTheRightData()
        {
            AssertPartisan(SingleCard("Mortiferum Umbra").Data, CardFamily.Mosquito);
        }

        [Test]
        public void MortiferumUmbra_SacrificesAPartisanThenEarnsFiveSouls()
        {
            ICard card = SingleCard("Mortiferum Umbra");

            Assert.AreEqual(1, card.Data.Effects.Count);

            AEffect effect = card.Data.Effects[0];

            Assert.AreEqual(EffectType.Activate, effect.Type, "Activated from the table during the gain phase.");

            List<AEffect> chain = Chain(effect);

            Assert.AreEqual(1, chain.Count(e => e is SacrificeACard), "One sacrifice.");
            Assert.Less(chain.FindIndex(e => e is SacrificeACard), chain.FindIndex(e => e is EarnEffect), "Sacrifice first, then earn.");
            Assert.AreEqual(5, ((EarnEffect)chain.Last()).Amount);
            Assert.AreEqual(DataType.Soul, ((EarnEffect)chain.Last()).DataToEarn);
        }

        #endregion
    }
}
