using System.Collections.Generic;
using UnityEngine;

/// <summary>Shows in VR which buildings the mobile player has cursed, and how far the village has fallen.</summary>
public class CurseVisualizer : MonoBehaviour
{
    public List<GameObject> curseableHouses;
    public GameObject curseEffectSystem;
    public GameObject particleSystemForVillageStatus;
    public GameObject Trail_One;
    public GameObject Trail_Two;
    public GameObject Trail_Three;
    public GameObject Trail_Four;
    public GameObject particleLights;
    public GameObject treeParticleSystem;
    public GameObject gaugeBall;
    public bool villagePranked;
    public bool villageHalfPranked;

    private const float LevelPerCurse = 0.25f;

    private GameObject[] trails;
    private bool[] cursed;
    private LiquidVolumeFX.LiquidVolume gauge;

    private void Start()
    {
        trails = new[] { Trail_One, Trail_Two, Trail_Three, Trail_Four };
        cursed = new bool[trails.Length];
        gauge = gaugeBall.GetComponent<LiquidVolumeFX.LiquidVolume>();
    }

    private void Update()
    {
        // The curse string always holds every cursed house, so a reconnect cannot make this miss one.
        string curses = vrClient.cl.getCurse();
        for (int i = 0; i < cursed.Length; i++)
        {
            if (curses[i] == '1' && !cursed[i])
                Curse(i);
        }
    }

    private void Curse(int house)
    {
        cursed[house] = true;
        Instantiate(curseEffectSystem, curseableHouses[house].transform.position, Quaternion.identity);
        particleSystemForVillageStatus.SetActive(true);
        particleLights.SetActive(true);
        trails[house].SetActive(true);

        gauge.level += LevelPerCurse;
        villageHalfPranked = gauge.level >= 0.5f;
        if (gauge.level >= 0.99f)
        {
            villagePranked = true;
            treeParticleSystem.SetActive(true);
        }
    }
}