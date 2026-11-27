public static class GameText
{
    public static string Item(ItemType item)
    {
        switch (item)
        {
            case ItemType.Food: return "Еда";
            case ItemType.Water: return "Вода";
            case ItemType.Medkit: return "Аптечка";
            case ItemType.Cigarettes: return "Сигареты";
            case ItemType.Alcohol: return "Алкоголь";
            case ItemType.Bible: return "Библия";
            case ItemType.Bat: return "Бита";
            case ItemType.Pistol: return "Пистолет";
            case ItemType.Ammo: return "Патроны";
            case ItemType.Radio: return "Рация";
            default: return "Предмет";
        }
    }
    public static string Injury(InjuryType injury)
    {
        switch (injury)
        {
            case InjuryType.ArmFracture: return "Перелом руки";
            case InjuryType.LegFracture: return "Перелом ноги";
            default: return "Нет травм";
        }
    }
}

public enum ItemType
{
    Food,
    Water,
    Medkit,
    Cigarettes,
    Alcohol,
    Bible = 5,
    Bat = 6,
    Pistol,
    Ammo,
    Radio
}

public enum InjuryType
{
    None,
    ArmFracture,
    LegFracture
}

public enum ZombieLevel
{
    Weak = 1,
    Normal = 2,
    Experienced = 3,
    Elite = 4,
    Boss = 5
}
