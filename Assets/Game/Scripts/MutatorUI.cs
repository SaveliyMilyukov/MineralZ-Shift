using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// Banner UI that announces the mutators of the upcoming night at dawn.
/// Shown automatically on MutatorSystem.OnMutatorsAnnounced,
/// hidden on the next dawn. Each mutator is shown as:
///     <b>Name</b>
///     Description
/// The panel must not block clicks (Raycast Target off).
public class MutatorUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject _panel;
    [SerializeField] private Text _titleText;
    [SerializeField] private Text _listText;

    [Header("Labels (player-facing, localized later)")]
    [SerializeField] private string _titleString = "Mutators this night:";

    // Last announced list, cached for the late-join case
    private List<MutatorDef> _lastAnnounced;

    private void Awake()
    {
        // Rich text is required for the bold names
        if (_listText != null) _listText.supportRichText = true;
        if (_titleText != null) _titleText.supportRichText = true;

        // Hidden until the first announced night
        if (_panel != null) _panel.SetActive(false);
    }

    private void OnEnable()
    {
        if (MutatorSystem.Instance != null)
            MutatorSystem.Instance.OnMutatorsAnnounced += HandleMutatorsAnnounced;

        // Late join: if the announcement already happened while we were disabled,
        // show the cached list
        if (_lastAnnounced != null && _lastAnnounced.Count > 0)
            HandleMutatorsAnnounced(_lastAnnounced);
    }

    private void OnDisable()
    {
        if (MutatorSystem.Instance != null)
            MutatorSystem.Instance.OnMutatorsAnnounced -= HandleMutatorsAnnounced;
    }

    private void HandleMutatorsAnnounced(List<MutatorDef> mutators)
    {
        _lastAnnounced = mutators;

        if (_panel == null || _listText == null) return;

        if (mutators == null || mutators.Count == 0)
        {
            // No mutators this night - keep the banner hidden
            _panel.SetActive(false);
            return;
        }

        if (_titleText != null) _titleText.text = _titleString;
        _listText.text = BuildListText(mutators);

        _panel.SetActive(true);
    }

    private string BuildListText(List<MutatorDef> mutators)
    {
        StringBuilder sb = new StringBuilder();

        for (int i = 0; i < mutators.Count; i++)
        {
            sb.Append("<b>").Append(mutators[i].Name).Append("</b>");

            // Description on the next line, only if it exists
            if (!string.IsNullOrEmpty(mutators[i].Description))
                sb.Append("\n").Append(mutators[i].Description);

            if (i < mutators.Count - 1)
                sb.Append("\n");
        }

        return sb.ToString();
    }
}
