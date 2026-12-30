using UnityEngine;

[DisallowMultipleComponent]
public sealed class GalleryAtmosphere : MonoBehaviour
{
    [SerializeField] private Light key;
    [SerializeField] private Light[] ceilingBounce;
    [SerializeField] private Light[] sconces;
    [SerializeField] private Light[] accents;
    [SerializeField] private Light[] strips;
    [SerializeField] private Camera galleryCamera;
    [SerializeField] private GalleryBloom bloom;

    private static readonly int Active = Shader.PropertyToID("_GalleryLighting");
    private static readonly int Shade = Shader.PropertyToID("_GalleryShade");
    private static readonly int Lit = Shader.PropertyToID("_GalleryLit");
    private static readonly int Haze = Shader.PropertyToID("_GalleryHaze");
    private static readonly int HazeLight = Shader.PropertyToID("_GalleryHazeLight");
    private static readonly int Emission = Shader.PropertyToID("_GalleryEmissionGain");
    private static readonly int OpalTint = Shader.PropertyToID("_GalleryOpalTint");
    private static readonly int StripEmission = Shader.PropertyToID("_GalleryStripEmission");
    private static readonly Look[] Looks =
    {
        new Look("信任感", new Vector3(.16f, -.56f, .82f),
            new Vector3(.36f, .365f, .13f), new Vector3(1.54f, .99f, .36f),
            new Color32(160, 117, 67, 255), .013f, 1.18f, 1.53f, 2.39f,
            new Color32(255, 171, 91, 255), 123, .57f, .65f, .26f, 1.75f,
            fixtureColor: new Color32(255, 142, 62, 255), opalTint: new Vector3(1.12f, .74f, .45f),
            stripEmission: new Vector3(1.58f, .86f, .34f)),
        new Look("求知 · 蓝灰", new Vector3(-.60f, -.48f, .64f),
            new Vector3(.39f, .49f, .64f), new Vector3(1.1f, 1.06f, 1.08f),
            new Color32(163, 179, 199, 255), .022f, .86f, .72f, 1.06f,
            new Color32(255, 169, 119, 255), 91, 1.76f, .69f, .15f, 1.3f, stripEmission: new Vector3(1.14f, .62f, .29f)),
        new Look("迷蒙感", new Vector3(.30f, -.35f, -.88f),
            new Vector3(.047f, .16f, .125f), new Vector3(.17f, .59f, .43f),
            new Color32(16, 61, 48, 255), .075f, .73f, .76f, .90f,
            new Color32(255, 147, 68, 255), 83, .34f, .56f, .38f, 2.7f,
            new Color32(173, 209, 112, 211), stripEmission: new Vector3(.58f, .30f, .12f)),
    };

    private static int selected;
    public static int ModeCount => Looks.Length;
    public int Mode { get; private set; }
    internal event System.Action<int> ModeChanged;
    public string ModeName => Looks[Mode].Name;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForNewRun()
    {
        selected = 0;
        Shader.SetGlobalFloat(Active, 0);
    }

    public void Configure(Light primary, Light[] bounce, Light[] wall, Light[] display, Light[] archStrips, Camera view, GalleryBloom glow)
    {
        key = primary;
        ceilingBounce = bounce;
        sconces = wall;
        accents = display;
        strips = archStrips;
        galleryCamera = view;
        bloom = glow;
    }

    private void OnEnable()
    {
        if (key != null)
            SetMode(selected);
    }

    private void OnDisable() => Shader.SetGlobalFloat(Active, 0);

    public void SetMode(int mode)
    {
        if (mode < 0 || mode >= Looks.Length || key == null)
            return;

        Mode = selected = mode;
        Look look = Looks[mode];
        key.transform.rotation = Quaternion.LookRotation(look.Direction);
        foreach (Light light in ceilingBounce)
        {
            light.color = look.HazeHighlight.a > 0
                ? Color.Lerp(look.Fog, look.HazeHighlight, .72f)
                : Color.Lerp(look.Fog, look.LampColor, .38f);
            light.intensity = .27f * look.Bounce;
        }
        foreach (Light light in sconces)
        {
            light.color = look.FixtureColor;
            light.intensity = look.LampPower;
            light.range = Mathf.Lerp(2.55f, 3.15f, Mathf.InverseLerp(91f, 121f, look.LampAngle));
            light.spotAngle = look.LampAngle;
            light.innerSpotAngle = look.LampAngle * .55f;
        }
        foreach (Light light in accents)
        {
            light.enabled = look.AccentPower > 0;
            light.intensity = look.AccentPower;
        }

        Vector3 stripColor = look.StripEmission;
        float stripPeak = Mathf.Max(stripColor.x, Mathf.Max(stripColor.y, stripColor.z));
        foreach (Light light in strips)
        {
            light.color = new Color(stripColor.x / stripPeak, stripColor.y / stripPeak, stripColor.z / stripPeak).gamma;
            light.intensity = stripPeak * .19f;
        }

        bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
        Color haze = linear ? look.Fog.linear : look.Fog;
        Color hazeLight = linear ? look.HazeHighlight.linear : look.HazeHighlight;
        galleryCamera.backgroundColor = look.Fog;
        bloom.SetLook(look.BloomThreshold, look.BloomGain, look.BloomSpread);
        Shader.SetGlobalVector(Shade, look.Shadows);
        Shader.SetGlobalVector(Lit, look.Highlights);
        Shader.SetGlobalVector(Haze, new Vector4(haze.r, haze.g, haze.b, look.Density));
        Shader.SetGlobalVector(HazeLight, new Vector4(hazeLight.r, hazeLight.g, hazeLight.b, look.HazeHighlight.a));
        Shader.SetGlobalFloat(Emission, look.Glow);
        Shader.SetGlobalVector(OpalTint, look.OpalTint);
        Shader.SetGlobalVector(StripEmission, stripColor);
        Shader.SetGlobalFloat(Active, 1);
        ModeChanged?.Invoke(Mode);
    }

    private readonly struct Look
    {
        public readonly string Name;
        public readonly Vector3 Direction, Shadows, Highlights, OpalTint, StripEmission;
        public readonly Color Fog, LampColor, HazeHighlight, FixtureColor;
        public readonly float Density, Glow, Bounce, LampPower, LampAngle, AccentPower;
        public readonly float BloomThreshold, BloomGain, BloomSpread;

        public Look(string name, Vector3 direction, Vector3 shadows, Vector3 highlights,
                    Color fog, float density, float glow, float bounce, float lampPower,
                    Color lampColor, float lampAngle, float accentPower, float threshold, float gain, float spread,
                    Color hazeHighlight = default, Color? fixtureColor = null, Vector3? opalTint = null, Vector3? stripEmission = null)
        {
            (Name, Direction, Shadows, Highlights) = (name, direction, shadows, highlights);
            (Fog, Density, Glow, Bounce) = (fog, density, glow, bounce);
            HazeHighlight = hazeHighlight;
            FixtureColor = fixtureColor ?? lampColor;
            OpalTint = opalTint ?? Vector3.one;
            StripEmission = stripEmission ?? Vector3.one;
            (LampPower, LampColor, LampAngle, AccentPower) = (lampPower, lampColor, lampAngle, accentPower);
            (BloomThreshold, BloomGain, BloomSpread) = (threshold, gain, spread);
        }
    }
}
