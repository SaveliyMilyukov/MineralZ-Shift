using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(AudioManager))]
public class AudioManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        // Отрисовываем стандартный инспектор
        DrawDefaultInspector();

        EditorGUILayout.Space(10);
        
        // Добавляем кнопку для остановки всех звуков в редакторе
        if (GUILayout.Button("Stop All Sounds (Editor)", GUILayout.Height(30)))
        {
            AudioSource[] allSources = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
            foreach (var source in allSources)
            {
                source.Stop();
            }
            Debug.Log("Все звуки остановлены.");
        }

        serializedObject.ApplyModifiedProperties();
    }
}