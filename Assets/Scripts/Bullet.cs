using UnityEngine;


public class Bullet : MonoBehaviour
{
    Vector2 direction;
    float damage;
    float remaining = 12f;
    public void Initialize(Vector2 heading, float amount)
    {
        direction = heading.normalized;
        damage = amount;
        transform.rotation = Quaternion.FromToRotation(Vector3.up, direction);
        var sprite = gameObject.AddComponent<SpriteRenderer>();
        sprite.sprite = DeadSeasonArt.Pixel;
        sprite.color = new Color(1f, .82f, .42f);
        sprite.sortingOrder = DeadSeasonArt.OverlayOrder + 1;
        transform.localScale = new Vector3(.10f, .38f, 1);
    }
    void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.IsGameEnded)
        {
            Destroy(gameObject);
            return;
        }
        float distance = Mathf.Min(remaining, 18f * Time.deltaTime);
        foreach (var hit in Physics2D.RaycastAll(transform.position, direction, distance))
        {
            if (hit.collider.isTrigger || hit.collider.GetComponentInChildren<PlayerController>() != null) continue;
            var zombie = hit.collider.GetComponent<ZombieController>();
            if (zombie != null) zombie.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }
        transform.position += (Vector3)(direction * distance);
        remaining -= distance;
        if (remaining <= 0) Destroy(gameObject);
    }
}
