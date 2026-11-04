using UnityEngine;

public class UIToggleObjects : MonoBehaviour
{
    [Tooltip("Объекты, которые нужно включать/выключать")]
    [SerializeField] private GameObject[] targets;

    public void Toggle()
    {
        foreach (var t in targets)
        {
            if (t != null)
                t.SetActive(!t.activeSelf);
        }
    }
}