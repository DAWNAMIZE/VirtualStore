using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

/// <summary>
/// A single locally stored storefront account. Passwords are never saved in
/// plain text; only a random salt and a salted SHA-256 digest are persisted.
/// </summary>
[Serializable]
public class StoreAccount
{
    public string displayName;
    public string email;
    public string passwordSalt;
    public string passwordHash;
    public string createdUtc;

    public string Initial
    {
        get
        {
            if (string.IsNullOrEmpty(displayName)) return "?";
            return displayName.Substring(0, 1).ToUpperInvariant();
        }
    }

    public string MemberSinceLabel
    {
        get
        {
            DateTime created;
            if (!DateTime.TryParse(createdUtc, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out created))
                return "";

            return "MEMBER SINCE " + created.ToString("MMM yyyy", CultureInfo.InvariantCulture).ToUpperInvariant();
        }
    }
}

/// <summary>
/// Local account store and signed-in session. This is a self-contained demo
/// backend built on PlayerPrefs, so it works in the editor, on Android and in
/// WebGL builds without a network connection.
/// </summary>
public static class StoreAccounts
{
    const string PrefsKey = "nighthawks.accounts.v1";
    const string SessionKey = "nighthawks.session.v1";

    [Serializable]
    class AccountDatabase
    {
        public List<StoreAccount> accounts = new List<StoreAccount>();
    }

    public static event Action Changed;

    static AccountDatabase database;
    static StoreAccount current;
    static bool loaded;

    public static StoreAccount Current
    {
        get
        {
            EnsureLoaded();
            return current;
        }
    }

    public static bool IsSignedIn
    {
        get { return Current != null; }
    }

    public static string DisplayName
    {
        get
        {
            var account = Current;
            return account != null ? account.displayName : "";
        }
    }

    public static string Email
    {
        get
        {
            var account = Current;
            return account != null ? account.email : "";
        }
    }

    public static bool Register(string displayName, string email, string password, string confirmPassword, out string error)
    {
        EnsureLoaded();

        displayName = (displayName ?? "").Trim();
        email = NormaliseEmail(email);

        if (!ValidateDisplayName(displayName, out error)) return false;
        if (!ValidateEmail(email, out error)) return false;
        if (string.IsNullOrEmpty(password) || password.Length < 6)
        {
            error = "PASSWORD MUST BE AT LEAST 6 CHARACTERS.";
            return false;
        }
        if (password.Length > 64)
        {
            error = "PASSWORD MUST BE 64 CHARACTERS OR FEWER.";
            return false;
        }
        if (!string.Equals(password, confirmPassword, StringComparison.Ordinal))
        {
            error = "PASSWORDS DO NOT MATCH.";
            return false;
        }

        for (int i = 0; i < database.accounts.Count; i++)
        {
            if (string.Equals(NormaliseEmail(database.accounts[i].email), email, StringComparison.Ordinal))
            {
                error = "AN ACCOUNT WITH THAT EMAIL ALREADY EXISTS.";
                return false;
            }
        }

        string salt = NewSalt();
        var account = new StoreAccount
        {
            displayName = displayName,
            email = email,
            passwordSalt = salt,
            passwordHash = Hash(password, salt),
            createdUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
        };

        database.accounts.Add(account);
        current = account;
        Save();

        error = null;
        if (Changed != null) Changed();
        return true;
    }

    public static bool SignIn(string email, string password, out string error)
    {
        EnsureLoaded();

        email = NormaliseEmail(email);

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            error = "ENTER YOUR EMAIL AND PASSWORD.";
            return false;
        }

        StoreAccount match = null;
        for (int i = 0; i < database.accounts.Count; i++)
        {
            if (string.Equals(NormaliseEmail(database.accounts[i].email), email, StringComparison.Ordinal))
            {
                match = database.accounts[i];
                break;
            }
        }

        if (match == null)
        {
            error = "NO ACCOUNT FOUND FOR THAT EMAIL.";
            return false;
        }

        string hash = Hash(password, match.passwordSalt);
        if (!FixedTimeEquals(hash, match.passwordHash))
        {
            error = "THAT PASSWORD IS NOT CORRECT.";
            return false;
        }

        current = match;
        Save();

        error = null;
        if (Changed != null) Changed();
        return true;
    }

    public static void SignOut()
    {
        EnsureLoaded();
        if (current == null) return;

        current = null;
        Save();
        if (Changed != null) Changed();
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
                database = JsonUtility.FromJson<AccountDatabase>(json);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Virtual Store] Could not read saved accounts: " + exception.Message);
            }
        }

        if (database == null)
            database = new AccountDatabase();

        if (database.accounts == null)
            database.accounts = new List<StoreAccount>();

        string signedInEmail = PlayerPrefs.GetString(SessionKey, "");
        if (!string.IsNullOrEmpty(signedInEmail))
        {
            for (int i = 0; i < database.accounts.Count; i++)
            {
                if (string.Equals(NormaliseEmail(database.accounts[i].email),
                        NormaliseEmail(signedInEmail), StringComparison.Ordinal))
                {
                    current = database.accounts[i];
                    break;
                }
            }
        }
    }

    static void Save()
    {
        PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(database));
        PlayerPrefs.SetString(SessionKey, current != null ? current.email : "");
        PlayerPrefs.Save();
    }

    public static bool ValidateDisplayName(string displayName, out string error)
    {
        if (string.IsNullOrEmpty(displayName) || displayName.Length < 2)
        {
            error = "DISPLAY NAME MUST BE AT LEAST 2 CHARACTERS.";
            return false;
        }

        if (displayName.Length > 24)
        {
            error = "DISPLAY NAME MUST BE 24 CHARACTERS OR FEWER.";
            return false;
        }

        error = null;
        return true;
    }

    public static bool ValidateEmail(string email, out string error)
    {
        email = NormaliseEmail(email);
        if (email.Length < 5 || email.Length > 80 ||
            email.IndexOf(' ') >= 0 || email.IndexOf('@') <= 0)
        {
            error = "ENTER A VALID EMAIL ADDRESS.";
            return false;
        }

        int at = email.IndexOf('@');
        int dot = email.LastIndexOf('.');
        if (dot <= at + 1 || dot >= email.Length - 2)
        {
            error = "ENTER A VALID EMAIL ADDRESS.";
            return false;
        }

        error = null;
        return true;
    }

    static string NormaliseEmail(string email)
    {
        return (email ?? "").Trim().ToLowerInvariant();
    }

    static string NewSalt()
    {
        var bytes = new byte[16];
        using (var random = RandomNumberGenerator.Create())
            random.GetBytes(bytes);
        return Convert.ToBase64String(bytes);
    }

    static string Hash(string password, string salt)
    {
        using (var sha = SHA256.Create())
        {
            byte[] bytes = Encoding.UTF8.GetBytes(salt + ":" + password);
            return Convert.ToBase64String(sha.ComputeHash(bytes));
        }
    }

    static bool FixedTimeEquals(string left, string right)
    {
        if (left == null || right == null || left.Length != right.Length) return false;

        int difference = 0;
        for (int i = 0; i < left.Length; i++)
            difference |= left[i] ^ right[i];
        return difference == 0;
    }
}
