using System;
using UnityEngine;

namespace Sprint2.Presentation.Arena
{
    [Serializable]
    public struct CellVisual
    {
        public Vector2Int Coordinate;
        public int FirstVertex;
        public int VertexCount;
    }
}
