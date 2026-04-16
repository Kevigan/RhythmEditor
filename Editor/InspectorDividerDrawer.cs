#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(InspectorDividerAttribute))]
public class InspectorDividerDrawer : DecoratorDrawer
{
    public override float GetHeight()
    {
        var divider = (InspectorDividerAttribute)attribute;
        return divider.padding * 2 + divider.thickness;
    }

    public override void OnGUI(Rect position)
    {
        var divider = (InspectorDividerAttribute)attribute;

        Rect lineRect = new Rect(
            position.x,
            position.y + divider.padding,
            position.width,
            divider.thickness
        );

        EditorGUI.DrawRect(lineRect, new Color(0.3f, 0.3f, 0.3f, 1f));
    }
}
#endif