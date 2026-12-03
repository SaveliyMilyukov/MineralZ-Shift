using UnityEngine;
using UnityEngine.EventSystems;

/// Opens the upgrade panel with the interact key (default E) on a building -
/// the same interaction model as the Mine.
/// A second press on the same building closes the panel,
/// a press over empty ground closes it too.
public class UpgradeInteractor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private UpgradePanelUI _panel;

    [Header("Settings")]
    [Tooltip("Key that opens the panel. Should match PlayerController._interactKey.")]
    [SerializeField] private KeyCode _interactKey = KeyCode.E;

    private PlayerBuilder _builder;
    private Building _lastOpened;

    // True on the frame when a press was spent on a building.
    // PlayerController checks it to skip digging/interaction on that frame.
    private static int _consumedFrame = -1;
    public static bool BuildingClickConsumed => _consumedFrame == Time.frameCount;

    private void Start()
    {
        _builder = FindFirstObjectByType<PlayerBuilder>();
    }

    private void Update()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        if (_builder != null && _builder.CurrentSelection != null) return;

        if (!Input.GetKeyDown(_interactKey)) return;
        if (MapManager.Instance == null || BuildingManager.Instance == null) return;

        Vector2 worldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2Int cell = MapManager.Instance.WorldToGrid(worldPos);

        Building building = BuildingManager.Instance.GetBuilding(cell);

        if (building != null && building.IsAlive)
        {
            BuildingUpgrade upgrade = building.GetComponent<BuildingUpgrade>();
            if (upgrade == null) return; // no upgrades on this building - the press stays free

            // This press goes to the panel, not to digging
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
            // Press over empty ground or rock - close the open panel
            _panel.Hide();
            _lastOpened = null;
        }
    }
}