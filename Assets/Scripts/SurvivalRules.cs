using System;

internal static class SurvivalRules
{
    public const float DesperateHealthThreshold = .30f;
    public const float InitialDesperateChance = .02f;
    public const float DodgeCost = 15f;

    public static float SpendStamina(float current, float cost, bool injured)
    {
        return Math.Max(0f, current - cost * (injured ? 1.5f : 1f));
    }

    public static float RecoverStamina(float current, float maximum, float seconds)
    {
        return Math.Min(maximum, current + 15f * seconds);
    }

    public static float BatCooldown(float staminaFraction) => 1.15f - .5f * staminaFraction;
    public static float BatStrength(float staminaFraction) => .6f + .4f * staminaFraction;

    public static float UpgradeDesperate(float chance) => Math.Min(.5f, chance + .10f);

    public static bool DesperateTriggers(float healthFraction, float chance, float roll)
    {
        return healthFraction <= DesperateHealthThreshold && roll < chance;
    }
}

