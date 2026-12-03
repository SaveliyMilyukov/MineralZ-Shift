#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// Editor window for balancing mutators.
/// Open via Window -> Mutator Balance Editor (or from the MutatorSystem inspector).
public class MutatorEditorWindow : EditorWindow
{
    private MutatorSystem _target;
    private SerializedObject _so;
    private SerializedProperty _listProp;
    private Vector2 _scroll;

    [MenuItem("Window/Mutator Balance Editor")]
    public static void Open()
    {
        var w = GetWindow<MutatorEditorWindow>("Mutator Balance");
        w.minSize = new Vector2(420, 320);
    }

    public static void OpenWith(MutatorSystem target)
    {
        var w = GetWindow<MutatorEditorWindow>("Mutator Balance");
        w.minSize = new Vector2(420, 320);
        w.SetTarget(target);
    }

    private void OnEnable()
    {
        if (_target == null) SetTarget(FindObjectOfType<MutatorSystem>());
        else SetTarget(_target);
    }

    private void SetTarget(MutatorSystem target)
    {
        _target = target;
        _so = target != null ? new SerializedObject(target) : null;
        _listProp = _so != null ? FindMutatorList(_so) : null;
    }

    private void OnGUI()
    {
        EditorGUILayout.BeginHorizontal();
        var newTarget = (MutatorSystem)EditorGUILayout.ObjectField("Mutator System", _target, typeof(MutatorSystem), true);
        if (newTarget != _target) SetTarget(newTarget);
        if (GUILayout.Button("Find in Scene", GUILayout.Width(120)))
            SetTarget(FindObjectOfType<MutatorSystem>());
        EditorGUILayout.EndHorizontal();

        if (_target == null)
        {
            EditorGUILayout.HelpBox("Select a MutatorSystem in the scene or drag it into the field above.", MessageType.Info);
            return;
        }
        if (_so == null || _listProp == null || !_listProp.isArray)
        {
            EditorGUILayout.HelpBox(
                "Could not find the mutator list on MutatorSystem.\n" +
                "Expected a serialized List<MutatorDef> / MutatorDef[] field named " +
                "'_mutatorDefs', '_mutators', 'mutators' or 'mutatorDefs'.",
                MessageType.Error);
            if (GUILayout.Button("Retry")) SetTarget(_target);
            return;
        }

        _so.Update();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField($"Mutators ({_listProp.arraySize})", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        _scroll = EditorGUILayout.BeginScrollView(_scroll);

        int removeIdx = -1, moveUpIdx = -1, moveDownIdx = -1;

        for (int i = 0; i < _listProp.arraySize; i++)
        {
            var element = _listProp.GetArrayElementAtIndex(i);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            // ---- header ----
            EditorGUILayout.BeginHorizontal();

            var nameProp = element.FindPropertyRelative("Name");
            var kindProp = element.FindPropertyRelative("Kind");
            string title = "Unnamed";
            if (nameProp != null && !string.IsNullOrEmpty(nameProp.stringValue)) title = nameProp.stringValue;
            else if (kindProp != null && kindProp.enumValueIndex >= 0 && kindProp.enumValueIndex < kindProp.enumNames.Length)
                title = kindProp.enumNames[kindProp.enumValueIndex];

            // If TagColor exists - draw a small swatch next to the title
            var colorProp = element.FindPropertyRelative("TagColor");
            if (colorProp != null)
            {
                Rect swatch = GUILayoutUtility.GetRect(16, 16, GUILayout.Width(16));
                EditorGUI.DrawRect(swatch, colorProp.colorValue);
                EditorGUILayout.Space(4);
            }

            EditorGUILayout.LabelField($"{i}: {title}", EditorStyles.boldLabel);

            if (GUILayout.Button("▲", GUILayout.Width(24)) && i > 0) moveUpIdx = i;
            if (GUILayout.Button("▼", GUILayout.Width(24)) && i < _listProp.arraySize - 1) moveDownIdx = i;
            if (GUILayout.Button("✕", GUILayout.Width(24))) removeIdx = i;

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space(2);

            // ---- all fields of this element ----
            var iter = element.Copy();
            int startDepth = iter.depth;
            bool enter = true;
            while (iter.NextVisible(enter))
            {
                if (iter.depth <= startDepth) break;
                enter = false;

                if (iter.name == "TagColor")
                    EditorGUILayout.PropertyField(iter, new GUIContent("Tag Color"));
                else
                    EditorGUILayout.PropertyField(iter, true);
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space(2);
        }

        EditorGUILayout.Space();
        if (GUILayout.Button("+ Add Mutator Def", GUILayout.Height(26)))
        {
            _listProp.arraySize++;
        }

        EditorGUILayout.EndScrollView();

        if (moveUpIdx >= 0)   _listProp.MoveArrayElement(moveUpIdx, moveUpIdx - 1);
        if (moveDownIdx >= 0) _listProp.MoveArrayElement(moveDownIdx, moveDownIdx + 1);
        if (removeIdx >= 0)   _listProp.DeleteArrayElementAtIndex(removeIdx);

        _so.ApplyModifiedProperties();
    }

    // ---------- auto-detect the list field ----------

    private static SerializedProperty FindMutatorList(SerializedObject so)
    {
        // 1) common names
        string[] names = { "_mutatorDefs", "_mutators", "mutators", "mutatorDefs", "_defs", "defs" };
        foreach (var n in names)
        {
            var p = so.FindProperty(n);
            if (p != null && p.isArray) return p;
        }

        // 2) reflection on the serialized target
        var target = so.targetObject;
        if (target != null)
        {
            var fields = target.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            foreach (var f in fields)
            {
                if (!typeof(IList).IsAssignableFrom(f.FieldType)) continue;
                if (!f.FieldType.IsGenericType) continue;
                var args = f.FieldType.GetGenericArguments();
                if (args.Length == 1 && args[0].Name == "MutatorDef")
                {
                    var p = so.FindProperty(f.Name);
                    if (p != null) return p;
                }
            }
        }

        // 3) last resort: iterate properties, look for an array whose first element type is MutatorDef
        var iter2 = so.GetIterator();
        while (iter2.NextVisible(true))
        {
            if (!iter2.isArray || iter2.arraySize == 0) continue;
            var first = iter2.GetArrayElementAtIndex(0);
            if (first.type == "MutatorDef") return iter2;
        }
        return null;
    }
}

/// Adds a "Open Mutator Balance Editor" button to the MutatorSystem inspector.
[CustomEditor(typeof(MutatorSystem))]
public class MutatorSystemEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();
        if (GUILayout.Button("Open Mutator Balance Editor", GUILayout.Height(28)))
        {
            MutatorEditorWindow.OpenWith((MutatorSystem)target);
        }
    }
}
#endif