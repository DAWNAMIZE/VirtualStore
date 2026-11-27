using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Builds and drives the in-game UI at runtime: crosshair, focus prompt,
/// control hints, start overlay and the mobile virtual joystick.
/// Using runtime-built uGUI keeps the scene light and avoids prefab churn.
/// </summary>
public class VirtualStoreHUD : MonoBehaviour
{
    public static VirtualStoreHUD Instance { get; private set; }

    public MobileJoystick Joystick { get; private set; }

    /// <summary>True while the start overlay is up and world input should be ignored.</summary>
    public bool BlocksWorldInput
    {
        get { return startOverlay != null && startOverlay.activeSelf; }
    }

    public static Sprite RoundedSprite { get { return GetRoundedSprite(); } }
    public static Sprite CircleSprite { get { return GetCircleSprite(); } }
    public static Sprite RingSprite { get { return GetRingSprite(); } }

    static Font cachedFont;

    public static Font UIFont
    {
        get
        {
            if (cachedFont == null)
            {
                cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (cachedFont == null)
                    cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            return cachedFont;
        }
    }

    static Sprite circleSprite;
    static Sprite ringSprite;
    static Sprite roundedSprite;

    Canvas canvas;
    RectTransform canvasRect;
    RectTransform joystickRoot;
    RectTransform joystickOutline;
    RectTransform joystickKnob;
    RectTransform joystickCore;
    GameObject crosshairRoot;
    Image crosshairDot;
    Image crosshairRing;
    CanvasGroup promptGroup;
    RectTransform promptRect;
    Text promptTitle;
    Text promptMeta;
    Text promptAction;
    CanvasGroup hintGroup;
    Text hintText;
    GameObject hintRoot;
    Text brandText;
    GameObject brandRoot;
    GameObject startOverlay;
    Text startTitle;
    Text startSubtitle;
    Text startControls;
    Text enterText;
    bool worldHidden;
    Vector2 lastCanvasSize;

    float promptTargetAlpha;
    float hintTimer = 11f;
    Color defaultAccent = new Color(1f, 0.78f, 0.35f);
    Color currentAccent;

    void Awake()
    {
        Instance = this;
        EnsureEventSystem();
        BuildUI();
    }

    void Update()
    {
        if (canvasRect != null)
        {
            Vector2 size = canvasRect.rect.size;
            if (size.x > 1f && Vector2.Distance(size, lastCanvasSize) > 1f)
                ApplyResponsiveLayout();
        }

        if (promptGroup != null)
            promptGroup.alpha = Mathf.MoveTowards(promptGroup.alpha, promptTargetAlpha, Time.unscaledDeltaTime * 7f);

        if (hintGroup != null)
        {
            hintTimer -= Time.unscaledDeltaTime;
            hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, hintTimer > 0f ? 0.9f : 0f, Time.unscaledDeltaTime * 1.4f);
        }

        if (startOverlay != null && startOverlay.activeSelf)
        {
            if (enterText != null)
                enterText.color = new Color(1f, 0.82f, 0.45f, 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3.2f));

            if (AnyInputPressed())
                startOverlay.SetActive(false);
        }

        if (joystickRoot != null && !worldHidden && !joystickRoot.gameObject.activeSelf && FirstPersonController.AnyTouchPressed)
            joystickRoot.gameObject.SetActive(true);
    }

    /// <summary>
    /// Hides the in-world HUD (crosshair, prompt, hint, brand, joystick) while a
    /// modal panel is open.
    /// </summary>
    public void SetWorldHidden(bool hidden)
    {
        worldHidden = hidden;

        if (crosshairRoot != null) crosshairRoot.SetActive(!hidden);
        if (promptGroup != null) promptGroup.gameObject.SetActive(!hidden);
        if (hintRoot != null) hintRoot.SetActive(!hidden);
        if (brandRoot != null) brandRoot.SetActive(!hidden);

        if (hidden)
        {
            promptTargetAlpha = 0f;
            if (Joystick != null) Joystick.ResetInput();
            if (joystickRoot != null) joystickRoot.gameObject.SetActive(false);
        }
        else if (joystickRoot != null)
        {
            joystickRoot.gameObject.SetActive(FirstPersonController.TouchCapable);
        }
    }

    /// <summary>Called every frame by the interaction system.</summary>
    public void SetFocus(MovieCase movieCase, float progress)
    {
        bool hasFocus = movieCase != null;
        promptTargetAlpha = hasFocus ? 1f : 0f;

        if (hasFocus)
        {
            if (promptTitle != null) promptTitle.text = movieCase.title;
            if (promptMeta != null) promptMeta.text = movieCase.genre + "   \u00B7   " + movieCase.year;

            currentAccent = movieCase.accent.a > 0.01f ? movieCase.accent : defaultAccent;

            if (crosshairDot != null)
                crosshairDot.color = Color.Lerp(Color.white, currentAccent, 0.85f);
            if (crosshairRing != null)
                crosshairRing.color = new Color(currentAccent.r, currentAccent.g, currentAccent.b, 0.9f);
            if (promptAction != null)
                promptAction.color = new Color(currentAccent.r, currentAccent.g, currentAccent.b, 0.9f);
        }
        else
        {
            if (crosshairDot != null)
                crosshairDot.color = new Color(1f, 1f, 1f, 0.8f);
            if (crosshairRing != null)
                crosshairRing.color = new Color(1f, 1f, 1f, 0.22f);
            if (promptAction != null)
                promptAction.color = new Color(1f, 0.78f, 0.35f, 0.9f);
        }

        if (crosshairRing != null)
            crosshairRing.fillAmount = Mathf.Clamp01(progress);
    }

    public void ShowHint(string text, float seconds = 8f)
    {
        if (hintGroup == null) return;
        var hintText = hintGroup.GetComponent<Text>();
        if (hintText != null) hintText.text = text;
        hintTimer = seconds;
    }

    void BuildUI()
    {
        var canvasGo = new GameObject("VirtualStoreUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        canvasRect = canvasGo.GetComponent<RectTransform>();
        StoreUIScale.Apply(canvasGo.GetComponent<CanvasScaler>());

        BuildCrosshair();
        BuildPrompt();
        BuildHint();
        BuildBrand();
        BuildJoystick();
        BuildStartOverlay();

        ApplyResponsiveLayout();
    }

    void BuildCrosshair()
    {
        var root = CreateRect("Crosshair", canvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f));
        crosshairRoot = root.gameObject;

        var ringRt = CreateRect("FocusRing", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(34f, 34f));
        crosshairRing = ringRt.gameObject.AddComponent<Image>();
        crosshairRing.sprite = GetRingSprite();
        crosshairRing.color = new Color(1f, 1f, 1f, 0.22f);
        crosshairRing.type = Image.Type.Filled;
        crosshairRing.fillMethod = Image.FillMethod.Radial360;
        crosshairRing.fillOrigin = (int)Image.Origin360.Top;
        crosshairRing.fillClockwise = true;
        crosshairRing.fillAmount = 0f;
        crosshairRing.raycastTarget = false;

        var dotRt = CreateRect("Dot", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f));
        crosshairDot = dotRt.gameObject.AddComponent<Image>();
        crosshairDot.sprite = GetCircleSprite();
        crosshairDot.color = new Color(1f, 1f, 1f, 0.8f);
        crosshairDot.raycastTarget = false;
    }

    void BuildPrompt()
    {
        var panel = CreateRect("FocusPrompt", canvas.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(620f, 128f));
        promptRect = panel;

        var background = panel.gameObject.AddComponent<Image>();
        background.sprite = GetRoundedSprite();
        background.type = Image.Type.Sliced;
        background.color = new Color(0.02f, 0.02f, 0.03f, 0.74f);
        background.raycastTarget = false;

        promptGroup = panel.gameObject.AddComponent<CanvasGroup>();
        promptGroup.alpha = 0f;
        promptGroup.blocksRaycasts = false;
        promptGroup.interactable = false;

        var accentLine = CreateRect("Accent", panel, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 3f));
        var accentImage = accentLine.gameObject.AddComponent<Image>();
        accentImage.color = new Color(1f, 0.62f, 0.2f, 0.9f);
        accentImage.raycastTarget = false;

        promptTitle = CreateText(panel, "Title", "", 34, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        promptTitle.resizeTextForBestFit = true;
        promptTitle.resizeTextMinSize = 20;
        promptTitle.resizeTextMaxSize = 34;
        var titleRt = promptTitle.rectTransform;
        titleRt.anchorMin = new Vector2(0f, 0.52f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.offsetMin = new Vector2(16f, 0f);
        titleRt.offsetMax = new Vector2(-16f, -10f);

        promptMeta = CreateText(panel, "Meta", "", 19, new Color(0.9f, 0.9f, 0.92f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
        var metaRt = promptMeta.rectTransform;
        metaRt.anchorMin = new Vector2(0f, 0.28f);
        metaRt.anchorMax = new Vector2(1f, 0.56f);
        metaRt.offsetMin = new Vector2(16f, 0f);
        metaRt.offsetMax = new Vector2(-16f, 0f);

        promptAction = CreateText(panel, "Action", FirstPersonController.TouchCapable ? "TAP TO VIEW" : "HOLD GAZE OR CLICK TO VIEW", 15,
            new Color(1f, 0.82f, 0.45f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
        var actionRt = promptAction.rectTransform;
        actionRt.anchorMin = new Vector2(0f, 0f);
        actionRt.anchorMax = new Vector2(1f, 0.3f);
        actionRt.offsetMin = new Vector2(16f, 6f);
        actionRt.offsetMax = new Vector2(-16f, 0f);
    }

    void BuildHint()
    {
        var hint = CreateText(canvas.transform, "Hint", "", 19, new Color(1f, 1f, 1f, 0.98f), TextAnchor.MiddleCenter, FontStyle.Bold);
        hintText = hint;
        var rt = hint.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -70f);
        rt.sizeDelta = new Vector2(1180f, 40f);

        var shadow = hint.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        shadow.effectDistance = new Vector2(2f, -2f);

        hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
        hintGroup.alpha = 0f;
        hintGroup.blocksRaycasts = false;
        hintRoot = hint.gameObject;

        hint.text = FirstPersonController.TouchCapable
            ? "LEFT STICK TO MOVE   \u00B7   DRAG TO LOOK   \u00B7   TAP A CASE TO INSPECT   \u00B7   TAP CART TO CHECK OUT"
            : "WASD / ARROWS TO MOVE   \u00B7   MOUSE TO LOOK   \u00B7   HOLD GAZE ON A CASE TO INSPECT   \u00B7   C CART   \u00B7   L ACCOUNT";
    }

    void BuildBrand()
    {
        var brand = CreateText(canvas.transform, "Brand", "CAMAANSTORES  \u00B7  AISLE 03", 18,
            new Color(1f, 0.87f, 0.64f, 0.85f), TextAnchor.UpperLeft, FontStyle.Bold);
        brandText = brand;
        var rt = brand.rectTransform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(22f, -20f);
        rt.sizeDelta = new Vector2(620f, 30f);
        brandRoot = brand.gameObject;
    }

    void BuildJoystick()
    {
        joystickRoot = CreateRect("Joystick", canvas.transform, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(170f, 170f), new Vector2(280f, 280f));

        var background = joystickRoot.gameObject.AddComponent<Image>();
        background.sprite = GetCircleSprite();
        background.color = new Color(1f, 1f, 1f, 0.16f);
        background.raycastTarget = true;

        joystickOutline = CreateRect("Outline", joystickRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(238f, 238f));
        var outline = joystickOutline.gameObject.AddComponent<Image>();
        outline.sprite = GetRingSprite();
        outline.color = new Color(1f, 1f, 1f, 0.38f);
        outline.raycastTarget = false;

        joystickKnob = CreateRect("Knob", joystickRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(116f, 116f));
        var knob = joystickKnob.gameObject.AddComponent<Image>();
        knob.sprite = GetCircleSprite();
        knob.color = new Color(1f, 1f, 1f, 0.48f);
        knob.raycastTarget = false;

        joystickCore = CreateRect("KnobCore", joystickKnob, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));
        var inner = joystickCore.gameObject.AddComponent<Image>();
        inner.sprite = GetCircleSprite();
        inner.color = new Color(1f, 0.87f, 0.64f, 0.6f);
        inner.raycastTarget = false;

        Joystick = joystickRoot.gameObject.AddComponent<MobileJoystick>();
        Joystick.background = joystickRoot;
        Joystick.knob = joystickKnob;
        Joystick.radius = 96f;

        joystickRoot.gameObject.SetActive(FirstPersonController.TouchCapable);
    }

    void BuildStartOverlay()
    {
        var overlay = CreateRect("StartOverlay", canvas.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var background = overlay.gameObject.AddComponent<Image>();
        background.color = new Color(0.012f, 0.012f, 0.016f, 0.96f);
        background.raycastTarget = false;
        startOverlay = overlay.gameObject;

        startTitle = CreateText(overlay, "Title", "CAMAANSTORES", 68, new Color(1f, 0.80f, 0.40f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
        startTitle.resizeTextForBestFit = true;
        startTitle.resizeTextMinSize = 30;
        startTitle.resizeTextMaxSize = 68;
        SetOverlayRect(startTitle.rectTransform, 0f, 96f, 1120f);

        startSubtitle = CreateText(overlay, "Subtitle", "A  L A T E   N I G H T   V I D E O   S T O R E", 21,
            new Color(0.92f, 0.92f, 0.96f, 0.95f), TextAnchor.MiddleCenter, FontStyle.Bold);
        startSubtitle.resizeTextForBestFit = true;
        startSubtitle.resizeTextMinSize = 12;
        startSubtitle.resizeTextMaxSize = 21;
        SetOverlayRect(startSubtitle.rectTransform, 0f, 32f, 1120f);

        string controls = FirstPersonController.TouchCapable
            ? "LEFT STICK TO MOVE   \u00B7   DRAG THE RIGHT SIDE TO LOOK"
            : "WASD TO MOVE   \u00B7   MOUSE TO LOOK   \u00B7   SHIFT TO RUN";

        startControls = CreateText(overlay, "Controls", controls, 23, new Color(1f, 1f, 1f, 0.95f), TextAnchor.MiddleCenter, FontStyle.Bold);
        startControls.resizeTextForBestFit = true;
        startControls.resizeTextMinSize = 13;
        startControls.resizeTextMaxSize = 23;
        SetOverlayRect(startControls.rectTransform, 0f, 38f, 1120f);

        enterText = CreateText(overlay, "Enter", FirstPersonController.TouchCapable ? "TAP TO ENTER" : "CLICK TO ENTER", 30,
            new Color(1f, 0.84f, 0.48f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
        enterText.resizeTextForBestFit = true;
        enterText.resizeTextMinSize = 18;
        enterText.resizeTextMaxSize = 30;
        SetOverlayRect(enterText.rectTransform, 0f, 44f, 1120f);
    }

    static void SetOverlayRect(RectTransform rect, float x, float height, float width)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, 0f);
        rect.sizeDelta = new Vector2(width, height);
    }

    // ---------------------------------------------------------- responsive UI

    /// <summary>
    /// Reflows the HUD for the current canvas size. Phones get a narrower,
    /// larger stack; tablets and desktops keep the wide layout.
    /// </summary>
    void ApplyResponsiveLayout()
    {
        if (canvasRect == null) return;

        Vector2 size = canvasRect.rect.size;
        if (size.x < 1f || size.y < 1f) return;

        lastCanvasSize = size;
        bool compact = size.x < 760f;

        if (promptRect != null)
        {
            float promptWidth = Mathf.Min(660f,
                Mathf.Max(260f, Mathf.Min(size.x - 24f, size.x * 0.66f)));
            float promptHeight = Mathf.Clamp(size.y * 0.24f, 104f, 146f);
            promptRect.sizeDelta = new Vector2(promptWidth, promptHeight);
            promptRect.anchoredPosition = new Vector2(0f, compact ? 24f : 46f);
        }

        if (promptTitle != null)
        {
            promptTitle.fontSize = compact ? 26 : 34;
            promptTitle.resizeTextMinSize = compact ? 17 : 22;
            promptTitle.resizeTextMaxSize = compact ? 26 : 34;
        }

        if (promptMeta != null) promptMeta.fontSize = compact ? 17 : 19;
        if (promptAction != null) promptAction.fontSize = compact ? 14 : 15;

        if (hintText != null)
        {
            var hintRt = hintText.rectTransform;
            hintRt.sizeDelta = new Vector2(Mathf.Max(260f, size.x - 28f), compact ? 74f : 42f);
            hintRt.anchoredPosition = new Vector2(0f, compact ? -58f : -70f);
            hintText.fontSize = compact ? 16 : 19;
        }

        if (brandText != null)
        {
            brandText.text = compact ? "CAMAANSTORES" : "CAMAANSTORES  \u00B7  AISLE 03";
            brandText.fontSize = compact ? (size.x < 360f ? 13 : 15) : 18;
            brandText.rectTransform.sizeDelta = new Vector2(Mathf.Max(160f, size.x - 40f), 30f);
            brandText.rectTransform.anchoredPosition = new Vector2(compact ? 14f : 22f, compact ? -14f : -20f);
        }

        // Centre the start-screen stack so it fits short landscape phones.
        float titleHeight = Mathf.Min(96f, size.y * 0.26f);
        float subtitleHeight = compact ? 26f : 32f;
        float controlsHeight = compact ? 54f : 42f;
        float enterHeight = compact ? 44f : 48f;
        float gapTitle = compact ? 6f : 8f;
        float gapSubtitle = compact ? 18f : 30f;
        float gapControls = compact ? 14f : 26f;

        float total = titleHeight + gapTitle + subtitleHeight + gapSubtitle +
                      controlsHeight + gapControls + enterHeight;
        float top = total * 0.5f;

        if (startTitle != null)
        {
            startTitle.rectTransform.sizeDelta = new Vector2(Mathf.Max(240f, size.x - 28f), titleHeight);
            startTitle.rectTransform.anchoredPosition = new Vector2(0f, top - titleHeight * 0.5f);
            startTitle.resizeTextMinSize = compact ? 26 : 34;
            startTitle.resizeTextMaxSize = compact ? 56 : 68;
            top -= titleHeight + gapTitle;
        }

        if (startSubtitle != null)
        {
            startSubtitle.rectTransform.sizeDelta = new Vector2(Mathf.Max(240f, size.x - 32f), subtitleHeight);
            startSubtitle.rectTransform.anchoredPosition = new Vector2(0f, top - subtitleHeight * 0.5f);
            startSubtitle.resizeTextMinSize = compact ? 11 : 13;
            startSubtitle.resizeTextMaxSize = compact ? 18 : 21;
            top -= subtitleHeight + gapSubtitle;
        }

        if (startControls != null)
        {
            startControls.rectTransform.sizeDelta = new Vector2(Mathf.Max(240f, size.x - 32f), controlsHeight);
            startControls.rectTransform.anchoredPosition = new Vector2(0f, top - controlsHeight * 0.5f);
            startControls.resizeTextMinSize = compact ? 12 : 14;
            startControls.resizeTextMaxSize = compact ? 19 : 23;
            top -= controlsHeight + gapControls;
        }

        if (enterText != null)
        {
            enterText.rectTransform.sizeDelta = new Vector2(Mathf.Max(240f, size.x - 32f), enterHeight);
            enterText.rectTransform.anchoredPosition = new Vector2(0f, top - enterHeight * 0.5f);
            enterText.resizeTextMinSize = compact ? 17 : 20;
            enterText.resizeTextMaxSize = compact ? 26 : 30;
        }

        if (joystickRoot != null)
        {
            // The HUD now uses density-independent units, so a fixed 280-unit
            // stick would swallow a phone screen. Size it from the short edge.
            float shortEdge = Mathf.Min(size.x, size.y);
            float stick = Mathf.Clamp(shortEdge * 0.38f, 132f, 280f);
            float margin = Mathf.Clamp(shortEdge * 0.04f, 12f, 30f);

            joystickRoot.sizeDelta = new Vector2(stick, stick);
            joystickRoot.anchoredPosition = new Vector2(stick * 0.5f + margin, stick * 0.5f + margin);

            if (joystickOutline != null)
                joystickOutline.sizeDelta = new Vector2(stick * 0.85f, stick * 0.85f);
            if (joystickKnob != null)
                joystickKnob.sizeDelta = new Vector2(stick * 0.42f, stick * 0.42f);
            if (joystickCore != null)
                joystickCore.sizeDelta = new Vector2(stick * 0.22f, stick * 0.22f);
            if (Joystick != null)
                Joystick.radius = stick * 0.34f;
        }
    }

    // ------------------------------------------------------------------ helpers

    static bool AnyInputPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) return true;
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
        return false;
#else
        return Input.anyKeyDown || Input.GetMouseButtonDown(0) || Input.touchCount > 0;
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

    static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = size;
        return rt;
    }

    static Text CreateText(Transform parent, string name, string content, int size, Color color, TextAnchor anchor, FontStyle style)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);

        var text = go.AddComponent<Text>();
        text.font = UIFont;
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = anchor;
        text.fontStyle = style;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    static Sprite GetCircleSprite()
    {
        if (circleSprite != null) return circleSprite;

        // Prefer the authored sprite so prefab-based UI can serialize it.
        circleSprite = Resources.Load<Sprite>("UI/Circle");
        if (circleSprite != null) return circleSprite;

        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size * size];
        float center = (size - 1) * 0.5f;
        float radius = center - 1f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01((radius - distance) / 1.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        circleSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        return circleSprite;
    }

    static Sprite GetRingSprite()
    {
        if (ringSprite != null) return ringSprite;

        ringSprite = Resources.Load<Sprite>("UI/Ring");
        if (ringSprite != null) return ringSprite;

        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size * size];
        float center = (size - 1) * 0.5f;
        float outer = center - 1f;
        float inner = outer * 0.80f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center;
                float dy = y - center;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01((outer - distance) / 1.5f) * Mathf.Clamp01((distance - inner) / 1.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        ringSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        return ringSprite;
    }

    static Sprite GetRoundedSprite()
    {
        if (roundedSprite != null) return roundedSprite;

        roundedSprite = Resources.Load<Sprite>("UI/Rounded");
        if (roundedSprite != null) return roundedSprite;

        const int size = 64;
        const int radius = 18;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Max(0f, Mathf.Abs(x - (size - 1) * 0.5f) - (size * 0.5f - radius));
                float py = Mathf.Max(0f, Mathf.Abs(y - (size - 1) * 0.5f) - (size * 0.5f - radius));
                float distance = Mathf.Sqrt(px * px + py * py);
                float alpha = Mathf.Clamp01((radius - distance) / 1.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        roundedSprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(radius, radius, radius, radius));
        return roundedSprite;
    }
}
