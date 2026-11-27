using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Menyimpan & mengelola progres penemuan (Discovery) Ensiklopedia secara permanen via PlayerPrefs.
/// - Setiap item (termasuk stats & resep kombinasinya) awalnya TERKUNCI (locked).
/// - Item Tier 1 terbuka saat diambil pemain dari drop musuh.
/// - Item Tier 2 & Tier 3 terbuka saat pemain berhasil meracik resepnya sendiri di Grid Crafting.
/// </summary>
public static class CodexProgressManager
{
    private const string PrefKeyUnlockedItems = "AIDM_Codex_UnlockedItems_v1";

    private static HashSet<string> unlockedIds;
    private static bool isLoaded = false;

    /// <summary>Dipicu ketika pemain baru saja menemukan/membuka item baru di Ensiklopedia.</summary>
    public static event Action<ItemData> OnItemDiscovered;

    /// <summary>Dipicu ketika status progres Ensiklopedia berubah (unlock / reset).</summary>
    public static event Action OnProgressChanged;

    private static void EnsureLoaded()
    {
        if (isLoaded) return;
        isLoaded = true;
        unlockedIds = new HashSet<string>(StringComparer.Ordinal);

        string raw = PlayerPrefs.GetString(PrefKeyUnlockedItems, "");
        if (!string.IsNullOrEmpty(raw))
        {
            string[] parts = raw.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string id in parts)
            {
                unlockedIds.Add(id.Trim());
            }
        }
    }

    private static void Save()
    {
        EnsureLoaded();
        string joined = string.Join("|", unlockedIds);
        PlayerPrefs.SetString(PrefKeyUnlockedItems, joined);
        PlayerPrefs.Save();
    }

    public static string GetKey(ItemData item)
    {
        if (item == null) return "";
        return !string.IsNullOrWhiteSpace(item.ItemID) ? item.ItemID.Trim() : item.name.Trim();
    }

    public static bool IsItemUnlocked(ItemData item)
    {
        if (item == null) return false;
        EnsureLoaded();
        return unlockedIds.Contains(GetKey(item));
    }

    /// <summary>
    /// Membuka & menyimpan item ke dalam Ensiklopedia.
    /// Mengembalikan true jika item tersebut BARU pertama kali ditemukan.
    /// </summary>
    public static bool UnlockItem(ItemData item)
    {
        if (item == null || item.IsConsumable) return false;
        EnsureLoaded();

        string key = GetKey(item);
        if (string.IsNullOrEmpty(key)) return false;

        if (unlockedIds.Add(key))
        {
            Save();
            Debug.Log($"[CodexProgress] ENSIKLOPEDIA BARU TERBUKA: {item.ItemName} (Tier {(int)item.Tier})!");
            OnItemDiscovered?.Invoke(item);
            OnProgressChanged?.Invoke();
            return true;
        }

        return false;
    }

    public static int CountUnlockedInList(IList<ItemData> list)
    {
        if (list == null) return 0;
        EnsureLoaded();
        int count = 0;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null && unlockedIds.Contains(GetKey(list[i])))
            {
                count++;
            }
        }
        return count;
    }

    public static void UnlockAll(IEnumerable<ItemData> items)
    {
        EnsureLoaded();
        if (items != null)
        {
            foreach (var item in items)
            {
                if (item != null && !item.IsConsumable)
                {
                    unlockedIds.Add(GetKey(item));
                }
            }
        }
        Save();
        OnProgressChanged?.Invoke();
    }

    public static void ResetAll()
    {
        EnsureLoaded();
        unlockedIds.Clear();
        PlayerPrefs.DeleteKey(PrefKeyUnlockedItems);
        PlayerPrefs.Save();
        Debug.Log("[CodexProgress] Seluruh progres Ensiklopedia di-reset kembali ke terkunci.");
        OnProgressChanged?.Invoke();
    }
}
