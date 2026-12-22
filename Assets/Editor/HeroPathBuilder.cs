// Builds days 18-30 into the scenes. Menu: Hero's Path > Build Day 18-30
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public static class HeroPathBuilder
{
    const string Dir = "Assets/Finale/";
    const string City = "Assets/ithappy/Cartoon_City_Free/Prefabs/";
    const string Sky = "Assets/Fantasy Skybox FREE/Materials/";
    const int MapLayer = 3;
    static Sprite button, round;

    [MenuItem("Hero's Path/Build Day 18-30")]
    public static void Build()
    {
        NameLayer();
        button = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/button_rectangle_depth_gradient.png");
        round = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        BuildGameplay();
        BuildMenu();
        AssetDatabase.SaveAssets();
        Debug.Log("HEROPATH build finished");
    }

    static void NameLayer()
    {
        var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        so.FindProperty("layers").GetArrayElementAtIndex(MapLayer).stringValue = "Minimap";
        so.ApplyModifiedProperties();
    }

    // ---------- assets ----------
    static T Asset<T>(T obj, string file) where T : Object
    {
        AssetDatabase.DeleteAsset(Dir + file);
        AssetDatabase.CreateAsset(obj, Dir + file);
        return obj;
    }

    static Material Lit(string name, Color color, Color glow, float metal = 0f, float smooth = 0.6f)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", color); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
        if (glow != Color.black) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
        return Asset(m, name + ".mat");
    }

    static Material Glow(string name, Color color, Texture tex = null)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 2); m.SetFloat("_ZWrite", 0); m.SetFloat("_Cull", 0);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000; m.SetColor("_BaseColor", color);
        if (tex) m.SetTexture("_BaseMap", tex);
        return Asset(m, name + ".mat");
    }

    static Texture2D Gradient(string name, System.Func<float, float, float> alpha)
    {
        var t = new Texture2D(64, 64, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(alpha(x / 63f, y / 63f))));
        t.Apply(); return Asset(t, name + ".asset");
    }

    static Mesh GemMesh()
    {
        const int n = 8; var v = new List<Vector3>(); var tri = new List<int>();
        Vector3 P(float r, float y, float a) => new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
        void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0) (b, c) = (c, b);
            tri.AddRange(new[] { v.Count, v.Count + 1, v.Count + 2 }); v.AddRange(new[] { a, b, c });
        }
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n, m = (a + b) / 2;
            Vector3 g0 = P(.5f, .12f, a), g1 = P(.5f, .12f, b), t0 = P(.3f, .34f, m), t1 = P(.3f, .34f, m - Mathf.PI * 2 / n);
            Tri(g0, g1, t0); Tri(g0, t0, t1); Tri(new Vector3(0, .34f, 0), t0, t1); Tri(g0, g1, new Vector3(0, -.55f, 0));
        }
        var mesh = new Mesh { name = "Gem" }; mesh.SetVertices(v); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return Asset(mesh, "Gem.asset");
    }

    static Mesh BoltMesh()
    {
        Vector2[] p = { new(.12f, .7f), new(-.36f, -.06f), new(-.03f, -.06f), new(-.12f, -.7f), new(.36f, .1f), new(.03f, .1f) };
        int[] f = { 0, 2, 1, 0, 5, 2, 5, 3, 2, 5, 4, 3 }; var v = new List<Vector3>(); var t = new List<int>();
        void Tri(Vector3 a, Vector3 b, Vector3 c) { t.AddRange(new[] { v.Count, v.Count + 1, v.Count + 2, v.Count + 2, v.Count + 1, v.Count }); v.AddRange(new[] { a, b, c }); }
        Vector3 Z(Vector2 q, float z) => new Vector3(q.x, q.y, z);
        for (int i = 0; i < f.Length; i += 3) for (int s = -1; s < 2; s += 2) Tri(Z(p[f[i]], s * .11f), Z(p[f[i + 1]], s * .11f), Z(p[f[i + 2]], s * .11f));
        for (int i = 0; i < 6; i++) { var a = p[i]; var b = p[(i + 1) % 6]; Tri(Z(a, .11f), Z(b, .11f), Z(b, -.11f)); Tri(Z(a, .11f), Z(b, -.11f), Z(a, -.11f)); }
        // separate vertices for both sides so the lighting is flat and correct
        var v2 = new List<Vector3>(); var n = new List<Vector3>(); var t2 = new List<int>();
        for (int i = 0; i < t.Count; i += 3) { Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]], nn = Vector3.Cross(b - a, c - a).normalized; t2.AddRange(new[] { v2.Count, v2.Count + 1, v2.Count + 2 }); v2.AddRange(new[] { a, b, c }); n.AddRange(new[] { nn, nn, nn }); }
        var m = new Mesh { name = "Bolt" }; m.SetVertices(v2); m.SetNormals(n); m.SetTriangles(t2, 0); m.RecalculateBounds(); return Asset(m, "Bolt.asset");
    }

    static GameObject Part(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 scale, Vector3 rot = default, int layer = 0)
    {
        var g = new GameObject(name) { layer = layer };
        g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localEulerAngles = rot;
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
        if (layer == MapLayer || mat.renderQueue >= 3000) r.shadowCastingMode = ShadowCastingMode.Off;
        return g;
    }

    static Mesh Prim(PrimitiveType t) { var g = GameObject.CreatePrimitive(t); var m = g.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(g); return m; }

    static ParticleSystem Burst(Transform parent, Material mat, Color color)
    {
        var g = new GameObject("CollectEffect"); g.transform.SetParent(parent, false); g.transform.localPosition = Vector3.up * .6f;
        var p = g.AddComponent<ParticleSystem>(); p.Stop();
        var main = p.main; main.playOnAwake = false; main.duration = .5f; main.loop = false; main.startLifetime = new ParticleSystem.MinMaxCurve(.5f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 8f); main.startSize = new ParticleSystem.MinMaxCurve(.12f, .38f); main.startColor = color; main.gravityModifier = 1f;
        var em = p.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0, 45) });
        var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = .3f;
        var sz = p.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
        g.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        return p;
    }

    static Material dot, dotWhite; static Mesh sphere, cube, cyl, quad;

    static GameObject TreasurePrefab()
    {
        var root = new GameObject("Treasure");
        var c = root.AddComponent<SphereCollider>(); c.isTrigger = true; c.radius = 1.1f; c.center = Vector3.up * .4f;
        var model = new GameObject("Model").transform; model.SetParent(root.transform, false); model.localPosition = Vector3.up * .6f;
        Part("Gem", model, GemMesh(), Lit("Gem", new Color(1f, .62f, .08f), new Color(.38f, .12f, 0f), .35f, .9f), Vector3.zero, Vector3.one * 1.15f);
        var beam = Gradient("BeamGradient", (x, y) => (1 - y) * (1 - y));
        Part("Beam", root.transform, cyl, Glow("Beam", new Color(1f, .75f, .25f, .35f), beam), Vector3.up * 5f, new Vector3(.55f, 5.5f, .55f));
        Part("MapDot", root.transform, quad, dot, Vector3.up * 90, Vector3.one * 6f, new Vector3(90, 0, 0), MapLayer);
        var t = root.AddComponent<Treasure>(); t.model = model;
        t.collectEffect = Burst(root.transform, dotWhite, new Color(1f, .8f, .3f));
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/Treasure.prefab"); Object.DestroyImmediate(root); return prefab;
    }

    static GameObject PowerPrefab(PowerUp.Type type, Color color)
    {
        var root = new GameObject("PowerUp_" + type);
        var c = root.AddComponent<SphereCollider>(); c.isTrigger = true; c.radius = 1f; c.center = Vector3.up;
        var glow = Lit("Power" + type, color * .85f, color * .38f); var white = Lit("PowerWhite", Color.white, Color.white * .1f);
        var up = Vector3.up;
        Part("Ring", root.transform, cyl, glow, up * .05f, new Vector3(1.3f, .02f, 1.3f));
        if (type == PowerUp.Type.Time)
        {
            Part("Face", root.transform, cyl, white, up, new Vector3(1f, .1f, 1f), new Vector3(90, 0, 0));
            Part("Rim", root.transform, cyl, glow, up, new Vector3(1.15f, .07f, 1.15f), new Vector3(90, 0, 0));
            for (int s = -1; s < 2; s += 2) { Part("Hand", root.transform, cube, glow, new Vector3(0, 1.15f, .13f * s), new Vector3(.08f, .36f, .05f)); Part("Hand", root.transform, cube, glow, new Vector3(.1f * s, 1f, .13f * s), new Vector3(.26f, .08f, .05f)); }
        }
        else if (type == PowerUp.Type.Speed)
        {   // a lightning bolt
            Part("Bolt", root.transform, BoltMesh(), glow, up * 1.15f, Vector3.one * 1.1f);
        }
        else
        {   // horseshoe magnet
            for (int i = 0; i <= 8; i++) { float a = Mathf.PI + i * Mathf.PI / 8; Part("Arc", root.transform, cube, glow, new Vector3(Mathf.Cos(a) * .4f, .95f + Mathf.Sin(a) * .4f, 0), new Vector3(.24f, .2f, .24f), new Vector3(0, 0, a * Mathf.Rad2Deg)); }
            for (int s = -1; s < 2; s += 2) { Part("Leg", root.transform, cube, glow, new Vector3(.4f * s, 1.12f, 0), new Vector3(.24f, .36f, .24f)); Part("Tip", root.transform, cube, white, new Vector3(.4f * s, 1.4f, 0), new Vector3(.25f, .2f, .25f)); }
        }
        root.AddComponent<PowerUp>().type = type;
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/PowerUp_" + type + ".prefab"); Object.DestroyImmediate(root); return prefab;
    }

    // ---------- gameplay scene ----------
    static void BuildGameplay()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Gameplay.unity");
        // running the builder again: give the cars back to the city first
        foreach (var tc in Object.FindObjectsByType<TrafficCar>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        { var g = tc.gameObject; g.transform.SetParent(scene.GetRootGameObjects().First(o => o.name == "Demonstration").transform); Object.DestroyImmediate(tc); Object.DestroyImmediate(g.GetComponent<Rigidbody>()); }
        foreach (var r in scene.GetRootGameObjects().Where(o => o.name.StartsWith("[Finale]")).ToArray()) Object.DestroyImmediate(r);
        GameObject Root(string n) => scene.GetRootGameObjects().First(o => o.name == n);
        var group = new GameObject("[Finale]").transform;

        sphere = Prim(PrimitiveType.Sphere); cube = Prim(PrimitiveType.Cube); cyl = Prim(PrimitiveType.Cylinder); quad = Prim(PrimitiveType.Quad);
        var soft = Gradient("SoftDot", (x, y) => 1.6f - 3.2f * new Vector2(x - .5f, y - .5f).magnitude);
        var disc = Gradient("Disc", (x, y) => (0.5f - new Vector2(x - .5f, y - .5f).magnitude) * 40f);
        dotWhite = Glow("Spark", Color.white, soft);
        dot = MapMat("MapTreasure", new Color(1f, .75f, .1f), disc);

        var overview = Root("Overview"); overview.SetActive(false);       // the asset pack's display shelf, far outside the map
        var city = Root("Demonstration").transform;
        var player = Object.FindFirstObjectByType<PlayerController>();
        player.gameObject.tag = "Player";
        if (!player.GetComponent<PlayerHealth>()) player.gameObject.AddComponent<PlayerHealth>();
        var old = player.transform.Find("PlayerMapDot"); if (old) Object.DestroyImmediate(old.gameObject);
        Part("PlayerMapDot", player.transform, quad, MapMat("MapPlayer", new Color(.2f, .9f, 1f), disc), Vector3.up * 95, Vector3.one * 7f, new Vector3(90, 0, 0), MapLayer);

        // Day 23: traffic. Cars that stand on the outer road start driving.
        var traffic = new GameObject("Traffic").transform; traffic.SetParent(group);
        foreach (var car in city.Cast<Transform>().Where(t => IsCar(t.name)).ToArray()) MakeTraffic(car, traffic);
        foreach (var car in city.Cast<Transform>().Where(t => IsCar(t.name))) { var o = car.GetComponent<NavMeshObstacle>() ?? car.gameObject.AddComponent<NavMeshObstacle>(); }

        Debug.Log("HEROPATH traffic cars " + traffic.childCount);

        // Day 24: walkable area for the guards
        traffic.gameObject.SetActive(false); player.gameObject.SetActive(false);
        var nav = new GameObject("NavMesh").AddComponent<NavMeshSurface>(); nav.transform.SetParent(group);
        nav.useGeometry = NavMeshCollectGeometry.PhysicsColliders; nav.collectObjects = CollectObjects.All;
        nav.BuildNavMesh(); Asset(nav.navMeshData, "NavMesh.asset");
        traffic.gameObject.SetActive(true); player.gameObject.SetActive(true);

        // Invisible walls around the map, so nobody can run off the edge
        var walk = NavMesh.CalculateTriangulation().vertices.Where(v => v.y < .6f).ToArray();
        float x0 = walk.Min(v => v.x) - .4f, x1 = walk.Max(v => v.x) + .4f, z0 = walk.Min(v => v.z) - .4f, z1 = walk.Max(v => v.z) + .4f;
        var walls = new GameObject("MapWalls").transform; walls.SetParent(group);
        foreach (var (cx, cz, sx, sz) in new[] { (x0 - .5f, (z0 + z1) / 2, 1f, z1 - z0 + 4), (x1 + .5f, (z0 + z1) / 2, 1f, z1 - z0 + 4), ((x0 + x1) / 2, z0 - .5f, x1 - x0 + 4, 1f), ((x0 + x1) / 2, z1 + .5f, x1 - x0 + 4, 1f) })
        { var w = new GameObject("Wall").AddComponent<BoxCollider>(); w.transform.SetParent(walls); w.transform.position = new Vector3(cx, 5, cz); w.size = new Vector3(sx, 12, sz); }
        Debug.Log($"HEROPATH walls x {x0:F1}..{x1:F1} z {z0:F1}..{z1:F1}");

        // Treasure spawn points: the ten old ones plus new ones around the whole map
        var tm = Object.FindFirstObjectByType<TreasureManager>();
        var spawnRoot = tm.transform.Find("SpawnPoints");
        foreach (var t in spawnRoot.Cast<Transform>().Where(t => t.name.StartsWith("SpawnPoints New")).ToArray()) Object.DestroyImmediate(t.gameObject);
        Vector2[] extra = { new(-9, 44), new(10, 44), new(20, 45), new(14, 60), new(-10, 70), new(28, 52), new(10, 84), new(22, 90), new(-12, 88), new(-28, 96), new(-9, 104), new(10, 104), new(20, 104), new(-10, 120), new(12, 124), new(48, 60), new(48, 90), new(-36, 60) };
        int added = 0;
        foreach (var e in extra)
            if (NavMesh.SamplePosition(new Vector3(e.x, 0, e.y), out var hit, 6f, NavMesh.AllAreas) && hit.position.y < .6f)
            { var s = new GameObject("SpawnPoints New (" + ++added + ")").transform; s.SetParent(spawnRoot); s.position = hit.position; }
        tm.spawnPoints = spawnRoot.Cast<Transform>().ToList();
        tm.treasurePrefab = TreasurePrefab();
        Debug.Log("HEROPATH spawn points " + tm.spawnPoints.Count);

        // Day 22: power-ups
        var powers = new GameObject("PowerUps").transform; powers.SetParent(group);
        var speed = PowerPrefab(PowerUp.Type.Speed, new Color(0f, .5f, 1f)); var clock = PowerPrefab(PowerUp.Type.Time, new Color(.05f, .8f, .15f)); var magnet = PowerPrefab(PowerUp.Type.Magnet, new Color(1f, .05f, .1f));
        foreach (var (p, x, z) in new[] { (speed, 0f, 7f), (clock, 6f, 21f), (magnet, -6f, 41f), (speed, 0f, 58f), (clock, -20f, 2f), (magnet, 24f, 2f), (clock, 0f, 85f), (speed, 0f, 104f), (magnet, 16f, 74f) })
        { var g = (GameObject)PrefabUtility.InstantiatePrefab(p); g.transform.SetParent(powers); NavMesh.SamplePosition(new Vector3(x, 0, z), out var h, 5f, NavMesh.AllAreas); g.transform.position = h.position; }

        // Day 24: guards. The character from Day 4 comes back as the enemy.
        var guards = new List<GuardAI>(); var red = MapMat("MapGuard", new Color(1f, .15f, .15f), disc);
        var alert = Lit("Alert", new Color(1f, .15f, .1f), new Color(2.5f, .2f, .1f));
        foreach (var p in new[] { new Vector3(3, 0, 38), new Vector3(-20, 0, 1), new Vector3(20, 0, 70), new Vector3(0, 0, 90) }) guards.Add(Guard(group, p, red, alert));

        // Night lights
        var night = new GameObject("NightLights").transform; night.SetParent(group);
        foreach (Transform t in city)
        {
            if (t.name.StartsWith("Spotlight")) { var l = new GameObject("Lamp").AddComponent<Light>(); l.transform.SetParent(night); l.transform.position = t.position + Vector3.up * 5.5f + t.forward * 1.5f; l.type = LightType.Point; l.color = new Color(1f, .75f, .42f); l.range = 17; l.intensity = 45; }
            string lit = t.name + "_NightLight"; var pre = AssetDatabase.LoadAssetAtPath<GameObject>(City + "Buildings/" + lit + ".prefab");
            if (pre) { var g = (GameObject)PrefabUtility.InstantiatePrefab(pre); g.transform.SetParent(night); g.transform.SetPositionAndRotation(t.position, t.rotation); foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); }
        }

        // Day 26: levels
        var lm = new GameObject("LevelManager").AddComponent<LevelManager>(); lm.transform.SetParent(group);
        lm.guards = guards.ToArray(); lm.trafficRoot = traffic.gameObject; lm.nightRoot = night.gameObject;
        var suns = scene.GetRootGameObjects().Where(o => o.name == "Directional Light").Select(o => o.GetComponent<Light>()).ToArray();
        lm.sun = suns[0]; for (int i = 1; i < suns.Length; i++) suns[i].gameObject.SetActive(false);
        lm.sun.shadows = LightShadows.Soft; lm.sun.transform.rotation = Quaternion.Euler(48, -35, 0);
        lm.daySky = RenderSettings.skybox;
        lm.nightSky = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.FindAssets("FS000_Night_01 t:Material").Select(AssetDatabase.GUIDToAssetPath).First(p => !p.Contains("Moonless")));
        lm.levels = new[] {
            new LevelData { levelName = "Level 1: Morning Walk", treasures = 5, time = 60, guards = 0, traffic = false, night = false },
            new LevelData { levelName = "Level 2: Rush Hour", treasures = 7, time = 90, guards = 1, traffic = true, night = false },
            new LevelData { levelName = "Level 3: Night Guard", treasures = 9, time = 110, guards = 4, traffic = true, night = true } };
        if (!Object.FindFirstObjectByType<AudioManager>()) new GameObject("[Finale] AudioManager").AddComponent<AudioManager>();

        // Day 29: look
        foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) if (v.isGlobal) v.sharedProfile = Profile();
        var cam = Camera.main; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        cam.cullingMask &= ~(1 << MapLayer); if (!cam.GetComponent<CameraShake>()) cam.gameObject.AddComponent<CameraShake>();

        // Day 27: minimap
        var rt = Asset(new RenderTexture(512, 512, 24), "Minimap.renderTexture");
        var map = new GameObject("MinimapCamera").AddComponent<Camera>(); map.transform.SetParent(group); map.orthographic = true; map.orthographicSize = 42; map.targetTexture = rt; map.farClipPlane = 200;
        map.clearFlags = CameraClearFlags.SolidColor; map.backgroundColor = new Color(.35f, .75f, 1f); map.gameObject.AddComponent<MinimapCamera>();
        BuildHud(rt);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
    }

    static Material MapMat(string name, Color c, Texture tex)
    {
        var m = Glow(name, c, tex); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_Blend", 0); return m;
    }

    static bool IsCar(string n) => !n.Contains("Wheel") && !n.Contains("Spoiler") && (n.StartsWith("Car_") || n.StartsWith("Van") || n.StartsWith("Futuristic"));

    static void MakeTraffic(Transform car, Transform root)
    {
        const float L = -45.1f, R = 59.9f, B = -1f, T = 134f; Vector3 p = car.position;
        float dl = p.x - L, dr = p.x - R, db = p.z - B, dt = p.z - T; float off;
        if (Mathf.Abs(dl) < 5) off = -dl; else if (Mathf.Abs(dr) < 5) off = dr; else if (Mathf.Abs(db) < 5) off = -db; else if (Mathf.Abs(dt) < 5) off = dt; else return;
        off = off > 0 ? 2.1f : -2.1f;                                   // outer or inner lane
        float l = L - off, r = R + off, b = B - off, t = T + off, k = 6f + off;
        var pts = new List<Vector3>();
        void Corner(float cx, float cz, float from) { for (int i = 0; i <= 6; i++) { float a = (from + i * 15) * Mathf.Deg2Rad; pts.Add(new Vector3(cx + Mathf.Cos(a) * k, p.y, cz + Mathf.Sin(a) * k)); } }
        Corner(r - k, b + k, 270); Corner(r - k, t - k, 0); Corner(l + k, t - k, 90); Corner(l + k, b + k, 180);
        if (off < 0) pts.Reverse();                                    // the inner lane drives the other way
        // start on the segment closest to where the car was parked
        int best = 0; float bd = 1e9f; Vector3 start = p;
        for (int i = 0; i < pts.Count; i++) { Vector3 a = pts[i], c = pts[(i + 1) % pts.Count], q = a + Vector3.Project(p - a, c - a); float u = Vector3.Dot(q - a, c - a) / (c - a).sqrMagnitude; q = Vector3.Lerp(a, c, u); if ((q - p).magnitude < bd) { bd = (q - p).magnitude; best = (i + 1) % pts.Count; start = q; } }
        car.SetParent(root); var go = car.gameObject;
        foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        car.position = start; car.rotation = Quaternion.LookRotation(pts[best] - start);
        var bounds = car.GetComponent<MeshFilter>().sharedMesh.bounds; var box = go.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = bounds.center; box.size = bounds.size;
        var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true;
        var tc = go.AddComponent<TrafficCar>(); tc.path = pts.ToArray(); tc.next = best;
    }

    static GuardAI Guard(Transform parent, Vector3 pos, Material mapMat, Material alert)
    {
        NavMesh.SamplePosition(pos, out var hit, 8f, NavMesh.AllAreas);
        var root = new GameObject("Guard"); root.transform.SetParent(parent); root.transform.position = hit.position; root.transform.rotation = Quaternion.Euler(0, 180, 0);
        var body = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models And Animation/Character/Ch03_nonPBR.fbx"));
        body.transform.SetParent(root.transform, false); var an = body.GetComponent<Animator>();
        an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Models And Animation/Player.controller"); an.applyRootMotion = false;
        var agent = root.AddComponent<NavMeshAgent>(); agent.acceleration = 14; agent.angularSpeed = 400; agent.radius = .4f; agent.height = 1.8f;
        var icon = new GameObject("Alert").transform; icon.SetParent(root.transform, false);
        Part("Bar", icon, cube, alert, Vector3.up * 2.75f, new Vector3(.16f, .5f, .16f)); Part("Dot", icon, cube, alert, Vector3.up * 2.32f, Vector3.one * .16f); icon.gameObject.SetActive(false);
        Part("MapDot", root.transform, quad, mapMat, Vector3.up * 92, Vector3.one * 6f, new Vector3(90, 0, 0), MapLayer);
        var g = root.AddComponent<GuardAI>(); g.animator = an; g.alertIcon = icon.gameObject; return g;
    }

    static VolumeProfile Profile()
    {
        var p = Asset(ScriptableObject.CreateInstance<VolumeProfile>(), "Look.asset");
        void Add<T>(System.Action<T> set) where T : VolumeComponent { var c = p.Add<T>(true); c.SetAllOverridesTo(false); set(c); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, p); }
        Add<Tonemapping>(c => c.mode.Override(TonemappingMode.Neutral));
        Add<Bloom>(c => { c.threshold.Override(1f); c.intensity.Override(.55f); c.scatter.Override(.6f); });
        Add<Vignette>(c => { c.intensity.Override(.22f); c.smoothness.Override(.5f); });
        Add<ColorAdjustments>(c => { c.postExposure.Override(.12f); c.contrast.Override(10f); c.saturation.Override(12f); });
        EditorUtility.SetDirty(p); return p;
    }

    // ---------- UI ----------
    static RectTransform UI(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size; return r;
    }
    static Image Img(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color c, Sprite s = null) { var i = UI(name, parent, anchor, pos, size).gameObject.AddComponent<Image>(); i.color = c; i.sprite = s; i.raycastTarget = false; return i; }
    static TextMeshProUGUI Txt(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string text, float fs, Color c, TextAlignmentOptions al = TextAlignmentOptions.Center)
    { var t = UI(name, parent, anchor, pos, size).gameObject.AddComponent<TextMeshProUGUI>(); t.text = text; t.fontSize = fs; t.color = c; t.alignment = al; t.fontStyle = FontStyles.Bold; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap; return t; }

    static Sprite HeartSprite()
    {
        const int n = 128; var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        { float a = 0; for (int s = 0; s < 4; s++) { float u = ((x + (s % 2) * .5f) / n - .5f) * 2.7f, v = ((y + (s / 2) * .5f) / n - .46f) * 2.7f; float q = u * u + v * v - 1; if (q * q * q - u * u * v * v * v < 0) a += .25f; } t.SetPixel(x, y, new Color(1f, .22f, .3f, a)); }
        return SaveSprite(t, "Heart.png");
    }
    static Sprite ArrowSprite()
    {
        const int n = 128; var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float u = Mathf.Abs(x - 63.5f) / 64f, v = y / 127f; bool inside = v < 1 - u * 1.5f && v > .28f - u * .5f + .0f && u < .62f; t.SetPixel(x, y, new Color(1f, .8f, .2f, inside ? 1 : 0)); }
        return SaveSprite(t, "Arrow.png");
    }
    static Sprite SaveSprite(Texture2D t, string file)
    {
        t.Apply(); System.IO.File.WriteAllBytes(Dir + file, t.EncodeToPNG()); AssetDatabase.ImportAsset(Dir + file);
        var ti = (TextureImporter)AssetImporter.GetAtPath(Dir + file); ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.alphaIsTransparency = true; ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(Dir + file);
    }

    static void BuildHud(RenderTexture map)
    {
        var canvas = Object.FindFirstObjectByType<Canvas>().transform; var gm = Object.FindFirstObjectByType<GameManager>();
        var prev = canvas.Find("HUD"); if (prev) Object.DestroyImmediate(prev.gameObject);
        var hudR = UI("HUD", canvas, Vector2.one * .5f, Vector2.zero, Vector2.zero); hudR.anchorMin = Vector2.zero; hudR.anchorMax = Vector2.one; hudR.sizeDelta = Vector2.zero; hudR.SetAsFirstSibling();
        var hud = hudR.gameObject.AddComponent<HUD>(); Color dark = new Color(.05f, .08f, .14f, .72f);
        Vector2 TL = new(0, 1), BL = new(0, 0), TC = new(.5f, 1), C = Vector2.one * .5f;

        hud.levelText = Txt("Level", hudR, TL, new(44, -28), new(700, 50), "Level", 34, Color.white, TextAlignmentOptions.Left);
        var heart = HeartSprite(); hud.hearts = new Image[3];
        for (int i = 0; i < 3; i++) hud.hearts[i] = Img("Heart", hudR, TL, new(40 + i * 72, -84), new(64, 64), Color.white, heart);
        Img("StaminaBack", hudR, TL, new(44, -164), new(300, 22), dark);
        var white = SaveSprite(White(), "White.png");
        hud.staminaFill = Img("StaminaFill", hudR, TL, new(47, -167), new(294, 16), new Color(.25f, .9f, 1f), white); hud.staminaFill.type = Image.Type.Filled; hud.staminaFill.fillMethod = Image.FillMethod.Horizontal;

        var disc = SaveSprite(DiscTexture(), "DiscUI.png"); Img("MapBorder", hudR, BL, new(34, 34), new(288, 288), Color.white, disc);
        var frame = Img("Minimap", hudR, BL, new(40, 40), new(276, 276), Color.white, disc); frame.gameObject.AddComponent<Mask>();
        var raw = UI("Map", frame.transform, C, Vector2.zero, new(276, 276)).gameObject.AddComponent<RawImage>(); raw.texture = map; raw.raycastTarget = false;

        var comp = Img("Compass", hudR, TC, new(0, -24), new(120, 120), dark, disc);
        hud.arrow = Img("Arrow", comp.transform, C, Vector2.zero, new(78, 78), Color.white, ArrowSprite()).rectTransform;
        hud.distanceText = Txt("Distance", comp.transform, new(.5f, 0), new(0, -46), new(200, 40), "0 m", 32, Color.white);
        hud.messageText = Txt("Message", hudR, C, new(0, 210), new(1500, 140), "", 84, new Color(1f, .85f, .25f));
        hud.messageText.outlineWidth = .2f; hud.messageText.outlineColor = new Color32(20, 20, 40, 255);
        var flash = Img("HitFlash", hudR, C, Vector2.zero, Vector2.zero, Color.clear); flash.rectTransform.anchorMin = Vector2.zero; flash.rectTransform.anchorMax = Vector2.one; flash.rectTransform.sizeDelta = Vector2.zero; hud.hitFlash = flash;

        var oldScore = gm.winPanel.transform.Find("Score"); if (oldScore) Object.DestroyImmediate(oldScore.gameObject);
        hud.scoreText = Txt("Score", gm.winPanel.transform, C, new(0, -170), new(1200, 70), "", 52, new Color(1f, .85f, .25f));
        foreach (var p in new[] { gm.winPanel, gm.gameOverPanel, gm.pauseManager.pauseMenuPanel }) { if (!p.GetComponent<PanelPop>()) p.AddComponent<PanelPop>(); var im = p.GetComponent<Image>(); im.color = new Color(.05f, .08f, .16f, .88f); im.sprite = null; foreach (var t in p.GetComponentsInChildren<TextMeshProUGUI>(true)) if (t.name.EndsWith("Text")) t.color = Color.white; }
        var next = gm.gameOverPanel.transform.Find("Next"); if (next) next.gameObject.SetActive(false);   // no "next level" after losing
        foreach (var n in new[] { "TreasureUI", "Timer UI" }) { var t = canvas.Find(n); t.GetComponent<Image>().sprite = null; t.GetComponent<Image>().color = dark; t.GetComponentInChildren<TextMeshProUGUI>().color = Color.white; }
    }
    static Texture2D DiscTexture() { const int n = 512; var t = new Texture2D(n, n, TextureFormat.RGBA32, false); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(n / 2f - 1 - new Vector2(x - n / 2f + .5f, y - n / 2f + .5f).magnitude))); return t; }
    static Texture2D White() { var t = new Texture2D(8, 8); t.SetPixels(Enumerable.Repeat(Color.white, 64).ToArray()); return t; }

    // ---------- main menu ----------
    static void BuildMenu()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        var menu = Object.FindFirstObjectByType<MainMenu>(); var root = menu.transform; Vector2 C = Vector2.one * .5f;
        foreach (var n in new[] { "Title", "Best", "OptionPanel" }) { var t = root.Find(n); if (t) Object.DestroyImmediate(t.gameObject); }
        root.GetComponent<Image>().color = new Color(.07f, .1f, .2f); root.GetComponent<Image>().sprite = null; root.Find("MainMenu").GetComponent<Image>().color = Color.clear;
        Txt("Title", root, C, new(0, 330), new(1600, 170), "HERO'S PATH", 150, new Color(1f, .8f, .25f));
        menu.bestText = Txt("Best", root, C, new(0, -330), new(1200, 60), "", 40, new Color(.7f, .85f, 1f));

        var panel = UI("OptionPanel", root, C, new(0, -70), new(900, 560)); var im = panel.gameObject.AddComponent<Image>(); im.color = new Color(.12f, .17f, .32f); panel.gameObject.AddComponent<PanelPop>();
        Txt("Head", panel, C, new(0, 225), new(800, 90), "OPTIONS", 70, Color.white);
        var opt = panel.gameObject.AddComponent<OptionsMenu>(); opt.musicSlider = MakeSlider(panel, "MUSIC", 80); opt.sfxSlider = MakeSlider(panel, "SOUND", -40);
        var b = UI("Close", panel, C, new(0, -210), new(300, 92)); var bi = b.gameObject.AddComponent<Image>(); bi.sprite = button; var btn = b.gameObject.AddComponent<Button>(); Txt("Text", b, C, new(0, 4), new(300, 80), "BACK", 38, new Color(.3f, .3f, .35f));
        UnityEventTools.AddPersistentListener(btn.onClick, menu.CloseOptionPanel);
        menu.optionPanel = panel.gameObject; panel.gameObject.SetActive(false);
        if (!Object.FindFirstObjectByType<AudioManager>()) new GameObject("[Finale] AudioManager").AddComponent<AudioManager>();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
    }

    static Slider MakeSlider(Transform parent, string label, float y)
    {
        Vector2 C = Vector2.one * .5f; Txt(label, parent, C, new(-270, y), new(260, 60), label, 42, Color.white, TextAlignmentOptions.Left);
        var r = UI(label + "Slider", parent, C, new(140, y), new(480, 40)); var s = r.gameObject.AddComponent<Slider>();
        Img("Back", r, C, Vector2.zero, new(480, 16), new Color(0, 0, 0, .4f)); var fill = Img("Fill", r, C, Vector2.zero, Vector2.zero, new Color(1f, .8f, .25f)); var h = Img("Handle", r, C, Vector2.zero, new(44, 44), Color.white, round); h.raycastTarget = true;
        s.fillRect = fill.rectTransform; s.handleRect = h.rectTransform; s.targetGraphic = h; s.value = .5f;
        fill.rectTransform.sizeDelta = new(0, -24); h.rectTransform.sizeDelta = new(44, 4); return s;
    }

    // ---------- Day 30 ----------
    [MenuItem("Hero's Path/Build Mac Game")]
    public static void BuildGame()
    {
        var r = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Gameplay.unity" }, "Builds/HerosPath.app", BuildTarget.StandaloneOSX, BuildOptions.None);
        Debug.Log("HEROPATH player " + r.summary.result + " " + r.summary.totalSize / 1048576 + " MB in " + r.summary.totalTime);
    }
}
