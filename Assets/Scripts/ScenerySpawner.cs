using System.Collections.Generic;
using UnityEngine;

public class ScenerySpawner : MonoBehaviour
{
    public Transform player;
    public float spacing = 10f;
    public float aheadDistance = 60f;
    public float sideOffset = 7f;

    float nextZ;
    readonly List<GameObject> items = new List<GameObject>();

    void Start()
    {
        nextZ = player.position.z;
    }

    void Update()
    {
        while (nextZ < player.position.z + aheadDistance)
        {
            Spawn(-sideOffset, nextZ);
            Spawn(sideOffset, nextZ);
            nextZ += spacing;
        }

        for (int i = items.Count - 1; i >= 0; i--)
        {
            if (items[i].transform.position.z < player.position.z - 20f)
            {
                Destroy(items[i]);
                items.RemoveAt(i);
            }
        }
    }

    void Spawn(float x, float z)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        float h = Random.Range(2f, 6f);
        g.transform.position = new Vector3(x, h / 2f, z);
        g.transform.localScale = new Vector3(2f, h, 2f);
        g.GetComponent<Renderer>().material.color = Color.HSVToRGB(Random.value, 0.4f, 0.9f);
        Destroy(g.GetComponent<Collider>());
        items.Add(g);
    }
}