using UnityEngine;

/// <summary>
/// Marks the 3D VHS case used by the product inspection preview. Keeping the
/// body and cover renderers on a component lets the preview rig prefab swap or
/// restyle the case without changing ProductPreview.
/// </summary>
public class ProductPreviewCase : MonoBehaviour
{
    public MeshRenderer bodyRenderer;
    public MeshRenderer coverRenderer;
}
