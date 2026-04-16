using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(UpgradeDisplayDatabaseSO))]
public class UpgradeDisplayDatabaseSOEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(10);

        if (GUILayout.Button("Sort Entries By ID Group"))
        {
            DisplayDatabaseEditorUtility.SortDatabaseEntries(
                target,
                DisplayDatabaseEditorUtility.GetEntryId,
                CompareUpgradeIds);

            Debug.Log("UpgradeDisplayDatabaseSO sorted by id group.", target);
        }
    }

    private static int CompareUpgradeIds(string a, string b)
    {
        string groupA = DisplayDatabaseEditorUtility.GetPrefixBeforeUnderscore(a);
        string groupB = DisplayDatabaseEditorUtility.GetPrefixBeforeUnderscore(b);

        int groupCompare = string.Compare(groupA, groupB, StringComparison.OrdinalIgnoreCase);
        if (groupCompare != 0)
            return groupCompare;

        return string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
    }
}

[CustomEditor(typeof(PatternRewardDisplayDatabaseSO))]
public class PatternRewardDisplayDatabaseSOEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space(10);

        if (GUILayout.Button("Sort Entries By Reward Type"))
        {
            DisplayDatabaseEditorUtility.SortDatabaseEntries(
                target,
                DisplayDatabaseEditorUtility.GetEntryId,
                ComparePatternRewardIds);

            Debug.Log("PatternRewardDisplayDatabaseSO sorted by reward type.", target);
        }
    }

    private static int ComparePatternRewardIds(string a, string b)
    {
        int orderA = GetPatternGroupOrder(a);
        int orderB = GetPatternGroupOrder(b);

        if (orderA != orderB)
            return orderA.CompareTo(orderB);

        string groupA = DisplayDatabaseEditorUtility.GetPrefixBeforeUnderscore(a);
        string groupB = DisplayDatabaseEditorUtility.GetPrefixBeforeUnderscore(b);

        int groupCompare = string.Compare(groupA, groupB, StringComparison.OrdinalIgnoreCase);
        if (groupCompare != 0)
            return groupCompare;

        return string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
    }

    private static int GetPatternGroupOrder(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return int.MaxValue;

        string lower = id.ToLowerInvariant();

        if (lower.Contains("timed"))
            return 0;

        if (lower.Contains("tile"))
            return 1;

        if (lower.Contains("instant"))
            return 2;

        return 999;
    }
}

public static class DisplayDatabaseEditorUtility
{
    public static void SortDatabaseEntries(
        UnityEngine.Object databaseAsset,
        Func<object, string> getIdFunc,
        Comparison<string> idComparison)
    {
        if (databaseAsset == null || getIdFunc == null || idComparison == null)
            return;

        FieldInfo entriesField = databaseAsset.GetType().GetField(
            "entries",
            BindingFlags.Instance | BindingFlags.NonPublic);

        if (entriesField == null)
        {
            Debug.LogWarning($"Could not find private field 'entries' on {databaseAsset.GetType().Name}.", databaseAsset);
            return;
        }

        IList list = entriesField.GetValue(databaseAsset) as IList;
        if (list == null)
        {
            Debug.LogWarning($"Field 'entries' on {databaseAsset.GetType().Name} is null or not a list.", databaseAsset);
            return;
        }

        List<object> sorted = new List<object>();
        for (int i = 0; i < list.Count; i++)
            sorted.Add(list[i]);

        sorted.Sort((x, y) =>
        {
            string idX = getIdFunc(x);
            string idY = getIdFunc(y);
            return idComparison(idX, idY);
        });

        Undo.RecordObject(databaseAsset, "Sort Database Entries");

        list.Clear();
        for (int i = 0; i < sorted.Count; i++)
            list.Add(sorted[i]);

        EditorUtility.SetDirty(databaseAsset);
        AssetDatabase.SaveAssets();
    }

    public static string GetPrefixBeforeUnderscore(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return string.Empty;

        int underscoreIndex = id.IndexOf('_');
        if (underscoreIndex <= 0)
            return id;

        return id.Substring(0, underscoreIndex);
    }

    public static string GetEntryId(object entry)
    {
        if (entry == null)
            return string.Empty;

        FieldInfo idField = entry.GetType().GetField(
            "id",
            BindingFlags.Instance | BindingFlags.NonPublic);

        if (idField == null)
            return string.Empty;

        object value = idField.GetValue(entry);
        return value as string ?? string.Empty;
    }
}