using UnityEngine;

public sealed class WinterForestPalette : ScriptableObject
{
    public GameObject[] spruce;
    public GameObject[] birch;
    public GameObject[] ash;
    public GameObject[] shrubs;
    public GameObject[] grassTufts;
    public GameObject[] rocks;
    public TerrainLayer forestGrass;
    public TerrainLayer forestTrail;
    public Material stationTimber;
    public Material stationRoof;
    public Material terrainMaterial;
    [Header("City")]
    public GameObject citySidewalk;
    public GameObject cityStreetlamp;
    public GameObject[] cityHouses;
    public AudioClip[] pavedSteps;
}
