using UnityEngine;
using UnityEngine.Events;

public class GateController : MonoBehaviour
{
    [SerializeField] private BoxCollider2D bounds;
    [SerializeField] private float health = 500f;
    [SerializeField] private UnityEvent onDestroyed = new UnityEvent();
    [SerializeField] private RectTransform healthBackground;
    [SerializeField] private RectTransform healthForeground;

    private float maxHealth;
    private CameraController cameraController;
    public Bounds Area => bounds.bounds;
    public float Health => health;
    public bool IsDestroyed => health <= 0f;

    private void Awake()
    {
        maxHealth = health;
        Camera camera = Camera.main;
        if (camera != null) cameraController = camera.GetComponent<CameraController>();
    }

    public void TakeDamage(float damage)
    {
        if (IsDestroyed || damage <= 0f) return;

        float damageTaken = Mathf.Min(health, damage);
        health -= damageTaken;
        if (cameraController != null) cameraController.Shake();
        FloatingTextController.Instance?.ShowGateDamage(Area.center, damageTaken);

        if (IsDestroyed)
            onDestroyed.Invoke();
    }

    private void LateUpdate()
    {
        if (healthBackground == null || healthForeground == null || maxHealth <= 0f)
            return;

        float width = healthBackground.rect.width * (health / maxHealth);
        healthForeground.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
    }
}

