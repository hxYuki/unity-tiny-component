// namespace Editor

using Ett;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;


[CustomEditor(typeof(EntityBase), true), CanEditMultipleObjects]
public class EntityBaseEditor : Editor
{
    private bool showComponents = false;

    public override void OnInspectorGUI()
    {
        // 绘制默认 Inspector
        DrawDefaultInspector();

        EntityBase entity = (EntityBase)target;

        // 使用字段存储toggle状态
        showComponents = GUILayout.Toggle(showComponents, "显示组件列表");
        if (showComponents)
        {
            var components = typeof(EntityBase).GetField("components",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            GUILayout.BeginVertical();
            foreach (var p in components.GetValue(entity) as Dictionary<Type, IComponent>)
            {
                if (p.Value != null)
                    EditorGUILayout.LabelField($"{p.Value.Show()}");
            }

            GUILayout.EndVertical();
        }
    }
}
