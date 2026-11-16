using UnityEngine;
using ScrapTycoon.Core;

namespace ScrapTycoon.Game
{
    /// <summary>
    /// Transforms the background city skyline and sky/fog from smoggy gray to lush eco-green
    /// as the player's GreenScore rises from 0% to 100%.
    /// </summary>
    public class CitySkylineController : MonoBehaviour
    {
        public Renderer[] CityBuildings;
        public GameObject[] EcoTrees;
        public Camera MainCam;

        private Material _buildingMat;

        private void Start()
        {
            _buildingMat = Palette.CreateLitMaterial("CityBuildingMat", Palette.SkySmog, 0.2f, 0f);
            if (CityBuildings != null)
            {
                foreach (var r in CityBuildings)
                {
                    if (r != null) r.sharedMaterial = _buildingMat;
                }
            }
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged += RefreshCity;
            RefreshCity();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged -= RefreshCity;
        }

        public void RefreshCity()
        {
            float t = GameManager.Instance != null ? GameManager.Instance.GreenScore / 100f : 0.05f;

            if (MainCam != null)
            {
                MainCam.backgroundColor = Color.Lerp(Palette.SkySmog, Palette.SkyClean, t);
            }
            RenderSettings.fogColor = Color.Lerp(Palette.SkySmog, Palette.SkyClean, t);

            if (_buildingMat != null)
            {
                Color c = Color.Lerp(Palette.YardDirt, Palette.EcoGreen, t * 0.75f);
                if (_buildingMat.HasProperty("_BaseColor")) _buildingMat.SetColor("_BaseColor", c);
                else _buildingMat.color = c;
            }

            if (EcoTrees != null)
            {
                int visibleCount = Mathf.RoundToInt(t * EcoTrees.Length);
                for (int i = 0; i < EcoTrees.Length; i++)
                {
                    if (EcoTrees[i] != null)
                        EcoTrees[i].SetActive(i < visibleCount);
                }
            }
        }
    }
}
