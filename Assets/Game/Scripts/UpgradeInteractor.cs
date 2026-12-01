using UnityEngine;
using UnityEngine.EventSystems;

/// Opens the upgrade panel with a left mouse click on a building -
/// the same interaction model as the Mine.
/// A second click on the same building closes the panel,
/// a click on empty ground closes it too.
public class UpgradeInteractor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private UpgradePanelUI _panel;

    [Header("Settings")]
    [Tooltip("Mouse button that opens the panel (0 = left)")]
    [SerializeField] private int _clickMouseButton = 0;

    private PlayerBuilder _builder;
    private Building _lastOpened;

    // True on the frame when a click was spent on a building.
    // PlayerController checks it to skip digging on that click.
    private static int _consumedFrame = -1;
    public static bool BuildingClickConsumed => _consumedFrame == Time.frameCount;

    private void Start()
    {
        _builder = FindFirstObjectByType<PlayerBuilder>();
    }

    private void Update()
    {
        // Clicks over UI (the panel itself, its buttons) are not ours
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        // While the placement ghost is active, LMB belongs to building placement
        if (_builder != null && _builder.CurrentSelection != null) return;

        if (!Input.GetMouseButtonDown(_clickMouseButton)) return;
        if (MapManager.Instance == null || BuildingManager.Instance == null) return;

        Vector2 worldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2Int cell = MapManager.Instance.WorldToGrid(worldPos);

        Building building = BuildingManager.Instance.GetBuilding(cell);

        if (building != null && building.IsAlive)
        {
            BuildingUpgrade upgrade = building.GetComponent<BuildingUpgrade>();
            if (upgrade == null) return; // no upgrades on this building - the click stays free

            // This click goes to the panel, not to digging
            _consumedFrame = Time.frameCount;

            if (_lastOpened == building)
            {
                _panel.Hide();
                _lastOpened = null;
            }
            else
            {
                _panel.Show(upgrade);
                _lastOpened = building;
            }
        }
        else if (_lastOpened != null)
        {
            // Click on empty ground or rock - close the open panel
            _panel.Hide();
            _lastOpened = null;
        }
    }
}
