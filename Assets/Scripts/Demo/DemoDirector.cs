#if UNITY_EDITOR
// Test recorder: a bot plays the real game while every frame is saved. Not part of the built game.
using System; using System.Collections; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq;
using Unity.Cinemachine; using UnityEngine; using UnityEngine.AI; using UnityEngine.Rendering.Universal; using UnityEngine.SceneManagement; using Random = UnityEngine.Random;

[Serializable] public class Shot { public string name; public string scene = "Gameplay"; public int level; public float secs = 6; public float skip = 0; public string cam = "game"; public float[] c = new float[0]; public string bot = "treasure"; public bool sprint; public int seed = 1; public bool hud = true; public string[] act = new string[0]; public float[] start = new float[0]; public float time; public bool god; public string look = ""; }
[Serializable] public class ShotList { public Shot[] shots; }

[DefaultExecutionOrder(5000)]
public class DemoDirector : MonoBehaviour
{
    int errors;
    const int W = 1920, H = 1080, Fps = 30;
    static string Dir => Environment.GetEnvironmentVariable("FINALE_OUT");
    Shot s; float t0; int frame; bool rec; Process ff; RenderTexture rt; Texture2D tex; Camera cam, ui; RenderTexture uiRt; Material blend; readonly List<string> log = new List<string>(); int done; Vector3 camPos; Quaternion camRot; bool camInit; NavMeshPath path; int wp; float stuck; Vector3 last; Transform gem; float front; LineRenderer line;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot() { if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("FINALE_SHOTS"))) { var g = new GameObject("DemoDirector"); DontDestroyOnLoad(g); g.AddComponent<DemoDirector>(); } }

    void Awake() { Application.logMessageReceived += (m, st, ty) => { if (ty == LogType.Exception && ++errors > 10) UnityEditor.EditorApplication.Exit(1); if (ty == LogType.Exception || ty == LogType.Error) log.Add($"{{\"t\":{Now:F2},\"e\":\"ERROR {m.Replace("\"", "'").Replace("\n", " ")}\"}}"); }; AudioManager.played = n => Log("sfx:" + n); }
    float Now => frame / (float)Fps;
    void Log(string e) => log.Add($"{{\"t\":{Now:F2},\"e\":\"{e}\"}}");

    IEnumerator Start()
    {
        Time.captureFramerate = Fps; rt = new RenderTexture(W, H, 24) { antiAliasing = 4 }; tex = new Texture2D(W, H, TextureFormat.RGB24, false); path = new NavMeshPath();
        var list = JsonUtility.FromJson<ShotList>(File.ReadAllText(Environment.GetEnvironmentVariable("FINALE_SHOTS"))).shots;
        foreach (var k in new[] { "level", "best", "music", "sfx" }) PlayerPrefs.DeleteKey(k);
        foreach (var shot in list)
        {
            s = shot; Random.InitState(s.seed); LevelManager.current = s.level; Time.timeScale = 1; log.Clear(); frame = 0; wp = 0; camInit = false; PlayerController.botMove = s.bot == "none" ? null : Vector2.zero;
            AsyncOperation op = SceneManager.LoadSceneAsync(s.scene); while (!op.isDone) yield return null;
            Setup(); rec = false;
            for (float t = 0; t < s.skip; t += 1f / Fps) yield return null;
            ff = Process.Start(new ProcessStartInfo("/opt/homebrew/bin/ffmpeg", $"-v error -y -f rawvideo -pix_fmt rgb24 -s {W}x{H} -r {Fps} -i - -vf vflip -c:v h264_videotoolbox -b:v 24M -pix_fmt yuv420p \"{Dir}/{s.name}.mp4\"") { RedirectStandardInput = true, UseShellExecute = false });
            rec = true; frame = 0; done = 0;
            while (frame < s.secs * Fps) yield return null;
            rec = false; ff.StandardInput.Close(); ff.WaitForExit();
            foreach (var c in FindObjectsByType<TrafficCar>(FindObjectsSortMode.None)) Log($"car {c.name} {c.transform.position:F0} next {c.next} of {c.path.Length} {c.path[c.next]:F0}");
            var tm = TreasureManager.instance; if (tm) Log($"end collected={tm.collectedTreasures}/{tm.totalTreasure} health={PlayerHealth.instance.health} time={GameTimer.instance.currentTime:F0} over={GameManager.instance.isGameOver} scale={Time.timeScale}");
            File.WriteAllText($"{Dir}/{s.name}.json", "[" + string.Join(",\n", log) + "]"); UnityEngine.Debug.Log("HEROPATH shot " + s.name + " " + log.LastOrDefault());
        }
        if (AudioManager.instance) { foreach (var kv in AudioManager.instance.clips) Wav(kv.Key, kv.Value); Wav("music", AudioManager.instance.music.clip); }
        foreach (var k in new[] { "level", "best", "music", "sfx" }) PlayerPrefs.DeleteKey(k);
        UnityEditor.EditorApplication.Exit(0);
    }

    void Wav(string n, AudioClip c) { var d = new float[c.samples]; c.GetData(d, 0); using var w = new BinaryWriter(File.Create($"{Dir}/sfx_{n}.f32")); foreach (var x in d) w.Write(x); }

    void Setup()
    {
        cam = Camera.main; cam.targetTexture = rt; var data = cam.GetUniversalAdditionalCameraData(); data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        ui = new GameObject("UICam").AddComponent<Camera>(); ui.cullingMask = 1 << 5; ui.clearFlags = CameraClearFlags.SolidColor; ui.backgroundColor = Color.clear; ui.allowHDR = false; ui.depth = -50; if (!uiRt) { uiRt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32); blend = new Material(Resources.Load<Shader>("DemoUIBlend")); } ui.targetTexture = uiRt; ui.enabled = false; cam.cullingMask &= ~(1 << 5);
        foreach (var cv in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { foreach (var t in cv.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5; cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = ui; cv.planeDistance = 5; cv.enabled = s.hud; }
        var p = PlayerController.instance; if (!p) return;
        if (s.start.Length > 1) { NavMesh.SamplePosition(new Vector3(s.start[0], 0, s.start[1]), out var h, 6, NavMesh.AllAreas); p.GetComponent<Rigidbody>().position = p.transform.position = h.position + Vector3.up * .05f; if (s.start.Length > 2) p.GetComponent<Rigidbody>().rotation = p.transform.rotation = Quaternion.Euler(0, s.start[2], 0); var vc = FindFirstObjectByType<CinemachineCamera>(); if (vc) { vc.transform.position = p.transform.position + new Vector3(0, 2.25f, -4); vc.PreviousStateIsValid = false; } }
        if (s.time > 0) { GameTimer.instance.startTime = s.time; GameTimer.instance.currentTime = s.time; }
        if (s.god) PlayerHealth.instance.safeTime = 9999;
        var brain = cam.GetComponent<CinemachineBrain>(); if (brain) brain.enabled = s.cam == "game";
        if (s.look == "raw") foreach (var v in FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None)) v.enabled = false;
    }

    void Update()
    {
        if (s == null) return;
        if (s.bot != "none" && PlayerController.instance) Bot();
        if (!rec) return;
        while (done < s.act.Length) { var a = s.act[done].Split(new[] { ':' }, 2); if (float.Parse(a[0]) > Now) break; done++; Log("act:" + a[1]); Do(a[1]); }
    }

    void Do(string a)
    {
        var g = GameManager.instance;
        if (a == "pause") g.pauseManager.PauseGame(); else if (a == "resume") g.pauseManager.ResumeGame(); else if (a == "win") g.WinGame(); else if (a == "lose") g.GameOver();
        else if (a == "restart") StartCoroutine(Reload(g.RestartGame)); else if (a == "next") StartCoroutine(Reload(g.LoadNextScene)); else if (a == "sprint") s.sprint = true; else if (a == "walk") s.sprint = false;
        else if (a == "stop") s.bot = "idle"; else if (a == "jump") { PlayerController.instance.GetComponent<Rigidbody>().AddForce(Vector3.up * 6f, ForceMode.Impulse); } else if (a == "y") Log("height " + PlayerController.instance.transform.position.y.ToString("F2")); else if (a.StartsWith("bot ")) { s.bot = a.Substring(4); wp = 0; } else if (a == "night") { typeof(LevelManager).GetMethod("SetNight", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(LevelManager.instance, new object[] { true }); }
        else if (a.StartsWith("cam ")) { s.cam = a.Substring(4); cam.GetComponent<CinemachineBrain>().enabled = s.cam == "game"; camInit = false; }
        else if (a == "options") FindFirstObjectByType<MainMenu>().OptionButtonPressed(); else if (a == "back") FindFirstObjectByType<MainMenu>().CloseOptionPanel();
        else if (a.StartsWith("music ")) FindFirstObjectByType<OptionsMenu>().musicSlider.value = float.Parse(a.Substring(6));
        else if (a == "hud") foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = !c.enabled;
    }
    IEnumerator Reload(Action load) { load(); yield return null; yield return null; Setup(); }

    void Bot()
    {
        var p = PlayerController.instance; Vector3 pos = p.transform.position; Vector3? goal = null; PlayerController.botSprint = s.sprint;
        if (s.bot == "treasure") { var t = TreasureManager.instance.Nearest(pos); if (t) goal = t.transform.position; }
        else if (s.bot.StartsWith("go ")) { var q = s.bot.Substring(3).Split(';'); if (wp < q.Length) { var a = q[wp].Split(',').Select(float.Parse).ToArray(); goal = new Vector3(a[0], 0, a[1]); if (new Vector2(a[0] - pos.x, a[1] - pos.z).magnitude < .7f) wp++; } }
        Vector3 dir = Vector3.zero;
        if (goal.HasValue)
        {
            dir = goal.Value - pos;
            if (s.bot == "treasure" && NavMesh.SamplePosition(goal.Value, out var gh, 4, NavMesh.AllAreas) && NavMesh.SamplePosition(pos, out var ph, 3, NavMesh.AllAreas) && NavMesh.CalculatePath(ph.position, gh.position, NavMesh.AllAreas, path))
                foreach (var c in path.corners) if (new Vector2(c.x - pos.x, c.z - pos.z).magnitude > .5f) { dir = c - pos; break; }
            dir.y = 0; dir.Normalize();
            if (s.bot == "treasure")
            {   // keep away from cars and guards
                foreach (var car in FindObjectsByType<TrafficCar>(FindObjectsSortMode.None)) { Vector3 to = car.transform.position + car.transform.forward * 4 - pos; to.y = 0; if (to.magnitude < 6.5f) { Vector3 side = Vector3.Cross(Vector3.up, car.transform.forward); dir += side * Mathf.Sign(Vector3.Dot(-to, side)) * 2.2f; } }
                foreach (var gd in FindObjectsByType<GuardAI>(FindObjectsSortMode.None)) { Vector3 to = pos - gd.transform.position; to.y = 0; if (to.magnitude < 5) dir += to.normalized * (5 - to.magnitude) * .6f; }
                dir.Normalize();
            }
            stuck = (pos - last).magnitude < .01f && Time.timeScale > 0 ? stuck + Time.deltaTime : 0; if (stuck > .4f) dir = Quaternion.Euler(0, 80, 0) * dir;
        }
        if (s.look == "path" && path.corners.Length > 1)
        {
            if (!line) { line = new GameObject("PathLine").AddComponent<LineRenderer>(); line.material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = new Color(.1f, 1f, .5f) }; line.widthMultiplier = .22f; line.numCornerVertices = 4; line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            var cs = path.corners.Select(c => c + Vector3.up * .3f).ToArray(); cs[0] = pos + Vector3.up * .3f; line.positionCount = cs.Length; line.SetPositions(cs);
        }
        last = pos; PlayerController.botMove = new Vector2(dir.x, dir.z);
    }

    void LateUpdate()
    {
        if (s == null || !cam) return;
        if (s.cam != "game") Move();
        if (!rec) return;
        foreach (var m in Camera.allCameras) if (m.targetTexture && m != cam) m.Render();
        UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt }); if (s.hud) { Canvas.ForceUpdateCanvases(); UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(ui, new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = uiRt }); Graphics.Blit(uiRt, rt, blend); } RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = null;
        var raw = tex.GetRawTextureData(); ff.StandardInput.BaseStream.Write(raw, 0, raw.Length); frame++;
    }

    void Move()
    {
        var p = PlayerController.instance ? PlayerController.instance.transform : null; float[] c = s.c; float t = Now; Vector3 pos, look; float fov = 55; float C(int i, float d) => c.Length > i ? c[i] : d;
        if (s.cam == "chase") { Vector3 f = Quaternion.Euler(0, C(0, 0), 0) * p.forward; pos = p.position - f * C(1, 4.5f) + Vector3.up * C(2, 2.2f); look = p.position + Vector3.up * 1.3f + f * 2; fov = C(3, 60); }
        else if (s.cam == "orbit") { float a = (C(0, 0) + t * C(1, 20)) * Mathf.Deg2Rad; Vector3 o = p.position; pos = o + new Vector3(Mathf.Sin(a) * C(2, 4), C(3, 1.8f), Mathf.Cos(a) * C(2, 4)); look = o + Vector3.up * C(4, 1.1f); }
        else if (s.cam == "fly") { float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / s.secs)); pos = Vector3.Lerp(new Vector3(c[0], c[1], c[2]), new Vector3(c[3], c[4], c[5]), k); look = Vector3.Lerp(new Vector3(c[6], c[7], c[8]), new Vector3(c[9], c[10], c[11]), k); fov = C(12, 55); }
        else if (s.cam == "track") { pos = new Vector3(c[0], c[1], c[2]); look = p.position + Vector3.up; fov = C(3, 45); }
        else if (s.cam == "guard") { var g = FindObjectsByType<GuardAI>(FindObjectsSortMode.None).OrderBy(x => (x.transform.position - p.position).sqrMagnitude).First().transform; pos = g.position - g.forward * C(0, 3.5f) + Vector3.up * C(1, 2.4f); look = g.position + Vector3.up * 1.4f + g.forward * 3; }
        else if (s.cam == "gem" || s.cam == "guardfront") { Transform g = s.cam == "gem" ? (gem ? gem : gem = TreasureManager.instance.Nearest(p.position).transform) : FindObjectsByType<GuardAI>(FindObjectsSortMode.None).OrderBy(x => x.name).First().transform; float a = (C(0, 0) + t * C(1, 12)) * Mathf.Deg2Rad, d = C(2, 4); if (s.cam == "guardfront") front = camInit ? Mathf.LerpAngle(front, g.eulerAngles.y, 2.5f * Time.deltaTime) : g.eulerAngles.y; float baseA = s.cam == "gem" ? 0 : front * Mathf.Deg2Rad; pos = g.position + new Vector3(Mathf.Sin(a + baseA) * d, C(3, 1.4f), Mathf.Cos(a + baseA) * d); look = g.position + Vector3.up * C(4, 1f); fov = C(5, 45); }
        else { var car = FindObjectsByType<TrafficCar>(FindObjectsSortMode.None).OrderBy(x => x.name).ElementAt((int)C(0, 0)).transform; pos = car.position - car.forward * 7 + Vector3.up * 3; look = car.position + car.forward * 6; }
        if (!camInit) { camPos = pos; camRot = Quaternion.LookRotation(look - pos); camInit = true; }
        float r = s.cam == "fly" || s.cam == "orbit" || s.cam == "gem" || s.cam == "guardfront" ? 1 : 6 * Time.deltaTime; if (Time.timeScale == 0) r = 0;
        camPos = Vector3.Lerp(camPos, pos, r); camRot = Quaternion.Slerp(camRot, Quaternion.LookRotation(look - camPos), s.cam == "track" ? 1 : Mathf.Min(1, r * 1.5f)); cam.transform.SetPositionAndRotation(camPos, camRot); cam.fieldOfView = fov;
    }
}
#endif
