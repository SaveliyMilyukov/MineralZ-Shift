using UnityEngine;
using UnityEngine.UI;

public class AudioSettingsUI : MonoBehaviour
{
    [Header("Sliders")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    // OnEnable вызывается каждый раз, когда панель включается (SetActive(true))
    void OnEnable()
    {
        if (AudioManager.Instance == null) return;

        // Сначала отписываемся от старых событий, чтобы не было дублей
        if (masterSlider != null) masterSlider.onValueChanged.RemoveListener(OnMasterChanged);
        if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(OnMusicChanged);
        if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);

        // Устанавливаем ползунки в актуальные значения (если игрок их менял в паузе)
        if (masterSlider != null) masterSlider.value = AudioManager.Instance.masterVolume;
        if (musicSlider != null) musicSlider.value = AudioManager.Instance.musicVolume;
        if (sfxSlider != null) sfxSlider.value = AudioManager.Instance.sfxVolume;

        // Подписываемся на изменения
        if (masterSlider != null) masterSlider.onValueChanged.AddListener(OnMasterChanged);
        if (musicSlider != null) musicSlider.onValueChanged.AddListener(OnMusicChanged);
        if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(OnSfxChanged);
    }

    private void OnMasterChanged(float value)
    {
        if (AudioManager.Instance == null) return;
        AudioManager.Instance.masterVolume = value;
        AudioManager.Instance.SaveSettings();
    }

    private void OnMusicChanged(float value)
    {
        if (AudioManager.Instance == null) return;
        AudioManager.Instance.musicVolume = value;
        AudioManager.Instance.SaveSettings();
    }

    private void OnSfxChanged(float value)
    {
        if (AudioManager.Instance == null) return;
        AudioManager.Instance.sfxVolume = value;
        AudioManager.Instance.SaveSettings();
        AudioManager.Instance.PlayUIClick(); // Сразу играем звук для проверки
    }
}