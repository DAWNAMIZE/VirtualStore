using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Renders the selected movie case into a RenderTexture for the product
/// detail panel. The case is lit by a private ring of point lights and can be
/// dragged to rotate; it idles with a slow spin when left alone.
///
/// The rig lives far below the store (y = -400) so it is outside the main
/// camera's far clip and none of its lights can reach the scene.
/// </summary>
[RequireComponent(typeof(RawImage))]
public class ProductPreview : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public int textureSize = 512;
    public float dragSensitivity = 0.55f;
    public float idleSpinSpeed = 14f;
    public float idleDelay = 1.6f;

    public RenderTexture Texture { get { return renderTexture; } }

    [Header("Prefab Rig")]
    [Tooltip("Optional. When set, this prefab is instantiated as the preview stage instead of building one in code.")]
    public GameObject rigPrefab;

    [SerializeField] Camera previewCamera;
    [SerializeField] GameObject rig;
    [SerializeField] Transform caseRoot;
    [SerializeField] MeshRenderer bodyRenderer;
    [SerializeField] MeshRenderer coverRenderer;

    RenderTexture renderTexture;

    float yaw = -26f;
    float pitch = 5f;
    bool visible;
    bool dragging;
    float lastInteraction;

    void Awake()
    {
        CreateRenderTexture();
        EnsureRig();
    }

    void CreateRenderTexture()
    {
        renderTexture = new RenderTexture(textureSize, textureSize, 16, RenderTextureFormat.ARGB32)
        {
            name = "ProductPreviewRT",
            antiAliasing = 4,
            filterMode = FilterMode.Bilinear
        };
        renderTexture.Create();
    }

    void EnsureRig()
    {
        if (rig == null && rigPrefab != null)
        {
            var instance = Instantiate(rigPrefab);
            instance.name = "Product Preview Rig";

            var rigComponent = instance.GetComponent<ProductPreviewRig>();
            if (rigComponent != null && rigComponent.previewCamera != null)
            {
                rig = instance;
                previewCamera = rigComponent.previewCamera;

                if (rigComponent.previewCase != null)
                {
                    caseRoot = rigComponent.previewCase.transform;
                    bodyRenderer = rigComponent.previewCase.bodyRenderer;
                    coverRenderer = rigComponent.previewCase.coverRenderer;
                }
            }
            else
            {
                Destroy(instance);
            }
        }

        if (rig == null)
            BuildRuntimeRig();

        if (previewCamera != null)
        {
            previewCamera.targetTexture = renderTexture;
            previewCamera.enabled = false;
        }

        ApplyRotation();
    }

    void BuildRuntimeRig()
    {
        rig = new GameObject("Product Preview Rig");
        rig.transform.position = new Vector3(0f, -400f, 0f);
        rig.SetActive(false);

        var cameraObject = new GameObject("Preview Camera");
        cameraObject.transform.SetParent(rig.transform, false);
        cameraObject.transform.localPosition = new Vector3(0f, 0.10f, -4.4f);
        cameraObject.transform.LookAt(rig.transform.position + new Vector3(0f, 0.02f, 0f));

        previewCamera = cameraObject.AddComponent<Camera>();
        previewCamera.clearFlags = CameraClearFlags.SolidColor;
        previewCamera.backgroundColor = new Color(0.028f, 0.028f, 0.038f);
        previewCamera.fieldOfView = 30f;
        previewCamera.nearClipPlane = 0.1f;
        previewCamera.farClipPlane = 12f;
        previewCamera.allowHDR = false;
        previewCamera.allowMSAA = true;

        AddPointLight("Preview Key", new Vector3(-1.8f, 2.0f, -2.4f), new Color(1f, 0.93f, 0.84f), 16f, 9f);
        AddPointLight("Preview Fill", new Vector3(2.1f, 0.5f, -1.3f), new Color(0.58f, 0.70f, 1f), 8f, 8f);
        AddPointLight("Preview Rim", new Vector3(0.9f, 1.4f, 2.4f), new Color(1f, 0.42f, 0.28f), 12f, 7f);
        AddPointLight("Preview Top", new Vector3(0f, 2.6f, 0f), new Color(1f, 0.97f, 0.92f), 9f, 6f);

        var caseObject = new GameObject("Preview Case");
        caseObject.transform.SetParent(rig.transform, false);
        caseRoot = caseObject.transform;

        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Body";
        body.transform.SetParent(caseRoot, false);
        body.transform.localScale = new Vector3(1.05f, 1.5f, 0.18f);
        RemoveCollider(body);
        bodyRenderer = body.GetComponent<MeshRenderer>();

        // Unity's quad faces -Z, which is where the preview camera sits.
        var cover = GameObject.CreatePrimitive(PrimitiveType.Quad);
        cover.name = "Cover";
        cover.transform.SetParent(caseRoot, false);
        cover.transform.localPosition = new Vector3(0f, 0f, -0.0925f);
        cover.transform.localScale = new Vector3(0.98f, 1.43f, 1f);
        RemoveCollider(cover);
        coverRenderer = cover.GetComponent<MeshRenderer>();
    }

    void AddPointLight(string name, Vector3 localPosition, Color color, float intensity, float range)
    {
        var lightObject = new GameObject(name);
        lightObject.transform.SetParent(rig.transform, false);
        lightObject.transform.localPosition = localPosition;

        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
    }

    static void RemoveCollider(GameObject go)
    {
        var collider = go.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
    }

    public void Show(MovieCase movie)
    {
        if (rig == null)
            EnsureRig();

        if (rig == null || previewCamera == null)
            return;

        Material body = null;
        if (movie != null)
        {
            body = movie.baseMaterial;
            if (body == null && movie.Renderer != null)
                body = movie.Renderer.sharedMaterial;
        }

        if (bodyRenderer != null) bodyRenderer.sharedMaterial = body;
        if (coverRenderer != null)
            coverRenderer.sharedMaterial = movie != null && movie.posterMaterial != null ? movie.posterMaterial : body;

        yaw = -26f;
        pitch = 5f;
        ApplyRotation();

        visible = true;
        dragging = false;
        lastInteraction = Time.unscaledTime;
        rig.SetActive(true);
        previewCamera.enabled = true;
    }

    public void Hide()
    {
        visible = false;
        dragging = false;
        if (previewCamera != null) previewCamera.enabled = false;
        if (rig != null) rig.SetActive(false);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        dragging = true;
        lastInteraction = Time.unscaledTime;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!visible) return;

        yaw -= eventData.delta.x * dragSensitivity;
        pitch = Mathf.Clamp(pitch + eventData.delta.y * dragSensitivity, -42f, 42f);
        lastInteraction = Time.unscaledTime;
        ApplyRotation();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        dragging = false;
        lastInteraction = Time.unscaledTime;
    }

    void Update()
    {
        if (!visible || dragging) return;
        if (Time.unscaledTime - lastInteraction < idleDelay) return;

        yaw += idleSpinSpeed * Time.unscaledDeltaTime;
        ApplyRotation();
    }

    void ApplyRotation()
    {
        if (caseRoot != null)
            caseRoot.localRotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    void OnDestroy()
    {
        if (previewCamera != null) previewCamera.targetTexture = null;
        if (renderTexture != null)
        {
            renderTexture.Release();
            Destroy(renderTexture);
        }
        if (rig != null) Destroy(rig);
    }
}
