using System.Collections.Generic;
using TMPro;
using UnityEngine;

public enum PowerUpType { Shield, Fifty, Slow, Double }

// Put on an empty object called "PowerUps".
public class PowerUpSpawner : MonoBehaviour
{
    public PlayerController player;
    public QuizManager quiz;

    [Header("Spawning")]
    [Range(0f, 1f)] public float spawnChance = 0.7f;   // chance of a power-up per question
    [Range(0f, 1f)] public float highChance = 0.35f;   // share that float high (need a jump)
    public float highHeight = 2.8f;                    // height of the high ones
    public float lowHeight = 1.1f;                     // height of the normal ones

    [Header("Look")]
    public float size = 1.2f;                          // overall size of every power-up

    [Header("Pickup")]
    public float pickupRadiusX = 1.3f;
    public float pickupRadiusZ = 0.9f;
    public float pickupRadiusY = 1.5f;

    class Item
    {
        public GameObject go;
        public Transform body;   // orb + icon, bobs and pulses
        public Transform ring;   // spinning ring
        public PowerUpType type;
        public float x, y, z;
        public float phase;
    }

    readonly List<Item> items = new List<Item>();

    public static string NameOf(PowerUpType t)
    {
        switch (t)
        {
            case PowerUpType.Shield: return "SHIELD";
            case PowerUpType.Fifty: return "50/50";
            case PowerUpType.Slow: return "SLOW";
            default: return "x2";
        }
    }

    public static Color ColorOf(PowerUpType t)
    {
        switch (t)
        {
            case PowerUpType.Shield: return new Color(0.2f, 0.9f, 1f);
            case PowerUpType.Fifty: return new Color(0.7f, 0.3f, 1f);
            case PowerUpType.Slow: return new Color(1f, 0.9f, 0.2f);
            default: return new Color(1f, 0.55f, 0.1f);
        }
    }

    // Called by QuizManager each time a new question appears
    public void SpawnForQuestion(float startZ, float rowZ)
    {
        if (Random.value > spawnChance) return;

        PowerUpType type = (PowerUpType)Random.Range(0, 4);
        int lane = Random.Range(0, 3);
        float x = (lane - 1) * player.laneDistance;
        float z = Random.Range(startZ + 12f, rowZ - 12f);   // keeps clear of the gates
        float y = (Random.value < highChance) ? highHeight : lowHeight;

        Build(type, x, y, z);
    }

    // Makes a cube/sphere/cylinder with a glowing colour and no collider
    GameObject Prim(PrimitiveType shape, Transform parent, Vector3 pos, Vector3 scale, Color c, float glow)
    {
        GameObject g = GameObject.CreatePrimitive(shape);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;

        Material m = g.GetComponent<Renderer>().material;
        m.color = c;
        if (glow > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * glow);
        }
        return g;
    }

    TextMeshPro MakeText(Transform parent, string text, Vector3 pos, float fontSize, Color c, Vector2 box)
    {
        GameObject t = new GameObject("Text");
        t.transform.SetParent(parent, false);
        t.transform.localPosition = pos;
        TextMeshPro tm = t.AddComponent<TextMeshPro>();
        tm.text = text;
        tm.alignment = TextAlignmentOptions.Center;
        tm.fontStyle = FontStyles.Bold;
        tm.color = c;
        tm.fontSize = fontSize;
        tm.textWrappingMode = TextWrappingModes.NoWrap;
        tm.rectTransform.sizeDelta = box;
        return tm;
    }

    void Build(PowerUpType type, float x, float y, float z)
    {
        Color c = ColorOf(type);
        Color white = Color.white;
        Color dark = new Color(0.08f, 0.1f, 0.18f);

        GameObject root = new GameObject("PowerUp_" + NameOf(type));
        root.transform.SetParent(transform);
        root.transform.position = new Vector3(x, y, z);
        root.transform.localScale = Vector3.one * size;

        // Body: glowing orb with an icon on the front
        Transform body = new GameObject("Body").transform;
        body.SetParent(root.transform, false);

        Prim(PrimitiveType.Sphere, body, Vector3.zero, Vector3.one * 1.1f, c, 1.6f);

        Transform icon = new GameObject("Icon").transform;
        icon.SetParent(body, false);
        icon.localPosition = new Vector3(0f, 0f, -0.55f);   // toward the player

        switch (type)
        {
            case PowerUpType.Shield:
                // a shield shape: flat top block with a pointed bottom
                Prim(PrimitiveType.Cube, icon, new Vector3(0f, 0.12f, 0f), new Vector3(0.55f, 0.5f, 0.1f), white, 0.7f);
                GameObject tip = Prim(PrimitiveType.Cube, icon, new Vector3(0f, -0.13f, 0f), new Vector3(0.39f, 0.39f, 0.1f), white, 0.7f);
                tip.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                Prim(PrimitiveType.Cube, icon, new Vector3(0f, 0.05f, -0.06f), new Vector3(0.12f, 0.5f, 0.06f), c, 1.2f);
                break;

            case PowerUpType.Fifty:
                MakeText(icon, "50\n50", new Vector3(0f, 0f, -0.02f), 3.2f, white, new Vector2(1.2f, 1.0f));
                break;

            case PowerUpType.Slow:
                // a clock face with two hands
                GameObject face = Prim(PrimitiveType.Cylinder, icon, Vector3.zero, new Vector3(0.7f, 0.03f, 0.7f), white, 0.7f);
                face.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Prim(PrimitiveType.Cube, icon, new Vector3(0f, 0.11f, -0.04f), new Vector3(0.06f, 0.24f, 0.04f), dark, 0f);
                GameObject hand = Prim(PrimitiveType.Cube, icon, new Vector3(0.08f, -0.02f, -0.04f), new Vector3(0.06f, 0.2f, 0.04f), dark, 0f);
                hand.transform.localRotation = Quaternion.Euler(0f, 0f, 65f);
                break;

            default:
                MakeText(icon, "x2", new Vector3(0f, 0f, -0.02f), 6f, white, new Vector2(1.2f, 1.0f));
                break;
        }

        // Spinning ring around the orb, facing the player
        Transform ring = new GameObject("Ring").transform;
        ring.SetParent(root.transform, false);
        int pieces = 12;
        for (int i = 0; i < pieces; i++)
        {
            float a = i * Mathf.PI * 2f / pieces;
            GameObject p = Prim(PrimitiveType.Cube, ring, new Vector3(Mathf.Cos(a) * 0.95f, Mathf.Sin(a) * 0.95f, 0f), new Vector3(0.22f, 0.1f, 0.1f), c, 2.2f);
            p.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f);
        }

        // Name above, kept close so it stays on screen
        MakeText(root.transform, NameOf(type), new Vector3(0f, 1.1f, 0f), 4.5f, c, new Vector2(3f, 0.8f));

        items.Add(new Item
        {
            go = root, body = body, ring = ring, type = type,
            x = x, y = y, z = z, phase = Random.value * 6.28f
        });
    }

    void Update()
    {
        if (player == null) return;

        Vector3 p = player.transform.position;
        float centerY = 1f + player.JumpOffset;   // roughly the middle of the player's body

        for (int i = items.Count - 1; i >= 0; i--)
        {
            Item it = items[i];

            if (it.go == null) { items.RemoveAt(i); continue; }

            // Spin the ring, bob and pulse the body
            it.ring.Rotate(0f, 0f, -90f * Time.deltaTime, Space.Self);
            float s = Time.time * 3f + it.phase;
            it.body.localPosition = new Vector3(0f, Mathf.Sin(s) * 0.12f, 0f);
            it.body.localScale = Vector3.one * (1f + Mathf.Sin(s * 1.5f) * 0.05f);

            // Passed by
            if (it.z < p.z - 6f)
            {
                Destroy(it.go);
                items.RemoveAt(i);
                continue;
            }

            if (!player.isRunning) continue;

            bool near = Mathf.Abs(it.z - p.z) < pickupRadiusZ
                     && Mathf.Abs(it.x - p.x) < pickupRadiusX
                     && Mathf.Abs(it.y - centerY) < pickupRadiusY;

            if (near)
            {
                if (quiz != null) quiz.ApplyPowerUp(it.type);
                Destroy(it.go);
                items.RemoveAt(i);
            }
        }
    }
}