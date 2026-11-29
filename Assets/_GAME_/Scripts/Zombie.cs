using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Zombie : MonoBehaviour
{
    [SerializeField] public PathController path;
    [SerializeField] public float speed = 2f;
    [SerializeField] public bool canMove = true;
    [SerializeField] private float health = 50f;
    [SerializeField] private float radius = 0.35f;

    [SerializeField, Min(0f)] private float attackDamage = 10f;
    [SerializeField, Min(0.01f)] private float attackInterval = 1f;
    [SerializeField, Min(0f)] private float attackReach = 0.25f;

    [SerializeField] private GameObject zombieDeathEffectPrefab;
    [SerializeField] private ParticleSystem zombieFragmentsPrefab;
    [SerializeField] private ParticleSystem daylightSteamPrefab;
    [SerializeField] private SpriteRenderer[] zombieSpriteRenderers;
    [SerializeField] private Color bottomLeftColor = Color.green;
    [SerializeField] private Color bottomRightColor = Color.green;
    [SerializeField] private Color topLeftColor = Color.green;
    [SerializeField] private Color topRightColor = Color.green;
    [SerializeField] private Color daylightTint = new Color(0f, 0f, 0f, 0.7f);

    [SerializeField, Min(0f)] private float hitDuration = 0.12f;
    [SerializeField] private Color hitFlashColor = Color.red;
    [SerializeField, Range(0f, 1f)] private float hitFlashStrength = 0.35f;
    [SerializeField, Min(0f)] private float hitShakeDistance = 0.2f;
    [SerializeField, Min(0f)] private float hitShakeSpeed = 110f;

    [SerializeField, Min(0f)] private float deathEffectLifetime = 1f;
    [SerializeField] private Color fragmentTint = new Color(0.5f, 0.28f, 0.14f);
    [SerializeField, Range(0f, 1f)] private float fragmentTintStrength = 0.7f;
    [SerializeField] private Vector2 fragmentDarkness = new Vector2(0.15f, 0.35f);

    private SpriteRenderer zombieSpriteRenderer;
    private Vector3 spritePosition;
    private float hitUntil;
    private ParticleSystem daylightSteam;
    private Rigidbody2D rb;
    private ZombieController controller;
    private int waypointIndex;
    private float offset;
    private bool initialized;
    private Vector2 nextPosition;
    private float nextAttack;
    private Color randomColor;
    private Color currentColor;
    private bool nightAppearance = true;
    private bool fading;
    private float scrapReward;
    private float scrapMultiplier = 1f;
    private bool moving;
    private float distanceTraveled;
    private Vector2 lastPosition;
    private Zombie blockedBy;

    public float Radius => radius;
    public Vector2 NextPosition => nextPosition;
    public bool IsAlive => initialized && health > 0f;
    internal Zombie BlockedBy => blockedBy;
    internal int MovementOrder { get; set; }

    private void UpdateDistanceTraveled()
    {
        if (!initialized) return;

        distanceTraveled += Vector2.Distance(lastPosition, rb.position);
        lastPosition = rb.position;
    }

    internal bool HasTravelPriorityOver(Zombie zombie)
    {
        UpdateDistanceTraveled();
        zombie.UpdateDistanceTraveled();

        if (distanceTraveled != zombie.distanceTraveled) return distanceTraveled > zombie.distanceTraveled;

        return MovementOrder < zombie.MovementOrder;
    }

    public Vector2 GetPredictedPosition(float seconds)
    {
        Vector2 position = rb.position;
        if (!initialized || !moving || !canMove || health <= 0f || speed <= 0f) return position;

        float distance = speed * Mathf.Max(0f, seconds);

        for (int i = waypointIndex; i < path.waypoints.Length; i++)
        {
            Vector2 waypoint = path.GetOffsetPoint(i, offset);
            float segmentLength = Vector2.Distance(position, waypoint);

            if (distance <= segmentLength) return Vector2.MoveTowards(position, waypoint, distance);

            position = waypoint;
            distance -= segmentLength;
        }

        return position;
    }

    public void ApplySpawnScaling(float healthMultiplier, float speedMultiplier, float sizeMultiplier = 1f, float damageMultiplier = 1f,
        float rewardMultiplier = 1f)
    {
        if (initialized) return;

        health *= Mathf.Max(0.01f, healthMultiplier);
        speed *= Mathf.Max(0.01f, speedMultiplier);
        attackDamage *= Mathf.Max(0f, damageMultiplier);
        scrapMultiplier = Mathf.Max(0f, rewardMultiplier);
        zombieSpriteRenderer.transform.localScale *= Mathf.Max(0.01f, sizeMultiplier);
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.linearVelocity = Vector2.zero;

        var r = Random.Range(0, zombieSpriteRenderers.Length);
        zombieSpriteRenderer = zombieSpriteRenderers[r];
        spritePosition = zombieSpriteRenderer.transform.localPosition;
        zombieSpriteRenderers[r].gameObject.SetActive(true);
    }

    public void UpdateAppearance(bool isNight, float blend)
    {
        canMove = isNight;

        if (nightAppearance != isNight)
        {
            nightAppearance = isNight;
            fading = true;

            if (!isNight)
            {
                TakeDamage(health * (controller.daylightDamagePercent / 100f));
                if (!IsAlive) return;

                if (daylightSteam == null)
                    daylightSteam = Instantiate(daylightSteamPrefab, transform, false);

                Bounds spriteBounds = zombieSpriteRenderer.bounds;
                daylightSteam.transform.position = new Vector3(spriteBounds.center.x, spriteBounds.min.y, spriteBounds.center.z);
                daylightSteam.Play();
            }
            else if (daylightSteam != null)
            {
                daylightSteam.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        if (!fading && hitUntil <= 0f) return;

        if (fading)
        {
            Color target = isNight ? randomColor : daylightTint;
            currentColor = Color.Lerp(currentColor, target, blend);

            if (((Vector4)(currentColor - target)).sqrMagnitude < 0.0001f)
            {
                currentColor = target;
                fading = false;
            }
        }

        Color color = currentColor;
        if (hitUntil > 0f)
        {
            float strength = hitDuration > 0f ? Mathf.Clamp01((hitUntil - Time.time) / hitDuration) : 0f;
            float shake = Mathf.Sin(Time.time * hitShakeSpeed) * strength * hitShakeDistance;
            zombieSpriteRenderer.transform.localPosition = spritePosition + Vector3.right * shake;
            color = Color.Lerp(currentColor, hitFlashColor, strength * hitFlashStrength);
            color.a = currentColor.a;
            if (strength <= 0f) hitUntil = 0f;
        }

        zombieSpriteRenderer.color = color;
    }

    public void Initialize(PathController newPath, ZombieController newController)
    {
        if (initialized) return;

        if (!newController.TryGetSpawnPoint(this, newPath, out Vector3 position, out float laneOffset))
        {
            Destroy(gameObject);
            return;
        }

        Initialize(newPath, newController, position, laneOffset);
    }

    public void Initialize(PathController newPath, ZombieController newController, Vector3 position, float laneOffset)
    {
        if (initialized) return;

        path = newPath;
        controller = newController;
        offset = laneOffset;
        scrapReward = health * newController.scrapPerHealth * scrapMultiplier;
        waypointIndex = 1;
        transform.position = position;
        rb.position = position;
        nextPosition = position;
        lastPosition = position;
        distanceTraveled = 0f;
        blockedBy = null;

        randomColor = RandomColor(bottomLeftColor, bottomRightColor, topLeftColor, topRightColor);
        currentColor = randomColor;
        zombieSpriteRenderer.color = randomColor;

        initialized = true;
        enabled = true;
        controller.Register(this);
    }

    public bool CanAttackGate(Bounds area)
    {
        if (!initialized || !canMove || health <= 0f || waypointIndex < path.waypoints.Length - 1) return false;

        Vector2 position = rb.position;
        Vector2 closest = new Vector2(Mathf.Clamp(position.x, area.min.x, area.max.x), Mathf.Clamp(position.y, area.min.y, area.max.y));
        float reach = radius + attackReach;

        return (closest - position).sqrMagnitude <= reach * reach;
    }

    public void AttackGate(GateController gate)
    {
        StopMoving();

        if (!canMove || health <= 0f || gate.IsDestroyed || Time.time < nextAttack) return;

        nextAttack = Time.time + attackInterval;
        gate.TakeDamage(attackDamage);
    }

    public void StopMoving()
    {
        UpdateDistanceTraveled();
        blockedBy = null;
        moving = false;
        rb.linearVelocity = Vector2.zero;

        if (initialized)
            controller.UpdatePosition(this, rb.position);

        nextPosition = rb.position;
    }

    public void Move()
    {
        UpdateDistanceTraveled();

        if (!initialized || !canMove || health <= 0f || waypointIndex >= path.waypoints.Length)
        {
            StopMoving();
            return;
        }

        Vector2 target = path.GetOffsetPoint(waypointIndex, offset);

        if ((target - rb.position).sqrMagnitude < 0.0025f)
        {
            waypointIndex++;
            StopMoving();
            return;
        }

        Vector2 next = Vector2.MoveTowards(rb.position, target, speed * Time.fixedDeltaTime);

        if (controller.TryGetBlocker(this, next, out Zombie blocker, resolveDeadlocks: true))
        {
            StopMoving();
            blockedBy = blocker;
            return;
        }

        blockedBy = null;
        controller.UpdatePosition(this, next);
        moving = true;
        nextPosition = next;
        rb.MovePosition(next);
    }

    public void TakeDamage(float damage)
    {
        if (health <= 0f || damage <= 0f) return;

        float damageTaken = Mathf.Min(health, damage);
        Vector3 position = transform.position;
        health -= damage;
        FloatingTextController floatingText = FloatingTextController.Instance;

        if (health <= 0f)
        {
            StopMoving();
            GameManager.Instance.ZombiesKilled++;
            ResourceController.Instance.AddScrap(scrapReward);

            var deathEffect = Instantiate(zombieDeathEffectPrefab, position, Quaternion.identity);
            Destroy(deathEffect, deathEffectLifetime);

            var fragments = Instantiate(zombieFragmentsPrefab, position, Quaternion.identity);
            Color tint = Color.Lerp(currentColor, fragmentTint, fragmentTintStrength);
            var particles = fragments.main;
            particles.startColor = new ParticleSystem.MinMaxGradient(
                Color.Lerp(tint, Color.black, fragmentDarkness.y),
                Color.Lerp(tint, Color.black, fragmentDarkness.x));
            fragments.Play();

            Destroy(gameObject);

            floatingText?.ShowDeathDamage(this, position, damageTaken);
            floatingText?.ShowScrap(position, scrapReward);
            return;
        }

        hitUntil = Time.time + hitDuration;
        floatingText?.AddDamage(this, damageTaken);
    }

    public static Color RandomColor(Color bottomLeft, Color bottomRight, Color topLeft, Color topRight)
    {
        float x = Random.value;
        float y = Random.value;

        Color bottom = Color.Lerp(bottomLeft, bottomRight, x);
        Color top = Color.Lerp(topLeft, topRight, x);

        return Color.Lerp(bottom, top, y);
    }

    private void OnDestroy()
    {
        if (initialized && controller != null)
            controller.Unregister(this);
    }
}
