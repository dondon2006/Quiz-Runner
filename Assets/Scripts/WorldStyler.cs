using UnityEngine;

public class WorldStyler : MonoBehaviour
{
    public PlayerController player;
    public Camera cam;
    public Renderer roadRenderer;   // the Renderer of your Ground object

    public Color skyColor = new Color(0.55f, 0.80f, 0.95f);
    public Color roadColor = new Color(0.25f, 0.27f, 0.32f);
    public Color grassColor = new Color(0.36f, 0.70f, 0.40f);

    public float baseFov = 60f;
    public float maxFov = 78f;
    public float maxSpeed = 20f;    // same as Max Speed on QuizManager

    Transform grass;
    float baseSpeed;

    void Start()
    {
        // Sky and fog
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = skyColor;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = skyColor;
        RenderSettings.fogStartDistance = 45f;
        RenderSettings.fogEndDistance = 150f;

        // Road color
        if (roadRenderer != null) roadRenderer.material.color = roadColor;

        // A big grass plane that follows the player
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Plane);
        g.name = "Grass";
        Destroy(g.GetComponent<Collider>());
        g.transform.localScale = new Vector3(40f, 1f, 40f);
        g.transform.position = new Vector3(0f, -0.02f, 0f);
        g.GetComponent<Renderer>().material.color = grassColor;
        grass = g.transform;

        baseSpeed = player.forwardSpeed;
        cam.fieldOfView = baseFov;
    }

    void LateUpdate()
    {
        grass.position = new Vector3(0f, -0.02f, player.transform.position.z);

        // The faster you run, the wider the view (feels faster)
        float t = Mathf.InverseLerp(baseSpeed, maxSpeed, player.forwardSpeed);
        float targetFov = Mathf.Lerp(baseFov, maxFov, t);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, Time.deltaTime * 2f);
    }
}