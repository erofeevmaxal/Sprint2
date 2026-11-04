using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;

namespace Sprint2.Robots.Navigation
{
    public sealed class RobotRoute : IComponentData
    {
        public readonly List<Vector3> Points = new List<Vector3>();
        public int Next;
        public Vector3 Destination;
        public double NextRepath;
        public float Speed;
        public float StuckFor;
        public Vector3 PreviousPosition;

        public void Clear()
        {
            Points.Clear();
            Next = 0;
            NextRepath = 0;
            Speed = 0;
            StuckFor = 0;
        }
    }
}
