using UnityEngine;
using UnityEngine.UI;
using GILES;

[pb_Gizmo(typeof(Graphic))] // Applies to all UI elements
public class pb_Gizmo_Graphic : pb_Gizmo
{
    void Start()
    {
        // Optional: assign an icon material if you have one
        icon = pb_BuiltinResource.GetMaterial(pb_BuiltinResource.mat_CameraGizmo);
    }

    void OnDrawGizmos()
    {
        Graphic graphic = trs.GetComponent<Graphic>();
        if (graphic == null) return;

        RectTransform rt = graphic.GetComponent<RectTransform>();
        if (rt == null) return;

        // Draw rectangle around UI element
        Gizmos.color = Color.cyan;
        Vector3[] corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        for (int i = 0; i < 4; i++)
            Gizmos.DrawLine(corners[i], corners[(i + 1) % 4]);

        // Draw pivot arrow
        Vector3 pivotWorldPos = rt.position;
        Vector3 pivotDir = rt.TransformDirection(Vector3.up) * 0.5f; // Up arrow
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(pivotWorldPos, pivotWorldPos + pivotDir);
    }
}
