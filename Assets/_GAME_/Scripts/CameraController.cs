using UnityEngine.InputSystem;
using UnityEngine;

public class CameraController : MonoBehaviour
{
    [SerializeField] private float DragSpeed = 0.01f;
    [SerializeField] private float zoomMultiplier = 0.002f, minZoom = 1f, maxZoom = 10f, smoothTime = .1f;
    [SerializeField] private float gateShakeStrength = 0.006f;
    [SerializeField] private float gateShakeDuration = 0.18f;

    [SerializeField] private BoxCollider2D boundsCollider;
    
    private float zoomDistance;
    private float velocity;
    private float shakeTime;
    private Vector3 shakeOffset;

    void Awake()
    {
        zoomDistance = Camera.main.orthographicSize;
    }

    internal void Shake()
    {
        shakeTime = gateShakeDuration;
    }

    private void LateUpdate()
    {
        Camera camera = Camera.main;
        Bounds bounds = boundsCollider.bounds;
        float maximum = Mathf.Min(maxZoom, Mathf.Min(bounds.extents.y, bounds.extents.x / camera.aspect));
        if (maximum <= 0f) return;


        var minimum = Mathf.Min(Mathf.Max(0.001f, minZoom), maximum);
        var position = transform.position - shakeOffset;

        zoomDistance -= Mouse.current.scroll.y.ReadValue() * zoomMultiplier;

        if (Mouse.current.rightButton.isPressed)
        {
            var movement = Mouse.current.delta.ReadValue();
            position.x -= movement.x * DragSpeed * zoomDistance;
            position.y -= movement.y * DragSpeed * zoomDistance;
        }

        if (Keyboard.current.wKey.isPressed) position.y += DragSpeed * zoomDistance * zoomMultiplier;
        if (Keyboard.current.sKey.isPressed) position.y -= DragSpeed * zoomDistance * zoomMultiplier;
        if (Keyboard.current.aKey.isPressed) position.x -= DragSpeed * zoomDistance * zoomMultiplier;
        if (Keyboard.current.dKey.isPressed) position.x += DragSpeed * zoomDistance * zoomMultiplier;


        zoomDistance = Mathf.Clamp(zoomDistance, minimum, maximum);

        var size = Mathf.SmoothDamp(camera.orthographicSize, zoomDistance, ref velocity, smoothTime);
        camera.orthographicSize = Mathf.Clamp(size, minimum, maximum);

        var halfHeight = camera.orthographicSize;
        var halfWidth = halfHeight * camera.aspect;
        float left = bounds.min.x + halfWidth;
        float right = bounds.max.x - halfWidth;
        float bottom = bounds.min.y + halfHeight;
        float top = bounds.max.y - halfHeight;

        position.x = Mathf.Clamp(position.x, left, right);
        position.y = Mathf.Clamp(position.y, bottom, top);

        Vector3 shakenPosition = position + GetShakeOffset(halfHeight);
        shakenPosition.x = Mathf.Clamp(shakenPosition.x, left, right);
        shakenPosition.y = Mathf.Clamp(shakenPosition.y, bottom, top);
        shakeOffset = shakenPosition - position;
        transform.position = shakenPosition;
    }

    private Vector3 GetShakeOffset(float halfHeight)
    {
        if (shakeTime <= 0f || gateShakeDuration <= 0f) return Vector3.zero;

        float strength = gateShakeStrength * halfHeight * Mathf.Clamp01(shakeTime / gateShakeDuration);
        float phase = Time.unscaledTime * 75f;
        shakeTime -= Time.unscaledDeltaTime;
        return new Vector3(Mathf.Sin(phase), Mathf.Sin(phase * 1.27f) * 0.5f, 0f) * strength;
    }

}
