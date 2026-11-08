using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(AudioManager.SoundData))]
public class SoundDataDrawer : PropertyDrawer
{
    // Скрытый источник звука для прослушивания в редакторе
    private static GameObject _previewer;
    private static AudioSource _previewSource;

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        SerializedProperty clipProp = property.FindPropertyRelative("Clip");
        SerializedProperty volProp = property.FindPropertyRelative("VolumeMultiplier");

        float height = EditorGUIUtility.singleLineHeight;
        float spacing = 5f;
        float playBtnWidth = 50f;
        float volWidth = 40f;
        float clipWidth = position.width - playBtnWidth - volWidth - (spacing * 3);

        Rect clipRect = new Rect(position.x, position.y, clipWidth, height);
        Rect volRect = new Rect(position.x + clipWidth + spacing, position.y, volWidth, height);
        Rect btnRect = new Rect(position.x + clipWidth + volWidth + (spacing * 2), position.y, playBtnWidth, height);

        EditorGUI.PropertyField(clipRect, clipProp, GUIContent.none);
        EditorGUI.PropertyField(volRect, volProp, GUIContent.none);

        if (GUI.Button(btnRect, "Play"))
        {
            AudioClip clip = clipProp.objectReferenceValue as AudioClip;
            if (clip != null)
            {
                if (Application.isPlaying)
                {
                    // В режиме игры используем стандартный метод
                    AudioSource.PlayClipAtPoint(clip, Vector3.zero, volProp.floatValue);
                }
                else
                {
                    // В режиме редактирования используем скрытый AudioSource
                    if (_previewSource == null)
                    {
                        _previewer = new GameObject("AudioPreviewer");
                        _previewer.hideFlags = HideFlags.HideAndDontSave;
                        _previewSource = _previewer.AddComponent<AudioSource>();
                    }
                    
                    _previewSource.Stop();
                    _previewSource.clip = clip;
                    _previewSource.volume = volProp.floatValue;
                    _previewSource.Play();
                }
            }
        }

        EditorGUI.EndProperty();
    }
}