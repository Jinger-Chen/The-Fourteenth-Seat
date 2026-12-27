using UnityEngine;

[RequireComponent(typeof(GalleryBloom))]
public sealed class CouncilLight : MonoBehaviour
{
    private void Start() => GetComponent<GalleryBloom>().SetLook(1.10f, .41f, 2.1f);
}
