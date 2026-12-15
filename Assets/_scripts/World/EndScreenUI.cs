using Fusion;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EndScreenUI : MonoBehaviour
{
    [Header("Textos principales")]
    [SerializeField] private GameObject _panel; // el fondo oscuro + todo lo demás, colgando de este root
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _subtitleText;

    [Header("Colores según resultado")]
    [SerializeField] private Color _curseWinColor = new Color(0.8f, 0.2f, 0.15f);   // rojo/naranja
    [SerializeField] private Color _survivorsWinColor = new Color(0.3f, 0.75f, 0.4f); // verde/dorado

    [Header("Tarjetas de jugador")]
    [SerializeField] private Transform _playerCardsContainer; // el padre con Horizontal Layout Group
    [SerializeField] private GameObject _playerCardPrefab;    // prefab de una tarjeta

    [SerializeField] private float _cardStaggerDelay = 0.12f; // separación entre la aparición de cada tarjeta

    private NetworkRunner _runner;
    private RoundManager _roundManager;
    private CanvasGroup _panelCanvasGroup;

    private void Awake()
    {
        if (_panel != null)
        {
            _panel.SetActive(false);
            _panelCanvasGroup = _panel.GetComponent<CanvasGroup>();
            if (_panelCanvasGroup == null) _panelCanvasGroup = _panel.AddComponent<CanvasGroup>();
        }
    }

    // Llamado por MatchEndSequenceController una vez que la cámara/explosión terminaron su show
    // — esta pantalla ya NO se auto-muestra apenas termina la partida.
    public void ShowResult(MatchState result)
    {
        _runner = FindFirstObjectByType<NetworkRunner>();
        _roundManager = RoundManager.Instance;
        if (_roundManager == null) return;

        if (_panel != null)
        {
            _panel.SetActive(true);
            if (_panelCanvasGroup != null) StartCoroutine(FadeInPanel());
        }

        bool curseWon = result == MatchState.GameOverEruption;

        _titleText.color = curseWon ? _curseWinColor : _survivorsWinColor;
        _titleText.SetText(curseWon ? "¡LA MALDICIÓN GANÓ!" : (result == MatchState.VictoryBoat ? "¡ESCAPARON DE LA ISLA!" : "¡ENCONTRARON AL MALDITO!"));

        PlayerRef traitor = FindTraitor();
        _subtitleText.SetText(traitor != PlayerRef.None
            ? $"El Maldito era: {GetPlayerDisplayName(traitor)}"
            : "");

        BuildPlayerCards(traitor);
    }

    private IEnumerator FadeInPanel()
    {
        _panelCanvasGroup.alpha = 0f;
        float t = 0f;
        float duration = 0.25f;
        while (t < duration)
        {
            t += Time.deltaTime;
            _panelCanvasGroup.alpha = t / duration;
            yield return null;
        }
        _panelCanvasGroup.alpha = 1f;
    }

    private PlayerRef FindTraitor()
    {
        if (_runner == null) return PlayerRef.None;

        foreach (var player in _runner.ActivePlayers)
        {
            if (_roundManager.IsPlayerTraitor(player)) return player;
        }

        return PlayerRef.None;
    }

    private void BuildPlayerCards(PlayerRef traitor)
    {
        if (_playerCardsContainer == null || _playerCardPrefab == null || _runner == null) return;

        foreach (Transform child in _playerCardsContainer)
        {
            Destroy(child.gameObject);
        }

        int index = 0;
        foreach (var player in _runner.ActivePlayers)
        {
            var card = Instantiate(_playerCardPrefab, _playerCardsContainer);
            var cardUI = card.GetComponent<PlayerResultCard>();
            if (cardUI == null) continue;

            bool isTraitor = player == traitor;
            bool isEliminated = IsPlayerEliminated(player);
            cardUI.Setup(GetPlayerDisplayName(player), isTraitor, isEliminated);
            cardUI.PlayAppearAnimation(index * _cardStaggerDelay);
            index++;
        }
    }

    private bool IsPlayerEliminated(PlayerRef player)
    {
        var playerObj = _runner.GetPlayerObject(player);
        if (playerObj != null && playerObj.TryGetBehaviour<PlayerHealth>(out var health))
        {
            return health.IsEliminated;
        }
        return false;
    }

    private string GetPlayerDisplayName(PlayerRef player)
    {
        // TODO: conectar con nombres reales una vez que revisemos la personalización de personajes.
        return $"Jugador {player.PlayerId}";
    }
}