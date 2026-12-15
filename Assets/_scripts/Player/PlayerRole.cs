using Fusion;
using UnityEngine;

public class PlayerRole : NetworkBehaviour
{
    public bool IsTraitor { get; private set; }
    public event System.Action OnRoleAssigned;

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_AssignRole(bool isTraitor, [RpcTarget] PlayerRef target)
    {
        IsTraitor = isTraitor;
        Debug.Log($"Rol asignado. ¿Soy traidor? {IsTraitor}");
        OnRoleAssigned?.Invoke();
    }
}