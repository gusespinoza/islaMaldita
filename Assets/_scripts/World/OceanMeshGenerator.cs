using UnityEngine;
using UnityEditor;

[RequireComponent(typeof(MeshFilter))]
public class OceanMeshGenerator : MonoBehaviour
{
    [Header("Tamaño del océano (en unidades de mundo)")]
    public float width = 400f;
    public float length = 400f;

    [Header("Subdivisiones (más = más suave, más costo)")]
    [Range(2, 200)] public int subdivisionsX = 100;
    [Range(2, 200)] public int subdivisionsZ = 100;

    public void GenerateMesh()
    {
        Mesh mesh = new Mesh();
        mesh.name = "OceanMesh_Generated";
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; // por si supera 65k vértices

        int vertsX = subdivisionsX + 1;
        int vertsZ = subdivisionsZ + 1;

        Vector3[] vertices = new Vector3[vertsX * vertsZ];
        Vector2[] uvs = new Vector2[vertsX * vertsZ];
        int[] triangles = new int[subdivisionsX * subdivisionsZ * 6];

        float halfW = width * 0.5f;
        float halfL = length * 0.5f;

        for (int z = 0; z < vertsZ; z++)
        {
            for (int x = 0; x < vertsX; x++)
            {
                int i = z * vertsX + x;
                float xPos = (x / (float)subdivisionsX) * width - halfW;
                float zPos = (z / (float)subdivisionsZ) * length - halfL;
                vertices[i] = new Vector3(xPos, 0f, zPos);
                uvs[i] = new Vector2(x / (float)subdivisionsX, z / (float)subdivisionsZ);
            }
        }

        int t = 0;
        for (int z = 0; z < subdivisionsZ; z++)
        {
            for (int x = 0; x < subdivisionsX; x++)
            {
                int i = z * vertsX + x;

                triangles[t++] = i;
                triangles[t++] = i + vertsX;
                triangles[t++] = i + 1;

                triangles[t++] = i + 1;
                triangles[t++] = i + vertsX;
                triangles[t++] = i + vertsX + 1;
            }
        }

        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();

        #if UNITY_EDITOR
            if (!AssetDatabase.IsValidFolder("Assets/_Meshes"))
                AssetDatabase.CreateFolder("Assets", "_Meshes");

            string path = "Assets/_Meshes/OceanMesh_Generated.asset";
            Mesh existingAsset = AssetDatabase.LoadAssetAtPath<Mesh>(path);

            if (existingAsset != null)
            {
                EditorUtility.CopySerialized(mesh, existingAsset);
                GetComponent<MeshFilter>().sharedMesh = existingAsset;
                Debug.Log("Malla actualizada: " + path + " | Tangentes: " + existingAsset.tangents.Length + " | Vértices: " + existingAsset.vertexCount);
            }
            else
            {
                AssetDatabase.CreateAsset(mesh, path);
                GetComponent<MeshFilter>().sharedMesh = mesh;
                Debug.Log("Malla creada: " + path + " | Tangentes: " + mesh.tangents.Length + " | Vértices: " + mesh.vertexCount);
            }
            AssetDatabase.SaveAssets();
        #endif
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(OceanMeshGenerator))]
public class OceanMeshGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        OceanMeshGenerator generator = (OceanMeshGenerator)target;
        if (GUILayout.Button("Generar Malla"))
        {
            generator.GenerateMesh();
        }
    }
}
#endif