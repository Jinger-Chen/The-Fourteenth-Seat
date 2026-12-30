using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class LibraryDoor : MonoBehaviour
{
    [SerializeField] private Transform[] strands;
    [SerializeField] private string targetScene;
    [SerializeField] private Vector3 arrival;
    [SerializeField] private float arrivalYaw;
    [SerializeField] private Vector3 approach;
    [SerializeField] private float walkHalfWidth = .65f;
    [SerializeField] private bool spansCorridor;

    [SerializeField] private Transform[] leaves;
    [SerializeField] private float arrivalPitch;
    public bool IsPanelDoor => leaves != null && leaves.Length == 2;

    public void SetPanels(Transform left, Transform right, float pitch)
    {
        leaves = new[] { left, right };
        arrivalPitch = pitch;
    }

    private float fade;
    private const float CrossingPlane = .29f;

    public static bool IsTransitioning { get; internal set; }
    public Vector3 Approach => approach;
    public string TargetScene => targetScene;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetTransition() => IsTransitioning = false;

    public void Configure(Transform[] hangingStrands, Vector3 approachPosition,
                          string target, Vector3 entry, float yaw, float walkWidth, bool closesCorridor)
    {
        strands = hangingStrands;
        approach = approachPosition;
        targetScene = target;
        arrival = entry;
        arrivalYaw = yaw;
        walkHalfWidth = walkWidth;
        spansCorridor = closesCorridor;
    }

    // Upgrade the wider gallery arch in already published scenes. Rebuilt
    // scenes use PearlArch at authoring time and allocate no runtime meshes.
    private System.Collections.Generic.List<Object> replacements;
    private GalleryAtmosphere gallery;
    private System.Action<int> doorPalette;
    private void Awake()
    {
        if (IsPanelDoor){
            if(gameObject.scene.name=="照片拱廊"){
                replacements=new System.Collections.Generic.List<Object>();
                doorPalette=ArcadeLiftDoor.Install(transform,leaves,replacements);
                gallery=FindAnyObjectByType<GalleryAtmosphere>();
                if(gallery&&doorPalette!=null){
                    gallery.ModeChanged+=doorPalette;
                    doorPalette(gallery.Mode);
                }
            }
            return;
        }
        if(strands==null)return;
        bool wide=spansCorridor&&strands.Length==45;
        // The earlier 27-strand arch was baked with four material slots.
        // Update its beads as well, leaving its opening and hinges alone.
        if (!wide&&(strands.Length!=PearlArch.Count||strands[0].GetComponent<MeshFilter>().sharedMesh.subMeshCount==2))return;
        replacements=new System.Collections.Generic.List<Object>();
        Material Finish(string label)=>transform.Find(label).GetComponent<MeshRenderer>().sharedMaterial;
        void Replace(Transform element,Mesh mesh)
        {
            replacements.Add(mesh);
            element.GetComponent<MeshFilter>().sharedMesh=mesh;
        }
        if(wide)PearlArch.Frame(true,Finish("连续圆拱门框"),Finish("外圈旧银凸条"),Finish("内圈香槟金细条"),
                        Finish("拱口内侧暗面"),Finish("帘后银灰弧边"),
                        (name,mesh,finish)=>Replace(transform.Find(name),mesh));
        for(int i=0;i<strands.Length;i++){
            if(i>=PearlArch.Count){strands[i].gameObject.SetActive(false);continue;}
            Replace(strands[i],PearlArch.Strand(i,out var position));
            strands[i].localPosition=position;
            var renderer=strands[i].GetComponent<MeshRenderer>();
            var slots=renderer.sharedMaterials;
            renderer.sharedMaterials=new[]{slots[0],slots[1]};
        }
        if(!wide)return;
        System.Array.Resize(ref strands,PearlArch.Count);
        transform.Find("拱门门槛").localScale=new Vector3(PearlArch.SillWidth,.026f,.32f);
        walkHalfWidth=PearlArch.SillWidth*.5f-.19f;
    }

    private void OnDestroy()
    {
        if(gallery&&doorPalette!=null)gallery.ModeChanged-=doorPalette;
        if(replacements!=null)foreach(var resource in replacements)Destroy(resource);
    }

    public bool CanEnter(LibraryWalker walker)
    {
        if (IsTransitioning || walker == null || !walker.IsReady)
            return false;
        if (IsPanelDoor)
        {
            Vector3 local = transform.InverseTransformPoint(walker.transform.position);
            if (local.z < .2f || Mathf.Abs(local.x) > 1.18f)
                return false;
        }
        Vector3 delta = transform.position - walker.transform.position;
        Vector3 horizontal = new Vector3(delta.x, 0, delta.z);
        Vector3 direction = walker.transform.forward;
        direction.y = 0;
        return Mathf.Abs(transform.position.y - walker.FloorHeight) < .35f && horizontal.sqrMagnitude <= 2.45f * 2.45f &&
               Vector3.Dot(horizontal.normalized, direction.normalized) > .65f;
    }

    public bool TryEnter(LibraryWalker walker)
    {
        return CanEnter(walker) && BeginTravel();
    }

    // Keep the regular door animation and arrival transform, bypass only the cabin.
    internal bool TryDirect(LibraryWalker walker)
    {
        if (!IsPanelDoor || !CanEnter(walker) || !Application.CanStreamedLevelBeLoaded(targetScene))
            return false;
        IsTransitioning = true;
        StartCoroutine(OpenAndTravel());
        return true;
    }

    public bool StopsStep(Vector2 from, Vector2 toward)
    {
        Vector3 previous = transform.InverseTransformPoint(new Vector3(from.x, 0, from.y));
        Vector3 step = transform.InverseTransformPoint(new Vector3(toward.x, 0, toward.y));
        if (IsPanelDoor)
        {
            // The panel has a finite footprint. Leave the gallery's lateral passage open.
            if (step.z > .46f || Mathf.Abs(step.x) > 1.45f)
                return false;
            if (previous.z > .46f && Mathf.Abs(step.x) <= walkHalfWidth)
                BeginTravel();
            return true;
        }
        if (previous.z <= CrossingPlane || step.z > CrossingPlane)
            return false;
        if (Mathf.Abs(step.x) > walkHalfWidth)
            return spansCorridor;
        return BeginTravel();
    }

    private bool BeginTravel()
    {
        if (IsTransitioning || !Application.CanStreamedLevelBeLoaded(targetScene))
            return false;
        IsTransitioning = true;
        if(IsPanelDoor && Application.CanStreamedLevelBeLoaded(SkyLift.SceneName)){
            StartCoroutine(BoardLift());
            return true;
        }
        StartCoroutine(OpenAndTravel());
        return true;
    }

    // For an offline film the encoder and display can run at different rates.
    // Interactive gameplay still uses the unscaled wall clock.
    private static float DoorDelta => PortalFilm.Recording || LiftScreenTest.Film ? 1f/24f : Time.unscaledDeltaTime;

    private IEnumerator BoardLift()
    {
        Camera passenger=Camera.main;
        Transform eye=passenger.transform;
        bool capture=Cursor.lockState==CursorLockMode.Locked;
        passenger.cullingMask &= ~SkyLift.Mask;
        SkyLift.Prepare(targetScene,arrival,Quaternion.Euler(arrivalPitch,arrivalYaw,0),capture);
        SkyLift lift=null;
        while(!lift){yield return null;lift=FindAnyObjectByType<SkyLift>();}
        var panel=transform.Find("拱顶与门柱/门内 · 转场预览").GetComponent<MeshRenderer>();
        var image=RenderTexture.GetTemporary(Mathf.Max(512,passenger.pixelWidth),Mathf.Max(320,passenger.pixelHeight),24,RenderTextureFormat.ARGB32);
        var pass=new MaterialPropertyBlock();
        pass.SetTexture("_MainTex",image);panel.SetPropertyBlock(pass);
        var mask=new MaterialPropertyBlock();
        Vector3 axis=transform.right;
        mask.SetVector("_PanelAxis",new Vector4(axis.x,axis.y,axis.z,-Vector3.Dot(axis,transform.position)));
        foreach(var leaf in leaves)foreach(var part in leaf.GetComponentsInChildren<MeshRenderer>())part.SetPropertyBlock(mask);
        var start=eye.position;
        Quaternion look=eye.rotation;
        Quaternion matching=transform.rotation*Quaternion.Euler(0,180,0);
        Vector3 end=transform.position+.118f*transform.forward+Vector3.up*passenger.GetComponent<LibraryWalker>().ViewEyeHeight;
        lift.view.targetTexture=image;
        lift.view.aspect=passenger.aspect;
        lift.view.depth=passenger.depth-1;
        lift.view.enabled=true;
        var fov=passenger.fieldOfView;
        float duration=1.06f+.68f*Vector3.Distance(start,end);
        for(float elapsed=0;elapsed<=duration+.10f;elapsed+=DoorDelta){
            float q=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.51f,duration,elapsed));
            float adjust=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,duration*.73f,elapsed));
            eye.SetPositionAndRotation(Vector3.Lerp(start,end,q),Quaternion.Slerp(look,matching*Quaternion.Euler(-4,0,0),adjust));
            passenger.fieldOfView=Mathf.Lerp(fov,68,adjust);
            Vector3 dir=Quaternion.Inverse(matching)*(eye.position-transform.position);
            lift.Portal(dir,Quaternion.Inverse(matching)*eye.rotation,passenger.fieldOfView);
            float slide=.924f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,1.176f,elapsed));
            leaves[0].localPosition=Vector3.left*slide;leaves[1].localPosition=Vector3.right*slide;
            yield return null;
        }
        var oldScene=gameObject.scene;
        passenger.enabled=false;
        passenger.tag="Untagged";
        if(passenger.TryGetComponent<AudioListener>(out var ears))ears.enabled=false;
        lift.view.targetTexture=null;
        panel.enabled=false;
        RenderTexture.ReleaseTemporary(image);
        SceneManager.SetActiveScene(lift.gameObject.scene);
        lift.Enter();
        
        SceneManager.UnloadSceneAsync(oldScene);
    }

    private IEnumerator OpenAndTravel()
    {
        float duration = IsPanelDoor ? .86f : .46f;
        bool recapture = Cursor.lockState == CursorLockMode.Locked;
        if (IsPanelDoor)
        {
            Vector3 axis=transform.right;
            var mask=new MaterialPropertyBlock();
            mask.SetVector("_PanelAxis",new Vector4(axis.x, axis.y, axis.z, -Vector3.Dot(axis, transform.position)));
            foreach (var leaf in leaves)
                foreach (var part in leaf.GetComponentsInChildren<MeshRenderer>())
                    part.SetPropertyBlock(mask);
        }
        float center = (strands.Length - 1)*.5f;
        for (float elapsed = 0; elapsed < duration; elapsed += DoorDelta)
        {
            float t = elapsed / duration;
            for (int i = 0; i < strands.Length; ++i)
            {
                float offset = i - center;
                float swing = Mathf.SmoothStep(0,1,t) * Mathf.Max(0,1-Mathf.Abs(offset)/5);
                strands[i].localRotation = Quaternion.Euler(14f*swing,0,Mathf.Sign(offset)*10f*swing);
            }
            if (IsPanelDoor)
            {
                float travel = .87f * Mathf.SmoothStep(0, 1, t);
                leaves[0].localPosition = Vector3.left * travel;
                leaves[1].localPosition = Vector3.right * travel;
            }
            fade = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(IsPanelDoor ? .62f : .32f, 1, t));
            yield return null;
        }

        fade = 1;
        string sceneName = targetScene;
        Vector3 position = arrival;
        Quaternion direction = Quaternion.Euler(arrivalPitch, arrivalYaw, 0);
        string origin = gameObject.scene.name;
        SceneManager.sceneLoaded += Arrive;
        SceneManager.LoadScene(sceneName, LoadSceneMode.Single);

        void Arrive(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != sceneName)
                return;
            SceneManager.sceneLoaded -= Arrive;
            IsTransitioning = false;
            foreach (LibraryDoor gate in FindObjectsByType<LibraryDoor>())
            {
                if (gate.TargetScene == origin)
                {
                    gate.StartCoroutine(gate.Reveal());
                    break;
                }
            }
            var walker = FindAnyObjectByType<LibraryWalker>();
            if (walker == null || !walker.TryPlace(position, direction))
                Debug.LogError("Could not place the player at the connected doorway.");
            else if (recapture && Application.isFocused)
                walker.CapturePointer();
        }
    }

    private IEnumerator Reveal()
    {
        for (float elapsed=0; elapsed<.30f; elapsed+=DoorDelta)
        {
            fade = Mathf.SmoothStep(1f, 0f, elapsed/.30f);
            yield return null;
        }
        fade = 0;
    }

    private void OnGUI()
    {
        if (fade <= 0)
            return;
        int oldDepth = GUI.depth;
        Color old = GUI.color;
        GUI.color = new Color(.032f,.027f,.026f,fade);
        GUI.depth = -30;
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height), Texture2D.whiteTexture);
        GUI.color = old;
        GUI.depth = oldDepth;
    }
}
