using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class UIDemolishButton : MonoBehaviour
{
    [SerializeField] private Image buttonImage;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color activeColor = Color.red;

    private PlayerController _playerController;
    private Button _button;

    void Awake()
    {
        _button = GetComponent<Button>();
        if (buttonImage == null) buttonImage = GetComponent<Image>();
    }

    void Start()
    {
        _playerController = FindFirstObjectByType<PlayerController>();
        _button.onClick.AddListener(OnClick);
    }

    void Update()
    {
        if (_playerController != null && buttonImage != null)
        {
            buttonImage.color = _playerController.IsDemolishMode ? activeColor : normalColor;
        }
    }

    private void OnClick()
    {
        if (_playerController != null)
        {
            _playerController.ToggleDemolishMode(); // Используем Toggle
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClick();
        }
    }
}