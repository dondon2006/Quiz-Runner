using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Put on the full-screen Raw Image called "Background".
// Draws a sunset sky, twinkling stars, a glow behind the character,
// floating quiz symbols, soft bubbles and two layers of a scrolling city skyline.
[RequireComponent(typeof(RawImage))]
public class MenuBackground : MonoBehaviour
{
    [Header("Sky (top to bottom)")]
    public Color topColor = new Color(0.04f, 0.05f, 0.16f);
    public Color upperColor = new Color(0.16f, 0.13f, 0.45f);
    public Color lowerColor = new Color(0.55f, 0.22f, 0.55f);
    public Color horizonColor = new Color(0.98f, 0.52f, 0.38f);

    [Header("Details")]
    public int starCount = 50;
    public int symbolCount = 14;
    public int bubbleCount = 18;
    public Color glowColor = new Color(1f, 0.72f, 0.4f);
    [Range(0f, 1f)] public float glowStrength = 0.30f;
    public float skylineSpeed = 0.012f;

    class Floater
    {
        public RectTransform rt;
        public float speed, sway, phase, baseX, size, spin;
    }

    class Star
    {
        public Image img;
        public float baseAlpha, speed, phase;
    }

    readonly List<Floater> floaters = new List<Floater>();
    readonly List<Star> stars = new List<Star>();
    RectTransform area;
    Sprite softCircle, glowCircle;
    RectTransform glow;
    RawImage backCity, frontCity;

    static readonly string[] symbols = { "+", "×", "÷", "=", "?", "</>", "{ }", "%", "1", "0", "?" };

    void Start()
    {
        area = (RectTransform)transform;

        RawImage sky = GetComponent<RawImage>();
        sky.raycastTarget = false;
        sky.texture = MakeSky();

        softCircle = MakeCircle(false);
        glowCircle = MakeCircle(true);
        Canvas.ForceUpdateCanvases();

        BuildGlow();
        for (int i = 0; i < starCount; i++) stars.Add(MakeStar());
        for (int i = 0; i < symbolCount; i++) floaters.Add(MakeSymbol());
        for (int i = 0; i < bubbleCount; i++) floaters.Add(MakeBubble());

        backCity = MakeCity("CityBack", 300f, new Color(0.22f, 0.13f, 0.40f), false, 11);
        frontCity = MakeCity("CityFront", 200f, new Color(0.05f, 0.04f, 0.12f), true, 23);
    }

    // ---------- Building the pieces ----------

    Texture2D MakeSky()
    {
        Texture2D tex = new Texture2D(1, 128, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < 128; y++)
        {
            float t = y / 127f;   // 0 = bottom, 1 = top
            Color c;
            if (t < 0.30f) c = Color.Lerp(horizonColor, lowerColor, t / 0.30f);
            else if (t < 0.65f) c = Color.Lerp(lowerColor, upperColor, (t - 0.30f) / 0.35f);
            else c = Color.Lerp(upperColor, topColor, (t - 0.65f) / 0.35f);
            tex.SetPixel(0, y, c);
        }
        tex.Apply();
        return tex;
    }

    Sprite MakeCircle(bool glowStyle)
    {
        int s = 128;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        float r = s / 2f;

        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                float a = glowStyle ? Mathf.Pow(Mathf.Clamp01(1f - d), 2f)
                                    : Mathf.Clamp01((1f - d) * 3f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
    }

    void BuildGlow()
    {
        GameObject g = new GameObject("Glow", typeof(RectTransform), typeof(Image));
        g.transform.SetParent(transform, false);
        Image img = g.GetComponent<Image>();
        img.sprite = glowCircle;
        img.raycastTarget = false;
        Color c = glowColor;
        c.a = glowStrength;
        img.color = c;

        glow = g.GetComponent<RectTransform>();
        glow.anchorMin = glow.anchorMax = new Vector2(0.5f, 0.5f);
        glow.sizeDelta = new Vector2(1000f, 1000f);
        glow.anchoredPosition = new Vector2(0f, 20f);
    }

    Star MakeStar()
    {
        GameObject g = new GameObject("Star", typeof(RectTransform), typeof(Image));
        g.transform.SetParent(transform, false);

        Image img = g.GetComponent<Image>();
        img.sprite = softCircle;
        img.raycastTarget = false;

        RectTransform rt = g.GetComponent<RectTransform>();
        float size = Random.Range(4f, 10f);
        rt.sizeDelta = Vector2.one * size;
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);

        float w = Mathf.Max(area.rect.width, 100f);
        float h = Mathf.Max(area.rect.height, 100f);
        rt.anchoredPosition = new Vector2(Random.Range(0f, w), Random.Range(h * 0.40f, h));

        Star s = new Star();
        s.img = img;
        s.baseAlpha = Random.Range(0.4f, 1f);
        s.speed = Random.Range(0.8f, 2.5f);
        s.phase = Random.value * 6.28f;
        return s;
    }

    Floater MakeSymbol()
    {
        GameObject g = new GameObject("Symbol", typeof(RectTransform), typeof(TextMeshProUGUI));
        g.transform.SetParent(transform, false);

        TextMeshProUGUI tmp = g.GetComponent<TextMeshProUGUI>();
        tmp.text = symbols[Random.Range(0, symbols.Length)];
        tmp.fontSize = Random.Range(70f, 140f);
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        Color c = Color.white;
        c.a = Random.Range(0.07f, 0.16f);
        tmp.color = c;

        Floater f = new Floater();
        f.rt = g.GetComponent<RectTransform>();
        f.size = 200f;
        f.speed = Random.Range(12f, 38f);
        f.sway = Random.Range(15f, 60f);
        f.phase = Random.value * 6.28f;
        f.spin = Random.Range(-12f, 12f);
        PlaceFloater(f, true);
        f.rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f));
        return f;
    }

    Floater MakeBubble()
    {
        GameObject g = new GameObject("Bubble", typeof(RectTransform), typeof(Image));
        g.transform.SetParent(transform, false);

        Image img = g.GetComponent<Image>();
        img.sprite = softCircle;
        img.raycastTarget = false;
        Color c = Random.value < 0.5f ? new Color(0.5f, 0.8f, 1f) : new Color(1f, 0.85f, 0.4f);
        c.a = Random.Range(0.05f, 0.16f);
        img.color = c;

        Floater f = new Floater();
        f.rt = g.GetComponent<RectTransform>();
        f.size = Random.Range(30f, 130f);
        f.speed = Random.Range(20f, 60f);
        f.sway = Random.Range(10f, 45f);
        f.phase = Random.value * 6.28f;
        f.spin = 0f;
        PlaceFloater(f, true);
        return f;
    }

    void PlaceFloater(Floater f, bool anywhere)
    {
        float w = Mathf.Max(area.rect.width, 100f);
        float h = Mathf.Max(area.rect.height, 100f);

        f.rt.anchorMin = f.rt.anchorMax = Vector2.zero;
        f.rt.pivot = new Vector2(0.5f, 0.5f);
        f.rt.sizeDelta = Vector2.one * f.size;
        f.baseX = Random.Range(0f, w);
        f.rt.anchoredPosition = new Vector2(f.baseX, anywhere ? Random.Range(0f, h) : -f.size);
    }

    // A skyline made from one repeating texture
    RawImage MakeCity(string name, float height, Color color, bool windows, int seed)
    {
        int tw = 512, th = 160;
        Texture2D tex = new Texture2D(tw, th, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Point;

        Color[] pixels = new Color[tw * th];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(0, 0, 0, 0);

        System.Random rnd = new System.Random(seed);
        Color windowOn = new Color(1f, 0.85f, 0.45f);
        Color windowOff = new Color(color.r + 0.07f, color.g + 0.07f, color.b + 0.12f);

        int x = 0;
        while (x < tw)
        {
            int bw = rnd.Next(26, 62);
            int bh = windows ? rnd.Next(40, 130) : rnd.Next(55, 150);
            if (x + bw > tw) bw = tw - x;

            for (int px = x; px < x + bw; px++)
                for (int py = 0; py < bh; py++)
                    pixels[py * tw + px] = color;

            if (windows)
            {
                for (int wx = x + 4; wx < x + bw - 5; wx += 8)
                    for (int wy = 8; wy < bh - 6; wy += 10)
                    {
                        Color wc = rnd.NextDouble() < 0.35 ? windowOn : windowOff;
                        for (int dx = 0; dx < 4; dx++)
                            for (int dy = 0; dy < 5; dy++)
                                pixels[(wy + dy) * tw + (wx + dx)] = wc;
                    }
            }
            x += bw;
        }
        tex.SetPixels(pixels);
        tex.Apply();

        GameObject g = new GameObject(name, typeof(RectTransform), typeof(RawImage));
        g.transform.SetParent(transform, false);
        RawImage raw = g.GetComponent<RawImage>();
        raw.texture = tex;
        raw.raycastTarget = false;
        raw.uvRect = new Rect(0f, 0f, 2f, 1f);

        RectTransform rt = g.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(0f, height);
        return raw;
    }

    // ---------- Animation ----------

    void Update()
    {
        float w = Mathf.Max(area.rect.width, 100f);
        float h = Mathf.Max(area.rect.height, 100f);
        float dt = Time.unscaledDeltaTime;

        foreach (Floater f in floaters)
        {
            Vector2 p = f.rt.anchoredPosition;
            p.y += f.speed * dt;
            p.x = f.baseX + Mathf.Sin(Time.time * 0.5f + f.phase) * f.sway;

            if (f.spin != 0f) f.rt.Rotate(0f, 0f, f.spin * dt);

            if (p.y > h + f.size)
            {
                p.y = -f.size;
                f.baseX = Random.Range(0f, w);
            }
            f.rt.anchoredPosition = p;
        }

        foreach (Star s in stars)
        {
            Color c = s.img.color;
            c.a = s.baseAlpha * (0.45f + 0.55f * Mathf.Sin(Time.time * s.speed + s.phase));
            s.img.color = c;
        }

        if (glow != null)
            glow.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 1.2f) * 0.05f);

        // The two skyline layers drift at different speeds
        if (backCity != null) backCity.uvRect = new Rect((Time.time * skylineSpeed * 0.5f) % 1f, 0f, 2f, 1f);
        if (frontCity != null) frontCity.uvRect = new Rect((Time.time * skylineSpeed) % 1f, 0f, 2f, 1f);
    }
}