using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace ARGlobe
{
    /// <summary>
    /// Dieu phoi cac layer quan sat (observation views).
    /// Thay duoc Ap dung bai hoc (lessons.json): UI goi SetView(viewId) de chon 1 lop
    /// trong observation_views.json; khong tu dong quay qua cau va khong thay doi goc nhin.
    /// ApLesson duoc giu lai de thich hop voi code cu, danh dau [Obsolete].
    /// </summary>
    public class LayerManager : MonoBehaviour
    {
        public GlobeView view;
        [Header("Layer thanh pho (L3)")]
        public Material cityDotMaterial;        // material Unlit/Color
        public GameObject cityLabelPrefab;      // prefab nhan 3D (tuy chon)
        public int labelMaxLevel = 2;           // chi hien nhan cho do thi level <= gia tri nay

        [Header("Scope tint (L3)")]
        public Color scopeTintColor = new Color(0.91f, 0.87f, 0.78f); // #E9DFC7

        public event Action<ObservationView> ViewChanged;          // da doi lop
        public event Action LegendChanged;                         // da doi vung chu giai (L3)
        public event Action<string[]> PanelsChanged;               // vi du ["L5"] (giu lai de thich hop)

        readonly Dictionary<string, IGlobeLayer> _layers = new Dictionary<string, IGlobeLayer>();
        readonly HashSet<string> _activeObjects = new HashSet<string>();
        readonly LayerContext _ctx = new LayerContext();
        string _fillId = "";
        string _currentViewId = "";
        string _legendRegion = "";

        /// <summary>Danh sach cac lop quan sat tu observation_views.json.</summary>
        public IReadOnlyList<ObservationView> Views => DataStore.Views ?? Array.Empty<ObservationView>();

        /// <summary>ID lop dang chon (mac dinh defaultViewId).</summary>
        public string CurrentViewId => string.IsNullOrEmpty(_currentViewId) ? defaultViewId : _currentViewId;

        /// <summary>Lop dang chon.</summary>
        public ObservationView CurrentView
        {
            get
            {
                if (DataStore.Views == null) return null;
                foreach (var v in DataStore.Views)
                    if (v.id == CurrentViewId) return v;
                return null;
            }
        }

        /// <summary>Lop mac dinh duoc ap dung o Start neu chua goi SetView.</summary>
        public string defaultViewId = "L0";

        /// <summary>Vung hien thi chu giai L3 (region_sgk).</summary>
        public string LegendRegion => _legendRegion;

        bool _started;

        void Awake()
        {
            DataStore.Load();
            _ctx.view = view;
            foreach (var d in DataStore.LayerDefs)
            {
                if (d.type == "cities")
                    _layers[d.id] = new CitiesLayer(d, view, cityDotMaterial, cityLabelPrefab, labelMaxLevel);
                else
                    _layers[d.id] = new FillLayer(d);
            }
        }

        void Start()
        {
            if (!_started)
            {
                _started = true;
                if (Views.Count > 0 && string.IsNullOrEmpty(_currentViewId))
                    SetView(defaultViewId);
            }
        }

        //--------------------------------------------------------------------
        // public API - quan sat
        //--------------------------------------------------------------------

        /// <summary>Ap dung mot observation view: fill + objects + scope + parallels.
        /// Xoa chon, khong goi controller.FocusOn, khong thay doi bat ki transform nao.</summary>
        public void SetView(string viewId)
        {
            if (string.IsNullOrEmpty(viewId)) return;
            var v = FindView(viewId);
            if (v == null)
            {
                Debug.LogWarning("Khong tim thay observation view: " + viewId);
                return;
            }

            // xoa chon + doi tuong cu
            ClearSelection();
            foreach (var id in _activeObjects) { var o = GetLayer(id); if (o != null) o.Hide(); }
            _activeObjects.Clear();

            _currentViewId = v.id;
            _fillId = v.fill ?? "";
            _ctx.lesson = null;
            _ctx.scope = new HashSet<string>(v.scope ?? new string[0]);
            if (v.objects != null) foreach (var id in v.objects) _activeObjects.Add(id);

            Repaint();

            if (ViewChanged != null) ViewChanged(v);
        }

        /// <summary>Doi vung chu giai L3 (chi gui LegendChanged khi thuc su thay doi).</summary>
        public void SetLegendRegion(string regionId)
        {
            if (_legendRegion == regionId) return;
            _legendRegion = regionId ?? "";
            if (LegendChanged != null) LegendChanged();
        }

        /// <summary>Chu giai cho vung hien tai.</summary>
        public LegendData GetLegend()
        {
            var view = CurrentView;
            if (view == null) return new LegendData { title = "", items = new List<LegendItem>() };

            var data = new LegendData { title = view.label, note = "", source = "" };

            var fill = GetLayer(_fillId);
            var fillLayer = fill as FillLayer;

            // L3: tu CityLevelSet cua LegendRegion
            if (_fillId == "SCOPE_TINT")
            {
                string setTitle = "", setSource = "", setNote = "";
                var set = DataStore.FindCityLevelSet(_legendRegion);
                if (set != null)
                {
                    setTitle = set.legendTitle;
                    setSource = set.sourceRef;
                    setNote = set.legendNote;
                }
                var cityLayer = GetLayer("L3") as CitiesLayer;
                var items = cityLayer != null ? cityLayer.GetLegendItems() : new List<LegendItem>();
                if (items.Count == 0)
                    items.Add(new LegendItem(DataStore.ParseColor("#C9B6DE"), "Khong co du lieu"));
                data.title = string.IsNullOrEmpty(setTitle) ? view.label : setTitle;
                data.source = setSource;
                data.note = setNote;
                data.items = items;
                return data;
            }
            // category: cac muc; them "Chua co du lieu" neu co quoc gia trong pham vi bo thuoc loai nao
            if (fillLayer != null && fillLayer.HasCats)
            {
                data.items = fillLayer.GetLegendItems();
                if (fillLayer.HasNoDataInScope(_ctx))
                    data.items.Add(new LegendItem(fillLayer.NoDataColor, "Khong co du lieu"));
                return data;
            }

            // region (L0): mau chua luc + vi tuyen dac biet
            data.items = new List<LegendItem>
            {
                new LegendItem(fillLayer != null ? fillLayer.RegionColor : DataStore.ParseColor("#2F9E8F"), "Chua luc"),
                new LegendItem(DataStore.ParseColor(_fillId == "L0" ? "#FFD866" : "#2F9E8F"), "Vi tuyen dac biet")
            };
            data.source = DataStore.ParallelsRef;
            return data;
        }

        public IGlobeLayer GetLayer(string id)
        {
            IGlobeLayer l;
            return _layers.TryGetValue(id, out l) ? l : null;
        }

        //--------------------------------------------------------------------
        // thich hop: bai hoc (obsolete)
        //--------------------------------------------------------------------

        [Obsolete("Dung SetView(viewId) tu observation_views.json. ApplyLesson khong tu dong quay qua cau nua.")]
        public void ApplyLesson(int lessonNumber)
        {
            var l = DataStore.FindLesson(lessonNumber);
            if (l == null) { Debug.LogWarning("Khong co preset cho bai " + lessonNumber); return; }
            ApplyLesson(l);
        }

        [Obsolete("Dung SetView(viewId) tu observation_views.json. ApplyLesson khong tu dong quay qua cau nua.")]
        public void ApplyLesson(Lesson l)
        {
            if (l == null) return;
            foreach (var id in _activeObjects) { var o = GetLayer(id); if (o != null) o.Hide(); }
            _activeObjects.Clear();

            _currentViewId = "";
            _fillId = l.fill ?? "";
            _ctx.lesson = l;
            _ctx.scope = new HashSet<string>(l.scope ?? new string[0]);
            if (l.objects != null) foreach (var id in l.objects) _activeObjects.Add(id);

            Repaint();
            SetCityDetail(l.cityMaxLevel > 0 ? l.cityMaxLevel : int.MaxValue);

            // KHONG goi controller.FocusOn - khong tu dong quay qua cau.

            if (PanelsChanged != null) PanelsChanged(l.panels ?? new string[0]);
        }

        //--------------------------------------------------------------------
        // dieu khien thu cong (giu lai de thich hop)
        //--------------------------------------------------------------------

        public void SetScope(params string[] regions)
        {
            _ctx.lesson = null;
            _ctx.scope = new HashSet<string>(regions ?? new string[0]);
            Repaint();
        }

        public void SetFill(string layerId)
        {
            _currentViewId = "";
            _fillId = layerId ?? "";
            Repaint();
        }

        public void ToggleObject(string layerId, bool on)
        {
            var layer = GetLayer(layerId);
            if (layer == null) { Debug.LogWarning("Khong co layer " + layerId); return; }
            if (on) { _activeObjects.Add(layerId); layer.Show(_ctx); }
            else { _activeObjects.Remove(layerId); layer.Hide(); }
        }

        /// <summary>Goi khi zoom de an bot do thi nho.</summary>
        public void SetCityDetail(int maxLevel)
        {
            var c = GetLayer("L3") as CitiesLayer;
            if (c != null) c.SetDetail(maxLevel);
        }

        public void Highlight(int countryId) { view.SetHighlight(countryId); }

        public void ClearSelection()
        {
            if (view != null) view.SetHighlight(-1);
        }

        //--------------------------------------------------------------------
        // ve lai
        //--------------------------------------------------------------------

        void Repaint()
        {
            view.ClearPalette();
            var fill = GetLayer(_fillId);
            if (fill == null) { Debug.LogWarning("Khong co layer to mau " + _fillId); }
            else fill.Show(_ctx);
            view.Apply();

            bool parallels = _fillId == "L0" && CurrentView != null && CurrentView.parallels;
            view.ShowParallels(parallels);
            if (parallels && view != null)
            {
                var lats = new float[5];
                for (int i = 0; i < 5 && DataStore.Parallels != null && i < DataStore.Parallels.Length; i++)
                    lats[i] = DataStore.Parallels[i].lat;
                view.SetParallelLats(lats);
            }
            view.SetHighlight(-1);

            foreach (var id in _activeObjects)
            {
                var o = GetLayer(id);
                if (o != null) { o.Hide(); o.Show(_ctx); }
            }
        }

        ObservationView FindView(string id)
        {
            if (DataStore.Views == null) return null;
            foreach (var v in DataStore.Views)
                if (v.id == id) return v;
            return null;
        }

        /// <summary>Tra ve tap hop region_sgk dang hieu luc (de RegionFacingTracker lam tron vung).</summary>
        public IReadOnlyList<string> LegendRegionScope()
        {
            return new ReadOnlyCollection<string>(new List<string>(_ctx.scope));
        }
    }

    /// <summary>Ket qua chu giai tra ve bang GetLegend().</summary>
    [Serializable]
    public class LegendData
    {
        public string title;
        public List<LegendItem> items = new List<LegendItem>();
        public string note;
        public string source;
    }
}
