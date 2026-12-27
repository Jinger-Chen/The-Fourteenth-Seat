using UnityEngine;

[RequireComponent(typeof(Camera))]
[DisallowMultipleComponent]
public sealed class GalleryBloom : MonoBehaviour
{
    [SerializeField] private Shader bloomShader;
    private Material material;
    private float threshold, intensity, spread;

    public void Configure(Shader shader) => bloomShader = shader;

    public void SetLook(float cut, float gain, float radius)
    {
        (threshold, intensity, spread) = (cut, gain, radius);
    }

    private void OnEnable()
    {
        if (bloomShader != null && bloomShader.isSupported)
            material = new Material(bloomShader) { hideFlags = HideFlags.HideAndDontSave };
    }

    private void OnDisable()
    {
        if (material != null)
            Destroy(material);
        material = null;
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (material == null || intensity <= 0)
        {
            Graphics.Blit(source, destination);
            return;
        }

        var descriptor = source.descriptor;
        descriptor.width = Mathf.Max(1, source.width / 3);
        descriptor.height = Mathf.Max(1, source.height / 3);
        descriptor.depthBufferBits = 0;
        descriptor.msaaSamples = 1;
        RenderTexture glow = RenderTexture.GetTemporary(descriptor);
        RenderTexture blur = RenderTexture.GetTemporary(descriptor);
        try
        {
            material.SetFloat("_Threshold", threshold);
            Graphics.Blit(source, glow, material, 0);
            material.SetVector("_Tap", new Vector4(spread, 0, 0, 0));
            Graphics.Blit(glow, blur, material, 1);
            material.SetVector("_Tap", new Vector4(0, spread, 0, 0));
            Graphics.Blit(blur, glow, material, 1);
            material.SetTexture("_Glow", glow);
            material.SetFloat("_Intensity", intensity);
            Graphics.Blit(source, destination, material, 2);
        }
        finally
        {
            RenderTexture.ReleaseTemporary(glow);
            RenderTexture.ReleaseTemporary(blur);
        }
    }
}
