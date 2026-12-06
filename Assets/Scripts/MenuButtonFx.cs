using UnityEngine;
using UnityEngine.EventSystems;

// Add to any menu button: it grows when the mouse is over it and shrinks when pressed.
public class MenuButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public float hoverScale = 1.08f;
    public float pressScale = 0.95f;

    Vector3 baseScale;
    float target = 1f;
    float current = 1f;
    bool hover, pressed;

    void Awake() { baseScale = transform.localScale; }

    void OnEnable()
    {
        hover = pressed = false;
        target = current = 1f;
        transform.localScale = baseScale;
    }

    void Update()
    {
        target = pressed ? pressScale : (hover ? hoverScale : 1f);
        current = Mathf.Lerp(current, target, Time.unscaledDeltaTime * 14f);
        transform.localScale = baseScale * current;
    }

    public void OnPointerEnter(PointerEventData e) { hover = true; }
    public void OnPointerExit(PointerEventData e) { hover = false; pressed = false; }
    public void OnPointerDown(PointerEventData e) { pressed = true; }
    public void OnPointerUp(PointerEventData e) { pressed = false; }
}