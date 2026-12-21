using System;
using System.Collections.Generic;
using System.IO;
using Sprint2.Match;
using Sprint2.Programming.Execution;
using Sprint2.Programming.Model;
using Sprint2.Programming.Rules;
using Sprint2.Robots;
using Sprint2.WorldObjects.Selection;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Sprint2.Multiplayer
{
    internal enum ActionType { Place, Assign, Remove, Signal, Markers, UpdateAll }

    [Serializable]
    internal sealed class PlayerOrder
    {
        public ActionType Action;
        public int Round, Index, Slot = -1;
        public int2 Cell;
        public float Angle;
        public string Program;
        public List<Waypoint> Points;
    }

    internal sealed class RemoteOrders
    {
        private readonly World world;
        private readonly RuleBook book = new();

        internal RemoteOrders(World world) => this.world = world;

        internal void Apply(BinaryReader reader, MatchState state)
        {
            var order = JsonUtility.FromJson<PlayerOrder>(reader.ReadString());
            if (!state.Running || order.Round != state.RoundNumber) return;

            var deployment = world.GetExistingSystemManaged<DeploymentSystem>();
            if (order.Action == ActionType.Signal)
            {
                if (order.Index is >= 0 and < 6)
                    world.GetExistingSystemManaged<ProgramExecutorSystem>().ToggleSignal(1, (SignalColor)order.Index);
                return;
            }
            if (order.Action == ActionType.Remove)
            {
                if (order.Slot >= 0) deployment.RemoveProgram(1, order.Slot);
                return;
            }

            var manager = world.EntityManager;
            using var query = manager.CreateEntityQuery(typeof(ObjectReferenceId));
            using var entities = query.ToEntityArray(Allocator.Temp);
            if (order.Action == ActionType.Markers || order.Slot >= 0)
            {
                // Only an explicit marker edit can remove targets used by running programs.
                if (order.Action == ActionType.Markers)
                    book.Points.RemoveAll(p => !order.Points.Exists(next => next.Id == p.Id && next.ObjectId == p.ObjectId));
                foreach (var point in order.Points)
                {
                    var current = book.Find(point.Id);
                    if (current == null || current.ObjectId != point.ObjectId)
                    {
                        if (current != null) book.Points.Remove(current);
                        current = point;
                        book.Points.Add(current);
                    }
                    current.Position = point.Position;
                    current.Vertices = point.Vertices;
                    if (current.IsObject)
                        foreach (var e in entities)
                            if (manager.GetComponentData<ObjectReferenceId>(e).Value == current.ObjectId)
                            {
                                current.Bound = e;
                                break;
                            }
                }
            }
            if (order.Action == ActionType.Markers) return;

            RobotProgram program = null;
            if (order.Slot >= 0)
            {
                var draft = JsonUtility.FromJson<RuleProgram>(order.Program);
                if (draft.Error(book) != null) return;
                program = RuleCompiler.Compile(draft, book);
            }
            if (order.Action == ActionType.Place && math.isfinite(order.Angle))
                deployment.Deploy(1, order.Index, order.Cell, order.Angle, order.Slot, program);
            else if (order.Action == ActionType.UpdateAll && program != null)
                deployment.UpdateAll(1, order.Slot, program);
            else if (order.Action == ActionType.Assign && program != null)
                foreach (var e in entities)
                {
                    if (!manager.HasComponent<RobotIdentity>(e)) continue;
                    var robot = manager.GetComponentData<RobotIdentity>(e);
                    if (robot.Player == 1 && robot.Slot == order.Index)
                        deployment.Assign(1, e, order.Slot, program);
                }
        }
    }
}
