using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cart, checkout and order confirmation panel. All content is generated at
/// runtime so the scene does not need a large serialized UI hierarchy.
/// </summary>
public class StoreCartPanel
{
    enum Step
    {
        Cart,
        Checkout,
        Confirmation
    }

    public RectTransform Root { get; private set; }
    public bool IsVisible { get { return Root != null && Root.gameObject.activeSelf; } }

    readonly StoreFrontUI owner;

    RectTransform panel;
    RectTransform border;
    RectTransform closeRect;

    RectTransform cartView;
    RectTransform checkoutView;
    RectTransform confirmationView;

    // Cart view.
    Text cartTitle;
    Text cartSubtitle;
    RectTransform listArea;
    RectTransform scrollRoot;
    ScrollRect scroll;
    RectTransform listContent;
    RectTransform emptyRoot;
    RectTransform summaryArea;
    RectTransform summaryInner;
    Text summaryTitle;
    Text summaryCount;
    Text subtotalCaption;
    Text subtotalValue;
    Text taxCaption;
    Text taxValue;
    RectTransform summaryDividerTop;
    RectTransform summaryDividerBottom;
    Text totalCaption;
    Text totalValue;
    Text summaryNote;
    Button checkoutButton;
    Text checkoutLabel;
    Text secureNote;

    // Checkout view.
    RectTransform checkoutScrollRoot;
    RectTransform checkoutContent;
    ScrollRect checkoutScroll;
    Text checkoutTitle;
    Text checkoutSubtitle;
    Button backToCart;
    Text checkoutNameLabel;
    Text checkoutCardLabel;
    Text checkoutExpiryLabel;
    Text checkoutCvvLabel;
    InputField checkoutName;
    InputField checkoutCard;
    InputField checkoutExpiry;
    InputField checkoutCvv;
    Text checkoutError;
    Text checkoutDueCaption;
    Text checkoutDueValue;
    Button payButton;
    Text payLabel;
    Text checkoutNote;

    // Confirmation view.
    RectTransform confirmationBadgeRing;
    RectTransform confirmationBadge;
    Text confirmationTitle;
    Text confirmationOrder;
    Text confirmationGreeting;
    Text confirmationEmail;
    Text confirmationMeta;
    Button confirmationContinue;

    Step step = Step.Cart;
    bool processing;
    int checkoutToken;
    Vector2 lastSize = new Vector2(1280f, 720f);

    public StoreCartPanel(Transform parent, StoreFrontUI owner)
    {
        this.owner = owner;
        Build(parent);
        Root.gameObject.SetActive(false);
        StoreCart.Changed += OnCartChanged;
    }

    // ------------------------------------------------------------------- show

    public void Show()
    {
        Root.gameObject.SetActive(true);
        processing = false;
        checkoutToken++;
        SetStep(Step.Cart);
        Refresh();
        Layout(lastSize);
    }

    public void Hide()
    {
        if (Root == null) return;
        processing = false;
        checkoutToken++;
        Root.gameObject.SetActive(false);
    }

    public void HandleBackdrop()
    {
        if (step == Step.Confirmation)
            owner.OnCartContinueShopping();
        else if (step == Step.Checkout)
            SetStep(Step.Cart);
        else
            owner.OnCartClosed();
    }

    public void BeginCheckout()
    {
        OnCheckoutClicked();
    }

    public bool HandleEscape()
    {
        if (step == Step.Checkout)
        {
            SetStep(Step.Cart);
            return true;
        }

        if (step == Step.Confirmation)
        {
            owner.OnCartContinueShopping();
            return true;
        }

        owner.OnCartClosed();
        return true;
    }

    // ----------------------------------------------------------------- layout

    public void Layout(Vector2 canvasSize)
    {
        lastSize = canvasSize;

        if (panel == null) return;
        if (canvasSize.x < 1f || canvasSize.y < 1f) canvasSize = new Vector2(1280f, 720f);

        float panelWidth = Mathf.Min(canvasSize.x - 24f, 1120f);
        float panelHeight = Mathf.Min(canvasSize.y - 24f, 720f);
        panelWidth = Mathf.Max(panelWidth, 280f);
        panelHeight = Mathf.Max(panelHeight, 300f);

        panel.sizeDelta = new Vector2(panelWidth, panelHeight);
        border.sizeDelta = new Vector2(panelWidth + 6f, panelHeight + 6f);
        StoreUITheme.Center(panel);
        StoreUITheme.Center(border);

        StoreUITheme.SetTopLeft(closeRect, panelWidth - 60f, 12f, 46f, 46f);

        LayoutCart(panelWidth, panelHeight);
        LayoutCheckout(panelWidth, panelHeight);
        LayoutConfirmation(panelWidth, panelHeight);
    }

    void LayoutCart(float width, float height)
    {
        StoreUITheme.SetTopLeft(cartTitle.rectTransform, 28f, 18f, width - 120f, 46f);
        StoreUITheme.SetTopLeft(cartSubtitle.rectTransform, 28f, 64f, width - 120f, 26f);

        float available = height - 112f - 20f;
        bool portrait = width < height * 1.15f && available >= 360f;

        float listX;
        float listY = 100f;
        float listWidth;
        float listHeight;
        float summaryX;
        float summaryY;
        float summaryWidth;
        float summaryHeight;

        if (portrait)
        {
            summaryHeight = Mathf.Clamp(available * 0.46f, 230f, 320f);
            listWidth = width - 52f;
            listHeight = Mathf.Max(90f, available - summaryHeight - 14f);
            listX = 26f;
            summaryX = 26f;
            summaryY = listY + listHeight + 14f;
            summaryWidth = width - 52f;
        }
        else
        {
            listWidth = (width - 52f) * 0.62f;
            listHeight = available;
            listX = 26f;
            summaryWidth = width - 52f - listWidth - 20f;
            summaryX = listX + listWidth + 20f;
            summaryY = listY;
            summaryHeight = available;
        }

        StoreUITheme.SetTopLeft(listArea, listX, listY, listWidth, listHeight);
        StoreUITheme.SetTopLeft(summaryArea, summaryX, summaryY, summaryWidth, summaryHeight);

        float innerWidth = Mathf.Max(1f, summaryWidth - 36f);
        float innerHeight = Mathf.Max(1f, summaryHeight - 36f);
        summaryInner.offsetMin = new Vector2(18f, 18f);
        summaryInner.offsetMax = new Vector2(-18f, -18f);
        LayoutSummary(innerWidth, innerHeight);
    }

    void LayoutSummary(float width, float height)
    {
        if (height < 210f)
        {
            // Short window: tighter summary that still leaves a tappable
            // checkout button. On very short landscape screens the line-item
            // breakdown is hidden so it cannot collide with the button.
            bool showBreakdown = height >= 150f;
            summaryCount.gameObject.SetActive(showBreakdown);
            subtotalCaption.gameObject.SetActive(showBreakdown);
            subtotalValue.gameObject.SetActive(showBreakdown);
            taxCaption.gameObject.SetActive(showBreakdown);
            taxValue.gameObject.SetActive(showBreakdown);
            summaryDividerBottom.gameObject.SetActive(showBreakdown);

            StoreUITheme.SetTopLeft(summaryTitle.rectTransform, 0f, 0f, width, 18f);

            if (showBreakdown)
            {
                StoreUITheme.SetTopLeft(summaryCount.rectTransform, 0f, 18f, width, 14f);
                StoreUITheme.SetTopLeft(summaryDividerTop, 0f, 35f, width, 1.5f);
                StoreUITheme.SetTopLeft(subtotalCaption.rectTransform, 0f, 40f, width * 0.55f, 18f);
                StoreUITheme.SetTopLeft(subtotalValue.rectTransform, width * 0.45f, 40f, width * 0.55f, 18f);
                StoreUITheme.SetTopLeft(taxCaption.rectTransform, 0f, 60f, width * 0.55f, 18f);
                StoreUITheme.SetTopLeft(taxValue.rectTransform, width * 0.45f, 60f, width * 0.55f, 18f);
                StoreUITheme.SetTopLeft(summaryDividerBottom, 0f, 82f, width, 1.5f);
                StoreUITheme.SetTopLeft(totalCaption.rectTransform, 0f, 88f, width * 0.4f, 30f);
                StoreUITheme.SetTopLeft(totalValue.rectTransform, width * 0.4f, 84f, width * 0.6f, 36f);
            }
            else
            {
                StoreUITheme.SetTopLeft(summaryDividerTop, 0f, 28f, width, 1.5f);
                StoreUITheme.SetTopLeft(totalCaption.rectTransform, 0f, 38f, width * 0.4f, 30f);
                StoreUITheme.SetTopLeft(totalValue.rectTransform, width * 0.4f, 34f, width * 0.6f, 36f);
            }

            summaryNote.gameObject.SetActive(false);
            secureNote.gameObject.SetActive(false);

            StoreUITheme.SetTopLeft(checkoutButton.GetComponent<RectTransform>(),
                0f, height - 48f, width, 46f);
            return;
        }

        // Taller summaries need the full breakdown again after rotation.
        summaryCount.gameObject.SetActive(true);
        subtotalCaption.gameObject.SetActive(true);
        subtotalValue.gameObject.SetActive(true);
        taxCaption.gameObject.SetActive(true);
        taxValue.gameObject.SetActive(true);
        summaryDividerBottom.gameObject.SetActive(true);

        StoreUITheme.SetTopLeft(summaryTitle.rectTransform, 0f, 0f, width, 22f);
        StoreUITheme.SetTopLeft(summaryCount.rectTransform, 0f, 22f, width, 18f);
        StoreUITheme.SetTopLeft(summaryDividerTop, 0f, 46f, width, 1.5f);
        StoreUITheme.SetTopLeft(subtotalCaption.rectTransform, 0f, 54f, width * 0.6f, 20f);
        StoreUITheme.SetTopLeft(subtotalValue.rectTransform, width * 0.4f, 54f, width * 0.6f, 20f);
        StoreUITheme.SetTopLeft(taxCaption.rectTransform, 0f, 78f, width * 0.6f, 20f);
        StoreUITheme.SetTopLeft(taxValue.rectTransform, width * 0.4f, 78f, width * 0.6f, 20f);
        StoreUITheme.SetTopLeft(summaryDividerBottom, 0f, 104f, width, 1.5f);
        StoreUITheme.SetTopLeft(totalCaption.rectTransform, 0f, 112f, width * 0.4f, 34f);
        StoreUITheme.SetTopLeft(totalValue.rectTransform, width * 0.4f, 108f, width * 0.6f, 40f);

        bool showNote = height >= 300f;
        summaryNote.gameObject.SetActive(showNote);
        if (showNote)
            StoreUITheme.SetTopLeft(summaryNote.rectTransform, 0f, 152f, width, 44f);

        float buttonTop = Mathf.Max(152f, height - 68f);
        StoreUITheme.SetTopLeft(checkoutButton.GetComponent<RectTransform>(), 0f, buttonTop, width, 50f);
        StoreUITheme.SetTopLeft(secureNote.rectTransform, 0f, height - 16f, width, 16f);
        secureNote.gameObject.SetActive(height >= 246f);
    }

    void LayoutCheckout(float width, float height)
    {
        if (checkoutScrollRoot != null)
            StoreUITheme.SetTopLeft(checkoutScrollRoot, 0f, 0f, width, height);

        float contentHeight = Mathf.Max(height, 608f);
        if (checkoutContent != null)
            checkoutContent.sizeDelta = new Vector2(0f, contentHeight);

        if (checkoutScroll != null)
            checkoutScroll.vertical = contentHeight > height + 0.5f;

        StoreUITheme.SetTopLeft(backToCart.GetComponent<RectTransform>(), 28f, 14f, 180f, 34f);
        StoreUITheme.SetTopLeft(checkoutTitle.rectTransform, 28f, 50f, width - 118f, 46f);
        StoreUITheme.SetTopLeft(checkoutSubtitle.rectTransform, 28f, 98f, width - 118f, 34f);

        float formWidth = Mathf.Min(560f, width - 56f);
        float formX = (width - formWidth) * 0.5f;
        float half = (formWidth - 16f) * 0.5f;

        StoreUITheme.SetTopLeft(checkoutNameLabel.rectTransform, formX, 142f, formWidth, 20f);
        StoreUITheme.SetTopLeft(checkoutName.GetComponent<RectTransform>(), formX, 164f, formWidth, 54f);

        StoreUITheme.SetTopLeft(checkoutCardLabel.rectTransform, formX, 232f, formWidth, 20f);
        StoreUITheme.SetTopLeft(checkoutCard.GetComponent<RectTransform>(), formX, 254f, formWidth, 54f);

        StoreUITheme.SetTopLeft(checkoutExpiryLabel.rectTransform, formX, 322f, half, 20f);
        StoreUITheme.SetTopLeft(checkoutExpiry.GetComponent<RectTransform>(), formX, 344f, half, 54f);

        StoreUITheme.SetTopLeft(checkoutCvvLabel.rectTransform, formX + half + 16f, 322f, half, 20f);
        StoreUITheme.SetTopLeft(checkoutCvv.GetComponent<RectTransform>(), formX + half + 16f, 344f, half, 54f);

        StoreUITheme.SetTopLeft(checkoutError.rectTransform, formX, 404f, formWidth, 46f);

        StoreUITheme.SetTopLeft(checkoutDueCaption.rectTransform, formX, 458f, formWidth * 0.5f, 36f);
        StoreUITheme.SetTopLeft(checkoutDueValue.rectTransform, formX + formWidth * 0.5f, 452f, formWidth * 0.5f, 42f);

        StoreUITheme.SetTopLeft(payButton.GetComponent<RectTransform>(), formX, 502f, formWidth, 58f);
        StoreUITheme.SetTopLeft(checkoutNote.rectTransform, formX, 570f, formWidth, 24f);
    }

    void LayoutConfirmation(float width, float height)
    {
        if (confirmationBadge == null) return;

        float textWidth = Mathf.Max(200f, width - 48f);
        float badgeSize = height < 430f ? 72f : 92f;
        float innerSize = badgeSize - 16f;

        confirmationBadgeRing.sizeDelta = new Vector2(badgeSize, badgeSize);
        confirmationBadge.sizeDelta = new Vector2(innerSize, innerSize);

        // Centre the whole stack and let it tighten on short screens instead
        // of clipping the continue button.
        bool tight = height < 400f;
        confirmationEmail.gameObject.SetActive(!tight);
        confirmationMeta.gameObject.SetActive(!tight);

        float gap = height < 470f ? 6f : 10f;
        float total = badgeSize + gap + 42f + 4f + 30f + gap + 34f;
        if (!tight) total += gap + 24f + gap + 24f;
        total += gap + 14f + 54f;
        float top = Mathf.Min(height * 0.5f - 14f, total * 0.5f);

        float y = top - badgeSize * 0.5f;
        confirmationBadgeRing.anchoredPosition = new Vector2(0f, y);
        confirmationBadge.anchoredPosition = new Vector2(0f, y);
        y -= badgeSize * 0.5f + gap;

        CenterAt(confirmationTitle.rectTransform, y - 21f, textWidth, 42f);
        y -= 42f + 4f;

        CenterAt(confirmationOrder.rectTransform, y - 15f, textWidth, 30f);
        y -= 30f + gap;

        CenterAt(confirmationGreeting.rectTransform, y - 17f, textWidth, 34f);
        y -= 34f + gap;

        if (!tight)
        {
            CenterAt(confirmationEmail.rectTransform, y - 12f, textWidth, 24f);
            y -= 24f + gap;

            CenterAt(confirmationMeta.rectTransform, y - 12f, textWidth, 24f);
            y -= 24f;
        }

        y -= 14f;
        CenterAt(confirmationContinue.GetComponent<RectTransform>(), y - 27f, Mathf.Min(360f, textWidth), 54f);
    }

    // --------------------------------------------------------------- refresh

    void OnCartChanged()
    {
        if (Root == null || !Root.gameObject.activeSelf) return;

        if (step == Step.Cart)
            Refresh();
        else if (step == Step.Checkout && StoreCart.IsEmpty)
            SetStep(Step.Cart);
    }

    void Refresh()
    {
        int count = StoreCart.Count;
        cartSubtitle.text = count == 1
            ? "1 ITEM RESERVED FOR 15 MINUTES"
            : count + " ITEMS RESERVED FOR 15 MINUTES";

        summaryCount.text = count == 1 ? "1 ITEM" : count + " ITEMS";
        subtotalValue.text = Money(StoreCart.Subtotal);
        taxValue.text = Money(StoreCart.Tax);
        totalValue.text = Money(StoreCart.Total);

        bool empty = count == 0;
        checkoutButton.interactable = !empty;

        if (empty)
        {
            checkoutLabel.text = "CART IS EMPTY";
        }
        else if (!StoreAccounts.IsSignedIn)
        {
            checkoutLabel.text = "SIGN IN TO CHECKOUT";
        }
        else
        {
            checkoutLabel.text = "CHECKOUT  \u00B7  " + Money(StoreCart.Total);
        }

        summaryNote.gameObject.SetActive(!empty && summaryInner.rect.height >= 300f);
        if (!empty)
        {
            summaryNote.text = StoreAccounts.IsSignedIn
                ? "SIGNED IN AS " + StoreAccounts.Email.ToUpperInvariant()
                : "YOUR CART IS SAVED ON THIS DEVICE.";
        }

        RebuildList();
    }

    void RebuildList()
    {
        for (int i = listContent.childCount - 1; i >= 0; i--)
        {
            var child = listContent.GetChild(i).gameObject;
            child.SetActive(false);
            Object.Destroy(child);
        }

        var items = StoreCart.Items;
        bool empty = items.Count == 0;

        scrollRoot.gameObject.SetActive(!empty);
        emptyRoot.gameObject.SetActive(empty);

        if (empty) return;

        for (int i = 0; i < items.Count; i++)
            BuildRow(items[i]);
    }

    void BuildRow(CartItem item)
    {
        // Rows stay readable at any width: the title owns the top-left, the
        // price sits top-right and quantity controls own the bottom-right.
        // Nothing overlaps even on a narrow phone panel.

        var row = StoreUITheme.MakeRect("Cart Item", listContent);
        var rowImage = row.gameObject.AddComponent<Image>();
        rowImage.sprite = VirtualStoreHUD.RoundedSprite;
        rowImage.type = Image.Type.Sliced;
        rowImage.color = StoreUITheme.Row;
        rowImage.raycastTarget = true;

        var layout = row.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = 104f;
        layout.minHeight = 104f;

        var accent = StoreUITheme.MakeRect("Accent", row);
        var accentImage = accent.gameObject.AddComponent<Image>();
        accentImage.color = new Color(item.accentR, item.accentG, item.accentB, 0.9f);
        accentImage.raycastTarget = false;
        accent.anchorMin = new Vector2(0f, 0f);
        accent.anchorMax = new Vector2(0f, 1f);
        accent.pivot = new Vector2(0f, 0.5f);
        accent.sizeDelta = new Vector2(4f, 0f);
        accent.anchoredPosition = Vector2.zero;

        var title = StoreUITheme.MakeText(row, "Title", item.title, 18,
            StoreUITheme.TextPrimary, TextAnchor.UpperLeft, FontStyle.Bold);
        title.resizeTextForBestFit = true;
        title.resizeTextMinSize = 13;
        title.resizeTextMaxSize = 20;
        title.rectTransform.anchorMin = new Vector2(0f, 1f);
        title.rectTransform.anchorMax = new Vector2(1f, 1f);
        title.rectTransform.pivot = new Vector2(0f, 1f);
        title.rectTransform.offsetMin = new Vector2(16f, -52f);
        title.rectTransform.offsetMax = new Vector2(-140f, -8f);

        var meta = StoreUITheme.MakeText(row, "Meta",
            item.genre + "   \u00B7   " + item.year + "   \u00B7   " + item.catalogue, 13,
            StoreUITheme.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
        meta.rectTransform.anchorMin = new Vector2(0f, 0f);
        meta.rectTransform.anchorMax = new Vector2(1f, 0f);
        meta.rectTransform.pivot = new Vector2(0f, 0f);
        meta.rectTransform.offsetMin = new Vector2(16f, 10f);
        meta.rectTransform.offsetMax = new Vector2(-140f, 32f);

        var price = StoreUITheme.MakeText(row, "Price",
            Money(item.LineTotal), 17, StoreUITheme.AccentSoft, TextAnchor.MiddleRight, FontStyle.Bold);
        price.rectTransform.anchorMin = new Vector2(1f, 1f);
        price.rectTransform.anchorMax = new Vector2(1f, 1f);
        price.rectTransform.pivot = new Vector2(1f, 1f);
        price.rectTransform.anchoredPosition = new Vector2(-14f, -10f);
        price.rectTransform.sizeDelta = new Vector2(126f, 34f);

        var controls = StoreUITheme.MakeRect("Quantity", row);
        controls.anchorMin = new Vector2(1f, 0f);
        controls.anchorMax = new Vector2(1f, 0f);
        controls.pivot = new Vector2(1f, 0f);
        controls.anchoredPosition = new Vector2(-12f, 10f);
        controls.sizeDelta = new Vector2(120f, 34f);

        string id = item.id;

        var minus = StoreUITheme.MakeButton(controls, "Minus", "-", 20,
            StoreUITheme.ButtonStyle.Ghost, out Text minusLabel);
        StyleControl(minus, minusLabel);
        PositionControl(minus.GetComponent<RectTransform>(), 0f, 28f);
        minus.interactable = item.quantity > 1;
        minus.onClick.AddListener(delegate { StoreCart.ChangeQuantity(id, -1); });

        var quantity = StoreUITheme.MakeText(controls, "Count", item.quantity.ToString(),
            16, StoreUITheme.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
        quantity.rectTransform.anchorMin = new Vector2(0f, 0f);
        quantity.rectTransform.anchorMax = new Vector2(0f, 0f);
        quantity.rectTransform.pivot = new Vector2(0.5f, 0f);
        quantity.rectTransform.anchoredPosition = new Vector2(43f, 2f);
        quantity.rectTransform.sizeDelta = new Vector2(24f, 30f);

        var plus = StoreUITheme.MakeButton(controls, "Plus", "+", 20,
            StoreUITheme.ButtonStyle.Ghost, out Text plusLabel);
        StyleControl(plus, plusLabel);
        PositionControl(plus.GetComponent<RectTransform>(), 58f, 28f);
        plus.interactable = item.quantity < StoreCart.MaxQuantity;
        plus.onClick.AddListener(delegate { StoreCart.ChangeQuantity(id, 1); });

        var remove = StoreUITheme.MakeButton(controls, "Remove", "\u00D7", 20,
            StoreUITheme.ButtonStyle.Ghost, out Text removeLabel);
        StyleControl(remove, removeLabel);
        PositionControl(remove.GetComponent<RectTransform>(), 88f, 28f);
        remove.onClick.AddListener(delegate { StoreCart.Remove(id); });
    }

    static void StyleControl(Button button, Text label)
    {
        if (label != null)
        {
            label.color = StoreUITheme.AccentSoft;
            label.fontStyle = FontStyle.Bold;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.rectTransform.offsetMin = new Vector2(2f, 0f);
            label.rectTransform.offsetMax = new Vector2(-2f, 0f);
        }

        var image = button.targetGraphic as Image;
        if (image != null) image.color = new Color(1f, 1f, 1f, 0.13f);
    }

    static void PositionControl(RectTransform rect, float x, float width)
    {
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        rect.anchoredPosition = new Vector2(x, 0f);
        rect.sizeDelta = new Vector2(width, 32f);
    }

    void SetStep(Step next)
    {
        if (next == Step.Checkout && !StoreAccounts.IsSignedIn)
        {
            owner.OnCartSignInRequested();
            return;
        }

        step = next;

        cartView.gameObject.SetActive(next == Step.Cart);
        checkoutView.gameObject.SetActive(next == Step.Checkout);
        confirmationView.gameObject.SetActive(next == Step.Confirmation);

        if (next == Step.Checkout)
        {
            if (checkoutScroll != null)
                checkoutScroll.verticalNormalizedPosition = 1f;
            PrepareCheckout();
        }
    }

    void PrepareCheckout()
    {
        processing = false;
        checkoutToken++;
        checkoutError.gameObject.SetActive(false);

        checkoutSubtitle.text = "A RECEIPT WILL BE SENT TO " + StoreAccounts.Email.ToUpperInvariant();
        checkoutDueValue.text = Money(StoreCart.Total);
        payLabel.text = "PAY " + Money(StoreCart.Total);
        payButton.interactable = true;

        checkoutCard.text = "";
        checkoutExpiry.text = "";
        checkoutCvv.text = "";
        if (string.IsNullOrEmpty(checkoutName.text))
            checkoutName.text = StoreAccounts.DisplayName;

        Layout(lastSize);
    }

    // ---------------------------------------------------------------- payment

    void OnCheckoutClicked()
    {
        if (StoreCart.IsEmpty) return;

        if (!StoreAccounts.IsSignedIn)
        {
            owner.OnCartSignInRequested();
            return;
        }

        SetStep(Step.Checkout);
    }

    void OnPayClicked()
    {
        if (processing) return;

        string error;
        if (!ValidatePayment(out error))
        {
            checkoutError.text = error;
            checkoutError.gameObject.SetActive(true);
            return;
        }

        checkoutError.gameObject.SetActive(false);
        processing = true;
        checkoutToken++;
        payButton.interactable = false;
        payLabel.text = "PROCESSING...";
        owner.StartCoroutine(ProcessOrder(checkoutToken));
    }

    IEnumerator ProcessOrder(int token)
    {
        yield return new WaitForSecondsRealtime(1.15f);

        if (!processing || token != checkoutToken || Root == null || !Root.gameObject.activeInHierarchy)
            yield break;

        var account = StoreAccounts.Current;
        if (account == null)
        {
            processing = false;
            SetStep(Step.Cart);
            yield break;
        }

        var order = StoreOrders.Place(account);

        // Set the step first: clearing the cart raises Changed, and the cart
        // view must not try to rebuild itself during confirmation.
        step = Step.Confirmation;
        StoreCart.Clear();
        processing = false;
        ShowConfirmation(order);
    }

    bool ValidatePayment(out string error)
    {
        string name = checkoutName.text.Trim();
        if (name.Length < 2)
        {
            error = "ENTER THE NAME PRINTED ON THE CARD.";
            return false;
        }

        string digits = OnlyDigits(checkoutCard.text);
        if (digits.Length < 13 || digits.Length > 19 || !PassesLuhn(digits))
        {
            error = "ENTER A VALID CARD NUMBER.";
            return false;
        }

        int month;
        int year;
        if (!TryParseExpiry(checkoutExpiry.text, out month, out year))
        {
            error = "ENTER THE EXPIRY AS MM/YY.";
            return false;
        }

        var now = System.DateTime.UtcNow;
        if (year < now.Year || (year == now.Year && month < now.Month))
        {
            error = "THAT CARD HAS EXPIRED.";
            return false;
        }

        string cvv = OnlyDigits(checkoutCvv.text);
        if (cvv.Length < 3 || cvv.Length > 4)
        {
            error = "ENTER THE 3 OR 4 DIGIT CVV.";
            return false;
        }

        error = null;
        return true;
    }

    void ShowConfirmation(StoreOrder order)
    {
        SetStep(Step.Confirmation);

        string firstName = "";
        if (!string.IsNullOrEmpty(order.displayName))
        {
            firstName = order.displayName.Split(' ')[0];
        }

        confirmationTitle.text = "ORDER CONFIRMED";
        confirmationOrder.text = order.number;
        confirmationGreeting.text = string.IsNullOrEmpty(firstName)
            ? "THANK YOU."
            : "THANK YOU, " + firstName.ToUpperInvariant() + ".";
        confirmationEmail.text = "A RECEIPT WAS SENT TO " + order.email.ToUpperInvariant();
        confirmationMeta.text = (order.itemCount == 1 ? "1 ITEM" : order.itemCount + " ITEMS") +
                                "   \u00B7   " + Money(order.total);
    }

    static bool TryParseExpiry(string text, out int month, out int year)
    {
        month = 0;
        year = 0;

        string value = (text ?? "").Trim().Replace(" ", "");
        int slash = value.IndexOf('/');
        string monthPart;
        string yearPart;

        if (slash >= 0)
        {
            monthPart = value.Substring(0, slash);
            yearPart = value.Substring(slash + 1);
        }
        else if (value.Length == 4)
        {
            monthPart = value.Substring(0, 2);
            yearPart = value.Substring(2, 2);
        }
        else
        {
            return false;
        }

        if (!int.TryParse(monthPart, NumberStyles.Integer, CultureInfo.InvariantCulture, out month) ||
            !int.TryParse(yearPart, NumberStyles.Integer, CultureInfo.InvariantCulture, out year))
            return false;

        if (month < 1 || month > 12) return false;
        if (year < 100) year += 2000;
        return year >= 2000 && year <= 2100;
    }

    static string OnlyDigits(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var builder = new System.Text.StringBuilder(text.Length);

        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] >= '0' && text[i] <= '9')
                builder.Append(text[i]);
        }

        return builder.ToString();
    }

    static bool PassesLuhn(string digits)
    {
        int sum = 0;
        bool doubleDigit = false;

        for (int i = digits.Length - 1; i >= 0; i--)
        {
            int digit = digits[i] - '0';
            if (doubleDigit)
            {
                digit *= 2;
                if (digit > 9) digit -= 9;
            }

            sum += digit;
            doubleDigit = !doubleDigit;
        }

        return sum % 10 == 0;
    }

    static string Money(float value)
    {
        return "$" + value.ToString("0.00", CultureInfo.InvariantCulture);
    }

    // ------------------------------------------------------------------ build

    void Build(Transform parent)
    {
        Root = StoreUITheme.MakeRect("CartPanel", parent);
        StoreUITheme.Stretch(Root);

        border = StoreUITheme.MakeRect("Border", Root);
        var borderImage = border.gameObject.AddComponent<Image>();
        borderImage.sprite = VirtualStoreHUD.RoundedSprite;
        borderImage.type = Image.Type.Sliced;
        borderImage.color = new Color(1f, 0.72f, 0.36f, 0.18f);
        borderImage.raycastTarget = false;

        panel = StoreUITheme.MakeRect("Panel", Root);
        var panelImage = panel.gameObject.AddComponent<Image>();
        panelImage.sprite = VirtualStoreHUD.RoundedSprite;
        panelImage.type = Image.Type.Sliced;
        panelImage.color = StoreUITheme.Panel;
        panelImage.raycastTarget = true;

        var accent = StoreUITheme.MakeImage(panel, "AccentBar",
            new Color(1f, 0.78f, 0.35f, 0.9f));
        accent.type = Image.Type.Simple;
        accent.sprite = null;
        accent.rectTransform.anchorMin = new Vector2(0f, 1f);
        accent.rectTransform.anchorMax = new Vector2(1f, 1f);
        accent.rectTransform.pivot = new Vector2(0.5f, 1f);
        accent.rectTransform.offsetMin = new Vector2(26f, -4f);
        accent.rectTransform.offsetMax = new Vector2(-26f, 0f);

        BuildClose();

        cartView = StoreUITheme.MakeRect("CartView", panel);
        StoreUITheme.Stretch(cartView);
        BuildCartView();

        checkoutView = StoreUITheme.MakeRect("CheckoutView", panel);
        StoreUITheme.Stretch(checkoutView);
        BuildCheckoutView();

        confirmationView = StoreUITheme.MakeRect("ConfirmationView", panel);
        StoreUITheme.Stretch(confirmationView);
        BuildConfirmationView();

        // The checkout scroll surface covers the panel, so bring the close
        // button back to the top of the draw and raycast order.
        closeRect.SetAsLastSibling();
    }

    void BuildClose()
    {
        closeRect = StoreUITheme.MakeRect("Close", panel);
        var background = closeRect.gameObject.AddComponent<Image>();
        background.sprite = VirtualStoreHUD.CircleSprite;
        background.color = new Color(1f, 1f, 1f, 0.10f);

        var button = closeRect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.85f, 0.6f, 1f);
        colors.pressedColor = new Color(1f, 0.7f, 0.4f, 1f);
        button.colors = colors;
        button.onClick.AddListener(owner.OnCartClosed);

        var glyph = StoreUITheme.MakeText(closeRect, "Glyph", "\u00D7", 34,
            new Color(1f, 0.88f, 0.68f, 0.95f), TextAnchor.MiddleCenter, FontStyle.Bold);
        StoreUITheme.Stretch(glyph.rectTransform);
        glyph.rectTransform.offsetMin = new Vector2(0f, 2f);
        glyph.rectTransform.offsetMax = Vector2.zero;
    }

    void BuildCartView()
    {
        cartTitle = StoreUITheme.MakeText(cartView, "Title", "YOUR CART", 30,
            StoreUITheme.TextPrimary, TextAnchor.UpperLeft, FontStyle.Bold);
        cartSubtitle = StoreUITheme.MakeText(cartView, "Subtitle", "", 13,
            StoreUITheme.TextFaint, TextAnchor.UpperLeft, FontStyle.Bold);

        listArea = StoreUITheme.MakeRect("List", cartView);
        BuildCartList();

        summaryArea = StoreUITheme.MakeRect("Summary", cartView);
        var summaryImage = summaryArea.gameObject.AddComponent<Image>();
        summaryImage.sprite = VirtualStoreHUD.RoundedSprite;
        summaryImage.type = Image.Type.Sliced;
        summaryImage.color = new Color(1f, 1f, 1f, 0.035f);
        summaryImage.raycastTarget = false;

        summaryInner = StoreUITheme.MakeRect("Inner", summaryArea);
        StoreUITheme.Stretch(summaryInner);
        summaryInner.offsetMin = new Vector2(18f, 18f);
        summaryInner.offsetMax = new Vector2(-18f, -18f);

        summaryTitle = StoreUITheme.MakeText(summaryInner, "Title", "ORDER SUMMARY", 16,
            StoreUITheme.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
        summaryCount = StoreUITheme.MakeText(summaryInner, "Count", "0 ITEMS", 13,
            StoreUITheme.TextFaint, TextAnchor.MiddleLeft, FontStyle.Bold);

        summaryDividerTop = StoreUITheme.MakeRect("DividerTop", summaryInner);
        var dividerTopImage = summaryDividerTop.gameObject.AddComponent<Image>();
        dividerTopImage.color = new Color(1f, 1f, 1f, 0.12f);
        dividerTopImage.raycastTarget = false;

        subtotalCaption = StoreUITheme.MakeText(summaryInner, "SubtotalLabel", "SUBTOTAL", 14,
            StoreUITheme.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
        subtotalValue = StoreUITheme.MakeText(summaryInner, "SubtotalValue", "$0.00", 16,
            StoreUITheme.TextPrimary, TextAnchor.MiddleRight, FontStyle.Bold);
        taxCaption = StoreUITheme.MakeText(summaryInner, "TaxLabel", "TAX (8.25%)", 14,
            StoreUITheme.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
        taxValue = StoreUITheme.MakeText(summaryInner, "TaxValue", "$0.00", 16,
            StoreUITheme.TextPrimary, TextAnchor.MiddleRight, FontStyle.Bold);

        summaryDividerBottom = StoreUITheme.MakeRect("DividerBottom", summaryInner);
        var dividerBottomImage = summaryDividerBottom.gameObject.AddComponent<Image>();
        dividerBottomImage.color = new Color(1f, 1f, 1f, 0.12f);
        dividerBottomImage.raycastTarget = false;

        totalCaption = StoreUITheme.MakeText(summaryInner, "TotalLabel", "TOTAL", 15,
            StoreUITheme.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
        totalValue = StoreUITheme.MakeText(summaryInner, "TotalValue", "$0.00", 30,
            StoreUITheme.AccentSoft, TextAnchor.MiddleRight, FontStyle.Bold);

        summaryNote = StoreUITheme.MakeText(summaryInner, "Note", "", 12,
            StoreUITheme.TextFaint, TextAnchor.UpperLeft, FontStyle.Bold);

        checkoutButton = StoreUITheme.MakeButton(summaryInner, "Checkout", "CHECKOUT", 16,
            StoreUITheme.ButtonStyle.Accent, out checkoutLabel);
        checkoutButton.onClick.AddListener(OnCheckoutClicked);

        secureNote = StoreUITheme.MakeText(summaryInner, "Secure", "DEMO CHECKOUT  \u00B7  NO PAYMENT IS TAKEN", 11,
            StoreUITheme.TextFaint, TextAnchor.MiddleCenter, FontStyle.Bold);
    }

    void BuildCartList()
    {
        scrollRoot = StoreUITheme.MakeRect("Scroll", listArea);
        StoreUITheme.Stretch(scrollRoot);

        var scrollBackground = scrollRoot.gameObject.AddComponent<Image>();
        scrollBackground.color = new Color(0f, 0f, 0f, 0.001f);
        scrollBackground.raycastTarget = true;

        scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.inertia = true;
        scroll.decelerationRate = 0.12f;
        scroll.scrollSensitivity = 30f;

        var viewport = StoreUITheme.MakeRect("Viewport", scrollRoot);
        StoreUITheme.Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();

        listContent = StoreUITheme.MakeRect("Content", viewport);
        listContent.anchorMin = new Vector2(0f, 1f);
        listContent.anchorMax = new Vector2(1f, 1f);
        listContent.pivot = new Vector2(0.5f, 1f);
        listContent.anchoredPosition = Vector2.zero;
        listContent.sizeDelta = Vector2.zero;

        var layout = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.spacing = 8f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var fitter = listContent.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewport;
        scroll.content = listContent;

        emptyRoot = StoreUITheme.MakeRect("Empty", listArea);
        StoreUITheme.Stretch(emptyRoot);

        var emptyTitle = StoreUITheme.MakeText(emptyRoot, "Title", "YOUR CART IS EMPTY", 22,
            StoreUITheme.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
        emptyTitle.resizeTextForBestFit = true;
        emptyTitle.resizeTextMinSize = 15;
        emptyTitle.resizeTextMaxSize = 24;
        emptyTitle.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        emptyTitle.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        emptyTitle.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        emptyTitle.rectTransform.anchoredPosition = new Vector2(0f, 18f);
        emptyTitle.rectTransform.sizeDelta = new Vector2(-40f, 32f);

        var emptyHint = StoreUITheme.MakeText(emptyRoot, "Hint",
            "TAP A CASE IN THE AISLE TO INSPECT IT,\nTHEN ADD IT TO YOUR CART.", 14,
            StoreUITheme.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold);
        emptyHint.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        emptyHint.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        emptyHint.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        emptyHint.rectTransform.anchoredPosition = new Vector2(0f, -34f);
        emptyHint.rectTransform.sizeDelta = new Vector2(-40f, 56f);
    }

    void BuildCheckoutView()
    {
        checkoutScrollRoot = StoreUITheme.MakeRect("Scroll", checkoutView);
        StoreUITheme.Stretch(checkoutScrollRoot);

        var scrollHit = checkoutScrollRoot.gameObject.AddComponent<Image>();
        scrollHit.color = new Color(0f, 0f, 0f, 0.001f);
        scrollHit.raycastTarget = true;

        checkoutScroll = checkoutScrollRoot.gameObject.AddComponent<ScrollRect>();
        checkoutScroll.horizontal = false;
        checkoutScroll.vertical = true;
        checkoutScroll.movementType = ScrollRect.MovementType.Clamped;
        checkoutScroll.inertia = true;
        checkoutScroll.decelerationRate = 0.12f;
        checkoutScroll.scrollSensitivity = 30f;

        var viewport = StoreUITheme.MakeRect("Viewport", checkoutScrollRoot);
        StoreUITheme.Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();

        checkoutContent = StoreUITheme.MakeRect("Content", viewport);
        checkoutContent.anchorMin = new Vector2(0f, 1f);
        checkoutContent.anchorMax = new Vector2(1f, 1f);
        checkoutContent.pivot = new Vector2(0.5f, 1f);
        checkoutContent.anchoredPosition = Vector2.zero;
        checkoutContent.sizeDelta = new Vector2(0f, 608f);

        checkoutScroll.viewport = viewport;
        checkoutScroll.content = checkoutContent;

        backToCart = StoreUITheme.MakeButton(checkoutContent, "Back", "BACK TO CART", 13,
            StoreUITheme.ButtonStyle.Link, out _);
        backToCart.onClick.AddListener(delegate { SetStep(Step.Cart); });

        checkoutTitle = StoreUITheme.MakeText(checkoutContent, "Title", "CHECKOUT", 32,
            StoreUITheme.TextPrimary, TextAnchor.UpperLeft, FontStyle.Bold);
        checkoutSubtitle = StoreUITheme.MakeText(checkoutContent, "Subtitle", "", 13,
            StoreUITheme.TextFaint, TextAnchor.UpperLeft, FontStyle.Bold);

        checkoutNameLabel = MakeCheckoutLabel("NameLabel", "NAME ON CARD");
        checkoutName = StoreUITheme.MakeInput(checkoutContent, "Name", "As printed on the card", false, 40);
        checkoutName.onEndEdit.AddListener(delegate { if (EnterPressed()) OnPayClicked(); });

        checkoutCardLabel = MakeCheckoutLabel("CardLabel", "CARD NUMBER");
        checkoutCard = StoreUITheme.MakeInput(checkoutContent, "Card", "0000 0000 0000 0000", false, 23);
        checkoutCard.contentType = InputField.ContentType.IntegerNumber;

        checkoutExpiryLabel = MakeCheckoutLabel("ExpiryLabel", "EXPIRY");
        checkoutExpiry = StoreUITheme.MakeInput(checkoutContent, "Expiry", "MM/YY", false, 5);

        checkoutCvvLabel = MakeCheckoutLabel("CvvLabel", "CVV");
        checkoutCvv = StoreUITheme.MakeInput(checkoutContent, "Cvv", "123", true, 4);
        checkoutCvv.contentType = InputField.ContentType.IntegerNumber;

        checkoutError = StoreUITheme.MakeText(checkoutContent, "Error", "", 14,
            StoreUITheme.Danger, TextAnchor.MiddleLeft, FontStyle.Bold);
        checkoutError.gameObject.SetActive(false);

        checkoutDueCaption = StoreUITheme.MakeText(checkoutContent, "DueLabel", "TOTAL DUE", 14,
            StoreUITheme.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
        checkoutDueValue = StoreUITheme.MakeText(checkoutContent, "DueValue", "$0.00", 28,
            StoreUITheme.AccentSoft, TextAnchor.MiddleRight, FontStyle.Bold);

        payButton = StoreUITheme.MakeButton(checkoutContent, "Pay", "PAY", 17,
            StoreUITheme.ButtonStyle.Accent, out payLabel);
        payButton.onClick.AddListener(OnPayClicked);

        checkoutNote = StoreUITheme.MakeText(checkoutContent, "Note",
            "DEMO CHECKOUT  \u00B7  CARD DETAILS ARE NEVER STORED", 11,
            StoreUITheme.TextFaint, TextAnchor.MiddleCenter, FontStyle.Bold);
    }

    Text MakeCheckoutLabel(string name, string content)
    {
        return StoreUITheme.MakeText(checkoutContent, name, content, 12,
            StoreUITheme.TextFaint, TextAnchor.MiddleLeft, FontStyle.Bold);
    }

    void BuildConfirmationView()
    {
        confirmationBadgeRing = StoreUITheme.MakeRect("BadgeRing", confirmationView);
        StoreUITheme.Center(confirmationBadgeRing);
        var ring = confirmationBadgeRing.gameObject.AddComponent<Image>();
        ring.sprite = VirtualStoreHUD.RingSprite;
        ring.color = new Color(1f, 0.78f, 0.35f, 0.8f);
        ring.raycastTarget = false;

        confirmationBadge = StoreUITheme.MakeRect("Badge", confirmationView);
        StoreUITheme.Center(confirmationBadge);
        var badgeImage = confirmationBadge.gameObject.AddComponent<Image>();
        badgeImage.sprite = VirtualStoreHUD.CircleSprite;
        badgeImage.color = new Color(1f, 0.78f, 0.35f, 0.20f);
        badgeImage.raycastTarget = false;

        var initials = StoreUITheme.MakeText(confirmationBadge, "Initials", "CS", 26,
            StoreUITheme.AccentSoft, TextAnchor.MiddleCenter, FontStyle.Bold);
        StoreUITheme.Stretch(initials.rectTransform);

        confirmationTitle = StoreUITheme.MakeText(confirmationView, "Title", "ORDER CONFIRMED", 30,
            StoreUITheme.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
        confirmationTitle.resizeTextForBestFit = true;
        confirmationTitle.resizeTextMinSize = 18;
        confirmationTitle.resizeTextMaxSize = 34;

        confirmationOrder = StoreUITheme.MakeText(confirmationView, "OrderNumber", "", 16,
            StoreUITheme.AccentSoft, TextAnchor.MiddleCenter, FontStyle.Bold);

        confirmationGreeting = StoreUITheme.MakeText(confirmationView, "Greeting", "", 20,
            StoreUITheme.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
        confirmationGreeting.resizeTextForBestFit = true;
        confirmationGreeting.resizeTextMinSize = 13;
        confirmationGreeting.resizeTextMaxSize = 23;

        confirmationEmail = StoreUITheme.MakeText(confirmationView, "Email", "", 12,
            StoreUITheme.TextMuted, TextAnchor.MiddleCenter, FontStyle.Bold);
        confirmationEmail.resizeTextForBestFit = true;
        confirmationEmail.resizeTextMinSize = 10;
        confirmationEmail.resizeTextMaxSize = 15;

        confirmationMeta = StoreUITheme.MakeText(confirmationView, "Meta", "", 13,
            StoreUITheme.TextFaint, TextAnchor.MiddleCenter, FontStyle.Bold);

        confirmationContinue = StoreUITheme.MakeButton(confirmationView, "Continue", "CONTINUE SHOPPING", 16,
            StoreUITheme.ButtonStyle.Accent, out _);
        confirmationContinue.onClick.AddListener(owner.OnCartContinueShopping);
    }

    static void CenterAt(RectTransform rect, float y, float width, float height)
    {
        StoreUITheme.Center(rect);
        rect.anchoredPosition = new Vector2(0f, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    static bool EnterPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return UnityEngine.InputSystem.Keyboard.current != null &&
               UnityEngine.InputSystem.Keyboard.current.enterKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
    }
}
