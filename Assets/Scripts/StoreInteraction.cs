using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Raycasts from the centre of the screen, highlights the movie case being
/// looked at and feeds its details to the HUD after a short dwell time.
///
/// Clicking (desktop) or tapping (touch) a focused case opens the product
/// detail panel. Highlighting swaps the renderer to a shared emissive copy of
/// its base material; copies are cached per base material (8 in total) so the
/// runtime never accumulates one material instance per movie case.
/// </summary>
public class StoreInteraction : MonoBehaviour
{
    public Camera viewCamera;
    public VirtualStoreHUD hud;
    public ProductDetailUI detail;
    public float distance = 3.6f;
    public float dwellTime = 0.3f;

    [Header("Hover To Inspect")]
    [Tooltip("Loading a case by holding it in the centre of the view opens the detail panel.")]
    public bool openOnHover = true;
    [Tooltip("Seconds the player must hold a case in view before the panel opens.")]
    public float hoverOpenDelay = 0.65f;
    [Tooltip("Prevents the panel from opening while the player is walking past a shelf.")]
    public bool requireStillWhenHovering = true;
    public float stillSpeedThreshold = 0.4f;

    static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    static readonly Dictionary<Material, Material> HighlightCache = new Dictionary<Material, Material>();

    FirstPersonController controller;
    MovieCase current;
    float dwell;
    bool hoverConsumed;

    Vector2 touchStart;
    float touchStartTime;
    bool touchCandidate;

    void Awake()
    {
        if (viewCamera == null) viewCamera = GetComponentInChildren<Camera>();
        if (hud == null) hud = GetComponent<VirtualStoreHUD>();
        if (detail == null) detail = FindFirstObjectByType<ProductDetailUI>();
        controller = GetComponent<FirstPersonController>();
    }

    void Update()
    {
        if (viewCamera == null) return;

        if (ProductDetailUI.IsOpen || StoreFrontUI.BlocksPlayerInput)
        {
            if (hud != null) hud.SetFocus(null, 0f);
            return;
        }

        MovieCase hitCase = null;

        if (Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward,
                out RaycastHit hit, distance, ~0, QueryTriggerInteraction.Ignore))
        {
            hitCase = hit.collider.GetComponentInParent<MovieCase>();
        }

        if (hitCase != current)
        {
            ClearHighlight(current);
            current = hitCase;
            dwell = 0f;
            hoverConsumed = false;
        }

        if (current != null)
        {
            dwell += Time.deltaTime;
            if (dwell > 0.08f)
                ApplyHighlight(current);
        }

        float loadTime = openOnHover ? hoverOpenDelay : dwellTime;

        if (hud != null)
            hud.SetFocus(current, dwell / Mathf.Max(0.01f, loadTime));

        if (CanAutoOpen())
            OpenDetail();

        HandleSelectInput();
    }

    // --------------------------------------------------------------- selecting

    void HandleSelectInput()
    {
        if (current == null) return;
        if (hud != null && hud.BlocksWorldInput) return;

#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (controller != null && controller.IsCursorLocked)
                OpenDetail();
        }

        var touchscreen = Touchscreen.current;
        if (touchscreen == null) return;

        var touch = touchscreen.primaryTouch;
        int fingerId = touch.touchId.ReadValue();

        if (touch.press.wasPressedThisFrame)
        {
            touchCandidate = !IsPointerOverUI(fingerId);
            touchStart = touch.position.ReadValue();
            touchStartTime = Time.unscaledTime;
        }
        else if (touchCandidate && touch.press.isPressed)
        {
            if (Vector2.Distance(touch.position.ReadValue(), touchStart) > 26f)
                touchCandidate = false;
        }
        else if (touchCandidate && touch.press.wasReleasedThisFrame)
        {
            touchCandidate = false;
            if (Time.unscaledTime - touchStartTime < 0.5f)
                OpenDetail();
        }
#else
        if (!FirstPersonController.TouchMode)
        {
            if (Input.GetMouseButtonDown(0) && controller != null && controller.IsCursorLocked)
                OpenDetail();
            return;
        }

        if (Input.touchCount != 1) return;

        Touch legacyTouch = Input.GetTouch(0);
        if (legacyTouch.phase == TouchPhase.Began)
        {
            touchCandidate = !IsPointerOverUI(legacyTouch.fingerId);
            touchStart = legacyTouch.position;
            touchStartTime = Time.unscaledTime;
        }
        else if (touchCandidate && legacyTouch.phase == TouchPhase.Moved)
        {
            if (Vector2.Distance(legacyTouch.position, touchStart) > 26f)
                touchCandidate = false;
        }
        else if (touchCandidate && (legacyTouch.phase == TouchPhase.Ended || legacyTouch.phase == TouchPhase.Canceled))
        {
            touchCandidate = false;
            if (Time.unscaledTime - touchStartTime < 0.5f)
                OpenDetail();
        }
#endif
    }

    bool CanAutoOpen()
    {
        if (!openOnHover || hoverConsumed || current == null || detail == null) return false;
        if (hud != null && hud.BlocksWorldInput) return false;
        if (dwell < hoverOpenDelay) return false;
        if (!detail.CanOpen) return false;

        if (requireStillWhenHovering && controller != null &&
            controller.PlanarSpeed > stillSpeedThreshold)
            return false;

        return true;
    }

    void OpenDetail()
    {
        if (current == null || detail == null || !detail.CanOpen) return;

        // A case should only load once per focus; look away to re-arm it.
        hoverConsumed = true;
        dwell = 0f;
        detail.Open(current);
    }

    static bool IsPointerOverUI(int pointerId)
    {
        var eventSystem = EventSystem.current;
        return eventSystem != null && eventSystem.IsPointerOverGameObject(pointerId);
    }

    // -------------------------------------------------------------- highlighting

    static Material GetHighlightMaterial(Material baseMaterial)
    {
        if (baseMaterial == null) return null;

        if (HighlightCache.TryGetValue(baseMaterial, out Material cached) && cached != null)
            return cached;

        var highlight = new Material(baseMaterial)
        {
            name = baseMaterial.name + "_Highlight"
        };
        highlight.EnableKeyword("_EMISSION");
        highlight.SetColor(EmissionColorId, new Color(1f, 0.84f, 0.55f) * 0.65f);
        HighlightCache[baseMaterial] = highlight;
        return highlight;
    }

    void ApplyHighlight(MovieCase movieCase)
    {
        var renderer = movieCase.Renderer;
        if (renderer == null) return;

        if (movieCase.baseMaterial == null)
            movieCase.baseMaterial = renderer.sharedMaterial;

        Material highlight = GetHighlightMaterial(movieCase.baseMaterial);
        if (highlight != null && renderer.sharedMaterial != highlight)
            renderer.sharedMaterial = highlight;
    }

    void ClearHighlight(MovieCase movieCase)
    {
        if (movieCase == null) return;

        var renderer = movieCase.Renderer;
        if (renderer == null || movieCase.baseMaterial == null) return;

        if (renderer.sharedMaterial != movieCase.baseMaterial)
            renderer.sharedMaterial = movieCase.baseMaterial;
    }
}
