using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIController : MonoBehaviour
{
    [SerializeField] private GameObject startMenu;
    [SerializeField] private GameObject pauseMenu;
    [SerializeField] private Button pauseRestartButton;
    [SerializeField] private GameObject gameOverMenu;
    [SerializeField] private TMP_Text gameOverStatsText;
    [SerializeField] private GameObject gameplayUI;

    [SerializeField] private TMP_Text timeText;
    [SerializeField] private TMP_Text dayNightText;
    [SerializeField] private TMP_Text scrapText;

    [SerializeField] private GameObject endDayButton;

    [SerializeField] private UpgradeController upgradeController;
    [SerializeField] private GameObject upgradePanel;
    [SerializeField] private TMP_Text upgradeTitleText;
    [SerializeField] private TMP_Text upgradeDescriptionText;
    [SerializeField] private TMP_Text damageUpgradeText;
    [SerializeField] private Button damageUpgradeButton;
    [SerializeField] private TMP_Text fireRateUpgradeText;
    [SerializeField] private Button fireRateUpgradeButton;
    [SerializeField] private TMP_Text rangeUpgradeText;
    [SerializeField] private Button rangeUpgradeButton;
    [SerializeField] private GameObject doubleBarrelPanel;
    [SerializeField] private TMP_Text doubleBarrelUpgradeText;
    [SerializeField] private Button doubleBarrelUpgradeButton;

    private TMP_Text damageUpgradeButtonText;
    private TMP_Text fireRateUpgradeButtonText;
    private TMP_Text rangeUpgradeButtonText;
    private TMP_Text doubleBarrelUpgradeButtonText;
    private TowerController selectedTower;

    private bool isStartMenuActive = true;
    private bool isPauseMenuActive = false;
    private bool isGameOverMenuActive = false;

    internal bool IsUpgradePanelOpen => upgradePanel.activeInHierarchy;

    private static UIController instance;

    public static UIController Instance
    {
        get
        {
            return instance;
        }
    }

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        startMenu.SetActive(isStartMenuActive);
        pauseMenu.SetActive(isPauseMenuActive);
        gameOverMenu.SetActive(isGameOverMenuActive);
        gameplayUI.SetActive(GameManager.Instance.HasStarted);
        endDayButton.SetActive(true);

        if (pauseRestartButton != null)
            pauseRestartButton.onClick.AddListener(GameManager.Instance.RestartGame);

        upgradePanel.SetActive(false);
        damageUpgradeButtonText = damageUpgradeButton.GetComponentInChildren<TMP_Text>(true);
        fireRateUpgradeButtonText = fireRateUpgradeButton.GetComponentInChildren<TMP_Text>(true);
        rangeUpgradeButtonText = rangeUpgradeButton.GetComponentInChildren<TMP_Text>(true);
        doubleBarrelUpgradeButtonText = doubleBarrelUpgradeButton.GetComponentInChildren<TMP_Text>(true);

        damageUpgradeButton.onClick.AddListener(() => BuyUpgrade(TowerUpgrade.Damage));
        fireRateUpgradeButton.onClick.AddListener(() => BuyUpgrade(TowerUpgrade.FireRate));
        rangeUpgradeButton.onClick.AddListener(() => BuyUpgrade(TowerUpgrade.Range));
        doubleBarrelUpgradeButton.onClick.AddListener(() => BuyUpgrade(TowerUpgrade.DoubleBarrel));
    }

    private void Update()
    {
        GameManager game = GameManager.Instance;
        int clockMinutes = game.GetClockMinutes();
        int hour = clockMinutes / 60;
        int displayHour = hour % 12;
        timeText.text = $"{(displayHour == 0 ? 12 : displayHour)}:{clockMinutes % 60:00} {(hour < 12 ? "AM" : "PM")}";
        scrapText.text = "Scrap: " + ResourceController.Instance.Scrap;
        dayNightText.text = game.isNight ? $"Night {game.nightNumber}" : $"Day {game.nightNumber + 1}";
        RefreshUpgrades();
    }

    public void SelectTower(TowerController tower)
    {
        selectedTower = tower;
        RefreshUpgrades(updateDetails: true);
    }

    internal bool IsPointerOverUpgradePanel(Vector2 screenPosition)
    {
        if (!IsUpgradePanelOpen) return false;

        RectTransform rect = (RectTransform)upgradePanel.transform;
        GraphicRaycaster raycaster = rect.GetComponentInParent<GraphicRaycaster>();
        Camera eventCamera = raycaster != null ? raycaster.eventCamera : null;
        return RectTransformUtility.RectangleContainsScreenPoint(rect, screenPosition, eventCamera);
    }

    private void BuyUpgrade(TowerUpgrade upgrade)
    {
        if (upgradeController.TryUpgrade(selectedTower, upgrade, out TowerController tower))
            SelectTower(tower);
    }

    private void RefreshUpgrades(bool updateDetails = false)
    {
        bool show = selectedTower != null && selectedTower.IsBuilt && GameManager.Instance.CanBuild;
        bool showDoubleBarrel = show && !selectedTower.HasDoubleBarrel;
        if (doubleBarrelPanel.activeSelf != showDoubleBarrel)
            doubleBarrelPanel.SetActive(showDoubleBarrel);

        if (show && (updateDetails || !upgradePanel.activeSelf)) RefreshUpgradeDetails();
        if (upgradePanel.activeSelf != show) upgradePanel.SetActive(show);
        if (!show) return;

        RefreshUpgrade(TowerUpgrade.Damage, "Damage", damageUpgradeText, damageUpgradeButton, damageUpgradeButtonText);
        RefreshUpgrade(TowerUpgrade.FireRate, "Fire Rate", fireRateUpgradeText, fireRateUpgradeButton, fireRateUpgradeButtonText);
        RefreshUpgrade(TowerUpgrade.Range, "Range", rangeUpgradeText, rangeUpgradeButton, rangeUpgradeButtonText);
        RefreshUpgrade(TowerUpgrade.DoubleBarrel, "Double Barrel", doubleBarrelUpgradeText, doubleBarrelUpgradeButton, doubleBarrelUpgradeButtonText);
    }

    private void RefreshUpgradeDetails()
    {
        upgradeTitleText.text = selectedTower.WeaponName;

        var bonuses = new List<string>(3);
        AddUpgradeBonus(bonuses, TowerUpgrade.Damage);
        AddUpgradeBonus(bonuses, TowerUpgrade.Range);
        AddUpgradeBonus(bonuses, TowerUpgrade.FireRate);
        upgradeDescriptionText.text = string.Join(" | ", bonuses);
    }

    private void AddUpgradeBonus(List<string> bonuses, TowerUpgrade upgrade)
    {
        float percent = selectedTower.GetStatUpgradePercent(upgrade);
        if (percent > 0f) bonuses.Add(UpgradeController.FormatStatBonus(upgrade, percent));
    }

    private void RefreshUpgrade(TowerUpgrade upgrade, string label, TMP_Text text, Button button, TMP_Text buttonText)
    {
        bool available = upgradeController.CanUpgrade(selectedTower, upgrade);
        int cost = upgradeController.GetUpgradeCost(selectedTower, upgrade);

        button.interactable = available && ResourceController.Instance.Scrap >= cost;
        text.text = available && upgrade != TowerUpgrade.DoubleBarrel
            ? $"{label} +{upgradeController.GetUpgradePercent(upgrade)}%"
            : label;

        if (available)
            buttonText.text = $"{cost} Scrap";
        else if (upgrade == TowerUpgrade.DoubleBarrel)
            buttonText.text = selectedTower.HasDoubleBarrel ? "Installed" : "Unavailable";
        else
            buttonText.text = "Maxed";
    }

    public void ToggleEndDayButton(bool isActive)
    {
        endDayButton.SetActive(isActive);
    }

    public void ToggleGameplayUI(bool isActive)
    {
        gameplayUI.SetActive(isActive);
    }


    public void ToggleStartMenu(bool isActive)
    {        
        startMenu.SetActive(isActive);
    }

    public void TogglePauseMenu(bool isActive)
    {        
        pauseMenu.SetActive(isActive);
    }

    public void ToggleGameOverMenu(bool isActive)
    {
        if (isActive && gameOverStatsText != null)
        {
            GameManager game = GameManager.Instance;
            ResourceController resources = ResourceController.Instance;
            gameOverStatsText.text = $"Days Survived {game.DaysSurvived}\n" +
                $"Scrap Collected {resources.ScrapCollected}\n" +
                $"Zombies Killed {game.ZombiesKilled}\n" +
                $"Towers Built {game.TowersBuilt}\n" +
                $"Upgrades Purchased {game.UpgradesPurchased}\n" +
                $"Scrap Spent {resources.ScrapSpent}";
        }

        gameOverMenu.SetActive(isActive);
    }

}
