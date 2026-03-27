using UnityEngine;

public class ScarfAnimator : MonoBehaviour
{
    [Header("Scarf Shape")]
    public int segmentCount = 8;
    public float segmentLength = 0.18f;
    public float segmentWidth = 0.09f;

    [Header("Wave Motion")]
    public float waveAmplitude = 0.4f;
    public float waveFrequency = 3.5f;
    public float waveSpeed = 4f;
    public float tailDroopAngle = -15f;

    [Header("Colors")]
    public Color scarfColor    = new Color(0.85f, 0.1f, 0.1f);
    public Color scarfColorAlt = new Color(0.95f, 0.95f, 0.95f);
    public bool striped = true;

    [HideInInspector] public float speedFactor = 1f;

    private Transform[] segments;
    private float timeOffset = 0f;
    private bool built = false;

    // Called by StickmanBuilder immediately after AddComponent
    public void Build()
    {
        if (built) return;
        built = true;

        Texture2D tex = new Texture2D(10, 10);
        Color[] px = new Color[100];
        for (int i = 0; i < 100; i++) px[i] = Color.white;
        tex.SetPixels(px);
        tex.Apply();

        segments = new Transform[segmentCount];
        Transform attachPoint = this.transform;

        for (int i = 0; i < segmentCount; i++)
        {
            // Each segment pivots from its TOP (pivot = (0.5, 1))
            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0, 0, 10, 10),
                new Vector2(0.5f, 1f),
                10f
            );

            GameObject seg = new GameObject("ScarfSeg" + i);
            seg.transform.SetParent(attachPoint);

            // First segment sits at the attach point, rest hang below previous
            seg.transform.localPosition = (i == 0)
                ? Vector3.zero
                : new Vector3(0f, -1f, 0f); // -1 in local space = bottom of parent segment

            seg.transform.localRotation = Quaternion.identity;

            // Taper width toward the tail
            float taper = Mathf.Lerp(1f, 0.4f, (float)i / (segmentCount - 1));
            seg.transform.localScale = new Vector3(segmentWidth * taper, segmentLength, 1f);

            SpriteRenderer sr = seg.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color  = (striped && i % 2 == 0) ? scarfColor : scarfColorAlt;
            sr.sortingOrder = 5;

            segments[i]  = seg.transform;
            attachPoint  = seg.transform; // next segment chains off this one
        }
    }

    void Update()
    {
        // Safety: if somehow Update fires before Build, bail
        if (segments == null || segments.Length == 0) return;

        timeOffset += Time.deltaTime * waveSpeed;

        for (int i = 0; i < segments.Length; i++)
        {
            float t     = (float)i / (segments.Length - 1);
            float phase = i * 0.55f;

            float dynamicAmplitude = waveAmplitude * Mathf.Lerp(0.2f, 1.5f, speedFactor);
            float lateralAngle     = Mathf.Sin(timeOffset + phase) * dynamicAmplitude * 60f * t;

            float dynamicDroop = tailDroopAngle * t * Mathf.Lerp(0.5f, 1.8f, speedFactor);

            segments[i].localRotation = Quaternion.Euler(0f, 0f, lateralAngle + dynamicDroop);
        }
    }
}