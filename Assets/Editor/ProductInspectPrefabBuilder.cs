using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Creates the reusable pieces of the product inspection feature:
///   Assets/Resources/UI/*      rounded, circle and ring sprites
///   Assets/Prefabs/PreviewCase.prefab       the 3D VHS case on the left
///   Assets/Prefabs/ProductPreviewRig.prefab camera + lights + case
///   Assets/Prefabs/ProductInspectUI.prefab  full modal panel
///   Assets/Prefabs/MovieCase.prefab         shelf item template
///
/// Menu: Tools > Virtual Store > Create Product Inspect Prefabs
/// </summary>
public static class ProductInspectPrefabBuilder
{
    const string PrefabFolder = "Assets/Prefabs";
    const string SpriteFolder = "Assets/Resources/UI";
    const string CaseMaterialPath = "Assets/Materials/Case_00.mat";

    const string PreviewCasePath = PrefabFolder + "/PreviewCase.prefab";
    const string PreviewRigPath = PrefabFolder + "/ProductPreviewRig.prefab";
    const string InspectUiPath = PrefabFolder + "/ProductInspectUI.prefab";
    const string MovieCasePath = PrefabFolder + "/MovieCase.prefab";

    [MenuItem("Tools/Virtual Store/Assign Missing Case Posters", priority = 6)]
    public static void AssignMissingCasePosters()
    {
        var posters = new Material[5];
        for (int i = 0; i < posters.Length; i++)
            posters[i] = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Poster_0" + (i + 1) + ".mat");

        var cases = Object.FindObjectsByType<MovieCase>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        int assigned = 0;

        foreach (var movie in cases)
        {
            if (movie.posterMaterial != null) continue;

            int index = (int)(StableHash(movie.title + "|" + movie.year) % (uint)posters.Length);
            movie.posterMaterial = posters[index];
            assigned++;
        }

        if (assigned > 0)
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        }

        Debug.Log("[Virtual Store] Assigned poster materials to " + assigned + " movie cases.");
    }

    static uint StableHash(string value)
    {
        uint hash = 2166136261u;
        for (int i = 0; i < value.Length; i++)
        {
            hash ^= value[i];
            hash *= 16777619u;
        }
        return hash;
    }

    [MenuItem("Tools/Virtual Store/Create Product Inspect Prefabs", priority = 5)]
    public static void CreateAll()
    {
        EnsureFolder("Assets", "Prefabs");
        EnsureFolder("Assets", "Resources");
        EnsureFolder("Assets/Resources", "UI");

        CreateSprites();

        GameObject previewCase = CreatePreviewCase();
        GameObject previewRig = CreatePreviewRig(previewCase);
        CreateInspectUi(previewRig);
        CreateMovieCase();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[Virtual Store] Product inspection prefabs created in " + PrefabFolder);
    }

    // ------------------------------------------------------------------ sprites

    static void CreateSprites()
    {
        CreateSpriteAsset("Rounded", 64, RoundedPixels(64, 18), new Vector4(18f, 18f, 18f, 18f));
        CreateSpriteAsset("Circle", 128, CirclePixels(128), Vector4.zero);
        CreateSpriteAsset("Ring", 128, RingPixels(128), Vector4.zero);
    }

    static Color32[] RoundedPixels(int size, int radius)
    {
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

        return pixels;
    }

    static Color32[] CirclePixels(int size)
    {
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

        return pixels;
    }

    static Color32[] RingPixels(int size)
    {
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
                float alpha = Mathf.Clamp01((outer - distance) / 1.5f) *
                              Mathf.Clamp01((distance - inner) / 1.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }

        return pixels;
    }

    static void CreateSpriteAsset(string name, int size, Color32[] pixels, Vector4 border)
    {
        string path = SpriteFolder + "/" + name + ".png";
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.SetPixels32(pixels);
        texture.Apply();

        File.WriteAllBytes(Path.GetFullPath(path), texture.EncodeToPNG());
        Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError("[Virtual Store] Could not import UI sprite: " + path);
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100f;
        importer.spriteBorder = border;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    // ------------------------------------------------------------------ prefabs

    static GameObject CreatePreviewCase()
    {
        var root = new GameObject("PreviewCase");
        var caseComponent = root.AddComponent<ProductPreviewCase>();

        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Body";
        body.transform.SetParent(root.transform, false);
        body.transform.localScale = new Vector3(1.05f, 1.5f, 0.18f);
        Object.DestroyImmediate(body.GetComponent<Collider>());

        var cover = GameObject.CreatePrimitive(PrimitiveType.Quad);
        cover.name = "Cover";
        cover.transform.SetParent(root.transform, false);
        cover.transform.localPosition = new Vector3(0f, 0f, -0.0925f);
        cover.transform.localScale = new Vector3(0.98f, 1.43f, 1f);
        Object.DestroyImmediate(cover.GetComponent<Collider>());

        Material material = AssetDatabase.LoadAssetAtPath<Material>(CaseMaterialPath);
        body.GetComponent<MeshRenderer>().sharedMaterial = material;
        cover.GetComponent<MeshRenderer>().sharedMaterial = material;

        caseComponent.bodyRenderer = body.GetComponent<MeshRenderer>();
        caseComponent.coverRenderer = cover.GetComponent<MeshRenderer>();

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PreviewCasePath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static GameObject CreatePreviewRig(GameObject previewCasePrefab)
    {
        var root = new GameObject("ProductPreviewRig");
        root.transform.position = new Vector3(0f, -400f, 0f);
        root.SetActive(false);

        var cameraObject = new GameObject("Preview Camera");
        cameraObject.transform.SetParent(root.transform, false);
        cameraObject.transform.localPosition = new Vector3(0f, 0.10f, -4.4f);
        cameraObject.transform.LookAt(root.transform.position + new Vector3(0f, 0.02f, 0f));

        var previewCamera = cameraObject.AddComponent<Camera>();
        previewCamera.clearFlags = CameraClearFlags.SolidColor;
        previewCamera.backgroundColor = new Color(0.028f, 0.028f, 0.038f);
        previewCamera.fieldOfView = 30f;
        previewCamera.nearClipPlane = 0.1f;
        previewCamera.farClipPlane = 12f;
        previewCamera.allowHDR = false;
        previewCamera.allowMSAA = true;
        previewCamera.enabled = false;

        AddLight(root.transform, "Preview Key", new Vector3(-1.8f, 2.0f, -2.4f), new Color(1f, 0.93f, 0.84f), 16f, 9f);
        AddLight(root.transform, "Preview Fill", new Vector3(2.1f, 0.5f, -1.3f), new Color(0.58f, 0.70f, 1f), 8f, 8f);
        AddLight(root.transform, "Preview Rim", new Vector3(0.9f, 1.4f, 2.4f), new Color(1f, 0.42f, 0.28f), 12f, 7f);
        AddLight(root.transform, "Preview Top", new Vector3(0f, 2.6f, 0f), new Color(1f, 0.97f, 0.92f), 9f, 6f);

        var caseInstance = (GameObject)PrefabUtility.InstantiatePrefab(previewCasePrefab);
        caseInstance.transform.SetParent(root.transform, false);

        var rig = root.AddComponent<ProductPreviewRig>();
        rig.previewCamera = previewCamera;
        rig.previewCase = caseInstance.GetComponent<ProductPreviewCase>();

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PreviewRigPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static void AddLight(Transform parent, string name, Vector3 localPosition, Color color, float intensity, float range)
    {
        var lightObject = new GameObject(name);
        lightObject.transform.SetParent(parent, false);
        lightObject.transform.localPosition = localPosition;

        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
    }

    static void CreateInspectUi(GameObject previewRigPrefab)
    {
        var root = new GameObject("ProductInspectUI");
        var detail = root.AddComponent<ProductDetailUI>();
        detail.BuildForPrefab();

        var preview = root.GetComponentInChildren<ProductPreview>(true);
        if (preview != null)
            preview.rigPrefab = previewRigPrefab;

        PrefabUtility.SaveAsPrefabAsset(root, InspectUiPath);
        Object.DestroyImmediate(root);
    }

    static void CreateMovieCase()
    {
        var root = GameObject.CreatePrimitive(PrimitiveType.Cube);
        root.name = "MovieCase";
        root.transform.localScale = new Vector3(0.15f, 0.29f, 0.08f);

        Material material = AssetDatabase.LoadAssetAtPath<Material>(CaseMaterialPath);
        root.GetComponent<MeshRenderer>().sharedMaterial = material;

        var movie = root.AddComponent<MovieCase>();
        movie.title = "NEW RELEASE";
        movie.year = 1987;
        movie.genre = "HORROR";
        movie.accent = new Color(1f, 0.78f, 0.35f);

        PrefabUtility.SaveAsPrefabAsset(root, MovieCasePath);
        Object.DestroyImmediate(root);
    }

    static void EnsureFolder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + child))
            AssetDatabase.CreateFolder(parent, child);
    }
}
