using UnityEngine;

public class ItemPickup : MonoBehaviour
{
    ItemType item;

    public void Initialize(ItemType itemType)
    {
        item = itemType;
        gameObject.name = itemType.ToString();
    }

    public bool TryCollect(PlayerController player)
    {
        if (item == ItemType.Radio)
        {
            GameManager.Instance.CollectRadio();
            Destroy(gameObject);
            return true;
        }
        if (!player.AddItem(item))
        {
            GameManager.Instance.ShowMessage("Инвентарь заполнен.");
            return true;
        }

        GameManager.Instance.Sound.Play(SoundCue.Pickup);
        GameManager.Instance.ShowMessage("Подобрано: " + GameText.Item(item));
        Destroy(gameObject);
        return true;
    }
}
