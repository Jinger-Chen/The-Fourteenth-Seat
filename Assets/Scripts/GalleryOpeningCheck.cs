using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class GalleryOpeningCheck : MonoBehaviour
{
    private string folder;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CheckIfRequested()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-opening-qa");
        if (index < 0 || index + 1 >= args.Length)
            return;

        var checker = new GameObject("Verify and capture opening").AddComponent<GalleryOpeningCheck>();
        DontDestroyOnLoad(checker.gameObject);
        checker.folder = Path.GetFullPath(args[index + 1]);
        Directory.CreateDirectory(checker.folder);
        checker.StartCoroutine(checker.Verify());
    }

    private IEnumerator Verify()
    {
        const string library = "穹顶书库";
        const string gallery = "照片拱廊";
        const float expectedEye = .94f;
        yield return new WaitForSecondsRealtime(.6f);

        if (SceneManager.GetActiveScene().name == "议事厅")
        {
            LibraryWalker visitor = FindAnyObjectByType<LibraryWalker>();
            if (!Standing(visitor,"议事厅",-9.98f,1) || CheckMembers(visitor, out _) != null)
            {
                Complete("Direct arrival at the council failed.");
                yield break;
            }
            yield return Capture("00-at-launch.png");
            GalleryEntry.ResetOpening();
            SceneManager.LoadScene(library, LoadSceneMode.Single);
            yield return WaitForScene(library);
        }
        LibraryWalker player = FindAnyObjectByType<LibraryWalker>();
        if (player == null || Vector3.Distance(player.transform.position, new Vector3(0, expectedEye, 4.8f)) > .05f)
        {
            Complete("Player did not start facing the curtain.");
            yield break;
        }
        yield return Capture("01-curtain.png");

        float deadline = Time.realtimeSinceStartup + 4f;
        while (!player.WalkTowards(new Vector2(0f, 5.55f), Time.unscaledDeltaTime) &&
               Time.realtimeSinceStartup < deadline)
            yield return null;
        LibraryDoor entranceDoor = FindAnyObjectByType<LibraryDoor>();
        if (entranceDoor == null || !entranceDoor.CanEnter(player))
        {
            Complete("The low camera prevented the curtain interaction shortcut.");
            yield break;
        }

        deadline = Time.realtimeSinceStartup + 8f;
        while (!LibraryDoor.IsTransitioning && Time.realtimeSinceStartup < deadline)
        {
            player.WalkTowards(new Vector2(0f, 7.5f), Time.unscaledDeltaTime);
            yield return null;
        }
        yield return WaitForScene(gallery);
        player = FindAnyObjectByType<LibraryWalker>();
        GameObject horse = GameObject.Find("橄榄西装马 · 静置角色");
        if (SceneManager.GetActiveScene().name != gallery || player == null || horse == null ||
            horse.GetComponentsInChildren<MeshRenderer>().Length < 44)
        {
            Complete("Curtain crossing did not load the new gallery entrance with the source horse.");
            yield break;
        }
        if (Mathf.Abs(player.transform.position.y - expectedEye) > .01f)
        {
            Complete("The curtain crossing changed the eye height.");
            yield break;
        }
        if (FindAnyObjectByType<TextMesh>() != null)
        {
            Complete("The in-world notice still contains a conventional text mesh.");
            yield break;
        }
        yield return Capture("02-arrival.png");

        Vector2 stop = new Vector2(0f, 3.55f);
        deadline = Time.realtimeSinceStartup + 8f;
        while (!player.WalkTowards(stop, Time.unscaledDeltaTime) && Time.realtimeSinceStartup < deadline)
            yield return null;

        GalleryEntry entry = player.GetComponent<GalleryEntry>();
        GameObject notice = GameObject.Find("阅读焦点");
        if (entry == null || notice == null || entry.CanReadNotice())
        {
            Complete("A notice prompt appeared before the player looked at the notice.");
            yield break;
        }
        player.FacePoint(notice.transform.position);
        if (!entry.CanReadNotice())
        {
            Complete("The notice was outside its usable interaction range.");
            yield break;
        }
        yield return Capture("03-prompt.png");

        if (!entry.TryReadNotice() || !entry.NoticeOpen)
        {
            Complete("The notice could not be opened.");
            yield break;
        }
        yield return Capture("04-notice.png");
        entry.CloseNotice();
        if (entry.NoticeOpen)
        {
            Complete("Closing the notice did not restore exploration.");
            yield break;
        }

        foreach (Vector2 checkpoint in new[] { new Vector2(0f, 3.55f), new Vector2(0f, 10.8f) })
        {
            deadline = Time.realtimeSinceStartup + 7f;
            while (!player.WalkTowards(checkpoint, Time.unscaledDeltaTime) && Time.realtimeSinceStartup < deadline)
                yield return null;
        }
        if (player.transform.position.z < 10.75f)
        {
            Complete("The horse or the notice blocked the central corridor route.");
            yield break;
        }

        // Return along the same unobstructed lane for three low-eye-height views.
        if (!Walk(player,.55f,6.65f) || !Walk(player,-.10f,6.65f))
        {
            Complete("Could not reach the full-length horse view.");
            yield break;
        }
        player.FacePoint(new Vector3(-.88f,1f,9.5f));
        yield return Capture("05a-horse-full.png");

        if (!Walk(player,1.25f,7.75f))
        {
            Complete("Could not reach the horse's portrait view.");
            yield break;
        }
        player.FacePoint(new Vector3(-.18f,1.31f,9.12f));
        yield return Capture("05b-horse-portrait.png");

        if (!Walk(player,1.08f,8.44f))
        {
            Complete("Could not approach the horse's face.");
            yield break;
        }
        player.FacePoint(new Vector3(-.09f,1.54f,9.1f));
        yield return Capture("05c-horse-face.png");

        const string hall = "议事厅";
        if (!Walk(player,1.05f,11.58f))
        {
            Complete("Could not reach the horse.");
            yield break;
        }
        player.FacePoint(new Vector3(-.88f, 1.0f, 9.5f));
        yield return Capture("05-horse-three-quarter.png");

        if (!Walk(player,0,12) || !Walk(player,0,33.8f))
        {
            Complete("Could not reach the end of the gallery.");
            yield break;
        }
        player.FacePoint(new Vector3(0,1.59f,39.33f));
        yield return Capture("06-gallery-approach.png");
        if (!Walk(player,0,37.48f) || !Walk(player,3.9f,37.48f) || LibraryDoor.IsTransitioning ||
            !Walk(player,0,37.03f))
        {
            Complete("Council door blocked the right branch.");
            yield break;
        }
        player.FacePoint(new Vector3(0,1.45f,39.33f));
        yield return null;
        yield return Capture("07-council-door.png");
        if (player.DoorInReach == null || player.DoorInReach.TargetScene != hall || !Cross(player,40))
        {
            Complete("Walking forward did not open the council door.");
            yield break;
        }
        yield return WaitForScene(hall);
        player=FindAnyObjectByType<LibraryWalker>();
        if (!Standing(player,hall,-9.98f,1) || FindAnyObjectByType<TextMesh>() != null)
        {
            Complete("Incorrect camera or arrival in council hall.");
            yield break;
        }
        yield return Capture("08-council.png");
        string memberError = CheckMembers(player, out Transform chair);
        if (memberError != null)
        {
            Complete(memberError);
            yield break;
        }

        foreach (var part in FindObjectsByType<MeshFilter>())
        {
            if (part.name.StartsWith("高台 · 第 ",StringComparison.Ordinal) ||
                (part.sharedMesh != null && part.sharedMesh.name.StartsWith("高台 · 第 ",StringComparison.Ordinal)))
            {
                Complete("The earlier raised platform is still present in the council hall.");
                yield break;
            }
        }
        if (!Walk(player,0,-4.49f))
        {
            Complete("The level floor does not reach the council table.");
            yield break;
        }
        if (Walk(player,0,-3.85f) || Mathf.Abs(player.transform.position.z+4.4f)>.04f ||
            !OnLevelFloor(player))
        {
            Complete("Incorrect collision radius or eye height at the table edge.");
            yield break;
        }
        player.FacePoint(new Vector3(0,1.32f,0));
        yield return Capture("09-at-table.png");
        player.FacePoint(chair.position + Vector3.up * 1.42f);
        yield return Capture("09a-presiding-horse.png");
        // Keep the same standing position and eye height for a closer view across the table.
        Camera lens = player.GetComponent<Camera>();
        float field = lens.fieldOfView;
        lens.fieldOfView = 18f;
        yield return Capture("09b-presiding-detail.png");
        lens.fieldOfView = field;
        const float aisle = 7.2f;
        for (int j=0;j<=96;j++)
        {
            float a=Mathf.PI*2*j/96;
            if (!Walk(player,aisle*Mathf.Sin(a),-aisle*Mathf.Cos(a)))
            {
                Complete("Interrupted circuit at "+j);
                yield break;
            }
            if (j == 10 || j == 86)
            {
                float side = j == 10 ? 1f : -1f;
                player.FacePoint(new Vector3(2.19f*side, 1.07f, -4.55f));
                yield return Capture(j == 10 ? "09c-east-member.png" : "09d-west-member.png");
            }
            if (j == 48)
            {
                // Enter the gap to the right of the chair and walk towards the horse's flank.
                Vector3 seat = chair.position;
                float gap = seat.x + 1.03f;
                if (!Walk(player,gap,aisle) || !Walk(player,gap,seat.z))
                {
                    Complete("No clear approach to the chair's right flank.");
                    yield break;
                }
                if (Walk(player,seat.x,seat.z) || !OnLevelFloor(player))
                {
                    Complete("Player passed through the chair's horse.");
                    yield break;
                }
                var box = chair.GetComponent<BoxCollider>();
                Vector3 local = chair.InverseTransformPoint(player.transform.position) - box.center;
                float clearance = (Mathf.Abs(local.x) - box.size.x*.5f)*Mathf.Abs(chair.lossyScale.x);
                if (clearance < .10f || clearance > .16f || Mathf.Abs(local.z) >= box.size.z*.5f ||
                    !Walk(player,gap,seat.z) || !Walk(player,gap,aisle) || !Walk(player,0,aisle))
                {
                    Complete($"Flank clearance or retreat failed at {clearance:F3} m.");
                    yield break;
                }
                Debug.Log($"COUNCIL FLANK clear {clearance:F3} m, returned to outer aisle.");
            }
        }
        if (!Walk(player,0,-8.36f) || !Walk(player,6.93f,-6.95f))
        {
            Complete("Unable to reach the window side of the council hall on level ground.");
            yield break;
        }
        player.FacePoint(new Vector3(0,1.89f,0));
        yield return new WaitForSecondsRealtime(.4f);
        yield return Capture("10-side.png");
        if (!Walk(player,0,-7.65f))
        {
            Complete("Unable to face the return door.");
            yield break;
        }
        player.FacePoint(new Vector3(0,1.55f,-10.92f));
        yield return Capture("11-return-door.png");
        if (!Walk(player,0,-9.6f) || !player.TryUseDoor())
        {
            Complete("Return action missed the door.");
            yield break;
        }
        yield return WaitForScene(gallery);
        player=FindAnyObjectByType<LibraryWalker>();
        if(!Standing(player,gallery,37.45f,-1) || player.DoorInReach != null)
        {
            Complete("Wrong return direction, height or placement.");
            yield break;
        }
        yield return Capture("12-gallery-return.png");
        player.FacePoint(new Vector3(0,1.25f,39.33f));
        if (!player.TryUseDoor())
        {
            Complete("Council door shortcut could not be used.");
            yield break;
        }
        yield return WaitForScene(hall);
        player=FindAnyObjectByType<LibraryWalker>();
        if(!Standing(player,hall,-9.98f,1) || CheckMembers(player, out _) != null)
        {
            Complete("Second council visit did not reset camera.");
            yield break;
        }
        player.FacePoint(new Vector3(0,1.4f,-10.92f));
        if (!Cross(player,-11))
        {
            Complete("Walking through return door failed.");
            yield break;
        }
        yield return WaitForScene(gallery);
        player=FindAnyObjectByType<LibraryWalker>();
        if(!Standing(player,gallery,37.45f,-1) || !Walk(player,.55f,12) || !Walk(player,.55f,7.5f) ||
           !Walk(player,0,1.15f) || !Cross(player,-.2f))
        {
            Complete("Failed to walk back along the whole gallery to the library door.");
            yield break;
        }
        yield return WaitForScene(library);
        player=FindAnyObjectByType<LibraryWalker>();
        if (!Standing(player,library,6.2f,-1))
        {
            Complete("Return curtain failed.");
            yield break;
        }
        Complete(null);
    }

    private static string CheckMembers(LibraryWalker player, out Transform chair)
    {
        chair = null;
        var group = GameObject.Find("圆桌议员");
        var entry = player.GetComponent<GalleryEntry>();
        if (!group || group.transform.parent || group.transform.childCount != 13 || !entry)
            return "Expected 13 council horses at the round table.";
        foreach (Transform member in group.transform)
        {
            var box = member.GetComponent<BoxCollider>();
            Vector3 p = member.position;
            float r = new Vector2(p.x,p.z).magnitude;
            if (!box || !box.enabled || !member.gameObject.activeInHierarchy ||
                r < 4.75f || r > 5.6f || Vector3.Dot(member.forward,-p.normalized) < .96f ||
                !entry.BlocksStep(new Vector2(0,-9.98f),new Vector2(p.x,p.z),0))
                return "Incorrect seat orientation, radius or collision registration for " + member.name;
            var meshes = member.GetComponentsInChildren<MeshRenderer>();
            var feet = Array.FindAll(meshes,m => m.name.EndsWith("蹄",StringComparison.Ordinal));
            var head = Array.Find(meshes,m => m.name.Contains("马头"));
            var tail = Array.Find(meshes,m => m.name.Contains("长尾"));
            if (!head || !tail || feet.Length != 4 ||
                Array.Exists(feet,m => !m.enabled || Mathf.Abs(m.bounds.min.y) > .012f) ||
                Vector3.Dot(head.bounds.center-tail.bounds.center,member.forward) < .85f)
                return "Incorrect head, tail or hoof contact for " + member.name;
            if (!chair || p.z > chair.position.z)
                chair = member;
        }
        var parts = chair.GetComponentsInChildren<MeshRenderer>();
        var coat = Array.Find(parts,m => m.name.Contains("躯干与颈部"));
        if (Mathf.Abs(chair.position.x) > .5f || !coat || !coat.sharedMaterial ||
            Array.FindAll(parts,m => m.enabled && m.name.Contains("法官卷发")).Length != 5)
            return "The presiding seat is missing the five-roll horse opposite the door.";
        Color orange = coat.sharedMaterial.color;
        if (orange.r < .85f || orange.g < .18f || orange.g > .68f || orange.b > .16f)
            return "The presiding horse has the wrong coat color: " + orange;
        Debug.Log($"COUNCIL MEMBERS 13 seats, 52 grounded hooves, orange chair {chair.name}, five curls.");
        return null;
    }

    private static bool OnLevelFloor(LibraryWalker player) =>
        Mathf.Abs(player.FloorHeight)<.002f && Mathf.Abs(player.transform.position.y-.94f)<.01f;

    // Check every tick, including the space once occupied by the four circular risers.
    private bool Walk(LibraryWalker player, float x, float z)
    {
        Vector2 point=new Vector2(x,z);
        float d=Vector2.Distance(point,new Vector2(player.transform.position.x,player.transform.position.z));
        for(int j=0;j<(int)(d*12)+12 && !LibraryDoor.IsTransitioning;j++)
        {
            bool reached=player.WalkTowards(point,.05f);
            if (!OnLevelFloor(player))
            {
                Debug.LogError($"Floor {player.FloorHeight:F3}, camera {player.transform.position:F3}.");
                return false;
            }
            if (reached) return true;
        }
        Debug.Log("Walk stopped at "+player.transform.position.ToString("F3")+" aiming at "+point);
        return false;
    }

    private bool Cross(LibraryWalker player, float z)
    {
        for(int j=0;j<50 && !LibraryDoor.IsTransitioning;j++)
            player.WalkTowards(new Vector2(0,z),.05f);
        return LibraryDoor.IsTransitioning;
    }

    private bool Standing(LibraryWalker p,string scene,float z,float direction)
    {
        return SceneManager.GetActiveScene().name==scene && p != null && p.IsReady &&
            (p.transform.position-new Vector3(0,.94f,z)).sqrMagnitude<.0025f &&
            p.transform.forward.z*direction>.97f;
    }

    private IEnumerator WaitForScene(string expected)
    {
        float deadline = Time.realtimeSinceStartup + 16f;
        while ((SceneManager.GetActiveScene().name != expected || LibraryDoor.IsTransitioning) &&
               Time.realtimeSinceStartup < deadline)
            yield return null;
        yield return new WaitForSecondsRealtime(.6f);
    }

    private IEnumerator Capture(string name)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, name));
        yield return new WaitForSecondsRealtime(.28f);
    }

    private void Complete(string failure)
    {
        string status = failure == null
            ? "PASS Library -> Gallery -> Lift -> Council -> Lift -> Gallery -> Lift -> Council -> Lift -> Gallery -> Library. Checked 0.94 m camera, four gallery horse views, notice, branch clearance, door facing, walk & E both ways, no old step meshes, level floor to table, table collision, 13 seated positions facing inwards, 52 hoof contacts, orange five-roll chair, flank collision and a full 7.2 m radius circuit."
            : "FAIL " + failure;
        File.WriteAllText(Path.Combine(folder, "verification.txt"), status + Environment.NewLine);
        if (failure == null)
            Debug.Log(status);
        else
            Debug.LogError(status);
        Application.Quit(failure == null ? 0 : 1);
    }
}
