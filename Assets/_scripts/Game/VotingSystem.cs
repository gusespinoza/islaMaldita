using Fusion;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class VotingSystem : NetworkBehaviour
{
    private Dictionary<PlayerRef, int> _votes = new Dictionary<PlayerRef, int>();
    private HashSet<PlayerRef> _playersWhoVoted = new HashSet<PlayerRef>();

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    public void RPC_Vote(PlayerRef votedFor, RpcInfo info = default)
    {
        var voter = info.Source;

        if (_playersWhoVoted.Contains(voter))
        {
            Debug.Log($"Jugador {voter} ya votó, ignorando voto duplicado.");
            return;
        }

        _playersWhoVoted.Add(voter);

        if (!_votes.ContainsKey(votedFor))
            _votes[votedFor] = 0;

        _votes[votedFor]++;
        Debug.Log($"Voto registrado: {voter} votó a {votedFor}. Total de {votedFor}: {_votes[votedFor]}");
    }

    public PlayerRef GetMostVoted()
    {
        if (_votes.Count == 0) return PlayerRef.None;
        return _votes.OrderByDescending(x => x.Value).First().Key;
    }

    public void ResetVotes()
    {
        _votes.Clear();
        _playersWhoVoted.Clear();
    }
}