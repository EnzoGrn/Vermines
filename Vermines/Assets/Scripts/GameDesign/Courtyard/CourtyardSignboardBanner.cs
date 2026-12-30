using UnityEngine.UI;
using UnityEngine;
using DG.Tweening;

namespace Vermines.GameDesign.Courtyard {

    using Vermines.CardSystem.Elements;
    using Vermines.UI.Courtyard;

    /// <summary>
    /// One pennant pinned on the courtyard signboard: the family background and the character of a courtyard card.
    /// </summary>
    /// <remarks>
    /// Lives in the world-space canvas of <see cref="CourtyardSignboard"/>. The pivot is at the top, like a hung pennant:
    /// it sways gently, and lifts and glows while the pointer is over the signboard.
    /// </remarks>
    public class CourtyardSignboardBanner : MonoBehaviour {

        #region Attributes

        /// <summary>
        /// Part of the pennant that sways and lifts (pivot at the top).
        /// </summary>
        [Header("References")]
        [SerializeField]
        private RectTransform _Content;

        /// <summary>
        /// Family background of the card.
        /// </summary>
        [SerializeField]
        private Image _Background;

        /// <summary>
        /// Character of the card.
        /// </summary>
        [SerializeField]
        private Image _Character;

        /// <summary>
        /// Dark frame of a common pennant (row I).
        /// </summary>
        [SerializeField]
        private Image _Frame;

        /// <summary>
        /// Golden frame of a noble pennant (row II).
        /// </summary>
        [SerializeField]
        private Image _NobleFrame;

        /// <summary>
        /// Soft glow behind the pennant, shown while the signboard is highlighted.
        /// </summary>
        [SerializeField]
        private Image _Glow;

        /// <summary>
        /// Largest angle of the idle sway, in degrees.
        /// </summary>
        [Header("Animation")]
        [SerializeField]
        private float _SwayAngle = 2.5f;

        /// <summary>
        /// Duration of one idle sway, in seconds.
        /// </summary>
        [SerializeField]
        private float _SwayDuration = 2.6f;

        /// <summary>
        /// Scale of the pennant while the signboard is highlighted.
        /// </summary>
        [SerializeField]
        private float _HighlightScale = 1.08f;

        /// <summary>
        /// Opacity of the glow while the signboard is highlighted.
        /// </summary>
        [SerializeField]
        private float _HighlightGlow = 0.7f;

        /// <summary>
        /// Duration of the highlight animation, in seconds.
        /// </summary>
        [SerializeField]
        private float _HighlightDuration = 0.2f;

        /// <summary>
        /// Duration of the appearance of a new card, in seconds.
        /// </summary>
        [SerializeField]
        private float _ArrivalDuration = 0.45f;

        /// <summary>
        /// The card shown, null when the pennant is hidden.
        /// </summary>
        public ICard Card { get; private set; }

        private Tween _Sway;

        private Tween _Scale;

        private Tween _GlowTween;

        #endregion

        #region Unity Methods

        private void OnEnable()
        {
            StartSway();
        }

        private void OnDisable()
        {
            _Sway?.Kill();
            _Scale?.Kill();
            _GlowTween?.Kill();
        }

        #endregion

        #region Methods

        /// <summary>
        /// Shows a card of the courtyard, or hides the pennant when <paramref name="card"/> is null.
        /// </summary>
        /// <param name="card">Card to show.</param>
        /// <param name="level">Row of the card (2 = noble, with the golden frame).</param>
        /// <param name="animate">Plays the appearance animation when the card changes.</param>
        public void Bind(ICard card, int level, bool animate)
        {
            bool changed = Card?.ID != card?.ID;

            Card = card;

            if (card?.Data == null) {
                gameObject.SetActive(false);

                return;
            }
            gameObject.SetActive(true);

            PUI_CourtyardBanner.SetArt(_Background, _Character, card.Data);

            if (_Frame != null)
                _Frame.enabled = level < 2;
            if (_NobleFrame != null)
                _NobleFrame.enabled = level >= 2;
            if (changed && animate)
                PlayArrival();
        }

        /// <summary>
        /// Lifts the pennant and shows its glow (pointer over the signboard).
        /// </summary>
        public void SetHighlighted(bool highlighted)
        {
            if (_Content != null) {
                _Scale?.Kill();
                _Scale = _Content.DOScale(highlighted ? _HighlightScale : 1f, _HighlightDuration).SetEase(Ease.OutQuad);
            }
            if (_Glow != null) {
                _GlowTween?.Kill();
                _GlowTween = _Glow.DOFade(highlighted ? _HighlightGlow : 0f, _HighlightDuration);
            }
        }

        private void StartSway()
        {
            if (_Content == null || _SwayAngle <= 0f)
                return;
            _Sway?.Kill();

            // Each pennant starts at its own phase, so they do not all sway together.
            float phase = Mathf.Abs(GetInstanceID() % 97) / 97f;

            _Content.localRotation = Quaternion.Euler(0f, 0f, -_SwayAngle);
            _Sway = _Content.DOLocalRotate(new Vector3(0f, 0f, _SwayAngle), _SwayDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
            _Sway.Goto(phase * _SwayDuration, true);
        }

        private void PlayArrival()
        {
            if (_Content == null)
                return;
            _Scale?.Kill();
            _Content.localScale = Vector3.one * 0.6f;
            _Scale = _Content.DOScale(1f, _ArrivalDuration).SetEase(Ease.OutBack);
        }

        #endregion
    }
}
