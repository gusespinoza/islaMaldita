using Fusion;
using UnityEngine;

public class PlayerTool : NetworkBehaviour
{
    [Networked] public ToolType EquippedTool { get; private set; }

    [Header("Visuales en mano (hijos del socket de la mano, empiezan desactivados)")]
    [SerializeField] private GameObject axeVisual;
    [SerializeField] private GameObject macheteVisual;
    [SerializeField] private GameObject hammerVisual;

    private ToolType _lastRenderedTool = ToolType.None;

    public void EquipTool(ToolType type)
    {
        if (!Object.HasStateAuthority) return;
        EquippedTool = type;
    }

    public void DropTool()
    {
        if (!Object.HasStateAuthority) return;
        EquippedTool = ToolType.None;
    }

    public override void Render()
    {
        if (_lastRenderedTool == EquippedTool) return;
        _lastRenderedTool = EquippedTool;
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (axeVisual != null) axeVisual.SetActive(EquippedTool == ToolType.Axe);
        if (macheteVisual != null) macheteVisual.SetActive(EquippedTool == ToolType.Machete);
        if (hammerVisual != null) hammerVisual.SetActive(EquippedTool == ToolType.Hammer);
    }
}