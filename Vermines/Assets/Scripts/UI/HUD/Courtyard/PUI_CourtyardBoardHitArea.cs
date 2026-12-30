using UnityEngine.EventSystems;
using UnityEngine;
using System;

namespace Vermines.UI.Courtyard {

    /// <summary>
    /// Transparent click area laid over the courtyard signboard of the 3D world.
    /// </summary>
    /// <remarks>
    /// The signboard is not a UI element: this area follows its rectangle on screen, so the click goes through the UI
    /// event system like any button (and the tutorial can target it).
    /// </remarks>
    public class PUI_CourtyardBoardHitArea : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler {

        #region Attributes

        /// <summary>
        /// Raised when the pointer enters (true) or leaves (false) the area.
        /// </summary>
        public event Action<bool> Hovered;

        /// <summary>
        /// Raised when the area is clicked.
        /// </summary>
        public event Action Clicked;

        /// <summary>
        /// True while the pointer is over the area.
        /// </summary>
        public bool IsHovered { get; private set; }

        #endregion

        #region Unity Methods

        private void OnDisable()
        {
            SetHovered(false);
        }

        #endregion

        #region Interfaces

        public void OnPointerEnter(PointerEventData eventData)
        {
            SetHovered(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            SetHovered(false);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                Clicked?.Invoke();
        }

        #endregion

        #region Methods

        private void SetHovered(bool hovered)
        {
            if (IsHovered == hovered)
                return;
            IsHovered = hovered;

            Hovered?.Invoke(hovered);
        }

        #endregion
    }
}
