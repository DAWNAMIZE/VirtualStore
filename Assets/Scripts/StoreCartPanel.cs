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

        bool portrait = canvasSize.x < canvasSize.y * 1.15f;
        float panelWidth = portrait
            ? Mathf.Min(canvasSize.x - 32f, 900f)
            : Mathf.Min(canvasSize.x - 56f, 1120f);
        float panelHeight = portrait
            ? Mathf.Min(canvasSize.y - 40f, 1200f)
            : Mathf.Min(canvasSize.y - 56f, 660f);

        panel.sizeDelta = new Vector2(panelWidth, panelHeight);
        border.sizeDelta = new Vector2(panelWidth + 6f, panelHeight + 6f);
        StoreUITheme.Center(panel);
        StoreUITheme.Center(border);

        StoreUITheme.SetTopLeft(closeRect, panelWidth - 58f, 14f, 42f, 42f);

        LayoutCart(panelWidth, panelHeight);
        LayoutCheckout(panelWidth, panelHeight);
        LayoutConfirmation(panelWidth, panelHeight);
    }

    void LayoutCart(float width, float height)
    {
        StoreUITheme.SetTopLeft(cartTitle.rectTransform, 30f, 24f, width - 120f, 36f);
        StoreUITheme.SetTopLeft(cartSubtitle.rectTransform, 30f, 62f, width - 120f, 22f);

        float available = height - 100f - 28f;
        bool portrait = width < height * 1.15f;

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
            summaryHeight = Mathf.Clamp(available * 0.45f, 260f, 300f);
            listWidth = width - 60f;
            listHeight = Mathf.Max(120f, available - summaryHeight - 20f);
            listX = 30f;
            summaryX = 30f;
            summaryY = listY + listHeight + 20f;
            summaryWidth = width - 60f;
        }
        else
        {
            listWidth = (width - 60f) * 0.62f;
            listHeight = available;
            listX = 30f;
            summaryWidth = width - 60f - listWidth - 22f;
            summaryX = listX + listWidth + 22f;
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
        StoreUITheme.SetTopLeft(summaryTitle.rectTransform, 0f, 0f, width, 20f);
        StoreUITheme.SetTopLeft(summaryCount.rectTransform, 0f, 20f, width, 16f);
        StoreUITheme.SetTopLeft(summaryDividerTop, 0f, 42f, width, 1.5f);
        StoreUITheme.SetTopLeft(subtotalCaption.rectTransform, 0f, 50f, width * 0.6f, 20f);
        StoreUITheme.SetTopLeft(subtotalValue.rectTransform, width * 0.4f, 50f, width * 0.6f, 20f);
        StoreUITheme.SetTopLeft(taxCaption.rectTransform, 0f, 74f, width * 0.6f, 20f);
        StoreUITheme.SetTopLeft(taxValue.rectTransform, width * 0.4f, 74f, width * 0.6f, 20f);
        StoreUITheme.SetTopLeft(summaryDividerBottom, 0f, 100f, width, 1.5f);
        StoreUITheme.SetTopLeft(totalCaption.rectTransform, 0f, 108f, width * 0.4f, 32f);
        StoreUITheme.SetTopLeft(totalValue.rectTransform, width * 0.4f, 104f, width * 0.6f, 38f);

        bool showNote = height >= 252f;
        summaryNote.gameObject.SetActive(showNote);
        if (showNote)
            StoreUITheme.SetTopLeft(summaryNote.rectTransform, 0f, 146f, width, 34f);

        float buttonTop = Mathf.Max(146f, height - 64f);
        StoreUITheme.SetTopLeft(checkoutButton.GetComponent<RectTransform>(), 0f, buttonTop, width, 46f);
        StoreUITheme.SetTopLeft(secureNote.rectTransform, 0f, height - 15f, width, 15f);
    }

    void LayoutCheckout(float width, float height)
    {
        StoreUITheme.SetTopLeft(backToCart.GetComponent<RectTransform>(), 30f, 18f, 150f, 28f);
        StoreUITheme.SetTopLeft(checkoutTitle.rectTransform, 30f, 50f, width - 120f, 36f);
        StoreUITheme.SetTopLeft(checkoutSubtitle.rectTransform, 30f, 88f, width - 120f, 22f);

        float formWidth = Mathf.Min(560f, width - 68f);
        float formX = (width - formWidth) * 0.5f;
        float half = (formWidth - 16f) * 0.5f;

        StoreUITheme.SetTopLeft(checkoutNameLabel.rectTransform, formX, 126f, formWidth, 16f);
        StoreUITheme.SetTopLeft(checkoutName.GetComponent<RectTransform>(), formX, 144f, formWidth, 46f);

        StoreUITheme.SetTopLeft(checkoutCardLabel.rectTransform, formX, 202f, formWidth, 16f);
        StoreUITheme.SetTopLeft(checkoutCard.GetComponent<RectTransform>(), formX, 220f, formWidth, 46f);

        StoreUITheme.SetTopLeft(checkoutExpiryLabel.rectTransform, formX, 278f, half, 16f);
        StoreUITheme.SetTopLeft(checkoutExpiry.GetComponent<RectTransform>(), formX, 296f, half, 46f);

        StoreUITheme.SetTopLeft(checkoutCvvLabel.rectTransform, formX + half + 16f, 278f, half, 16f);
        StoreUITheme.SetTopLeft(checkoutCvv.GetComponent<RectTransform>(), formX + half + 16f, 296f, half, 46f);

        StoreUITheme.SetTopLeft(checkoutError.rectTransform, formX, 352f, formWidth, 38f);

        StoreUITheme.SetTopLeft(checkoutDueCaption.rectTransform, formX, 400f, formWidth * 0.5f, 30f);
        StoreUITheme.SetTopLeft(checkoutDueValue.rectTransform, formX + formWidth * 0.5f, 396f, formWidth * 0.5f, 38f);

        StoreUITheme.SetTopLeft(payButton.GetComponent<RectTransform>(), formX, 442f, formWidth, 50f);
        StoreUITheme.SetTopLeft(checkoutNote.rectTransform, formX, 500f, formWidth, 18f);
    }

    void LayoutConfirmation(float width, float height)
    {
        // Confirmation elements are centre-anchored and do not depend on panel
        // size, so there is nothing to reposition here.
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

        summaryNote.gameObject.SetActive(!empty && summaryInner.rect.height >= 252f);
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
        var row = StoreUITheme.MakeRect("Cart Item", listContent);
        var rowImage = row.gameObject.AddComponent<Image>();
        rowImage.sprite = VirtualStoreHUD.RoundedSprite;
        rowImage.type = Image.Type.Sliced;
        rowImage.color = StoreUITheme.Row;
        rowImage.raycastTarget = true;

        var layout = row.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = 84f;
        layout.minHeight = 84f;

        var accent = StoreUITheme.MakeRect("Accent", row);
        var accentImage = accent.gameObject.AddComponent<Image>();
        accentImage.color = new Color(item.accentR, item.accentG, item.accentB, 0.85f);
        accentImage.raycastTarget = false;
        accent.anchorMin = new Vector2(0f, 0f);
        accent.anchorMax = new Vector2(0f, 1f);
        accent.pivot = new Vector2(0f, 0.5f);
        accent.sizeDelta = new Vector2(4f, 0f);
        accent.anchoredPosition = Vector2.zero;

        var title = StoreUITheme.MakeText(row, "Title", item.title, 17,
            StoreUITheme.TextPrimary, TextAnchor.UpperLeft, FontStyle.Bold);
        title.rectTransform.anchorMin = new Vector2(0f, 1f);
        title.rectTransform.anchorMax = new Vector2(1f, 1f);
        title.rectTransform.pivot = new Vector2(0f, 1f);
        title.rectTransform.offsetMin = new Vector2(18f, -46f);
        title.rectTransform.offsetMax = new Vector2(-258f, -9f);

        var meta = StoreUITheme.MakeText(row, "Meta",
            item.genre + "   \u00B7   " + item.year + "   \u00B7   " + item.catalogue, 11,
            StoreUITheme.TextMuted, TextAnchor.MiddleLeft, FontStyle.Normal);
        meta.rectTransform.anchorMin = new Vector2(0f, 0f);
        meta.rectTransform.anchorMax = new Vector2(1f, 0f);
        meta.rectTransform.pivot = new Vector2(0f, 0f);
        meta.rectTransform.offsetMin = new Vector2(18f, 8f);
        meta.rectTransform.offsetMax = new Vector2(-258f, 28f);

        var price = StoreUITheme.MakeText(row, "Price",
            Money(item.LineTotal), 15, StoreUITheme.AccentSoft, TextAnchor.MiddleRight, FontStyle.Bold);
        price.rectTransform.anchorMin = new Vector2(1f, 0.5f);
        price.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        price.rectTransform.pivot = new Vector2(1f, 0.5f);
        price.rectTransform.anchoredPosition = new Vector2(-156f, 0f);
        price.rectTransform.sizeDelta = new Vector2(96f, 30f);

        var controls = StoreUITheme.MakeRect("Quantity", row);
        controls.anchorMin = new Vector2(1f, 0.5f);
        controls.anchorMax = new Vector2(1f, 0.5f);
        controls.pivot = new Vector2(1f, 0.5f);
        controls.anchoredPosition = new Vector2(-12f, 0f);
        controls.sizeDelta = new Vector2(136f, 34f);

        string id = item.id;

        var minus = StoreUITheme.MakeButton(controls, "Minus", "-", 18,
            StoreUITheme.ButtonStyle.Ghost, out Text minusLabel);
        StyleControl(minus, minusLabel);
        PositionControl(minus.GetComponent<RectTransform>(), 0f);
        minus.interactable = item.quantity > 1;
        minus.onClick.AddListener(delegate { StoreCart.ChangeQuantity(id, -1); });

        var quantity = StoreUITheme.MakeText(controls, "Count", item.quantity.ToString(),
            15, StoreUITheme.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
        quantity.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        quantity.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        quantity.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        quantity.rectTransform.anchoredPosition = new Vector2(48f, 0f);
        quantity.rectTransform.sizeDelta = new Vector2(26f, 30f);

        var plus = StoreUITheme.MakeButton(controls, "Plus", "+", 18,
            StoreUITheme.ButtonStyle.Ghost, out Text plusLabel);
        StyleControl(plus, plusLabel);
        PositionControl(plus.GetComponent<RectTransform>(), 62f);
        plus.interactable = item.quantity < StoreCart.MaxQuantity;
        plus.onClick.AddListener(delegate { StoreCart.ChangeQuantity(id, 1); });

        var remove = StoreUITheme.MakeButton(controls, "Remove", "\u00D7", 18,
            StoreUITheme.ButtonStyle.Ghost, out Text removeLabel);
        StyleControl(remove, removeLabel);
        PositionControl(remove.GetComponent<RectTransform>(), 106f);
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
        }

        var image = button.targetGraphic as Image;
        if (image != null) image.color = new Color(1f, 1f, 1f, 0.13f);
    }

    static void PositionControl(RectTransform rect, float x)
    {
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(x, 0f);
        rect.sizeDelta = new Vector2(30f, 30f);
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

        if (next == Step.Checkout) PrepareCheckout();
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

        var glyph = StoreUITheme.MakeText(closeRect, "Glyph", "\u00D7", 30,
            new Color(1f, 0.88f, 0.68f, 0.95f), TextAnchor.MiddleCenter, FontStyle.Normal);
        StoreUITheme.Stretch(glyph.rectTransform);
        glyph.rectTransform.offsetMin = new Vector2(0f, 2f);
        glyph.rectTransform.offsetMax = Vector2.zero;
    }

    void BuildCartView()
    {
        cartTitle = StoreUITheme.MakeText(cartView, "Title", "YOUR CART", 30,
            StoreUITheme.TextPrimary, TextAnchor.UpperLeft, FontStyle.Bold);
        cartSubtitle = StoreUITheme.MakeText(cartView, "Subtitle", "", 11,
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

        summaryTitle = StoreUITheme.MakeText(summaryInner, "Title", "ORDER SUMMARY", 14,
            StoreUITheme.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold);
        summaryCount = StoreUITheme.MakeText(summaryInner, "Count", "0 ITEMS", 11,
            StoreUITheme.TextFaint, TextAnchor.MiddleLeft, FontStyle.Bold);

        summaryDividerTop = StoreUITheme.MakeRect("DividerTop", summaryInner);
        var dividerTopImage = summaryDividerTop.gameObject.AddComponent<Image>();
        dividerTopImage.color = new Color(1f, 1f, 1f, 0.12f);
        dividerTopImage.raycastTarget = false;

        subtotalCaption = StoreUITheme.MakeText(summaryInner, "SubtotalLabel", "SUBTOTAL", 12,
            StoreUITheme.TextMuted, TextAnchor.MiddleLeft, FontStyle.Normal);
        subtotalValue = StoreUITheme.MakeText(summaryInner, "SubtotalValue", "$0.00", 14,
            StoreUITheme.TextPrimary, TextAnchor.MiddleRight, FontStyle.Normal);
        taxCaption = StoreUITheme.MakeText(summaryInner, "TaxLabel", "TAX (8.25%)", 12,
            StoreUITheme.TextMuted, TextAnchor.MiddleLeft, FontStyle.Normal);
        taxValue = StoreUITheme.MakeText(summaryInner, "TaxValue", "$0.00", 14,
            StoreUITheme.TextPrimary, TextAnchor.MiddleRight, FontStyle.Normal);

        summaryDividerBottom = StoreUITheme.MakeRect("DividerBottom", summaryInner);
        var dividerBottomImage = summaryDividerBottom.gameObject.AddComponent<Image>();
        dividerBottomImage.color = new Color(1f, 1f, 1f, 0.12f);
        dividerBottomImage.raycastTarget = false;

        totalCaption = StoreUITheme.MakeText(summaryInner, "TotalLabel", "TOTAL", 13,
            StoreUITheme.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
        totalValue = StoreUITheme.MakeText(summaryInner, "TotalValue", "$0.00", 28,
            StoreUITheme.AccentSoft, TextAnchor.MiddleRight, FontStyle.Bold);

        summaryNote = StoreUITheme.MakeText(summaryInner, "Note", "", 10,
            StoreUITheme.TextFaint, TextAnchor.UpperLeft, FontStyle.Normal);

        checkoutButton = StoreUITheme.MakeButton(summaryInner, "Checkout", "CHECKOUT", 14,
            StoreUITheme.ButtonStyle.Accent, out checkoutLabel);
        checkoutButton.onClick.AddListener(OnCheckoutClicked);

        secureNote = StoreUITheme.MakeText(summaryInner, "Secure", "DEMO CHECKOUT  \u00B7  NO PAYMENT IS TAKEN", 9,
            StoreUITheme.TextFaint, TextAnchor.MiddleCenter, FontStyle.Normal);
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

        var emptyTitle = StoreUITheme.MakeText(emptyRoot, "Title", "YOUR CART IS EMPTY", 20,
            StoreUITheme.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
        emptyTitle.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        emptyTitle.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        emptyTitle.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        emptyTitle.rectTransform.anchoredPosition = new Vector2(0f, 18f);
        emptyTitle.rectTransform.sizeDelta = new Vector2(-40f, 32f);

        var emptyHint = StoreUITheme.MakeText(emptyRoot, "Hint",
            "HOLD A CASE IN THE AISLE TO INSPECT IT,\nTHEN ADD IT TO YOUR CART.", 12,
            StoreUITheme.TextMuted, TextAnchor.MiddleCenter, FontStyle.Normal);
        emptyHint.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        emptyHint.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        emptyHint.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        emptyHint.rectTransform.anchoredPosition = new Vector2(0f, -28f);
        emptyHint.rectTransform.sizeDelta = new Vector2(-40f, 44f);
    }

    void BuildCheckoutView()
    {
        backToCart = StoreUITheme.MakeButton(checkoutView, "Back", "BACK TO CART", 11,
            StoreUITheme.ButtonStyle.Link, out _);
        backToCart.onClick.AddListener(delegate { SetStep(Step.Cart); });

        checkoutTitle = StoreUITheme.MakeText(checkoutView, "Title", "CHECKOUT", 30,
            StoreUITheme.TextPrimary, TextAnchor.UpperLeft, FontStyle.Bold);
        checkoutSubtitle = StoreUITheme.MakeText(checkoutView, "Subtitle", "", 11,
            StoreUITheme.TextFaint, TextAnchor.UpperLeft, FontStyle.Bold);

        checkoutNameLabel = MakeCheckoutLabel("NameLabel", "NAME ON CARD");
        checkoutName = StoreUITheme.MakeInput(checkoutView, "Name", "As printed on the card", false, 40);
        checkoutName.onEndEdit.AddListener(delegate { if (EnterPressed()) OnPayClicked(); });

        checkoutCardLabel = MakeCheckoutLabel("CardLabel", "CARD NUMBER");
        checkoutCard = StoreUITheme.MakeInput(checkoutView, "Card", "0000 0000 0000 0000", false, 23);
        checkoutCard.contentType = InputField.ContentType.IntegerNumber;

        checkoutExpiryLabel = MakeCheckoutLabel("ExpiryLabel", "EXPIRY");
        checkoutExpiry = StoreUITheme.MakeInput(checkoutView, "Expiry", "MM/YY", false, 5);

        checkoutCvvLabel = MakeCheckoutLabel("CvvLabel", "CVV");
        checkoutCvv = StoreUITheme.MakeInput(checkoutView, "Cvv", "123", true, 4);
        checkoutCvv.contentType = InputField.ContentType.IntegerNumber;

        checkoutError = StoreUITheme.MakeText(checkoutView, "Error", "", 12,
            StoreUITheme.Danger, TextAnchor.MiddleLeft, FontStyle.Normal);
        checkoutError.gameObject.SetActive(false);

        checkoutDueCaption = StoreUITheme.MakeText(checkoutView, "DueLabel", "TOTAL DUE", 12,
            StoreUITheme.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
        checkoutDueValue = StoreUITheme.MakeText(checkoutView, "DueValue", "$0.00", 26,
            StoreUITheme.AccentSoft, TextAnchor.MiddleRight, FontStyle.Bold);

        payButton = StoreUITheme.MakeButton(checkoutView, "Pay", "PAY", 15,
            StoreUITheme.ButtonStyle.Accent, out payLabel);
        payButton.onClick.AddListener(OnPayClicked);

        checkoutNote = StoreUITheme.MakeText(checkoutView, "Note",
            "DEMO CHECKOUT  \u00B7  CARD DETAILS ARE NEVER STORED", 9,
            StoreUITheme.TextFaint, TextAnchor.MiddleCenter, FontStyle.Normal);
    }

    Text MakeCheckoutLabel(string name, string content)
    {
        return StoreUITheme.MakeText(checkoutView, name, content, 10,
            StoreUITheme.TextFaint, TextAnchor.MiddleLeft, FontStyle.Bold);
    }

    void BuildConfirmationView()
    {
        RectTransform badgeRing = StoreUITheme.MakeRect("BadgeRing", confirmationView);
        StoreUITheme.Center(badgeRing);
        badgeRing.anchoredPosition = new Vector2(0f, 138f);
        badgeRing.sizeDelta = new Vector2(92f, 92f);
        var ring = badgeRing.gameObject.AddComponent<Image>();
        ring.sprite = VirtualStoreHUD.RingSprite;
        ring.color = new Color(1f, 0.78f, 0.35f, 0.7f);
        ring.raycastTarget = false;

        RectTransform badge = StoreUITheme.MakeRect("Badge", confirmationView);
        StoreUITheme.Center(badge);
        badge.anchoredPosition = new Vector2(0f, 138f);
        badge.sizeDelta = new Vector2(76f, 76f);
        var badgeImage = badge.gameObject.AddComponent<Image>();
        badgeImage.sprite = VirtualStoreHUD.CircleSprite;
        badgeImage.color = new Color(1f, 0.78f, 0.35f, 0.16f);
        badgeImage.raycastTarget = false;

        var initials = StoreUITheme.MakeText(badge, "Initials", "NV", 24,
            StoreUITheme.AccentSoft, TextAnchor.MiddleCenter, FontStyle.Bold);
        StoreUITheme.Stretch(initials.rectTransform);

        confirmationTitle = StoreUITheme.MakeText(confirmationView, "Title", "ORDER CONFIRMED", 30,
            StoreUITheme.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
        CenterAt(confirmationTitle.rectTransform, 62f, 460f, 40f);

        confirmationOrder = StoreUITheme.MakeText(confirmationView, "OrderNumber", "", 16,
            StoreUITheme.AccentSoft, TextAnchor.MiddleCenter, FontStyle.Bold);
        CenterAt(confirmationOrder.rectTransform, 24f, 460f, 26f);

        confirmationGreeting = StoreUITheme.MakeText(confirmationView, "Greeting", "", 20,
            StoreUITheme.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Normal);
        CenterAt(confirmationGreeting.rectTransform, -20f, 560f, 30f);

        confirmationEmail = StoreUITheme.MakeText(confirmationView, "Email", "", 11,
            StoreUITheme.TextMuted, TextAnchor.MiddleCenter, FontStyle.Normal);
        CenterAt(confirmationEmail.rectTransform, -52f, 620f, 22f);

        confirmationMeta = StoreUITheme.MakeText(confirmationView, "Meta", "", 12,
            StoreUITheme.TextFaint, TextAnchor.MiddleCenter, FontStyle.Bold);
        CenterAt(confirmationMeta.rectTransform, -80f, 460f, 22f);

        confirmationContinue = StoreUITheme.MakeButton(confirmationView, "Continue", "CONTINUE SHOPPING", 14,
            StoreUITheme.ButtonStyle.Accent, out _);
        CenterAt(confirmationContinue.GetComponent<RectTransform>(), -142f, 320f, 50f);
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
