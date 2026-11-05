using UnityEngine;
using UnityEngine.UI;

public class StaminaUI : MonoBehaviour
{
    [SerializeField] private PlayerCharacter player;
    [SerializeField] private Image fillImage;

    void Start()
    {
        if (player == null) player = FindFirstObjectByType<PlayerCharacter>();
    }

    void Update()
    {
        if (player == null || fillImage == null) return;

        float pct = player.CurrentStamina / player.MaxStamina;
        fillImage.fillAmount = pct;

        // Меняем цвет в зависимости от запаса
        if (pct < 0.2f) fillImage.color = new Color(1f, 0.3f, 0.3f); // Красный
        else if (pct < 0.5f) fillImage.color = new Color(1f, 0.9f, 0.2f); // Желтый
        else fillImage.color = new Color(0.2f, 1f, 0.3f); // Зеленый
    }
}