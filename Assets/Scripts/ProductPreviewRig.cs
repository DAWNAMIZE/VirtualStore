using UnityEngine;

/// <summary>
/// Root of the 3D inspection stage: a private camera, its lights and the case
/// being inspected. ProductPreview instantiates this prefab when the panel
/// opens, far below the store so its lights can never reach the aisle.
/// </summary>
public class ProductPreviewRig : MonoBehaviour
{
    public Camera previewCamera;
    public ProductPreviewCase previewCase;
}
