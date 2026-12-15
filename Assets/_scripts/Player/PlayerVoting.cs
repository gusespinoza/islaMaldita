using Fusion;
using UnityEngine;

public class PlayerVoting : NetworkBehaviour
{
    [SerializeField] private float _voteRadius = 2f;
    private Collider[] _queryResult = new Collider[5];
    private NetworkButtons _prevInputButtons;

    public override void FixedUpdateNetwork()
    {
        if (GetInput<NetworkInputData>(out var input))
        {
            if (input.Buttons.WasPressed(_prevInputButtons, InputButton.Vote))
            {
                TryVote();
            }

            _prevInputButtons = input.Buttons;
        }
    }

    private void TryVote()
    {
        var roundManager = FindFirstObjectByType<RoundManager>();
        if (roundManager == null || roundManager.CurrentPhase != RoundPhase.Voting) return;

        var hits = Runner.GetPhysicsScene().OverlapSphere(
            transform.position, _voteRadius, _queryResult, -1, QueryTriggerInteraction.UseGlobal
        );

        for (int i = 0; i < hits && i < _queryResult.Length; i++)
        {
            if (_queryResult[i].TryGetComponent<PlayerRole>(out var role) && role.Object.InputAuthority != Object.InputAuthority)
            {
                var votingSystem = FindFirstObjectByType<VotingSystem>();
                if (votingSystem != null)
                {
                    votingSystem.RPC_Vote(role.Object.InputAuthority);
                }
                break;
            }
        }
    }
}