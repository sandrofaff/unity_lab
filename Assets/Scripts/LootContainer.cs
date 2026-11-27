using System.Collections.Generic;
using UnityEngine;

public class LootContainer : MonoBehaviour
{
    readonly Queue<ItemType> contents = new Queue<ItemType>();
    public bool HasItems => contents.Count > 0;

    public void Initialize(params ItemType[] items)
    {
        foreach (ItemType item in items)
            contents.Enqueue(item);
    }

    public bool Open(PlayerController player)
    {
        if (contents.Count == 0)
        {
            GameManager.Instance.ShowMessage("Контейнер пуст.");
            return true;
        }

        ItemType item = contents.Peek();
        if (!player.AddItem(item))
        {
            GameManager.Instance.ShowMessage("Инвентарь заполнен.");
            return true;
        }

        contents.Dequeue();
        GameManager.Instance.Sound.Play(SoundCue.Pickup);
        GameManager.Instance.ShowMessage("Найдено: " + GameText.Item(item));
        return true;
    }
}
