using UnityEngine;

public class EvacuationPoint : MonoBehaviour
{
    SpriteRenderer marker;

    void Awake()
    {
        marker = gameObject.AddComponent<SpriteRenderer>();
        marker.sprite = DeadSeasonArt.LandingMarker();
        marker.sortingOrder = -9;
    }

    void Update()
    {
        GameManager game = GameManager.Instance;
        if (game == null) return;

        marker.color = game.IsEvacuating
            ? new Color(.52f, .94f, .76f, .58f + .32f * Mathf.Sin(Time.time * 5f))
            : game.HasRadio ? new Color(.52f, .94f, .76f, .65f) : new Color(.88f, .74f, .43f, .48f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController player = other.GetComponentInChildren<PlayerController>();
        if (player != null && !player.IsDead && !GameManager.Instance.HasRadio)
            GameManager.Instance.TryStartEvacuation();
    }

    void OnTriggerStay2D(Collider2D other)
    {
        PlayerController player = other.GetComponentInChildren<PlayerController>();
        if (player != null && !player.IsDead && GameManager.Instance.HasRadio && GameManager.Instance.IsPlayerOnEvacuationPad())
            GameManager.Instance.TryStartEvacuation();
    }
}
