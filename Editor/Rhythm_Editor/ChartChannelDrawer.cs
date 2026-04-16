using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(ChartChannel))]
public class ChartChannelDrawer : PropertyDrawer
{
    private static readonly KeyCode[] AllowedKeys =
    {
        KeyCode.Alpha1,
        KeyCode.Alpha2,
        KeyCode.Alpha3,
        KeyCode.Alpha4,
        KeyCode.Alpha5,
        KeyCode.Alpha6,
        KeyCode.Alpha7,
        KeyCode.Alpha8,
        KeyCode.Alpha9,
        KeyCode.A,
        KeyCode.B,
        KeyCode.C,
        KeyCode.D,
        KeyCode.E,
        KeyCode.F,
        KeyCode.G,
        KeyCode.H,
        KeyCode.I,
        KeyCode.J,
        KeyCode.K,
        KeyCode.L,
        KeyCode.M,
        KeyCode.N,
        KeyCode.O,
        KeyCode.P,
        KeyCode.Q,
        KeyCode.R,
        KeyCode.S,
        KeyCode.T,
        KeyCode.U,
        KeyCode.V,
        KeyCode.W,
        KeyCode.X,
        KeyCode.Y,
        KeyCode.Z
    };

    private static readonly string[] AllowedKeyNames =
    {
        "1",
        "2",
        "3",
        "4",
        "5",
        "6",
        "7",
        "8",
        "9",
        "A",
        "B",
        "C",
        "D",
        "E",
        "F",
        "G",
        "H",
        "I",
        "J",
        "K",
        "L",
        "M",
        "N",
        "O",
        "P",
        "Q",
        "R",
        "S",
        "T",
        "U",
        "V",
        "W",
        "X",
        "Y",
        "Z"
    };

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        SerializedProperty eventsProp = property.FindPropertyRelative("events");

        float height = EditorGUIUtility.singleLineHeight;

        if (!property.isExpanded)
            return height;

        height += EditorGUIUtility.standardVerticalSpacing + EditorGUIUtility.singleLineHeight;
        height += EditorGUIUtility.standardVerticalSpacing + EditorGUIUtility.singleLineHeight;
        height += EditorGUIUtility.standardVerticalSpacing + EditorGUIUtility.singleLineHeight;
        height += EditorGUIUtility.standardVerticalSpacing + EditorGUI.GetPropertyHeight(eventsProp, true);

        return height;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        SerializedProperty channelNameProp = property.FindPropertyRelative("channelName");
        SerializedProperty colorProp = property.FindPropertyRelative("color");
        SerializedProperty assignedKeyProp = property.FindPropertyRelative("assignedKey");
        SerializedProperty eventsProp = property.FindPropertyRelative("events");

        Rect rect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);

        property.isExpanded = EditorGUI.Foldout(rect, property.isExpanded, label, true);
        if (!property.isExpanded)
        {
            EditorGUI.EndProperty();
            return;
        }

        EditorGUI.indentLevel++;

        rect.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
        EditorGUI.PropertyField(rect, channelNameProp);

        rect.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
        EditorGUI.PropertyField(rect, colorProp);

        rect.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
        DrawAllowedKeyPopup(rect, assignedKeyProp, "Assigned Key");

        rect.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
        rect.height = EditorGUI.GetPropertyHeight(eventsProp, true);
        EditorGUI.PropertyField(rect, eventsProp, true);

        EditorGUI.indentLevel--;
        EditorGUI.EndProperty();
    }

    private void DrawAllowedKeyPopup(Rect rect, SerializedProperty assignedKeyProp, string label)
    {
        KeyCode currentKey = GetAssignedKeyFromProperty(assignedKeyProp);

        int currentIndex = 0;
        for (int i = 0; i < AllowedKeys.Length; i++)
        {
            if (AllowedKeys[i] == currentKey)
            {
                currentIndex = i;
                break;
            }
        }

        int newIndex = EditorGUI.Popup(rect, label, currentIndex, AllowedKeyNames);
        newIndex = Mathf.Clamp(newIndex, 0, AllowedKeys.Length - 1);

        assignedKeyProp.enumValueIndex = FindEnumIndex(assignedKeyProp, AllowedKeys[newIndex]);
    }

    private KeyCode GetAssignedKeyFromProperty(SerializedProperty property)
    {
        if (property == null)
            return KeyCode.None;

        string[] enumNames = property.enumNames;
        int index = property.enumValueIndex;

        if (index < 0 || index >= enumNames.Length)
            return KeyCode.None;

        if (System.Enum.TryParse(enumNames[index], out KeyCode keyCode))
            return keyCode;

        return KeyCode.None;
    }

    private int FindEnumIndex(SerializedProperty property, KeyCode keyCode)
    {
        if (property == null)
            return 0;

        string targetName = keyCode.ToString();
        string[] enumNames = property.enumNames;

        for (int i = 0; i < enumNames.Length; i++)
        {
            if (enumNames[i] == targetName)
                return i;
        }

        return 0;
    }
}