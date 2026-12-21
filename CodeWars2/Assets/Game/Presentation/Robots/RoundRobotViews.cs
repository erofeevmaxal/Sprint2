using System.Collections.Generic;
using Sprint2.Robots;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Presentation.Robots
{
    public sealed class RoundRobotViews : MonoBehaviour
    {
        public RobotEntityView RobotPrefab;
        private readonly List<RobotEntityView> added = new();
        private World world;
        private EntityQuery query;
        private int? rosterOrder;
        private RobotEntityView[] initial;

        private void Awake()
        {
            initial = GetComponentsInChildren<RobotEntityView>(true);
            foreach (var view in initial) view.gameObject.SetActive(false);
        }

        private void Update()
        {
            var current = World.DefaultGameObjectInjectionWorld;
            if (current == null || !current.IsCreated) return;
            if (world != current)
            {
                if (world != null && world.IsCreated) query.Dispose();
                foreach (var view in added) Destroy(view.gameObject);
                added.Clear();
                world = current;
                query = world.EntityManager.CreateEntityQuery(ComponentType.ReadOnly<RobotIdentity>());
                rosterOrder = null;
            }

            // Player and slot are assigned at spawn and remain fixed for this robot.
            int order = query.GetCombinedComponentOrderVersion(false);
            if (rosterOrder == order) return;
            rosterOrder = order;
            using var robots = query.ToComponentDataArray<RobotIdentity>(Unity.Collections.Allocator.Temp);
            for (int i = added.Count - 1; i >= 0; i--)
            {
                var view = added[i];
                bool found = false;
                foreach (var robot in robots)
                    if (view.Player == robot.Player && view.Slot == robot.Slot) { found = true; break; }
                if (found) continue;
                Destroy(view.gameObject);
                added.RemoveAt(i);
            }
            foreach (var robot in robots)
            {
                bool found = false;
                foreach (var view in added)
                {
                    if (view.Player != robot.Player || view.Slot != robot.Slot) continue;
                    found = true;
                    break;
                }
                if (found) continue;
                var addedView = Instantiate(RobotPrefab, transform);
                addedView.Player = robot.Player;
                addedView.Slot = robot.Slot;
                added.Add(addedView);
            }
        }

        private void OnDestroy()
        {
            if (world != null && world.IsCreated) query.Dispose();
        }
    }
}
