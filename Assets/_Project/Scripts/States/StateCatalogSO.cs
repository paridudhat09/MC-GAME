using System.Collections.Generic;
using UnityEngine;

namespace ScrapRecyclingFactoryTycoon.States
{
    /// <summary>
    /// Runtime catalog holding all 36 Indian state ScriptableObjects, loaded from Resources.
    /// StateProgressionManager uses this to look up state data by ID or unlock order.
    /// </summary>
    [CreateAssetMenu(fileName = "StateCatalog", menuName = "ScrapRecyclingFactoryTycoon/State Catalog")]
    public class StateCatalogSO : ScriptableObject
    {
        public List<IndianStateSO> states = new List<IndianStateSO>();
    }
}
