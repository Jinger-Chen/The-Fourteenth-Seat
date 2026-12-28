using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(LibraryWalker))]
[RequireComponent(typeof(GalleryEntryUI))]
public sealed class GalleryEntry : MonoBehaviour
{
    [SerializeField] private bool isGallery;
    [SerializeField, Min(.35f)] private float cameraHeight = .94f;
    [SerializeField] private Transform noticeTarget;
    [SerializeField] private BoxCollider[] exhibits;
    [SerializeField] private float readingDistance = 2.45f;

    [SerializeField] private bool council;
    private static bool councilShown;
    private static bool openingShown;
    private static bool arrivalShown;
    private LibraryWalker walker;
    private GalleryEntryUI ui;
    private bool noticeOpen;

    internal bool NoticeOpen => noticeOpen;
    // Story scenes and the lift share a single standing height, including
    // players built with the original serialized walk-through settings.
    internal const float StoryEyeHeight = .80f;
    internal float CameraHeight => GalleryReader.Campaign ? StoryEyeHeight : cameraHeight;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    internal static void ResetOpening()
    {
        councilShown = false;
        openingShown = false;
        arrivalShown = false;
    }

    public void Configure(bool gallery, Transform notice, BoxCollider[] blockingExhibits, bool isCouncil = false)
    {
        council = isCouncil;
        isGallery = gallery;
        noticeTarget = notice;
        exhibits = blockingExhibits;
    }

    private void Awake()
    {
        walker = GetComponent<LibraryWalker>();
        ui = GetComponent<GalleryEntryUI>();
    }

    private void Start()
    {
        if (GalleryReader.Campaign) return;
        if (council || isGallery) openingShown = true;
        if (council)
        {
            if (!councilShown)
                ui.ShowArrival(3.5f);
            councilShown = true;
            return;
        }
        if (isGallery)
        {
            if (!arrivalShown)
            {
                arrivalShown = true;
                ui.ShowArrival(4f);
            }
            return;
        }

        if (openingShown)
            return;

        openingShown = true;
        if (!walker.TryPlace(new Vector3(0f, 1.62f, 4.8f), Quaternion.identity))
            Debug.LogError("Opening position is outside the library navigation grid.", this);
        ui.ShowOpening(7f);
    }

    private void LateUpdate()
    {
        if (GalleryReader.Campaign) return;
        bool reading = !noticeOpen && CanReadNotice();
        bool doorway = !noticeOpen && !reading && walker.DoorInReach is { IsPanelDoor: true };
        ui.SetPrompt(reading || doorway, doorway);
    }

    internal bool ConsumeControls()
    {
        if (noticeOpen)
        {
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape))
                CloseNotice();
            return true;
        }

        return Input.GetKeyDown(KeyCode.E) && TryReadNotice();
    }

    internal bool CanReadNotice()
    {
        if (noticeTarget == null || LibraryDoor.IsTransitioning)
            return false;

        Vector3 toNotice = noticeTarget.position - transform.position;
        float distanceSquared = toNotice.sqrMagnitude;
        return distanceSquared > .001f && distanceSquared <= readingDistance * readingDistance &&
               Vector3.Dot(transform.forward, toNotice.normalized) >= .85f;
    }

    internal bool TryReadNotice()
    {
        if (!CanReadNotice())
            return false;

        noticeOpen = true;
        ui.SetNotice(true);
        return true;
    }

    internal void CloseNotice()
    {
        noticeOpen = false;
        ui.SetNotice(false);
    }

    internal bool BlocksStep(Vector2 current, Vector2 destination, float floorHeight)
    {
        if (exhibits == null || floorHeight > .25f)
            return false;

        foreach (BoxCollider exhibit in exhibits)
        {
            if (exhibit != null && InsideFootprint(exhibit, destination) && !InsideFootprint(exhibit, current))
                return true;
        }
        return false;
    }

    private static bool InsideFootprint(BoxCollider exhibit, Vector2 position)
    {
        const float clearance = .12f;
        Transform frame = exhibit.transform;
        Vector3 local = frame.InverseTransformPoint(new Vector3(position.x, frame.position.y, position.y)) - exhibit.center;
        Vector3 scale = frame.lossyScale;
        return Mathf.Abs(local.x) < exhibit.size.x * .5f + clearance / Mathf.Abs(scale.x) &&
               Mathf.Abs(local.z) < exhibit.size.z * .5f + clearance / Mathf.Abs(scale.z);
    }
}
