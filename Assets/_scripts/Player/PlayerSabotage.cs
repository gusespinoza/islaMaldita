using Fusion;
using UnityEngine;

public class PlayerSabotage : NetworkBehaviour
{
    [SerializeField] private float _actionRadius = 2f;
    private Collider[] _queryResult = new Collider[5];
    private NetworkButtons _prevInputButtons;

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    public void RPC_RequestEliminate()
    {
        Debug.Log("RPC_RequestEliminate recibido en el servidor.");

        var roundManager = FindFirstObjectByType<RoundManager>();
        if (roundManager == null || roundManager.State != MatchState.Playing || !roundManager.IsPlayerTraitor(Object.InputAuthority))
        {
            Debug.LogWarning($"Jugador {Object.InputAuthority} intentó sabotear sin ser traidor o fuera de partida. Ignorado.");
            return;
        }

        Debug.Log("Verificación de traidor OK, buscando objetivos...");

        var hits = Runner.GetPhysicsScene().OverlapSphere(
            transform.position, _actionRadius, _queryResult, -1, QueryTriggerInteraction.UseGlobal
        );

        Debug.Log($"Objetivos encontrados: {hits}");

        for (int i = 0; i < hits && i < _queryResult.Length; i++)
        {
            if (_queryResult[i].TryGetComponent<PlayerHealth>(out var health) && health.Object.InputAuthority != Object.InputAuthority)
            {
                health.Eliminate();
                break;
            }
        }
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    public void RPC_RequestSabotageBuild(NetworkBehaviourId buildSiteId)
    {
        var roundManager = FindFirstObjectByType<RoundManager>();
        if (roundManager == null || roundManager.State != MatchState.Playing || !roundManager.IsPlayerTraitor(Object.InputAuthority)) return;

        if (Runner.TryFindBehaviour(buildSiteId, out FusionDemo.BuildSite site))
        {
            site.SabotageProgress();
        }
    }
    public override void FixedUpdateNetwork()
    {
        if (GetInput<NetworkInputData>(out var input))
        {
            if (input.Buttons.WasPressed(_prevInputButtons, InputButton.Sabotage))
            {
                Debug.Log("Tecla Q detectada, enviando RPC de sabotaje...");
                RPC_RequestEliminate();
            }

            _prevInputButtons = input.Buttons;
        }
    }
}