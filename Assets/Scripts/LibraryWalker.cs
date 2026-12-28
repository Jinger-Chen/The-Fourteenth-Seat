using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class LibraryWalker : MonoBehaviour
{
    [SerializeField] private TextAsset navigationConfig;
    [SerializeField] private TextAsset navigationGrid;
    [SerializeField] private Font hudFont;
    [SerializeField] private bool galleryView;
    [SerializeField, Min(0.1f)] private float walkingSpeed = 2.25f;
    [SerializeField, Min(0.1f)] private float runningSpeed = 3.25f;
    [SerializeField, Min(0.1f)] private float eyeHeight = 1.62f;

    private const float MaxStep = 0.23f;
    private const float EntranceYaw = 0.38f * Mathf.Rad2Deg;
    private const float EntrancePitch = -0.11f * Mathf.Rad2Deg;

    #pragma warning disable CS0649 // These fields are populated by JsonUtility.
    [Serializable]
    private sealed class GridConfig
    {
        public int width;
        public float origin;
        public float step;
        public int invalid;
        public float[] spawn;
        public Waypoints waypoints;
    }

    [Serializable]
    private sealed class Waypoints
    {
        public Waypoint[] pod;
        public Waypoint[] table;
    }

    [Serializable]
    private struct Waypoint
    {
        public float x, y, aimX, aimY, pitch;
    }
    #pragma warning restore CS0649

    private GridConfig grid;
    private short[] heights;
    private int cellsPerLayer;
    private Vector2 groundPosition;
    private float floorHeight;
    private float eye;
    private float yaw;
    private float pitch;
    private int nextOffice;
    private int nextTable;
    private string destination;
    private bool ready;
    private bool showHud = true;
    private bool ignoreFirstMouseSample;
    private GUIStyle detailStyle;
    private LibraryWeather weather;
    private GalleryAtmosphere atmosphere;
    private LibraryDoor[] doors = Array.Empty<LibraryDoor>();
    private LibraryDoor curtain;
    internal LibraryDoor DoorInReach
    {
        get
        {
            foreach (LibraryDoor candidate in doors)
                if (candidate != null && candidate.CanEnter(this))
                    return candidate;
            return null;
        }
    }
    private GalleryEntry galleryOpening;
    private GalleryReader reader;

    public bool IsReady => ready;
    public float FloorHeight => floorHeight;
    private float WalkingEye => reader ? reader.HearingSightline(groundPosition,ViewEyeHeight) : ViewEyeHeight;
    internal float ViewEyeHeight => galleryOpening == null ? eyeHeight : galleryOpening.CameraHeight;
    internal bool HudVisible { get => showHud; set => showHud = value; }

    public void Configure(TextAsset config, TextAsset data, Font interfaceFont, bool gallery = false)
    {
        navigationConfig = config;
        navigationGrid = data;
        hudFont = interfaceFont;
        galleryView = gallery;
        if (Application.isPlaying && isActiveAndEnabled)
            LoadNavigation();
    }

    private void Awake()
    {
        galleryOpening = GetComponent<GalleryEntry>();
        reader = gameObject.AddComponent<GalleryReader>();
        reader.Setup(this, hudFont);
        LoadNavigation();
    }

    private void Start()
    {
        weather = FindAnyObjectByType<LibraryWeather>();
        atmosphere = FindAnyObjectByType<GalleryAtmosphere>();
        doors = FindObjectsByType<LibraryDoor>();
        curtain = Array.Find(doors, gate => !gate.IsPanelDoor);
        if (curtain == null && doors.Length > 0)
            curtain = doors[0];
    }

    private void LoadNavigation()
    {
        ready = false;
        if (navigationConfig == null || navigationGrid == null)
        {
            Debug.LogError("LibraryWalker requires the navigation JSON and height grid.", this);
            return;
        }

        grid = JsonUtility.FromJson<GridConfig>(navigationConfig.text);
        byte[] packed = navigationGrid.bytes;
        if (grid == null || grid.width < 1 || grid.width > 2048 || grid.step <= 0 ||
            grid.spawn == null || grid.spawn.Length != 2 || packed.Length != 4 * grid.width * grid.width)
        {
            Debug.LogError("LibraryWalker received an invalid navigation grid.", this);
            return;
        }

        cellsPerLayer = grid.width * grid.width;
        heights = new short[cellsPerLayer * 2];
        for (int i = 0; i < heights.Length; i++)
            heights[i] = unchecked((short)(packed[2 * i] | (packed[2 * i + 1] << 8)));
        ready = true;
        ResetToEntrance();
    }

    private void Update()
    {
        if (!ready || !Application.isFocused || LibraryDoor.IsTransitioning)
            return;

        if (reader && reader.Consume()) return;
        if (!GalleryReader.Campaign && galleryOpening != null && galleryOpening.ConsumeControls())
            return;

        if (Input.GetKeyDown(KeyCode.Escape))
            ReleasePointer();
        else if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
            CapturePointer();

        if (!GalleryReader.Campaign)
        {
            if (Input.GetKeyDown(KeyCode.P) && ShowOffice(nextOffice))
                nextOffice = (nextOffice + 1) % grid.waypoints.pod.Length;
            if (Input.GetKeyDown(KeyCode.T) && ShowTable(nextTable))
                nextTable = (nextTable + 1) % grid.waypoints.table.Length;
            if (Input.GetKeyDown(KeyCode.F6)) GallerySeats.Next(this);
            if (Input.GetKeyDown(KeyCode.G))
                ShowCurtain();
            if (Input.GetKeyDown(KeyCode.R))
                ResetToEntrance();
        }
        if (Input.GetKeyDown(KeyCode.H))
            showHud = !showHud;
        bool atLift = DoorInReach is { IsPanelDoor: true };
        if (atLift)
        {
            if (Input.GetKeyDown(KeyCode.Q)) SkyLift.Choose(SkyLift.CycleIndex+1);
            for (int i=0; i<3; i++)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) SkyLift.Choose(i+1);
        }
        if (Input.GetKeyDown(KeyCode.E) && TryUseDoor())
            return;
        if (!atLift && weather != null)
        {
            for (int i = 0; i < 4; ++i)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))
                    weather.SetMode(i);
        }

        if (!atLift && atmosphere != null)
        {
            for (int i = 0; i < GalleryAtmosphere.ModeCount; ++i)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
                    atmosphere.SetMode(i);
        }

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            if (ignoreFirstMouseSample)
                ignoreFirstMouseSample = false;
            else
            {
                yaw += Input.GetAxisRaw("Mouse X") * 2.3f;
                pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 2.3f, -85f, 74f);
            }
        }

        var movement = MovementInput;
        float forward = movement.y;
        // At the terminal left/right browse the catalogue until the keys are released.
        float side = reader && reader.BrowsingScreen ? 0 : movement.x;
        if (forward != 0 || side != 0)
        {
            float speed = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? runningSpeed : walkingSpeed;
            float heading = yaw * Mathf.Deg2Rad;
            Vector2 ahead = new Vector2(Mathf.Sin(heading), Mathf.Cos(heading));
            Vector2 across = new Vector2(ahead.y, -ahead.x);
            Move((ahead * forward + across * side).normalized * speed * dt);
            destination = null;
        }

        eye = Mathf.Lerp(eye, floorHeight + WalkingEye, Mathf.Min(1f, dt * 13f));
        ApplyPose();
    }

    internal static Vector2 MovementInput => new Vector2(
        (Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0),
        (Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.DownArrow) ? 1 : 0));

    internal bool TryUseDoor()
    {
        var door = DoorInReach;
        return door != null && door.TryEnter(this);
    }

    private bool ResolveFloor(Vector2 position, out float level)
    {
        level = floorHeight;
        int index = GridIndex(position);
        if (index < 0)
            return false;
        int sample = ClosestStep(index, floorHeight);
        if (sample < 0)
            return false;
        level = heights[sample] * 0.001f;
        return true;
    }

    private int GridIndex(Vector2 position)
    {
        int column = Mathf.FloorToInt((position.x - grid.origin) / grid.step + 0.5f);
        int row = Mathf.FloorToInt((position.y - grid.origin) / grid.step + 0.5f);
        return column < 0 || row < 0 || column >= grid.width || row >= grid.width
            ? -1
            : row * grid.width + column;
    }

    private int ClosestStep(int index, float currentHeight)
    {
        float bestGap = float.PositiveInfinity;
        int bestSample = -1;
        for (int layer = 0; layer < 2; layer++)
        {
            int stackedIndex = layer * cellsPerLayer + index;
            short sample = heights[stackedIndex];
            if (sample == grid.invalid)
                continue;
            float candidate = sample * 0.001f;
            float gap = Mathf.Abs(candidate - currentHeight);
            if (gap > MaxStep + 0.0001f || gap >= bestGap)
                continue;
            bestSample = stackedIndex;
            bestGap = gap;
        }
        return bestSample;
    }

    private bool TryStep(Vector2 position)
    {
        if (LibraryDoor.IsTransitioning)
            return false;
        if (!ResolveFloor(position, out float level))
            return false;
        if (reader && reader.StoryBlocks(groundPosition,position,level))return false;
        if (galleryOpening != null && galleryOpening.BlocksStep(groundPosition, position, level))
            return false;
        if (level < .25f)
            foreach (LibraryDoor gate in doors)
                if (gate != null && gate.StopsStep(groundPosition, position))
                    return false;
        groundPosition = position;
        floorHeight = level;
        return true;
    }

    private void Move(Vector2 distance)
    {
        int count = Mathf.Max(1, Mathf.CeilToInt(distance.magnitude / (grid.step * 0.42f)));
        Vector2 increment = distance / count;
        // Subdivide at less than half a grid cell and slide along a blocked edge.
        for (int i = 0; i < count; i++)
        {
            if (TryStep(groundPosition + increment))
                continue;
            if (increment.x != 0)
                TryStep(groundPosition + new Vector2(increment.x, 0));
            if (increment.y != 0)
                TryStep(groundPosition + new Vector2(0, increment.y));
        }
    }

    public void ResetToEntrance()
    {
        if (!ready)
            return;
        groundPosition = new Vector2(grid.spawn[0], grid.spawn[1]);
        floorHeight = 0;
        eye = ViewEyeHeight;
        yaw = galleryView ? 0 : EntranceYaw;
        pitch = galleryView ? (GetComponent<CouncilLight>() != null ? -5f : 0f) : EntrancePitch;
        destination = null;
        nextOffice = 0;
        nextTable = 0;
        ApplyPose();
    }

    public bool TryPlace(Vector3 standing, Quaternion rotation)
    {
        if (!ready)
            return false;
        Vector2 position = new Vector2(standing.x, standing.z);
        int index = GridIndex(position);
        // The original paired doorway coordinates encode an eye-height offset above the target floor.
        int cell = index < 0 ? -1 : ClosestStep(index, standing.y - eyeHeight);
        if (cell < 0)
            return false;

        groundPosition = position;
        floorHeight = heights[cell] * .001f;
        eye = floorHeight + WalkingEye;
        Vector3 direction = rotation * Vector3.forward;
        yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        pitch = -Mathf.Asin(Mathf.Clamp(direction.y, -1f, 1f)) * Mathf.Rad2Deg;
        destination = null;
        ApplyPose();
        return true;
    }

    public bool ShowOffice(int index) => Visit(grid?.waypoints?.pod, index, "办公舱");
    public bool ShowTable(int index) => Visit(grid?.waypoints?.table, index, "蹄形桌");

    public bool ShowCurtain()
    {
        if (curtain == null || !TryPlace(curtain.Approach, Quaternion.identity))
            return false;

        FacePoint(curtain.transform.position + Vector3.up * ViewEyeHeight);
        destination = "圆拱珠帘";
        return true;
    }

    private bool Visit(Waypoint[] points, int index, string label)
    {
        if (!ready || points == null || index < 0 || index >= points.Length)
            return false;
        Waypoint point = points[index];
        groundPosition = new Vector2(point.x, point.y);
        floorHeight = 0;
        eye = ViewEyeHeight;
        yaw = Mathf.Atan2(point.aimX - point.x, point.aimY - point.y) * Mathf.Rad2Deg;
        pitch = -point.pitch * Mathf.Rad2Deg;
        destination = label + " " + (index + 1) + "/" + points.Length;
        ApplyPose();
        return true;
    }

    private void ApplyPose()
    {
        transform.SetPositionAndRotation(
            new Vector3(groundPosition.x, eye, groundPosition.y),
            Quaternion.Euler(pitch, yaw, 0));
    }

    // The optional standalone smoke check walks the same grid and applies the same
    // collision response as keyboard movement. Nothing here runs in normal play.
    internal bool TryPlanUpperWalk(out List<Vector2> path)
    {
        path = new List<Vector2>();
        int spawn = GridIndex(groundPosition);
        int target = GridIndex(new Vector2(7.28f, 0f));
        if (spawn < 0 || target < 0)
            return false;
        target += cellsPerLayer;
        if (heights[target] < 4750)
            return false;

        int[] previous = new int[heights.Length];
        Array.Fill(previous, -1);
        previous[spawn] = spawn;
        Queue<int> queue = new Queue<int>();
        queue.Enqueue(spawn);
        while (queue.Count > 0 && previous[target] == -1)
        {
            int current = queue.Dequeue();
            float level = heights[current] * 0.001f;
            int index = current % cellsPerLayer;
            int column = index % grid.width;
            int row = index / grid.width;
            if (column > 0) Enqueue(index - 1);
            if (column < grid.width - 1) Enqueue(index + 1);
            if (row > 0) Enqueue(index - grid.width);
            if (row < grid.width - 1) Enqueue(index + grid.width);

            void Enqueue(int neighbor)
            {
                int resolved = ClosestStep(neighbor, level);
                if (resolved < 0 || previous[resolved] != -1)
                    return;
                previous[resolved] = current;
                queue.Enqueue(resolved);
            }
        }

        if (previous[target] == -1)
            return false;

        for (int sample = target; sample != spawn; sample = previous[sample])
        {
            int index = sample % cellsPerLayer;
            path.Add(new Vector2(grid.origin + (index % grid.width) * grid.step,
                                 grid.origin + (index / grid.width) * grid.step));
        }
        path.Reverse();
        return true;
    }

    internal bool WalkTowards(Vector2 point, float deltaTime)
    {
        float time = Mathf.Min(deltaTime, 0.05f);
        Move(Vector2.ClampMagnitude(point - groundPosition, walkingSpeed * time));
        eye = Mathf.Lerp(eye, floorHeight + WalkingEye, Mathf.Min(1f, time * 13f));
        ApplyPose();
        return (point - groundPosition).sqrMagnitude < 0.000004f;
    }

    internal void FacePoint(Vector3 point)
    {
        Vector3 direction = point - transform.position;
        yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        pitch = -Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg;
        ApplyPose();
    }

    internal void CapturePointer()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        ignoreFirstMouseSample = true;
    }

    private void ReleasePointer()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused && Cursor.lockState == CursorLockMode.Locked)
            ReleasePointer();
    }

    private void OnDisable()
    {
        if (Application.isPlaying && !LibraryDoor.IsTransitioning && Cursor.lockState == CursorLockMode.Locked)
            ReleasePointer();
    }

    private void OnGUI()
    {
        if (!ready || !showHud || galleryOpening != null || GalleryReader.Modal || Event.current.type != EventType.Repaint)
            return;
        if (detailStyle == null)
            detailStyle = new GUIStyle {font = GalleryType.Roman, fontSize = 19, alignment = TextAnchor.MiddleCenter, normal = {textColor = Color.white}};
        GUI.Label(new Rect(0, Screen.height - 75, Screen.width, 40), DoorInReach != null ?
            "E   Enter" : "Arrows   Move        Mouse   Look        Tab   Notes        H   Hide", detailStyle);
    }
}
