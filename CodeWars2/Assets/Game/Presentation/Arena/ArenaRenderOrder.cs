namespace Sprint2.Presentation.Arena
{
    public static class ArenaRenderOrder
    {
        public const string Field = "Arena Field";
        public const string Cells = "Arena Cells";
        public const string Zones = "Arena Zones";
        public const string Objects = "Arena Objects";
        public const string RaisedAbilities = "Raised Abilities";

        // The arena camera faces +Z. Keep physical bodies in the XY plane at Z = 0.
        public const float FloorDepth = 0.3f;
        public const float GridDepth = 0.25f;
        public const float CellDepth = 0.2f;
        public const float ZoneDepth = 0.15f;
        public const float WallDepth = 0.1f;
    }
}
