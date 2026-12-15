using Fusion;
using TMPro;
using UnityEngine;

namespace FusionDemo {
  public class PlayerUsernameLabel : NetworkBehaviour {
    [Networked] private NetworkString<_32> _username { get; set; }

    [SerializeField] private TMP_Text _usernameText;
    [SerializeField] private PlayerColor _playerColor;

    public void SetUsernameLabel(string username) {
      _username = username;
    }

    private void OnEnable() {
      if (_playerColor != null) {
        _playerColor.OnColorChanged += ReactToColorChange;
      }
    }

    private void OnDisable() {
      if (_playerColor != null) {
        _playerColor.OnColorChanged -= ReactToColorChange;
      }
    }

    public override void Spawned() {
      if (_usernameText != null) {
        _usernameText.SetText(_username.ToString());
      }
    }

    private void ReactToColorChange(Color color) {
      if (_usernameText != null) {
        _usernameText.color = color;
      }
    }
  }
}