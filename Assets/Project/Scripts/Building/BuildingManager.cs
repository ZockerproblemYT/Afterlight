using UnityEngine;

public class BuildingManager : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Steuert das Building-Radialmenü und die aktive Platzierung. Dieses Feld ersetzt die alte doppelte Menülogik im BuildingManager.")]
    public RadialInventory radialInventory;

    [Header("Legacy References")]
    [SerializeField, HideInInspector] private BuildingMenuUI buildingMenu;
    [SerializeField, HideInInspector] private BuildingPlacer buildingPlacer;
    [SerializeField, HideInInspector] private PlayerStats playerStats;

    private void Awake()
    {
        if (radialInventory == null)
            radialInventory = FindFirstObjectByType<RadialInventory>();
    }

    public void CancelPlacement()
    {
        if (radialInventory != null)
        {
            radialInventory.CancelActivePlacement();
            return;
        }

        if (buildingPlacer != null && buildingPlacer.IsPlacing)
            buildingPlacer.CancelPlacement();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (radialInventory == null)
            radialInventory = GetComponent<RadialInventory>();

        if (radialInventory != null)
        {
            buildingMenu = radialInventory.buildingMenuUI;
            buildingPlacer = radialInventory.buildingPlacer;
            playerStats = radialInventory.playerStats;
        }
    }
#endif
}
