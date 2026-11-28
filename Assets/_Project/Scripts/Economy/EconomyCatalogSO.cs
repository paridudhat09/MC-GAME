using System.Collections.Generic;
using UnityEngine;

namespace ScrapRecyclingFactoryTycoon.Economy
{
    /// <summary>
    /// Resource-loaded economy catalog bundle so direct scene launches (Game/MainMenu)
    /// hydrate EconomyManager and OfflineEarningsManager cleanly without depending on Boot.unity.
    /// </summary>
    [CreateAssetMenu(fileName = "EconomyCatalog", menuName = "ScrapTycoon/Economy Catalog")]
    public class EconomyCatalogSO : ScriptableObject
    {
        public EconomyConfigSO config;
        public List<MachineDataSO> machines = new List<MachineDataSO>();
        public List<WorkerDataSO> workers = new List<WorkerDataSO>();
        public List<StageDataSO> stages = new List<StageDataSO>();
    }
}
