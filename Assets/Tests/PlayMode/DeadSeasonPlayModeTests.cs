using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Random = UnityEngine.Random;

public class DeadSeasonPlayModeTests
{
    const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    // The game uses Unity's predefined Assembly-CSharp assembly, which test asmdefs cannot reference.
    static Type GameType(string name) => Type.GetType(name + ", Assembly-CSharp", true);

    Component player;
    Component game;
    Keyboard keyboard;

    [UnitySetUp]
    public IEnumerator LoadGame()
    {
        yield return SceneManager.LoadSceneAsync("SampleScene");
        yield return null;
        player = GameObject.Find("PlayerController").GetComponent(GameType("PlayerController"));
        game = player.GetComponentInParent(GameType("GameManager"));
        Assert.That(game, Is.Not.Null);
        keyboard = InputSystem.AddDevice<Keyboard>();
        keyboard.MakeCurrent();
    }

    [TearDown]
    public void RemoveKeyboard()
    {
        if (keyboard != null) InputSystem.RemoveDevice(keyboard);
        keyboard = null;
    }

    [UnityTest]
    public IEnumerator WorldHasVisibleActorsLootWallsAndEvacuationMarker()
    {
        string[] visualTypes = { "PlayerController", "ZombieController", "ItemPickup", "LootContainer", "EvacuationPoint" };
        foreach (string name in visualTypes)
        {
            var instances = UnityEngine.Object.FindObjectsByType(GameType(name)).Cast<Component>().ToArray();
            Assert.That(instances, Is.Not.Empty, name);
            foreach (Component instance in instances)
            {
                bool visible = instance.GetComponentsInChildren<SpriteRenderer>().Any(sprite => sprite.enabled && sprite.sprite != null);
                if (instance == player)
                    visible = player.GetComponentInParent<Rigidbody2D>().GetComponentsInChildren<SpriteRenderer>()
                        .Any(sprite => sprite.enabled && sprite.sprite != null);
                Assert.That(visible, Is.True, instance.name);
            }
        }

        SpriteRenderer wall = GameObject.Find("SAFE HOUSE rear facade").GetComponent<SpriteRenderer>();
        Assert.That(wall.sprite, Is.Not.Null);
        Assert.That(GameObject.Find("SAFE HOUSE back wall").GetComponent<BoxCollider2D>().enabled, Is.True);
        Assert.That(Camera.main.GetComponent<AudioListener>().enabled, Is.True);
        AudioSource ambience = game.GetComponents<AudioSource>().Single(source => source.loop);
        Assert.That(ambience.clip.samples, Is.GreaterThan(0));
        yield break;
    }

    [UnityTest]
    public IEnumerator RunUsesStaminaAndRestRestoresIt()
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftShift));
        yield return new WaitForSeconds(.16f);
        Assert.That(Get<string>(player, "StatusText"), Is.EqualTo("RUN"));
        Assert.That(Get<float>(player, "Fatigue"), Is.LessThan(100f));

        Set(player, "Fatigue", .03f);
        yield return new WaitForSeconds(.12f);
        Assert.That(Get<string>(player, "StatusText"), Is.EqualTo("WALK"));
        Assert.That(Get<float>(player, "Fatigue"), Is.Zero);

        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.C));
        yield return new WaitForSeconds(.18f);
        Assert.That(Get<bool>(player, "IsResting"), Is.True);
        Assert.That(Get<float>(player, "Fatigue"), Is.GreaterThan(0f));
    }

    [UnityTest]
    public IEnumerator DodgeRequiresStaminaAndInjuryIncreasesItsCost()
    {
        Set(player, "Fatigue", 14f);
        Call(player, "Dodge");
        Assert.That(Get<bool>(player, "IsInvulnerable"), Is.False);
        Assert.That(Get<float>(player, "Fatigue"), Is.EqualTo(14f));

        Set(player, "Fatigue", 40f);
        Set(player, "Injury", Enum.Parse(GameType("InjuryType"), "LegFracture"));
        Call(player, "Dodge");
        Assert.That(Get<bool>(player, "IsInvulnerable"), Is.True);
        Assert.That(Get<float>(player, "Fatigue"), Is.EqualTo(17.5f));
        Call(player, "Dodge");
        Assert.That(Get<float>(player, "Fatigue"), Is.EqualTo(17.5f));
        yield break;
    }

    [UnityTest]
    public IEnumerator BibleRaisesChanceAndDesperateAddsDamageOnlyAtLowHealth()
    {
        Assert.That(Get<float>(player, "DesperateChance"), Is.EqualTo(.02f).Within(.0001f));
        UseBible();
        Assert.That(Get<float>(player, "DesperateChance"), Is.EqualTo(.12f).Within(.0001f));
        for (int i = 0; i < 6; i++) UseBible();
        Assert.That(Get<float>(player, "DesperateChance"), Is.EqualTo(.5f));

        Random.State original = Random.state;
        try
        {
            int seed = 0;
            for (; seed < 100; seed++)
            {
                Random.InitState(seed);
                if (Random.value < .5f) break;
            }
            Assert.That(seed, Is.LessThan(100));
            Set(player, "PhysicalHealth", 31f);
            Random.InitState(seed);
            Assert.That(Call(player, "CalculateDamage", 25f), Is.EqualTo(25f));
            Set(player, "PhysicalHealth", 30f);
            Random.InitState(seed);
            Assert.That(Call(player, "CalculateDamage", 25f), Is.EqualTo(37.5f));
            Random.InitState(seed);
            Assert.That(Call(player, "CalculateDamage", 35f), Is.EqualTo(52.5f));
        }
        finally
        {
            Random.state = original;
        }
        yield break;
    }

    [UnityTest]
    public IEnumerator HealingSpendsMedkitOnlyWhenFinished()
    {
        Set(player, "PhysicalHealth", 60f);
        Call(player, "AddItem", Enum.Parse(GameType("ItemType"), "Medkit"));
        Call(player, "StartHealing", false);
        Assert.That(Get<bool>(player, "IsHealing"), Is.True);
        Call(player, "CancelHealing");
        Assert.That(InventoryCount(), Is.EqualTo(2));

        Call(player, "StartHealing", false);
        yield return new WaitForSeconds(3.15f);
        Assert.That(Get<bool>(player, "IsHealing"), Is.False);
        Assert.That(InventoryCount(), Is.EqualTo(1));
        Assert.That(Get<float>(player, "PhysicalHealth"), Is.InRange(94f, 95f));
    }

    [UnityTest]
    public IEnumerator EvacuationRequiresRadioAndEndsInVictory()
    {
        Rigidbody2D body = player.GetComponentInParent<Rigidbody2D>();
        body.position = GameObject.Find("Evacuation point").transform.position;
        Call(game, "TryStartEvacuation");
        Assert.That(Get<bool>(game, "IsEvacuating"), Is.False);

        Call(game, "CollectRadio");
        Call(game, "TryStartEvacuation");
        Assert.That(Get<bool>(game, "IsEvacuating"), Is.True);
        game.GetType().GetField("evacuationRemaining", Instance).SetValue(game, .05f);
        yield return new WaitForSeconds(.2f);
        Assert.That(Get<bool>(game, "IsGameEnded"), Is.True);
        Assert.That(game.GetType().GetField("victory", Instance).GetValue(game), Is.EqualTo(true));
    }

    [UnityTest]
    public IEnumerator DefeatAndRestartCreateAFreshPlayer()
    {
        Call(player, "TakeDamage", 1000f);
        Assert.That(Get<bool>(player, "IsDead"), Is.True);
        Assert.That(Get<bool>(game, "IsGameEnded"), Is.True);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
        for (int i = 0; i < 60 && player != null; i++) yield return null;
        yield return null;
        Assert.That(player == null, Is.True);
        Component freshPlayer = GameObject.Find("PlayerController").GetComponent(GameType("PlayerController"));
        Assert.That(Get<bool>(freshPlayer, "IsDead"), Is.False);
        Assert.That(Get<float>(freshPlayer, "Fatigue"), Is.EqualTo(100f));
    }

    void UseBible()
    {
        Assert.That(Call(player, "AddItem", Enum.Parse(GameType("ItemType"), "Bible")), Is.EqualTo(true));
        Call(player, "SelectSlot", 1);
        Call(player, "UseSelectedItem");
        Assert.That(InventoryCount(), Is.EqualTo(1));
    }

    int InventoryCount() => ((IEnumerable)Get<object>(player, "Inventory")).Cast<object>().Count();
    static T Get<T>(Component target, string name) => (T)target.GetType().GetProperty(name, Instance).GetValue(target);
    static void Set(Component target, string name, object value) => target.GetType().GetProperty(name, Instance).SetValue(target, value);
    static object Call(Component target, string name, params object[] arguments) => target.GetType().GetMethod(name, Instance).Invoke(target, arguments);
}

