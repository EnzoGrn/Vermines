using System.Collections.Generic;
using Vermines.CardSystem.Data.Effect;
using Vermines.CardSystem.Elements;
using Vermines.CardSystem.Enumerations;
using Vermines.Core.Scene;
using Vermines.Player;
using Vermines.ShopSystem.Data;
using Vermines.ShopSystem.Enumerations;

namespace Vermines.Gameplay.Cards.Effect
{

    /// <summary>
    /// Single source of truth for "which cards can this effect target?".
    /// Pure game logic, no UI dependency: effects use it to decide whether
    /// to open a choice at all (and notify the player when there is nothing
    /// to choose), and the choice UI uses it to know what to list.
    /// </summary>
    public static class EffectCandidates
    {

        /// <summary>
        /// Cards of the given type a "remove a card" effect can take from the
        /// player: hand, equipments, played cards, discard.
        /// </summary>
        public static List<ICard> ForRemove(PlayerController player, CardType type)
        {
            List<ICard> result = new();

            AddMatching(result, player.Hand, type);
            AddMatching(result, player.Equipments, type);
            AddMatching(result, player.PlayedCards, type);
            AddMatching(result, player.Discard, type);

            return result;
        }

        /// <summary>
        /// Cards of the given type in the player's graveyard.
        /// </summary>
        public static List<ICard> ForReborn(PlayerController player, CardType type)
        {
            List<ICard> result = new();

            AddMatching(result, player.Graveyard, type);

            return result;
        }

        /// <summary>
        /// Effect types a "play the effect of a sacrificed partisan" effect plays again: the partisan's own effect
        /// (start of turn, activated or passive), never a trigger (sacrifice, discard, recycle, another card...).
        /// </summary>
        public const EffectType ReplayableTypes = EffectType.Play | EffectType.Activate | EffectType.Passive;

        /// <summary>
        /// Partisans of the player's graveyard a "play the effect of a sacrificed partisan" effect can choose:
        /// the ones with at least one effect to play again, excluding the source card itself.
        /// </summary>
        public static List<ICard> ForPlaySacrificed(PlayerController player, ICard source)
        {
            List<ICard> result = new();

            foreach (ICard card in player.Graveyard) {
                if (card?.Data == null || card.Data.Type != CardType.Partisan)
                    continue;
                if (source != null && card.ID == source.ID)
                    continue;
                if (IsReplayable(card))
                    result.Add(card);
            }

            return result;
        }

        /// <summary>
        /// True when the card has at least one effect a "play the effect of a sacrificed partisan" effect can play.
        /// </summary>
        public static bool IsReplayable(ICard card)
        {
            return ReplayableEffects(card).Count > 0;
        }

        /// <summary>
        /// The effects of the card a "play the effect of a sacrificed partisan" effect plays, in the card's order.
        /// An effect that plays a sacrificed partisan itself is left out (no chain from one graveyard card to another).
        /// </summary>
        public static List<AEffect> ReplayableEffects(ICard card)
        {
            List<AEffect> result = new();

            if (card?.Data?.Effects == null)
                return result;
            foreach (AEffect effect in card.Data.Effects) {
                if (effect == null || (effect.Type & ReplayableTypes) == 0 || PlaysSacrificed(effect))
                    continue;
                result.Add(effect);
            }

            return result;
        }

        private static bool PlaysSacrificed(AEffect effect)
        {
            for (AEffect current = effect; current != null; current = current.SubEffect) {
                if (current is PlaySacrificedPartisanEffect)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Cards a "copy a partisan" effect can copy (Dracoleon): the visible cards of the courtyard only, the top card of each slot
        /// (the players' tables are no longer candidates), excluding the source card itself.
        /// </summary>
        public static List<ICard> ForCopyPartisan(SceneContext context, CardType type, ICard source)
        {
            List<ICard> result = new();

            CourtyardSection courtyard = (CourtyardSection)context.GameplayMode.Shop.Sections[ShopType.Courtyard];

            AddMatching(result, courtyard, type, source);

            return result;
        }

        /// <summary>
        /// Cards a "copy a tool" effect can copy: the market, excluding the
        /// source card itself.
        /// </summary>
        public static List<ICard> ForCopyTool(SceneContext context, CardType type, ICard source)
        {
            List<ICard> result = new();

            MarketSection market = (MarketSection)context.GameplayMode.Shop.Sections[ShopType.Market];

            AddMatching(result, market, type, source);

            return result;
        }

        private static void AddMatching(List<ICard> into, IEnumerable<ICard> cards, CardType type, ICard exclude = null)
        {
            foreach (ICard card in cards)
            {
                if (card?.Data == null || card.Data.Type != type)
                    continue;
                if (exclude != null && card.ID == exclude.ID)
                    continue;
                into.Add(card);
            }
        }
    }
}
