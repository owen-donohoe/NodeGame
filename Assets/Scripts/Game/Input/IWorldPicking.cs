namespace NodeWar.Input
{
    public interface IWorldPicking
    {
        int VillagerId(UnityEngine.Collider collider);
        int NodeId(UnityEngine.Collider collider);
        bool TryGetNodePosition(int nodeID, out UnityEngine.Vector3 position);
    }
}
