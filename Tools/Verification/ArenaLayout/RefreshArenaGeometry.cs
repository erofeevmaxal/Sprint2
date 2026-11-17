using System.Collections.Generic;
using System.Linq;
using Sprint2.Editor;
using UnityEditor;
using UnityEngine;

public static class RefreshArenaGeometry
{
    public static string Run()
    {
        string folder = "Assets/Game/Arena/Assets/";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Arena.prefab");
        var ring = LayoutGeometry.Ring(LayoutGeometry.Perimeter(), 0.7f, out var inner);
        var perimeter = prefab.transform.Find("Perimeter").GetComponent<MeshFilter>().sharedMesh;
        Replace(perimeter, ring);
        Replace(prefab.transform.Find("Perimeter").GetComponent<MeshCollider>().sharedMesh, ArenaColliderGeometry.CreateMesh(perimeter));
        Replace(prefab.transform.Find("Floor").GetComponent<MeshFilter>().sharedMesh, LayoutGeometry.Polygon(inner));
        Replace(prefab.transform.Find("Grid").GetComponent<MeshFilter>().sharedMesh, LayoutGeometry.Grid(inner));
        AssetDatabase.SaveAssets();
        TerritoryViewAssets.RebuildPaintedCells();
        ArenaNavigationAssets.Rebuild();
        AssetDatabase.SaveAssets();
        return "Refreshed geometry buffers and rebuilt dependent assets.";
    }

    private static void Replace(Mesh target, Mesh source)
    {
        target.Clear();
        target.vertices = source.vertices;
        target.triangles = source.triangles;
        target.RecalculateNormals();
        target.RecalculateBounds();
        target.UploadMeshData(false);
        EditorUtility.SetDirty(target);
        Object.DestroyImmediate(source);
    }
}
