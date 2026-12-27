using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class LibraryWalkthroughCheck : MonoBehaviour
{
    private static readonly string[] WeatherFiles = { "sunny", "rain", "sunset", "night" };
    private readonly List<string> results = new List<string>();
    private string captureFolder;
    private bool failed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnableIfRequested()
    {
        string[] args = Environment.GetCommandLineArgs();
        int arg = Array.IndexOf(args, "-verify-walkthrough");
        if (arg < 0)
            return;
        if (arg + 1 == args.Length || !Path.IsPathRooted(args[arg + 1]))
        {
            Debug.LogError("Provide an absolute capture folder after -verify-walkthrough.");
            Application.Quit(1);
            return;
        }

        string folder = args[arg + 1];
        try
        {
            Directory.CreateDirectory(folder);
        }
        catch (IOException error)
        {
            Debug.LogError(error);
            Application.Quit(1);
            return;
        }
        catch (UnauthorizedAccessException error)
        {
            Debug.LogError(error);
            Application.Quit(1);
            return;
        }

        var test = new GameObject("Run walkthrough check").AddComponent<LibraryWalkthroughCheck>();
        DontDestroyOnLoad(test.gameObject);
        test.captureFolder = folder;
        test.StartCoroutine(test.Verify());
    }

    private IEnumerator Verify()
    {
        // Let the scene's camera and window settle before interacting.
        for (int frame = 0; frame < 8; frame++)
            yield return null;

        LibraryWalker walker = FindAnyObjectByType<LibraryWalker>();
        if (walker == null || !walker.IsReady)
        {
            Finish("Walkthrough controller did not load the navigation data.");
            yield break;
        }

        LibraryWeather weather = FindAnyObjectByType<LibraryWeather>();
        if (weather == null || weather.Mode != 0)
        {
            Finish("The scene did not initialize to sunny weather.");
            yield break;
        }

        walker.ResetToEntrance();
        Vector3 entrance = walker.transform.position;
        if ((entrance - new Vector3(.24f, walker.ViewEyeHeight, -6.95f)).sqrMagnitude > 0.0001f)
        {
            Finish("Entrance reset did not restore the expected eye position.");
            yield break;
        }
        yield return Capture("01-entrance.png");
        if (failed) yield break;

        var visits = new List<Vector3>();
        for (int i = 0; i < 3; i++)
        {
            if (!walker.ShowOffice(i) || !UniqueGroundView(walker, visits))
            {
                Finish("Unable to switch to office waypoint " + (i + 1));
                yield break;
            }
            yield return Capture($"0{i + 2}-office-{i + 1}.png");
            if (failed) yield break;
        }

        for (int i = 0; i < 3; i++)
        {
            if (!walker.ShowTable(i) || !UniqueGroundView(walker, visits))
            {
                Finish("Unable to switch to table waypoint " + (i + 1));
                yield break;
            }
            yield return Capture($"0{i + 5}-table-{i + 1}.png");
            if (failed) yield break;
        }

        walker.ResetToEntrance();
        if ((walker.transform.position - entrance).sqrMagnitude > 0.0001f ||
            !walker.TryPlanUpperWalk(out List<Vector2> route))
        {
            Finish("Could not reset and plan a reachable route to the upstairs gallery.");
            yield break;
        }

        results.Add("Confirmed all six distinct downstairs waypoints and entrance reset.");
        yield return CompareWeather(walker, weather, "weather", 9);
        if (failed) yield break;

        weather.SetMode(1);
        float start = Time.realtimeSinceStartup;
        foreach (Vector2 point in route)
        {
            float segmentDeadline = Time.realtimeSinceStartup + 2f;
            bool reached = false;
            while (!reached)
            {
                if (Time.realtimeSinceStartup > segmentDeadline || Time.realtimeSinceStartup - start > 90f)
                {
                    Finish($"Actual walkthrough movement got stuck at {point} after {Time.realtimeSinceStartup - start:F1} seconds.");
                    yield break;
                }
                reached = walker.WalkTowards(point, Time.unscaledDeltaTime);
                yield return null;
            }
        }

        if (walker.FloorHeight < 4.75f || Time.realtimeSinceStartup < start + 3f)
        {
            Finish("Movement did not traverse the stair to the upper floor.");
            yield break;
        }

        if (weather.Mode != 1)
        {
            Finish("Walking upstairs changed the selected weather.");
            yield break;
        }

        results.Add($"Reached the upper gallery in rain via {route.Count} grid cells after {Time.realtimeSinceStartup - start:F1}s of movement. Floor elevation {walker.FloorHeight:F3}m.");
        weather.SetMode(0);
        walker.FacePoint(new Vector3(0f, 5.8f, 1.8f));
        yield return Capture("08-upper-gallery.png");
        if (failed) yield break;

        walker.FacePoint(new Vector3(0f, 7.45f, -1.1f));
        yield return CompareWeather(walker, weather, "gallery", 13);
        if (failed) yield break;

        yield return VerifyDoorRoundTrip(walker, weather);
        if (failed) yield break;
        Finish(null);
    }

    private IEnumerator VerifyDoorRoundTrip(LibraryWalker walker, LibraryWeather weather)
    {
        const string corridor = "照片拱廊";
        string library = SceneManager.GetActiveScene().name;
        int modeBeforeLeaving = weather.Mode;
        LibraryDoor outwardDoor = FindDoorTo(corridor);
        weather.SetMode(0);
        yield return CaptureDoorOverview(walker, outwardDoor, new Vector3(0f, 1.62f, 4.3f),
                                         1.62f, "17-library-door.png");
        if (failed) yield break;
        weather.SetMode(modeBeforeLeaving);
        if (outwardDoor == null || !walker.ShowCurtain() || !outwardDoor.CanEnter(walker))
        {
            Finish("The G shortcut did not place and face the player at the library's corridor door.");
            yield break;
        }
        if (!outwardDoor.TryEnter(walker))
        {
            Finish("The library door did not begin the journey to the photo corridor.");
            yield break;
        }
        yield return WaitForScene(corridor);
        if (failed) yield break;

        if (!TryGetActiveWalker(out walker))
        {
            Finish("Expected a working first-person camera in the photo corridor.");
            yield break;
        }

        bool expectsOpeningHorse = walker.GetComponent<GalleryEntry>() != null;
        if (ContainsHorseGeometry() != expectsOpeningHorse)
        {
            Finish("Horse geometry did not match the current photo corridor variant.");
            yield break;
        }
        yield return Capture("18-corridor-arrival.png");
        if (failed) yield break;
        yield return CheckGalleryDetails(walker);
        if (failed) yield break;

        LibraryDoor returnDoor = FindDoorTo(library);
        yield return CaptureDoorOverview(walker, returnDoor, new Vector3(0f, 1.62f, 4.95f),
                                         1.86f, "19-corridor-return-door.png");
        if (failed) yield break;
        if (returnDoor == null || !walker.ShowCurtain() || !returnDoor.CanEnter(walker))
        {
            Finish("The G shortcut did not place and face the player at the corridor's library door.");
            yield break;
        }
        Vector3 opening = returnDoor.transform.position;
        float deadline = Time.realtimeSinceStartup + 2.5f;
        while (!LibraryDoor.IsTransitioning && Time.realtimeSinceStartup < deadline)
        {
            walker.WalkTowards(new Vector2(opening.x,opening.z),Time.unscaledDeltaTime);
            yield return null;
        }
        if (!LibraryDoor.IsTransitioning)
        {
            Finish("Walking through the photo gallery curtain did not begin the journey back to the library.");
            yield break;
        }
        yield return WaitForScene(library);
        if (failed) yield break;

        LibraryWeather returnedWeather = FindAnyObjectByType<LibraryWeather>();
        if (!TryGetActiveWalker(out walker) || returnedWeather == null || returnedWeather.Mode != modeBeforeLeaving || Shader.GetGlobalFloat("_GalleryLighting") != 0f)
        {
            Finish("The library did not restore the active controller and saved weather after returning.");
            yield break;
        }
        yield return Capture("20-library-return.png");
        if (failed) yield break;
        results.Add($"Used the G shortcut destination in both scenes, entered {corridor} with the interaction and returned by walking through the curtain. The library restored weather mode {modeBeforeLeaving}.");
    }

    private IEnumerator CheckGalleryDetails(LibraryWalker walker)
    {
        var lamps=GameObject.Find("拱廊 · 乳白半球壁灯");
        if (lamps == null || lamps.GetComponentsInChildren<MeshRenderer>().Length < 8 ||
            lamps.GetComponentsInChildren<Light>().Length != lamps.transform.childCount)
        {
            Finish("The gallery's reference sconces and local light pairing were not present.");
            yield break;
        }
        var galleryArt = GameObject.Find("拱廊 · 马主题画作");
        int prints = 0;
        var artworks = new HashSet<Texture>();
        if (galleryArt != null)
        {
            foreach (var item in galleryArt.GetComponentsInChildren<MeshFilter>())
            {
                Mesh mesh = item.sharedMesh;
                Material[] finishes = item.GetComponent<MeshRenderer>().sharedMaterials;
                if (mesh.subMeshCount != finishes.Length)
                {
                    Finish($"Artwork mesh and material slots do not match on {item.name}.");
                    yield break;
                }
                for (int slot = 0; slot < mesh.subMeshCount; ++slot)
                {
                    Texture texture = finishes[slot]?.mainTexture;
                    if (texture == null)
                        continue;
                    if (mesh.GetIndexCount(slot) % 6 != 0)
                    {
                        Finish($"A framed picture is incomplete on {item.name}.");
                        yield break;
                    }
                    prints += (int)mesh.GetIndexCount(slot) / 6;
                    artworks.Add(texture);
                }
            }
        }
        if (GameObject.Find("照片拱廊 · 路口阶梯银框顶灯") != null)
        {
            Finish("The old square ceiling fixtures are still present.");
            yield break;
        }
        var rounded = GameObject.Find("圆拱廊 · 弧形转角、分岔与尽端");
        if (prints != 1020 || artworks.Count != 7 || rounded == null || rounded.transform.childCount != 14)
        {
            Finish($"Expected seven illustrations and 14 finished junctions, saw {prints} prints and {artworks.Count} textures.");
            yield break;
        }
        results.Add($"Checked {prints} occupied illustration frames and {artworks.Count} different artwork textures.");

        var ribs = GameObject.Find("照片拱廊 · 镍银拱肋与日芒接头");
        int carvedBays = 0;
        if (ribs != null)
        {
            foreach (Transform rib in ribs.transform)
            {
                Transform relief = rib.Find("双侧扇形石雕 · 竖槽与圆钉");
                Transform foot = rib.Find("双侧拱脚扇形石雕");
                if (relief != null && foot != null && relief.GetComponent<MeshFilter>().sharedMesh.vertexCount > 1000)
                    carvedBays++;
            }
        }
        if (carvedBays != 28)
        {
            Finish($"Expected 28 bays with three-dimensional stone reliefs; found {carvedBays}.");
            yield break;
        }
        var wallReliefs = GameObject.Find("弧墙扇形石雕 · 分岔与尽端");
        if (wallReliefs == null || wallReliefs.transform.childCount < 20)
        {
            Finish("The rounded junctions are missing their wall reliefs.");
            yield break;
        }
        results.Add($"Checked {carvedBays * 4} stone relief placements along the ribs and " +
                    $"{wallReliefs.transform.childCount} around the rounded junction walls.");

        var stripGroup = GameObject.Find("拱环灯带 · 乳白灯罩与暗藏光槽");
        if (stripGroup == null || stripGroup.transform.childCount != 27)
        {
            Finish("The arcade strip lights were not built into all 27 eligible arches.");
            yield break;
        }
        var checkedFinishes = new HashSet<Material>();
        foreach (var renderer in FindObjectsByType<MeshRenderer>())
        {
            if (!renderer.gameObject.name.StartsWith("Books ", StringComparison.Ordinal))
                continue;
            foreach (Material finish in renderer.sharedMaterials)
            {
                if (finish == null || !checkedFinishes.Add(finish))
                    continue;
                Color spine = finish.GetColor("_Color");
                if (Mathf.Max(spine.r, Mathf.Max(spine.g, spine.b)) >= .60f)
                {
                    Finish($"An arcade book spine or accent is still too light: {finish.name}.");
                    yield break;
                }
            }
        }
        if (checkedFinishes.Count != 8)
        {
            Finish($"Expected seven dark spine finishes and one muted spine band, saw {checkedFinishes.Count}.");
            yield break;
        }
        results.Add("Verified 27 continuous arch strip lights and all seven dark book-spine finishes.");

        yield return WalkGalleryCenter(walker,4.18f);
        if (failed) yield break;
        walker.FacePoint(new Vector3(2.27f,1.91f,5.40f));
        yield return Capture("24-gallery-reference-sconce.png");
        if (failed) yield break;
        walker.FacePoint(new Vector3(1.98f, 2.94f, 5.39f));
        yield return Capture("29-gallery-stone-relief.png");
        if (failed) yield break;
        walker.FacePoint(new Vector3(2.19f, 1.87f, 5.41f));
        yield return Capture("30-gallery-upper-and-lower-carvings.png");
        if (failed) yield break;
        yield return WalkGalleryCenter(walker,7.85f);
        if (failed) yield break;
        walker.FacePoint(new Vector3(0f,2.15f,15f));
        yield return Capture("21-gallery-ribs-and-floor.png");
        if (failed) yield break;
        yield return CompareAtmospheres(walker);
        if (failed) yield break;
        walker.FacePoint(new Vector3(0f,4.02f,10.35f));
        yield return Capture("26-gallery-ceiling-prints.png");
        if (failed) yield break;
        yield return WalkGalleryCenter(walker,9.18f);
        if (failed) yield break;
        walker.FacePoint(new Vector3(2.41f,2.03f,9.12f));
        yield return Capture("22-gallery-picture-details.png");
        if (failed) yield break;
        yield return WalkGalleryCenter(walker,18.15f);
        if (failed) yield break;
        walker.FacePoint(new Vector3(-1.28f, 3.36f, 21.37f));
        yield return Capture("25-gallery-junction-light.png");
        if (failed) yield break;
        yield return WalkGalleryCenter(walker,19.8f);
        if (failed) yield break;
        walker.FacePoint(new Vector3(0f,.25f,21.65f));
        yield return Capture("23-gallery-junction-inlay.png");
        if (failed) yield break;
        foreach (Vector2 target in new[] { new Vector2(0f, 21.6f), new Vector2(-13.65f, 21.6f), new Vector2(-16.2f, 21.6f),
                                          new Vector2(-16.2f, 43.2f), new Vector2(-5.4f, 43.2f) })
        {
            bool reached = false;
            for (int step = 0; step < 600 && !reached; step++)
                reached = walker.WalkTowards(target, .048f);
            if (!reached)
            {
                Finish($"Curved gallery movement was blocked on route to {target}.");
                yield break;
            }
            if (target == new Vector2(-13.65f, 21.6f))
            {
                walker.FacePoint(new Vector3(-16.68f, 2.41f, 22.80f));
                yield return Capture("27-gallery-rounded-corner.png");
            }
        }
        walker.FacePoint(new Vector3(-3.3f, 2.2f, 43.4f));
        yield return Capture("28-gallery-rounded-end.png");
        if (!failed)
            results.Add("Walked through the rounded split and two corners to a curved dead end using the normal movement grid.");
    }

    private IEnumerator WalkGalleryCenter(LibraryWalker walker,float z)
    {
        var point=new Vector2(0,z);
        float deadline=Time.realtimeSinceStartup+18f;
        while (!walker.WalkTowards(point,Time.unscaledDeltaTime))
        {
            if (LibraryDoor.IsTransitioning || Time.realtimeSinceStartup>=deadline)
            {
                Finish($"Actual gallery walking did not reach z={z}.");
                yield break;
            }
            yield return null;
        }
    }

    private IEnumerator CaptureDoorOverview(LibraryWalker walker, LibraryDoor door, Vector3 eye,
                                            float targetHeight, string filename)
    {
        if (door == null || !walker.TryPlace(eye, Quaternion.identity))
        {
            Finish($"Could not reach the full-door camera position for {filename}.");
            yield break;
        }
        walker.FacePoint(door.transform.position + Vector3.up * targetHeight);
        yield return Capture(filename);
    }

    private static bool TryGetActiveWalker(out LibraryWalker walker)
    {
        walker = FindAnyObjectByType<LibraryWalker>();
        return walker != null && walker.IsReady && walker.gameObject.scene == SceneManager.GetActiveScene();
    }

    private static LibraryDoor FindDoorTo(string target)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        foreach (LibraryDoor door in FindObjectsByType<LibraryDoor>())
        {
            if (door.gameObject.scene == activeScene && door.TargetScene == target)
                return door;
        }
        return null;
    }

    private IEnumerator WaitForScene(string expected)
    {
        float deadline = Time.realtimeSinceStartup + 14f;
        while (Time.realtimeSinceStartup < deadline)
        {
            yield return null;
            if (SceneManager.GetActiveScene().name != expected || !TryGetActiveWalker(out _))
                continue;
            yield return null;
            yield break;
        }
        Finish("The door did not load the expected scene and ready player: " + expected);
    }

    private static bool ContainsHorseGeometry()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        foreach (MeshRenderer renderer in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
        {
            if (renderer.gameObject.scene != activeScene)
                continue;
            for (Transform part = renderer.transform; part != null; part = part.parent)
            {
                string label = part.name;
                bool horseLabel = label.IndexOf("horse", StringComparison.OrdinalIgnoreCase) >= 0 &&
                                  label.IndexOf("horseshoe", StringComparison.OrdinalIgnoreCase) < 0;
                bool anatomy = label == "Torso" || label == "Neck" || label == "Head" || label == "Tail" ||
                               label.StartsWith("Ear ", StringComparison.Ordinal) ||
                               label.StartsWith("Leg ", StringComparison.Ordinal) ||
                               label.StartsWith("Hoof ", StringComparison.Ordinal);
                if (horseLabel || anatomy || label == "马" || label.StartsWith("马.", StringComparison.Ordinal) ||
                    label.Contains("马匹") || label.Contains("马模型"))
                    return true;
            }
        }
        return false;
    }

    private IEnumerator CompareAtmospheres(LibraryWalker walker)
    {
        var atmosphere = FindAnyObjectByType<GalleryAtmosphere>();
        if (atmosphere == null || GalleryAtmosphere.ModeCount != 3)
        {
            Finish("The arcade atmospheres were not built into the gallery.");
            yield break;
        }
        yield return new WaitForSecondsRealtime(.45f);
        Vector3 position = walker.transform.position;
        Quaternion rotation = walker.transform.rotation;
        var captures = new List<Color32[]>();
        bool previousHud = walker.HudVisible;
        int previousMode = atmosphere.Mode;
        walker.HudVisible = false;
        for (int mode = 0; mode < GalleryAtmosphere.ModeCount; ++mode)
        {
            atmosphere.SetMode(mode);
            string filename = $"atmosphere-{mode + 1}.png";
            yield return Capture(filename);
            if (failed) yield break;
            if (atmosphere.Mode != mode || (walker.transform.position - position).sqrMagnitude > .0001f ||
                Quaternion.Angle(walker.transform.rotation, rotation) > .05f)
            {
                Finish($"Gallery atmosphere {mode + 1} did not switch at the fixed camera.");
                yield break;
            }
            Color32[] sample = ReadCentralSamples(Path.Combine(captureFolder, filename));
            if (sample == null || captures.Exists(previous => MeanChannelDifference(previous, sample) < 8f))
            {
                Finish($"Gallery atmosphere {mode + 1} did not render a distinct frame.");
                yield break;
            }
            captures.Add(sample);
        }
        atmosphere.SetMode(previousMode);
        walker.HudVisible = previousHud;
        results.Add("Compared three distinct gallery atmospheres from a fixed camera.");
    }

    private IEnumerator CompareWeather(LibraryWalker walker, LibraryWeather weather, string location, int firstFrame)
    {
        // Let the walker's eye-height interpolation settle before fixing the comparison viewpoint.
        yield return new WaitForSecondsRealtime(.55f);
        Vector3 position = walker.transform.position;
        Quaternion rotation = walker.transform.rotation;
        float elevation = walker.FloorHeight;
        var captures = new List<(string name, Color32[] sample)>();
        var modeNames = new HashSet<string>();

        for (int mode = 0; mode < WeatherFiles.Length; mode++)
        {
            weather.SetMode(mode);
            string label = weather.ModeName;
            if (weather.Mode != mode || string.IsNullOrWhiteSpace(label) || !modeNames.Add(label))
            {
                Finish($"Weather mode {mode} did not switch with a distinct interface label.");
                yield break;
            }

            string filename = $"{firstFrame + mode:D2}-{location}-{WeatherFiles[mode]}.png";
            yield return Capture(filename);
            if (failed) yield break;

            if ((walker.transform.position - position).sqrMagnitude > .0001f ||
                Quaternion.Angle(walker.transform.rotation, rotation) > .05f ||
                Mathf.Abs(walker.FloorHeight - elevation) > .001f)
            {
                Finish($"Setting weather to {WeatherFiles[mode]} moved the player at {location}.");
                yield break;
            }

            Color32[] sample = ReadCentralSamples(Path.Combine(captureFolder, filename));
            if (sample == null)
            {
                Finish($"Could not sample pixels from {filename}.");
                yield break;
            }
            foreach (var previous in captures)
            {
                float difference = MeanChannelDifference(previous.sample, sample);
                if (difference < 4f)
                {
                    Finish($"Weather rendered almost identically at {location}: {previous.name} and {WeatherFiles[mode]} ({difference:F1}/255).");
                    yield break;
                }
                results.Add($"{location}: {previous.name} vs {WeatherFiles[mode]} differs by {difference:F1}/255 in the frame interior.");
            }
            captures.Add((WeatherFiles[mode], sample));
        }

        results.Add($"Switched through all four weather modes without moving the camera at {location}.");
    }

    private static Color32[] ReadCentralSamples(string file)
    {
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        try
        {
            if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(file)))
                return null;

            // Sample only the rendered architecture and sky, away from UI labels.
            Color32[] pixels = texture.GetPixels32();
            const int columns = 40, rows = 24;
            var sample = new Color32[columns * rows];
            for (int row = 0; row < rows; row++)
            {
                int y = Mathf.RoundToInt(Mathf.Lerp(.17f, .86f, row / (rows - 1f)) * (texture.height - 1));
                for (int column = 0; column < columns; column++)
                {
                    int x = Mathf.RoundToInt(Mathf.Lerp(.17f, .86f, column / (columns - 1f)) * (texture.width - 1));
                    sample[row * columns + column] = pixels[y * texture.width + x];
                }
            }
            return sample;
        }
        catch (IOException)
        {
            return null;
        }
        finally
        {
            Destroy(texture);
        }
    }

    private static float MeanChannelDifference(Color32[] a, Color32[] b)
    {
        int sum = 0;
        for (int i = 0; i < a.Length; i++)
        {
            sum += Mathf.Abs(a[i].r - b[i].r);
            sum += Mathf.Abs(a[i].g - b[i].g);
            sum += Mathf.Abs(a[i].b - b[i].b);
        }
        return sum / (3f * a.Length);
    }

    private static bool UniqueGroundView(LibraryWalker walker, List<Vector3> visits)
    {
        Vector3 current = walker.transform.position;
        if (Mathf.Abs(walker.FloorHeight) > .001f)
            return false;
        foreach (Vector3 existing in visits)
        {
            if ((current - existing).sqrMagnitude < .01f)
                return false;
        }
        visits.Add(current);
        return true;
    }

    private IEnumerator Capture(string filename)
    {
        string file = Path.Combine(captureFolder, filename);
        DateTime requestTime = DateTime.UtcNow;
        yield return null;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(file);

        float deadline = Time.realtimeSinceStartup + 8f;
        while (Time.realtimeSinceStartup < deadline)
        {
            yield return null;
            if (File.GetLastWriteTimeUtc(file) < requestTime.AddSeconds(-1f) || !IsCompletePng(file))
                continue;
            results.Add("Captured " + filename);
            yield break;
        }
        Finish("Rendered screenshot was not written to " + file);
    }

    private static bool IsCompletePng(string path)
    {
        try
        {
            using FileStream stream = File.OpenRead(path);
            if (stream.Length < 512 || stream.ReadByte() != 0x89)
                return false;
            stream.Position = stream.Length - 8;
            return stream.ReadByte() == 'I' && stream.ReadByte() == 'E' &&
                   stream.ReadByte() == 'N' && stream.ReadByte() == 'D';
        }
        catch (IOException)
        {
            return false;
        }
    }

    private void Finish(string error)
    {
        failed = error != null;
        string status = failed ? "FAIL " + error : "PASS Unity walkthrough, four weather modes, navigation and door round trip";
        results.Add(status);
        File.WriteAllLines(Path.Combine(captureFolder, "verification.txt"), results);
        if (failed)
            Debug.LogError(status);
        else
            Debug.Log(status);
        Application.Quit(failed ? 1 : 0);
    }
}
