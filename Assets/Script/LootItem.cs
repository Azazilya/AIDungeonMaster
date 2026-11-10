using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Collider2D))]
public class LootItem : MonoBehaviour
{
    private static Sprite fallbackCircleSprite;

    [Header("Data Item")]
    [SerializeField] private ItemData itemData;

    [Header("Despawn Timer (45-60 Detik)")]
    [Tooltip("Waktu hidup minimum (detik).")]
    [SerializeField] private float minLifetime = 45f;
    [Tooltip("Waktu hidup maksimum (detik).")]
    [SerializeField] private float maxLifetime = 60f;

    [Tooltip("Sisa waktu mulai memicu efek berkedip sebelum despawn (detik).")]
    [SerializeField] private float blinkThreshold = 10f;

    private float totalLifetime;
    private float remainingLifetime;
    private SpriteRenderer spriteRenderer;
    private Color baseColor = Color.white;
    private bool isCollected = false;

    public ItemData CurrentItemData => itemData;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        }

        // Pastikan collider adalah trigger
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void Start()
    {
        totalLifetime = Random.Range(minLifetime, maxLifetime);
        remainingLifetime = totalLifetime;

        if (itemData != null)
        {
            ApplyItemVisuals();
        }

        StartCoroutine(PopAnimationRoutine());
    }

    public void Initialize(ItemData data)
    {
        itemData = data;
        ApplyItemVisuals();
    }

    private void ApplyItemVisuals()
    {
        if (itemData == null || spriteRenderer == null) return;

        if (itemData.WorldDropSprite != null)
        {
            spriteRenderer.sprite = itemData.WorldDropSprite;
            baseColor = Color.white;
        }
        else
        {
            // Buat sprite lingkaran fallback jika item belum memiliki asset gambar
            spriteRenderer.sprite = GetFallbackSprite();
            baseColor = itemData.DummyColor;
        }

        spriteRenderer.color = baseColor;
    }

    private Sprite GetFallbackSprite()
    {
        if (fallbackCircleSprite != null) return fallbackCircleSprite;

        int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] cols = new Color[size * size];
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float radius = size * 0.45f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center);
                if (d <= radius)
                {
                    cols[y * size + x] = d > radius - 2f ? new Color(0.2f, 0.2f, 0.2f, 1f) : Color.white;
                }
                else
                {
                    cols[y * size + x] = Color.clear;
                }
            }
        }

        tex.SetPixels(cols);
        tex.Apply();
        fallbackCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        return fallbackCircleSprite;
    }

    private IEnumerator PopAnimationRoutine()
    {
        Vector3 startPos = transform.position;
        Vector3 targetPos = startPos + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-0.3f, 0.5f), 0f);
        float elapsed = 0f;
        float duration = 0.35f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float arc = Mathf.Sin(t * Mathf.PI) * 0.5f;
            transform.position = Vector3.Lerp(startPos, targetPos, t) + Vector3.up * arc;
            yield return null;
        }

        transform.position = targetPos;
    }

    private void Update()
    {
        if (isCollected) return;

        remainingLifetime -= Time.deltaTime;

        if (remainingLifetime <= blinkThreshold && spriteRenderer != null)
        {
            float blinkFrequency = Mathf.Lerp(18f, 3f, remainingLifetime / blinkThreshold);
            float alpha = Mathf.PingPong(Time.time * blinkFrequency, 1f);
            Color c = baseColor;
            c.a = Mathf.Clamp(alpha, 0.2f, 1f);
            spriteRenderer.color = c;
        }

        if (remainingLifetime <= 0f)
        {
            Despawn();
        }
    }

    /// <summary>
    /// Klik pemain pada loot di tanah untuk mengambilnya ke inventory.
    /// </summary>
    private void OnMouseDown()
    {
        // 1. Cek: Jika pointer mengklik UI Canvas, batalkan klik tembus ke dunia
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        // 2. Cek: Jika PanelInventory sedang terbuka di layar, blokir klik loot di belakangnya
        if (InventoryGridManager.Instance != null && InventoryGridManager.Instance.IsInventoryOpen)
        {
            return;
        }

        if (isCollected || itemData == null) return;

        if (InventoryGridManager.Instance != null)
        {
            bool added = InventoryGridManager.Instance.TryAddItem(itemData);
            if (added)
            {
                isCollected = true;
                Debug.Log($"[LootItem] Berhasil mengambil {itemData.ItemName} ke Inventory!");
                Destroy(gameObject);
            }
            else
            {
                Debug.LogWarning("[LootItem] Inventory Penuh! Item tidak bisa diambil.");
            }
        }
    }

    private void Despawn()
    {
        Debug.Log($"[LootItem] {itemData?.ItemName ?? "Item"} hancur (Despawn) karena tidak diambil tepat waktu.");
        Destroy(gameObject);
    }
}
