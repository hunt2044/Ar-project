using System.Collections.Generic;
using UnityEngine;

namespace ARGlobe
{
    /// <summary>
    /// Chay tren Manager. Moi 0.2 giay (unscaled), neu view hien tai la L3:
    /// lay lat/lon cua tung vung trong scope tu regions.json, doi sang huong LOCAL cua qua cau
    /// (GlobeView.LatLonToLocal, cache 1 lan), roi moi lan cap nhat moi doi sang huong the gioi
    /// bang transform hien tai cua qua cau (vi qua cau xoay khi keo).
    /// Chon vung co tich vo huong lon nhat voi huong tam qua cau -> camera.
    /// Neu > minFacing va khac vung hien tai, goi LayerManager.SetLegendRegion.
    /// Bo qua khi mat tracking. Khong quay hoac di chuyen gi ca.
    /// </summary>
    [RequireComponent(typeof(LayerManager))]
    public class RegionFacingTracker : MonoBehaviour
    {
        [Tooltip("Khoang cach cap nhat (giay).")]
        public float interval = 0.2f;
        [Tooltip("Tich vo huong toi thieu de coi la dang huong ve camera.")]
        [Range(0f, 1f)] public float minFacing = 0.25f;

        LayerManager _layerManager;
        GlobeView _globeView;
        Camera _cam;
        Vuforia.ObserverBehaviour _target;
        readonly Dictionary<string, Vector3> _localDirs = new Dictionary<string, Vector3>();
        string _currentRegion;
        string _lastViewId;
        float _timer;

        void Awake()
        {
            _layerManager = GetComponent<LayerManager>();
        }

        void Update()
        {
            if (_layerManager == null) return;

            var view = _layerManager.CurrentView;
            string viewId = view != null ? view.id : "";
            if (viewId != _lastViewId)
            {
                _lastViewId = viewId;
                _currentRegion = null;   // LayerManager co the da dat lai vung khi doi lop
                _timer = interval;       // cap nhat ngay khi vao L3
            }
            if (viewId != "L3") return;

            _timer += Time.unscaledDeltaTime;
            if (_timer < interval) return;
            _timer = 0f;

            if (!ResolveRefs()) return;
            if (!IsTracked()) return;

            Transform globe = _globeView.globe != null ? _globeView.globe.transform : _globeView.transform;
            Vector3 toCamera = _cam.transform.position - globe.position;
            if (toCamera.sqrMagnitude < 1e-10f) return;
            toCamera.Normalize();

            string bestRegion = null;
            float bestDot = minFacing;

            foreach (var regionId in _layerManager.LegendRegionScope())
            {
                Vector3 local;
                if (!_localDirs.TryGetValue(regionId, out local))
                {
                    var region = FindRegion(regionId);
                    if (region == null) continue;
                    local = _globeView.LatLonToLocal(region.lat, region.lon).normalized;
                    _localDirs[regionId] = local;
                }

                Vector3 worldDir = globe.TransformDirection(local).normalized;   // tinh lai moi lan
                float d = Vector3.Dot(worldDir, toCamera);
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

        bool ResolveRefs()
        {
            if (_globeView == null) _globeView = _layerManager.view != null ? _layerManager.view : FindFirstObjectByType<GlobeView>();
            if (_cam == null) _cam = Camera.main;
            if (_target == null) _target = FindFirstObjectByType<Vuforia.ImageTargetBehaviour>();
            return _globeView != null && _cam != null;
        }

        /// <summary>TRACKED hoac EXTENDED_TRACKED. Khong co ImageTarget (test trong Editor) -> coi nhu dang tracking.</summary>
        bool IsTracked()
        {
            if (_target == null) return true;
            var s = _target.TargetStatus.Status;
            return s == Vuforia.Status.TRACKED || s == Vuforia.Status.EXTENDED_TRACKED;
        }

        static Region FindRegion(string id)
        {
            if (DataStore.Regions == null) return null;
            foreach (var r in DataStore.Regions)
                if (r.id == id) return r;
            return null;
        }
    }
}
