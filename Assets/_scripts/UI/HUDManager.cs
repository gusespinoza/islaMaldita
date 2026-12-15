using Fusion;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HUDManager : MonoBehaviour
{
    [Header("Sala de espera")]
    [SerializeField] private GameObject _lobbyPanel;
    [SerializeField] private TMP_Text _lobbyStatusText;

    [Header("Partida")]
    [SerializeField] private TMP_Text _phaseText;
    [SerializeField] private TMP_Text _timerText;
    [SerializeField] private InventorySlot _woodSlot;
    [SerializeField] private InventorySlot _lianaSlot;
    [SerializeField] private InventorySlot _fiberSlot;
    [SerializeField] private TMP_Text _roleText;
    [SerializeField] private Slider _buildProgressSlider;

    [Header("Inventario - colores placeholder")]
    [SerializeField] private Color _woodPlaceholderColor = new Color(0.55f, 0.35f, 0.15f);  // café
    [SerializeField] private Color _lianaPlaceholderColor = new Color(0.25f, 0.55f, 0.2f);   // verde
    [SerializeField] private Color _fiberPlaceholderColor = new Color(0.85f, 0.75f, 0.4f);   // beige

    [System.Serializable]
    private class InventorySlot
    {
        public Image IconImage; // placeholder de color por ahora; luego se reemplaza por un sprite real
        public TMP_Text CountText;
    }

    private NetworkRunner _runner;
    private PlayerInventory _localInventory;
    private PlayerRole _localRole;
    private RoundManager _roundManager;

    private void Awake()
    {
        // Placeholders: se pintan una sola vez. El día que tengas sprites reales,
        // arrastra el sprite al IconImage de cada slot en el Inspector y borra este método.
        if (_woodSlot?.IconImage != null) _woodSlot.IconImage.color = _woodPlaceholderColor;
        if (_lianaSlot?.IconImage != null) _lianaSlot.IconImage.color = _lianaPlaceholderColor;
        if (_fiberSlot?.IconImage != null) _fiberSlot.IconImage.color = _fiberPlaceholderColor;
    }

    private void Update()
    {
        if (_runner == null)
        {
            _runner = FindFirstObjectByType<NetworkRunner>();
            if (_runner == null) return;
        }

        if (_localInventory == null || _localRole == null)
        {
            var playerObj = _runner.GetPlayerObject(_runner.LocalPlayer);
            if (playerObj != null)
            {
                playerObj.TryGetBehaviour(out _localInventory);
                playerObj.TryGetBehaviour(out _localRole);
            }
        }

        if (_roundManager == null)
        {
            _roundManager = FindFirstObjectByType<RoundManager>();
        }

        bool inLobby = _roundManager != null && _roundManager.IsReady && _roundManager.State == MatchState.Lobby;
        if (_lobbyPanel != null) _lobbyPanel.SetActive(inLobby);

        if (inLobby)
        {
            UpdateLobbyStatus();
            return; // mientras se espera, no tiene sentido actualizar fase/timer/inventario/rol
        }

        if (_localInventory != null)
        {
            if (_woodSlot?.CountText != null) _woodSlot.CountText.SetText(_localInventory.Wood.ToString());
            if (_lianaSlot?.CountText != null) _lianaSlot.CountText.SetText(_localInventory.Liana.ToString());
            if (_fiberSlot?.CountText != null) _fiberSlot.CountText.SetText(_localInventory.Fiber.ToString());
        }

        if (_localRole != null)
        {
            _roleText.SetText(_localRole.IsTraitor ? "Rol: MALDITO" : "Rol: Cooperativo");
        }

        if (_roundManager != null && _roundManager.IsReady)
        {
            _phaseText.SetText($"Fase: {_roundManager.CurrentPhase}");

            float remaining = _roundManager.GetRemainingTime();
            int minutes = Mathf.FloorToInt(remaining / 60f);
            int seconds = Mathf.FloorToInt(remaining % 60f);
            _timerText.SetText($"Timer: {minutes:00}:{seconds:00}");
        }

        var buildSite = FindFirstObjectByType<FusionDemo.BuildSite>();
        if (buildSite != null && _buildProgressSlider != null)
        {
            _buildProgressSlider.value = buildSite.GetStageProgress01();
        }
    }

    private void UpdateLobbyStatus()
    {
        if (_lobbyStatusText == null) return;

        int current = _runner.ActivePlayers.Count();
        int needed = _roundManager.MinPlayersToStart;
        float? countdown = _roundManager.LobbyCountdownRemaining;

        if (countdown.HasValue)
        {
            int secondsLeft = Mathf.CeilToInt(countdown.Value);
            _lobbyStatusText.SetText($"¡Listos! Empieza en {secondsLeft}...");
        }
        else
        {
            _lobbyStatusText.SetText($"Esperando jugadores: {current}/{needed}");
        }
    }
}