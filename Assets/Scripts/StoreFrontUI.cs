using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Hosts the account, cart and checkout overlays, plus the two buttons in the
/// top-right corner of the storefront. The object bootstraps itself when the
/// store scene starts, so no extra scene wiring is required.
/// </summary>
public class StoreFrontUI : MonoBehaviour
{
    static StoreFrontUI instance;

    public static StoreFrontUI Instance
    {
        get
        {
            if (instance == null)
                instance = FindFirstObjectByType<StoreFrontUI>();
            return instance;
        }
        private set { instance = value; }
    }

    /// <summary>True while a store overlay is open and the player should not move or look.</summary>
    public static bool BlocksPlayerInput
    {
        get { return Instance != null && Instance.modalOpen; }
    }

    VirtualStoreHUD hud;
    FirstPersonController controller;

    Canvas canvas;
    RectTransform canvasRect;
    GameObject navRoot;
    Button accountButton;
    Button cartButton;
    Text accountLabel;
    Text cartLabel;
    Text navHint;

    RectTransform modalRoot;
    CanvasGroup modalGroup;
    StoreAuthPanel authPanel;
    StoreCartPanel cartPanel;

    CanvasGroup toastGroup;
    Text toastText;
    RectTransform toastRect;
    float toastTimer;

    bool modalOpen;
    bool cursorWasLocked;
    bool authReturnToCart;
    bool pendingCheckout;
    Vector2 lastCanvasSize;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (FindFirstObjectByType<StoreFrontUI>() != null) return;
        if (FindFirstObjectByType<VirtualStoreHUD>() == null) return;

        var go = new GameObject("StoreFrontUI");
        go.AddComponent<StoreFrontUI>();
    }

    void Awake()
    {
        Instance = this;
        hud = FindFirstObjectByType<VirtualStoreHUD>();
        controller = FindFirstObjectByType<FirstPersonController>();

        EnsureEventSystem();
        Build();

        StoreAccounts.Changed += OnAccountChanged;
        StoreCart.Changed += OnCartChanged;

        UpdateNavLabels();
    }

    void OnDestroy()
    {
        StoreAccounts.Changed -= OnAccountChanged;
        StoreCart.Changed -= OnCartChanged;
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        UpdateNavVisibility();
        UpdateModalFade();
        UpdateToast();

        if (canvasRect != null)
        {
            Vector2 size = canvasRect.rect.size;
            if (size.x > 1f && Vector2.Distance(size, lastCanvasSize) > 1f)
            {
                lastCanvasSize = size;
                LayoutPanels(size);
            }
        }

        if (modalOpen)
        {
            if (EscapePressed())
            {
                if (authPanel.IsVisible) OnAuthClosed();
                else if (cartPanel.IsVisible) cartPanel.HandleEscape();
                else CloseModal();
            }
            return;
        }

        if (ProductDetailUI.IsOpen) return;
        if (hud != null && hud.BlocksWorldInput) return;

        if (CartKeyPressed()) OpenCart();
        else if (AccountKeyPressed()) OpenAuth(false);
    }

    // ------------------------------------------------------------------- open

    public void OpenCart()
    {
        if (ProductDetailUI.IsOpen) return;

        OpenModalShell();
        HidePanels();
        authReturnToCart = false;

        cartPanel.Show();
        cartPanel.Layout(CanvasSize());
    }

    public void OpenAuth(bool fromCart)
    {
        if (ProductDetailUI.IsOpen) return;

        OpenModalShell();
        HidePanels();
        authReturnToCart = fromCart;

        authPanel.Show(StoreAccounts.IsSignedIn
            ? StoreAuthPanel.Mode.Profile
            : StoreAuthPanel.Mode.SignIn);
        authPanel.Layout(CanvasSize());
    }

    void OpenModalShell()
    {
        if (modalOpen) return;

        modalOpen = true;
        modalRoot.gameObject.SetActive(true);
        modalGroup.alpha = 0f;
        modalGroup.blocksRaycasts = true;
        modalGroup.interactable = true;

        if (hud != null) hud.SetWorldHidden(true);

        if (controller != null && !FirstPersonController.TouchMode && controller.IsCursorLocked)
        {
            cursorWasLocked = true;
            controller.LockCursor(false);
        }
        else
        {
            cursorWasLocked = false;
        }

        UpdateNavVisibility();
    }

    public void CloseModal()
    {
        if (!modalOpen) return;

        HidePanels();
        modalOpen = false;
        pendingCheckout = false;
        modalGroup.alpha = 0f;
        modalGroup.blocksRaycasts = false;
        modalGroup.interactable = false;
        modalRoot.gameObject.SetActive(false);

        if (hud != null) hud.SetWorldHidden(false);

        if (controller != null && cursorWasLocked && !FirstPersonController.TouchMode)
            controller.LockCursor(true);

        cursorWasLocked = false;
        UpdateNavVisibility();
    }

    void HidePanels()
    {
        if (authPanel != null) authPanel.Hide();
        if (cartPanel != null) cartPanel.Hide();
    }

    // --------------------------------------------------------------- callbacks

    public void OnAuthClosed()
    {
        if (authReturnToCart)
        {
            pendingCheckout = false;
            OpenCart();
            return;
        }

        CloseModal();
    }

    public void OnAuthSignedIn(bool created)
    {
        var name = StoreAccounts.DisplayName.ToUpperInvariant();
        Toast(created ? "ACCOUNT CREATED. WELCOME, " + name + "." : "WELCOME BACK, " + name + ".");

        if (authReturnToCart)
        {
            bool checkout = pendingCheckout;
            pendingCheckout = false;
            OpenCart();
            if (checkout) cartPanel.BeginCheckout();
            return;
        }

        pendingCheckout = false;
        authPanel.SetMode(StoreAuthPanel.Mode.Profile);
    }

    public void OnAuthSignedOut()
    {
        pendingCheckout = false;
        Toast("SIGNED OUT. YOUR CART IS STILL SAVED.");
    }

    public void OnAuthViewCart()
    {
        OpenCart();
    }

    public void OnCartClosed()
    {
        CloseModal();
    }

    public void OnCartSignInRequested()
    {
        pendingCheckout = true;
        OpenAuth(true);
    }

    public void OnCartContinueShopping()
    {
        CloseModal();
    }

    void OnBackdropClicked()
    {
        if (authPanel != null && authPanel.IsVisible)
        {
            OnAuthClosed();
            return;
        }

        if (cartPanel != null && cartPanel.IsVisible)
        {
            cartPanel.HandleBackdrop();
            return;
        }

        CloseModal();
    }

    void OnAccountChanged()
    {
        UpdateNavLabels();
        if (authPanel != null) authPanel.RefreshProfile();
    }

    void OnCartChanged()
    {
        UpdateNavLabels();
    }

    // --------------------------------------------------------------- nav/toast

    void UpdateNavVisibility()
    {
        if (navRoot == null) return;

        bool visible = !modalOpen && !ProductDetailUI.IsOpen && hud != null && !hud.BlocksWorldInput;
        if (navRoot.activeSelf != visible)
            navRoot.SetActive(visible);
    }

    void UpdateNavLabels()
    {
        if (accountLabel != null)
        {
            accountLabel.text = StoreAccounts.IsSignedIn
                ? Truncate(StoreAccounts.DisplayName.ToUpperInvariant(), 16)
                : "SIGN IN";
        }

        if (cartLabel != null)
            cartLabel.text = "CART  \u00B7  " + StoreCart.Count;
    }

    public void Toast(string message)
    {
        if (toastText == null) return;

        toastText.text = message;
        toastTimer = 2.6f;
        toastGroup.alpha = 1f;
    }

    void UpdateToast()
    {
        if (toastGroup == null) return;

        if (toastTimer > 0f)
        {
            toastTimer -= Time.unscaledDeltaTime;
            toastGroup.alpha = 1f;
        }
        else if (toastGroup.alpha > 0f)
        {
            toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, 0f, Time.unscaledDeltaTime * 3.5f);
        }
    }

    void UpdateModalFade()
    {
        if (!modalOpen || modalGroup == null) return;
        modalGroup.alpha = Mathf.MoveTowards(modalGroup.alpha, 1f, Time.unscaledDeltaTime * 7f);
    }

    void LayoutPanels(Vector2 size)
    {
        if (authPanel != null) authPanel.Layout(size);
        if (cartPanel != null) cartPanel.Layout(size);
        LayoutNav(size);

        if (toastRect != null)
        {
            float width = Mathf.Min(660f, Mathf.Max(260f, size.x - 24f));
            toastRect.sizeDelta = new Vector2(width, 58f);
            toastRect.anchoredPosition = new Vector2(0f, size.x < 720f ? -76f : -84f);
        }
    }

    void LayoutNav(Vector2 size)
    {
        if (navRoot == null) return;

        bool compact = size.x < 720f;
        bool narrow = size.x < 520f;
        float accountWidth = narrow ? 112f : compact ? 150f : 190f;
        float cartWidth = narrow ? 100f : compact ? 136f : 150f;
        float gap = compact ? 8f : 10f;
        float margin = narrow ? 10f : compact ? 14f : 24f;
        float height = compact ? 48f : 50f;

        var accountRect = accountButton.GetComponent<RectTransform>();
        accountRect.anchorMin = new Vector2(1f, 1f);
        accountRect.anchorMax = new Vector2(1f, 1f);
        accountRect.pivot = new Vector2(1f, 1f);
        accountRect.anchoredPosition = new Vector2(-margin, -(compact ? 12f : 18f));
        accountRect.sizeDelta = new Vector2(accountWidth, height);

        var cartRect = cartButton.GetComponent<RectTransform>();
        cartRect.anchorMin = new Vector2(1f, 1f);
        cartRect.anchorMax = new Vector2(1f, 1f);
        cartRect.pivot = new Vector2(1f, 1f);
        cartRect.anchoredPosition = new Vector2(-(margin + accountWidth + gap), -(compact ? 12f : 18f));
        cartRect.sizeDelta = new Vector2(cartWidth, height);

        if (navHint != null)
            navHint.gameObject.SetActive(!FirstPersonController.TouchCapable && !compact);
    }

    Vector2 CanvasSize()
    {
        if (canvasRect == null) return new Vector2(1280f, 720f);
        Vector2 size = canvasRect.rect.size;
        return size.x > 1f ? size : new Vector2(1280f, 720f);
    }

    // ------------------------------------------------------------------ build

    void Build()
    {
        var canvasGo = new GameObject("StoreFrontCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);

        canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        canvasRect = canvasGo.GetComponent<RectTransform>();

        StoreUIScale.Apply(canvasGo.GetComponent<CanvasScaler>());

        BuildNav();
        BuildModal();
        BuildToast();

        lastCanvasSize = canvasRect.rect.size;
        LayoutPanels(CanvasSize());
    }

    void BuildNav()
    {
        navRoot = new GameObject("Nav", typeof(RectTransform));
        var navRect = navRoot.GetComponent<RectTransform>();
        navRect.SetParent(canvas.transform, false);
        StoreUITheme.Stretch(navRect);

        accountButton = StoreUITheme.MakeButton(navRect, "AccountButton", "SIGN IN", 15,
            StoreUITheme.ButtonStyle.Ghost, out accountLabel);
        accountLabel.resizeTextForBestFit = true;
        accountLabel.resizeTextMinSize = 11;
        accountLabel.resizeTextMaxSize = 18;

        cartButton = StoreUITheme.MakeButton(navRect, "CartButton", "CART  \u00B7  0", 15,
            StoreUITheme.ButtonStyle.Ghost, out cartLabel);
        cartLabel.resizeTextForBestFit = true;
        cartLabel.resizeTextMinSize = 11;
        cartLabel.resizeTextMaxSize = 18;

        if (!FirstPersonController.TouchMode)
        {
            navHint = StoreUITheme.MakeText(navRect, "NavHint", "C  CART     L  ACCOUNT", 12,
                StoreUITheme.TextFaint, TextAnchor.UpperRight, FontStyle.Bold);
            navHint.rectTransform.anchorMin = new Vector2(1f, 1f);
            navHint.rectTransform.anchorMax = new Vector2(1f, 1f);
            navHint.rectTransform.pivot = new Vector2(1f, 1f);
            navHint.rectTransform.anchoredPosition = new Vector2(-30f, -76f);
            navHint.rectTransform.sizeDelta = new Vector2(280f, 20f);
        }

        LayoutNav(new Vector2(1280f, 720f));
    }

    void BuildModal()
    {
        modalRoot = StoreUITheme.MakeRect("Modal", canvas.transform);
        StoreUITheme.Stretch(modalRoot);
        modalGroup = modalRoot.gameObject.AddComponent<CanvasGroup>();
        modalGroup.alpha = 0f;
        modalGroup.blocksRaycasts = false;
        modalGroup.interactable = false;

        var backdrop = StoreUITheme.MakeImage(modalRoot, "Backdrop",
            new Color(0.008f, 0.008f, 0.012f, 0.84f), null, true);
        backdrop.type = Image.Type.Simple;
        backdrop.sprite = null;
        StoreUITheme.Stretch(backdrop.rectTransform);

        var backdropButton = backdrop.gameObject.AddComponent<Button>();
        backdropButton.transition = Selectable.Transition.None;
        backdropButton.onClick.AddListener(OnBackdropClicked);

        authPanel = new StoreAuthPanel(modalRoot, this);
        cartPanel = new StoreCartPanel(modalRoot, this);

        modalRoot.gameObject.SetActive(false);
    }

    void BuildToast()
    {
        toastRect = StoreUITheme.MakeRect("Toast", canvas.transform);
        toastRect.anchorMin = new Vector2(0.5f, 1f);
        toastRect.anchorMax = new Vector2(0.5f, 1f);
        toastRect.pivot = new Vector2(0.5f, 1f);
        toastRect.anchoredPosition = new Vector2(0f, -84f);
        toastRect.sizeDelta = new Vector2(660f, 58f);

        var background = toastRect.gameObject.AddComponent<Image>();
        background.sprite = VirtualStoreHUD.RoundedSprite;
        background.type = Image.Type.Sliced;
        background.color = new Color(0.035f, 0.032f, 0.038f, 0.96f);
        background.raycastTarget = false;

        var accent = StoreUITheme.MakeImage(toastRect, "Accent",
            new Color(1f, 0.78f, 0.35f, 0.9f));
        accent.type = Image.Type.Simple;
        accent.sprite = null;
        accent.rectTransform.anchorMin = new Vector2(0f, 0f);
        accent.rectTransform.anchorMax = new Vector2(0f, 1f);
        accent.rectTransform.pivot = new Vector2(0f, 0.5f);
        accent.rectTransform.offsetMin = new Vector2(0f, 10f);
        accent.rectTransform.offsetMax = new Vector2(4f, -10f);

        toastText = StoreUITheme.MakeText(toastRect, "Text", "", 15,
            StoreUITheme.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
        toastText.resizeTextForBestFit = true;
        toastText.resizeTextMinSize = 11;
        toastText.resizeTextMaxSize = 18;
        StoreUITheme.Stretch(toastText.rectTransform);
        toastText.rectTransform.offsetMin = new Vector2(18f, 0f);
        toastText.rectTransform.offsetMax = new Vector2(-18f, 0f);

        toastGroup = toastRect.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0f;
        toastGroup.blocksRaycasts = false;
        toastGroup.interactable = false;
    }

    // ---------------------------------------------------------------- helpers

    static string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLength) return value;
        return value.Substring(0, maxLength);
    }

    static bool EscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    static bool CartKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.C);
#endif
    }

    static bool AccountKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.lKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.L);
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
