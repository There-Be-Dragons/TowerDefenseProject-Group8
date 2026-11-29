using UnityEngine;
using UnityEngine.Serialization;

public class ResourceController : MonoBehaviour
{
    [FormerlySerializedAs("Scrap")]
    [SerializeField] private int startingScrap = 75;

    private static ResourceController instance;
    private float scrapProgress;

    public static ResourceController Instance
    {
        get
        {
            return instance;
        }
    }

    public int Scrap { get; private set; }
    public int ScrapCollected { get; private set; }
    public int ScrapSpent { get; private set; }

    private void Awake()
    {
        instance = this;
        Scrap = startingScrap;
    }

    public void AddScrap(float amount)
    {
        if (amount <= 0f) return;

        scrapProgress += amount;
        int wholeScrap = Mathf.FloorToInt(scrapProgress + 0.0001f);
        scrapProgress = Mathf.Max(0f, scrapProgress - wholeScrap);
        Scrap += wholeScrap;
        ScrapCollected += wholeScrap;
    }

    public bool TrySpendScrap(int amount)
    {
        if (amount < 0 || Scrap < amount) return false;

        Scrap -= amount;
        ScrapSpent += amount;
        return true;
    }
}
