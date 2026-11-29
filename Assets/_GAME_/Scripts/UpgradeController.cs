using UnityEngine;

public class UpgradeController : MonoBehaviour
{
    [SerializeField] private int damageUpgradeCost = 20;
    [SerializeField] private float damageUpgradePercent = 2f;
    [SerializeField, Min(0)] private int damageUpgradeLimit = 3;
    [SerializeField] private int fireRateUpgradeCost = 20;
    [SerializeField] private float fireRateUpgradePercent = 2f;
    [SerializeField, Min(0)] private int fireRateUpgradeLimit = 10;
    [SerializeField] private int rangeUpgradeCost = 20;
    [SerializeField] private float rangeUpgradePercent = 2f;
    [SerializeField, Min(0)] private int rangeUpgradeLimit = 3;
    [SerializeField] private int doubleBarrelCost = 40;
    [SerializeField] private float statCostMultiplier = 1.15f;

    internal bool CanUpgrade(TowerController tower, TowerUpgrade upgrade)
    {
        if (tower == null || !tower.IsBuilt) return false;

        if (upgrade == TowerUpgrade.DoubleBarrel) return tower.CanEquipDoubleBarrel;

        int limit = upgrade switch
        {
            TowerUpgrade.Damage => damageUpgradeLimit,
            TowerUpgrade.FireRate => fireRateUpgradeLimit,
            TowerUpgrade.Range => rangeUpgradeLimit,
            _ => 0
        };
        return limit > 0 && tower.GetStatUpgradeLevel(upgrade) < limit;
    }

    internal int GetUpgradeCost(TowerController tower, TowerUpgrade upgrade)
    {
        int cost;
        switch (upgrade)
        {
            case TowerUpgrade.Damage:
                cost = damageUpgradeCost;
                break;
            case TowerUpgrade.FireRate:
                cost = fireRateUpgradeCost;
                break;
            case TowerUpgrade.Range:
                cost = rangeUpgradeCost;
                break;
            case TowerUpgrade.DoubleBarrel:
                return doubleBarrelCost;
            default:
                return -1;
        }

        int level = tower.GetStatUpgradeLevel(upgrade);
        return Mathf.CeilToInt(cost * Mathf.Pow(statCostMultiplier, level));
    }

    internal float GetUpgradePercent(TowerUpgrade upgrade)
    {
        switch (upgrade)
        {
            case TowerUpgrade.Damage:
                return damageUpgradePercent;
            case TowerUpgrade.FireRate:
                return fireRateUpgradePercent;
            case TowerUpgrade.Range:
                return rangeUpgradePercent;
            default:
                return 0f;
        }
    }

    internal bool TryUpgrade(TowerController tower, TowerUpgrade upgrade, out TowerController upgradedTower)
    {
        upgradedTower = tower;
        GameManager game = GameManager.Instance;
        if (!game.CanBuild || !CanUpgrade(tower, upgrade)) return false;
        if (!ResourceController.Instance.TrySpendScrap(GetUpgradeCost(tower, upgrade))) return false;

        string message;
        if (upgrade == TowerUpgrade.DoubleBarrel)
        {
            upgradedTower = tower.EquipDoubleBarrel();
            message = upgradedTower.WeaponName;
        }
        else
        {
            float percent = GetUpgradePercent(upgrade);
            tower.ApplyStatUpgrade(upgrade, 1f + percent / 100f);
            message = FormatStatBonus(upgrade, percent);
        }

        game.UpgradesPurchased++;
        FloatingTextController.Instance?.ShowTower(upgradedTower.transform.position, message);
        return true;
    }

    internal static string FormatStatBonus(TowerUpgrade upgrade, float percent)
    {
        string label;
        switch (upgrade)
        {
            case TowerUpgrade.Damage:
                label = "DMG";
                break;
            case TowerUpgrade.Range:
                label = "RNG";
                break;
            case TowerUpgrade.FireRate:
                label = "RoF";
                break;
            default:
                label = upgrade.ToString();
                break;
        }

        return $"+{percent:0.##}% {label}";
    }
}

public enum TowerUpgrade
{
    Damage,
    FireRate,
    Range,
    DoubleBarrel
}
