using System.Collections.Generic;
using UnityEngine;

public class ZombieController : MonoBehaviour
{
    ZombieLevel level;
    PlayerController player;
    Rigidbody2D body;
    float health;
    float maxHealth;
    TextMesh healthLabel;
    SpriteRenderer personRenderer;
    float speed;
    float facingAngle = 180f;
    float detectionRange;
    float attackDamage;
    float nextAttackTime;
    float alertUntil;
    Vector2 lastKnownPosition;
    bool hasSeenPlayer;
    bool summonedByBoss;
    bool hasSummoned;
    bool hasCalledPack;
    float noticeAt = -1f;
    float chaseStarted = -1f;
    float forgetUntil;
    float dodgeUntil;
    float nextDodgeTime;
    Vector2 dodgeDirection;
    readonly List<Vector2> path = new List<Vector2>();
    int pathIndex;
    float nextPathTime;

    public void Initialize(ZombieLevel zombieLevel, PlayerController target)
    {
        level = zombieLevel;
        player = target;
        body = GetComponent<Rigidbody2D>();

        switch (level)
        {
            case ZombieLevel.Weak: health = 30f; speed = 2.7f; detectionRange = 3.5f; attackDamage = 7f; break;
            case ZombieLevel.Normal: health = 45f; speed = 3.9f; detectionRange = 4.5f; attackDamage = 9f; break;
            case ZombieLevel.Experienced: health = 65f; speed = 4.1f; detectionRange = 5.5f; attackDamage = 10f; break;
            case ZombieLevel.Elite: health = 95f; speed = 4.3f; detectionRange = 6.5f; attackDamage = 12f; break;
            default: health = 250f; speed = 4.1f; detectionRange = 8f; attackDamage = 8f; break;
        }
        maxHealth = health;
        personRenderer = DeadSeasonArt.CreatePerson(transform);
        DeadSeasonArt.DrawPerson(personRenderer, 180f, false, level);
        var labelObject = new GameObject("Zombie name and health");
        labelObject.transform.SetParent(transform);
        healthLabel = labelObject.AddComponent<TextMesh>();
        healthLabel.anchor = TextAnchor.MiddleCenter;
        healthLabel.alignment = TextAlignment.Center;
        healthLabel.fontSize = 32;
        healthLabel.characterSize = .055f;
        healthLabel.color = new Color(.95f,.85f,.73f);
        labelObject.GetComponent<MeshRenderer>().sortingOrder = DeadSeasonArt.OverlayOrder;
        UpdateHealthLabel();
    }

    void UpdateHealthLabel()
    {
        healthLabel.text = ZombieName() + "\nЗДОРОВЬЕ " + Mathf.CeilToInt(Mathf.Max(0, health)) + " / " + Mathf.CeilToInt(maxHealth);
    }
    string ZombieName()
    {
        switch (level)
        {
            case ZombieLevel.Weak: return "СЛАБЫЙ";
            case ZombieLevel.Normal: return "ЗАРАЖЁННЫЙ";
            case ZombieLevel.Experienced: return "АГРЕССИВНЫЙ";
            case ZombieLevel.Elite: return "МУТИРОВАВШИЙ";
            default: return "ОСОБЫЙ ЗАРАЖЁННЫЙ";
        }
    }
    void LateUpdate()
    {
        if (personRenderer != null)
            DeadSeasonArt.DrawPerson(personRenderer, facingAngle, body.linearVelocity.sqrMagnitude > .01f, level);
        if (healthLabel != null)
        {
            healthLabel.transform.position = transform.position + Vector3.up * (level == ZombieLevel.Boss ? 1.93f : 1.5f);
            healthLabel.transform.rotation = Quaternion.identity;
        }
    }

    void Update()
    {
        if (player == null || player.IsDead || GameManager.Instance.IsGameEnded)
        {
            if (body != null) body.linearVelocity = Vector2.zero;
            return;
        }

        if (Time.time < forgetUntil)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }
        if (!summonedByBoss && hasSeenPlayer && chaseStarted >= 0f && Time.time - chaseStarted > 28f &&
            (Vector2.Distance(transform.position, player.Position) > detectionRange || !HasLineOfSight(player.Position)))
        {
            hasSeenPlayer = false;
            chaseStarted = -1f;
            noticeAt = -1f;
            forgetUntil = Time.time + 5f;
            body.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 playerPosition = player.Position;
        float distance = Vector2.Distance(transform.position, playerPosition);
        bool seesPlayer = distance <= detectionRange && HasLineOfSight(playerPosition);
        if (level == ZombieLevel.Weak)
        {
            if (seesPlayer && noticeAt < 0f)
                noticeAt = Time.time + 0.8f;
            if (!seesPlayer)
                noticeAt = -1f;
            seesPlayer &= noticeAt >= 0f && Time.time >= noticeAt;
        }

        if (seesPlayer)
        {
            if (!hasSeenPlayer)
            {
                chaseStarted = Time.time;
                GameManager.Instance.Sound.Play(SoundCue.Zombie, Mathf.Lerp(.85f, .19f, distance / detectionRange));
            }
            hasSeenPlayer = true;
            lastKnownPosition = playerPosition;
            alertUntil = Time.time + (level >= ZombieLevel.Experienced ? 4f : 1.5f);
            if (level == ZombieLevel.Elite && !hasCalledPack)
            {
                hasCalledPack = true;
                GameManager.Instance.AlertAllZombies(playerPosition, 8f);
            }
        }

        if (!summonedByBoss && (!hasSeenPlayer || Time.time >= alertUntil))
        {
            hasSeenPlayer = false;
            chaseStarted = -1f;
            body.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 target = (seesPlayer || summonedByBoss) ? playerPosition : lastKnownPosition;
        Vector2 direction = DirectionTo(target);
        float actualSpeed = speed;
        if (level == ZombieLevel.Elite && distance > 4f && Mathf.Repeat(Time.time, 4f) < .8f) actualSpeed *= 1.18f;
        if (level == ZombieLevel.Boss && distance > 4f && Mathf.Repeat(Time.time, 3f) < .8f) actualSpeed *= 1.22f;
        body.linearVelocity = Time.time < dodgeUntil ? dodgeDirection * (speed * 1.8f) :
            seesPlayer && InAttackRange() ? Vector2.zero : direction * actualSpeed;
        if (direction.sqrMagnitude > 0.01f)
        {
            facingAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, facingAngle);
        }

        if (seesPlayer && InAttackRange() && Time.time >= nextAttackTime)
        {
            int attacks = level == ZombieLevel.Experienced ? 2 : level >= ZombieLevel.Elite ? 3 : 1;
            // The boss has a longer wind-up and recovery to give melee players an opening.
            float windUp = level == ZombieLevel.Boss ? .8f : .45f;
            float interval = level == ZombieLevel.Boss ? 1f : .6f;
            float recovery = level == ZombieLevel.Boss ? 2.6f : 1.4f;
            nextAttackTime = Time.time + windUp + (attacks - 1) * interval + recovery;
            StartCoroutine(AttackSequence(attacks, windUp, interval));
        }

        if (level == ZombieLevel.Boss && !hasSummoned && health < maxHealth * .5f)
        {
            hasSummoned = true;
            SummonWeakZombie(transform.position + new Vector3(-1f, 0f));
            SummonWeakZombie(transform.position + new Vector3(1f, 0f));
            GameManager.Instance.ShowMessage("Особый заражённый призвал зомби!");
        }
    }

    // Find a route through building doors when a wall blocks the direct path.
    Vector2 DirectionTo(Vector2 target)
    {
        Vector2 position = body.position;
        Vector2 delta = target - position;
        if (delta.sqrMagnitude < .04f) return Vector2.zero;
        if (!WallBetween(position, target))
        {
            path.Clear();
            return delta.normalized;
        }
        if (Time.time >= nextPathTime)
        {
            nextPathTime = Time.time + 1.5f;
            BuildPath(position, target);
        }
        while (pathIndex < path.Count && (path[pathIndex] - position).sqrMagnitude < .2f)
            pathIndex++;
        return pathIndex < path.Count ? (path[pathIndex] - position).normalized : Vector2.zero;
    }

    bool WallBetween(Vector2 from, Vector2 to)
    {
        Vector2 delta = to - from;
        foreach (RaycastHit2D hit in Physics2D.CircleCastAll(from, .3f, delta.normalized, delta.magnitude))
            if (hit.collider != null && !hit.collider.isTrigger && hit.collider.attachedRigidbody == null)
                return true;
        return false;
    }

    void BuildPath(Vector2 start, Vector2 target)
    {
        const int width = 90, height = 70, count = width * height;
        path.Clear();
        pathIndex = 0;
        int sx = Mathf.Clamp(Mathf.FloorToInt(start.x + 45f), 0, width - 1);
        int sy = Mathf.Clamp(Mathf.FloorToInt(start.y + 35f), 0, height - 1);
        int tx = Mathf.Clamp(Mathf.FloorToInt(target.x + 45f), 0, width - 1);
        int ty = Mathf.Clamp(Mathf.FloorToInt(target.y + 35f), 0, height - 1);
        int first = sy * width + sx, goal = ty * width + tx;
        var cost = new int[count];
        var parent = new int[count];
        var state = new byte[count]; // 0 unknown, 1 passable, 2 wall
        var closed = new bool[count];
        for (int i = 0; i < count; i++) { cost[i] = int.MaxValue; parent[i] = -1; }
        var open = new SortedSet<(int score, int serial, int cell)>();
        int serial = 0;
        cost[first] = 0;
        open.Add((Mathf.Abs(sx - tx) + Mathf.Abs(sy - ty), serial++, first));
        int visited = 0;
        int[] dx = { 1, -1, 0, 0 };
        int[] dy = { 0, 0, 1, -1 };
        while (open.Count > 0 && visited++ < 3500)
        {
            var entry = open.Min;
            open.Remove(entry);
            int current = entry.cell;
            if (closed[current]) continue;
            if (current == goal) break;
            closed[current] = true;
            int x = current % width, y = current / width;
            for (int i = 0; i < 4; i++)
            {
                int nx = x + dx[i], ny = y + dy[i];
                if (nx < 0 || nx >= width || ny < 0 || ny >= height) continue;
                int next = ny * width + nx;
                if (closed[next]) continue;
                Vector2 point = new Vector2(nx - 44.5f, ny - 34.5f);
                if (state[next] == 0)
                {
                    state[next] = 1;
                    foreach (Collider2D collider in Physics2D.OverlapCircleAll(point, .3f))
                        if (!collider.isTrigger && collider.attachedRigidbody == null) { state[next] = 2; break; }
                }
                if (state[next] == 2 || cost[current] + 1 >= cost[next]) continue;
                // Do not cut through a thin wall between adjacent grid points.
                Vector2 currentPoint = current == first ? start : new Vector2(x - 44.5f, y - 34.5f);
                if (WallBetween(currentPoint, point)) continue;
                cost[next] = cost[current] + 1;
                parent[next] = current;
                open.Add((cost[next] + Mathf.Abs(nx - tx) + Mathf.Abs(ny - ty), serial++, next));
            }
        }
        if (goal != first && parent[goal] < 0) return;
        for (int cell = goal; cell != first && cell >= 0; cell = parent[cell])
            path.Add(new Vector2(cell % width - 44.5f, cell / width - 34.5f));
        path.Reverse();
    }

    bool InAttackRange()
    {
        if (player == null) return false;
        Collider2D enemyCollider = GetComponent<Collider2D>();
        Collider2D playerCollider = player.GetComponentInParent<Collider2D>();
        if (enemyCollider == null || playerCollider == null)
            return Vector2.Distance(transform.position, player.Position) <= 1.5f;
        return enemyCollider.Distance(playerCollider).distance <= .3f;
    }

    System.Collections.IEnumerator AttackSequence(int count, float windUp, float interval)
    {
        for (int i = 0; i < count; i++)
        {
            yield return new WaitForSeconds(i == 0 ? windUp : interval);
            if (player != null && !player.IsDead && !GameManager.Instance.IsGameEnded && Time.time >= forgetUntil && InAttackRange() && HasLineOfSight(player.Position))
                player.TakeDamage(attackDamage);
        }
    }

    bool HasLineOfSight(Vector2 playerPosition)
    {
        RaycastHit2D[] hits = Physics2D.RaycastAll(transform.position, playerPosition - (Vector2)transform.position, Vector2.Distance(transform.position, playerPosition));
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider.gameObject == gameObject || hit.collider.isTrigger || hit.collider.GetComponent<ZombieController>() != null)
                continue;
            return hit.collider.GetComponentInChildren<PlayerController>() != null;
        }
        return false;
    }

    public void ForceAlert(Vector2 source, float duration)
    {
        if (Time.time < forgetUntil) return;
        if (!hasSeenPlayer) chaseStarted = Time.time;
        hasSeenPlayer = true;
        lastKnownPosition = source;
        alertUntil = Mathf.Max(alertUntil, Time.time + duration);
    }

    public void HearNoise(Vector2 source, float radius)
    {
        if (level < ZombieLevel.Experienced || Vector2.Distance(transform.position, source) > radius)
            return;

        ForceAlert(source, 4f);
    }

    public void ReactToShot(Vector2 origin, Vector2 direction)
    {
        if (level != ZombieLevel.Experienced || Time.time < nextDodgeTime || GameManager.Instance.IsGameEnded)
            return;
        Vector2 toZombie = (Vector2)transform.position - origin;
        float forward = Vector2.Dot(toZombie, direction);
        float sideways = Mathf.Abs(toZombie.x * direction.y - toZombie.y * direction.x);
        if (forward <= 0f || forward > 10f || sideways > 1f || Random.value > .6f)
            return;
        dodgeDirection = new Vector2(-direction.y, direction.x) * (Random.value < .5f ? -1f : 1f);
        dodgeUntil = Time.time + .35f;
        nextDodgeTime = Time.time + 2f;
    }

    public void TakeDamage(float damage)
    {
        if (health <= 0f) return;
        if (level == ZombieLevel.Elite) damage *= 0.75f;
        health -= damage;
        GameManager.Instance.Sound.Play(SoundCue.Hit, .65f);
        DamagePopup.Show(transform.position, damage, new Color(1f, .83f, .40f));
        UpdateHealthLabel();
        forgetUntil = 0f;
        ForceAlert(player.Position, 4f);
        if (health <= 0f)
        {
            player.RestoreMorale(2f);
            GameManager.Instance.ShowMessage(ZombieName() + ": уничтожен");
            Destroy(gameObject);
        }
    }

    void SummonWeakZombie(Vector3 position)
    {
        ZombieController zombie = GameManager.Instance.SpawnZombie(ZombieLevel.Weak, position);
        zombie.summonedByBoss = true;
    }
}
