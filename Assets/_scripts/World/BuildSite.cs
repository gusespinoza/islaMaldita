using Fusion;
using UnityEngine;



[System.Serializable]
public class MaterialPileVisual
{
    public MaterialType Type;
    public GameObject[] PileObjects;
}

[System.Serializable]
public class MaterialRequirement
{
    public MaterialType Type;
    public int Amount;
}

[System.Serializable]
public class PlaneStage
{
    public string Name;
    public MaterialRequirement[] Requirements;
    public GameObject VisualToReveal;
}


namespace FusionDemo
{
    public class BuildSite : NetworkBehaviour, IInteractable
    {
        [SerializeField] private PlaneStage[] _stages;
        [SerializeField] private MaterialPileVisual[] _pileVisuals;

        [Networked] public int CurrentStageIndex { get; private set; }
        [Networked] private int _progressWood { get; set; }
        [Networked] private int _progressLiana { get; set; }
        [Networked] private int _progressFiber { get; set; }

        public bool IsReady { get; private set; }

        public override void Spawned()
        {
            IsReady = true;
        }



        public void Interact(NetworkRunner runner, PlayerRef playerInteracting)
        {
            if (!Object.HasStateAuthority || CurrentStageIndex >= _stages.Length) return;

            var playerObj = runner.GetPlayerObject(playerInteracting);
            if (playerObj == null || !playerObj.TryGetBehaviour<PlayerInventory>(out var inventory)) return;

            var stage = _stages[CurrentStageIndex];
            bool contributed = false;
            bool hasHammer = playerObj.TryGetBehaviour<PlayerTool>(out var tool) && tool.EquippedTool == ToolType.Hammer;

            foreach (var req in stage.Requirements)
            {
                int current = GetProgress(req.Type);
                int stillNeeded = req.Amount - current;
                if (stillNeeded <= 0) continue;

                int available = inventory.GetAmount(req.Type);
                int neededMaterials = hasHammer ? stillNeeded / 2 + stillNeeded % 2 : stillNeeded;
                int take = Mathf.Min(available, neededMaterials);

                if (take > 0 && inventory.RemoveMaterial(req.Type, take))
                {
                    // El último material puede completar una necesidad impar sin excederla.
                    int progress = hasHammer ? take + Mathf.Min(take, stillNeeded - take) : take;
                    SetProgress(req.Type, current + progress);
                    contributed = true;
                }
            }

            if (contributed) CheckStageComplete(stage);
        }

        private void CheckStageComplete(PlaneStage stage)
        {
            foreach (var req in stage.Requirements)
            {
                if (GetProgress(req.Type) < req.Amount) return;
            }

            ResetProgress();
            CurrentStageIndex++;
            Debug.Log($"Etapa '{stage.Name}' completada. Avanzando a etapa {CurrentStageIndex}.");

            if (CurrentStageIndex >= _stages.Length)
            {
                Debug.Log("¡Barco completo! Disparando Victory.");
                RoundManager.Instance?.TriggerVictoryBoat();
            }
        }

        private void ResetProgress()
        {
            _progressWood = 0;
            _progressLiana = 0;
            _progressFiber = 0;
        }

        private int GetProgress(MaterialType type) => type switch
        {
            MaterialType.Wood => _progressWood,
            MaterialType.Liana => _progressLiana,
            MaterialType.Fiber => _progressFiber,
            _ => 0
        };

        private void SetProgress(MaterialType type, int value)
        {
            switch (type)
            {
                case MaterialType.Wood: _progressWood = value; break;
                case MaterialType.Liana: _progressLiana = value; break;
                case MaterialType.Fiber: _progressFiber = value; break;
            }
        }

        // Se ejecuta en cada cliente, cada frame renderizado — revela visualmente
        // las partes del avión a medida que se completan etapas, de forma sincronizada
        // porque lee CurrentStageIndex, que Fusion ya mantiene actualizado en todos los clientes.
        public override void Render()
        {
            for (int i = 0; i < _stages.Length; i++)
            {
                if (_stages[i].VisualToReveal != null)
                {
                    _stages[i].VisualToReveal.SetActive(i < CurrentStageIndex);
                }
            }

            foreach (var pile in _pileVisuals)
            {
                int current = GetProgress(pile.Type);
                for (int i = 0; i < pile.PileObjects.Length; i++)
                {
                    pile.PileObjects[i].SetActive(i < current);
                }
            }
        }

        public void SabotageProgress()
        {
            if (_progressWood > 0) { _progressWood--; return; }
            if (_progressLiana > 0) { _progressLiana--; return; }
            if (_progressFiber > 0) { _progressFiber--; }
        }

        public float GetStageProgress01()
        {
            if (!IsReady || CurrentStageIndex >= _stages.Length) return 0f;

            var stage = _stages[CurrentStageIndex];
            if (stage.Requirements.Length == 0) return 0f;

            int totalNeeded = 0;
            int totalHave = 0;

            foreach (var req in stage.Requirements)
            {
                totalNeeded += req.Amount;
                totalHave += Mathf.Min(GetProgress(req.Type), req.Amount);
            }

            return totalNeeded > 0 ? (float)totalHave / totalNeeded : 0f;
        }
    }
}