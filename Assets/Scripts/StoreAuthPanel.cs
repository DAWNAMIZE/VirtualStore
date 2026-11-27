using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Sign-in, registration and signed-in profile panel. Built at runtime from
/// the same uGUI primitives as the rest of the storefront.
/// </summary>
public class StoreAuthPanel
{
    public enum Mode
    {
        SignIn,
        Register,
        Profile
    }

    public RectTransform Root { get; private set; }
    public bool IsVisible { get { return Root != null && Root.gameObject.activeSelf; } }

    readonly StoreFrontUI owner;

    RectTransform panel;
    RectTransform border;
    RectTransform tabsRow;
    RectTransform scrollRoot;
    RectTransform content;
    ScrollRect scroll;
    RectTransform signInView;
    RectTransform registerView;
    RectTransform profileView;

    Button signInTab;
    Button registerTab;
    Image signInTabImage;
    Image registerTabImage;
    Text signInTabText;
    Text registerTabText;

    InputField loginEmail;
    InputField loginPassword;
    InputField registerName;
    InputField registerEmail;
    InputField registerPassword;
    InputField registerConfirm;

    Text loginError;
    Text registerError;

    Text profileInitial;
    Text profileName;
    Text profileEmail;
    Text profileJoined;
    Text profileOrders;
    Text profileLastOrder;

    Mode mode = Mode.SignIn;
    Vector2 lastSize = new Vector2(1280f, 720f);

    public StoreAuthPanel(Transform parent, StoreFrontUI owner)
    {
        this.owner = owner;
        Build(parent);
        Root.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------- show

    public void Show(Mode requestedMode)
    {
        Root.gameObject.SetActive(true);
        ClearPasswords();
        SetMode(StoreAccounts.IsSignedIn && requestedMode == Mode.Profile ? Mode.Profile : requestedMode);
    }

    public void Hide()
    {
        if (Root == null) return;
        ClearPasswords();
        Root.gameObject.SetActive(false);
    }

    public void SetMode(Mode next)
    {
        if (next == Mode.Profile && !StoreAccounts.IsSignedIn)
            next = Mode.SignIn;

        mode = next;

        if (signInView != null) signInView.gameObject.SetActive(next == Mode.SignIn);
        if (registerView != null) registerView.gameObject.SetActive(next == Mode.Register);
        if (profileView != null) profileView.gameObject.SetActive(next == Mode.Profile);
        if (tabsRow != null) tabsRow.gameObject.SetActive(next != Mode.Profile);

        if (loginError != null) ClearError(loginError);
        if (registerError != null) ClearError(registerError);

        RefreshTabs();
        RefreshProfile();
        Layout(lastSize);

        if (scroll != null)
            scroll.verticalNormalizedPosition = 1f;

        if (next == Mode.SignIn) Focus(loginEmail);
        else if (next == Mode.Register) Focus(registerName);
        else if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    public void RefreshProfile()
    {
        if (profileView == null) return;

        var account = StoreAccounts.Current;
        if (account == null)
        {
            if (mode == Mode.Profile) SetMode(Mode.SignIn);
            return;
        }

        profileInitial.text = account.Initial;
        profileName.text = account.displayName.ToUpperInvariant();
        profileEmail.text = account.email;
        profileJoined.text = account.MemberSinceLabel;

        int orders = StoreOrders.CountFor(account.email);
        profileOrders.text = orders == 1 ? "1 ORDER PLACED" : orders + " ORDERS PLACED";

        var last = StoreOrders.LastFor(account.email);
        profileLastOrder.text = last != null
            ? "LAST ORDER  " + last.number + "  \u00B7  $" + last.total.ToString("0.00")
            : "NO ORDERS YET";
    }

    // ----------------------------------------------------------------- layout

    public void Layout(Vector2 canvasSize)
    {
        lastSize = canvasSize;

        if (panel == null) return;
        if (canvasSize.x < 1f || canvasSize.y < 1f) canvasSize = new Vector2(1280f, 720f);

        float width = Mathf.Min(canvasSize.x - 24f, 620f);
        float height = Mathf.Min(canvasSize.y - 24f, 680f);
        width = Mathf.Max(width, 260f);
        height = Mathf.Max(height, 300f);

        panel.sizeDelta = new Vector2(width, height);
        border.sizeDelta = new Vector2(width + 6f, height + 6f);
        StoreUITheme.Center(panel);
        StoreUITheme.Center(border);

        StoreUITheme.SetTopLeft(closeRect, width - 60f, 12f, 46f, 46f);

        float tabTop = 16f;
        float tabHeight = 48f;
        StoreUITheme.SetTopLeft(tabsRow, 26f, tabTop, width - 100f, tabHeight);
        RefreshTabs();

        float contentTop = mode == Mode.Profile ? 22f : 76f;
        float availableHeight = Mathf.Max(80f, height - contentTop - 18f);
        float contentWidth = width - 52f;
        float neededHeight = GetContentHeight(mode);

        StoreUITheme.SetTopLeft(scrollRoot, 26f, contentTop, contentWidth, availableHeight);

        float contentHeight = Mathf.Max(availableHeight, neededHeight);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(0f, contentHeight);

        SetViewSize(signInView, contentWidth, neededHeight);
        SetViewSize(registerView, contentWidth, neededHeight);
        SetViewSize(profileView, contentWidth, neededHeight);

        LayoutSignIn(contentWidth);
        LayoutRegister(contentWidth);
        LayoutProfile(contentWidth);

        if (scroll != null)
            scroll.vertical = contentHeight > availableHeight + 0.5f;
    }

    static float GetContentHeight(Mode mode)
    {
        if (mode == Mode.Register) return 592f;
        if (mode == Mode.Profile) return 460f;
        return 458f;
    }

    static void SetViewSize(RectTransform view, float width, float height)
    {
        if (view == null) return;
        view.anchorMin = new Vector2(0f, 1f);
        view.anchorMax = new Vector2(0f, 1f);
        view.pivot = new Vector2(0f, 1f);
        view.anchoredPosition = Vector2.zero;
        view.sizeDelta = new Vector2(width, height);
        view.localScale = Vector3.one;
    }

    void LayoutSignIn(float width)
    {
        if (signInView == null) return;

        StoreUITheme.SetTopLeft(titleSignIn.rectTransform, 0f, 0f, width, 42f);
        StoreUITheme.SetTopLeft(subtitleSignIn.rectTransform, 0f, 46f, width, 40f);

        StoreUITheme.SetTopLeft(labelLoginEmail.rectTransform, 0f, 88f, width, 20f);
        StoreUITheme.SetTopLeft(loginEmail.GetComponent<RectTransform>(), 0f, 110f, width, 54f);

        StoreUITheme.SetTopLeft(labelLoginPassword.rectTransform, 0f, 178f, width, 20f);
        StoreUITheme.SetTopLeft(loginPassword.GetComponent<RectTransform>(), 0f, 200f, width, 54f);

        StoreUITheme.SetTopLeft(loginError.rectTransform, 0f, 264f, width, 42f);
        StoreUITheme.SetTopLeft(loginSubmit.GetComponent<RectTransform>(), 0f, 310f, width, 56f);
        StoreUITheme.SetTopLeft(loginSwitch.GetComponent<RectTransform>(), 0f, 378f, width, 40f);
        StoreUITheme.SetTopLeft(loginNote.rectTransform, 0f, 424f, width, 24f);
    }

    void LayoutRegister(float width)
    {
        if (registerView == null) return;

        StoreUITheme.SetTopLeft(titleRegister.rectTransform, 0f, 0f, width, 42f);
        StoreUITheme.SetTopLeft(subtitleRegister.rectTransform, 0f, 46f, width, 40f);

        StoreUITheme.SetTopLeft(labelRegisterName.rectTransform, 0f, 92f, width, 20f);
        StoreUITheme.SetTopLeft(registerName.GetComponent<RectTransform>(), 0f, 114f, width, 52f);

        StoreUITheme.SetTopLeft(labelRegisterEmail.rectTransform, 0f, 176f, width, 20f);
        StoreUITheme.SetTopLeft(registerEmail.GetComponent<RectTransform>(), 0f, 198f, width, 52f);

        StoreUITheme.SetTopLeft(labelRegisterPassword.rectTransform, 0f, 260f, width, 20f);
        StoreUITheme.SetTopLeft(registerPassword.GetComponent<RectTransform>(), 0f, 282f, width, 52f);

        StoreUITheme.SetTopLeft(labelRegisterConfirm.rectTransform, 0f, 344f, width, 20f);
        StoreUITheme.SetTopLeft(registerConfirm.GetComponent<RectTransform>(), 0f, 366f, width, 52f);

        StoreUITheme.SetTopLeft(registerError.rectTransform, 0f, 428f, width, 42f);
        StoreUITheme.SetTopLeft(registerSubmit.GetComponent<RectTransform>(), 0f, 474f, width, 56f);
        StoreUITheme.SetTopLeft(registerSwitch.GetComponent<RectTransform>(), 0f, 542f, width, 40f);
    }

    void LayoutProfile(float width)
    {
        if (profileView == null) return;

        float center = width * 0.5f;
        StoreUITheme.SetTopLeft(titleProfile.rectTransform, 0f, 0f, width, 44f);

        StoreUITheme.SetTopLeft(profileAvatarRing, center - 48f, 54f, 96f, 96f);
        StoreUITheme.SetTopLeft(profileAvatar.rectTransform, center - 41f, 61f, 82f, 82f);
        profileInitial.rectTransform.anchorMin = Vector2.zero;
        profileInitial.rectTransform.anchorMax = Vector2.one;
        profileInitial.rectTransform.offsetMin = Vector2.zero;
        profileInitial.rectTransform.offsetMax = Vector2.zero;

        StoreUITheme.SetTopLeft(profileName.rectTransform, 0f, 164f, width, 34f);
        StoreUITheme.SetTopLeft(profileEmail.rectTransform, 0f, 200f, width, 26f);
        StoreUITheme.SetTopLeft(profileJoined.rectTransform, 0f, 226f, width, 22f);

        StoreUITheme.SetTopLeft(profileOrders.rectTransform, 0f, 256f, width, 24f);
        StoreUITheme.SetTopLeft(profileLastOrder.rectTransform, 0f, 282f, width, 24f);

        StoreUITheme.SetTopLeft(profileDivider, 0f, 318f, width, 2f);

        float buttonWidth = Mathf.Min(380f, width);
        float x = (width - buttonWidth) * 0.5f;
        StoreUITheme.SetTopLeft(profileCart.GetComponent<RectTransform>(), x, 338f, buttonWidth, 56f);
        StoreUITheme.SetTopLeft(profileSignOut.GetComponent<RectTransform>(), x, 404f, buttonWidth, 44f);
    }

    // ------------------------------------------------------------------ build

    void Build(Transform parent)
    {
        Root = StoreUITheme.MakeRect("AccountPanel", parent);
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
        BuildTabs();

        scrollRoot = StoreUITheme.MakeRect("ContentScroll", panel);
        var scrollHit = scrollRoot.gameObject.AddComponent<Image>();
        scrollHit.color = new Color(0f, 0f, 0f, 0.001f);
        scrollHit.raycastTarget = true;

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

        content = StoreUITheme.MakeRect("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;

        scroll.viewport = viewport;
        scroll.content = content;

        BuildSignIn();
        BuildRegister();
        BuildProfile();

        // Keep the close button above the scrolling content for input.
        closeRect.SetAsLastSibling();
    }

    RectTransform closeRect;
    Text titleSignIn, subtitleSignIn, labelLoginEmail, labelLoginPassword;
    Button loginSubmit, loginSwitch;
    Text loginNote;
    Text titleRegister, subtitleRegister, labelRegisterName, labelRegisterEmail, labelRegisterPassword, labelRegisterConfirm;
    Button registerSubmit, registerSwitch;
    Text titleProfile;
    RectTransform profileAvatarRing;
    Image profileAvatar;
    RectTransform profileDivider;
    Button profileCart, profileSignOut;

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
        button.onClick.AddListener(owner.OnAuthClosed);

        var glyph = StoreUITheme.MakeText(closeRect, "Glyph", "\u00D7", 34,
            new Color(1f, 0.88f, 0.68f, 0.95f), TextAnchor.MiddleCenter, FontStyle.Bold);
        StoreUITheme.Stretch(glyph.rectTransform);
        glyph.rectTransform.offsetMin = new Vector2(0f, 2f);
        glyph.rectTransform.offsetMax = Vector2.zero;
    }

    void BuildTabs()
    {
        tabsRow = StoreUITheme.MakeRect("Tabs", panel);

        signInTab = StoreUITheme.MakeButton(tabsRow, "SignInTab", "SIGN IN", 16,
            StoreUITheme.ButtonStyle.Ghost, out signInTabText);
        signInTabImage = signInTab.GetComponent<Image>();
        signInTab.onClick.AddListener(delegate { SetMode(Mode.SignIn); });

        registerTab = StoreUITheme.MakeButton(tabsRow, "RegisterTab", "CREATE ACCOUNT", 16,
            StoreUITheme.ButtonStyle.Ghost, out registerTabText);
        registerTabImage = registerTab.GetComponent<Image>();
        registerTab.onClick.AddListener(delegate { SetMode(Mode.Register); });
    }

    void RefreshTabs()
    {
        bool signIn = mode == Mode.SignIn;
        signInTabImage.color = signIn ? StoreUITheme.Accent : new Color(1f, 1f, 1f, 0.065f);
        registerTabImage.color = signIn ? new Color(1f, 1f, 1f, 0.065f) : StoreUITheme.Accent;
        signInTabText.color = signIn ? StoreUITheme.AccentInk : StoreUITheme.TextMuted;
        registerTabText.color = signIn ? StoreUITheme.TextMuted : StoreUITheme.AccentInk;

        var tabRect = tabsRow;
        float gap = 8f;
        float half = (tabRect.sizeDelta.x - gap) * 0.5f;
        StoreUITheme.SetTopLeft(signInTab.GetComponent<RectTransform>(), 0f, 0f, half, 48f);
        StoreUITheme.SetTopLeft(registerTab.GetComponent<RectTransform>(), half + gap, 0f, half, 48f);
    }

    void BuildSignIn()
    {
        signInView = StoreUITheme.MakeRect("SignIn", content);

        titleSignIn = StoreUITheme.MakeText(signInView, "Title", "WELCOME BACK", 28,
            StoreUITheme.TextPrimary, TextAnchor.UpperLeft, FontStyle.Bold);
        subtitleSignIn = StoreUITheme.MakeText(signInView, "Subtitle",
            "SIGN IN SO YOUR CART CAN FOLLOW YOU TO CHECKOUT.", 13,
            StoreUITheme.TextMuted, TextAnchor.UpperLeft, FontStyle.Bold);

        labelLoginEmail = MakeFieldLabel(signInView, "EmailLabel", "EMAIL");
        loginEmail = StoreUITheme.MakeInput(signInView, "Email", "you@example.com", false, 80);
        loginEmail.contentType = InputField.ContentType.EmailAddress;

        labelLoginPassword = MakeFieldLabel(signInView, "PasswordLabel", "PASSWORD");
        loginPassword = StoreUITheme.MakeInput(signInView, "Password", "Your password", true, 64);

        loginError = MakeError(signInView, "LoginError");
        loginSubmit = StoreUITheme.MakeButton(signInView, "SignInButton", "SIGN IN", 17,
            StoreUITheme.ButtonStyle.Accent, out _);
        loginSubmit.onClick.AddListener(SubmitSignIn);

        loginSwitch = StoreUITheme.MakeButton(signInView, "SwitchToRegister",
            "NEW HERE?   CREATE AN ACCOUNT", 14,
            StoreUITheme.ButtonStyle.Link, out _);
        loginSwitch.onClick.AddListener(delegate { SetMode(Mode.Register); });

        loginNote = StoreUITheme.MakeText(signInView, "Note",
            "ACCOUNTS AND CART ARE STORED ON THIS DEVICE.", 12,
            StoreUITheme.TextFaint, TextAnchor.MiddleCenter, FontStyle.Bold);

        loginPassword.onEndEdit.AddListener(delegate
        {
            if (SubmitOnEnterPressed()) SubmitSignIn();
        });
    }

    void BuildRegister()
    {
        registerView = StoreUITheme.MakeRect("Register", content);

        titleRegister = StoreUITheme.MakeText(registerView, "Title", "CREATE ACCOUNT", 28,
            StoreUITheme.TextPrimary, TextAnchor.UpperLeft, FontStyle.Bold);
        subtitleRegister = StoreUITheme.MakeText(registerView, "Subtitle",
            "ONE ACCOUNT FOR EVERY LATE-NIGHT RENTAL.", 13,
            StoreUITheme.TextMuted, TextAnchor.UpperLeft, FontStyle.Bold);

        labelRegisterName = MakeFieldLabel(registerView, "NameLabel", "DISPLAY NAME");
        registerName = StoreUITheme.MakeInput(registerView, "Name", "What should we call you?", false, 24);

        labelRegisterEmail = MakeFieldLabel(registerView, "EmailLabel", "EMAIL");
        registerEmail = StoreUITheme.MakeInput(registerView, "Email", "you@example.com", false, 80);
        registerEmail.contentType = InputField.ContentType.EmailAddress;

        labelRegisterPassword = MakeFieldLabel(registerView, "PasswordLabel", "PASSWORD");
        registerPassword = StoreUITheme.MakeInput(registerView, "Password", "At least 6 characters", true, 64);

        labelRegisterConfirm = MakeFieldLabel(registerView, "ConfirmLabel", "CONFIRM PASSWORD");
        registerConfirm = StoreUITheme.MakeInput(registerView, "Confirm", "Type it again", true, 64);

        registerError = MakeError(registerView, "RegisterError");
        registerSubmit = StoreUITheme.MakeButton(registerView, "RegisterButton", "CREATE ACCOUNT", 17,
            StoreUITheme.ButtonStyle.Accent, out _);
        registerSubmit.onClick.AddListener(SubmitRegister);

        registerSwitch = StoreUITheme.MakeButton(registerView, "SwitchToSignIn",
            "ALREADY HAVE AN ACCOUNT?   SIGN IN", 14,
            StoreUITheme.ButtonStyle.Link, out _);
        registerSwitch.onClick.AddListener(delegate { SetMode(Mode.SignIn); });

        registerConfirm.onEndEdit.AddListener(delegate
        {
            if (SubmitOnEnterPressed()) SubmitRegister();
        });
    }

    void BuildProfile()
    {
        profileView = StoreUITheme.MakeRect("Profile", content);

        titleProfile = StoreUITheme.MakeText(profileView, "Title", "MY ACCOUNT", 28,
            StoreUITheme.TextPrimary, TextAnchor.UpperCenter, FontStyle.Bold);

        profileAvatarRing = StoreUITheme.MakeRect("AvatarRing", profileView);
        var ring = profileAvatarRing.gameObject.AddComponent<Image>();
        ring.sprite = VirtualStoreHUD.RingSprite;
        ring.color = new Color(1f, 0.78f, 0.35f, 0.55f);
        ring.raycastTarget = false;

        var avatarRect = StoreUITheme.MakeRect("Avatar", profileView);
        profileAvatar = avatarRect.gameObject.AddComponent<Image>();
        profileAvatar.sprite = VirtualStoreHUD.CircleSprite;
        profileAvatar.color = new Color(1f, 0.78f, 0.35f, 0.18f);
        profileAvatar.raycastTarget = false;

        profileInitial = StoreUITheme.MakeText(avatarRect, "Initial", "N", 34,
            StoreUITheme.AccentSoft, TextAnchor.MiddleCenter, FontStyle.Bold);

        profileName = StoreUITheme.MakeText(profileView, "Name", "", 24,
            StoreUITheme.TextPrimary, TextAnchor.UpperCenter, FontStyle.Bold);
        profileEmail = StoreUITheme.MakeText(profileView, "Email", "", 15,
            StoreUITheme.TextMuted, TextAnchor.UpperCenter, FontStyle.Bold);
        profileJoined = StoreUITheme.MakeText(profileView, "Joined", "", 12,
            StoreUITheme.TextFaint, TextAnchor.UpperCenter, FontStyle.Bold);

        profileOrders = StoreUITheme.MakeText(profileView, "Orders", "", 14,
            StoreUITheme.AccentSoft, TextAnchor.UpperCenter, FontStyle.Bold);
        profileLastOrder = StoreUITheme.MakeText(profileView, "LastOrder", "", 13,
            StoreUITheme.TextMuted, TextAnchor.UpperCenter, FontStyle.Bold);

        profileDivider = StoreUITheme.MakeRect("Divider", profileView);
        var dividerImage = profileDivider.gameObject.AddComponent<Image>();
        dividerImage.color = new Color(1f, 1f, 1f, 0.12f);
        dividerImage.raycastTarget = false;

        profileCart = StoreUITheme.MakeButton(profileView, "ViewCart", "VIEW CART", 16,
            StoreUITheme.ButtonStyle.Accent, out _);
        profileCart.onClick.AddListener(owner.OnAuthViewCart);

        profileSignOut = StoreUITheme.MakeButton(profileView, "SignOut", "SIGN OUT", 15,
            StoreUITheme.ButtonStyle.Ghost, out _);
        profileSignOut.onClick.AddListener(SignOut);
    }

    // ----------------------------------------------------------------- submit

    void SubmitSignIn()
    {
        ClearError(loginError);

        string error;
        if (StoreAccounts.SignIn(loginEmail.text, loginPassword.text, out error))
        {
            loginPassword.text = "";
            owner.OnAuthSignedIn(false);
            return;
        }

        ShowError(loginError, error);
    }

    void SubmitRegister()
    {
        ClearError(registerError);

        string error;
        bool created = StoreAccounts.Register(registerName.text, registerEmail.text,
            registerPassword.text, registerConfirm.text, out error);

        if (created)
        {
            registerName.text = "";
            registerEmail.text = "";
            registerPassword.text = "";
            registerConfirm.text = "";
            owner.OnAuthSignedIn(true);
            return;
        }

        ShowError(registerError, error);
    }

    void SignOut()
    {
        StoreAccounts.SignOut();
        owner.OnAuthSignedOut();
        SetMode(Mode.SignIn);
    }

    bool SubmitOnEnterPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return UnityEngine.InputSystem.Keyboard.current != null &&
               UnityEngine.InputSystem.Keyboard.current.enterKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
    }

    // ----------------------------------------------------------------- helpers

    static Text MakeFieldLabel(Transform parent, string name, string content)
    {
        return StoreUITheme.MakeText(parent, name, content, 12,
            StoreUITheme.TextFaint, TextAnchor.MiddleLeft, FontStyle.Bold);
    }

    static Text MakeError(Transform parent, string name)
    {
        var label = StoreUITheme.MakeText(parent, name, "", 14,
            StoreUITheme.Danger, TextAnchor.MiddleLeft, FontStyle.Bold);
        label.gameObject.SetActive(false);
        return label;
    }

    static void ShowError(Text label, string message)
    {
        if (label == null) return;
        label.text = message ?? "";
        label.gameObject.SetActive(!string.IsNullOrEmpty(label.text));
    }

    static void ClearError(Text label)
    {
        if (label == null) return;
        label.text = "";
        label.gameObject.SetActive(false);
    }

    void Focus(InputField field)
    {
        if (field == null || FirstPersonController.TouchMode) return;

        var eventSystem = EventSystem.current;
        if (eventSystem != null)
            eventSystem.SetSelectedGameObject(field.gameObject);

        field.ActivateInputField();
    }

    void ClearPasswords()
    {
        if (loginPassword != null) loginPassword.text = "";
        if (registerPassword != null) registerPassword.text = "";
        if (registerConfirm != null) registerConfirm.text = "";
    }
}
