using Fusion;
using UnityEngine;

public struct NetworkInputData : INetworkInput
{
    public Vector2 MoveDirection;
    public NetworkButtons Buttons;
}

public static class InputButton
{
    public const int Interact = 0;
    public const int Sabotage = 1;
    public const int Vote = 2;
    public const int Sprint = 3;
    public const int Jump = 4;
    public const int Crouch = 5;
}

public enum ToolType
{
    None,
    Axe,
    Machete,
    Hammer
}