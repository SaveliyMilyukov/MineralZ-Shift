using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(EnemyGenerator))]
public class EnemyGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.LabelField("Spawn Setup", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("spawnPointPrefab"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("spawnPointsToCreate"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("edgePadding"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("minDistanceFromBase"));

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Tunnel Settings", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("minTunnelWidth"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("maxTunnelWidth"));

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Limits", EditorStyles.boldLabel);
        // Concurrent enemies limit on the map
        EditorGUILayout.PropertyField(serializedObject.FindProperty("maxConcurrentEnemies"));

        EditorGUILayout.Space();
        // HP scaling: growth per night, multiplied by mutators at spawn time
        EditorGUILayout.LabelField("HP Scaling", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("hpGrowthPerWavePercent"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("hpGrowthPerWaveFlat"));

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Wave Settings", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("target"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("spawnInterval"));

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Waves Setup", EditorStyles.boldLabel);

        SerializedProperty wavesProp = serializedObject.FindProperty("waves");

        for (int i = 0; i < wavesProp.arraySize; i++)
        {
            SerializedProperty wave = wavesProp.GetArrayElementAtIndex(i);
            SerializedProperty nameProp = wave.FindPropertyRelative("Name");
            SerializedProperty entriesProp = wave.FindPropertyRelative("Entries");

            EditorGUILayout.BeginVertical("box");

            EditorGUILayout.BeginHorizontal();
            wave.isExpanded = EditorGUILayout.Foldout(wave.isExpanded, $"Wave {i + 1}: {nameProp.stringValue}", true);
            if (GUILayout.Button("X", GUILayout.Width(24)))
            {
                wavesProp.DeleteArrayElementAtIndex(i);
                break;
            }
            EditorGUILayout.EndHorizontal();

            if (wave.isExpanded)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(nameProp);

                EditorGUILayout.LabelField("Enemies:", EditorStyles.miniBoldLabel);

                for (int j = 0; j < entriesProp.arraySize; j++)
                {
                    SerializedProperty entry = entriesProp.GetArrayElementAtIndex(j);
                    EditorGUILayout.BeginHorizontal();

                    EditorGUILayout.PropertyField(entry.FindPropertyRelative("EnemyPrefab"), GUIContent.none, GUILayout.Width(160));
                    EditorGUILayout.PropertyField(entry.FindPropertyRelative("Count"), GUIContent.none, GUILayout.Width(40));

                    SerializedProperty isBossProp = entry.FindPropertyRelative("IsBoss");
                    isBossProp.boolValue = EditorGUILayout.ToggleLeft("Boss", isBossProp.boolValue, GUILayout.Width(50));

                    if (GUILayout.Button("-", GUILayout.Width(24)))
                    {
                        entriesProp.DeleteArrayElementAtIndex(j);
                        break;
                    }
                    EditorGUILayout.EndHorizontal();
                }

                if (GUILayout.Button("Add Enemy Entry"))
                {
                    entriesProp.InsertArrayElementAtIndex(entriesProp.arraySize);
                }

                EditorGUI.indentLevel--;
            }

            EditorGUILayout.EndVertical();
        }

        if (GUILayout.Button("Add Wave"))
        {
            wavesProp.InsertArrayElementAtIndex(wavesProp.arraySize);
            SerializedProperty newWave = wavesProp.GetArrayElementAtIndex(wavesProp.arraySize - 1);
            newWave.FindPropertyRelative("Name").stringValue = $"Wave {wavesProp.arraySize}";
        }

        serializedObject.ApplyModifiedProperties();
    }
}
