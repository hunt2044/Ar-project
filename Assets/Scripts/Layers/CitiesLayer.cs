using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARGlobe
{
    /// <summary>
    /// L3: cham do thi tren be mat qua cau.
    /// - Neu DataStore.CityFilter == "sgk": chi tao cham co sgk == 1, level = city.sgk_level,
    ///   mau/ban kinh theo CityLevelSet cua city.region_sgk (match theo level, khong tinh lai tu dan so,
    ///   khong su dung cityOverrides). Bo cham neu muc cua no thieu trong tap cua vung.
    /// - Nguoc lai: duong dan cu (Lesson.cityLevels / layers.json levels + nguong dan so).
    /// Dot duoc dat o child cua Globe qua "CitiesLayer" root, localPosition = dir * (radius + 0.002).
    /// Mua cham co CityRef de Task D raycast duoc.
    /// </summary>
    public class CitiesLayer : IGlobeLayer
    {
        class Entry
        {
            public int level;
            public string region;      // region_sgk cua thanh pho (duong dan sgk)
            public GameObject dot;
            public GameObject label;
        }

        readonly LayerDef _def;
        readonly GlobeView _view;
        readonly Material _dotMaterial;
        readonly GameObject _labelPrefab;
        readonly int _labelMaxLevel;
        readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();
        readonly List<LegendItem> _legend = new List<LegendItem>();
        readonly List<Entry> _entries = new List<Entry>();
        GameObject _root;

        // vung (region_sgk) -> (level -> muc chu giai) cua cac cham dang hien, sap theo level
        readonly Dictionary<string, SortedDictionary<int, LegendItem>> _usedByRegion =
            new Dictionary<string, SortedDictionary<int, LegendItem>>();

        public CitiesLayer(LayerDef def, GlobeView view, Material dotMaterial, GameObject labelPrefab, int labelMaxLevel)
        {
            _def = def;
            _view = view;
            _dotMaterial = dotMaterial;
            _labelPrefab = labelPrefab;
            _labelMaxLevel = labelMaxLevel;
            RebuildLegend(def.levels);
        }

        public string Id { get { return _def.id; } }
        public string Title { get { return _def.title; } }

        /// <summary>Chu giai mac dinh tu layers.json (duong dan cu).</summary>
        public IList<LegendItem> Legend { get { return _legend; } }

        void RebuildLegend(CityLevel[] levels)
        {
            _legend.Clear();
            if (levels != null)
                foreach (var lv in levels) _legend.Add(new LegendItem(DataStore.ParseColor(lv.color), lv.label));
        }

        Material MatFor(string colorHex)
        {
            Material m;
            if (_mats.TryGetValue(colorHex, out m)) return m;
            m = _dotMaterial != null ? new Material(_dotMaterial) : new Material(Shader.Find("Unlit/Color"));
            m.color = DataStore.ParseColor(colorHex);
            _mats[colorHex] = m;
            return m;
        }

        bool ShouldUseSgk()
        {
            return string.Equals(DataStore.CityFilter, "sgk", StringComparison.OrdinalIgnoreCase);
        }

        public void Show(LayerContext ctx)
        {
            Hide();
            _root = new GameObject("CitiesLayer");
            _root.transform.SetParent(_view.globe.transform, false);

            bool useSgk = ShouldUseSgk();

            CityLevel[] levels = null;
            if (!useSgk)
            {
                var lesson = ctx.lesson;
                bool custom = lesson != null && lesson.cityLevels != null && lesson.cityLevels.Length > 0;
                levels = custom ? lesson.cityLevels : _def.levels;
            }

            RebuildLegend(levels);
            _usedByRegion.Clear();

            var overrides = new Dictionary<string, int>();
            if (!useSgk)
            {
                var lesson = ctx.lesson;
                if (lesson != null && lesson.cityOverrides != null)
                    foreach (var o in lesson.cityOverrides) overrides[o.name] = o.level;
            }

            int shown = 0;
            int skippedMissingLevel = 0;

            foreach (var city in DataStore.Cities)
            {
                int level;
                CityLevel lv = null;

                if (useSgk)
                {
                    if (city.sgk != 1) continue;
                    if (!ctx.scope.Contains(city.region_sgk)) continue;

                    level = city.sgk_level;
                    // lay tap chuyen muc cua vung thanh pho, match theo level
                    var set = DataStore.FindCityLevelSet(city.region_sgk);
                    if (set != null && set.levels != null)
                    {
                        foreach (var s in set.levels)
                            if (s.level == level) { lv = s; break; }
                    }
                    if (lv == null)
                    {
                        skippedMissingLevel++;
                        continue;
                    }
                }
                else
                {
                    if (!ctx.scope.Contains(city.region_sgk)) continue;
                    level = ResolveLevel(city, levels, overrides);
                    if (level <= 0) continue;
                    lv = levels[Mathf.Clamp(level, 1, levels.Length) - 1];
                }

                var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                dot.name = city.name;
                dot.transform.SetParent(_root.transform, false);
                Vector3 dir = _view.LatLonToLocal(city.lat, city.lon).normalized;
                dot.transform.localPosition = dir * (_view.radius + 0.002f);
                dot.transform.localScale = Vector3.one * (lv.radius * 2f);
                var rend = dot.GetComponent<Renderer>();
                rend.sharedMaterial = MatFor(lv.color);
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
                dot.AddComponent<CityRef>().city = city;

                GameObject label = null;
                if (_labelPrefab != null && level <= _labelMaxLevel)
                {
                    label = UnityEngine.Object.Instantiate(_labelPrefab, _root.transform);
                    label.transform.localPosition = dir * (_view.radius + 0.03f);
                    SetLabelText(label, string.IsNullOrEmpty(city.name_vi) ? city.name : city.name_vi);
                    if (label.GetComponent<Billboard>() == null) label.AddComponent<Billboard>();
                }

                // ghi nhan muc da dung, TACH THEO VUNG (chu giai L3 chi hien muc cua 1 vung)
                string regionKey = city.region_sgk ?? "";
                SortedDictionary<int, LegendItem> used;
                if (!_usedByRegion.TryGetValue(regionKey, out used))
                {
                    used = new SortedDictionary<int, LegendItem>();
                    _usedByRegion[regionKey] = used;
                }
                if (!used.ContainsKey(level))
                    used[level] = new LegendItem(DataStore.ParseColor(lv.color), lv.label);

                _entries.Add(new Entry { level = level, region = city.region_sgk, dot = dot, label = label });
                shown++;
            }

            Debug.LogFormat("CitiesLayer.Show: hien {0} cham{1}", shown,
                skippedMissingLevel > 0 ? ", bo " + skippedMissingLevel + " cham thieu muc" : "");
        }

        /// <summary>Chu giai cua MOT vung: chi cac nhom co it nhat 1 cham dang hien, theo thu tu level.
        /// Vung rong / khong co cham -> danh sach rong.</summary>
        public List<LegendItem> GetLegendItems(string region)
        {
            var list = new List<LegendItem>();
            SortedDictionary<int, LegendItem> used;
            if (!string.IsNullOrEmpty(region) && _usedByRegion.TryGetValue(region, out used))
                list.AddRange(used.Values);
            return list;
        }

        /// <summary>Duong dan cu (khong theo vung): chu giai tu layers.json / bai hoc.</summary>
        public List<LegendItem> GetLegendItems()
        {
            return new List<LegendItem>(_legend);
        }

        /// <summary>Muc cua mot thanh pho (duong dan cu): uu tien ghi de theo SGK, neu khong thi theo nguong dan so.
        /// 0 = khong hien.</summary>
        static int ResolveLevel(City city, CityLevel[] levels, Dictionary<string, int> overrides)
        {
            int ov;
            if (overrides.TryGetValue(city.name, out ov)) return ov;
            if (levels != null)
                foreach (var lv in levels)                       // levels sap giam dan theo min
                    if (city.population >= lv.min) return lv.level;
            return 0;                                        // thap hon muc cuoi
        }

        /// <summary>Goi khi zoom: chi hien do thi co level <= maxLevel.</summary>
        public void SetDetail(int maxLevel)
        {
            foreach (var e in _entries)
            {
                bool on = e.level <= maxLevel;
                if (e.dot != null) e.dot.SetActive(on);
                if (e.label != null) e.label.SetActive(on);
            }
        }

        public void Hide()
        {
            _entries.Clear();
            _usedByRegion.Clear();
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null;
        }

        //--------------------------------------------------------------------
        // nhan (TextMesh hoac TextMeshPro qua reflection)
        //--------------------------------------------------------------------
        static void SetLabelText(GameObject go, string text)
        {
            var tm = go.GetComponentInChildren<TextMesh>();
            if (tm != null) { tm.text = text; return; }
            foreach (var c in go.GetComponentsInChildren<Component>())
            {
                if (c == null) continue;
                var t = c.GetType();
                if (t.Name == "TextMeshPro" || t.Name == "TextMeshProUGUI")
                {
                    var p = t.GetProperty("text");
                    if (p != null) { p.SetValue(c, text, null); return; }
                }
            }
        }
    }
}
