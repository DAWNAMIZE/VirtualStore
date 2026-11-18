using UnityEngine;
using UnityEngine.UI;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

/// <summary>
/// Keeps the interface legible on every display.
///
/// Unity's default 1280x720 ScaleWithScreenSize canvas shrinks badly on phones:
/// a 16px label can end up around 9dp on a high-density screen. This helper
/// instead maps one UI unit to roughly one density-independent pixel (dp on
/// Android, points on iOS, CSS pixels in the browser) and never lets the UI
/// scale below 1:1 on desktop. The result is text that stays the same visual
/// size on a phone, a laptop and a TV.
/// </summary>
public static class StoreUIScale
{
    public const float DesignWidth = 1280f;
    public const float DesignHeight = 720f;

    public static void Apply(CanvasScaler scaler)
    {
        if (scaler == null) return;

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = Resolve();

        var watcher = scaler.GetComponent<StoreUIScaleWatcher>();
        if (watcher == null)
            watcher = scaler.gameObject.AddComponent<StoreUIScaleWatcher>();
        watcher.scaler = scaler;
    }

    /// <summary>Number of screen pixels that one UI unit should occupy.</summary>
    public static float Resolve()
    {
        bool handheld = Application.isMobilePlatform
            || SystemInfo.deviceType == DeviceType.Handheld;

        if (!handheld)
        {
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Touchscreen.current != null)
                handheld = true;
#else
            if (Input.touchSupported && Input.touchCount > 0)
                handheld = true;
#endif
        }

        float dpi = Screen.dpi;

        if (handheld)
        {
            // WebGL reports its canvas in device pixels; native builds report
            // pixels too, but Android/iOS density baselines differ (160 vs 163).
            float baseDpi = Application.platform == RuntimePlatform.WebGLPlayer ? 96f : 160f;
            if (dpi <= 1f) dpi = baseDpi;

            float density = dpi / baseDpi;

#if UNITY_WEBGL && !UNITY_EDITOR
            density = Mathf.Max(density, GetBrowserPixelRatio());
#endif

            return Mathf.Clamp(density, 1f, 4f);
        }

        // Desktop: never smaller than the authored 1:1 size, but still grow
        // with the window and with high-DPI monitors.
        float byScreen = Mathf.Sqrt(
            Mathf.Max(1f, Screen.width / DesignWidth) *
            Mathf.Max(1f, Screen.height / DesignHeight));
        float byDpi = dpi > 1f ? dpi / 96f : 1f;

        return Mathf.Clamp(Mathf.Max(1f, byScreen, byDpi), 1f, 3f);
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    static extern float CamaanStore_GetDevicePixelRatio();

    static float GetBrowserPixelRatio()
    {
        try
        {
            float ratio = CamaanStore_GetDevicePixelRatio();
            if (ratio > 0.1f) return ratio;
        }
        catch
        {
            // Older builds or a stripped plugin: fall back to Screen.dpi.
        }
        return 1f;
    }
#endif
}

/// <summary>Re-applies the canvas scale when the window or orientation changes.</summary>
public class StoreUIScaleWatcher : MonoBehaviour
{
    public CanvasScaler scaler;

    int lastWidth;
    int lastHeight;

    void OnEnable()
    {
        Refresh();
    }

    void Update()
    {
        if (Screen.width != lastWidth || Screen.height != lastHeight)
            Refresh();
    }

    void Refresh()
    {
        lastWidth = Screen.width;
        lastHeight = Screen.height;

        if (scaler != null)
            scaler.scaleFactor = StoreUIScale.Resolve();
    }
}
