using Sprint2.Arena.Zones;
using UnityEngine;

namespace Sprint2.Editor
{
    public static class ZoneBorderMesh
    {
        public static void Update(ArenaZoneConfig config)
        {
            var mesh = config.BorderMesh;
            if (mesh == null) return;

            float inner = config.SideCells * 0.5f + ZoneBounds.BorderOutset;
            float outer = inner + config.BorderWidth;
            mesh.Clear();
            mesh.vertices = new[]
            {
                new Vector3(-outer, -outer), new Vector3(-outer, outer),
                new Vector3(outer, outer), new Vector3(outer, -outer),
                new Vector3(-inner, -inner), new Vector3(-inner, inner),
                new Vector3(inner, inner), new Vector3(inner, -inner)
            };
            mesh.triangles = new[]
            {
                0, 1, 5, 0, 5, 4,
                1, 2, 6, 1, 6, 5,
                2, 3, 7, 2, 7, 6,
                3, 0, 4, 3, 4, 7
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            UnityEditor.EditorUtility.SetDirty(mesh);
        }
    }
}
