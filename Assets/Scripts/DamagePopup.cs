using UnityEngine;

public class DamagePopup : MonoBehaviour
{
    TextMesh text;
    float expires;
    public static void Show(Vector3 position, float damage, Color color)
    {
        var go = new GameObject("Damage number");
        go.transform.position = position + Vector3.up * .8f;
        var popup = go.AddComponent<DamagePopup>();
        popup.text = go.AddComponent<TextMesh>();
        popup.text.text = "-" + Mathf.RoundToInt(damage);
        popup.text.anchor = TextAnchor.MiddleCenter;
        popup.text.alignment = TextAlignment.Center;
        popup.text.fontSize = 48;
        popup.text.characterSize = .075f;
        popup.text.fontStyle = FontStyle.Bold;
        popup.text.color = color;
        go.GetComponent<MeshRenderer>().sortingOrder = DeadSeasonArt.OverlayOrder + 2;
        popup.expires = Time.time + 1f;
    }
    void Update()
    {
        transform.position += Vector3.up * Time.deltaTime * .7f;
        var color = text.color; color.a = Mathf.Clamp01((expires - Time.time) * 3f); text.color = color;
        if (Time.time >= expires) Destroy(gameObject);
    }
}
