using System;
using System.Collections.Generic;
using UnityEngine;

// Small item bag for Stage 1. Keys are string ids like "crowbar".
public class PlayerInventory : MonoBehaviour
{
    private readonly HashSet<string> items = new HashSet<string>();

    public event Action<string> ItemAdded;

    public int ItemCount => items.Count;

    public bool HasItem(string itemId)
    {
        return !string.IsNullOrEmpty(itemId) && items.Contains(itemId);
    }

    public bool AddItem(string itemId)
    {
        if (string.IsNullOrEmpty(itemId) || !items.Add(itemId))
            return false;

        ItemAdded?.Invoke(itemId);
        return true;
    }

    public bool RemoveItem(string itemId)
    {
        return !string.IsNullOrEmpty(itemId) && items.Remove(itemId);
    }
}
