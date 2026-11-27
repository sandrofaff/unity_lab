using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    PlayerController player;
    Sprite squareSprite;
    PhysicsMaterial2D characterMaterial;
    string message = "Доберитесь до эвакуации.";
    float messageUntil;
    bool initialized;
    bool gameEnded;
    bool victory;
    bool hasRadio;
    bool evacuationStarted;
    float evacuationRemaining;
    const float EvacuationRadius = 2.5f;
    public bool HasRadio => hasRadio;
    readonly List<Rect> mapBuildings = new List<Rect>();
    readonly Dictionary<ItemType, Sprite> inventoryIcons = new Dictionary<ItemType, Sprite>();
    readonly Vector2 evacuationPosition = new Vector2(27f, 29f);
    const float MapHalfWidth = 45f;
    const float MapHalfHeight = 35f;
    const int MinimapSize = 156;
    const float MinimapWorldRadius = 18f;
    Texture2D minimapTexture;
    Color32[] minimapPixels;
    Vector2 minimapCenter;
    bool minimapReady;

    public bool IsGameEnded => gameEnded;
    public bool IsEvacuating => evacuationStarted && !gameEnded;
    public DeadSeasonAudio Sound { get; private set; }

    public void Initialize(PlayerController controller)
    {
        if (initialized)
            return;

        Instance = this;
        player = controller;
        initialized = true;
        Sound = gameObject.AddComponent<DeadSeasonAudio>();
        BuildWorld();
    }

    void Update()
    {
        if (gameEnded && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        if (!gameEnded && evacuationStarted && player != null && !player.IsDead)
        {
            if (IsPlayerOnEvacuationPad())
            {
                evacuationRemaining = Mathf.Max(0f, evacuationRemaining - Time.deltaTime);
                if (evacuationRemaining <= 0f) EndGame(true);
            }
            else
                evacuationRemaining = Mathf.Min(40f, evacuationRemaining + Time.deltaTime);
        }
    }

    void BuildWorld()
    {
        GameObject oldFloor = GameObject.Find("Floor");
        if (oldFloor != null) oldFloor.SetActive(false);
        GameObject oldWall = GameObject.Find("Wall");
        if (oldWall != null) oldWall.SetActive(false);
        transform.position = new Vector3(-18f, -9f, 0f);
        var playerRenderer = GetComponent<SpriteRenderer>();
        if (playerRenderer != null) playerRenderer.enabled = false;
        var playerBody = GetComponent<Rigidbody2D>();
        playerBody.gravityScale = 0; playerBody.freezeRotation = true;
        playerBody.mass = 8f;
        characterMaterial = new PhysicsMaterial2D("Character contact") { friction = 0f, bounciness = 0f };
        Collider2D playerCollider = GetComponent<Collider2D>();
        if (playerCollider != null) playerCollider.sharedMaterial = characterMaterial;
        CapsuleCollider2D playerCapsule = playerCollider as CapsuleCollider2D;
        if (playerCapsule != null) playerCapsule.size = new Vector2(.85f, .85f);
        if (Camera.main != null) { Camera.main.orthographic = true; Camera.main.orthographicSize = 7.5f; Camera.main.transform.position = new Vector3(-18f,-9f,-10f); }

        
        Tile("Ground", Vector2.zero, new Vector2(92, 72), new Color(.25f,.30f,.25f), -20);
        Tile("Main street", new Vector2(0,-2), new Vector2(90,5), new Color(.25f,.28f,.27f), -19);
        Tile("Cross street", new Vector2(2,0), new Vector2(5,70), new Color(.25f,.28f,.27f), -19);
        Tile("North road", new Vector2(0,18), new Vector2(90,4), new Color(.25f,.28f,.27f), -19);
        Tile("East road", new Vector2(31,0), new Vector2(4,70), new Color(.25f,.28f,.27f), -19);
        for (int x=-43; x<44; x+=4) { Tile("Road marking",new Vector2(x,-2),new Vector2(1.7f,.09f),new Color(.66f,.61f,.43f),-18); Tile("Road marking",new Vector2(x,18),new Vector2(1.7f,.09f),new Color(.66f,.61f,.43f),-18); }
        for (int y=-33; y<34; y+=4) { Tile("Road marking",new Vector2(2,y),new Vector2(.09f,1.7f),new Color(.66f,.61f,.43f),-18); Tile("Road marking",new Vector2(31,y),new Vector2(.09f,1.7f),new Color(.66f,.61f,.43f),-18); }
        CreateBoundary();
        CreateBuilding("SAFE HOUSE", new Vector2(-18,-9), new Vector2(9,7), new Color(.44f,.37f,.30f), 0);
        CreateBuilding("RESIDENCE", new Vector2(-17,8), new Vector2(10,8), new Color(.45f,.39f,.32f), 0);
        CreateBuilding("MARKET", new Vector2(-6,8), new Vector2(9,8), new Color(.38f,.42f,.37f), 1);
        CreateBuilding("PHARMACY", new Vector2(12,8), new Vector2(10,8), new Color(.39f,.46f,.43f), 2);
        CreateBuilding("GARAGE", new Vector2(12,-9), new Vector2(9,7), new Color(.38f,.39f,.36f), 1);
        CreateBuilding("HOUSE", new Vector2(-6,-9), new Vector2(8,7), new Color(.46f,.38f,.31f), 0);
        CreateBuilding("MOTEL", new Vector2(-34,9), new Vector2(11,8), new Color(.40f,.35f,.31f), 0);
        CreateBuilding("WORKSHOP", new Vector2(-32,-11), new Vector2(9,7), new Color(.37f,.40f,.37f), 1);
        CreateBuilding("CLINIC", new Vector2(-33,27), new Vector2(10,8), new Color(.43f,.49f,.45f), 2);
        CreateBuilding("APARTMENTS", new Vector2(-15,27), new Vector2(11,8), new Color(.43f,.37f,.32f), 0);
        CreateBuilding("CAFE", new Vector2(-1,27), new Vector2(8,7), new Color(.45f,.38f,.32f), 1);
        CreateBuilding("STORE", new Vector2(12,27), new Vector2(9,7), new Color(.38f,.43f,.39f), 1);
        CreateBuilding("WAREHOUSE", new Vector2(39,8), new Vector2(8,9), new Color(.37f,.39f,.36f), 1);
        CreateBuilding("CABIN", new Vector2(35,-22), new Vector2(8,7), new Color(.47f,.38f,.31f), 0);
        CreateBuilding("SHELTER", new Vector2(14,-25), new Vector2(9,7), new Color(.41f,.39f,.33f), 0);
        CreateBuilding("HOMESTEAD", new Vector2(-9,-26), new Vector2(10,7), new Color(.42f,.36f,.30f), 0);
        CreateBuilding("OFFICE", new Vector2(-30,-27), new Vector2(9,7), new Color(.40f,.42f,.39f), 1);
      
        Prop("Abandoned car", new Vector2(-10,-2), DeadSeasonArt.Car("6c7c72"), 3, 90);
        Prop("Abandoned car", new Vector2(7,-2), DeadSeasonArt.Car("815b4e"), 3, 90);
        Prop("Abandoned car", new Vector2(2,2), DeadSeasonArt.Car("697780"), 3, 0);
        Vector2[] trees = {new Vector2(-23,13),new Vector2(-23,2),new Vector2(-23,-14),new Vector2(-12,14),new Vector2(-1,14),new Vector2(7,14),new Vector2(20,13),new Vector2(22,4),new Vector2(20,-12),new Vector2(5,-14),new Vector2(-12,-14)};
        foreach (var p in trees) Prop("Tree",p,DeadSeasonArt.Tree(),4,0);
        var scatter = new System.Random(1947);
        Sprite treeSprite = DeadSeasonArt.Tree();
        for (int i = 0; i < 150; i++)
        {
            Vector2 p = new Vector2((float)scatter.NextDouble()*86-43, (float)scatter.NextDouble()*66-33);
            if (Mathf.Abs(p.y+2)<3.6f || Mathf.Abs(p.y-18)<3f || Mathf.Abs(p.x-2)<3.5f || Mathf.Abs(p.x-31)<3f || Vector2.Distance(p, evacuationPosition)<5) continue;
            bool nearBuilding = false;
            foreach (Rect b in mapBuildings) if (Rect.MinMaxRect(b.xMin-2,b.yMin-2,b.xMax+2,b.yMax+2).Contains(p)) { nearBuilding=true; break; }
            if (!nearBuilding) Prop("Tree",p,treeSprite,4,0);
        }
        for (int i=0;i<32;i++) { float x=-23+(i*17%46), y=-15+(i*23%30); Tile("Debris",new Vector2(x,y),new Vector2(.18f,.08f),new Color(.38f,.40f,.34f),-17); }

      
        CreatePickup(ItemType.Water, new Vector2(-17f, -8f));
        CreatePickup(ItemType.Medkit, new Vector2(-16f, -10f));
        CreatePickup(ItemType.Cigarettes, new Vector2(-19f, -10f));
        CreatePickup(ItemType.Alcohol, new Vector2(-17f, -11f));
        CreatePickup(ItemType.Cigarettes, new Vector2(-8f, 9f));
        CreatePickup(ItemType.Alcohol, new Vector2(-4f, 9f));
        CreatePickup(ItemType.Pistol, new Vector2(11f, -10f));
        CreateContainer(new Vector2(-6f, -8f), ItemType.Medkit, ItemType.Food, ItemType.Ammo);
        CreateContainer(new Vector2(-17f, 9f), ItemType.Water, ItemType.Cigarettes, ItemType.Bible);
        CreateContainer(new Vector2(-6f, 9f), ItemType.Food, ItemType.Water, ItemType.Ammo);
        CreateContainer(new Vector2(12f, 9f), ItemType.Medkit, ItemType.Medkit, ItemType.Medkit);
        CreateContainer(new Vector2(12f, -8f), ItemType.Ammo, ItemType.Alcohol);
        CreateContainer(new Vector2(-33f, 28f), ItemType.Medkit, ItemType.Medkit, ItemType.Water);
        CreateContainer(new Vector2(-15f, 28f), ItemType.Bible, ItemType.Food, ItemType.Ammo);
        CreateContainer(new Vector2(12f, 28f), ItemType.Ammo, ItemType.Food, ItemType.Medkit);
        CreateContainer(new Vector2(14f, -24f), ItemType.Water, ItemType.Medkit, ItemType.Alcohol);
        CreateContainer(new Vector2(-30f, -26f), ItemType.Ammo, ItemType.Bible);
        Rect radioBuilding = mapBuildings[Random.Range(1, mapBuildings.Count)];
        CreatePickup(ItemType.Radio, radioBuilding.center + new Vector2(-1f, -1f));

        SpawnZombie(ZombieLevel.Weak, new Vector2(-6f, -10f));
        SpawnZombie(ZombieLevel.Weak, new Vector2(-17f, 7f));
        SpawnZombie(ZombieLevel.Weak, new Vector2(-30f, -26f));
        SpawnZombie(ZombieLevel.Normal, new Vector2(-12f, -2f));
        SpawnZombie(ZombieLevel.Normal, new Vector2(2f, 1f));
        SpawnZombie(ZombieLevel.Normal, new Vector2(-23f, 18f));
        SpawnZombie(ZombieLevel.Normal, new Vector2(31f, 17f));
        SpawnZombie(ZombieLevel.Weak, new Vector2(-34f, 8f));
        SpawnZombie(ZombieLevel.Weak, new Vector2(-9f, -25f));
        SpawnZombie(ZombieLevel.Normal, new Vector2(-30f, -2f));
        SpawnZombie(ZombieLevel.Normal, new Vector2(20f, 18f));
        SpawnZombie(ZombieLevel.Normal, new Vector2(31f, -14f));
        SpawnZombie(ZombieLevel.Experienced, new Vector2(39f, 7f));
        SpawnZombie(ZombieLevel.Experienced, new Vector2(-6f, 7f));
        SpawnZombie(ZombieLevel.Experienced, new Vector2(12f, 7f));
        SpawnZombie(ZombieLevel.Experienced, new Vector2(12f, 26f));
        SpawnZombie(ZombieLevel.Elite, new Vector2(20f, 12f));
        SpawnZombie(ZombieLevel.Elite, new Vector2(-24f, 25f));
        SpawnZombie(ZombieLevel.Boss, new Vector2(24f, 27f));
        CreateEvacuation(evacuationPosition);
        Label("ЭВАКУАЦИЯ", evacuationPosition + Vector2.up * 3.4f, new Color(.86f, .85f, .68f), .16f);
        ShowMessage("Найдите рацию в городе. E — подобрать предмет.");    }

    void Tile(string name, Vector2 pos, Vector2 size, Color color, int order)
    {
        var go = new GameObject(name); go.transform.position = pos; go.transform.localScale = new Vector3(size.x,size.y,1);
        var r = go.AddComponent<SpriteRenderer>(); r.sprite = DeadSeasonArt.Pixel; r.color = color; r.sortingOrder = order;
    }
    void Prop(string name, Vector2 pos, Sprite sprite, int order, float angle)
    {
        var go = new GameObject(name); go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0,0,angle);
        var r=go.AddComponent<SpriteRenderer>(); r.sprite=sprite; r.sortingOrder=order;
    }
    GameObject Label(string text, Vector2 pos, Color color, float scale)
    {
        var go = new GameObject(text); go.transform.position = pos; var t = go.AddComponent<TextMesh>();
        t.text=text; t.anchor=TextAnchor.MiddleCenter; t.alignment=TextAlignment.Center; t.characterSize=scale; t.fontSize=32; t.color=color;
        go.GetComponent<MeshRenderer>().sortingOrder = DeadSeasonArt.OverlayOrder;
        return go;
    }

    void CreateBoundary()
    {
        CreateWall("North boundary", new Vector2(0f, MapHalfHeight), new Vector2(MapHalfWidth * 2, 0.6f));
        CreateWall("South boundary", new Vector2(0f, -MapHalfHeight), new Vector2(MapHalfWidth * 2, 0.6f));
        CreateWall("West boundary", new Vector2(-MapHalfWidth, 0f), new Vector2(0.6f, MapHalfHeight * 2));
        CreateWall("East boundary", new Vector2(MapHalfWidth, 0f), new Vector2(0.6f, MapHalfHeight * 2));
    }

    void CreateBuilding(string name, Vector2 p, Vector2 size, Color floor, int style)
    {
        float left=p.x-size.x/2, right=p.x+size.x/2, bottom=p.y-size.y/2, top=p.y+size.y/2;
        mapBuildings.Add(new Rect(left, bottom, size.x, size.y));
        Tile(name+" foundation",p+new Vector2(.2f,-.2f),size+new Vector2(.5f,.5f),new Color(.16f,.19f,.17f),-15);
        Tile(name+" floor",p,size,floor,-14);
        // Floorboards / tiles and a contrasting rug give each interior a distinct identity.
        for (float y=bottom+.5f;y<top-.2f;y+=.6f) Tile("Floor seam",new Vector2(p.x,y),new Vector2(size.x-.3f,.025f),new Color(0,0,0,.12f),-13);
        Tile("Rug",p+new Vector2(1,-.4f),new Vector2(2.4f,1.6f),style==0 ? new Color(.46f,.29f,.25f) : new Color(.30f,.38f,.36f),-12);
        Tile("Rug border",p+new Vector2(1,-.4f),new Vector2(2.05f,1.25f),style==0 ? new Color(.54f,.36f,.29f) : new Color(.38f,.46f,.43f),-11);
        CreateWall(name+" back wall",new Vector2(p.x,top),new Vector2(size.x+.35f,.35f));
        CreateWall(name+" left wall",new Vector2(left,p.y),new Vector2(.35f,size.y));
        CreateWall(name+" right wall",new Vector2(right,p.y),new Vector2(.35f,size.y));
        float wing=(size.x-1.8f)/2;
        CreateWall(name+" front wall",new Vector2(left+wing/2,bottom),new Vector2(wing,.35f));
        CreateWall(name+" front wall",new Vector2(right-wing/2,bottom),new Vector2(wing,.35f));
        Tile("Door threshold",new Vector2(p.x,bottom),new Vector2(1.8f,.35f),new Color(.61f,.55f,.43f),2);
        CreateBuildingFacade(name, new Rect(left, bottom, size.x, size.y), wing, style);
        int variant = 0;
        foreach (char c in name) variant = (variant * 31 + c) & 0x7fffffff;
        bool mirror = variant % 2 == 0;
        float side = mirror ? -1f : 1f;
        float furnitureX = p.x + side * (size.x / 2 - 1f);
        float otherX = p.x - side * (size.x / 2 - 1f);
        if (style == 0)
        {
            // Bedrooms, living rooms and a small dining area vary from house to house.
            Tile("Bed frame",new Vector2(furnitureX,top-1.25f),new Vector2(1.3f,1.9f),new Color(.27f,.24f,.21f),0);
            Tile("Bed cover",new Vector2(furnitureX,top-1.25f),new Vector2(1.08f,1.65f),variant%3==0 ? new Color(.46f,.52f,.49f) : new Color(.66f,.65f,.55f),1);
            Tile("Pillow",new Vector2(furnitureX,top-.65f),new Vector2(.8f,.3f),new Color(.82f,.80f,.68f),2);
            Tile("Wardrobe",new Vector2(otherX,top-.65f),new Vector2(1.35f,.65f),new Color(.34f,.27f,.21f),1);
            Tile("Table",new Vector2(p.x-side*1.3f,p.y-.3f),new Vector2(1.2f,.8f),new Color(.55f,.43f,.30f),1);
            Tile("Chair",new Vector2(p.x-side*1.3f,p.y-1.0f),new Vector2(.45f,.4f),new Color(.31f,.25f,.20f),1);
            if (variant%3==0) Tile("Sofa",new Vector2(otherX,p.y+.4f),new Vector2(.75f,1.6f),new Color(.42f,.44f,.38f),1);
        }
        else if (style == 1)
        {
            // Shops and workshops: counters, racks, boxes and a workbench.
            Tile("Counter",new Vector2(otherX,top-1.1f),new Vector2(1.2f,2.0f),new Color(.56f,.48f,.37f),1);
            for (int i=0;i<3;i++) Tile("Counter divisions",new Vector2(otherX,top-.55f-i*.55f),new Vector2(1.1f,.07f),new Color(.31f,.29f,.24f),2);
            Tile("Rack",new Vector2(furnitureX,top-1.35f),new Vector2(1.2f,2.3f),new Color(.29f,.32f,.29f),1);
            for (int i=0;i<4;i++) Tile("Shelf goods",new Vector2(furnitureX,top-.55f-i*.45f),new Vector2(.95f,.18f),i%2==0 ? new Color(.68f,.56f,.38f) : new Color(.49f,.59f,.50f),2);
            Tile("Work table",new Vector2(p.x+side*.4f,p.y+1.4f),new Vector2(1.6f,.7f),new Color(.48f,.41f,.31f),1);
            if (variant%3==0) Tile("Pallet",new Vector2(furnitureX,p.y-1.3f),new Vector2(1.3f,.7f),new Color(.52f,.42f,.31f),1);
        }
        else
        {
            // Medical rooms have examination beds, cabinets and a red cross.
            Tile("Examination bed",new Vector2(furnitureX,p.y+.8f),new Vector2(1.3f,2.2f),new Color(.72f,.75f,.67f),1);
            Tile("Bed pillow",new Vector2(furnitureX,p.y+1.5f),new Vector2(.8f,.35f),new Color(.87f,.87f,.78f),2);
            Tile("Medicine cabinet",new Vector2(otherX,top-.7f),new Vector2(1.4f,.7f),new Color(.62f,.70f,.65f),1);
            Tile("Medical cross",new Vector2(otherX,top-.7f),new Vector2(.18f,.45f),new Color(.72f,.28f,.26f),2);
            Tile("Medical cross",new Vector2(otherX,top-.7f),new Vector2(.45f,.18f),new Color(.72f,.28f,.26f),2);
            Tile("Desk",new Vector2(p.x-side,p.y-1f),new Vector2(1.4f,.7f),new Color(.46f,.45f,.37f),1);
        }
        // Each type of interior has its own floor and furniture details, not just a different sign.
        if (style == 0)
        {
            if (variant % 3 == 0)
            {
                Tile("Kitchen tiles", new Vector2(otherX, p.y - 1.2f), new Vector2(1.55f, 1.3f), new Color(.58f,.58f,.48f), 0);
                Tile("Kitchen counter", new Vector2(otherX, p.y - 1.5f), new Vector2(1.3f, .45f), new Color(.36f,.34f,.29f), 1);
                Tile("Sink", new Vector2(otherX, p.y - 1.5f), new Vector2(.4f, .3f), new Color(.62f,.69f,.66f), 2);
            }
            else if (variant % 3 == 1)
            {
                Tile("Home bookshelf", new Vector2(otherX, p.y + .3f), new Vector2(.65f, 1.5f), new Color(.29f,.22f,.17f), 1);
                for (int i = 0; i < 3; i++)
                    Tile("Books", new Vector2(otherX, p.y - .15f + i * .42f), new Vector2(.48f, .18f), i == 1 ? new Color(.58f,.38f,.29f) : new Color(.48f,.52f,.40f), 2);
            }
            else
            {
                Tile("Living room sofa", new Vector2(otherX, p.y + .25f), new Vector2(.8f, 1.7f), new Color(.34f,.42f,.38f), 1);
                Tile("Coffee table", new Vector2(p.x, p.y + .35f), new Vector2(.9f, .65f), new Color(.47f,.35f,.25f), 1);
            }
        }
        else if (style == 1)
        {
            Tile("Shop entrance mat", new Vector2(p.x, bottom + .8f), new Vector2(1.5f, .6f), new Color(.30f,.33f,.29f), 0);
            if (name == "GARAGE" || name == "WORKSHOP" || name == "WAREHOUSE")
            {
                Tile("Workshop oil stain", p + new Vector2(.7f, -.5f), new Vector2(1.4f, .6f), new Color(.23f,.25f,.23f), 0);
                Tile("Tool bench", new Vector2(p.x, top - .7f), new Vector2(1.8f, .45f), new Color(.42f,.31f,.22f), 1);
            }
            else
            {
                Tile("Checkout", new Vector2(p.x, top - .8f), new Vector2(1.4f, .5f), new Color(.47f,.39f,.30f), 1);
                Tile("Cash register", new Vector2(p.x, top - .8f), new Vector2(.35f, .3f), new Color(.23f,.26f,.24f), 2);
            }
        }
        else
        {
            Tile("Medical floor mat", p + new Vector2(0, -.2f), new Vector2(2.2f, 1.6f), new Color(.49f,.57f,.53f), 0);
            Tile("Medical trolley", new Vector2(p.x, top - .8f), new Vector2(.9f, .45f), new Color(.73f,.77f,.70f), 1);
        }
        if (name == "MARKET")
        {
            // A tiled sales floor, recognizable aisles, checkout and storefront.
            Tile("Market floor", p, size - new Vector2(.45f, .45f), new Color(.62f,.63f,.53f), -10);
            for (int row = 0; row < 7; row++)
                for (int col = 0; col < 8; col++)
                    if ((row + col) % 2 == 0)
                        Tile("Market floor tile", new Vector2(left + .7f + col, bottom + .65f + row), new Vector2(.94f,.94f), new Color(.48f,.53f,.46f), -9);
            for (int aisle = 0; aisle < 2; aisle++)
            {
                float x = p.x + (aisle == 0 ? -1.4f : 1.4f);
                Tile("Market shelf", new Vector2(x, p.y + .7f), new Vector2(.85f, 3.3f), new Color(.26f,.30f,.27f), 3);
                for (int shelf = 0; shelf < 5; shelf++)
                {
                    float y = p.y - .5f + shelf * .6f;
                    Tile("Market shelf edge", new Vector2(x, y), new Vector2(.85f,.08f), new Color(.72f,.69f,.56f), 4);
                    Tile("Market goods", new Vector2(x, y + .22f), new Vector2(.48f,.26f), shelf % 2 == 0 ? new Color(.72f,.34f,.22f) : new Color(.80f,.67f,.27f), 4);
                }
            }
            Tile("Market checkout counter", new Vector2(p.x + 2.9f, bottom + 1.4f), new Vector2(1.2f, 1.5f), new Color(.42f,.24f,.18f), 3);
            Tile("Market register", new Vector2(p.x + 2.9f, bottom + 1.5f), new Vector2(.48f,.45f), new Color(.16f,.19f,.17f), 4);
            Tile("Market awning", new Vector2(p.x, bottom - .48f), new Vector2(5.8f,.65f), new Color(.66f,.22f,.16f), 2);
            for (int i = -2; i <= 2; i++)
                Tile("Market awning stripe", new Vector2(p.x + i * 1.1f, bottom - .48f), new Vector2(.48f,.65f), new Color(.87f,.80f,.65f), 3);
            Tile("Market sign", new Vector2(p.x, top + .52f), new Vector2(4.4f,.52f), new Color(.54f,.18f,.13f), DeadSeasonArt.DepthOrder(top - .14f) + 1);
            Label("ПРОДУКТЫ", new Vector2(p.x, top + .52f), new Color(1f,.93f,.74f), .14f);
        }
        else
            Label(BuildingName(name),new Vector2(p.x,top+1.25f),new Color(.83f,.82f,.68f),.12f);
    }

    void CreateBuildingFacade(string name, Rect bounds, float wingWidth, int style)
    {
        float centerX = bounds.center.x;
        float back = bounds.yMax;
        float front = bounds.yMin;
        Color cap = style == 0 ? new Color(.64f,.49f,.38f) : new Color(.59f,.63f,.56f);
        Color side = style == 0 ? new Color(.37f,.27f,.22f) : new Color(.31f,.36f,.33f);

        Tile(name + " back wall shadow", new Vector2(centerX, back - .31f),
            new Vector2(bounds.width, .42f), new Color(.06f,.07f,.06f,.30f), -9);
        Tile(name + " side wall shadow", new Vector2(bounds.xMin + .35f, bounds.center.y),
            new Vector2(.45f, bounds.height), new Color(.06f,.07f,.06f,.23f), -9);

        Tile(name + " left wall face", new Vector2(bounds.xMin + .08f, bounds.center.y),
            new Vector2(.32f, bounds.height), side, 5);
        Tile(name + " right wall face", new Vector2(bounds.xMax - .08f, bounds.center.y),
            new Vector2(.32f, bounds.height), side, 5);
        Tile(name + " left coping", new Vector2(bounds.xMin - .09f, bounds.center.y),
            new Vector2(.20f, bounds.height), cap, 6);
        Tile(name + " right coping", new Vector2(bounds.xMax + .09f, bounds.center.y),
            new Vector2(.20f, bounds.height), cap, 6);

        float backBase = back - .14f;
        Prop(name + " rear facade", new Vector2(centerX, backBase),
            DeadSeasonArt.Facade(bounds.width + .35f, 1.2f, style, name != "MARKET"),
            DeadSeasonArt.DepthOrder(backBase), 0f);

        // Lower front sections keep the doorway and the cutaway interior visible.
        float frontBase = front - .14f;
        Sprite frontWall = DeadSeasonArt.Facade(wingWidth, .46f, style, false);
        int frontOrder = DeadSeasonArt.DepthOrder(frontBase);
        Prop(name + " front facade", new Vector2(bounds.xMin + wingWidth / 2f, frontBase), frontWall, frontOrder, 0f);
        Prop(name + " front facade", new Vector2(bounds.xMax - wingWidth / 2f, frontBase), frontWall, frontOrder, 0f);
    }

    string BuildingName(string name)
    {
        switch (name)
        {
            case "SAFE HOUSE": return "УКРЫТИЕ";
            case "RESIDENCE": return "ЖИЛОЙ ДОМ";
            case "MARKET": return "МАГАЗИН";
            case "PHARMACY": return "АПТЕКА";
            case "GARAGE": return "ГАРАЖ";
            case "HOUSE": return "ДОМ";
            case "MOTEL": return "МОТЕЛЬ";
            case "WORKSHOP": return "МАСТЕРСКАЯ";
            case "CLINIC": return "КЛИНИКА";
            case "APARTMENTS": return "КВАРТИРЫ";
            case "CAFE": return "КАФЕ";
            case "STORE": return "ЛАВКА";
            case "WAREHOUSE": return "СКЛАД";
            case "CABIN": return "ДОМИК";
            case "SHELTER": return "ПРИЮТ";
            case "HOMESTEAD": return "УСАДЬБА";
            case "OFFICE": return "ОФИС";
            default: return "ЗДАНИЕ";
        }
    }

    void CreateWall(string objectName, Vector2 position, Vector2 size)
    {
        GameObject wall = new GameObject(objectName);
        wall.transform.position = position;
        wall.transform.localScale = size;
        SpriteRenderer renderer = wall.AddComponent<SpriteRenderer>();
        renderer.sprite = GetSquareSprite();
        renderer.color = new Color(0.26f, 0.29f, 0.31f);
        renderer.sortingOrder = 1;
        wall.AddComponent<BoxCollider2D>();
    }

    void CreatePickup(ItemType item, Vector2 position)
    {
        GameObject pickupObject = new GameObject(item.ToString());
        pickupObject.transform.position = position;
        SpriteRenderer renderer = pickupObject.AddComponent<SpriteRenderer>();
        renderer.sprite = DeadSeasonArt.Item(item);
        renderer.color = Color.white;
        renderer.sortingOrder = DeadSeasonArt.DepthOrder(position.y);
        pickupObject.transform.localScale = Vector3.one;
        CircleCollider2D collider = pickupObject.AddComponent<CircleCollider2D>();
        collider.isTrigger = true;
        pickupObject.AddComponent<ItemPickup>().Initialize(item);
        Label(GameText.Item(item), position + Vector2.up * .65f, new Color(.95f,.86f,.61f), .10f).transform.SetParent(pickupObject.transform, true);
    }

    void CreateContainer(Vector2 position, params ItemType[] items)
    {
        GameObject containerObject = new GameObject("Supply container");
        containerObject.transform.position = position;
        SpriteRenderer renderer = containerObject.AddComponent<SpriteRenderer>();
        renderer.sprite = DeadSeasonArt.Crate();
        renderer.color = Color.white;
        renderer.sortingOrder = DeadSeasonArt.DepthOrder(position.y);
        containerObject.transform.localScale = Vector3.one;
        BoxCollider2D collider = containerObject.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        containerObject.AddComponent<LootContainer>().Initialize(items);
    }

    public ZombieController SpawnZombie(ZombieLevel level, Vector2 position)
    {
        GameObject zombieObject = new GameObject(level + " zombie");
        zombieObject.transform.position = position;
        zombieObject.transform.localScale = level == ZombieLevel.Boss ? Vector3.one * 1.35f : Vector3.one;
        Rigidbody2D zombieBody = zombieObject.AddComponent<Rigidbody2D>();
        zombieBody.gravityScale = 0f;
        zombieBody.freezeRotation = true;
        CircleCollider2D zombieCollider = zombieObject.AddComponent<CircleCollider2D>();
        zombieCollider.radius = 0.34f;
        zombieCollider.sharedMaterial = characterMaterial;
        ZombieController zombie = zombieObject.AddComponent<ZombieController>();
        zombie.Initialize(level, player);
        return zombie;
    }

    void CreateEvacuation(Vector2 position)
    {
        Tile("Evacuation landing pad", position, new Vector2(6f, 6f), new Color(.19f,.22f,.20f), -12);
        Color stripe = new Color(.79f,.69f,.39f);
        Tile("Landing pad border", position + new Vector2(0, 2.7f), new Vector2(5.5f, .16f), stripe, -11);
        Tile("Landing pad border", position + new Vector2(0, -2.7f), new Vector2(5.5f, .16f), stripe, -11);
        Tile("Landing pad border", position + new Vector2(-2.7f, 0), new Vector2(.16f, 5.5f), stripe, -11);
        Tile("Landing pad border", position + new Vector2(2.7f, 0), new Vector2(.16f, 5.5f), stripe, -11);
        Color marking = new Color(.83f,.84f,.72f);
        Tile("Landing H", position + new Vector2(-.75f, 0), new Vector2(.35f, 2.4f), marking, -10);
        Tile("Landing H", position + new Vector2(.75f, 0), new Vector2(.35f, 2.4f), marking, -10);
        Tile("Landing H", position, new Vector2(1.5f, .35f), marking, -10);
        Prop("Evacuation supplies", position + new Vector2(-3.5f, 2.5f), DeadSeasonArt.Crate(), 4, 0);

        GameObject point = new GameObject("Evacuation point");
        point.transform.position = position;
        CircleCollider2D collider = point.AddComponent<CircleCollider2D>();
        collider.isTrigger = true;
        collider.radius = EvacuationRadius;
        point.AddComponent<EvacuationPoint>();
    }

    Sprite GetSquareSprite()
    {
        if (squareSprite != null)
            return squareSprite;

        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        squareSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        return squareSprite;
    }

    Color ItemColor(ItemType item)
    {
        switch (item)
        {
            case ItemType.Food: return new Color(0.92f, 0.64f, 0.17f);
            case ItemType.Water: return new Color(0.16f, 0.61f, 0.95f);
            case ItemType.Medkit: return new Color(0.94f, 0.2f, 0.2f);
            case ItemType.Cigarettes: return new Color(0.82f, 0.82f, 0.75f);
            case ItemType.Alcohol: return new Color(0.65f, 0.28f, 0.08f);
            case ItemType.Bible: return new Color(.82f, .70f, .26f);
            case ItemType.Bat: return new Color(0.45f, 0.2f, 0.08f);
            case ItemType.Pistol: return new Color(0.25f, 0.25f, 0.25f);
            default: return new Color(0.95f, 0.82f, 0.2f);
        }
    }

    public void TryInteract(PlayerController target)
    {
        Collider2D[] nearby = Physics2D.OverlapCircleAll(target.Position, 1.25f);
        Collider2D closest = null;
        float closestDistance = float.MaxValue;
        foreach (Collider2D nearbyCollider in nearby)
        {
            bool pickup = nearbyCollider.GetComponent<ItemPickup>() != null;
            LootContainer container = nearbyCollider.GetComponent<LootContainer>();
            if (!pickup && (container == null || !container.HasItems)) continue;
            float distance = ((Vector2)nearbyCollider.transform.position - target.Position).sqrMagnitude;
            if (distance < closestDistance) { closest = nearbyCollider; closestDistance = distance; }
        }
        if (closest != null)
        {
            if (closest.TryGetComponent(out ItemPickup pickup)) pickup.TryCollect(target);
            else if (closest.TryGetComponent(out LootContainer container)) container.Open(target);
            return;
        }
        ShowMessage("Рядом нет предметов.");
    }

    public void AlertZombies(Vector2 source, float radius)
    {
        foreach (ZombieController zombie in FindObjectsByType<ZombieController>())
            zombie.HearNoise(source, radius);
    }

    public void AlertAllZombies(Vector2 source, float duration)
    {
        foreach (ZombieController zombie in FindObjectsByType<ZombieController>())
            if (Vector2.Distance(zombie.transform.position, source) <= 8f)
                zombie.ForceAlert(source, duration);
    }

    public void CollectRadio()
    {
        hasRadio = true;
        Sound.Play(SoundCue.Radio);
        ShowMessage("Рация найдена! Доберитесь до площадки эвакуации.");
    }

    public bool IsPlayerOnEvacuationPad()
    {
        return player != null && (player.Position - evacuationPosition).sqrMagnitude <= EvacuationRadius * EvacuationRadius;
    }

    public void TryStartEvacuation()
    {
        if (gameEnded || evacuationStarted) return;
        if (!hasRadio)
        {
            ShowMessage("Для вызова вертолёта найдите рацию в одном из зданий.");
            return;
        }
        if (!IsPlayerOnEvacuationPad()) return;
        evacuationStarted = true;
        evacuationRemaining = 40f;
        Sound.Play(SoundCue.Evacuation);
        ShowMessage("Вертолёт вызван! Оставайтесь на площадке 40 секунд.");
    }

    public void EndGame(bool didWin)
    {
        if (gameEnded)
            return;

        gameEnded = true;
        victory = didWin;
        Sound.Finish(didWin);
        ShowMessage(didWin ? "ЭВАКУАЦИЯ УСПЕШНА" : "ВЫ ПОГИБЛИ");
    }

    public void ShowMessage(string text)
    {
        message = text;
        messageUntil = Time.time + 3f;
    }

    void OnGUI()
    {
        if (!initialized || player == null)
            return;

        DrawPanel();
        DrawInventory();
        DrawMinimap();
        DrawControls();
        string objective = evacuationStarted
            ? (IsPlayerOnEvacuationPad() ? "ВЕРТОЛЁТ ЧЕРЕЗ: " : "ВЕРНИТЕСЬ — ОТСЧЁТ УВЕЛИЧИВАЕТСЯ: ") + Mathf.CeilToInt(evacuationRemaining) + " СЕК."
            : hasRadio ? "РАЦИЯ НАЙДЕНА — ДОБЕРИТЕСЬ ДО ЭВАКУАЦИИ" : "ЦЕЛЬ: НАЙДИТЕ РАЦИЮ В ОДНОМ ИЗ ЗДАНИЙ";
        GUI.Box(new Rect(Screen.width * .5f - 220f, 55f, 440f, 28f), objective);
        if (Time.time < messageUntil)
            GUI.Box(new Rect(Screen.width * .5f - 240f, 18f, 480f, 32f), message);
        if (gameEnded)
            GUI.Box(new Rect(Screen.width * .5f - 180f, Screen.height * .5f - 55f, 360f, 110f), (victory ? "ЭВАКУАЦИЯ УСПЕШНА" : "ВЫ ПОГИБЛИ") + "\n\nНажмите R, чтобы начать заново");
    }

    void DrawPanel()
    {
        float panelHeight = player.Moral01 < .3f ? 337f : 291f;
        Fill(new Rect(16,16,260,panelHeight), new Color(.055f,.075f,.07f,.94f));
        Fill(new Rect(16,16,4,panelHeight), new Color(.67f,.48f,.29f));
        GUI.Label(new Rect(31,31,230,22), "СОСТОЯНИЕ ПЕРСОНАЖА", HudStyle(13, new Color(.91f,.88f,.76f), true));
        Color chanceColor = player.Physical01 <= SurvivalRules.DesperateHealthThreshold
            ? new Color(.95f,.61f,.42f) : new Color(.72f,.74f,.66f);
        GUI.Label(new Rect(31,49,225,16), $"ОТЧАЯННЫЙ  {Mathf.RoundToInt(player.DesperateChance * 100f)}%", HudStyle(9, chanceColor));
        DrawBar(new Rect(32,84,225,8), player.Physical01, new Color(.80f,.30f,.25f), "ЗДОРОВЬЕ", player.PhysicalHealth, player.maxPhysicalHealth);
        if (player.Injury != InjuryType.None)
        {
            Fill(new Rect(145, 66, 23, 16), new Color(.65f,.25f,.20f));
            GUI.Label(new Rect(149, 65, 20, 18), player.Injury == InjuryType.ArmFracture ? "Р" : "Н", HudStyle(11, Color.white, true));
        }
        DrawBar(new Rect(32,119,225,8), player.Moral01, new Color(.60f,.44f,.68f), "МОРАЛЬ", player.MoralHealth, player.maxMoralHealth);
        DrawBar(new Rect(32,154,225,8), player.Fatigue01, new Color(.76f,.65f,.33f), "ВЫНОСЛИВОСТЬ", player.Fatigue, player.maxFatigue);
        DrawBar(new Rect(32,189,225,8), player.Hunger01, new Color(.80f,.55f,.32f), "СЫТОСТЬ", player.Hunger, player.maxHunger);
        DrawBar(new Rect(32,224,225,8), player.Thirst01, new Color(.34f,.65f,.70f), "ВОДА", player.Thirst, player.maxThirst);
        GUI.Label(new Rect(31,235,225,18), GameText.Injury(player.Injury).ToUpperInvariant(), HudStyle(10, new Color(.85f,.66f,.49f)));
        if (player.IsHealing)
        {
            GUI.Label(new Rect(31, 256, 225, 18), "ЛЕЧЕНИЕ", HudStyle(10, new Color(.88f,.87f,.76f), true));
            Fill(new Rect(32, 278, 225, 7), new Color(.18f,.22f,.20f));
            Fill(new Rect(32, 278, 225 * player.HealingProgress, 7), new Color(.65f,.76f,.54f));
        }
        else if (player.IsResting)
            GUI.Label(new Rect(31, 256, 225, 20), "ОТДЫХ — ВЫНОСЛИВОСТЬ +", HudStyle(10, new Color(.76f,.74f,.52f), true));
        if (player.Moral01 < .3f)
        {
            GUI.Label(new Rect(31, 298, 225, 18), "НИЗКАЯ МОРАЛЬ: ЛЕЧЕНИЕ СЛАБЕЕ", HudStyle(10, new Color(.95f,.55f,.40f), true));
            GUI.Label(new Rect(31, 315, 225, 30), "РАЗБРОС ↑  ·  ПЕРЕЗАРЯДКА МЕДЛЕННЕЕ", HudStyle(9, new Color(.95f,.70f,.52f)));
        }
    }

    GUIStyle HudStyle(int size, Color color, bool bold = false)
    {
        var style = new GUIStyle(GUI.skin.label); style.fontSize = size; style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal; style.normal.textColor = color; return style;
    }
    void Fill(Rect rect, Color color)
    {
        Color old = GUI.color; GUI.color = color; GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = old;
    }
    void DrawBar(Rect rect, float value, Color color, string label, float current, float maximum)
    {
        GUI.Label(new Rect(rect.x, rect.y-17, 130, 18), label, HudStyle(10, new Color(.77f,.80f,.72f), true));
        GUI.Label(new Rect(rect.x+176, rect.y-17, 55, 18), Mathf.CeilToInt(current).ToString(), HudStyle(10, new Color(.85f,.85f,.78f)));
        Fill(rect, new Color(.18f,.22f,.20f));
        Fill(new Rect(rect.x,rect.y,rect.width*Mathf.Clamp01(value),rect.height), color);
    }

    void DrawMinimap()
    {
        Rect panel = new Rect(Screen.width - (MinimapSize + 40), 16, MinimapSize + 24, MinimapSize + 54);
        Fill(panel, new Color(.055f,.075f,.07f,.94f));
        Fill(new Rect(panel.x + 12, panel.y + 25, MinimapSize, 1), new Color(.38f,.39f,.31f));
        GUI.Label(new Rect(panel.x + 12, panel.y + 5, MinimapSize, 20), "ГОРОД", HudStyle(11, new Color(.88f,.87f,.76f), true));
        Rect map = new Rect(panel.x + 12, panel.y + 30, MinimapSize, MinimapSize);
        if (Event.current.type == EventType.Repaint)
        {
            UpdateMinimap();
            GUI.DrawTexture(map, minimapTexture);
        }
        Vector2 toEvacuation = evacuationPosition - player.Position;
        string direction = (toEvacuation.y > 3f ? "↑" : toEvacuation.y < -3f ? "↓" : "") +
                           (toEvacuation.x > 3f ? "→" : toEvacuation.x < -3f ? "←" : "");
        GUI.Label(new Rect(panel.x + 12, map.yMax + 3, MinimapSize, 18), "ЭВАКУАЦИЯ  " + direction, HudStyle(10, new Color(.55f,.85f,.80f)));
    }

    void UpdateMinimap()
    {
        if (minimapTexture == null)
        {
            minimapTexture = new Texture2D(MinimapSize, MinimapSize, TextureFormat.RGBA32, false);
            minimapTexture.filterMode = FilterMode.Bilinear;
            minimapTexture.wrapMode = TextureWrapMode.Clamp;
            minimapPixels = new Color32[MinimapSize * MinimapSize];
        }

        Vector2 center = player.Position;
        if (minimapReady && center == minimapCenter)
            return;
        minimapCenter = center;
        minimapReady = true;

        Color32 transparent = new Color32(0, 0, 0, 0);
        Color32 ground = new Color(.18f,.23f,.19f);
        Color32 outsideWorld = new Color(.09f,.12f,.10f);
        Color32 buildingColor = new Color(.52f,.51f,.43f);
        Color32 rim = new Color(.67f,.57f,.40f);
        Color32 innerRim = new Color(.28f,.32f,.26f);
        Color32 markerOutline = new Color(.10f,.13f,.11f);
        Color32 marker = new Color(1f,.79f,.35f);
        float radius = MinimapSize * .5f;
        float worldPerPixel = MinimapWorldRadius * 2f / MinimapSize;
        for (int y = 0; y < MinimapSize; y++)
        {
            for (int x = 0; x < MinimapSize; x++)
            {
                float dx = x + .5f - radius;
                float dy = y + .5f - radius;
                int index = y * MinimapSize + x;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                if (distance >= radius)
                {
                    minimapPixels[index] = transparent;
                    continue;
                }
                if (distance >= radius - 2f)
                {
                    Color32 edge = rim;
                    edge.a = (byte)(255f * Mathf.Clamp01(radius - distance));
                    minimapPixels[index] = edge;
                    continue;
                }
                if (distance >= radius - 3f)
                {
                    minimapPixels[index] = innerRim;
                    continue;
                }
                if (distance < 5f)
                {
                    minimapPixels[index] = distance < 3f ? marker : markerOutline;
                    continue;
                }

                Vector2 world = center + new Vector2(dx, dy) * worldPerPixel;
                Color32 color = Mathf.Abs(world.x) <= MapHalfWidth && Mathf.Abs(world.y) <= MapHalfHeight ? ground : outsideWorld;
                foreach (Rect building in mapBuildings)
                {
                    if (building.Contains(world)) { color = buildingColor; break; }
                }
                if ((world - evacuationPosition).sqrMagnitude < 1.2f)
                    color = new Color(.3f, .9f, .85f);
                minimapPixels[index] = color;
            }
        }
        minimapTexture.SetPixels32(minimapPixels);
        minimapTexture.Apply(false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (minimapTexture != null)
            Destroy(minimapTexture);
        if (characterMaterial != null)
            Destroy(characterMaterial);
        foreach (Sprite icon in inventoryIcons.Values)
        {
            if (icon != null)
            {
                Destroy(icon.texture);
                Destroy(icon);
            }
        }
    }

    void DrawInventory()
    {
        const float slotSize = 64f;
        float startX = Screen.width * 0.5f - PlayerController.InventoryCapacity * slotSize * 0.5f;
        float y = Screen.height - 95f;
        GUI.Box(new Rect(startX - 8f, y - 26f, PlayerController.InventoryCapacity * slotSize + 16f, 95f), "Инвентарь · выбор клавишами 1–8");
        for (int i = 0; i < PlayerController.InventoryCapacity; i++)
        {
            Rect slot = new Rect(startX + i * slotSize, y, 56f, 59f);
            if (i == player.EquippedSlot && i < player.Inventory.Count)
                Fill(new Rect(slot.x - 2f, slot.y - 2f, slot.width + 4f, slot.height + 4f), new Color(.67f,.48f,.29f));
            GUI.Box(slot, GUIContent.none);
            GUI.Label(new Rect(slot.x + 3f, slot.y + 1f, 16f, 16f), (i + 1).ToString(), HudStyle(9, new Color(.85f,.85f,.78f)));
            if (i < player.Inventory.Count)
            {
                ItemType item = player.Inventory[i];
                if (!inventoryIcons.TryGetValue(item, out Sprite icon))
                {
                    icon = DeadSeasonArt.Item(item);
                    inventoryIcons.Add(item, icon);
                }
                GUI.DrawTexture(new Rect(slot.x + 14f, slot.y + 4f, 30f, 30f), icon.texture, ScaleMode.ScaleToFit, true);
                GUI.Label(new Rect(slot.x + 2f, slot.y + 38f, 54f, 18f), ShortName(item), HudStyle(9, new Color(.90f,.90f,.83f)));
            }
        }
        GUI.Label(new Rect(startX, y + 64f, 450f, 20f), "Выбрано: " + (player.EquippedItem.HasValue ? GameText.Item(player.EquippedItem.Value) : "ничего") + "   Патронов: " + player.LoadedAmmo + "   Запас патронов:" + player.ReserveAmmo);
    }

    string ShortName(ItemType item)
    {
        switch (item)
        {
            case ItemType.Cigarettes: return "Сигар.";
            case ItemType.Medkit: return "Аптечка";
            case ItemType.Pistol: return "Пистолет";
            case ItemType.Alcohol: return "Алкоголь";
            case ItemType.Ammo: return "Патроны";
            default: return GameText.Item(item);
        }
    }

    void DrawControls()
    {
        float top = Screen.height - 231f;
        Fill(new Rect(Screen.width - 250f, top, 234f, 215f), new Color(.055f,.075f,.07f,.94f));
        GUI.Label(new Rect(Screen.width - 238f, top + 8f, 216f, 20f), "УПРАВЛЕНИЕ", HudStyle(11, new Color(.88f,.87f,.76f), true));
        GUI.Label(new Rect(Screen.width - 238f, top + 31f, 216f, 20f), "WASD / стрелки — движение", HudStyle(11, new Color(.88f,.88f,.80f)));
        GUI.Label(new Rect(Screen.width - 238f, top + 51f, 216f, 20f), "Shift — бег    Пробел — уклонение", HudStyle(10, new Color(.88f,.88f,.80f)));
        GUI.Label(new Rect(Screen.width - 238f, top + 71f, 216f, 20f), "E — искать    Q — использовать", HudStyle(10, new Color(.88f,.88f,.80f)));
        GUI.Label(new Rect(Screen.width - 238f, top + 91f, 216f, 20f), "1–8 — выбор предмета", HudStyle(11, new Color(.88f,.88f,.80f)));
        GUI.Label(new Rect(Screen.width - 238f, top + 111f, 216f, 20f), "ЛКМ — атака    R — перезарядка", HudStyle(10, new Color(.88f,.88f,.80f)));
        GUI.Label(new Rect(Screen.width - 238f, top + 131f, 216f, 20f), "H — лечение    C — отдых", HudStyle(10, new Color(.88f,.88f,.80f)));
        GUI.Label(new Rect(Screen.width - 238f, top + 151f, 216f, 20f), "J — лечение перелома (2 аптечки)", HudStyle(10, new Color(.88f,.88f,.80f)));
        GUI.Label(new Rect(Screen.width - 238f, top + 175f, 216f, 30f), "Атака в направлении движения", HudStyle(10, new Color(.60f,.66f,.59f)));
    }
}
