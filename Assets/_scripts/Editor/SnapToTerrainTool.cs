#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public class SnapToTerrainTool
{
    [MenuItem("Tools/Snap Selection To Terrain %#g")] // Ctrl+Shift+G
    static void SnapToTerrain()
    {
        foreach (var t in Selection.transforms)
        {
            SnapRecursive(t);
        }
    }

    static void SnapRecursive(Transform t)
    {
        if (t.GetComponent<Renderer>() != null)
        {
            SnapSingle(t);
        }

        foreach (Transform child in t)
        {
            SnapRecursive(child);
        }
    }

    static void SnapSingle(Transform t)
    {
        Vector3 origin = t.position + Vector3.up * 50f;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 200f))
        {
            Undo.RecordObject(t, "Snap To Terrain");
            t.position = hit.point;

            // Alinea la inclinación a la pendiente del terreno (opcional, ver nota abajo)
            Vector3 up = hit.normal;
            Vector3 forward = Vector3.ProjectOnPlane(t.forward, up).normalized;
            if (forward.sqrMagnitude > 0.001f)
                t.rotation = Quaternion.LookRotation(forward, up);
        }
    }
}
#endif