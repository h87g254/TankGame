namespace Boomburrow
{
    /// <summary>Resolves shot requests for local or networked play.</summary>
    public interface INetworkAuthority
    {
        ShotResult ResolveShot(in ShotRequest request, MatchSimContext context);
    }
}
