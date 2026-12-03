using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;

/// Tooltip trigger for build-panel buttons.
/// Shows the building's localized name and its actual cost
/// (with the Greed mutator multiplier already applied).
/// Setup: attach to the button, set Building Index to the building's position
/// in PlayerBuilder's availableBuildings list (top = 0).
/// For dynamically spawned buttons call Setup(index) right after creating.
public class BuildingTooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Building (index in PlayerBuilder.availableBuildings, top = 0)")]
    [SerializeField] private int buildingIndex = -1;

    private PlayerBuilder.BuildingEntry _entryOverride;

    /// For dynamically spawned buttons: set the index after creating.
    public void Setup(int index)
    {
        buildingIndex = index;
        _entryOverride = null;
    }

    /// Alternative: assign the entry directly (bypasses the index lookup).
    public void Setup(PlayerBuilder.BuildingEntry entry)
    {
        _entryOverride = entry;
    }

    private void OnDisable()
    {
        // The button can be deactivated (panel closed) while the cursor stays on it -
        // otherwise the tooltip would hang on screen.
        TooltipSystem.Hide();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        PlayerBuilder.BuildingEntry entry = GetEntry();
        if (entry == null) return;
        TooltipSystem.Show(BuildText(entry));
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        TooltipSystem.Hide();
    }

    private PlayerBuilder.BuildingEntry GetEntry()
    {
        if (_entryOverride != null) return _entryOverride;
        if (PlayerBuilder.Instance == null) return null;

        var list = PlayerBuilder.Instance.AvailableBuildings;
        if (buildingIndex < 0 || buildingIndex >= list.Count) return null;
        return list[buildingIndex];
    }

    public static string BuildText(PlayerBuilder.BuildingEntry entry)
    {
        if (entry == null) return string.Empty;

        StringBuilder sb = new StringBuilder();
        sb.Append("<b>");
        if (PlayerBuilder.Instance != null) sb.Append(PlayerBuilder.Instance.GetDisplayName(entry));
        sb.Append("</b>");

        // Actual price: the Greed mutator multiplier is applied, same as when spending
        List<ResourceCost> scaled = MutatorSystem.ApplyCostMult(entry.Costs);
        if (scaled != null && scaled.Count > 0)
        {
            sb.AppendLine();
            sb.Append(Loc.T("ui_cost_prefix", "Cost: "));
            bool first = true;
            foreach (var c in scaled)
            {
                if (c.Amount <= 0) continue;
                if (!first) sb.Append(", ");
                sb.Append(Loc.Cost(c.Type, c.Amount));
                first = false;
            }
        }
        else
        {
            sb.AppendLine();
            sb.Append(Loc.T("ui_free", "Free"));
        }

        // Optional description: key building_<name>_desc, shown only if the key exists
        if (PlayerBuilder.Instance != null)
        {
            string descKey = PlayerBuilder.Instance.GetDescriptionKey(entry);
            if (Loc.HasKey(descKey))
            {
                sb.AppendLine();
                sb.Append(Loc.T(descKey, string.Empty));
            }
        }

        // Mine at its limit - warn right in the tooltip
        if (entry.IsMine && PlayerBuilder.Instance != null &&
            PlayerBuilder.Instance.GetCurrentMineCount() >= PlayerBuilder.Instance.MaxMines)
        {
            sb.AppendLine();
            sb.Append(Loc.T("hint_mine_limit", "Mine limit reached!"));
        }

        return sb.ToString();
    }
}
