using System.Collections.Generic;
using System;
using Fusion;

namespace Vermines.Gameplay.Cards.Effect {

    using Vermines.CardSystem.Data.Effect;
    using Vermines.CardSystem.Elements;

    /// <summary>
    /// Keeps the courtyard discounts that are really applied right now, with the card on the table that gives them.
    /// </summary>
    /// <remarks>
    /// A discount is registered when its effect is played (a passive starts with the turn of its owner) and removed when it stops,
    /// so a partisan put on the table before its effect started is not a source yet.
    /// The copy effects (Dracoleon, Proles Caduca) play the effects of another card: they name themselves as the source with <see cref="PlayFor"/>.
    /// Every peer plays the effects, so every peer knows the discounts of every player.
    /// </remarks>
    public static class CourtyardDiscountTracker {

        #region Types

        /// <summary>
        /// A discount applied to the courtyard.
        /// </summary>
        public struct Discount {

            /// <summary>
            /// The player who benefits from the discount.
            /// </summary>
            public PlayerRef Player;

            /// <summary>
            /// The effect that applies it.
            /// </summary>
            public AEffect Effect;

            /// <summary>
            /// The card on the table that gives it (the copying card for a copied effect).
            /// </summary>
            public ICard Source;

            /// <summary>
            /// Eloquence removed from the courtyard prices (0 for a free card).
            /// </summary>
            public int Amount;

            /// <summary>
            /// True when the discount makes a courtyard card free.
            /// </summary>
            public bool Free;

            /// <summary>
            /// The runner of the game the discount belongs to (a discount of an ended game is ignored).
            /// </summary>
            public NetworkRunner Runner;
        }

        /// <summary>
        /// Restores the previous source when disposed.
        /// </summary>
        public readonly struct SourceScope : IDisposable {

            private readonly bool _Pushed;

            public SourceScope(ICard source)
            {
                _Pushed = source != null;

                if (_Pushed)
                    _Sources.Push(source);
            }

            public void Dispose()
            {
                if (_Pushed && _Sources.Count > 0)
                    _Sources.Pop();
            }
        }

        #endregion

        #region Attributes

        private static readonly List<Discount> _Discounts = new();

        private static readonly Stack<ICard> _Sources = new();

        /// <summary>
        /// The discounts applied right now, in the order they started.
        /// </summary>
        public static IReadOnlyList<Discount> Discounts => _Discounts;

        #endregion

        #region Methods

        /// <summary>
        /// Names the card that plays the effects of another card, until the scope is disposed.
        /// </summary>
        /// <param name="source">The copying card (Dracoleon, Proles Caduca...).</param>
        public static SourceScope PlayFor(ICard source)
        {
            return new SourceScope(source);
        }

        /// <summary>
        /// Registers a discount when its effect starts.
        /// </summary>
        /// <param name="player">The player who benefits from it.</param>
        /// <param name="effect">The effect that applies it.</param>
        /// <param name="amount">Eloquence removed from the prices.</param>
        /// <param name="free">True for a free card.</param>
        public static void Register(PlayerRef player, AEffect effect, int amount, bool free)
        {
            if (effect == null)
                return;
            // Forget the discounts of an ended game (their Stop never came).
            _Discounts.RemoveAll(discount => discount.Runner == null || !discount.Runner.IsRunning);

            ICard source = _Sources.Count > 0 ? _Sources.Peek() : effect.Card;

            _Discounts.Add(new Discount {
                Player = player,
                Effect = effect,
                Source = source,
                Amount = amount,
                Free   = free,
                Runner = effect.Context != null ? effect.Context.Runner : null
            });
        }

        /// <summary>
        /// Removes the oldest discount of an effect for a player, when the effect stops.
        /// </summary>
        public static void Unregister(PlayerRef player, AEffect effect)
        {
            int index = _Discounts.FindIndex(discount => discount.Player == player && discount.Effect == effect);

            if (index >= 0)
                _Discounts.RemoveAt(index);
        }

        /// <summary>
        /// Forgets every discount (end of a game).
        /// </summary>
        public static void Clear()
        {
            _Discounts.Clear();
            _Sources.Clear();
        }

        #endregion
    }
}
