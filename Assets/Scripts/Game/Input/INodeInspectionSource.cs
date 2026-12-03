namespace NodeWar.Input
{
    public interface INodeInspectionSource
    {
        event System.Action<int> NodeInspected;
    }
}
