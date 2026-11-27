using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Modal product detail panel. The left side shows a live, drag-to-rotate 3D
/// preview of the selected case; the right side lists its catalogue details.
/// Built entirely at runtime, so no prefabs or scene UI are required.
/// </summary>
public class ProductDetailUI : MonoBehaviour
{
    public VirtualStoreHUD hud;
    public FirstPersonController controller;

    public static bool IsOpen { get; private set; }

    public bool CanOpen
    {
        get { return !open && Time.unscaledTime - closedAt > 0.25f; }
    }

    const float ReferenceWidth = 1280f;
    const float ReferenceHeight = 720f;

    [SerializeField] Canvas canvas;
    [SerializeField] RectTransform canvasRect;
    [SerializeField] RectTransform root;
    [SerializeField] CanvasGroup group;
    [SerializeField] RectTransform panelBorder;
    [SerializeField] RectTransform panel;
    [SerializeField] Image accentBar;
    [SerializeField] RectTransform closeRect;
    [SerializeField] Image closeImage;
    [SerializeField] RectTransform previewFrame;
    [SerializeField] RectTransform previewRect;
    [SerializeField] RawImage previewRaw;
    [SerializeField] ProductPreview preview;
    [SerializeField] RectTransform details;

    RectTransform detailsScrollRoot;
    RectTransform detailsViewport;
    RectTransform detailsContent;
    ScrollRect detailsScroll;

    [SerializeField] RectTransform genrePill;
    [SerializeField] Image genrePillImage;
    [SerializeField] Text genreText;
    [SerializeField] Text titleText;
    [SerializeField] Text metaText;
    [SerializeField] RectTransform divider;
    [SerializeField] Text synopsisText;
    [SerializeField] Text priceText;
    [SerializeField] Text priceCaption;
    [SerializeField] Text stockText;

    [SerializeField] RectTransform addToCartRect;
    [SerializeField] Image addToCartImage;
    [SerializeField] Text addToCartText;

    [SerializeField] System.Collections.Generic.List<RectTransform> specRows = new System.Collections.Generic.List<RectTransform>();
    [SerializeField] System.Collections.Generic.List<Text> specLabels = new System.Collections.Generic.List<Text>();
    [SerializeField] System.Collections.Generic.List<Text> specValues = new System.Collections.Generic.List<Text>();

    MovieCase movie;
    bool open;
    bool closing;
    bool cursorWasLocked;
    float anim;
    float closedAt = -10f;
    float addFeedbackUntil;
    Vector2 lastCanvasSize;

    void Awake()
    {
        if (hud == null) hud = GetComponentInParent<VirtualStoreHUD>();
        if (controller == null) controller = GetComponentInParent<FirstPersonController>();

        EnsureEventSystem();

        // The prefab ships with a fully authored hierarchy. Build at runtime
        // only when this component is dropped onto a bare GameObject.
        bool fromPrefab = canvas != null;
        if (!fromPrefab)
            Build();

        if (canvas != null)
        {
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvas.GetComponentInChildren<CanvasScaler>();
            StoreUIScale.Apply(scaler);
        }

        ApplyReadableTypography();
        EnsureDetailsScroll();
        BindPreviewTexture();
        EnsureAddToCart();
        if (root != null)
            root.gameObject.SetActive(false);
    }

    /// <summary>
    /// The product panel is authored as a prefab, so its labels keep the old
    /// small sizes unless they are lifted at runtime. This applies the same
    /// readable scale as the rest of the storefront, strengthens contrast and
    /// makes every label bold.
    /// </summary>
    void ApplyReadableTypography()
    {
        if (root == null) return;

        var labels = root.GetComponentsInChildren<Text>(true);
        for (int i = 0; i < labels.Length; i++)
        {
            var label = labels[i];
            if (label == null) continue;

            label.fontSize = StoreUITheme.ReadableSize(label.fontSize);

            if (label.fontStyle == FontStyle.Normal)
                label.fontStyle = FontStyle.Bold;
            else if (label.fontStyle == FontStyle.Italic)
                label.fontStyle = FontStyle.BoldAndItalic;

            Color color = label.color;
            if (color.a < 0.82f)
            {
                color.a = 0.82f;
                label.color = color;
            }

            label.lineSpacing = Mathf.Max(label.lineSpacing, 1.08f);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
        }

        if (titleText != null)
        {
            titleText.resizeTextForBestFit = true;
            titleText.resizeTextMinSize = 22;
            titleText.resizeTextMaxSize = 36;
        }

        if (synopsisText != null)
            synopsisText.lineSpacing = 1.18f;
    }

    /// <summary>
    /// Wraps the prefab's authored detail column in a vertical ScrollRect so
    /// larger type never gets clipped on a short phone or laptop window. The
    /// add-to-cart button stays pinned below the scrolling area.
    /// </summary>
    void EnsureDetailsScroll()
    {
        if (details == null || detailsScroll != null) return;

        detailsScrollRoot = details;

        var hit = details.GetComponent<Image>();
        if (hit == null)
        {
            hit = details.gameObject.AddComponent<Image>();
            hit.sprite = null;
            hit.color = new Color(0f, 0f, 0f, 0.001f);
        }
        hit.raycastTarget = true;

        detailsViewport = CreateRect("Viewport", details);
        Stretch(detailsViewport);
        detailsViewport.gameObject.AddComponent<RectMask2D>();

        detailsContent = CreateRect("Content", detailsViewport);
        detailsContent.anchorMin = new Vector2(0f, 1f);
        detailsContent.anchorMax = new Vector2(1f, 1f);
        detailsContent.pivot = new Vector2(0.5f, 1f);
        detailsContent.anchoredPosition = Vector2.zero;
        detailsContent.sizeDelta = new Vector2(0f, 640f);

        // Keep the pinned action button out of the scrolling content.
        for (int i = details.childCount - 1; i >= 0; i--)
        {
            var child = details.GetChild(i) as RectTransform;
            if (child == null) continue;
            if (child == detailsViewport || child == addToCartRect) continue;
            child.SetParent(detailsContent, false);
        }

        detailsScroll = details.gameObject.AddComponent<ScrollRect>();
        detailsScroll.viewport = detailsViewport;
        detailsScroll.content = detailsContent;
        detailsScroll.horizontal = false;
        detailsScroll.vertical = true;
        detailsScroll.movementType = ScrollRect.MovementType.Clamped;
        detailsScroll.inertia = true;
        detailsScroll.decelerationRate = 0.12f;
        detailsScroll.scrollSensitivity = 34f;
    }

    void BindPreviewTexture()
    {
        if (previewRaw == null || preview == null) return;
        if (preview.Texture != null)
            previewRaw.texture = preview.Texture;
    }

    void EnsureAddToCart()
    {
        if (addToCartRect != null || details == null) return;

        Button button = StoreUITheme.MakeButton(details, "AddToCart", "ADD TO CART", 15,
            StoreUITheme.ButtonStyle.Accent, out addToCartText);
        addToCartRect = button.GetComponent<RectTransform>();
        addToCartImage = button.GetComponent<Image>();
        button.onClick.AddListener(AddToCart);
    }

    void AddToCart()
    {
        if (movie == null) return;

        bool added = StoreCart.Add(movie);
        addFeedbackUntil = Time.unscaledTime + 1.4f;

        if (addToCartText != null)
            addToCartText.text = added ? "ADDED TO CART" : "CART LIMIT REACHED";

        if (StoreFrontUI.Instance != null)
        {
            StoreFrontUI.Instance.Toast(added
                ? movie.title + " ADDED TO CART"
                : "LIMIT OF " + StoreCart.MaxQuantity + " COPIES REACHED");
        }
        else if (hud != null)
        {
            hud.ShowHint(added ? movie.title + " ADDED TO CART" : "CART LIMIT REACHED");
        }
    }

    /// <summary>
    /// Creates the hierarchy inside a temporary object so the editor can save
    /// it as Assets/Prefabs/ProductInspectUI.prefab.
    /// </summary>
    public void BuildForPrefab()
    {
        if (canvas != null) return;

        Build();
        Layout();
        BindPreviewTexture();

        if (root != null)
            root.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------- open/close

    public void Open(MovieCase movieCase)
    {
        if (movieCase == null || open) return;

        movie = movieCase;
        open = true;
        closing = false;
        IsOpen = true;
        anim = 0f;

        if (hud == null) hud = FindFirstObjectByType<VirtualStoreHUD>();
        if (controller == null) controller = FindFirstObjectByType<FirstPersonController>();

        if (hud != null) hud.SetWorldHidden(true);

        if (controller != null && !FirstPersonController.TouchMode)
        {
            cursorWasLocked = controller.IsCursorLocked;
            controller.LockCursor(false);
        }

        SetDetails(movie);

        // Activate first so a prefab-based preview rig can Awake before Show.
        root.gameObject.SetActive(true);
        preview.Show(movie);
        BindPreviewTexture();

        group.alpha = 0f;
        group.blocksRaycasts = true;
        panel.localScale = Vector3.one * 0.96f;

        Layout();

        if (detailsScroll != null)
            detailsScroll.verticalNormalizedPosition = 1f;
    }

    public void Close()
    {
        if (!open || closing) return;

        closing = true;
        closedAt = Time.unscaledTime;
        IsOpen = false;

        if (hud != null) hud.SetWorldHidden(false);

        if (controller != null && !FirstPersonController.TouchMode && cursorWasLocked)
            controller.LockCursor(true);

        preview.Hide();
    }

    void Update()
    {
        if (addFeedbackUntil > 0f && Time.unscaledTime >= addFeedbackUntil)
        {
            addFeedbackUntil = 0f;
            if (addToCartText != null) addToCartText.text = "ADD TO CART";
        }

        if (!open) return;

        if (canvasRect != null)
        {
            Vector2 size = canvasRect.rect.size;
            if (size.x > 1f && Vector2.Distance(size, lastCanvasSize) > 1f)
                Layout();
        }

        if (!closing && EscapePressed())
            Close();

        float target = closing ? 0f : 1f;
        anim = Mathf.MoveTowards(anim, target, Time.unscaledDeltaTime * (closing ? 8f : 7f));

        group.alpha = anim;
        group.blocksRaycasts = !closing;
        panel.localScale = Vector3.one * Mathf.Lerp(0.965f, 1f, anim);

        if (closing && anim <= 0.001f)
        {
            open = false;
            closing = false;
            root.gameObject.SetActive(false);
        }
    }

    void OnDestroy()
    {
        IsOpen = false;
    }

    void SetDetails(MovieCase m)
    {
        Color accent = m.accent.a > 0.01f ? m.accent : new Color(1f, 0.78f, 0.35f);
        Color accentSoft = Color.Lerp(accent, Color.white, 0.45f);

        if (accentBar != null) accentBar.color = new Color(accent.r, accent.g, accent.b, 0.9f);
        if (genrePillImage != null) genrePillImage.color = new Color(accent.r, accent.g, accent.b, 0.20f);
        if (genreText != null)
        {
            genreText.text = m.genre;
            genreText.color = accentSoft;
        }

        if (titleText != null) titleText.text = m.title;
        if (metaText != null)
            metaText.text = m.year + "   \u00B7   " + m.RuntimeLabel + "   \u00B7   " + m.Rating;
        if (synopsisText != null) synopsisText.text = m.Synopsis;

        if (specValues.Count >= 4)
        {
            specValues[0].text = m.Format;
            specValues[1].text = m.RuntimeLabel;
            specValues[2].text = m.Rating;
            specValues[3].text = m.Catalogue;
        }

        if (priceText != null)
        {
            priceText.text = "$" + m.Price.ToString("0.00", CultureInfo.InvariantCulture);
            priceText.color = accentSoft;
        }
        if (priceCaption != null) priceCaption.text = m.RentalPeriod;
        if (stockText != null) stockText.text = m.StockLine;

        addFeedbackUntil = 0f;
        if (addToCartText != null) addToCartText.text = "ADD TO CART";
        if (addToCartImage != null)
            addToCartImage.color = Color.Lerp(StoreUITheme.Accent, accent, 0.15f);
    }

    // ------------------------------------------------------------------- build

    void Build()
    {
        var canvasGo = new GameObject("ProductDetailCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);

        canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        canvasRect = canvasGo.GetComponent<RectTransform>();

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
        scaler.matchWidthOrHeight = 0.5f;

        root = CreateRect("Root", canvas.transform);
        Stretch(root);
        group = root.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        BuildBackdrop();
        BuildPanel();
        BuildPreview();
        BuildDetails();
        EnsureAddToCart();
    }

    void BuildBackdrop()
    {
        var backdrop = CreateRect("Backdrop", root);
        Stretch(backdrop);

        var image = backdrop.gameObject.AddComponent<Image>();
        image.color = new Color(0.008f, 0.008f, 0.012f, 0.80f);
        image.raycastTarget = true;

        var button = backdrop.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(Close);
    }

    void BuildPanel()
    {
        panelBorder = CreateRect("PanelBorder", root);
        Center(panelBorder);
        var borderImage = panelBorder.gameObject.AddComponent<Image>();
        borderImage.sprite = VirtualStoreHUD.RoundedSprite;
        borderImage.type = Image.Type.Sliced;
        borderImage.color = new Color(1f, 0.72f, 0.36f, 0.16f);
        borderImage.raycastTarget = false;

        panel = CreateRect("Panel", root);
        Center(panel);
        var panelImage = panel.gameObject.AddComponent<Image>();
        panelImage.sprite = VirtualStoreHUD.RoundedSprite;
        panelImage.type = Image.Type.Sliced;
        panelImage.color = new Color(0.055f, 0.050f, 0.055f, 0.985f);
        panelImage.raycastTarget = true;

        var accent = CreateRect("AccentBar", panel);
        accent.anchorMin = new Vector2(0f, 1f);
        accent.anchorMax = new Vector2(1f, 1f);
        accent.pivot = new Vector2(0.5f, 1f);
        accent.offsetMin = new Vector2(26f, -4f);
        accent.offsetMax = new Vector2(-26f, 0f);
        accentBar = accent.gameObject.AddComponent<Image>();
        accentBar.color = new Color(1f, 0.78f, 0.35f, 0.9f);
        accentBar.raycastTarget = false;

        closeRect = CreateRect("Close", panel);
        closeImage = closeRect.gameObject.AddComponent<Image>();
        closeImage.sprite = VirtualStoreHUD.CircleSprite;
        closeImage.color = new Color(1f, 1f, 1f, 0.10f);

        var closeButton = closeRect.gameObject.AddComponent<Button>();
        closeButton.targetGraphic = closeImage;
        var colors = closeButton.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.85f, 0.6f, 1f);
        colors.pressedColor = new Color(1f, 0.7f, 0.4f, 1f);
        closeButton.colors = colors;
        closeButton.onClick.AddListener(Close);

        var glyph = CreateText(closeRect, "Glyph", 30, new Color(1f, 0.88f, 0.68f, 0.95f), TextAnchor.MiddleCenter, FontStyle.Normal);
        glyph.text = "\u00D7";
        glyph.rectTransform.anchorMin = Vector2.zero;
        glyph.rectTransform.anchorMax = Vector2.one;
        glyph.rectTransform.offsetMin = new Vector2(0f, 2f);
        glyph.rectTransform.offsetMax = Vector2.zero;
    }

    void BuildPreview()
    {
        previewFrame = CreateRect("PreviewFrame", panel);
        var frameImage = previewFrame.gameObject.AddComponent<Image>();
        frameImage.sprite = VirtualStoreHUD.RoundedSprite;
        frameImage.type = Image.Type.Sliced;
        frameImage.color = new Color(0.018f, 0.018f, 0.026f, 1f);
        frameImage.raycastTarget = false;

        previewRect = CreateRect("Preview", previewFrame);
        Stretch(previewRect);
        previewRect.offsetMin = new Vector2(14f, 14f);
        previewRect.offsetMax = new Vector2(-14f, -14f);

        var raw = previewRect.gameObject.AddComponent<RawImage>();
        raw.color = Color.white;
        raw.raycastTarget = true;
        previewRaw = raw;

        var fitter = previewRect.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = 1f;

        preview = previewRect.gameObject.AddComponent<ProductPreview>();
        raw.texture = preview.Texture;

        var hint = CreateText(previewFrame, "PreviewHint", 12, new Color(1f, 1f, 1f, 0.42f), TextAnchor.LowerCenter, FontStyle.Bold);
        hint.text = "DRAG TO ROTATE";
        hint.rectTransform.anchorMin = new Vector2(0f, 0f);
        hint.rectTransform.anchorMax = new Vector2(1f, 0f);
        hint.rectTransform.pivot = new Vector2(0.5f, 0f);
        hint.rectTransform.anchoredPosition = new Vector2(0f, 18f);
        hint.rectTransform.sizeDelta = new Vector2(0f, 20f);
    }

    void BuildDetails()
    {
        details = CreateRect("Details", panel);

        genrePill = CreateRect("GenrePill", details);
        genrePillImage = genrePill.gameObject.AddComponent<Image>();
        genrePillImage.sprite = VirtualStoreHUD.RoundedSprite;
        genrePillImage.type = Image.Type.Sliced;
        genrePillImage.color = new Color(1f, 0.78f, 0.35f, 0.2f);
        genrePillImage.raycastTarget = false;

        genreText = CreateText(genrePill, "Genre", 12, new Color(1f, 0.86f, 0.62f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
        Stretch(genreText.rectTransform);
        genreText.rectTransform.offsetMin = new Vector2(6f, 0f);
        genreText.rectTransform.offsetMax = new Vector2(-6f, 0f);

        titleText = CreateText(details, "Title", 32, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);

        metaText = CreateText(details, "Meta", 15, new Color(1f, 1f, 1f, 0.62f), TextAnchor.MiddleLeft, FontStyle.Normal);

        divider = CreateRect("Divider", details);
        var dividerImage = divider.gameObject.AddComponent<Image>();
        dividerImage.color = new Color(1f, 1f, 1f, 0.14f);
        dividerImage.raycastTarget = false;

        synopsisText = CreateText(details, "Synopsis", 15, new Color(1f, 1f, 1f, 0.76f), TextAnchor.UpperLeft, FontStyle.Normal);
        synopsisText.lineSpacing = 1.15f;

        CreateSpecRow("FORMAT");
        CreateSpecRow("RUNTIME");
        CreateSpecRow("RATING");
        CreateSpecRow("CATALOGUE");

        priceText = CreateText(details, "Price", 30, new Color(1f, 0.86f, 0.6f, 1f), TextAnchor.MiddleLeft, FontStyle.Bold);
        priceCaption = CreateText(details, "PriceCaption", 11, new Color(1f, 1f, 1f, 0.5f), TextAnchor.MiddleLeft, FontStyle.Bold);
        stockText = CreateText(details, "Stock", 13, new Color(1f, 1f, 1f, 0.62f), TextAnchor.MiddleRight, FontStyle.Normal);
    }

    void CreateSpecRow(string label)
    {
        var row = CreateRect("Spec " + label, details);

        var labelText = CreateText(row, "Label", 12, new Color(1f, 1f, 1f, 0.4f), TextAnchor.MiddleLeft, FontStyle.Bold);
        labelText.text = label;
        labelText.rectTransform.anchorMin = new Vector2(0f, 0f);
        labelText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        labelText.rectTransform.offsetMin = Vector2.zero;
        labelText.rectTransform.offsetMax = Vector2.zero;

        var valueText = CreateText(row, "Value", 15, new Color(1f, 1f, 1f, 0.88f), TextAnchor.MiddleRight, FontStyle.Normal);
        valueText.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        valueText.rectTransform.anchorMax = new Vector2(1f, 1f);
        valueText.rectTransform.offsetMin = Vector2.zero;
        valueText.rectTransform.offsetMax = Vector2.zero;

        specRows.Add(row);
        specLabels.Add(labelText);
        specValues.Add(valueText);
    }

    // ------------------------------------------------------------------ layout

    void Layout()
    {
        Vector2 size = canvasRect != null ? canvasRect.rect.size : new Vector2(ReferenceWidth, ReferenceHeight);
        if (size.x < 1f || size.y < 1f) size = new Vector2(ReferenceWidth, ReferenceHeight);
        lastCanvasSize = size;

        bool portrait = size.x < size.y * 1.15f;
        float panelWidth;
        float panelHeight;

        if (portrait)
        {
            panelWidth = Mathf.Clamp(size.x - 20f, 280f, 900f);
            panelHeight = Mathf.Clamp(size.y - 20f, 300f, 1600f);
        }
        else
        {
            panelWidth = Mathf.Clamp(size.x - 24f, 300f, 1120f);
            panelHeight = Mathf.Clamp(size.y - 24f, 260f, 680f);
        }

        panel.anchoredPosition = Vector2.zero;
        panel.sizeDelta = new Vector2(panelWidth, panelHeight);
        panelBorder.anchoredPosition = Vector2.zero;
        panelBorder.sizeDelta = new Vector2(panelWidth + 6f, panelHeight + 6f);

        float pad = portrait ? 18f : 26f;

        if (portrait)
        {
            float previewHeight = Mathf.Clamp(Mathf.Round(panelHeight * 0.36f), 170f, 380f);
            float top = 62f;
            SetTopLeft(previewFrame, pad, top, panelWidth - pad * 2f, previewHeight);

            float detailsTop = top + previewHeight + 16f;
            SetTopLeft(details, pad, detailsTop, panelWidth - pad * 2f,
                Mathf.Max(140f, panelHeight - detailsTop - pad));
        }
        else
        {
            float previewWidth = Mathf.Round((panelWidth - pad * 2f) * 0.40f);
            SetTopLeft(previewFrame, pad, pad, previewWidth, panelHeight - pad * 2f);

            float detailsX = pad + previewWidth + 26f;
            SetTopLeft(details, detailsX, pad, panelWidth - detailsX - pad - 46f, panelHeight - pad * 2f);
        }

        SetTopLeft(closeRect, panelWidth - 58f, 12f, 44f, 44f);

        LayoutDetails(details.rect.width, details.rect.height);
    }

    void LayoutDetails(float width, float height)
    {
        if (width < 10f || height < 10f) return;

        // Keep the action button pinned and scroll everything above it. Larger
        // body text makes a fixed column too tall for phones, so scrolling is
        // the only way to keep every line readable without shrinking it again.
        const float buttonBand = 62f;
        float viewportHeight = Mathf.Max(48f, height - buttonBand);

        if (detailsViewport != null)
        {
            detailsViewport.anchorMin = Vector2.zero;
            detailsViewport.anchorMax = Vector2.one;
            detailsViewport.pivot = new Vector2(0.5f, 0.5f);
            detailsViewport.offsetMin = new Vector2(0f, buttonBand);
            detailsViewport.offsetMax = Vector2.zero;
        }

        bool narrow = width < 430f;
        float contentHeight = narrow ? 788f : 696f;

        if (detailsContent != null)
            detailsContent.sizeDelta = new Vector2(0f, contentHeight);

        if (detailsScroll != null)
            detailsScroll.vertical = contentHeight > viewportHeight + 0.5f;

        float y = 0f;

        float pillHeight = 32f;
        SetTopLeft(genrePill, 0f, y, Mathf.Min(180f, width), pillHeight);
        y += pillHeight + 14f;

        float titleHeight = narrow ? 126f : 98f;
        SetTopLeft(titleText.rectTransform, 0f, y, width, titleHeight);
        y += titleHeight + 4f;

        float metaHeight = 28f;
        SetTopLeft(metaText.rectTransform, 0f, y, width, metaHeight);
        y += metaHeight + 12f;

        SetTopLeft(divider, 0f, y, width, 2f);
        y += 16f;

        float synopsisHeight = narrow ? 246f : 194f;
        SetTopLeft(synopsisText.rectTransform, 0f, y, width, synopsisHeight);
        y += synopsisHeight + 14f;

        float rowHeight = 38f;
        for (int i = 0; i < specRows.Count; i++)
        {
            SetTopLeft(specRows[i], 0f, y, width, rowHeight);
            y += rowHeight;
        }

        y += 12f;
        float priceY = Mathf.Max(y, contentHeight - 82f);
        SetTopLeft(priceText.rectTransform, 0f, priceY, width * 0.55f, 44f);
        SetTopLeft(priceCaption.rectTransform, 0f, priceY + 42f, width * 0.55f, 24f);
        SetTopLeft(stockText.rectTransform, width * 0.42f, priceY + 8f, width * 0.58f, 26f);

        if (addToCartRect != null)
        {
            if (detailsContent != null && addToCartRect.parent == detailsContent)
                addToCartRect.SetParent(details, false);

            SetTopLeft(addToCartRect, 0f, height - 56f, width, 50f);
        }
    }

    // ----------------------------------------------------------------- helpers

    static RectTransform CreateRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static void Center(RectTransform rect)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
    }

    static void SetTopLeft(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    static Text CreateText(Transform parent, string name, int size, Color color, TextAnchor anchor, FontStyle style)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);

        var text = go.AddComponent<Text>();
        text.font = VirtualStoreHUD.UIFont;
        text.fontSize = size;
        text.color = color;
        text.alignment = anchor;
        text.fontStyle = style;
        text.raycastTarget = false;
        text.supportRichText = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        return text;
    }

    static bool EscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    static void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;

        var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
    }
}
