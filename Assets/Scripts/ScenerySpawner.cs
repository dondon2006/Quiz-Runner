using System.Collections.Generic;
using UnityEngine;

public class ScenerySpawner : MonoBehaviour
{
    public PlayerController player;
    public float aheadDistance = 120f;
    public float behindDistance = 20f;
    public float roadHalfWidth = 5f;

    [Header("Your models (leave a list empty to use simple shapes)")]
    public GameObject[] buildingPrefabs;
    public GameObject[] treePrefabs;
    public GameObject[] cloudPrefabs;

    [Header("Size and placement")]
    public float buildingScale = 1f;
    public float treeScale = 1f;
    public float cloudScale = 1f;
    public float buildingSideOffset = 10f;  // road center to the middle of a building
    public float treeSideOffset = 6.5f;
    public float buildingSpacing = 9f;
    public float treeSpacing = 6f;
    public float buildingYaw = 0f;          // set to 180 if buildings face away from the road

    float nextBuildingZ, nextStripeZ, nextTreeZ, nextCloudZ;
    readonly List<GameObject> items = new List<GameObject>();

    static readonly Color[] buildingColors =
    {
        new Color(0.95f, 0.62f, 0.45f),
        new Color(0.96f, 0.80f, 0.40f),
        new Color(0.40f, 0.75f, 0.70f),
        new Color(0.62f, 0.55f, 0.90f),
        new Color(0.90f, 0.50f, 0.65f),
        new Color(0.50f, 0.70f, 0.95f)
    };

    void Start()
    {
        float z = player.transform.position.z - 10f;
        nextBuildingZ = nextStripeZ = nextTreeZ = nextCloudZ = z;
    }

    void Update()
    {
        float z = player.transform.position.z;
        float limit = z + aheadDistance;

        while (nextBuildingZ < limit)
        {
            SpawnBuilding(-1, nextBuildingZ);
            SpawnBuilding(1, nextBuildingZ);
            nextBuildingZ += buildingSpacing;
        }

        while (nextStripeZ < limit)
        {
            float half = player.laneDistance / 2f;
            SpawnStripe(-half, nextStripeZ);
            SpawnStripe(half, nextStripeZ);
            nextStripeZ += 6f;
        }

        while (nextTreeZ < limit)
        {
            SpawnTree(-1, nextTreeZ + Random.Range(0f, 3f));
            SpawnTree(1, nextTreeZ + Random.Range(0f, 3f));
            nextTreeZ += treeSpacing;
        }

        while (nextCloudZ < limit + 40f)
        {
            SpawnCloud(nextCloudZ);
            nextCloudZ += 22f;
        }

        for (int i = items.Count - 1; i >= 0; i--)
        {
            if (items[i] == null)
            {
                items.RemoveAt(i);
            }
            else if (items[i].transform.position.z < z - behindDistance)
            {
                Destroy(items[i]);
                items.RemoveAt(i);
            }
        }
    }

    // A simple shape (cube, sphere...) with no collider
    GameObject Make(PrimitiveType type, Vector3 pos, Vector3 scale, Color color)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(transform);
        g.transform.position = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().material.color = color;
        items.Add(g);
        return g;
    }

    // One of your own models, with its colliders removed.
    // The model's own rotation (for example -90 on X from Blender) is kept,
    // and our spin around the Y axis is added on top.
    GameObject Place(GameObject prefab, Vector3 pos, Quaternion rot, float scale)
    {
        GameObject g = Instantiate(prefab, pos, rot * prefab.transform.rotation, transform);
        g.transform.localScale = prefab.transform.localScale * scale;
        foreach (Collider c in g.GetComponentsInChildren<Collider>()) Destroy(c);
        items.Add(g);
        return g;
    }

    void SpawnBuilding(int side, float z)
    {
        if (buildingPrefabs != null && buildingPrefabs.Length > 0)
        {
            GameObject prefab = buildingPrefabs[Random.Range(0, buildingPrefabs.Length)];
            if (prefab != null)
            {
                float x = side * (buildingSideOffset + Random.Range(0f, 3f));
                Quaternion rot = Quaternion.Euler(0f, (side < 0 ? 90f : -90f) + buildingYaw, 0f);
                Place(prefab, new Vector3(x, 0f, z), rot, buildingScale * Random.Range(0.9f, 1.2f));
                return;
            }
        }

        // Simple shapes
        float h = Random.Range(5f, 16f);
        float w = Random.Range(3f, 5f);
        float d = Random.Range(4f, 6f);
        float sx = side * (roadHalfWidth + 4f + w / 2f + Random.Range(0f, 3f));
        Color c = buildingColors[Random.Range(0, buildingColors.Length)];
        Color dark = new Color(c.r * 0.7f, c.g * 0.7f, c.b * 0.7f);
        Make(PrimitiveType.Cube, new Vector3(sx, h / 2f, z), new Vector3(w, h, d), c);
        Make(PrimitiveType.Cube, new Vector3(sx, h + 0.25f, z), new Vector3(w + 0.4f, 0.5f, d + 0.4f), dark);
    }

    void SpawnTree(int side, float z)
    {
        if (treePrefabs != null && treePrefabs.Length > 0)
        {
            GameObject prefab = treePrefabs[Random.Range(0, treePrefabs.Length)];
            if (prefab != null)
            {
                float x = side * (treeSideOffset + Random.Range(0f, 1.5f));
                Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                Place(prefab, new Vector3(x, 0f, z), rot, treeScale * Random.Range(0.8f, 1.3f));
                return;
            }
        }

        // Simple shapes
        float sx = side * (roadHalfWidth + 1.2f + Random.Range(0f, 1.5f));
        float s = Random.Range(1.8f, 2.8f);
        Make(PrimitiveType.Cylinder, new Vector3(sx, 1f, z), new Vector3(0.4f, 1f, 0.4f), new Color(0.45f, 0.30f, 0.18f));
        Make(PrimitiveType.Sphere, new Vector3(sx, 2f + s * 0.35f, z), Vector3.one * s, new Color(0.2f, Random.Range(0.55f, 0.75f), 0.3f));
    }

    void SpawnStripe(float x, float z)
    {
        Make(PrimitiveType.Cube, new Vector3(x, 0.03f, z), new Vector3(0.15f, 0.02f, 2.5f), new Color(0.95f, 0.95f, 0.95f));
    }

    void SpawnCloud(float z)
    {
        Vector3 pos = new Vector3(Random.Range(-50f, 50f), Random.Range(20f, 30f), z);

        if (cloudPrefabs != null && cloudPrefabs.Length > 0)
        {
            GameObject prefab = cloudPrefabs[Random.Range(0, cloudPrefabs.Length)];
            if (prefab != null)
            {
                Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                Place(prefab, pos, rot, cloudScale * Random.Range(0.8f, 1.3f));
                return;
            }
        }

        Vector3 scale = new Vector3(Random.Range(8f, 14f), Random.Range(2f, 3.5f), Random.Range(4f, 6f));
        Make(PrimitiveType.Sphere, pos, scale, Color.white);
    }
}