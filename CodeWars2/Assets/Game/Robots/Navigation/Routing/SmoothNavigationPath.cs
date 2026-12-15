using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Sprint2.Robots.Navigation
{
    public static class SmoothNavigationPath
    {
        // NavMesh is stored in XZ; gameplay and physics stay in XY.
        public static Vector3 ToNav(Vector3 point) => new Vector3(point.x, 0, point.y);
        public static Vector3 ToGame(Vector3 point) => new Vector3(point.x, point.z, 0);

        public static bool Build(Vector3 start, Vector3 target, float stopDistance, List<Vector3> result,
            float endpointTolerance = 0.05f)
        {
            result.Clear();
            if (!NavMesh.SamplePosition(ToNav(start), out var from, 0.8f, NavMesh.AllAreas)) return false;
            // The target's center can be blocked (a building); only accept a nearby
            // reachable endpoint if it actually lies within the requested distance.
            if (!NavMesh.SamplePosition(ToNav(target), out var to, Mathf.Max(0.8f, stopDistance + endpointTolerance), NavMesh.AllAreas)) return false;
            if (Vector3.Distance(to.position, ToNav(target)) > stopDistance + endpointTolerance) return false;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path)
                || path.status != NavMeshPathStatus.PathComplete) return false;
            var corners = path.corners;
            // A shortest path touches obstacle boundaries. Move its bends into
            // free space before rounding, so the curve cannot cut through a wall.
            for (int i = 1; i < corners.Length - 1; i++)
            {
                var incoming = (corners[i - 1] - corners[i]).normalized;
                var outgoing = (corners[i + 1] - corners[i]).normalized;
                var away = -(incoming + outgoing).normalized;
                for (float padding = 0.8f; padding >= 0.025f; padding *= 0.5f)
                {
                    bool moved = false;
                    for (int direction = 0; direction < 16; direction++)
                    {
                        float angle = (direction % 2 == 0 ? direction : -direction) * 22.5f;
                        var candidate = corners[i] + Quaternion.Euler(0, angle, 0) * away * padding;
                        if (!NavMesh.SamplePosition(candidate, out var hit, 0.02f, NavMesh.AllAreas)
                            || Vector3.Distance(hit.position, candidate) > 0.02f) continue;
                        if (!Clear(corners[i - 1], candidate) || !Clear(candidate, corners[i + 1])) continue;
                        corners[i] = candidate;
                        moved = true;
                        break;
                    }
                    if (moved) break;
                }
            }
            result.Add(ToGame(from.position));
            for (int i = 1; i < corners.Length - 1; i++)
            {
                var corner = corners[i];
                float trim = Mathf.Min(1.2f, Vector3.Distance(corners[i - 1], corner) * 0.4f,
                    Vector3.Distance(corners[i + 1], corner) * 0.4f);
                bool rounded = false;
                for (int attempt = 0; attempt < 8; attempt++, trim *= 0.5f)
                {
                    var a = corner + (corners[i - 1] - corner).normalized * trim;
                    var b = corner + (corners[i + 1] - corner).normalized * trim;
                    var arc = new List<Vector3> { a };
                    bool clear = Clear(ToNav(result[result.Count - 1]), a);
                    for (int step = 1; step <= 12 && clear; step++)
                    {
                        float t = step / 12f;
                        var sample = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * corner + t * t * b;
                        clear = NavMesh.SamplePosition(sample, out var hit, 0.015f, NavMesh.AllAreas)
                            && Vector3.Distance(sample, hit.position) < 0.015f
                            && Clear(arc[arc.Count - 1], sample);
                        arc.Add(sample);
                    }
                    if (!clear) continue;
                    foreach (var sample in arc) result.Add(ToGame(sample));
                    rounded = true;
                    break;
                }
                // Near a wall there may be room for the original NavMesh corner only.
                if (!rounded) result.Add(ToGame(corner));
            }
            result.Add(ToGame(to.position));
            return true;
        }

        private static bool Clear(Vector3 a, Vector3 b)
        {
            // NavMesh corners lie on polygon edges; sample them onto the surface
            // before raycasting to avoid classifying a boundary start as outside.
            return NavMesh.SamplePosition(a, out var from, 0.05f, NavMesh.AllAreas)
                && NavMesh.SamplePosition(b, out var to, 0.05f, NavMesh.AllAreas)
                && !NavMesh.Raycast(from.position, to.position, out _, NavMesh.AllAreas);
        }
    }
}
