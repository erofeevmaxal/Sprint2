using System;
using UnityEngine;

namespace Sprint2.Arena
{
    [Serializable]
    public struct ArenaWallShape
    {
        public Vector2 A;
        public Vector2 B;
        public float Radius;
    }

    public sealed class ArenaDefinition : ScriptableObject
    {
        public float CellSize = 1;
        public Vector2[] Outline;
        public ArenaWallShape[] Walls;
    }
}
