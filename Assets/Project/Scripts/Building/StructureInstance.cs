using UnityEngine;

public class StructureInstance : MonoBehaviour
{
    public StructureDefinition definition;
    public int teamId;
    public int ownerPlayerId;

    public int Tier => definition != null ? definition.tier : 0;
}
