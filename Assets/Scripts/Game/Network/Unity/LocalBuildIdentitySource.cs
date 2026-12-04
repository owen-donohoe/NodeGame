using NodeWar.Contracts;

namespace NodeWar.Network
{
    public sealed class LocalBuildIdentitySource : IBuildIdentitySource
    {
        public BuildIdentity Current => LocalBuildIdentity.Current;
    }
}
