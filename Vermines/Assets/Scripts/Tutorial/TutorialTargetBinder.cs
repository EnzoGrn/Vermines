using System.Collections.Generic;
using System.Reflection;
using CelticEdge.Tutorial;
using UnityEngine.UI;
using UnityEngine;
using TMPro;

namespace Vermines.Tutorial.Integration {

    using Vermines.ShopSystem.Enumerations;
    using Vermines.CardSystem.Elements;
    using Vermines.ShopSystem.Data;
    using Vermines.UI.Courtyard;
    using Vermines.UI.Plugin;
    using Vermines.UI.Screen;
    using Vermines.UI.Popup;
    using Vermines.UI.Card;
    using Vermines.UI.Shop;
    using Vermines.UI;
    using Vermines.Player;

    /// <summary>
    /// Puts TutorialTarget components on the game's UI at runtime, so that no prefab has to be edited.
    /// IDs a step can use in its "cibles" column:
    ///   hand:operarius, table:operarius, court:latro, market:epistula_regia,
    ///   discard:operarius, card:operarius (any other card display)
    ///   table_slot:0..n, turn_button, table_button, recycle_button,
    ///   my_banner, my_eloquence, my_souls, opponent_banner, opponent_eloquence, opponent_souls,
    ///   court_button, market_button, back_button, nav:&lt;button name&gt;
    ///   effect_choice:0..n (button of an effect, by its index in the card: the dagger's sacrifice is effect_choice:0),
    ///   popup_confirm, popup_cancel (shop popup and yes/no popups), recycle_validate, recycle_cancel,
    ///   gain_summary, gain_summary_close, table_screen, table_close (the city button when the table has no close button), discard_slot
    ///   court_pile:1, court_pile:2 (pile buttons of the courtyard choice), court_cover:0..3 (card to cover when the row is full),
    ///   court_choice_back
    ///   court_buy, court_cancel (buttons of the courtyard screen), court_row:1, court_row:2 (its row tabs)
    ///   court_board (the signboard of the 3D courtyard, clicked on the entrance screen to open the courtyard screen)
    ///   (back_button is also the close button of the shops, and the city button while the courtyard screen is open)
    ///   court:&lt;card&gt; is the pennant of the card, or the tab of its row while the other row is shown
    ///   go:&lt;GameObject name&gt; (any object of the scene, found by name by the package when the step starts)
    /// Card IDs are the card names in lowercase with '_' (see TutorialCardIds).
    /// 
    /// A provider of the package's TutorialTargetScanner: it runs at the start of each step and while a lesson runs.
    /// </summary>
    public static class TutorialTargetBinder {

        #region Attributes

        private static readonly FieldInfo BannerPlayerField    = typeof(PUI_PlayerBanner).GetField("_player"      , BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo BannerEloquenceField = typeof(PUI_PlayerBanner).GetField("eloquenceText", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo BannerSoulsField     = typeof(PUI_PlayerBanner).GetField("soulsText"    , BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly FieldInfo ChoiceCardField       = typeof(GameplayUIChoiceEffect).GetField("_card"          , BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo ChoiceButtonsField    = typeof(GameplayUIChoiceEffect).GetField("_spawnedButtons", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo PopupConfirmField     = typeof(CardPopupBase).GetField("confirmButton"           , BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo PopupCancelField      = typeof(CardPopupBase).GetField("cancelButton"            , BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo RecycleValidateField  = typeof(GameplayUIRecycle).GetField("validateButton"      , BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo RecycleCancelField    = typeof(GameplayUIRecycle).GetField("cancelButton"        , BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// The scanner of the scan in progress, which gives the IDs.
        /// </summary>
        private static TutorialTargetScanner _Scanner;

        #endregion

        #region Methods

        public static void Register()
        {
            TutorialTargetScanner.AddProvider(Scan);
        }

        public static void Unregister()
        {
            TutorialTargetScanner.RemoveProvider(Scan);
        }

        private static void Scan(TutorialTargetScanner scanner)
        {
            if (!TutorialMatch.IsInitialized)
                return;
            _Scanner = scanner;

            ScanHand();
            ScanCardDisplays();
            ScanTableSlots();
            ScanBanners();
            ScanNavigation();
            ScanScreens();
            ScanEffectChoices();
            ScanCourtyardChoice();
            ScanCourtyardEntrance();
            ScanCourtyard();

            _Scanner = null;
        }

        private static void ScanHand()
        {
            PlayerController local = PlayerController.Local;
            HandManager       hand = local != null ? local.Context?.HandManager : null;

            if (hand == null || hand.HandCards == null)
                return;
            foreach (GameObject cardObject in hand.HandCards) {
                if (cardObject == null)
                    continue;
                CardDisplay display = cardObject.GetComponentInChildren<CardDisplay>(true);

                if (display != null && display.Card != null)
                    Tag(cardObject, "hand:" + TutorialCardIds.Key(display.Card));
            }
        }

        private static void ScanCardDisplays()
        {
            PlayerController local = PlayerController.Local;
            HandManager       hand = local != null ? local.Context?.HandManager : null;

            ShopUIController[] shops = Object.FindObjectsByType<ShopUIController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

            foreach (CardDisplay display in Object.FindObjectsByType<CardDisplay>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
                ICard card = display.Card;

                if (card == null)
                    continue;
                if (hand != null && hand.HandCards != null && IsInHand(display.transform, hand.HandCards))
                    continue;
                string key  = TutorialCardIds.Key(card);
                string zone = "card";

                // The shop slots live under ShopUIController.cardSlotRoot, which is not always a child of the plugin.
                ShopUIController shop = display.GetComponentInParent<ShopUIController>(true) ?? FindShopOf(display.transform, shops);

                if (shop != null)
                    zone = shop.ShopType == ShopType.Courtyard ? "court" : shop.ShopType == ShopType.Market ? "market" : "shop";
                else if (display.GetComponentInParent<TableCardSlot>(true) != null)
                    zone = "table";
                else if (display.GetComponentInParent<DiscardCardSlot>(true) != null)
                    zone = "discard";
                Tag(display.gameObject, zone + ":" + key);
            }
        }

        private static ShopUIController FindShopOf(Transform display, ShopUIController[] shops)
        {
            foreach (ShopUIController shop in shops) {
                if (shop != null && shop.ContainsSlot(display))
                    return shop;
            }

            return null;
        }

        private static bool IsInHand(Transform display, List<GameObject> handCards)
        {
            foreach (GameObject cardObject in handCards) {
                if (cardObject != null && display.IsChildOf(cardObject.transform))
                    return true;
            }

            return false;
        }

        private static void ScanTableSlots()
        {
            foreach (TableCardSlot slot in Object.FindObjectsByType<TableCardSlot>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
                // The card display of a slot is tagged "table:<card>": only tag the slot when it is another object.
                if (slot.CardDisplay != null && slot.CardDisplay.gameObject == slot.gameObject)
                    continue;
                Tag(slot.gameObject, "table_slot:" + slot.GetIndex());
            }
        }

        private static void ScanBanners()
        {
            PlayerController local = PlayerController.Local;

            if (local == null)
                return;
            foreach (PUI_PlayerBanner banner in Object.FindObjectsByType<PUI_PlayerBanner>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
                PlayerController player = BannerPlayerField?.GetValue(banner) as PlayerController;

                if (player == null)
                    continue;
                string owner = player == local ? "my" : "opponent";

                Tag(banner.gameObject, owner + "_banner");

                if (BannerEloquenceField?.GetValue(banner) is GameObject eloquence && eloquence != null)
                    Tag(eloquence, owner + "_eloquence");
                if (BannerSoulsField?.GetValue(banner) is GameObject souls && souls != null)
                    Tag(souls, owner + "_souls");
            }

            // Banners of PlayerBannerPlugin (PUI_LocalPlayerBanner for me, PUI_PlayerBanner for the opponents).
            foreach (PUI_PlayerBanner banner in Object.FindObjectsByType<PUI_PlayerBanner>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
                if (banner.Player == null)
                    continue;
                string owner = banner.Player == local ? "my" : "opponent";

                Tag(banner.gameObject, owner + "_banner");

                if (banner.EloquenceGauge != null)
                    Tag(banner.EloquenceGauge.gameObject, owner + "_eloquence");
                if (banner.SoulsGauge != null)
                    Tag(banner.SoulsGauge.gameObject, owner + "_souls");
            }
        }

        private static void ScanNavigation()
        {
            foreach (NavBarWidget nav in Object.FindObjectsByType<NavBarWidget>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
                foreach (Button button in nav.GetComponentsInChildren<Button>(false)) {
                    string name = TutorialCardIds.Key(button.gameObject.name);
                    string id = name.Contains("court") ? "court_button"
                              : name.Contains("market") ? "market_button"
                              : name.Contains("table") ? "table_button"
                              : name.Contains("recycle") ? "recycle_button"
                              : name.Contains("city") || name.Contains("back") || name.Contains("close") ? "back_button"
                              : "nav:" + name;

                    Tag(button.gameObject, id);
                }
            }
        }

        /// <summary>
        /// First active button of the navigation bar whose name (as a tutorial key) contains this text.
        /// </summary>
        private static Button FindNavButton(string nameContains)
        {
            foreach (NavBarWidget nav in Object.FindObjectsByType<NavBarWidget>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
                foreach (Button button in nav.GetComponentsInChildren<Button>(false)) {
                    if (TutorialCardIds.Key(button.gameObject.name).Contains(nameContains))
                        return button;
                }
            }

            return null;
        }

        private static void ScanScreens()
        {
            foreach (GameplayUIShop shop in Object.FindObjectsByType<GameplayUIShop>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
                if (shop.TutorialCloseButton != null)
                    Tag(shop.TutorialCloseButton, "back_button");
            }

            foreach (GameplayUIGainSummary summary in Object.FindObjectsByType<GameplayUIGainSummary>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
                Tag(summary.gameObject, "gain_summary");
                TagButton(summary.TutorialCloseButton, "gain_summary_close");
            }

            foreach (GameplayUITable table in Object.FindObjectsByType<GameplayUITable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
                Tag(table.gameObject, "table_screen");
                // The table has no close button any more: it's left with the city button of the navigation bar.
                if (table.TutorialCloseButton != null)
                    TagButton(table.TutorialCloseButton, "table_close");
                else
                    TagButton(FindNavButton("city"), "table_close");

                if (table.TutorialDiscardSlot != null)
                    Tag(table.TutorialDiscardSlot.gameObject, "discard_slot");
                if (table.TutorialDiscardSlot is DiscardCardSlot discard && discard.Pile != null)
                    Tag(discard.Pile.gameObject, "discard_pile");
                if (table.TutorialPlayMat != null)
                    Tag(table.TutorialPlayMat.gameObject, "playmat");
            }

            foreach (GameplayUIDualButtonPopup popup in Object.FindObjectsByType<GameplayUIDualButtonPopup>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
                TagButton(popup.TutorialConfirmButton, "popup_confirm");
                TagButton(popup.TutorialCancelButton, "popup_cancel");
            }

            foreach (CardPopupBase popup in Object.FindObjectsByType<CardPopupBase>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
                TagButton(PopupConfirmField?.GetValue(popup) as Button, "popup_confirm");
                TagButton(PopupCancelField?.GetValue(popup) as Button, "popup_cancel");
            }

            foreach (GameplayUIRecycle recycle in Object.FindObjectsByType<GameplayUIRecycle>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
                TagButton(RecycleValidateField?.GetValue(recycle) as Button, "recycle_validate");
                TagButton(RecycleCancelField?.GetValue(recycle) as Button, "recycle_cancel");
            }
        }

        /// <summary>
        /// The buttons of GameplayUIChoiceEffect only exist for the effects that can be played:
        /// each button is matched to its effect by its text, so "effect_choice:0" is always the first effect of the card.
        /// </summary>
        private static void ScanEffectChoices()
        {
            if (ChoiceCardField == null || ChoiceButtonsField == null)
                return;
            foreach (GameplayUIChoiceEffect screen in Object.FindObjectsByType<GameplayUIChoiceEffect>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
                ICard card = ChoiceCardField.GetValue(screen) as ICard;

                if (card?.Data?.Effects == null || ChoiceButtonsField.GetValue(screen) is not List<Button> buttons)
                    continue;
                HashSet<int> used = new();

                foreach (Button button in buttons) {
                    if (button == null)
                        continue;
                    TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
                    int index = -1;

                    for (int i = 0; i < card.Data.Effects.Count && index < 0; i++) {
                        if (!used.Contains(i) && card.Data.Effects[i] != null && label != null && card.Data.Effects[i].LocalizedDescription == label.text)
                            index = i;
                    }

                    // Same text twice or no text: keep the order of the card.
                    for (int i = 0; i < card.Data.Effects.Count && index < 0; i++) {
                        if (!used.Contains(i))
                            index = i;
                    }

                    if (index < 0)
                        continue;
                    used.Add(index);

                    Tag(button.gameObject, "effect_choice:" + index);
                }
            }
        }

        /// <summary>
        /// The screen an effect opens to add a card to the courtyard: the two pile buttons, then the cards of a full row.
        /// </summary>
        private static void ScanCourtyardChoice()
        {
            foreach (GameplayUICourtyardChoice screen in Object.FindObjectsByType<GameplayUICourtyardChoice>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
                if (IsActive(screen.TutorialPile1Button))
                    TagButton(screen.TutorialPile1Button, "court_pile:1");
                if (IsActive(screen.TutorialPile2Button))
                    TagButton(screen.TutorialPile2Button, "court_pile:2");
                if (IsActive(screen.TutorialBackButton))
                    TagButton(screen.TutorialBackButton, "court_choice_back");
                if (screen.TutorialCoverSlots == null)
                    continue;
                for (int i = 0; i < screen.TutorialCoverSlots.Count; i++) {
                    ShopCardSlot slot = screen.TutorialCoverSlots[i];

                    if (slot != null && slot.gameObject.activeInHierarchy)
                        Tag(slot.gameObject, "court_cover:" + i);
                }
            }
        }

        /// <summary>
        /// The entrance of the courtyard: the click area over the signboard (court_board), and the city button.
        /// </summary>
        private static void ScanCourtyardEntrance()
        {
            foreach (GameplayUICourtyardEntrance screen in Object.FindObjectsByType<GameplayUICourtyardEntrance>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
                PUI_CourtyardBoardHitArea area = screen.Entrance != null ? screen.Entrance.HitArea : null;

                TagButton(FindNavButton("city"), "back_button");

                if (area != null && area.gameObject.activeInHierarchy)
                    Tag(area.gameObject, "court_board");
            }
        }

        /// <summary>
        /// The courtyard screen: its pennants (court:&lt;card&gt;), its buttons and its row tabs.
        /// A card of the row that is not shown is targeted on the tab of its row, so the player opens the row first.
        /// </summary>
        private static void ScanCourtyard()
        {
            foreach (GameplayUICourtyard screen in Object.FindObjectsByType<GameplayUICourtyard>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
                PUI_Courtyard view = screen.Courtyard;

                if (view == null)
                    continue;
                TagButton(FindNavButton("city"), "back_button");

                if (view.Banners != null) {
                    foreach (PUI_CourtyardBanner banner in view.Banners) {
                        if (banner != null && banner.Card != null && banner.gameObject.activeInHierarchy)
                            Tag(banner.gameObject, "court:" + TutorialCardIds.Key(banner.Card));
                    }
                }
                if (view.Detail != null) {
                    if (IsActive(view.Detail.BuyButton))
                        TagButton(view.Detail.BuyButton, "court_buy");
                    if (IsActive(view.Detail.CancelButton))
                        TagButton(view.Detail.CancelButton, "court_cancel");
                }
                foreach (int level in CourtyardSection.Levels) {
                    Button tab = view.GetTabButton(level);

                    if (tab == null)
                        continue;
                    Tag(tab.gameObject, "court_row:" + level);

                    TagClosedRowCards(tab, level == view.OpenLevel ? null : CourtCards(level));
                }
            }
        }

        private static List<ICard> CourtCards(int level)
        {
            var shop = PlayerController.Local != null ? PlayerController.Local.Context?.GameplayMode?.Shop : null;

            if (shop?.Sections == null || !shop.Sections.TryGetValue(ShopType.Courtyard, out var section) || section is not CourtyardSection court)
                return null;
            return court.GetVisibleCards(level);
        }

        /// <summary>
        /// One helper per card on the tab (a target has one ID): "court:&lt;card&gt;" for each card of the closed row.
        /// The helpers of the cards that are not there any more are hidden.
        /// </summary>
        private static void TagClosedRowCards(Button tab, List<ICard> cards)
        {
            const string prefix = "TutorialCard_";

            HashSet<string> keys = new();

            if (cards != null) {
                foreach (ICard card in cards) {
                    if (card != null)
                        keys.Add(TutorialCardIds.Key(card));
                }
            }
            foreach (Transform child in tab.transform) {
                if (child.name.StartsWith(prefix) && !keys.Contains(child.name.Substring(prefix.Length)))
                    child.gameObject.SetActive(false);
            }
            foreach (string key in keys) {
                Transform existing = tab.transform.Find(prefix + key);
                GameObject helper;

                if (existing != null) {
                    helper = existing.gameObject;
                } else {
                    helper = new GameObject(prefix + key, typeof(RectTransform), typeof(LayoutElement));
                    helper.GetComponent<LayoutElement>().ignoreLayout = true;

                    RectTransform rect = helper.GetComponent<RectTransform>();

                    rect.SetParent(tab.transform, false);
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = Vector2.zero;
                    rect.offsetMax = Vector2.zero;
                }
                helper.SetActive(true);

                Tag(helper, "court:" + key);
            }
        }

        private static bool IsActive(Button button)
        {
            return button != null && button.gameObject.activeInHierarchy;
        }

        private static void TagButton(Button button, string id)
        {
            if (button != null)
                Tag(VisibleObject(button.gameObject), id);
        }

        /// <summary>
        /// Some buttons have an empty rect and draw their visuals in children (the recycle screen's ValidateButton is 70x0,
        /// its "Button" child is scaled x2 by a layout). The highlight then goes on a helper child that covers
        /// the visible graphics only; the clicks still reach the button through those graphics.
        /// </summary>
        private static GameObject VisibleObject(GameObject target)
        {
            if (target.transform is not RectTransform rect || (rect.rect.width > 1f && rect.rect.height > 1f))
                return target;
            bool    found = false;
            Vector2 min   = Vector2.zero;
            Vector2 max   = Vector2.zero;
            Vector3[] corners = new Vector3[4];

            foreach (Graphic graphic in target.GetComponentsInChildren<Graphic>(false)) {
                if (!graphic.enabled || graphic.color.a <= 0.01f || graphic.rectTransform.rect.width <= 1f || graphic.rectTransform.rect.height <= 1f)
                    continue;
                graphic.rectTransform.GetWorldCorners(corners);

                foreach (Vector3 corner in corners) {
                    Vector2 local = rect.InverseTransformPoint(corner);

                    min   = found ? Vector2.Min(min, local) : local;
                    max   = found ? Vector2.Max(max, local) : local;
                    found = true;
                }
            }

            if (!found)
                return target;
            RectTransform helper = HighlightHelper(rect);

            helper.localPosition = (min + max) * 0.5f;
            helper.sizeDelta     = max - min;

            return helper.gameObject;
        }

        private static RectTransform HighlightHelper(RectTransform parent)
        {
            const string helperName = "TutorialHighlight";

            Transform existing = parent.Find(helperName);

            if (existing is RectTransform existingRect)
                return existingRect;
            GameObject helper = new(helperName, typeof(RectTransform), typeof(LayoutElement));

            helper.GetComponent<LayoutElement>().ignoreLayout = true;

            RectTransform helperRect = helper.GetComponent<RectTransform>();

            helperRect.SetParent(parent, false);
            helperRect.anchorMin = helperRect.anchorMax = helperRect.pivot = new Vector2(0.5f, 0.5f);

            return helperRect;
        }

        private static void Tag(GameObject target, string id)
        {
            if (_Scanner != null)
                _Scanner.Bind(target, id);
        }

        #endregion
    }
}
