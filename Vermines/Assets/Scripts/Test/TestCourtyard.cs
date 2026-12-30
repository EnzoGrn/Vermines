using System.Collections.Generic;
using UnityEngine;

namespace Vermines.Test {

    using Vermines.CardSystem.Enumerations;
    using Vermines.CardSystem.Elements;
    using Vermines.UI.Courtyard;
    using Vermines.CardSystem.Data;
    using Vermines.ShopSystem.Data;

    /// <summary>
    /// Playground of the courtyard view (<see cref="PUI_Courtyard"/>) without network.
    /// Builds a real <see cref="CourtyardSection"/> with the cards of the game, and a debug panel adds cards
    /// to the piles, covers slots, applies reductions and changes the eloquence of the player.
    /// </summary>
    public class TestCourtyard : MonoBehaviour {

        #region Attributes

        /// <summary>
        /// The view to drive. The first one of the scene when empty.
        /// </summary>
        [SerializeField]
        private PUI_Courtyard _Courtyard;

        /// <summary>
        /// Families of the players of the fake game (their family partisans join the piles).
        /// </summary>
        [SerializeField]
        private List<CardFamily> _Families = new() {
            CardFamily.Cricket, CardFamily.Scarab, CardFamily.Ladybug, CardFamily.Fly
        };

        /// <summary>
        /// Cards of pile I revealed at the start.
        /// </summary>
        [SerializeField]
        private int _Level1Slots = 3;

        /// <summary>
        /// Cards of pile II revealed at the start.
        /// </summary>
        [SerializeField]
        private int _Level2Slots = 2;

        /// <summary>
        /// Eloquence of the player at the start.
        /// </summary>
        [SerializeField]
        private int _Eloquence = 8;

        /// <summary>
        /// Maximum eloquence.
        /// </summary>
        [SerializeField]
        private int _MaxEloquence = 19;

        /// <summary>
        /// Seed of the shuffle of the piles (0 = random).
        /// </summary>
        [SerializeField]
        private int _Seed = 0;

        private CourtyardSection _Section;

        private bool _MyTurn = true;

        private int _Reduction;

        private bool _Free;

        private int _CoverSlot;

        private string _Log = string.Empty;

        private GUIStyle _TitleStyle;

        #endregion

        #region Unity Methods

        private void Start()
        {
            if (_Courtyard == null)
                _Courtyard = FindAnyObjectByType<PUI_Courtyard>(FindObjectsInactive.Include);
            if (_Courtyard == null) {
                Debug.LogError("[TestCourtyard] No PUI_Courtyard found in the scene.");

                enabled = false;

                return;
            }
            _Courtyard.BuyRequested   += OnBuyRequested;
            _Courtyard.CloseRequested += () => Log("Close requested.");

            NewGame();
        }

        private void OnGUI()
        {
            _TitleStyle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 14 };

            GUILayout.BeginArea(new Rect(Screen.width - 296f, 16f, 280f, 470f), GUI.skin.box);

            GUILayout.Label("Cour", _TitleStyle);

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Éloquence {_Eloquence}", GUILayout.Width(110f));

            if (GUILayout.Button("-1"))
                SetEloquence(_Eloquence - 1);
            if (GUILayout.Button("+1"))
                SetEloquence(_Eloquence + 1);
            if (GUILayout.Button("+5"))
                SetEloquence(_Eloquence + 5);
            GUILayout.EndHorizontal();

            if (GUILayout.Button(_MyTurn ? "Mon tour : oui" : "Mon tour : non")) {
                _MyTurn = !_MyTurn;

                Refresh();
            }

            GUILayout.Space(6f);
            GUILayout.Label($"Pile I : {_Section.GetDeck(1).Count} cartes, rangée {_Section.GetSlotCount(1)}/{CourtyardSection.MaxSlotsPerRow}");
            GUILayout.Label($"Pile II : {_Section.GetDeck(2).Count} cartes, rangée {_Section.GetSlotCount(2)}/{CourtyardSection.MaxSlotsPerRow}");

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Recouvrir l'emplacement {_CoverSlot + 1}", GUILayout.Width(170f));

            if (GUILayout.Button("<"))
                _CoverSlot = (_CoverSlot + CourtyardSection.MaxSlotsPerRow - 1) % CourtyardSection.MaxSlotsPerRow;
            if (GUILayout.Button(">"))
                _CoverSlot = (_CoverSlot + 1) % CourtyardSection.MaxSlotsPerRow;
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();

            if (GUILayout.Button("Ajouter pile I"))
                AddCard(1);
            if (GUILayout.Button("Ajouter pile II"))
                AddCard(2);
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Réduction {_Reduction}", GUILayout.Width(110f));

            if (GUILayout.Button("+1 (Mercator)"))
                ChangeReduction(1);
            if (GUILayout.Button("Retirer"))
                ChangeReduction(-_Reduction);
            GUILayout.EndHorizontal();

            if (GUILayout.Button(_Free ? "Cour gratuite : oui" : "Cour gratuite : non")) {
                _Free = !_Free;

                _Section.SetFree(_Free);

                Refresh();
            }

            GUILayout.Space(6f);

            if (GUILayout.Button("Nouvelle partie"))
                NewGame();
            GUILayout.Space(6f);
            GUILayout.Label(_Log);
            GUILayout.EndArea();
        }

        #endregion

        #region Methods

        private void NewGame()
        {
            CardSetDatabase.Instance.Initialize(new List<CardFamily>(_Families), null);

            List<ICard> partisans = CardSetDatabase.Instance.GetEveryCardWith(card => card.Data != null && card.Data.Type == CardType.Partisan && !card.Data.IsStartingCard);
            System.Random random  = _Seed != 0 ? new System.Random(_Seed) : new System.Random();

            _Section   = new CourtyardSection(_Level1Slots, _Level2Slots);
            _Reduction = 0;
            _Free      = false;

            foreach (ICard card in partisans) {
                if (card.Data.Level == 1)
                    _Section.Deck1.Add(card);
                else if (card.Data.Level == 2)
                    _Section.Deck2.Add(card);
            }
            Shuffle(_Section.Deck1, random);
            Shuffle(_Section.Deck2, random);

            for (int i = 0; i < _Level1Slots; i++)
                _Section.AddCard(1);
            for (int i = 0; i < _Level2Slots; i++)
                _Section.AddCard(2);
            Log($"New game: pile I {_Section.Deck1.Count}, pile II {_Section.Deck2.Count}.");

            _Courtyard.ResetAnimations();
            _Courtyard.OpenRow(1, false);

            Refresh();
        }

        private void Refresh()
        {
            _Courtyard.Refresh(_Section, _Eloquence, _MyTurn);
        }

        private void SetEloquence(int value)
        {
            _Eloquence = Mathf.Clamp(value, 0, _MaxEloquence);

            Refresh();
        }

        private void AddCard(int level)
        {
            int coverSlot = _Section.IsRowFull(level) ? _CoverSlot : CourtyardSection.NoSlot;

            if (!_Section.IsValidTarget(level, coverSlot)) {
                Log(_Section.CanAddCard(level) ? $"Slot {coverSlot + 1} can't be covered." : $"Pile {level} is empty.");

                return;
            }
            // The row is opened first, so the new card plays its arrival.
            if (_Courtyard.OpenLevel != level)
                _Courtyard.OpenRow(level);
            ICard card = _Section.AddCard(level, coverSlot);

            // A reduction already applied also lowers the new card.
            if (card != null && _Reduction > 0)
                card.Data.EloquenceReduction(_Reduction);
            if (card != null)
                card.Data.IsFree = _Free;
            Log(card != null ? $"{card.Data.Name} joins row {level}." : "Nothing added.");
            Refresh();
        }

        private void ChangeReduction(int amount)
        {
            if (amount > 0)
                _Section.ApplyReduction(amount);
            else if (amount < 0)
                _Section.RemoveReduction(-amount);
            _Reduction += amount;

            Refresh();
        }

        private void OnBuyRequested(ICard card)
        {
            int   cost   = PUI_CourtyardBanner.GetCost(card.Data);
            ICard bought = _Section.BuyCard(card.ID);

            if (bought == null) {
                Log($"{card.Data.Name} is not in the courtyard.");

                return;
            }
            _Eloquence -= cost;

            Log($"Bought {bought.Data.Name} for {cost}.");
            Refresh();
        }

        private void Log(string message)
        {
            _Log = message;

            Debug.Log($"[TestCourtyard] {message}");
        }

        private static void Shuffle(List<ICard> cards, System.Random random)
        {
            for (int i = cards.Count - 1; i > 0; i--) {
                int j = random.Next(i + 1);

                (cards[i], cards[j]) = (cards[j], cards[i]);
            }
        }

        #endregion
    }
}
