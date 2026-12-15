using Fusion;
using UnityEngine;

public enum MaterialType
{
    Wood,
    Liana,
    Fiber
}

public class PlayerInventory : NetworkBehaviour
{
    [Networked] public int Wood { get; private set; }
    [Networked] public int Liana { get; private set; }
    [Networked] public int Fiber { get; private set; }

    public event System.Action OnInventoryChanged;

    public void AddMaterial(MaterialType type, int amount)
    {
        switch (type)
        {
            case MaterialType.Wood:
                Wood += amount;
                break;
            case MaterialType.Liana:
                Liana += amount;
                break;
            case MaterialType.Fiber:
                Fiber += amount;
                break;
        }

        OnInventoryChanged?.Invoke();
    }

    public bool RemoveMaterial(MaterialType type, int amount)
    {
        int current = GetAmount(type);
        if (current < amount) return false;

        switch (type)
        {
            case MaterialType.Wood:
                Wood -= amount;
                break;
            case MaterialType.Liana:
                Liana -= amount;
                break;
            case MaterialType.Fiber:
                Fiber -= amount;
                break;
        }

        OnInventoryChanged?.Invoke();
        return true;
    }

    public int GetAmount(MaterialType type)
    {
        switch (type)
        {
            case MaterialType.Wood: return Wood;
            case MaterialType.Liana: return Liana;
            case MaterialType.Fiber: return Fiber;
            default: return 0;
        }
    }
}