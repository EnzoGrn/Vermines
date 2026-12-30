using UnityEngine.UI;
using UnityEngine;
using DG.Tweening;
using System;

namespace Vermines.UI.Courtyard {

    using Text = TMPro.TMP_Text;

    /// <summary>
    /// Entrance of the courtyard: the bard (or the partisan who grants a reduction) and its speech bubble,
    /// over the 3D view of the courtyard, and the click area of the signboard.
    /// </summary>
    /// <remarks>
    /// The speaker slides in from the left and its bubble pops when the screen opens; both leave to the left
    /// while the camera moves to the signboard (<see cref="PlayExit"/>).
    /// </remarks>
    public class PUI_CourtyardEntrance : MonoBehaviour {

        #region Attributes

        /// <summary>
        /// Moving part of the speaker (slides in and out, bobs while idle).
        /// </summary>
        [Header("References")]
        [SerializeField]
        private RectTransform _SpeakerRoot;

        /// <summary>
        /// Portrait of the speaker.
        /// </summary>
        [SerializeField]
        private Image _Speaker;

        /// <summary>
        /// Fades the speaker in and out.
        /// </summary>
        [SerializeField]
        private CanvasGroup _SpeakerGroup;

        /// <summary>
        /// Speech bubble (pivot on its tail).
        /// </summary>
        [SerializeField]
        private RectTransform _Bubble;

        /// <summary>
        /// Fades the bubble in and out.
        /// </summary>
        [SerializeField]
        private CanvasGroup _BubbleGroup;

        /// <summary>
        /// Text of the bubble.
        /// </summary>
        [SerializeField]
        private Text _BubbleText;

        /// <summary>
        /// Click area laid over the signboard.
        /// </summary>
        [SerializeField]
        private PUI_CourtyardBoardHitArea _HitArea;

        /// <summary>
        /// The bard, shown when no partisan grants a reduction.
        /// </summary>
        [Header("Speaker")]
        [SerializeField]
        private Sprite _DefaultSpeaker;

        /// <summary>
        /// Text of the bard when the localization has none.
        /// </summary>
        [SerializeField, TextArea]
        private string _DefaultText = "Cliquez sur le panneau pour afficher les Partisans à convertir !";

        /// <summary>
        /// Distance the speaker slides from, to the left, in canvas units.
        /// </summary>
        [Header("Animation")]
        [SerializeField]
        private float _SlideDistance = 700f;

        /// <summary>
        /// Duration of the arrival of the speaker, in seconds.
        /// </summary>
        [SerializeField]
        private float _IntroDuration = 0.55f;

        /// <summary>
        /// Delay before the bubble pops, in seconds.
        /// </summary>
        [SerializeField]
        private float _BubbleDelay = 0.3f;

        /// <summary>
        /// Duration of the departure while the camera moves to the signboard, in seconds.
        /// </summary>
        [SerializeField]
        private float _ExitDuration = 0.45f;

        /// <summary>
        /// Height of the idle bob of the speaker, in canvas units.
        /// </summary>
        [SerializeField]
        private float _BobHeight = 10f;

        /// <summary>
        /// Duration of one idle bob, in seconds.
        /// </summary>
        [SerializeField]
        private float _BobDuration = 1.8f;

        /// <summary>
        /// Scale of the bubble while the pointer is over the signboard.
        /// </summary>
        [SerializeField]
        private float _HoverBubbleScale = 1.06f;

        /// <summary>
        /// Raised when the signboard is clicked.
        /// </summary>
        public event Action BoardClicked;

        /// <summary>
        /// Raised when the pointer enters (true) or leaves (false) the signboard.
        /// </summary>
        public event Action<bool> BoardHovered;

        /// <summary>
        /// Click area of the signboard, for the tutorial targets.
        /// </summary>
        public PUI_CourtyardBoardHitArea HitArea => _HitArea;

        /// <summary>
        /// The bard.
        /// </summary>
        public Sprite DefaultSpeaker => _DefaultSpeaker;

        /// <summary>
        /// Text of the bard when the localization has none.
        /// </summary>
        public string DefaultText => _DefaultText;

        private Vector2 _SpeakerRest;

        private Vector3 _BubbleRest = Vector3.one;

        private bool _RestSaved;

        private Sequence _Sequence;

        private Tween _Bob;

        private Tween _BubbleHover;

        #endregion

        #region Unity Methods

        private void Awake()
        {
            SaveRest();

            if (_HitArea != null) {
                _HitArea.Clicked += OnHitAreaClicked;
                _HitArea.Hovered += OnHitAreaHovered;
            }
        }

        private void OnDisable()
        {
            KillTweens();
        }

        private void OnDestroy()
        {
            if (_HitArea != null) {
                _HitArea.Clicked -= OnHitAreaClicked;
                _HitArea.Hovered -= OnHitAreaHovered;
            }
        }

        #endregion

        #region Methods

        /// <summary>
        /// Shows a speaker and its text, with the arrival animation.
        /// </summary>
        /// <param name="speaker">Portrait to show, the bard when null.</param>
        /// <param name="text">Text of the bubble.</param>
        public void PlayIntro(Sprite speaker, string text)
        {
            SaveRest();
            KillTweens();

            if (_Speaker != null) {
                _Speaker.sprite  = speaker != null ? speaker : _DefaultSpeaker;
                _Speaker.enabled = _Speaker.sprite != null;
            }
            if (_BubbleText != null)
                _BubbleText.text = text;
            SetHitAreaActive(true);

            _Sequence = DOTween.Sequence();

            if (_SpeakerRoot != null) {
                _SpeakerRoot.anchoredPosition = _SpeakerRest + Vector2.left * _SlideDistance;

                _Sequence.Insert(0f, _SpeakerRoot.DOAnchorPos(_SpeakerRest, _IntroDuration).SetEase(Ease.OutBack, 0.8f));
            }
            if (_SpeakerGroup != null) {
                _SpeakerGroup.alpha = 0f;

                _Sequence.Insert(0f, _SpeakerGroup.DOFade(1f, _IntroDuration * 0.6f));
            }
            if (_Bubble != null) {
                _Bubble.localScale = Vector3.zero;

                _Sequence.Insert(_BubbleDelay, _Bubble.DOScale(_BubbleRest, 0.35f).SetEase(Ease.OutBack));
            }
            if (_BubbleGroup != null) {
                _BubbleGroup.alpha = 0f;

                _Sequence.Insert(_BubbleDelay, _BubbleGroup.DOFade(1f, 0.2f));
            }
            _Sequence.OnComplete(StartBob);
        }

        /// <summary>
        /// Hides the speaker and its bubble at once, out of the screen (waiting for the camera before the intro).
        /// </summary>
        public void HideInstant()
        {
            SaveRest();
            KillTweens();
            SetHitAreaActive(false);

            if (_SpeakerRoot != null)
                _SpeakerRoot.anchoredPosition = _SpeakerRest + Vector2.left * _SlideDistance;
            if (_SpeakerGroup != null)
                _SpeakerGroup.alpha = 0f;
            if (_Bubble != null)
                _Bubble.localScale = Vector3.zero;
            if (_BubbleGroup != null)
                _BubbleGroup.alpha = 0f;
        }

        /// <summary>
        /// Sends the speaker and its bubble away to the left (the camera moves to the signboard).
        /// </summary>
        public void PlayExit()
        {
            KillTweens();
            SetHitAreaActive(false);

            _Sequence = DOTween.Sequence();

            if (_Bubble != null)
                _Sequence.Insert(0f, _Bubble.DOScale(0f, 0.25f).SetEase(Ease.InBack));
            if (_BubbleGroup != null)
                _Sequence.Insert(0f, _BubbleGroup.DOFade(0f, 0.25f));
            if (_SpeakerRoot != null)
                _Sequence.Insert(0.05f, _SpeakerRoot.DOAnchorPos(_SpeakerRest + Vector2.left * _SlideDistance, _ExitDuration).SetEase(Ease.InQuad));
            if (_SpeakerGroup != null)
                _Sequence.Insert(0.05f, _SpeakerGroup.DOFade(0f, _ExitDuration));
        }

        /// <summary>
        /// Lays the click area over a rectangle of the screen (the signboard), or hides it.
        /// </summary>
        /// <param name="screenRect">Rectangle in screen pixels.</param>
        /// <param name="visible">False hides the area (signboard out of view).</param>
        public void PlaceHitArea(Rect screenRect, bool visible)
        {
            if (_HitArea == null)
                return;
            RectTransform area   = (RectTransform)_HitArea.transform;
            RectTransform parent = area.parent as RectTransform;

            if (!visible || parent == null) {
                area.sizeDelta = Vector2.zero;

                return;
            }
            Canvas canvas = area.GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenRect.min, camera, out Vector2 min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenRect.max, camera, out Vector2 max);

            area.anchorMin        = new Vector2(0.5f, 0.5f);
            area.anchorMax        = new Vector2(0.5f, 0.5f);
            area.pivot            = new Vector2(0.5f, 0.5f);
            area.anchoredPosition = (min + max) * 0.5f - parent.rect.center;
            area.sizeDelta        = max - min;
        }

        private void SetHitAreaActive(bool active)
        {
            if (_HitArea != null)
                _HitArea.gameObject.SetActive(active);
        }

        private void StartBob()
        {
            if (_SpeakerRoot == null || _BobHeight <= 0f)
                return;
            _Bob?.Kill();
            _Bob = _SpeakerRoot.DOAnchorPosY(_SpeakerRest.y + _BobHeight, _BobDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
        }

        private void SaveRest()
        {
            if (_RestSaved)
                return;
            _RestSaved = true;

            if (_SpeakerRoot != null)
                _SpeakerRest = _SpeakerRoot.anchoredPosition;
            if (_Bubble != null)
                _BubbleRest = _Bubble.localScale;
        }

        private void KillTweens()
        {
            _Sequence?.Kill();
            _Bob?.Kill();
            _BubbleHover?.Kill();
        }

        #endregion

        #region Events

        private void OnHitAreaClicked()
        {
            BoardClicked?.Invoke();
        }

        private void OnHitAreaHovered(bool hovered)
        {
            if (_Bubble != null && (_Sequence == null || !_Sequence.IsActive() || !_Sequence.IsPlaying())) {
                _BubbleHover?.Kill();
                _BubbleHover = _Bubble.DOScale(_BubbleRest * (hovered ? _HoverBubbleScale : 1f), 0.18f).SetEase(Ease.OutQuad);
            }
            BoardHovered?.Invoke(hovered);
        }

        #endregion
    }
}
