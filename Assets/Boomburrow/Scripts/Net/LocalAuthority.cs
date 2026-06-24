using UnityEngine;

namespace Boomburrow
{
    /// <summary>Local shot resolver used by hotseat play.</summary>
    public sealed class LocalAuthority : MonoBehaviour, INetworkAuthority
    {
        public ShotResult ResolveShot(in ShotRequest request, MatchSimContext context)
        {
            return MatchResolver.Resolve(request, context);
        }
    }
}
