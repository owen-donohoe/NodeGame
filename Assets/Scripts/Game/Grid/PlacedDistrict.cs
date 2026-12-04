namespace NodeWar.Grid
{
    public enum PlacementRefusal
    {
        None,
        OffMap,
        BadTerrain,
        Overlap,
        NoOpenDoor,
        NoLink,
        CutsHome
    }

    public struct PlacedDistrict
    {
        public int Id, TypeId, X, Z, OwnerSeat;
    }
}
