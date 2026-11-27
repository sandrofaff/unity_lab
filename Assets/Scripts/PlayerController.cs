using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 3.8f;
    public float runSpeed = 6f;
    public float maxFatigue = 100f;
    public float maxPhysicalHealth = 100f;
    public float maxMoralHealth = 100f;
    public float maxHunger = 100f;
    public float maxThirst = 100f;

    public float PhysicalHealth { get; private set; }
    public float MoralHealth { get; private set; }
    public float Fatigue { get; private set; }
    public float DesperateChance { get; private set; } = SurvivalRules.InitialDesperateChance;
    public float Hunger { get; private set; }
    public float Thirst { get; private set; }
    public int LoadedAmmo { get; private set; }
    public int ReserveAmmo
    {
        get
        {
            int packs = 0;
            foreach (ItemType item in inventory)
                if (item == ItemType.Ammo) packs++;
            return packs == 0 ? 0 : (packs - 1) * 6 + partialAmmoRounds;
        }
    }
    public int EquippedSlot { get; private set; }
    public InjuryType Injury { get; private set; }
    public bool IsDead { get; private set; }
    public IReadOnlyList<ItemType> Inventory => inventory;
    public string StatusText { get; private set; } = "REST";

    public const int InventoryCapacity = 8;
    readonly List<ItemType> inventory = new List<ItemType>(InventoryCapacity);
    Rigidbody2D body;
    Camera mainCamera;
    SpriteRenderer personRenderer;
    Vector2 moveInput;
    float aimAngle;
    float nextAttackTime;
    float nextFootstepTime;
    bool reloading;
    bool resting;
    bool healing;
    float healingStart;
    float healingDuration;
    int healingMedkits;
    bool treatingInjury;
    float nextDodgeTime;
    float invulnerabilityUntil;
    float dodgeUntil;
    Vector2 dodgeDirection;
    float nextThreatCheck;
    bool threatNearby;
    int partialAmmoRounds = 6;

    public Vector2 Position => body != null ? body.position : Vector2.zero;
    public bool HasBat => inventory.Contains(ItemType.Bat);
    public bool HasPistol => inventory.Contains(ItemType.Pistol);
    public bool IsInvulnerable => Time.time < invulnerabilityUntil;
    public bool IsResting => resting;
    public bool IsHealing => healing;
    public float HealingProgress => healing ? Mathf.Clamp01((Time.time - healingStart) / healingDuration) : 0f;
    public float Physical01 => Mathf.Clamp01(PhysicalHealth / maxPhysicalHealth);
    public float Fatigue01 => maxFatigue > 0f ? Mathf.Clamp01(Fatigue / maxFatigue) : 0f;
    public float Moral01 => Mathf.Clamp01(MoralHealth / maxMoralHealth);
    public float Hunger01 => Mathf.Clamp01(Hunger / maxHunger);
    public float Thirst01 => Mathf.Clamp01(Thirst / maxThirst);
    public ItemType? EquippedItem => EquippedSlot >= 0 && EquippedSlot < inventory.Count ? inventory[EquippedSlot] : null;

    void Awake()
    {
        body = transform.parent != null ? transform.parent.GetComponentInParent<Rigidbody2D>() : GetComponent<Rigidbody2D>();
        Rigidbody2D localBody = GetComponent<Rigidbody2D>();
        if (localBody != null && localBody != body)
            Destroy(localBody);

        mainCamera = Camera.main;
        PhysicalHealth = maxPhysicalHealth;
        MoralHealth = maxMoralHealth;
        Fatigue = Mathf.Max(0f, maxFatigue);
        Hunger = maxHunger;
        Thirst = maxThirst;
        EquippedSlot = 0;
        inventory.Add(ItemType.Bat);
        LoadedAmmo = 0;
    }

    void Start()
    {
        GameManager manager = body.GetComponent<GameManager>();
        if (manager == null)
            manager = body.gameObject.AddComponent<GameManager>();
        manager.Initialize(this);
        personRenderer = DeadSeasonArt.CreatePerson(body.transform);
        DeadSeasonArt.DrawPerson(personRenderer, aimAngle, false);
    }

    void Update()
    {
        if (IsDead || body == null || (GameManager.Instance != null && GameManager.Instance.IsGameEnded))
            return;

        ReadMovement();
        if (moveInput != Vector2.zero)
        {
            if (healing) CancelHealing();
            resting = false;
        }
        UpdateSurvival();
        if (!IsDead)
        {
            ReadActions();
            if (healing && HealingProgress >= 1f) CompleteHealing();
        }
    }

    void ReadMovement()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            moveInput = Vector2.zero;
            StatusText = "REST";
            return;
        }

        moveInput = new Vector2(
            (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f),
            (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1f : 0f)).normalized;

        bool running = (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed) && moveInput != Vector2.zero && Fatigue > 0f;
        StatusText = running ? "RUN" : moveInput != Vector2.zero ? "WALK" : "REST";

        if (moveInput.sqrMagnitude > 0.001f)
            aimAngle = Mathf.Atan2(moveInput.y, moveInput.x) * Mathf.Rad2Deg - 90f;
    }

    void UpdateSurvival()
    {
        Hunger = Mathf.Max(0f, Hunger - 0.24f * Time.deltaTime);
        Thirst = Mathf.Max(0f, Thirst - 0.36f * Time.deltaTime);

        if (StatusText == "RUN")
            SpendStamina(12f * Time.deltaTime);
        else if (resting)
            Fatigue = SurvivalRules.RecoverStamina(Fatigue, Mathf.Max(0f, maxFatigue), Time.deltaTime);
        if (Time.time >= nextThreatCheck)
        {
            nextThreatCheck = Time.time + 1f;
            threatNearby = false;
            foreach (ZombieController zombie in FindObjectsByType<ZombieController>())
                if (((Vector2)zombie.transform.position - body.position).sqrMagnitude <= 36f) { threatNearby = true; break; }
        }
        
        float moralLoss = .04f + (threatNearby ? .18f : 0f);
        moralLoss += (1f - Hunger01) * .25f + (1f - Thirst01) * .35f;
        if (Injury != InjuryType.None) moralLoss += .35f;
        if (PhysicalHealth < maxPhysicalHealth * .3f) moralLoss += .5f;
        bool inShelter = body.position.x >= -22.5f && body.position.x <= -13.5f && body.position.y >= -12.5f && body.position.y <= -5.5f;
        float shelterRecovery = resting && inShelter && !threatNearby ? .5f : 0f;
        MoralHealth = Mathf.Clamp(MoralHealth + (shelterRecovery - moralLoss) * Time.deltaTime, 0f, maxMoralHealth);

        if (PhysicalHealth <= 0f || MoralHealth <= 0f)
            Die();
    }

    void ReadActions()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (healing)
        {
            if (keyboard.hKey.wasPressedThisFrame || keyboard.jKey.wasPressedThisFrame || keyboard.qKey.wasPressedThisFrame ||
                keyboard.spaceKey.wasPressedThisFrame || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame))
                CancelHealing();
            return;
        }

        if (keyboard.cKey.wasPressedThisFrame)
        {
            if (resting)
                resting = false;
            else if (moveInput == Vector2.zero && Time.time >= dodgeUntil && !reloading)
                resting = true;
            else
                GameManager.Instance.ShowMessage("Для отдыха остановитесь.");
        }
        if (keyboard.hKey.wasPressedThisFrame || keyboard.jKey.wasPressedThisFrame)
        {
            StartHealing(keyboard.jKey.wasPressedThisFrame);
            return;
        }
        if (resting)
        {
            if (keyboard.spaceKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame ||
                keyboard.qKey.wasPressedThisFrame || keyboard.rKey.wasPressedThisFrame ||
                (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame))
                resting = false;
            else
                return;
        }

        for (int i = 0; i < InventoryCapacity; i++)
        {
            if (keyboard[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame)
                SelectSlot(i);
        }

        if (keyboard.eKey.wasPressedThisFrame)
            GameManager.Instance.TryInteract(this);
        if (keyboard.qKey.wasPressedThisFrame)
        {
            UseSelectedItem();
            if (healing) return;
        }
        if (keyboard.spaceKey.wasPressedThisFrame)
            Dodge();
        if (keyboard.rKey.wasPressedThisFrame)
            Reload();
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            Attack();
    }

    void FixedUpdate()
    {
        if (body == null || IsDead || (GameManager.Instance != null && GameManager.Instance.IsGameEnded))
        {
            if (body != null) body.linearVelocity = Vector2.zero;
            return;
        }

        float injurySpeed = Injury == InjuryType.LegFracture ? 0.75f : 1f;
        bool running = StatusText == "RUN" && Fatigue > 0f;
        body.linearVelocity = Time.time < dodgeUntil ? dodgeDirection * 8f : moveInput * (running ? runSpeed : walkSpeed) * injurySpeed;
        body.MoveRotation(aimAngle);
    }

    void LateUpdate()
    {
        if (body == null)
            return;

        if (personRenderer != null)
            DeadSeasonArt.DrawPerson(personRenderer, aimAngle, body.linearVelocity.sqrMagnitude > .01f);

        if (!IsDead && !GameManager.Instance.IsGameEnded &&
            moveInput != Vector2.zero && body.linearVelocity.sqrMagnitude > 1f &&
            Time.time >= dodgeUntil && Time.time >= nextFootstepTime)
        {
            bool running = StatusText == "RUN" && Fatigue > 0f;
            nextFootstepTime = Time.time + (running ? .23f : .34f);
            GameManager.Instance.Sound.Play(SoundCue.Step, running ? .64f : .46f);
        }

        if (mainCamera == null)
            return;

        Vector3 target = new Vector3(body.position.x, body.position.y, mainCamera.transform.position.z);
        mainCamera.transform.position = Vector3.Lerp(mainCamera.transform.position, target, 8f * Time.deltaTime);
    }

    public void RestoreMorale(float amount)
    {
        if (!IsDead)
            MoralHealth = Mathf.Min(maxMoralHealth, MoralHealth + amount);
    }

    public bool AddItem(ItemType item)
    {
        if (inventory.Count >= InventoryCapacity)
            return false;

        inventory.Add(item);
        RestoreMorale(1f);
        if (EquippedSlot == -1)
            EquippedSlot = 0;
        return true;
    }

    public void SelectSlot(int slot)
    {
        if (slot >= 0 && slot < inventory.Count)
            EquippedSlot = slot;
    }

    void UseSelectedItem()
    {
        if (!EquippedItem.HasValue)
            return;

        ItemType item = EquippedItem.Value;
        bool consumed = true;
        switch (item)
        {
            case ItemType.Food: Hunger = Mathf.Min(maxHunger, Hunger + 40f); break;
            case ItemType.Water: Thirst = Mathf.Min(maxThirst, Thirst + 50f); break;
            case ItemType.Medkit:
                StartHealing();
                return;
            case ItemType.Cigarettes: MoralHealth = Mathf.Min(maxMoralHealth, MoralHealth + 18f); break;
            case ItemType.Alcohol: MoralHealth = Mathf.Min(maxMoralHealth, MoralHealth + 28f); break;
            case ItemType.Bible: DesperateChance = SurvivalRules.UpgradeDesperate(DesperateChance); break;
            default: consumed = false; break;
        }

        if (consumed)
        {
            inventory.RemoveAt(EquippedSlot);
            EquippedSlot = Mathf.Clamp(EquippedSlot, -1, inventory.Count - 1);
            GameManager.Instance.Sound.Play(item == ItemType.Bible ? SoundCue.Desperate : SoundCue.Pickup, .75f);
            GameManager.Instance.ShowMessage("Использовано: " + GameText.Item(item));
        }
    }

    void StartHealing(bool treatInjury = false)
    {
        if (moveInput != Vector2.zero || Time.time < dodgeUntil || reloading)
        {
            GameManager.Instance.ShowMessage("Для лечения остановитесь и закончите перезарядку.");
            return;
        }
        if (treatInjury && Injury == InjuryType.None)
        {
            GameManager.Instance.ShowMessage("Переломов нет.");
            return;
        }
        if (!treatInjury && PhysicalHealth >= maxPhysicalHealth)
        {
            GameManager.Instance.ShowMessage(Injury == InjuryType.None ? "Здоровье уже полное." : "Здоровье полное. J — лечение перелома.");
            return;
        }
        int required = treatInjury ? 2 : 1;
        int available = 0;
        foreach (ItemType item in inventory)
            if (item == ItemType.Medkit) available++;
        if (available < required)
        {
            GameManager.Instance.ShowMessage("Для лечения нужно аптечек: " + required);
            return;
        }
        resting = false;
        healing = true;
        healingStart = Time.time;
        healingDuration = treatInjury ? 5f : 3f;
        healingMedkits = required;
        treatingInjury = treatInjury;
        GameManager.Instance.ShowMessage("Лечение начато. Движение или удар прервёт его.");
    }

    void CancelHealing()
    {
        if (!healing) return;
        healing = false;
        GameManager.Instance.ShowMessage("Лечение прервано — аптечки не потрачены.");
    }

    void CompleteHealing()
    {
        healing = false;
        int remaining = healingMedkits;
        for (int i = inventory.Count - 1; i >= 0 && remaining > 0; i--)
        {
            if (inventory[i] != ItemType.Medkit) continue;
            inventory.RemoveAt(i);
            if (i < EquippedSlot) EquippedSlot--;
            remaining--;
        }
        EquippedSlot = Mathf.Clamp(EquippedSlot, -1, inventory.Count - 1);
        if (treatingInjury) Injury = InjuryType.None;
        PhysicalHealth = Mathf.Min(maxPhysicalHealth, PhysicalHealth + 35f * Mathf.Lerp(.4f, 1f, Moral01));
        GameManager.Instance.Sound.Play(SoundCue.Heal);
        GameManager.Instance.ShowMessage("Лечение завершено. Потрачено аптечек: " + healingMedkits);
    }

    void Attack()
    {
        if (Time.time < nextAttackTime || reloading)
            return;

        ItemType? weapon = EquippedItem;
        if (weapon == ItemType.Pistol && LoadedAmmo == 0)
        {
            GameManager.Instance.Sound.Play(SoundCue.Empty);
            GameManager.Instance.ShowMessage("Магазин пуст: нажмите R для перезарядки.");
            return;
        }
        if (weapon != ItemType.Pistol && weapon != ItemType.Bat)
        {
            GameManager.Instance.ShowMessage("Выберите биту или пистолет клавишами 1–8.");
            return;
        }
        if (weapon == ItemType.Pistol && LoadedAmmo > 0)
        {
            LoadedAmmo--;
            GameManager.Instance.Sound.Play(SoundCue.Shot, .82f);
            nextAttackTime = Time.time + 0.35f;
            GameManager.Instance.AlertZombies(body.position, 8f);
            Vector2 direction = Quaternion.Euler(0f, 0f, aimAngle) * Vector2.up;
            float spread = Mathf.Lerp(12f, 1f, Moral01);
            if (Injury != InjuryType.None && Moral01 < .3f && Random.value < .25f) spread += 20f;
            direction = Quaternion.Euler(0f, 0f, Random.Range(-spread, spread)) * direction;
            foreach (ZombieController zombie in FindObjectsByType<ZombieController>())
                zombie.ReactToShot(body.position, direction);
            var bullet = new GameObject("Bullet");
            bullet.transform.position = body.position + direction * .45f;
            bullet.AddComponent<Bullet>().Initialize(direction, CalculateDamage(35f));
            return;
        }

        if (weapon == ItemType.Bat)
        {
            float stamina = Fatigue01;
            nextAttackTime = Time.time + SurvivalRules.BatCooldown(stamina);
            SpendStamina(8f);
            GameManager.Instance.Sound.Play(SoundCue.BatSwing);
            Vector2 facing = Quaternion.Euler(0f, 0f, aimAngle) * Vector2.up;
            Collider2D[] targets = Physics2D.OverlapCircleAll(body.position + facing * .6f, .7f);
            ZombieController closest = null;
            float closestDistance = float.MaxValue;
            foreach (Collider2D target in targets)
            {
                if (!target.TryGetComponent(out ZombieController zombie)) continue;
                float distance = ((Vector2)target.ClosestPoint(body.position) - body.position).sqrMagnitude;
                if (distance < closestDistance) { closest = zombie; closestDistance = distance; }
            }
            if (closest != null)
                closest.TakeDamage(CalculateDamage(25f) * SurvivalRules.BatStrength(stamina) * (Injury == InjuryType.ArmFracture ? .7f : 1f));
        }
    }

    void SpendStamina(float amount)
    {
        Fatigue = SurvivalRules.SpendStamina(Fatigue, amount, Injury != InjuryType.None);
    }

    float CalculateDamage(float baseDamage)
    {
        if (Physical01 <= SurvivalRules.DesperateHealthThreshold &&
            SurvivalRules.DesperateTriggers(Physical01, DesperateChance, Random.value))
        {
            GameManager.Instance.Sound.Play(SoundCue.Desperate);
            GameManager.Instance.ShowMessage("ОТЧАЯННЫЙ: урон +50%!");
            return baseDamage * 1.5f;
        }
        return baseDamage;
    }

    void Reload()
    {
        if (reloading || !HasPistol || LoadedAmmo >= 6)
            return;

        int ammoSlot = inventory.IndexOf(ItemType.Ammo);
        if (ammoSlot < 0)
        {
            GameManager.Instance.ShowMessage("Нет патронов.");
            return;
        }

        reloading = true;
        GameManager.Instance.ShowMessage("Перезарядка...");
        StartCoroutine(FinishReload());
    }

    IEnumerator FinishReload()
    {
        yield return new WaitForSeconds(Mathf.Lerp(2.2f, .8f, Moral01));
        if (IsDead || GameManager.Instance.IsGameEnded) { reloading = false; yield break; }
        int ammoSlot = inventory.IndexOf(ItemType.Ammo);
        if (ammoSlot >= 0 && HasPistol)
        {
            int total = 0;
            while (LoadedAmmo < 6 && ammoSlot >= 0)
            {
                int transferred = Mathf.Min(6 - LoadedAmmo, partialAmmoRounds);
                LoadedAmmo += transferred;
                total += transferred;
                partialAmmoRounds -= transferred;
                if (partialAmmoRounds == 0)
                {
                    inventory.RemoveAt(ammoSlot);
                    if (ammoSlot < EquippedSlot) EquippedSlot--;
                    EquippedSlot = Mathf.Clamp(EquippedSlot, -1, inventory.Count - 1);
                    partialAmmoRounds = 6;
                }
                ammoSlot = inventory.IndexOf(ItemType.Ammo);
            }
            GameManager.Instance.Sound.Play(SoundCue.Reload);
            GameManager.Instance.ShowMessage("Пистолет перезаряжен: +" + total + " патр.");
        }
        reloading = false;
    }

    void Dodge()
    {
        if (Time.time < nextDodgeTime || Fatigue < SurvivalRules.DodgeCost)
            return;

        nextDodgeTime = Time.time + 1f;
        SpendStamina(SurvivalRules.DodgeCost);
        GameManager.Instance.Sound.Play(SoundCue.Dodge);
        invulnerabilityUntil = Time.time + 0.35f;
        dodgeDirection = moveInput == Vector2.zero ? (Vector2)(Quaternion.Euler(0f, 0f, aimAngle) * Vector2.up) : moveInput;
        dodgeUntil = Time.time + 0.22f;
    }

    public void TakeDamage(float damage)
    {
        if (IsDead || IsInvulnerable)
            return;

        if (healing) CancelHealing();
        resting = false;
        damage *= 0.75f;
        GameManager.Instance.Sound.Play(SoundCue.Hit);
        DamagePopup.Show(body.position, damage, new Color(1f, .38f, .32f));
        PhysicalHealth = Mathf.Max(0f, PhysicalHealth - damage);
        if (PhysicalHealth > 0f && Injury == InjuryType.None && Random.value < .09f)
        {
            Injury = Random.value < .5f ? InjuryType.ArmFracture : InjuryType.LegFracture;
            GameManager.Instance.ShowMessage("Травма: " + GameText.Injury(Injury));
        }
        if (PhysicalHealth <= 0f)
            Die();
    }

    void Die()
    {
        if (IsDead) return;
        IsDead = true;
        healing = false;
        resting = false;
        body.linearVelocity = Vector2.zero;
        GameManager.Instance.EndGame(false);
    }
}
