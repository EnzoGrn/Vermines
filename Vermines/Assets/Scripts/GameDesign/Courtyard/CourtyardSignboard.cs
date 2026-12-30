using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

namespace Vermines.GameDesign.Courtyard {

    using Vermines.CardSystem.Elements;
    using Vermines.ShopSystem.Data;
    using Vermines.UI.Screen;
    using Vermines.UI;

    /// <summary>
    /// The signboard of the courtyard in the 3D world: shows the first cards of the courtyard as pennants,
    /// and owns the camera that frames it.
    /// </summary>
    /// <remarks>
    /// The courtyard entrance screen (<see cref="GameplayUICourtyardEntrance"/>) puts its click area over the signboard;
    /// a click calls <see cref="Focus"/>, the camera brain blends to <see cref="_BoardCamera"/>, then the courtyard screen opens.
    /// <see cref="CamManager"/> calls <see cref="ReleaseCurrent"/> when the camera leaves for another place.
    /// While the camera rests at the courtyard with no screen open (a screen opened over the courtyard closed without
    /// giving it back: turn banner, gain summary, table...), the signboard brings the courtyard view back.
    /// Move the whole object to move the signboard: its camera is a child, so the framing follows.
    /// </remarks>
    public class CourtyardSignboard : MonoBehaviour {

        #region Attributes

        /// <summary>
        /// The signboard of the loaded environment, null when the scene has none.
        /// </summary>
        public static CourtyardSignboard Current { get; private set; }

        /// <summary>
        /// Pennants pinned on the board, in reading order (row I first, then row II).
        /// </summary>
        [Header("References")]
        [SerializeField]
        private List<CourtyardSignboardBanner> _Banners = new();

        /// <summary>
        /// Renderer of the board, whose bounds give the click area on screen.
        /// </summary>
        [SerializeField]
        private MeshRenderer _BoardRenderer;

        /// <summary>
        /// Camera that frames the board, live while the board is focused.
        /// </summary>
        [SerializeField]
        private CinemachineCamera _BoardCamera;

        /// <summary>
        /// Priority of <see cref="_BoardCamera"/> while the board is focused (above the travelling camera).
        /// </summary>
        [Header("Camera")]
        [SerializeField]
        private int _FocusPriority = 30;

        /// <summary>
        /// Priority of <see cref="_BoardCamera"/> otherwise (below the travelling camera).
        /// </summary>
        [SerializeField]
        private int _RestPriority = -10;

        /// <summary>
        /// Delay between two checks of the courtyard, in seconds.
        /// </summary>
        [Header("Refresh")]
        [SerializeField]
        private float _RefreshInterval = 0.25f;

        /// <summary>
        /// Time spent at the courtyard with no screen open before the courtyard view comes back, in seconds.
        /// </summary>
        [Header("Screens")]
        [SerializeField]
        private float _RestoreDelay = 0.5f;

        /// <summary>
        /// True while the board camera is asked to be live.
        /// </summary>
        public bool IsFocused { get; private set; }

        /// <summary>
        /// Camera that frames the board.
        /// </summary>
        public CinemachineCamera BoardCamera => _BoardCamera;

        private int _Signature = int.MinValue;

        private float _NextRefresh;

        private bool _HasShown;

        private bool _IsHighlighted;

        private CamManager _CamManager;

        private GameplayUIController _Controller;

        private float _NextLookup;

        private float _ScreenlessTime;

        #endregion

        #region Unity Methods

        private void Awake()
        {
            SetCameraPriority(_RestPriority);
        }

        private void OnEnable()
        {
            Current = this;
        }

        private void OnDisable()
        {
            if (Current == this)
                Current = null;
        }

        private void Update()
        {
            WatchScreens();

            if (Time.unscaledTime < _NextRefresh)
                return;
            _NextRefresh = Time.unscaledTime + _RefreshInterval;

            int signature = GameplayUICourtyard.ComputeSignature();

            if (signature != _Signature)
                Refresh();
        }

        #endregion

        #region Methods

        /// <summary>
        /// Takes the camera back to the travelling camera if a signboard is focused.
        /// </summary>
        public static void ReleaseCurrent()
        {
            if (Current != null)
                Current.Release();
        }

        /// <summary>
        /// Pins the first cards of the courtyard on the board (row I, then row II).
        /// </summary>
        public void Refresh()
        {
            _Signature = GameplayUICourtyard.ComputeSignature();

            CourtyardSection section = GameplayUICourtyard.GetSection();
            List<(ICard card, int level)> cards = new();

            if (section != null) {
                foreach (int level in CourtyardSection.Levels) {
                    foreach (ICard card in section.GetVisibleCards(level)) {
                        if (card != null)
                            cards.Add((card, level));
                    }
                }
            }
            for (int i = 0; i < _Banners.Count; i++) {
                if (_Banners[i] == null)
                    continue;
                if (i < cards.Count)
                    _Banners[i].Bind(cards[i].card, cards[i].level, _HasShown);
                else
                    _Banners[i].Bind(null, 1, false);
                if (_IsHighlighted && _Banners[i].gameObject.activeSelf)
                    _Banners[i].SetHighlighted(true);
            }
            _HasShown = section != null;
        }

        /// <summary>
        /// Lifts the pennants while the pointer is over the board.
        /// </summary>
        public void SetHighlighted(bool highlighted)
        {
            if (_IsHighlighted == highlighted)
                return;
            _IsHighlighted = highlighted;

            foreach (CourtyardSignboardBanner banner in _Banners) {
                if (banner != null && banner.gameObject.activeSelf)
                    banner.SetHighlighted(highlighted);
            }
        }

        /// <summary>
        /// Makes the board camera live: the camera brain blends to it.
        /// </summary>
        public void Focus()
        {
            IsFocused = true;

            SetCameraPriority(_FocusPriority);
        }

        /// <summary>
        /// Gives the view back to the travelling camera.
        /// </summary>
        public void Release()
        {
            if (!IsFocused)
                return;
            IsFocused = false;

            SetCameraPriority(_RestPriority);
            SetHighlighted(false);
        }

        /// <summary>
        /// How far the camera is on its way to the board: 0 before the blend, 1 when it frames the board.
        /// </summary>
        public float GetFocusProgress()
        {
            if (!IsFocused)
                return 0f;
            CinemachineBrain brain = GetBrain();

            if (brain == null || _BoardCamera == null)
                return 1f;
            if (!ReferenceEquals(brain.ActiveVirtualCamera, _BoardCamera))
                return 0f;
            CinemachineBlend blend = brain.ActiveBlend;

            if (blend == null || blend.Duration <= 0f || !ReferenceEquals(blend.CamB, _BoardCamera))
                return 1f;
            return Mathf.Clamp01(blend.TimeInBlend / blend.Duration);
        }

        /// <summary>
        /// True while the camera brain blends between two cameras (to or from the board).
        /// </summary>
        public bool IsCameraBlending()
        {
            CinemachineBrain brain = GetBrain();

            return brain != null && brain.IsBlending;
        }

        /// <summary>
        /// The camera that renders the world (output of the camera brain), or the main camera.
        /// </summary>
        public Camera GetViewCamera()
        {
            CinemachineBrain brain = GetBrain();

            if (brain != null && brain.OutputCamera != null)
                return brain.OutputCamera;
            return Camera.main;
        }

        /// <summary>
        /// The rectangle of the board on screen, in pixels.
        /// </summary>
        /// <returns>False when the board is behind the camera or has no renderer.</returns>
        public bool TryGetScreenRect(Camera camera, out Rect rect)
        {
            rect = default;

            if (camera == null || _BoardRenderer == null)
                return false;
            MeshFilter filter = _BoardRenderer.GetComponent<MeshFilter>();

            if (filter == null || filter.sharedMesh == null)
                return false;
            Bounds    bounds = filter.sharedMesh.bounds;
            Transform model  = _BoardRenderer.transform;
            Vector2   min    = new(float.MaxValue, float.MaxValue);
            Vector2   max    = new(float.MinValue, float.MinValue);

            // The 8 corners of the mesh bounds, in world space then on screen: a tight rectangle even when the board is turned.
            for (int i = 0; i < 8; i++) {
                Vector3 corner = new(
                    (i & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (i & 2) == 0 ? bounds.min.y : bounds.max.y,
                    (i & 4) == 0 ? bounds.min.z : bounds.max.z
                );
                Vector3 screen = camera.WorldToScreenPoint(model.TransformPoint(corner));

                if (screen.z <= 0f)
                    return false;
                min = Vector2.Min(min, screen);
                max = Vector2.Max(max, screen);
            }
            rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);

            return true;
        }

        /// <summary>
        /// True when the travelling camera rests at the courtyard.
        /// </summary>
        public bool IsCameraAtCourtyard()
        {
            FindReferences();

            return _CamManager != null && _CamManager.IsAtCourtyard;
        }

        /// <summary>
        /// Brings the courtyard view back (the courtyard when the board is framed, else the entrance)
        /// when the camera rests at the courtyard with no screen open for <see cref="_RestoreDelay"/>.
        /// </summary>
        private void WatchScreens()
        {
            FindReferences();

            bool screenless = _Controller != null && !_Controller.GetActiveScreen(out _) && !EffectPromptState.IsPending;

            if (!screenless || !IsCameraAtCourtyard() || IsCameraBlending()) {
                _ScreenlessTime = 0f;
                return;
            }
            _ScreenlessTime += Time.unscaledDeltaTime;

            if (_ScreenlessTime < _RestoreDelay)
                return;
            _ScreenlessTime = 0f;

            Debug.Log($"[CourtyardSignboard]: No screen open at the courtyard, show the {(IsFocused ? "courtyard" : "courtyard entrance")} again.");

            if (IsFocused)
                _Controller.Show<GameplayUICourtyard>();
            else
                _Controller.Show<GameplayUICourtyardEntrance>();
        }

        private void FindReferences()
        {
            if ((_CamManager != null && _Controller != null) || Time.unscaledTime < _NextLookup)
                return;
            // The camera and the UI live in other scenes, loaded after this one: look for them quietly.
            _NextLookup = Time.unscaledTime + 1f;

            if (_CamManager == null)
                _CamManager = FindFirstObjectByType<CamManager>();
            if (_Controller == null)
                _Controller = FindFirstObjectByType<GameplayUIController>();
        }

        private CinemachineBrain GetBrain()
        {
            return _BoardCamera != null ? CinemachineCore.FindPotentialTargetBrain(_BoardCamera) : null;
        }

        private void SetCameraPriority(int priority)
        {
            if (_BoardCamera == null)
                return;
            _BoardCamera.Priority = priority;

            _BoardCamera.Prioritize();
        }

        #endregion
    }
}
