using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using CampusTycoon;

public class CampusEnvironment : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Create();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Create();
    }

    private static void Create()
    {
        if (FindFirstObjectByType<CampusEnvironment>() != null) return;
        new GameObject("CampusEnvironment").AddComponent<CampusEnvironment>();
    }

    private struct Mood
    {
        public Color sky;
        public Color horizon;
        public Color ground;
        public Color leaves;
        public Color building;
        public Color window;
        public Color lamp;
        public Color sun;
        public float sunPower;
        public float sunHeight;
        public float exposure;
        public bool lamps;
        public bool stars;
        public bool windowsLit;
    }

    private ProceduralBoardGenerator board;
    private Material baseMaterial;
    private Light sunLight;
    private Transform root;
    private int shownLevel = -1;
    private readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

    private void Update()
    {
        if (board == null) board = FindFirstObjectByType<ProceduralBoardGenerator>();
        if (board == null || board.levelData == null) return;
        if (baseMaterial == null) baseMaterial = FindBaseMaterial();
        if (baseMaterial == null) return;

        int level = Mathf.Clamp(board.levelData.LevelNumber, 1, 3);
        if (level == shownLevel) return;
        shownLevel = level;
        Build(GetMood(level));
    }

    private Material FindBaseMaterial()
    {
        if (board.sharedBoardMaterial != null) return board.sharedBoardMaterial;
        Renderer r = board.GetComponentInChildren<Renderer>();
        return r != null ? r.sharedMaterial : null;
    }

    private static Mood GetMood(int level)
    {
        Mood m = new Mood();
        if (level == 1)
        {
            m.sky = new Color(0.37f, 0.66f, 0.93f);
            m.horizon = new Color(0.85f, 0.94f, 0.99f);
            m.ground = new Color(0.48f, 0.71f, 0.38f);
            m.leaves = new Color(0.25f, 0.60f, 0.34f);
            m.building = new Color(0.84f, 0.86f, 0.92f);
            m.window = new Color(0.42f, 0.65f, 0.85f);
            m.lamp = new Color(1f, 0.95f, 0.75f);
            m.sun = new Color(1f, 0.96f, 0.88f);
            m.sunPower = 1.1f;
            m.sunHeight = 55f;
            m.exposure = 1.3f;
        }
        else if (level == 2)
        {
            m.sky = new Color(0.30f, 0.32f, 0.65f);
            m.horizon = new Color(0.93f, 0.54f, 0.63f);
            m.ground = new Color(0.36f, 0.52f, 0.30f);
            m.leaves = new Color(0.18f, 0.42f, 0.28f);
            m.building = new Color(0.30f, 0.30f, 0.52f);
            m.window = new Color(1f, 0.83f, 0.42f);
            m.lamp = new Color(1f, 0.72f, 0.30f);
            m.sun = new Color(1f, 0.70f, 0.45f);
            m.sunPower = 0.8f;
            m.sunHeight = 18f;
            m.exposure = 0.9f;
            m.lamps = true;
            m.windowsLit = true;
        }
        else
        {
            m.sky = new Color(0.06f, 0.10f, 0.28f);
            m.horizon = new Color(0.16f, 0.18f, 0.43f);
            m.ground = new Color(0.12f, 0.22f, 0.29f);
            m.leaves = new Color(0.08f, 0.22f, 0.22f);
            m.building = new Color(0.08f, 0.11f, 0.29f);
            m.window = new Color(0.13f, 0.83f, 0.93f);
            m.lamp = new Color(0.40f, 0.90f, 1f);
            m.sun = new Color(0.55f, 0.65f, 1f);
            m.sunPower = 0.45f;
            m.sunHeight = 30f;
            m.exposure = 0.45f;
            m.lamps = true;
            m.stars = true;
            m.windowsLit = true;
        }
        return m;
    }

    private void Build(Mood m)
    {
        if (root != null) Destroy(root.gameObject);
        foreach (Material old in materials.Values) Destroy(old);
        materials.Clear();

        root = new GameObject("CampusDecor").transform;
        root.SetParent(transform, false);

        ApplyLighting(m);
        BuildGround(m);
        BuildTrees(m);
        BuildBuildings(m);
        BuildLamps(m);
        BuildStars(m);
    }

    private void ApplyLighting(Mood m)
    {
        if (sunLight == null) sunLight = FindSun();
        if (sunLight != null)
        {
            sunLight.color = m.sun;
            sunLight.intensity = m.sunPower;
            sunLight.transform.rotation = Quaternion.Euler(m.sunHeight, -30f, 0f);
            RenderSettings.sun = sunLight;
        }

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = m.horizon;
        RenderSettings.fogStartDistance = 70f;
        RenderSettings.fogEndDistance = 260f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Color.Lerp(m.sky, Color.white, 0.55f);

        Camera cam = Camera.main;
        Shader skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader != null)
        {
            Material sky = new Material(skyShader);
            sky.SetColor("_SkyTint", m.sky);
            sky.SetColor("_GroundColor", m.horizon);
            sky.SetFloat("_Exposure", m.exposure);
            sky.SetFloat("_AtmosphereThickness", 0.8f);
            sky.SetFloat("_SunSize", m.stars ? 0.01f : 0.04f);
            RenderSettings.skybox = sky;
            if (cam != null) cam.clearFlags = CameraClearFlags.Skybox;
        }
        else if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = m.horizon;
        }
    }

    private Light FindSun()
    {
        if (RenderSettings.sun != null) return RenderSettings.sun;
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) return l;
        return null;
    }

    private void BuildGround(Mood m)
    {
        Prim(PrimitiveType.Cube, new Vector3(0f, -0.34f, 0f), new Vector3(600f, 0.2f, 600f), m.ground, false);
    }

    private void BuildTrees(Mood m)
    {
        System.Random rng = new System.Random(7);
        for (int i = 0; i < 60; i++)
        {
            float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            float dist = 26f + (float)rng.NextDouble() * 24f;
            float size = 0.8f + (float)rng.NextDouble() * 0.7f;
            Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
            Prim(PrimitiveType.Cylinder, pos + Vector3.up * (0.9f * size), new Vector3(0.35f * size, 0.9f * size, 0.35f * size), new Color(0.42f, 0.29f, 0.17f), false);
            Prim(PrimitiveType.Sphere, pos + Vector3.up * (2.4f * size), Vector3.one * (2.2f * size), m.leaves, false);
        }
    }

    private void BuildBuildings(Mood m)
    {
        System.Random rng = new System.Random(11);
        for (int i = 0; i < 16; i++)
        {
            float angle = i * Mathf.PI * 2f / 16f + (float)rng.NextDouble() * 0.15f;
            float dist = 40f + (float)rng.NextDouble() * 10f;
            float w = 5f + (float)rng.NextDouble() * 5f;
            float h = 10f + (float)rng.NextDouble() * 16f;

            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
            Vector3 pos = dir * dist + Vector3.up * (h * 0.5f - 0.3f);

            GameObject body = Prim(PrimitiveType.Cube, pos, new Vector3(w, h, w), m.building, false);
            body.transform.rotation = rot;

            Vector3 side = Vector3.Cross(Vector3.up, dir);
            for (float y = 2f; y < h - 1.5f; y += 3.5f)
            {
                for (int c = -1; c <= 1; c++)
                {
                    Vector3 wp = dir * (dist - w * 0.5f - 0.05f) + side * (c * w * 0.28f) + Vector3.up * (y - 0.3f);
                    GameObject win = Prim(PrimitiveType.Cube, wp, new Vector3(1.1f, 1.2f, 0.1f), m.window, m.windowsLit);
                    win.transform.rotation = rot;
                }
            }
        }
    }

    private void BuildLamps(Mood m)
    {
        if (!m.lamps) return;
        for (int i = 0; i < 12; i++)
        {
            float angle = i * Mathf.PI * 2f / 12f + 0.26f;
            Vector3 pos = new Vector3(Mathf.Cos(angle) * 17f, 0f, Mathf.Sin(angle) * 17f);
            Prim(PrimitiveType.Cylinder, pos + Vector3.up * 1.2f, new Vector3(0.12f, 1.2f, 0.12f), new Color(0.12f, 0.14f, 0.20f), false);
            Prim(PrimitiveType.Sphere, pos + Vector3.up * 2.55f, Vector3.one * 0.55f, m.lamp, true);
        }
    }

    private void BuildStars(Mood m)
    {
        if (!m.stars) return;
        System.Random rng = new System.Random(5);
        for (int i = 0; i < 90; i++)
        {
            float azimuth = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            float elevation = (18f + (float)rng.NextDouble() * 62f) * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(
                Mathf.Cos(elevation) * Mathf.Cos(azimuth),
                Mathf.Sin(elevation),
                Mathf.Cos(elevation) * Mathf.Sin(azimuth)) * 90f;
            Prim(PrimitiveType.Sphere, pos, Vector3.one * 0.6f, Color.white, true);
        }
    }

    private GameObject Prim(PrimitiveType type, Vector3 position, Vector3 scale, Color color, bool glow)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.transform.SetParent(root, false);
        go.transform.position = position;
        go.transform.localScale = scale;
        Destroy(go.GetComponent<Collider>());
        Renderer rend = go.GetComponent<Renderer>();
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.sharedMaterial = GetMaterial(color, glow);
        return go;
    }

    private Material GetMaterial(Color color, bool glow)
    {
        string key = ColorUtility.ToHtmlStringRGB(color) + (glow ? "g" : "n");
        if (materials.TryGetValue(key, out Material cached)) return cached;

        Material mat = new Material(baseMaterial);
        mat.SetColor("_BaseColor", color);
        mat.color = color;
        if (glow)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 1.1f);
        }
        materials[key] = mat;
        return mat;
    }
}