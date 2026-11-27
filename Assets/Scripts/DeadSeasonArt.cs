using UnityEngine;

// Self-contained pixel art: all artwork is generated locally, without external assets.
public static class DeadSeasonArt
{
    static Sprite pixel;
    public static Sprite Pixel
    {
        get
        {
            if (pixel == null) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, Color.white); t.Apply(); pixel = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1); }
            return pixel;
        }
    }
    static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out Color c); return c; }
    static void Rect(Texture2D t, int x, int y, int w, int h, string hex)
    {
        Color c = C(hex);
        for (int ix = Mathf.Max(0,x); ix < Mathf.Min(t.width,x+w); ix++)
            for (int iy = Mathf.Max(0,y); iy < Mathf.Min(t.height,y+h); iy++) t.SetPixel(ix, iy, c);
    }
    static void Oval(Texture2D t, int x, int y, int w, int h, string hex)
    {
        Color c = C(hex);
        for (int ix = 0; ix < w; ix++) for (int iy = 0; iy < h; iy++)
        { float dx = (ix + .5f - w / 2f) / (w / 2f), dy = (iy + .5f - h / 2f) / (h / 2f); if (dx*dx+dy*dy <= 1f && x+ix >= 0 && y+iy >= 0 && x+ix < t.width && y+iy < t.height) t.SetPixel(x+ix,y+iy,c); }
    }
    static Texture2D Canvas(int w, int h)
    {
        var t = new Texture2D(w,h,TextureFormat.RGBA32,false); t.filterMode = FilterMode.Point;
        t.SetPixels(new Color[w*h]); return t;
    }
    static Sprite Finish(Texture2D t, float ppu = 32f) { t.Apply(); return Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),ppu); }
    public const int OverlayOrder = 2000;
    static readonly Sprite[,,] people = new Sprite[6, 5, 3];

    public static int DepthOrder(float groundY) => 1000 - Mathf.RoundToInt(groundY * 16f);

    public static SpriteRenderer CreatePerson(Transform owner)
    {
        var visual = new GameObject("Character sprite");
        visual.transform.SetParent(owner, false);
        return visual.AddComponent<SpriteRenderer>();
    }

    public static void DrawPerson(SpriteRenderer renderer, float angle, bool walking, ZombieLevel? zombie = null)
    {
        // North is +Y. Select an upright sprite instead of rotating the artwork with the body.
        int heading = Mathf.RoundToInt(Mathf.Repeat(angle, 360f) / 45f) % 8;
        int frame = walking ? 1 + Mathf.FloorToInt(Time.time * 8f) % 2 : 0;
        int variant = zombie.HasValue ? (int)zombie.Value : 0;
        int direction = Mathf.Min(heading, 8 - heading);
        Sprite sprite = people[variant, direction, frame];
        if (sprite == null)
        {
            sprite = BuildPerson(variant, direction, frame);
            people[variant, direction, frame] = sprite;
        }

        renderer.transform.rotation = Quaternion.identity;
        renderer.sprite = sprite;
        renderer.flipX = heading > 4;
        renderer.sortingOrder = DepthOrder(renderer.transform.position.y);
    }

    static Sprite BuildPerson(int variant, int direction, int frame)
    {
        bool zombie = variant > 0;
        bool back = direction < 2;
        bool profile = direction == 2;
        int turn = direction == 0 || direction == 4 ? 0 : -1;
        bool straightHero = !zombie && turn == 0;
        int stride = frame == 1 ? -1 : frame == 2 ? 1 : 0;
        int closeFoot = 15 + stride * 3;
        int farFoot = 20 - stride * 3;
        int torsoX = zombie ? 16 + turn : 17 + turn;
        int headX = torsoX + turn * (zombie ? 4 : 1);
        int headY = zombie ? 29 : 34;

        string coat = variant == 5 ? "914e46" : variant == 4 ? "746384" :
            variant == 3 ? "846d47" : zombie ? "676d57" : "557e7c";
        string skin = zombie ? "a1b084" : "d5ab82";
        string skinShade = zombie ? "6f7d59" : "ab7b5d";
        const string outline = "232925";
        const string boots = "333b37";
        const string trousers = "454d4e";
        var t = Canvas(34, zombie ? 43 : 46);

        Oval(t, 5, 1, 24, 8, "161c1a88");
        Stroke(t, torsoX + 3, 18, farFoot, 7 + stride * 2, 7, outline);
        Stroke(t, torsoX + 3, 17, farFoot, 8 + stride * 2, 4, boots);
        Oval(t, farFoot - 3 + turn, 4 + stride * 2, 7, 5, outline);

        int armSpread = profile ? 7 - stride : 8;
        int reach = zombie ? (turn == 0 ? 5 : -8) : armSpread;
        int handY = zombie ? 22 : profile ? 15 : 16;
        if (!straightHero)
        {
            Stroke(t, torsoX + 5, 25, torsoX + reach, handY - stride, 6, outline);
            Stroke(t, torsoX + 5, 25, torsoX + reach, handY - stride, 4, coat);
            Oval(t, torsoX + reach - 2, handY - stride - 2, 4, 4, skinShade);
        }

        Stroke(t, torsoX - 3, 17, closeFoot, 7 - stride * 2, 7, outline);
        Stroke(t, torsoX - 3, 17, closeFoot, 8 - stride * 2, 4, trousers);
        Oval(t, closeFoot - 4 + turn, 3 - stride * 2, 8, 5, outline);
        Rect(t, closeFoot - 2 + turn, 5 - stride * 2, 5, 1, boots);

        int bodyWidth = profile ? 11 : 15;
        int bodyLeft = torsoX - bodyWidth / 2;
        if (zombie)
        {
            Oval(t, bodyLeft - 1, 14, bodyWidth + 2, 16, outline);
            Oval(t, bodyLeft, 16, bodyWidth, 13, coat);
        }
        else
        {
            Stroke(t, torsoX, 19, torsoX, 26, bodyWidth, outline);
            Stroke(t, torsoX, 19, torsoX, 26, bodyWidth - 3, coat);
            Rect(t, headX - 2, 29, 4, 4, skinShade);
        }
        Rect(t, torsoX - 4, 16, 8, 2, boots);
        if (back)
        {
            int packWidth = zombie ? 8 : 6;
            Rect(t, torsoX - packWidth / 2, 19, packWidth, 9, outline);
            Rect(t, torsoX - packWidth / 2 + 1, 21, packWidth - 2, 6, zombie ? "77765c" : "777057");
            Rect(t, torsoX - packWidth / 2 + 2, 24, packWidth - 4, 2, zombie ? "939078" : "97896b");
        }
        else
        {
            Rect(t, torsoX + turn, 18, 1, 9, outline);
            Rect(t, torsoX - 5, 23, 4, 1, zombie ? "6a4038" : "abd1c0");
            if (zombie) Rect(t, torsoX + 2, 19, 2, 5, "69423d");
        }

        int nearReach = zombie ? (turn < 0 ? 10 : 6) : armSpread;
        int nearHandX = torsoX - nearReach;
        int nearHandY = (zombie ? 21 : 15) + stride;
        if (straightHero)
        {
            DrawHeroArm(t, torsoX - 5, torsoX - armSpread, handY + stride, coat, outline, skin);
            DrawHeroArm(t, torsoX + 5, torsoX + armSpread, handY - stride, coat, outline, skin);
        }
        else
        {
            Stroke(t, torsoX - 5, 26, nearHandX, nearHandY, 6, outline);
            Stroke(t, torsoX - 5, 26, nearHandX, nearHandY + 1, 4, coat);
            Oval(t, nearHandX - 2, nearHandY - 2, 5, 5, skin);
        }

        Oval(t, headX - 6, headY - 4, 12, 13, outline);
        Oval(t, headX - 5, headY - 3, 10, 11, skinShade);
        Oval(t, headX - 5, headY - 1, 8, 8, skin);
        Oval(t, headX - 5, headY + (back ? 0 : 4), 10, back ? 8 : 4, zombie ? "4f5946" : "5f493c");
        if (!back)
        {
            Rect(t, headX - 4, headY + 2, 2, 1, zombie ? "e7c48a" : outline);
            if (!profile) Rect(t, headX + 1, headY + 2, 2, 1, zombie ? "e7c48a" : outline);
            Rect(t, headX - (profile ? 4 : 2), headY - 1, zombie ? 4 : 2, 1, "644941");
        }

        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, 5f / t.height), 28f);
    }

    static void DrawHeroArm(Texture2D texture, int shoulderX, int handX, int handY, string coat, string outline, string skin)
    {
        Stroke(texture, shoulderX, 26, handX, handY, 6, outline);
        Stroke(texture, shoulderX, 26, handX, handY + 1, 4, coat);
        Oval(texture, handX - 2, handY - 2, 4, 4, skin);
    }

    static void Stroke(Texture2D t, int fromX, int fromY, int toX, int toY, int width, string color)
    {
        int steps = Mathf.Max(Mathf.Abs(toX - fromX), Mathf.Abs(toY - fromY), 1);
        for (int i = 0; i <= steps; i++)
        {
            float progress = (float)i / steps;
            int x = Mathf.RoundToInt(Mathf.Lerp(fromX, toX, progress));
            int y = Mathf.RoundToInt(Mathf.Lerp(fromY, toY, progress));
            Oval(t, x - width / 2, y - width / 2, width, width, color);
        }
    }

    public static Sprite Facade(float width, float height, int style, bool windows)
    {
        const int pixelsPerUnit = 24;
        var t = Canvas(Mathf.RoundToInt(width * pixelsPerUnit), Mathf.RoundToInt(height * pixelsPerUnit));
        string brick = style == 0 ? "8a6450" : style == 1 ? "676f63" : "87968a";
        string brickLight = style == 0 ? "98725a" : style == 1 ? "768073" : "96a497";
        string trim = style == 0 ? "bb9576" : style == 1 ? "a6a08a" : "c3c4aa";

        Rect(t, 0, 0, t.width, t.height, brick);
        for (int y = 4; y < t.height - 4; y += 5)
        {
            Rect(t, 0, y, t.width, 1, brickLight);
            for (int x = (y % 2 == 0 ? 3 : 10); x < t.width; x += 14)
                Rect(t, x, y - 3, 1, 3, brickLight);
        }

        if (windows)
        {
            for (int i = 1; i <= 3; i++)
            {
                int x = t.width * i / 4 - 10;
                Rect(t, x, 6, 20, 14, "454744");
                Rect(t, x + 2, 8, 16, 10, "677d78");
                Rect(t, x + 2, 15, 16, 3, "90a6a1");
                Rect(t, x + 9, 8, 2, 10, "454744");
                Rect(t, x - 1, 5, 22, 2, trim);
            }
        }

        Rect(t, 0, 0, t.width, 3, "3d403b");
        Rect(t, 0, t.height - 5, t.width, 2, "4e524a");
        Rect(t, 0, t.height - 3, t.width, 3, trim);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, 0f), pixelsPerUnit);
    }

    public static Sprite Item(ItemType item)
    {
        var t = Canvas(24,24);
        Oval(t,2,1,20,6,"171c1dcc");
        switch(item)
        {
            case ItemType.Food: Rect(t,5,5,14,14,"a76535"); Rect(t,7,9,10,6,"d7b76a"); Rect(t,7,18,10,2,"d1c6a0"); break;
            case ItemType.Water: Rect(t,8,4,8,14,"5ba1a7"); Rect(t,9,18,6,3,"b6d2cb"); Rect(t,9,8,6,5,"a5c7bf"); break;
            case ItemType.Medkit: Rect(t,3,5,18,13,"d8d4bc"); Rect(t,9,7,5,9,"bd534c"); Rect(t,7,9,9,5,"bd534c"); Rect(t,8,18,8,2,"868c7b"); break;
            case ItemType.Bible: Rect(t,5,4,14,16,"694c3c"); Rect(t,11,7,2,10,"d7bd7e"); Rect(t,8,12,8,2,"d7bd7e"); break;
            case ItemType.Bat: Rect(t,10,3,4,15,"a87548"); Rect(t,9,14,6,7,"c49a65"); break;
            case ItemType.Pistol: Rect(t,4,12,16,5,"a4aaa0"); Rect(t,7,5,5,9,"454d49"); break;
            case ItemType.Ammo: Rect(t,4,6,16,11,"777a50"); Rect(t,6,13,12,3,"d9b85f"); break;
            case ItemType.Cigarettes: Rect(t,6,5,12,14,"d7d1b7"); Rect(t,6,15,12,4,"ae5148"); break;
            case ItemType.Radio: Rect(t,5,4,14,15,"303d3a"); Rect(t,7,7,10,7,"6d8275"); Rect(t,8,9,8,1,"c1cda7"); Rect(t,15,18,2,5,"aab8a8"); Rect(t,7,16,2,2,"d9ad58"); break;
            default: Rect(t,8,4,8,14,"8b5a38"); Rect(t,10,18,4,3,"d5bf8b"); Rect(t,9,8,6,5,"d0bc88"); break;
        }
        return Finish(t,32);
    }
    public static Sprite LandingMarker()
    {
        const int size = 80;
        var t = Canvas(size, size);
        Color color = Color.white;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + .5f - size / 2f;
                float dy = y + .5f - size / 2f;
                float distanceSquared = dx * dx + dy * dy;
                if (distanceSquared < 36f * 36f || distanceSquared > 39f * 39f) continue;
                int segment = Mathf.FloorToInt((Mathf.Atan2(dy, dx) + Mathf.PI) * 12f / Mathf.PI);
                if (segment % 2 == 0) t.SetPixel(x, y, color);
            }
        }
        return Finish(t, 16f);
    }

    public static Sprite Crate()
    {
        var t=Canvas(32,24); Rect(t,2,2,28,19,"594537"); Rect(t,4,4,24,15,"9c7953"); Rect(t,5,6,22,2,"6d503b"); Rect(t,5,15,22,2,"6d503b"); Rect(t,8,4,2,15,"c2a073"); Rect(t,22,4,2,15,"c2a073"); return Finish(t);
    }
    public static Sprite Car(string color)
    {
        var t=Canvas(48,80); Oval(t,2,2,44,76,"161b1ccc"); Rect(t,2,13,6,15,"242b29"); Rect(t,40,13,6,15,"242b29"); Rect(t,2,55,6,15,"242b29"); Rect(t,40,55,6,15,"242b29");
        Rect(t,6,6,36,68,"303936"); Rect(t,8,8,32,64,color); Rect(t,10,25,28,35,"465a57"); Rect(t,12,29,24,24,"77918a"); Rect(t,10,45,28,3,"344842"); Rect(t,10,61,28,5,"a39c80"); Rect(t,10,10,7,3,"b45b4d"); Rect(t,31,10,7,3,"b45b4d"); return Finish(t);
    }
    public static Sprite Tree()
    {
        var t=Canvas(48,48); Oval(t,3,1,42,17,"171e1ac0"); Oval(t,4,7,40,36,"303e32"); Oval(t,7,12,34,30,"465744"); Oval(t,12,19,20,19,"60705a"); Oval(t,27,15,11,12,"53664d"); return Finish(t);
    }
}
