using Fusion;
using UnityEngine;

namespace Boomburrow
{
    /// <summary>Starts a Photon Fusion Shared Mode room and spawns the local tank.</summary>
    public sealed class NetworkLauncher : MonoBehaviour
    {
        [Tooltip("NetworkObject prefab with NetworkTank + CritterUnit.")]
        public GameObject tankPrefab;
        [Tooltip("NetworkObject prefab with NetworkMatch.")]
        public GameObject matchPrefab;
        public string sessionName = "boomburrow";

        /// <summary>Room name passed in by the main menu.</summary>
        public static string PendingSession;

        public float[] spawnX = { -14f, 14f };

        public string Status { get; private set; } = "";
        public bool Running { get; private set; }
        public bool Connecting { get; private set; }

        private NetworkRunner _runner;

        private void Start()
        {
            if (!string.IsNullOrEmpty(PendingSession))
            {
                sessionName = PendingSession;
                PendingSession = null;
                StartShared();
            }
        }

        /// <summary>Called by the connect panel.</summary>
        public void Connect(string room)
        {
            if (!string.IsNullOrWhiteSpace(room)) sessionName = room.Trim();
            StartShared();
        }

        // Most first-run connection failures are missing Photon App Id setup.
        private const string AppIdHint =
            "Couldn't start online.\nSet a free Photon App Id in  Tools ▸ Fusion ▸ Fusion Hub,  then retry.";

        private async void StartShared()
        {
            if (Connecting || Running) return;

            Connecting = true;
            Status = "Connecting…";

            _runner = gameObject.AddComponent<NetworkRunner>();
            _runner.ProvideInput = true;
            var sceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>();

            bool started = false;
            ShutdownReason failReason = default;
            try
            {
                var result = await _runner.StartGame(new StartGameArgs
                {
                    GameMode = GameMode.Shared,
                    SessionName = string.IsNullOrWhiteSpace(sessionName) ? "boomburrow" : sessionName,
                    SceneManager = sceneManager,
                    PlayerCount = 2 // 1v1 room cap.
                });
                started = result.Ok;
                failReason = result.ShutdownReason;
            }
            catch (System.Exception e)
            {
                // Invalid App Id setup often throws instead of returning a failed result.
                Connecting = false;
                Status = AppIdHint;
                Debug.LogError("[Boomburrow] Online start failed — usually a missing Photon App Id. " +
                               "Set one in Tools ▸ Fusion ▸ Fusion Hub (free at dashboard.photonengine.com).\n" + e);
                return;
            }

            Connecting = false;
            if (!started)
            {
                Status = FriendlyError(failReason);
                Debug.LogWarning("[Boomburrow] Online connect failed: " + failReason +
                                 " — on a first run, set a Photon App Id in Tools ▸ Fusion ▸ Fusion Hub.");
                return;
            }
            Running = true;
            Status = "Connected — spawning…";
            SpawnLocal();
        }

        /// <summary>Map Fusion shutdown reasons to player-facing messages.</summary>
        private static string FriendlyError(ShutdownReason reason)
        {
            string r = reason.ToString();
            if (r.Contains("Full")) return "Room is full — that match already has two players.";
            if (r.Contains("Auth") || r.Contains("AppId"))
                return "Invalid Photon App Id — re-check it in  Tools ▸ Fusion ▸ Fusion Hub.";
            if (r.Contains("Timeout") || r.Contains("Refused") || r.Contains("Connection"))
                return "Couldn't reach Photon Cloud — check your internet (and that a Photon App Id is set).";
            return "Couldn't connect (" + r + "). Check the Photon App Id in Fusion Hub.";
        }

        private void SpawnLocal()
        {
            int team = _runner.LocalPlayer.AsIndex % 2;
            float posX = team < spawnX.Length ? spawnX[team] : (team == 0 ? -14f : 14f);
            float angle = team == 0 ? 50f : 130f;

            if (_runner.IsSharedModeMasterClient && NetworkMatch.Instance == null && matchPrefab != null)
                _runner.Spawn(matchPrefab, Vector3.zero, Quaternion.identity, null);

            if (tankPrefab != null)
            {
                _runner.Spawn(tankPrefab, new Vector3(posX, 5f, 0f), Quaternion.identity, _runner.LocalPlayer,
                    (r, obj) =>
                    {
                        var t = obj.GetComponent<NetworkTank>();
                        if (t == null) return;
                        t.Team = team;
                        t.PosX = posX;
                        t.AimAngle = angle;
                        t.AimPower = 55f;
                        t.WeaponIndex = 0;
                    });
            }
        }
    }
}
