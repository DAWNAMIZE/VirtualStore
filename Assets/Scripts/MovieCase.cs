using UnityEngine;

/// <summary>
/// Marks a single movie case in the store so the interaction system can
/// identify it, display its details and highlight it while focused.
///
/// Catalogue details (synopsis, runtime, rating, price, stock) are generated
/// lazily from a stable hash of the title/year/genre, so every case reads as a
/// distinct product without storing extra data in the scene.
/// </summary>
public class MovieCase : MonoBehaviour
{
    public string title = "UNTITLED";
    public int year = 1987;
    public string genre = "HORROR";
    public Color accent = new Color(1f, 0.78f, 0.35f);

    [HideInInspector] public MeshRenderer meshRenderer;
    [HideInInspector] public Material baseMaterial;
    [HideInInspector] public Material posterMaterial;

    public MeshRenderer Renderer
    {
        get
        {
            if (meshRenderer == null)
                meshRenderer = GetComponent<MeshRenderer>();
            return meshRenderer;
        }
    }

    // ------------------------------------------------------- generated details

    public string Synopsis { get { BuildDetails(); return synopsis; } }
    public string Rating { get { BuildDetails(); return rating; } }
    public string Format { get { BuildDetails(); return format; } }
    public string Catalogue { get { BuildDetails(); return catalogue; } }
    public string StockLine { get { BuildDetails(); return stockLine; } }
    public string RuntimeLabel { get { BuildDetails(); return runtimeMinutes + " MIN"; } }
    public float Price { get { BuildDetails(); return price; } }
    public string RentalPeriod { get { return "3 NIGHTS"; } }

    string synopsis;
    string rating;
    string format;
    string catalogue;
    string stockLine;
    int runtimeMinutes;
    float price;
    bool detailsBuilt;

    static readonly string[] Formats =
    {
        "VHS", "VHS", "VHS", "VHS", "VHS", "VHS", "DVD", "DVD", "BETAMAX"
    };

    static readonly float[] Prices = { 2.99f, 3.49f, 3.99f, 4.49f, 4.99f };

    static readonly string[] Taglines =
    {
        "Digitally remastered from the only surviving tape.",
        "The original cut, uncropped and unrestored.",
        "Do not adjust your tracking.",
        "Contains flashing imagery and one very long hallway.",
        "Restored from a VHS found in the return bin.",
        "Now with a soundtrack that refuses to fade out.",
        "Best viewed after midnight.",
        "The version the studio tried to forget."
    };

    static readonly string[] HorrorLines =
    {
        "A late-night broadcast bleeds into the static, and the only viewer still awake starts seeing tomorrow's news.",
        "Something in the basement has learned to mimic the family dog. It is patient, and it is always hungry.",
        "The new tenant ignores the warning taped to the fuse box. By morning the hallway has one more door.",
        "A documentary crew seals itself inside an abandoned motel. The cameras keep recording long after they stop.",
        "Every copy of this tape comes back rewound to a scene nobody remembers filming."
    };

    static readonly string[] ActionLines =
    {
        "A retired courier takes one last delivery across a city that has quietly run out of daylight.",
        "Two rival tow-truck drivers tear through the industrial district with a stolen briefcase in the back.",
        "A night-shift security guard has ninety minutes to clear the building before the buyers arrive.",
        "The getaway car is out of gas, the driver is out of time, and the radio will not stop playing the same song."
    };

    static readonly string[] ComedyLines =
    {
        "Three roommates discover their new apartment is legally a small business, and the health inspector is already downstairs.",
        "A wedding DJ accidentally books two receptions in the same banquet hall on the same night.",
        "The world's least qualified temp agency accidentally staffs an entire mayoral campaign.",
        "A man tries to return a rented tape eleven years late and ends up running the store."
    };

    static readonly string[] SciFiLines =
    {
        "A signal from deep space turns out to be a customer-service recording, and it has been on hold since 1987.",
        "The colony's weather machine develops a sense of humour. Nobody on the surface is laughing.",
        "A technician finds a second sun in the maintenance logs, listed as 'non-critical'.",
        "Time travel is legal, cheap, and completely ruined by everyone using it to fix small arguments."
    };

    static readonly string[] DramaLines =
    {
        "A family reunion in a rented cabin unravels over a box of unlabelled home movies.",
        "A night-shift nurse and a taxi driver share six hours, one rainstorm, and a decision neither can make.",
        "A small-town projectionist keeps the last theatre open for an audience of one.",
        "Two estranged brothers drive eleven hours to return a borrowed car that was never theirs."
    };

    static readonly string[] HorrorRatings = { "R", "R", "UNRATED" };
    static readonly string[] ActionRatings = { "PG-13", "R", "PG-13" };
    static readonly string[] ComedyRatings = { "PG", "PG-13", "PG" };
    static readonly string[] SciFiRatings = { "PG-13", "PG", "R" };
    static readonly string[] DramaRatings = { "PG", "R", "PG-13" };

    void BuildDetails()
    {
        if (detailsBuilt) return;
        detailsBuilt = true;

        uint seed = StableHash(title) ^ (uint)(year * 2654435761u) ^ StableHash(genre);
        var rng = new System.Random(unchecked((int)(seed & 0x7FFFFFFF)));

        runtimeMinutes = 78 + rng.Next(58);
        price = Prices[rng.Next(Prices.Length)];
        format = Formats[rng.Next(Formats.Length)];

        string[] ratings = RatingsFor(genre);
        rating = ratings[rng.Next(ratings.Length)];

        catalogue = "NV-" + (1000 + rng.Next(9000));

        int copies = rng.Next(10);
        stockLine = copies <= 1 ? "LAST COPY"
            : copies < 4 ? "LOW STOCK  \u00B7  " + copies + " COPIES"
            : "IN STOCK  \u00B7  " + copies + " COPIES";

        string[] pool = LinesFor(genre);
        synopsis = pool[rng.Next(pool.Length)] + " " + Taglines[rng.Next(Taglines.Length)];
    }

    static string[] LinesFor(string genre)
    {
        switch (genre)
        {
            case "ACTION": return ActionLines;
            case "COMEDY": return ComedyLines;
            case "SCI-FI": return SciFiLines;
            case "DRAMA": return DramaLines;
            default: return HorrorLines;
        }
    }

    static string[] RatingsFor(string genre)
    {
        switch (genre)
        {
            case "ACTION": return ActionRatings;
            case "COMEDY": return ComedyRatings;
            case "SCI-FI": return SciFiRatings;
            case "DRAMA": return DramaRatings;
            default: return HorrorRatings;
        }
    }

    static uint StableHash(string value)
    {
        uint hash = 2166136261u;
        if (value == null) return hash;
        for (int i = 0; i < value.Length; i++)
        {
            hash ^= value[i];
            hash *= 16777619u;
        }
        return hash;
    }
}
