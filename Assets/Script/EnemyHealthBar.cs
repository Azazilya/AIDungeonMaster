using UnityEngine;

/// <summary>
/// Mini Health Bar 2D tipis yang otomatis menempel di atas kepala setiap musuh.
/// - Mob biasa: muncul saat terkena hit (HP < MaxHP) agar layar tetap bersih.
/// - MiniBoss / Boss / WorldBoss: selalu tampil dengan warna emas-crimson & lebih lebar.
/// Menggunakan 1 shared white sprite static sehingga hemat memori dan 0 GC per frame.
/// </summary>
public class EnemyHealthBar : MonoBehaviour
{
    private static Sprite sharedPixelSprite;

    private EnemyController owner;
    private Transform barRoot;
    private Transform fillPivot;
    private Transform trailPivot;
    private SpriteRenderer frameSr;
    private SpriteRenderer bgSr;
    private SpriteRenderer trailSr;
    private SpriteRenderer fillSr;

    private float barWidth = 1.05f;
    private float barHeight = 0.13f;
    private float currentFill = 1f;
    private float trailFill = 1f;
    private float worldOffsetY = 1.4f;
    private bool isBossStyle = false;
    private bool isVisible = false;

    public void Initialize(EnemyController enemy, bool bossStyle)
    {
        owner = enemy;
        isBossStyle = bossStyle;

        barWidth = bossStyle ? 1.75f : 1.05f;
        barHeight = bossStyle ? 0.19f : 0.12f;

        ComputeHeadOffset();
        BuildBarVisuals();
        ApplyBossStyling();
        RefreshHealth(enemy.CurrentHealth, enemy.MaxHealth, instant: true);
    }

    public void SetBossStyle(bool bossStyle)
    {
        isBossStyle = bossStyle;
        barWidth = bossStyle ? 1.75f : 1.05f;
        barHeight = bossStyle ? 0.19f : 0.12f;

        ComputeHeadOffset();
        if (barRoot != null)
        {
            ApplyBossStyling();
            SetBarVisibility(bossStyle || (owner != null && owner.CurrentHealth < owner.MaxHealth));
        }
    }

    public void RefreshHealth(float currentHp, float maxHp, bool instant = false)
    {
        if (barRoot == null) return;
        float ratio = maxHp > 0.001f ? Mathf.Clamp01(currentHp / maxHp) : 0f;
        currentFill = ratio;
        if (instant) trailFill = ratio;

        bool shouldShow = currentHp > 0f && (isBossStyle || ratio < 0.999f);
        SetBarVisibility(shouldShow);
        ApplyBarScale();
    }

    private void LateUpdate()
    {
        if (barRoot == null || owner == null) return;

        // Jaga agar bar selalu mendatar & berukuran konsisten di dunia (bebas dari parent scale & rotasi)
        Vector3 parentScale = transform.lossyScale;
        float invX = Mathf.Abs(parentScale.x) > 0.001f ? 1f / parentScale.x : 1f;
        float invY = Mathf.Abs(parentScale.y) > 0.001f ? 1f / parentScale.y : 1f;
        barRoot.localScale = new Vector3(invX, invY, 1f);
        barRoot.localPosition = new Vector3(0f, worldOffsetY * invY, 0f);
        barRoot.rotation = Quaternion.identity;

        // Smooth delayed drain bar (efek Souls-like)
        if (trailFill > currentFill)
        {
            trailFill = Mathf.MoveTowards(trailFill, currentFill, Time.deltaTime * 1.15f);
            ApplyBarScale();
        }
        else if (trailFill < currentFill)
        {
            trailFill = currentFill;
            ApplyBarScale();
        }
    }

    private void ComputeHeadOffset()
    {
        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>(true);
        if (sr != null && sr.sprite != null)
        {
            float topWorld = sr.bounds.max.y - transform.position.y;
            worldOffsetY = Mathf.Clamp(topWorld + 0.18f, 0.9f, 4.2f);
        }
        else
        {
            worldOffsetY = isBossStyle ? 2.2f : 1.35f;
        }
    }

    private void BuildBarVisuals()
    {
        if (barRoot != null) return;

        Sprite px = GetSharedPixelSprite();

        GameObject rootGo = new GameObject("MiniHealthBar");
        rootGo.transform.SetParent(transform, false);
        barRoot = rootGo.transform;

        // 1. Frame hitam tipis
        frameSr = CreateBarPart("Frame", barRoot, px, new Color(0.05f, 0.04f, 0.05f, 0.95f), 19);
        // 2. Background gelap
        bgSr = CreateBarPart("Bg", barRoot, px, new Color(0.18f, 0.06f, 0.07f, 0.92f), 19);
        // 3. Delayed white-gold damage trail (pivot kiri)
        GameObject trailPivotGo = new GameObject("TrailPivot");
        trailPivotGo.transform.SetParent(barRoot, false);
        trailPivot = trailPivotGo.transform;
        trailSr = CreateBarPart("Trail", trailPivot, px, new Color(1f, 0.92f, 0.65f, 0.95f), 19);
        trailSr.transform.localPosition = new Vector3(0.5f, 0f, 0f);

        // 4. Fill utama (pivot kiri)
        GameObject fillPivotGo = new GameObject("FillPivot");
        fillPivotGo.transform.SetParent(barRoot, false);
        fillPivot = fillPivotGo.transform;
        fillSr = CreateBarPart("Fill", fillPivot, px, new Color(0.92f, 0.20f, 0.22f, 1f), 19);
        fillSr.transform.localPosition = new Vector3(0.5f, 0f, 0f);

        // Urutan depth mikro dalam sortingOrder 19 (Z offset halus)
        frameSr.transform.localPosition = new Vector3(0f, 0f, 0.004f);
        bgSr.transform.localPosition = new Vector3(0f, 0f, 0.003f);
        trailPivot.localPosition = new Vector3(-barWidth * 0.5f, 0f, 0.002f);
        fillPivot.localPosition = new Vector3(-barWidth * 0.5f, 0f, 0.001f);
    }

    private void ApplyBossStyling()
    {
        if (frameSr == null || bgSr == null || fillSr == null) return;

        float pad = isBossStyle ? 0.05f : 0.04f;
        frameSr.transform.localScale = new Vector3(barWidth + pad * 2f, barHeight + pad * 2f, 1f);
        bgSr.transform.localScale = new Vector3(barWidth, barHeight, 1f);

        trailPivot.localPosition = new Vector3(-barWidth * 0.5f, 0f, 0.002f);
        fillPivot.localPosition = new Vector3(-barWidth * 0.5f, 0f, 0.001f);

        frameSr.color = isBossStyle ? new Color(0.85f, 0.62f, 0.18f, 0.98f) : new Color(0.05f, 0.04f, 0.05f, 0.95f);
        fillSr.color = isBossStyle ? new Color(0.98f, 0.48f, 0.12f, 1f) : new Color(0.92f, 0.20f, 0.22f, 1f);

        ApplyBarScale();
    }

    private void ApplyBarScale()
    {
        if (fillPivot != null)
        {
            fillPivot.localScale = new Vector3(barWidth * currentFill, barHeight, 1f);
        }
        if (trailPivot != null)
        {
            trailPivot.localScale = new Vector3(barWidth * trailFill, barHeight, 1f);
        }
    }

    private void SetBarVisibility(bool visible)
    {
        isVisible = visible;
        if (barRoot != null && barRoot.gameObject.activeSelf != visible)
        {
            barRoot.gameObject.SetActive(visible);
        }
    }

    private static SpriteRenderer CreateBarPart(string name, Transform parent, Sprite sprite, Color color, int sortingOrder)
    {
        GameObject go = new GameObject(name, typeof(SpriteRenderer));
        go.transform.SetParent(parent, false);
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        return sr;
    }

    private static Sprite GetSharedPixelSprite()
    {
        if (sharedPixelSprite != null) return sharedPixelSprite;

        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] cols = new Color[16];
        for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
        tex.SetPixels(cols);
        tex.Apply();
        sharedPixelSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        return sharedPixelSprite;
    }
}
