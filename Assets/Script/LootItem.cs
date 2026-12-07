using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Collider2D))]
public class LootItem : MonoBehaviour, IPointerClickHandler
{
    private static Sprite fallbackCircleSprite;

    [Header("Data Item")]
    [SerializeField] private ItemData itemData;

    [Header("Despawn Timer (10 Detik)")]
    [Tooltip("Waktu hidup minimum (detik).")]
    [SerializeField] private float minLifetime = 10f;
    [Tooltip("Waktu hidup maksimum (detik).")]
    [SerializeField] private float maxLifetime = 10f;

    [Tooltip("Sisa waktu mulai memicu efek berkedip sebelum despawn (detik).")]
    [SerializeField] private float blinkThreshold = 3f;

    private float totalLifetime;
    private float remainingLifetime;
    private SpriteRenderer spriteRenderer;
    private Color baseColor = Color.white;
    private bool isCollected = false;
    private Collider2D col;
    private Vector3 baseRestPosition;
    private bool isResting = false;

    public ItemData CurrentItemData => itemData;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        }

        spriteRenderer.sortingOrder = 20;

        col = GetComponent<Collider2D>();
        if (col == null)
        {
            CircleCollider2D circle = gameObject.AddComponent<CircleCollider2D>();
            circle.radius = 0.85f;
            circle.isTrigger = true;
            col = circle;
        }
        else
        {
            col.isTrigger = true;
            if (col is CircleCollider2D circle)
            {
                circle.radius = Mathf.Max(circle.radius, 0.85f);
            }
        }
    }

    private void Start()
    {
        // Pastikan Camera memiliki Physics2DRaycaster agar EventSystem Input System bisa mendeteksi klik 2D
        Camera mainCam = Camera.main;
        if (mainCam != null && mainCam.GetComponent<Physics2DRaycaster>() == null)
        {
            mainCam.gameObject.AddComponent<Physics2DRaycaster>();
        }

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

        spriteRenderer.sortingOrder = 20;

        if (itemData.WorldDropSprite != null)
        {
            spriteRenderer.sprite = itemData.WorldDropSprite;
            baseColor = Color.white;
        }
        else
        {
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
            float arc = Mathf.Sin(t * Mathf.PI) * 0.6f;
            transform.position = Vector3.Lerp(startPos, targetPos, t) + Vector3.up * arc;
            yield return null;
        }

        transform.position = targetPos;
        baseRestPosition = targetPos;
        isResting = true;
    }

    private void Update()
    {
        if (isCollected) return;

        remainingLifetime -= Time.deltaTime;

        // Efek mengapung / bobbing halus saat diam di tanah
        if (isResting)
        {
            float bobOffset = Mathf.Sin(Time.time * 3f + GetInstanceID()) * 0.08f;
            transform.position = baseRestPosition + Vector3.up * bobOffset;
        }

        // Efek peringatan blinking 10 detik sebelum despawn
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
            return;
        }

        // Deteksi klik mouse/touch kompatibel dengan New Input System (Unity 6) & Legacy
        bool isClickDown = false;
        Vector2 screenPos = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            isClickDown = true;
            screenPos = Mouse.current.position.ReadValue();
        }
        else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            isClickDown = true;
            screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetMouseButtonDown(0))
        {
            isClickDown = true;
            screenPos = Input.mousePosition;
        }
#endif

        if (isClickDown)
        {
            if (InventoryGridManager.Instance != null && InventoryGridManager.Instance.IsInventoryOpen) return;
            if (IsScreenPointOverUI(screenPos)) return;

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                Vector2 mouseWorld = mainCam.ScreenToWorldPoint(screenPos);
                if ((col != null && col.OverlapPoint(mouseWorld)) || Vector2.Distance(transform.position, mouseWorld) <= 0.95f)
                {
                    TryCollect();
                }
            }
        }
    }

    private static readonly System.Collections.Generic.List<RaycastResult> UiRaycastBuffer = new System.Collections.Generic.List<RaycastResult>();

    private static bool IsScreenPointOverUI(Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;
        PointerEventData ped = new PointerEventData(EventSystem.current) { position = screenPos };
        UiRaycastBuffer.Clear();
        EventSystem.current.RaycastAll(ped, UiRaycastBuffer);
        for (int i = 0; i < UiRaycastBuffer.Count; i++)
        {
            if (UiRaycastBuffer[i].module is UnityEngine.UI.GraphicRaycaster)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Event klik dari EventSystem (kompatibel penuh dengan New Input System & Physics2DRaycaster)
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        TryCollect();
    }

    /// <summary>
    /// Fallback untuk legacy SendMouseEvents jika aktif
    /// </summary>
    private void OnMouseDown()
    {
        TryCollect();
    }

    public void TryCollect()
    {
        if (isCollected || itemData == null) return;

        if (InventoryGridManager.Instance != null && InventoryGridManager.Instance.IsInventoryOpen) return;

        if (InventoryGridManager.Instance != null)
        {
            bool added = InventoryGridManager.Instance.TryAddItem(itemData);
            if (added)
            {
                isCollected = true;
                AudioManager.Instance?.PlayLootSFX();
                Debug.Log($"[LootItem] Berhasil mengambil {itemData.ItemName} ke Inventory Grid!");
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
