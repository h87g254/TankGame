using System.Collections.Generic;
using UnityEngine;

namespace Boomburrow
{
    /// <summary>Scene references used by spawned network objects.</summary>
    public sealed class NetworkSceneRefs : MonoBehaviour
    {
        public static NetworkSceneRefs Instance { get; private set; }

        public DestructibleTerrain terrain;
        public AimController aim;
        public CameraDirector cameraDirector;
        public ProjectileView projectilePrefab;
        public List<WeaponDefinition> weapons = new List<WeaponDefinition>();

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
