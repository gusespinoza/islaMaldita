using Fusion;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum RoundPhase { Harvest, Voting, Resolution }
public enum MatchState { Lobby, Playing, VictoryBoat, VictoryCaught, GameOverEruption }

public class RoundManager : NetworkBehaviour
{
    public static RoundManager Instance { get; private set; }

    [SerializeField] private int _traitorCount = 1;
    [SerializeField] private float _harvestPhaseDuration = 300f;
    [SerializeField] private float _votingPhaseDuration = 20f;
    [SerializeField] private int _minPlayersToStart = 6; // partidas pensadas para 6-10

    [Header("Partida / Erupción")]
    public float EruptionTotalDuration = 1500f; // ~25 min, valor inicial a ajustar en playtest

    private HashSet<PlayerRef> _traitors = new HashSet<PlayerRef>();
    private HashSet<NetworkId> _reportedBodyIds = new HashSet<NetworkId>();

    [Networked] public RoundPhase CurrentPhase { get; private set; }
    [Networked] private TickTimer _phaseTimer { get; set; }
    [Networked] private int _traitorEliminated { get; set; }

    [Networked] public MatchState State { get; private set; }
    [Networked] public float EruptionTimeRemaining { get; private set; }
    [Networked] public PlayerRef LastReporter { get; private set; } // quién encontró/reportó el último cuerpo, para mostrar en el HUD
    [Networked] private TickTimer _lobbyCountdownTimer { get; set; }

    [SerializeField] private float _lobbyCountdownDuration = 3f;

    public event System.Action OnPhaseChanged;
    public event System.Action<MatchState> OnMatchEnded; // para que cámara/VFX/pantalla final se enganchen sin acoplarse acá

    public bool IsReady { get; private set; }

    public float HarvestPhaseDuration => _harvestPhaseDuration;
    public int MinPlayersToStart => _minPlayersToStart;

    private void Awake()
    {
        Instance = this;
    }

    public override void Spawned()
    {
        IsReady = true;
        State = MatchState.Lobby;
        EruptionTimeRemaining = EruptionTotalDuration;
    }

    // La UI de la sala de espera consulta esto para habilitar/deshabilitar el botón
    // de iniciar (mostrado solo si Object.HasStateAuthority, o sea, en el cliente Host).
    public bool CanStartMatch => Runner.ActivePlayers.Count() >= _minPlayersToStart;

    public void StartMatch()
    {
        if (!Object.HasStateAuthority || State != MatchState.Lobby) return;
        if (!CanStartMatch) return;

        AssignRoles();
        State = MatchState.Playing;
        StartPhase(RoundPhase.Harvest);
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority) return;

        if (State == MatchState.Lobby)
        {
            HandleLobbyCountdown();
            return;
        }

        if (State != MatchState.Playing) return;

        if (CurrentPhase == RoundPhase.Harvest)
        {
            EruptionTimeRemaining -= Runner.DeltaTime;
            if (EruptionTimeRemaining <= 0f)
            {
                TriggerGameOver();
                return;
            }
        }

        if (_phaseTimer.Expired(Runner))
        {
            HandlePhaseTimerExpired();
        }
    }

    private void HandleLobbyCountdown()
    {
        bool canStart = CanStartMatch;

        if (canStart && !_lobbyCountdownTimer.IsRunning)
        {
            _lobbyCountdownTimer = TickTimer.CreateFromSeconds(Runner, _lobbyCountdownDuration);
        }
        else if (!canStart && _lobbyCountdownTimer.IsRunning)
        {
            _lobbyCountdownTimer = TickTimer.None; // alguien se fue antes de tiempo, se cancela la cuenta regresiva
        }

        if (_lobbyCountdownTimer.Expired(Runner))
        {
            StartMatch();
        }
    }

    // Para que el HUD muestre "empieza en 3... 2... 1"; null mientras no hay cuenta regresiva activa.
    public float? LobbyCountdownRemaining => _lobbyCountdownTimer.RemainingTime(Runner);

    private void HandlePhaseTimerExpired()
    {
        switch (CurrentPhase)
        {
            case RoundPhase.Harvest:
                StartPhase(RoundPhase.Voting);
                break;
            case RoundPhase.Voting:
                ResolveVoting();
                break;
            // Resolution no usa timer propio: ResolveVoting resuelve todo directo
            // y transiciona a Harvest de nuevo o termina la partida.
        }
    }

    public void AssignRoles()
    {
        if (!Object.HasStateAuthority) return;

        var players = Runner.ActivePlayers.ToList();
        var shuffled = players.OrderBy(_ => Random.value).ToList();
        _traitors = shuffled.Take(_traitorCount).ToHashSet();

        foreach (var player in players)
        {
            var playerObj = Runner.GetPlayerObject(player);
            if (playerObj != null && playerObj.TryGetBehaviour<PlayerRole>(out var role))
            {
                bool isTraitor = _traitors.Contains(player);
                role.RPC_AssignRole(isTraitor, player);
            }
        }

        Debug.Log($"Roles asignados. Traidores: {_traitorCount}");
    }

    private void StartPhase(RoundPhase phase)
    {
        CurrentPhase = phase;
        if (phase == RoundPhase.Harvest) _reportedBodyIds.Clear();

        float duration = phase == RoundPhase.Harvest ? _harvestPhaseDuration : _votingPhaseDuration;
        _phaseTimer = TickTimer.CreateFromSeconds(Runner, duration);
        Debug.Log($"Fase iniciada: {phase} (durará {duration} seg)");
        OnPhaseChanged?.Invoke();
    }

    public bool IsPlayerTraitor(PlayerRef player) => _traitors.Contains(player);

    public void RegisterTraitorAction()
    {
        _traitorEliminated++;
    }

    public int GetTraitorActions() => _traitorEliminated;

    private void ResolveVoting()
    {
        var votingSystem = FindFirstObjectByType<VotingSystem>();
        if (votingSystem == null) return;

        var mostVoted = votingSystem.GetMostVoted();

        if (mostVoted == PlayerRef.None)
        {
            Debug.Log("Nadie votó. Nadie es expulsado.");
            votingSystem.ResetVotes();
            StartPhase(RoundPhase.Harvest);
            return;
        }

        bool wasTraitor = IsPlayerTraitor(mostVoted);
        Debug.Log($"Jugador expulsado: {mostVoted}. ¿Era el traidor? {wasTraitor}");

        // Asunción de la conversación anterior: un voto errado igual elimina a esa
        // persona (estilo clásico). Si no era tu intención, avísame y lo cambiamos.
        EliminatePlayer(mostVoted);
        votingSystem.ResetVotes();

        if (wasTraitor)
        {
            TriggerVictoryCaught();
        }
        else
        {
            StartPhase(RoundPhase.Harvest);
        }
    }

    private void EliminatePlayer(PlayerRef player)
    {
        var playerObj = Runner.GetPlayerObject(player);
        if (playerObj != null && playerObj.TryGetBehaviour<PlayerHealth>(out var health))
        {
            health.Eliminate(); // mismo camino que usa PlayerSabotage; el cuerpo se spawnea ahí adentro
        }
        else
        {
            Debug.LogWarning($"No se encontró PlayerHealth para {player} al intentar eliminarlo por votación.");
        }
    }

    public float GetRemainingTime()
    {
        if (!IsReady) return 0f;
        return _phaseTimer.RemainingTime(Runner) ?? 0f;
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_ReportBody(PlayerRef reporter, NetworkId bodyId)
    {
        if (CurrentPhase != RoundPhase.Harvest) return; // ya se está votando, ignora
        if (!CanReportBody(bodyId)) return;

        LastReporter = reporter;
        StartPhase(RoundPhase.Voting); // corta el timer de ronda actual; EruptionTimeRemaining queda donde iba (se pausa solo, por el chequeo de fase en FixedUpdateNetwork)
    }

    private bool CanReportBody(NetworkId bodyId)
    {
        if (_reportedBodyIds.Contains(bodyId)) return false;
        if (!Runner.TryFindObject(bodyId, out _)) return false; // cuerpo inexistente o ya despawneado
        _reportedBodyIds.Add(bodyId);
        return true;
    }

    private void TriggerGameOver()
    {
        State = MatchState.GameOverEruption;
        Debug.Log("La erupción llegó primero. Gana la maldición.");
        OnMatchEnded?.Invoke(State);
    }

    private void TriggerVictoryCaught()
    {
        State = MatchState.VictoryCaught;
        Debug.Log("¡Encontraron al Maldito! Ganan los sobrevivientes.");
        OnMatchEnded?.Invoke(State);
    }

    // Llamar esto desde BuildSite cuando el barco quede completo.
    public void TriggerVictoryBoat()
    {
        if (State != MatchState.Playing) return; // la partida ya terminó por otra vía
        State = MatchState.VictoryBoat;
        Debug.Log("¡Barco completo! Escapan de la isla.");
        OnMatchEnded?.Invoke(State);
    }
}