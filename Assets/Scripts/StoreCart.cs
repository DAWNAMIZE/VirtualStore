using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>A product line in the shopping cart.</summary>
[Serializable]
public class CartItem
{
    public string id;
    public string title;
    public string genre;
    public string catalogue;
    public int year;
    public float price;
    public int quantity;
    public float accentR = 1f;
    public float accentG = 0.78f;
    public float accentB = 0.35f;

    public Color Accent
    {
        get { return new Color(accentR, accentG, accentB, 1f); }
    }

    public float LineTotal
    {
        get { return StoreCart.RoundMoney(price * quantity); }
    }
}

/// <summary>
/// Local shopping cart shared by the storefront UI. The cart survives app
/// restarts, works for guests, and can only be checked out once the player has
/// signed in.
/// </summary>
public static class StoreCart
{
    const string PrefsKey = "nighthawks.cart.v1";
    public const float TaxRate = 0.0825f;
    public const int MaxQuantity = 9;

    [Serializable]
    class CartDatabase
    {
        public List<CartItem> items = new List<CartItem>();
    }

    public static event Action Changed;

    static CartDatabase database;
    static bool loaded;

    public static IReadOnlyList<CartItem> Items
    {
        get
        {
            EnsureLoaded();
            return database.items;
        }
    }

    public static int Count
    {
        get
        {
            EnsureLoaded();
            int count = 0;
            for (int i = 0; i < database.items.Count; i++)
                count += database.items[i].quantity;
            return count;
        }
    }

    public static bool IsEmpty
    {
        get { return Count == 0; }
    }

    public static float Subtotal
    {
        get
        {
            EnsureLoaded();
            float subtotal = 0f;
            for (int i = 0; i < database.items.Count; i++)
                subtotal += database.items[i].price * database.items[i].quantity;
            return RoundMoney(subtotal);
        }
    }

    public static float Tax
    {
        get { return RoundMoney(Subtotal * TaxRate); }
    }

    public static float Total
    {
        get { return RoundMoney(Subtotal + Tax); }
    }

    public static bool Add(MovieCase movie)
    {
        if (movie == null) return false;

        EnsureLoaded();

        string id = BuildId(movie.title, movie.year, movie.genre);
        for (int i = 0; i < database.items.Count; i++)
        {
            if (database.items[i].id != id) continue;
            if (database.items[i].quantity >= MaxQuantity) return false;

            database.items[i].quantity++;
            Save();
            return true;
        }

        Color accent = movie.accent.a > 0.01f ? movie.accent : new Color(1f, 0.78f, 0.35f);
        database.items.Add(new CartItem
        {
            id = id,
            title = movie.title,
            genre = movie.genre,
            catalogue = movie.Catalogue,
            year = movie.year,
            price = RoundMoney(movie.Price),
            quantity = 1,
            accentR = accent.r,
            accentG = accent.g,
            accentB = accent.b
        });

        Save();
        return true;
    }

    public static void Remove(string id)
    {
        EnsureLoaded();

        for (int i = 0; i < database.items.Count; i++)
        {
            if (database.items[i].id != id) continue;

            database.items.RemoveAt(i);
            Save();
            return;
        }
    }

    public static void ChangeQuantity(string id, int delta)
    {
        EnsureLoaded();

        for (int i = 0; i < database.items.Count; i++)
        {
            if (database.items[i].id != id) continue;

            int quantity = Mathf.Clamp(database.items[i].quantity + delta, 1, MaxQuantity);
            if (quantity == database.items[i].quantity) return;

            database.items[i].quantity = quantity;
            Save();
            return;
        }
    }

    public static void Clear()
    {
        EnsureLoaded();
        if (database.items.Count == 0) return;

        database.items.Clear();
        Save();
    }

    public static float RoundMoney(float value)
    {
        return Mathf.Round(value * 100f) / 100f;
    }

    static string BuildId(string title, int year, string genre)
    {
        return (title ?? "").Trim().ToUpperInvariant() + "|" + year + "|" + (genre ?? "").Trim().ToUpperInvariant();
    }

    static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;

        string json = PlayerPrefs.GetString(PrefsKey, "");
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                database = JsonUtility.FromJson<CartDatabase>(json);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Virtual Store] Could not read the saved cart: " + exception.Message);
            }
        }

        if (database == null)
            database = new CartDatabase();

        if (database.items == null)
            database.items = new List<CartItem>();

        for (int i = database.items.Count - 1; i >= 0; i--)
        {
            if (database.items[i] == null || string.IsNullOrEmpty(database.items[i].id))
                database.items.RemoveAt(i);
            else
                database.items[i].quantity = Mathf.Clamp(database.items[i].quantity, 1, MaxQuantity);
        }
    }

    static void Save()
    {
        PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(database));
        PlayerPrefs.Save();

        if (Changed != null) Changed();
    }
}
