using System.Collections.Generic;
using System.Collections;
using System.Linq;
using Newtonsoft.Json;

namespace Vermines.ShopSystem.Data {

    using Vermines.CardSystem.Elements;
    using Vermines.CardSystem.Utilities;

    /// <summary>
    /// The courtyard (cour) of the partisans.
    /// Two face-down piles (level I and level II) and one row of revealed cards per pile.
    /// A row holds at most <see cref="MaxSlotsPerRow"/> slots: a card added to a full row covers one of its cards.
    /// Each slot is a stack: the last card is the visible one, the covered ones come back when it is bought.
    /// A slot emptied by a purchase stays in place (the other cards don't move): the next card added fills the first empty slot.
    /// The courtyard is never refilled automatically, only card effects add cards to it.
    /// </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public class CourtyardSection : ShopSectionBase, IEnumerable<ICard> {

        #region Constants

        /// <summary>
        /// The maximum number of slots of a row.
        /// </summary>
        public const int MaxSlotsPerRow = 4;

        /// <summary>
        /// Slot index meaning "no card to cover": the card goes in a new slot.
        /// </summary>
        public const int NoSlot = -1;

        /// <summary>
        /// The levels of the courtyard (pile I and pile II).
        /// </summary>
        public static readonly int[] Levels = { 1, 2 };

        #endregion

        #region Attributes

        /// <summary>
        /// Number of cards of pile I revealed at the start of the game.
        /// </summary>
        [JsonProperty]
        private readonly int _Level1Slots;

        /// <summary>
        /// Number of cards of pile II revealed at the start of the game.
        /// </summary>
        [JsonProperty]
        private readonly int _Level2Slots;

        /// <summary>
        /// The revealed row of pile I. Each slot is a stack, its last card is the visible one.
        /// </summary>
        [JsonProperty]
        public List<List<ICard>> Row1;

        /// <summary>
        /// The revealed row of pile II. Each slot is a stack, its last card is the visible one.
        /// </summary>
        [JsonProperty]
        public List<List<ICard>> Row2;

        /// <summary>
        /// The face-down pile I (level 1 partisans), its first card is the next one revealed.
        /// </summary>
        [JsonProperty]
        public List<ICard> Deck1;

        /// <summary>
        /// The face-down pile II (level 2 partisans), its first card is the next one revealed.
        /// </summary>
        [JsonProperty]
        public List<ICard> Deck2;

        /// <summary>
        /// The visible cards, keyed by <see cref="SlotKey"/>.
        /// Read only view: change the courtyard with <see cref="AddCard"/> and <see cref="BuyCard"/>.
        /// </summary>
        public Dictionary<int, ICard> AvailableCards
        {
            get
            {
                Dictionary<int, ICard> cards = new();

                foreach (int level in Levels) {
                    List<List<ICard>> row = GetRow(level);

                    for (int i = 0; i < row.Count; i++) {
                        ICard top = GetTop(row[i]);

                        if (top != null)
                            cards[SlotKey(level, i)] = top;
                    }
                }

                return cards;
            }
        }

        /// <summary>
        /// Number of cards of pile I revealed at the start of the game.
        /// </summary>
        public int Level1Slots => _Level1Slots;

        /// <summary>
        /// Number of cards of pile II revealed at the start of the game.
        /// </summary>
        public int Level2Slots => _Level2Slots;

        #endregion

        #region Constructor & Copy Constructor

        public CourtyardSection(int level1Slots = 3, int level2Slots = 2)
        {
            _Level1Slots = level1Slots;
            _Level2Slots = level2Slots;

            Row1  = new List<List<ICard>>();
            Row2  = new List<List<ICard>>();
            Deck1 = new List<ICard>();
            Deck2 = new List<ICard>();
        }

        public override ShopSectionBase DeepCopy()
        {
            CourtyardSection section = new(_Level1Slots, _Level2Slots) {
                Row1 = this.Row1.Select(stack => new List<ICard>(stack)).ToList(),
                Row2 = this.Row2.Select(stack => new List<ICard>(stack)).ToList(),

                Deck1 = new List<ICard>(this.Deck1),
                Deck2 = new List<ICard>(this.Deck2),
            };

            return section;
        }

        #endregion

        #region Keys

        /// <summary>
        /// The display key of a slot: slots of pile I are 0 to 3, slots of pile II are 4 to 7.
        /// </summary>
        public static int SlotKey(int level, int slot)
        {
            return (ClampLevel(level) - 1) * MaxSlotsPerRow + slot;
        }

        /// <summary>
        /// The level (1 or 2) of a display key.
        /// </summary>
        public static int LevelOfKey(int key)
        {
            return key / MaxSlotsPerRow + 1;
        }

        /// <summary>
        /// The slot index in its row of a display key.
        /// </summary>
        public static int SlotOfKey(int key)
        {
            return key % MaxSlotsPerRow;
        }

        private static int ClampLevel(int level)
        {
            return level == 2 ? 2 : 1;
        }

        #endregion

        #region Getters & Setters

        /// <summary>
        /// The revealed row of a level.
        /// </summary>
        public List<List<ICard>> GetRow(int level)
        {
            Row1 ??= new List<List<ICard>>();
            Row2 ??= new List<List<ICard>>();

            return ClampLevel(level) == 2 ? Row2 : Row1;
        }

        /// <summary>
        /// The face-down pile of a level.
        /// </summary>
        public List<ICard> GetDeck(int level)
        {
            Deck1 ??= new List<ICard>();
            Deck2 ??= new List<ICard>();

            return ClampLevel(level) == 2 ? Deck2 : Deck1;
        }

        /// <summary>
        /// The visible cards of a row, in slot order.
        /// </summary>
        public List<ICard> GetVisibleCards(int level)
        {
            return GetRow(level).Select(GetTop).Where(card => card != null).ToList();
        }

        /// <summary>
        /// The visible card of a slot, or null.
        /// </summary>
        public ICard GetTopCard(int level, int slot)
        {
            List<List<ICard>> row = GetRow(level);

            if (slot < 0 || slot >= row.Count)
                return null;
            return GetTop(row[slot]);
        }

        /// <summary>
        /// Number of cards covered by the visible card of a slot.
        /// </summary>
        public int GetCoveredCount(int level, int slot)
        {
            List<List<ICard>> row = GetRow(level);

            if (slot < 0 || slot >= row.Count || row[slot] == null)
                return 0;
            return System.Math.Max(0, row[slot].Count - 1);
        }

        /// <summary>
        /// Number of slots of a row that hold a card (an emptied slot doesn't count).
        /// </summary>
        public int GetSlotCount(int level)
        {
            return GetRow(level).Count(stack => stack != null && stack.Count > 0);
        }

        /// <summary>
        /// True when the row has no free slot: a new card must cover one of its cards.
        /// </summary>
        public bool IsRowFull(int level)
        {
            return GetSlotCount(level) >= MaxSlotsPerRow;
        }

        /// <summary>
        /// True when the pile of this level still has a card to reveal.
        /// </summary>
        public bool CanAddCard(int level)
        {
            return GetDeck(level).Count > 0;
        }

        /// <summary>
        /// True when at least one pile still has a card to reveal.
        /// </summary>
        public bool CanAddAnyCard()
        {
            return Levels.Any(CanAddCard);
        }

        /// <summary>
        /// True when a card of this pile can be added with this slot to cover (NoSlot when the row has room).
        /// </summary>
        public bool IsValidTarget(int level, int coverSlot)
        {
            if (level != 1 && level != 2)
                return false;
            if (!CanAddCard(level))
                return false;
            if (!IsRowFull(level))
                return true;
            List<List<ICard>> row = GetRow(level);

            return coverSlot >= 0 && coverSlot < row.Count && GetTop(row[coverSlot]) != null;
        }

        /// <summary>
        /// The level (1 or 2) of the row showing this card, 0 when the card is not visible.
        /// </summary>
        public int GetLevelOf(int cardId)
        {
            foreach (int level in Levels) {
                if (FindVisibleSlot(level, cardId) >= 0)
                    return level;
            }

            return 0;
        }

        /// <summary>
        /// Every card of the courtyard: rows (covered cards included) and piles.
        /// </summary>
        public IEnumerable<ICard> GetAllCards()
        {
            foreach (int level in Levels) {
                foreach (List<ICard> stack in GetRow(level)) {
                    foreach (ICard card in stack)
                        yield return card;
                }
                foreach (ICard card in GetDeck(level))
                    yield return card;
            }
        }

        public override bool HasCard(int cardId)
        {
            return GetLevelOf(cardId) != 0;
        }

        public override void SetFree(bool free)
        {
            foreach (ICard card in GetAllCards()) {
                if (card != null)
                    card.Data.IsFree = free;
            }
        }

        /// <summary>
        /// Returns the visible card of each slot, pile I first.
        /// </summary>
        public IEnumerator<ICard> GetEnumerator()
        {
            foreach (int level in Levels) {
                foreach (List<ICard> stack in GetRow(level)) {
                    ICard top = GetTop(stack);

                    if (top != null)
                        yield return top;
                }
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <summary>
        /// The layout shown by the shop: one entry per possible slot (2 x MaxSlotsPerRow), null when the slot doesn't exist.
        /// </summary>
        public Dictionary<int, ICard> GetDisplayLayout()
        {
            Dictionary<int, ICard> layout = new();

            foreach (int level in Levels) {
                for (int i = 0; i < MaxSlotsPerRow; i++)
                    layout[SlotKey(level, i)] = GetTopCard(level, i);
            }

            return layout;
        }

        #endregion

        #region Methods

        private static ICard GetTop(List<ICard> stack)
        {
            return stack != null && stack.Count > 0 ? stack[^1] : null;
        }

        private int FindVisibleSlot(int level, int cardId)
        {
            List<List<ICard>> row = GetRow(level);

            for (int i = 0; i < row.Count; i++) {
                if (GetTop(row[i])?.ID == cardId)
                    return i;
            }

            return NoSlot;
        }

        /// <summary>
        /// Reveals the next card of a pile.
        /// In a row with room, the card takes the first empty slot, or a new slot at the end (coverSlot is ignored).
        /// In a full row, it covers the card of coverSlot: nothing happens when coverSlot is not a slot of the row.
        /// </summary>
        /// <returns>The revealed card, or null when nothing was added.</returns>
        public ICard AddCard(int level, int coverSlot = NoSlot)
        {
            if (!IsValidTarget(level, coverSlot))
                return null;
            bool         full = IsRowFull(level);
            ICard        card = GetDeck(level).Draw();
            List<List<ICard>> row = GetRow(level);

            if (card == null)
                return null;
            if (full) {
                row[coverSlot].Add(card);

                return card;
            }
            int empty = row.FindIndex(stack => stack == null || stack.Count == 0);

            if (empty >= 0)
                row[empty] = new List<ICard> { card };
            else
                row.Add(new List<ICard> { card });
            return card;
        }

        /// <summary>
        /// The next card a pile will reveal, or null when it is empty.
        /// </summary>
        public ICard NextCard(int level)
        {
            List<ICard> deck = GetDeck(level);

            if (deck.Count == 0)
                return null;
            return deck[0];
        }

        /// <summary>
        /// Choice made for a player who can't choose (scripted tutorial opponent, AI):
        /// pile I if it still has cards, else pile II; in a full row, covers the card worth the fewest souls.
        /// </summary>
        /// <returns>False when both piles are empty.</returns>
        public bool TryChooseDefaultTarget(out int level, out int coverSlot)
        {
            level     = 0;
            coverSlot = NoSlot;

            foreach (int candidate in Levels) {
                if (!CanAddCard(candidate))
                    continue;
                level = candidate;

                if (IsRowFull(candidate)) {
                    List<List<ICard>> row = GetRow(candidate);
                    int lowestSouls = int.MaxValue;

                    for (int i = 0; i < row.Count; i++) {
                        int souls = GetTop(row[i])?.Data.CurrentSouls ?? 0;

                        if (souls < lowestSouls) {
                            lowestSouls = souls;
                            coverSlot   = i;
                        }
                    }
                }

                return true;
            }

            return false;
        }

        /// <summary>
        /// Takes a visible card: the card it covered becomes visible. An emptied slot stays in place, so the other cards don't move
        /// (empty slots at the end of the row are removed, they change nothing).
        /// </summary>
        public override ICard BuyCard(int cardId)
        {
            foreach (int level in Levels) {
                int slot = FindVisibleSlot(level, cardId);

                if (slot < 0)
                    continue;
                List<List<ICard>> row = GetRow(level);
                List<ICard> stack = row[slot];
                ICard card = stack[^1];

                stack.RemoveAt(stack.Count - 1);

                while (row.Count > 0 && (row[^1] == null || row[^1].Count == 0))
                    row.RemoveAt(row.Count - 1);
                return card;
            }

            return null;
        }

        public override void ApplyReduction(int amount)
        {
            foreach (ICard card in GetAllCards())
                card?.Data.EloquenceReduction(amount);
        }

        public override void RemoveReduction(int amount)
        {
            foreach (ICard card in GetAllCards())
                card?.Data.RemoveReduction(amount);
        }

        #endregion
    }
}
