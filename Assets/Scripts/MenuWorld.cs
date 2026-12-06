using System.Collections.Generic;
using UnityEngine;

// Put on an empty object called "MenuWorld" in the MainMenu scene.
// It builds a road with lane lines, grass, and rows of your own buildings and trees.
// Everything scrolls away from the camera, so the runner looks like he is running toward you.
public class MenuWorld : MonoBehaviour
{
    [Header("Your models (use the same ones as the game)")]
    public GameObject[] buildingPrefabs;
    public GameObject[] treePrefabs;
    public float buildingScale = 1f;
    public float treeScale = 1f;
    public float facingOffset = 0f;      // turn the buildings if their fronts face away from the road

    [Header("Road")]
    public float roadWidth = 10f;
    public float laneDistance = 3f;      // same as Lane Distance on the Player
    public float tileLength = 8f;        // length of one dash pattern

    [Header("Layout")]
    public float buildingGap = 6f;       // space between the road edge and the buildings
    public float buildingSpacing = 16f;
    public float treeSpacing = 7f;
    public float length = 180f;          // how far the city stretches
    public float speed = 8f;             // how fast everything scrolls

    [Header("Sky and fog")]
    public Camera menuCamera;
    public Color skyColor = new Color(0.55f, 0.75f, 0.95f);
    public Color grassColor = new Color(0.35f, 0.62f, 0.32f);
    public float fogStart = 40f;
    public float fogEnd = 150f;

    const float nearZ = 10f;             // scenery starts behind the camera and flows away

    readonly List<Transform> moving = new List<Transform>();
    Material roadMat;

    void Start()
    {
        Camera cam = menuCamera != null ? menuCamera : Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = skyColor;
        }

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = skyColor;
        RenderSettings.fogStartDistance = fogStart;
        RenderSettings.fogEndDistance = fogEnd;

        BuildGround();
        BuildScenery();
    }

    // ---------- Road and grass ----------

    void BuildGround()
    {
        float centerZ = nearZ - length * 0.5f;

        GameObject grass = MakeFlatQuad("Grass", new Vector3(0f, -0.02f, centerZ), new Vector2(240f, length));
        grass.GetComponent<Renderer>().material.color = grassColor;

        GameObject road = MakeFlatQuad("Road", new Vector3(0f, 0f, centerZ), new Vector2(roadWidth, length));
        Renderer r = road.GetComponent<Renderer>();
        roadMat = r.material;
        roadMat.color = Color.white;
        roadMat.mainTexture = MakeRoadTexture();
        roadMat.mainTextureScale = new Vector2(1f, length / tileLength);
    }

    GameObject MakeFlatQuad(string name, Vector3 pos, Vector2 size)
    {
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = name;
        Destroy(q.GetComponent<Collider>());
        q.transform.SetParent(transform, false);
        q.transform.position = pos;
        q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // lies flat, facing up
        q.transform.localScale = new Vector3(size.x, size.y, 1f);
        q.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return q;
    }

    Texture2D MakeRoadTexture()
    {
        int w = 256, h = 256;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;
        tex.anisoLevel = 8;

        Color asphalt = new Color(0.17f, 0.17f, 0.20f);
        Color line = new Color(0.95f, 0.95f, 0.88f);

        float px = w / roadWidth;                     // pixels per world unit
        float lineHalf = 0.07f * px;
        float left = w * 0.5f - laneDistance * 0.5f * px;
        float right = w * 0.5f + laneDistance * 0.5f * px;
        float edgeL = w * 0.5f - (roadWidth * 0.5f - 0.4f) * px;
        float edgeR = w * 0.5f + (roadWidth * 0.5f - 0.4f) * px;

        Color[] pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            bool dash = y < h * 0.5f;
            for (int x = 0; x < w; x++)
            {
                float n = Random.Range(-0.015f, 0.015f);
                Color c = new Color(asphalt.r + n, asphalt.g + n, asphalt.b + n);

                if (dash && (Mathf.Abs(x - left) < lineHalf || Mathf.Abs(x - right) < lineHalf)) c = line;
                if (Mathf.Abs(x - edgeL) < lineHalf * 1.4f || Mathf.Abs(x - edgeR) < lineHalf * 1.4f) c = line;

                pixels[y * w + x] = c;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply(true);
        return tex;
    }

    // ---------- Buildings and trees ----------

    void BuildScenery()
    {
        float half = roadWidth * 0.5f;

        for (int side = -1; side <= 1; side += 2)
        {
            if (buildingPrefabs != null && buildingPrefabs.Length > 0)
            {
                for (float z = nearZ; z > nearZ - length; z -= buildingSpacing * Random.Range(0.8f, 1.3f))
                {
                    GameObject p = buildingPrefabs[Random.Range(0, buildingPrefabs.Length)];
                    if (p == null) continue;
                    float x = side * (half + buildingGap + Random.Range(0f, 1.5f));
                    float yaw = (side < 0 ? 90f : -90f) + facingOffset;
                    Spawn(p, new Vector3(x, 0f, z), yaw, buildingScale);
                }
            }

            if (treePrefabs != null && treePrefabs.Length > 0)
            {
                for (float z = nearZ; z > nearZ - length; z -= treeSpacing * Random.Range(0.8f, 1.3f))
                {
                    GameObject p = treePrefabs[Random.Range(0, treePrefabs.Length)];
                    if (p == null) continue;
                    float x = side * (half + 1.8f + Random.Range(0f, 1.5f));
                    Spawn(p, new Vector3(x, 0f, z), Random.Range(0f, 360f), treeScale * Random.Range(0.9f, 1.2f));
                }
            }
        }
    }

    void Spawn(GameObject prefab, Vector3 pos, float yaw, float scale)
    {
        // Keeps the model's own rotation (some models have a -90 built in) and adds our turn
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f) * prefab.transform.rotation;
        GameObject g = Instantiate(prefab, pos, rot, transform);
        g.transform.localScale = prefab.transform.localScale * scale;
        moving.Add(g.transform);
    }

    // ---------- Movement ----------

    void Update()
    {
        float dz = speed * Time.deltaTime;
        float endZ = nearZ - length;

        for (int i = 0; i < moving.Count; i++)
        {
            Transform t = moving[i];
            Vector3 p = t.position;
            p.z -= dz;
            if (p.z < endZ) p.z += length;      // jump back to the start when it has flowed away
            t.position = p;
        }

        // The dashed lane lines slide along with the scenery
        if (roadMat != null)
            roadMat.mainTextureOffset = new Vector2(0f, (Time.time * speed / tileLength) % 1f);
    }
}