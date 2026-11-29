using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class BuildingController : MonoBehaviour
{
    [SerializeField] private int towerBuildCost = 10;
    [SerializeField] private int bigTowerBuildCost = 50;
    [SerializeField] private GateController gate;
    [SerializeField] private float baseCostRadius = 20f;
    [SerializeField] private float distanceCostScale = 0.1f;
    [SerializeField] private Canvas buildCostCanvas;
    [SerializeField] private TextMeshProUGUI buildCostTextPrefab;
    [SerializeField] private Sprite buildSpaceSprite;
    [SerializeField] private Color affordableOutlineColor;
    [SerializeField] private Color unaffordableOutlineColor;

    private BuildingSpace[] spaces;
    private RectTransform buildCosts;
    private GameObject buildOutlines;
    private BuildingSpace selectedSpace;
    private SpriteRenderer highlightSprite;
    private Color highlightColor;
    [SerializeField] public GameObject highlight;

    private void Awake()
    {
        highlight.SetActive(false);
        highlightSprite = highlight.GetComponent<SpriteRenderer>();
        highlightColor = highlightSprite.color;
    }

    private void OnEnable()
    {
        Canvas.preWillRenderCanvases += UpdateCostLabelPositions;
    }

    private void OnDisable()
    {
        Canvas.preWillRenderCanvases -= UpdateCostLabelPositions;
        if (buildCosts != null) buildCosts.gameObject.SetActive(false);
        if (buildOutlines != null) buildOutlines.SetActive(false);
    }

    private void Start()
    {
        Vector2 gateCenter = gate.Area.center;
        float radius = Mathf.Max(0f, baseCostRadius);
        float scale = Mathf.Max(0f, distanceCostScale);

        TowerController[] towers = FindObjectsByType<TowerController>();
        spaces = new BuildingSpace[towers.Length];
        buildCosts = new GameObject("Build Costs", typeof(RectTransform)).GetComponent<RectTransform>();
        buildCosts.SetParent(buildCostCanvas.transform, false);
        buildCosts.SetAsFirstSibling();
        buildCosts.anchorMin = Vector2.zero;
        buildCosts.anchorMax = Vector2.one;
        buildCosts.offsetMin = Vector2.zero;
        buildCosts.offsetMax = Vector2.zero;
        buildCosts.gameObject.SetActive(false);

        buildOutlines = new GameObject("Build Outlines");
        buildOutlines.transform.SetParent(transform, false);
        buildOutlines.SetActive(false);

        for (int i = 0; i < towers.Length; i++)
        {
            var buildingSpace = new BuildingSpace();
            buildingSpace.bounds = towers[i].GetComponent<BoxCollider2D>();
            buildingSpace.tower = towers[i];

            int baseCost = towers[i].HasDoubleBarrel ? bigTowerBuildCost : towerBuildCost;
            Vector2 padCenter = buildingSpace.bounds.transform.TransformPoint(buildingSpace.bounds.offset);
            float distanceBeyondRadius = Mathf.Max(0f, Vector2.Distance(gateCenter, padCenter) - radius);
            buildingSpace.buildingCost = Mathf.CeilToInt(baseCost * (1f + distanceBeyondRadius * scale));

            towers[i].Space = buildingSpace;
            towers[i].towerArt.SetActive(false);

            var label = Instantiate(buildCostTextPrefab, buildCosts, false);
            label.rectTransform.anchorMin = buildCosts.pivot;
            label.rectTransform.anchorMax = buildCosts.pivot;
            label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.text = buildingSpace.buildingCost.ToString();
            buildingSpace.costLabel = label;
            buildingSpace.outline = CreateBuildOutline(buildingSpace.bounds);
            spaces[i] = buildingSpace;
        }
    }

    private void LateUpdate()
    {
        GameManager game = GameManager.Instance;
        bool canBuild = game.CanBuild;
        if (buildCosts.gameObject.activeSelf != canBuild)
        {
            buildCosts.gameObject.SetActive(canBuild);
            buildOutlines.SetActive(canBuild);
        }

        if (!canBuild)
        {
            SelectSpace(null);
            ShowHighlight(null);
            return;
        }

        RefreshBuildOutlines();
        Mouse mouse = Mouse.current;
        if (selectedSpace != null && UIController.Instance.IsUpgradePanelOpen)
        {
            if (mouse != null && mouse.leftButton.wasPressedThisFrame &&
                !UIController.Instance.IsPointerOverUpgradePanel(mouse.position.ReadValue()))
                SelectSpace(null);

            ShowHighlight(selectedSpace);
            return;
        }

        if (mouse == null || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
        {
            ShowHighlight(null);
            return;
        }

        Vector2 mousePosition = mouse.position.ReadValue();
        bool clicked = mouse.leftButton.wasPressedThisFrame;
        var ray = Camera.main.ScreenPointToRay(mousePosition);
        BuildingSpace hovered = FindSpace(ray);
        if (clicked)
        {
            bool wasBuilt = hovered != null && hovered.tower.IsBuilt;
            SelectSpace(wasBuilt && hovered != selectedSpace ? hovered : null);

            if (hovered != null && !wasBuilt && ResourceController.Instance.TrySpendScrap(hovered.buildingCost))
            {
                hovered.tower.Build(++game.TowersBuilt);
                hovered.costLabel.gameObject.SetActive(false);
                RefreshBuildOutlines();
                FloatingTextController.Instance?.ShowTower(hovered.tower.transform.position, $"-{hovered.buildingCost} Scrap");
            }
        }

        ShowHighlight(hovered);
    }

    private SpriteRenderer CreateBuildOutline(BoxCollider2D pad)
    {
        var outline = new GameObject("Build Outline").AddComponent<SpriteRenderer>();
        outline.sprite = buildSpaceSprite;
        outline.gameObject.layer = pad.gameObject.layer;
        outline.sortingLayerID = highlightSprite.sortingLayerID;
        outline.sortingOrder = highlightSprite.sortingOrder + 1;

        Bounds spriteBounds = buildSpaceSprite.bounds;
        Vector3 scale = new Vector3(pad.size.x / spriteBounds.size.x, pad.size.y / spriteBounds.size.y, 1f);
        outline.transform.SetParent(pad.transform, false);
        outline.transform.localScale = scale;
        outline.transform.localPosition = (Vector3)pad.offset - Vector3.Scale(spriteBounds.center, scale);
        outline.transform.SetParent(buildOutlines.transform, true);
        return outline;
    }

    private void RefreshBuildOutlines()
    {
        int scrap = ResourceController.Instance.Scrap;
        foreach (BuildingSpace space in spaces)
        {
            SpriteRenderer outline = space.outline;
            bool visible = !space.tower.IsBuilt && space.bounds.isActiveAndEnabled;
            if (outline.gameObject.activeSelf != visible) outline.gameObject.SetActive(visible);
            if (!visible) continue;

            Color color = scrap >= space.buildingCost ? affordableOutlineColor : unaffordableOutlineColor;
            if (outline.color != color) outline.color = color;
        }
    }

    private void UpdateCostLabelPositions()
    {
        if (buildCosts == null || !buildCosts.gameObject.activeInHierarchy) return;

        Camera camera = Camera.main;
        Camera canvasCamera = buildCostCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : buildCostCanvas.worldCamera;
        Rect screen = camera.pixelRect;

        foreach (BuildingSpace space in spaces)
        {
            if (space.tower.IsBuilt) continue;

            TextMeshProUGUI label = space.costLabel;
            Vector3 point = camera.WorldToScreenPoint(space.bounds.bounds.center);
            bool visible = space.bounds.isActiveAndEnabled && point.z > 0f && screen.Contains((Vector2)point);
            if (visible)
            {
                visible = RectTransformUtility.ScreenPointToLocalPointInRectangle(buildCosts, point, canvasCamera, out Vector2 position);
                if (visible) label.rectTransform.anchoredPosition = position;
            }

            if (label.gameObject.activeSelf != visible) label.gameObject.SetActive(visible);
        }
    }

    private BuildingSpace FindSpace(Ray ray)
    {
        foreach (BuildingSpace space in spaces)
        {
            if (!space.bounds.isActiveAndEnabled) continue;

            Plane plane = new Plane(Vector3.forward, space.bounds.transform.position);
            if (plane.Raycast(ray, out float distance) && space.bounds.OverlapPoint(ray.GetPoint(distance)))
                return space;
        }

        return null;
    }

    private void SelectSpace(BuildingSpace space)
    {
        if (selectedSpace == space) return;

        selectedSpace = space;
        UIController.Instance.SelectTower(space?.tower);
    }

    private void ShowHighlight(BuildingSpace space)
    {
        highlight.SetActive(space != null);
        if (space == null) return;

        Transform pad = space.bounds.transform;
        highlight.transform.position = pad.position;
        highlight.transform.localScale = pad.localScale;

        Color color = highlightColor;
        if (space.tower.IsBuilt) color.a *= 0.3f;
        highlightSprite.color = color;
    }
}

[System.Serializable]
public class BuildingSpace
{
    public BoxCollider2D bounds;
    public TowerController tower;
    public int buildingCost;
    public TextMeshProUGUI costLabel;
    public SpriteRenderer outline;
}
