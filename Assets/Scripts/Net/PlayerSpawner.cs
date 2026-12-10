using Photon.Pun;
using UnityEngine;
using HorrorTag.Movement;

namespace HorrorTag.Net
{
    /// One per scene (Lobby and every map). Moves your rig to a spawn point and creates your networked avatar.
    public class PlayerSpawner : MonoBehaviour
    {
        public string avatarPrefabName = "NetworkedAvatar";   // must live in a Resources folder
        public Transform[] spawnPoints;

        void Start()
        {
            if (!PhotonNetwork.InRoom) { Debug.LogWarning("PlayerSpawner: not in a room. Use GameNetwork with Offline Test Mode, or start from the Lobby scene."); return; }
            var rig = GorillaLocomotion.Instance;
            if (rig == null)
            {
                Debug.LogError("PlayerSpawner: GorillaLocomotion is missing from the PlayerRig.");
                return;
            }
            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                var sp = spawnPoints[(PhotonNetwork.LocalPlayer.ActorNumber - 1) % spawnPoints.Length];
                rig.Teleport(sp.position);
                rig.transform.rotation = Quaternion.Euler(0, sp.eulerAngles.y, 0);
            }
            PhotonNetwork.Instantiate(avatarPrefabName, rig.head.position, Quaternion.identity);
        }
    }
}
