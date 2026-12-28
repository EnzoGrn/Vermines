using System.Collections.Generic;

namespace Vermines.UI.Plugin {

    using Vermines.Gameplay.Cards.Effect;
    using Vermines.Player;
    using Vermines.UI.Shop;

    /// <summary>
    /// Entries of the GameplayUIPlaySacrificedEffect screen: the partisans of the local player's graveyard
    /// with an effect to play again (EffectCandidates.ForPlaySacrificed).
    /// </summary>
    public class PlaySacrificedEffectPlugin : RebornEffectPlugin {

        public override List<ShopCardEntry> GetEntries()
        {
            currentEntries.Clear();

            if (PlayerController.Local == null)
                return currentEntries;
            foreach (var card in EffectCandidates.ForPlaySacrificed(PlayerController.Local, activatedCard))
                currentEntries.Add(new ShopCardEntry(card));
            return currentEntries;
        }
    }
}
