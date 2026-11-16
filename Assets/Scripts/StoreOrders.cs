using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>A purchased line, copied out of the cart when an order is placed.</summary>
[Serializable]
public class StoreOrderLine
{
    public string title;
    public int quantity;
    public float price;
}

/// <summary>A completed demo order. Card details are never stored.</summary>
[Serializable]
public class StoreOrder
{
    public string number;
    public string email;
    public string displayName;
    public string placedUtc;
    public float subtotal;
    public float tax;
    public float total;
    public int itemCount;
    public List<StoreOrderLine> lines = new List<StoreOrderLine>();

    public string PlacedLabel
    {
        get
        {
            DateTime placed;
            if (!DateTime.TryParse(placedUtc, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out placed))
                return "";

            return placed.ToLocalTime().ToString("MMM d, yyyy", CultureInfo.InvariantCulture).ToUpperInvariant();
        }
    }
}

/// <summary>Local order history used by the account panel and checkout receipt.</summary>
public static class StoreOrders
{
    const string PrefsKey = "nighthawks.orders.v1";
    const int MaxOrders = 25;

    [Serializable]
    class OrderDatabase
    {
        public List<StoreOrder> orders = new List<StoreOrder>();
    }

    public static event Action Changed;

    static OrderDatabase database;
    static bool loaded;

    public static StoreOrder Place(StoreAccount account)
    {
        EnsureLoaded();

        var order = new StoreOrder
        {
            number = NextOrderNumber(),
            email = account != null ? account.email : "",
            displayName = account != null ? account.displayName : "",
            placedUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
            subtotal = StoreCart.Subtotal,
            tax = StoreCart.Tax,
            total = StoreCart.Total,
            itemCount = StoreCart.Count
        };

        var items = StoreCart.Items;
        for (int i = 0; i < items.Count; i++)
        {
            order.lines.Add(new StoreOrderLine
            {
                title = items[i].title,
                quantity = items[i].quantity,
                price = items[i].price
            });
        }

        database.orders.Insert(0, order);
        if (database.orders.Count > MaxOrders)
            database.orders.RemoveRange(MaxOrders, database.orders.Count - MaxOrders);

        Save();
        return order;
    }

    public static int CountFor(string email)
    {
        EnsureLoaded();
        if (string.IsNullOrEmpty(email)) return 0;

        int count = 0;
        for (int i = 0; i < database.orders.Count; i++)
        {
            if (string.Equals(database.orders[i].email, email, StringComparison.OrdinalIgnoreCase))
                count++;
        }
        return count;
    }

    public static StoreOrder LastFor(string email)
    {
        EnsureLoaded();
        if (string.IsNullOrEmpty(email)) return null;

        for (int i = 0; i < database.orders.Count; i++)
        {
            if (string.Equals(database.orders[i].email, email, StringComparison.OrdinalIgnoreCase))
                return database.orders[i];
        }
        return null;
    }

    static string NextOrderNumber()
    {
        string number;
        int guard = 0;

        do
        {
            number = "NV-" + DateTime.UtcNow.ToString("yyMMdd", CultureInfo.InvariantCulture) +
                     "-" + UnityEngine.Random.Range(1000, 10000);
            guard++;
        }
        while (Contains(number) && guard < 32);

        return number;
    }

    static bool Contains(string number)
    {
        for (int i = 0; i < database.orders.Count; i++)
        {
            if (database.orders[i].number == number) return true;
        }
        return false;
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
                database = JsonUtility.FromJson<OrderDatabase>(json);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Virtual Store] Could not read saved orders: " + exception.Message);
            }
        }

        if (database == null)
            database = new OrderDatabase();

        if (database.orders == null)
            database.orders = new List<StoreOrder>();
    }

    static void Save()
    {
        PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(database));
        PlayerPrefs.Save();

        if (Changed != null) Changed();
    }
}
