namespace NodeWar.Contracts
{
    /// <summary>The wire version shared by the client serializer and server allocator.</summary>
    public static class ProtocolVersion
    {
        // Bump for packet layout or match-setup semantics changes, including GameCommand's wire layout.
        public const ushort Current = 7;
    }
}
