using UnityEngine;

[DisallowMultipleComponent]
public sealed class LibraryWeather : MonoBehaviour
{
    [SerializeField] private Light key;
    [SerializeField] private Light[] lamps;
    [SerializeField] private Material skyAsset;

    private static readonly Vector3 DaySun = new Vector3(.40f, .85f, -.24f).normalized;
    private static readonly string[] Names = { "晴天", "雨天", "黄昏", "夜景" };
    private static readonly int LightMix = Shader.PropertyToID("_RotundaLightMix");
    private static readonly int ShadowTint = Shader.PropertyToID("_RotundaShadowTint");
    private static readonly int MidTint = Shader.PropertyToID("_RotundaMidTint");
    private static readonly int KeyTint = Shader.PropertyToID("_RotundaKeyTint");
    private static readonly int LampGain = Shader.PropertyToID("_RotundaLampGain");
    private static readonly Look[] Looks = {
        new Look(DaySun, "FFF0D8", 1.12f, .94f, "FFD59E", 1f,
                 "A8DEE5", "76B6DB", "507FBF", "FFF1D7", "C1D6E3", .48f, 1.78f, "FFF4CF",
                 Vector3.one, Vector3.one, Vector3.one),
        new Look(new Vector3(.23f,.91f,.35f), "C2DCFA", .45f, .63f, "FFC37E", 1.58f,
                 "709CB9", "456E9C", "293F74", "7796AE", "536F90", .94f, 1.78f, "D6E6F8",
                 new Vector3(.22f,.34f,.53f), new Vector3(.42f,.58f,.79f), new Vector3(.60f,.76f,1.00f)),
        new Look(new Vector3(-.78f,.26f,.56f), "FFD0A3", 1.18f, .94f, "FFC087", 1.17f,
                 "FFC291", "DB8CA1", "645A8A", "FFB29A", "B97591", .65f, 2.50f, "FFF1AB",
                 new Vector3(.32f,.25f,.38f), new Vector3(.72f,.46f,.43f), new Vector3(1.24f,.78f,.51f)),
        new Look(new Vector3(.50f,.56f,-.63f), "C5D9FF", .45f, .86f, "FFAE59", 1.95f,
                 "343F6A", "1A2A55", "101938", "46587C", "2B3C67", .28f, 1.60f, "DAE9FF",
                 new Vector3(.105f,.16f,.34f), new Vector3(.25f,.38f,.63f), new Vector3(.54f,.68f,1.00f))
    };

    private static int savedMode;
    private Material sky;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void StartNewRun() => savedMode = 0;

    public int Mode { get; private set; }
    public string ModeName => Names[Mode];

    public void Configure(Light keyLight, Light[] practicals, Material skyMaterial)
    {
        key = keyLight;
        lamps = practicals;
        skyAsset = skyMaterial;
    }

    private void OnEnable()
    {
        if (skyAsset != null && key != null)
        {
            sky = new Material(skyAsset);
            SetMode(savedMode);
        }
    }

    public void SetMode(int mode)
    {
        if (mode < 0 || mode >= Looks.Length || sky == null)
            return;

        Mode = savedMode = mode;
        Look look = Looks[mode];
        key.transform.rotation = Quaternion.LookRotation(-look.Direction);
        key.color = Hex(look.KeyColor);
        key.intensity = look.KeyIntensity;
        key.shadowStrength = look.ShadowStrength;
        foreach (Light practical in lamps)
        {
            practical.intensity = .68f * look.PracticalGain;
            practical.color = Hex(look.PracticalColor);
        }

        sky.SetFloat("_Weather", mode);
        sky.SetVector("_SunDirection", look.Direction);
        sky.SetColor("_HorizonColor", Hex(look.Horizon));
        sky.SetColor("_SkyColor", Hex(look.Sky));
        sky.SetColor("_ZenithColor", Hex(look.Zenith));
        sky.SetColor("_CloudColor", Hex(look.Cloud));
        sky.SetColor("_CloudShadow", Hex(look.CloudShadow));
        sky.SetColor("_SunColor", Hex(look.DiscColor));
        sky.SetFloat("_CloudCoverage", look.Coverage);
        sky.SetFloat("_SunRadius", look.DiscRadius);
        RenderSettings.skybox = sky;

        Shader.SetGlobalVector(ShadowTint, look.Shadow);
        Shader.SetGlobalVector(MidTint, look.Mid);
        Shader.SetGlobalVector(KeyTint, look.High);
        Shader.SetGlobalFloat(LampGain, look.PracticalGain);
        Shader.SetGlobalFloat(LightMix, mode == 0 ? 0 : 1);
    }

    private void OnDisable()
    {
        Shader.SetGlobalFloat(LightMix, 0);
        Shader.SetGlobalFloat(LampGain, 1);
        if (sky != null)
        {
            if (RenderSettings.skybox == sky)
                RenderSettings.skybox = skyAsset;
            Destroy(sky);
            sky = null;
        }
    }

    private static Color Hex(string value)
    {
        ColorUtility.TryParseHtmlString("#" + value, out Color color);
        return color;
    }

    private readonly struct Look
    {
        public readonly Vector3 Direction, Shadow, Mid, High;
        public readonly string KeyColor, PracticalColor, Horizon, Sky, Zenith, Cloud, CloudShadow, DiscColor;
        public readonly float KeyIntensity, ShadowStrength, PracticalGain, Coverage, DiscRadius;

        public Look(Vector3 direction, string keyColor, float intensity, float shadowStrength,
                    string practicalColor, float practicalGain, string horizon, string sky, string zenith,
                    string cloud, string cloudShadow, float coverage, float discRadius, string discColor,
                    Vector3 shadow, Vector3 mid, Vector3 high)
        {
            (Direction, KeyColor, KeyIntensity, ShadowStrength) = (direction.normalized, keyColor, intensity, shadowStrength);
            (PracticalColor, PracticalGain) = (practicalColor, practicalGain);
            (Horizon, Sky, Zenith, Cloud, CloudShadow) = (horizon, sky, zenith, cloud, cloudShadow);
            (Coverage, DiscRadius, DiscColor) = (coverage, discRadius, discColor);
            (Shadow, Mid, High) = (shadow, mid, high);
        }
    }
}
