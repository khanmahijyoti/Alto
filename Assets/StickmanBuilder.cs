using UnityEngine;

public class StickmanBuilder : MonoBehaviour
{
    [Header("Colors")]
    public Color suitColor = Color.black;
    public Color hairColor = new Color(0.9f, 0.9f, 0.9f);
    public Color boardColor = new Color(0.8f, 0.2f, 0.2f);

    void Start() => BuildCharacter();

    void BuildCharacter()
    {
        GameObject art = new GameObject("CharacterArt");
        art.transform.SetParent(transform);
        
        // LIFT THE WHOLE RIG UP slightly so the board sits at the bottom of your physics circle
        art.transform.localPosition = new Vector3(0f, 0.25f, 0f); 

        Sprite center = CreateColorBlock(new Vector2(0.5f, 0.5f));
        Sprite topPivot = CreateColorBlock(new Vector2(0.5f, 1f));
        Sprite bottomPivot = CreateColorBlock(new Vector2(0.5f, 0f));
        // --- BOARD ---
        // Move it DOWN to -0.75f so the feet actually rest on top of it
        CreatePart("Board", art.transform, center, boardColor,
            pos: new Vector2(0.1f, -0.75f), 
            scale: new Vector2(1.8f, 0.18f),
            order: 0);

        // --- TORSO ---
        // Much wider (0.35 vs 0.15), tall, leaning -12°
        GameObject torso = CreatePart("Torso", art.transform, center, suitColor,
            pos: new Vector2(0f, 0.55f),
            scale: new Vector2(0.35f, 0.75f),
            order: 2);
        torso.transform.localRotation = Quaternion.Euler(0, 0, -12f);

        // --- HEAD ---
        // Use a circle-approximating square with large scale, parented to art (not torso)
        // so its rotation is independent
        GameObject head = CreatePart("Head", art.transform, center, suitColor,
            pos: new Vector2(0.07f, 1.22f),
            scale: new Vector2(0.42f, 0.42f),
            order: 3);

        // --- HAIR ---
        CreatePart("Hair1", head.transform, bottomPivot, hairColor,
            pos: new Vector2(-0.05f, 0.15f), scale: new Vector2(0.12f, 0.8f), order: 4)
            .transform.localRotation = Quaternion.Euler(0, 0, 45f);

        CreatePart("Hair2", head.transform, bottomPivot, hairColor,
            pos: new Vector2(-0.15f, 0.05f), scale: new Vector2(0.09f, 0.6f), order: 4)
            .transform.localRotation = Quaternion.Euler(0, 0, 75f);

        CreatePart("Hair3", head.transform, bottomPivot, hairColor,
            pos: new Vector2(0.05f, 0.20f), scale: new Vector2(0.10f, 0.5f), order: 4)
            .transform.localRotation = Quaternion.Euler(0, 0, 20f);

        // --- SCARF ---
        // Hangs from the neck: just below the head, top-of-torso region
        GameObject scarfRoot = new GameObject("ScarfRoot");
        scarfRoot.transform.SetParent(art.transform);
        scarfRoot.transform.localPosition = new Vector3(0.04f, 0.92f, 0f);
        scarfRoot.transform.localRotation = Quaternion.Euler(0f, 0f, -30f); // initial angle: flies back

        ScarfAnimator scarf = scarfRoot.AddComponent<ScarfAnimator>();
        scarf.scarfColor    = new Color(0.85f, 0.1f, 0.1f); // red
        scarf.scarfColorAlt = new Color(0.95f, 0.95f, 0.95f); // white stripe
        scarf.striped       = true;
        scarf.Build();

        // --- ARMS (two-segment each: upper arm + forearm) ---

        // Back arm — upper
        GameObject backUpperArm = CreatePart("BackUpperArm", art.transform, topPivot, suitColor,
            pos: new Vector2(-0.05f, 0.9f), scale: new Vector2(0.13f, 0.42f), order: 1);
        backUpperArm.transform.localRotation = Quaternion.Euler(0, 0, -58f);
        // Back forearm (child of back upper arm's tip)
        GameObject backForearm = CreatePart("BackForearm", backUpperArm.transform, topPivot, suitColor,
            pos: new Vector2(0f, -1f), scale: new Vector2(1f, 0.85f), order: 1);
        backForearm.transform.localRotation = Quaternion.Euler(0, 0, 25f);

        // Front arm — upper
        GameObject frontUpperArm = CreatePart("FrontUpperArm", art.transform, topPivot, suitColor,
            pos: new Vector2(0.05f, 0.9f), scale: new Vector2(0.13f, 0.42f), order: 3);
        frontUpperArm.transform.localRotation = Quaternion.Euler(0, 0, 42f);
        // Front forearm
        GameObject frontForearm = CreatePart("FrontForearm", frontUpperArm.transform, topPivot, suitColor,
            pos: new Vector2(0f, -1f), scale: new Vector2(1f, 0.85f), order: 3);
        frontForearm.transform.localRotation = Quaternion.Euler(0, 0, -20f);

        // --- LEGS (two-segment: upper leg + shin) ---

        // Back leg — upper
        GameObject backUpperLeg = CreatePart("BackUpperLeg", art.transform, topPivot, suitColor,
            pos: new Vector2(-0.05f, 0.18f), scale: new Vector2(0.16f, 0.48f), order: 1);
        backUpperLeg.transform.localRotation = Quaternion.Euler(0, 0, -22f);
        // Back shin
        GameObject backShin = CreatePart("BackShin", backUpperLeg.transform, topPivot, suitColor,
            pos: new Vector2(0f, -1f), scale: new Vector2(1f, 0.9f), order: 1);
        backShin.transform.localRotation = Quaternion.Euler(0, 0, 35f); // bent knee

        // Front leg — upper
        GameObject frontUpperLeg = CreatePart("FrontUpperLeg", art.transform, topPivot, suitColor,
            pos: new Vector2(0.05f, 0.18f), scale: new Vector2(0.16f, 0.48f), order: 2);
        frontUpperLeg.transform.localRotation = Quaternion.Euler(0, 0, 18f);
        // Front shin
        GameObject frontShin = CreatePart("FrontShin", frontUpperLeg.transform, topPivot, suitColor,
            pos: new Vector2(0f, -1f), scale: new Vector2(1f, 0.9f), order: 2);
        frontShin.transform.localRotation = Quaternion.Euler(0, 0, -28f); // bent knee
    }

    Sprite CreateColorBlock(Vector2 pivot)
    {
        Texture2D tex = new Texture2D(10, 10);
        Color[] pixels = new Color[100];
        for (int i = 0; i < 100; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 10, 10), pivot, 10f);
    }

    // Renamed + added sortingOrder param
    GameObject CreatePart(string name, Transform parent, Sprite sprite,
                           Color color, Vector2 pos, Vector2 scale, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return go;
    }
}