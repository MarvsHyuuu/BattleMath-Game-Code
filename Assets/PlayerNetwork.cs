using Unity.Netcode;
using UnityEngine;

public class PlayerNetwork : NetworkBehaviour
{
    public static PlayerNetwork LocalPlayer;

    public NetworkVariable<float> finishTime = new NetworkVariable<float>(
        0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server
    );

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
            LocalPlayer = this;
    }

    [ServerRpc]
    public void SubmitFinishTimeServerRpc(float time)
    {
        finishTime.Value = time;
        MultiplayerGameManager.Instance.RegisterFinishTime(OwnerClientId, time);
    }
}
