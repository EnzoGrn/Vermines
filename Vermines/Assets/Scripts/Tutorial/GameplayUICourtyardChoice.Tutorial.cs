using System.Collections.Generic;
using UnityEngine.UI;

namespace Vermines.UI.Screen {

    using Vermines.UI.Card;

    public partial class GameplayUICourtyardChoice {

        /// <summary>
        /// Button of pile I (tutorial target "court_pile:1").
        /// </summary>
        public Button TutorialPile1Button => _Pile1Button;

        /// <summary>
        /// Button of pile II (tutorial target "court_pile:2").
        /// </summary>
        public Button TutorialPile2Button => _Pile2Button;

        /// <summary>
        /// Back button of the cover step (tutorial target "court_choice_back").
        /// </summary>
        public Button TutorialBackButton => _BackButton;

        /// <summary>
        /// Cards of the full row shown by the cover step, in slot order (tutorial targets "court_cover:0..3").
        /// </summary>
        public IReadOnlyList<ShopCardSlot> TutorialCoverSlots => _Slots;
    }
}
