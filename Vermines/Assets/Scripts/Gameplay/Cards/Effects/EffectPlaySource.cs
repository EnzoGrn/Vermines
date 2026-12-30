using System.Collections.Generic;
using System;

namespace Vermines.Gameplay.Cards.Effect {

    using Vermines.CardSystem.Data.Effect;
    using Vermines.CardSystem.Elements;

    /// <summary>
    /// The card that plays effects right now, when it is not always the card that carries them.
    /// </summary>
    /// <remarks>
    /// The copy effects (Dracoleon, Proles Caduca) play the effect instances of another card: their <see cref="AEffect.Card"/>
    /// is the copied card, not the one on the table. The card that plays them names itself with <see cref="Push"/>
    /// (copy effects, activation of a card), so an effect can know who really plays it (e.g. "sacrifice another partisan").
    /// </remarks>
    public static class EffectPlaySource {

        #region Types

        /// <summary>
        /// Restores the previous source when disposed.
        /// </summary>
        public readonly struct Scope : IDisposable {

            private readonly bool _Pushed;

            public Scope(ICard source)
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

        private static readonly Stack<ICard> _Sources = new();

        /// <summary>
        /// The card that plays the effects right now, null outside of a <see cref="Push"/> scope.
        /// </summary>
        public static ICard Current => _Sources.Count > 0 ? _Sources.Peek() : null;

        #endregion

        #region Methods

        /// <summary>
        /// Names the card that plays the next effects, until the scope is disposed.
        /// </summary>
        /// <param name="source">The card on the table that plays the effects (Dracoleon, Proles Caduca, an activated card...).</param>
        public static Scope Push(ICard source)
        {
            return new Scope(source);
        }

        /// <summary>
        /// Forgets every source (end of a game).
        /// </summary>
        public static void Clear()
        {
            _Sources.Clear();
        }

        /// <summary>
        /// The card that plays an effect: the current source, else the card that carries the effect.
        /// </summary>
        public static ICard Of(AEffect effect)
        {
            return Current ?? effect?.Card;
        }

        #endregion
    }
}
