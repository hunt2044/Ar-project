using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARGlobe
{
    /// <summary>
    /// Chay tren Manager. Moi 0.2 giay (unscaled), neu view hien tai la L3:
    /// lay toa do lat/lon cua tung vung trong scope tu regions.json,
    /// chuyen sang huong co cau qua GlobeView.LatLonToLocal + TransformDirection,
    /// chon vung co tich vo lon nhat voi huong glob-trung tam -> camera.
    /// Neu > 0.25 va khac vung hien tai, goi LayerManager.SetLegendRegion.
    /// Bo qua khi tracking bi mat. Khong quay hoac chuyen dich gi ca.
    /// </summary>
    [RequireComponent(typeof(LayerManager))]
    public class RegionFacingTracker : MonoBehaviour
    {
        [Tooltip("Khoang cach cap nhat (giay).")]
        public float interval = 0.2f;

        LayerManager _layerManager;
        GlobeView _globeView;
        Camera _cam;
        Dictionary<string, Vector3> _regionDirs = new Dictionary<string, Vector3>();
        string _currentRegion;
        float _timer;

        void Awake()
        {
            _layerManager = GetComponent<LayerManager>();
            _globeView = FindObjectOfType<GlobeView>();
            _cam = Camera.main;
        }

        void Update()
        {
            _timer += Time.unscaledDeltaTime;
            if (_timer < interval) return;
            _timer = 0f;

            if (_layerManager == null || _globeView == null || _cam == null) return;

            var view = _layerManager.CurrentView;
            if (view == null || view.id != "L3") return;

            // bo qua neu tracking bi mat (khong co ImageTarget hoat dong)
            if (!IsTrackingFound()) return;

            var globeCenter = _globeView.transform.position;
            var toCamera = (_cam.transform.position - globeCenter).normalized;

            string bestRegion = "";
            float bestDot = 0.25f; // ng thap nhat de chap nhan

            foreach (var regionId in _layerManager.LegendRegionScope())
            {
                Vector3 dir;
                if (!_regionDirs.TryGetValue(regionId, out dir))
                {
                    var region = FindRegion(regionId);
                    if (region == null) continue;
                    var local = _globeView.LatLonToLocal(region.lat, region.lon);
                    dir = _globeView.transform.TransformDirection(local).normalized;
                    _regionDirs[regionId] = dir;
                }

                float d = Vector3.Dot(dir, toCamera);
                if (d > bestDot)
                {
                    bestDot = d;
                    bestRegion = regionId;
                }
            }

            if (!string.IsNullOrEmpty(bestRegion) && bestRegion != _currentRegion)
            {
                _currentRegion = bestRegion;
                _layerManager.SetLegendRegion(_currentRegion);
            }
        }

        bool IsTrackingFound()
        {
            var it = FindObjectOfType<Vuforia.ImageTargetBehaviour>();
            return it != null; // khong co ImageTarget hoat dong -> coi nhu tracking mat
        }

        Region FindRegion(string id)
        {
            if (DataStore.Regions == null) return null;
            foreach (var r in DataStore.Regions)
                if (r.id == id) return r;
            return null;
        }
    }
}
