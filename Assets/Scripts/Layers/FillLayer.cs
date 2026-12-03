using System.Collections.Generic;
using UnityEngine;

namespace ARGlobe
{
    /// <summary>
    /// Layer to mau tung nuoc bang palette: L0 (chau luc), L1, L2 (4 muc), L4_EU, L4_ASIA (theo nhom).
    /// Toan bo quy tac (cot du lieu, nguong, mau, nhan chu giai) doc tu layers.json.
    /// Du lieu duoc dien tinh qua DataStore.Resolve(c) (display_as), nhung van to mau o ma ID goc c.id.
    /// </summary>
    public class FillLayer : IGlobeLayer
    {
        public const string NoDataLabel = "Chưa có dữ liệu";

        readonly LayerDef _def;
        readonly Color _noData;
        readonly Color _regionColor;
        readonly Color[] _binColors;
        readonly Color[] _catColors;
        readonly List<LegendItem> _legend = new List<LegendItem>();

        public FillLayer(LayerDef def)
        {
            _def = def;
            _noData = DataStore.ParseColor(string.IsNullOrEmpty(def.noDataColor) ? "#8E8E8E" : def.noDataColor);
            _regionColor = DataStore.ParseColor(string.IsNullOrEmpty(def.color) ? "#2F9E8F" : def.color);

            if (def.bins != null && def.bins.Length > 0)
            {
                _binColors = new Color[def.bins.Length];
                for (int i = 0; i < def.bins.Length; i++)
                {
                    _binColors[i] = DataStore.ParseColor(def.bins[i].color);
                    _legend.Add(new LegendItem(_binColors[i], def.bins[i].label));
                }
                // "Chua co du lieu" KHONG nam san o day: LayerManager chi them khi HasNoDataInScope == true
            }
            else if (def.cats != null && def.cats.Length > 0)
            {
                _catColors = new Color[def.cats.Length];
                for (int i = 0; i < def.cats.Length; i++)
                {
                    _catColors[i] = DataStore.ParseColor(def.cats[i].color);
                    _legend.Add(new LegendItem(_catColors[i], def.cats[i].label));
                }
            }
            else
            {
                _legend.Add(new LegendItem(_regionColor, def.title));
            }
        }

        public string Id { get { return _def.id; } }
        public string Title { get { return _def.title; } }
        public IList<LegendItem> Legend { get { return _legend; } }

        /// <summary>Co phai loai bins khong.</summary>
        public bool HasBins { get { return _def.bins != null && _def.bins.Length > 0; } }

        /// <summary>Co phai loai category khong.</summary>
        public bool HasCats { get { return _def.cats != null && _def.cats.Length > 0; } }

        /// <summary>Mau "chua co du lieu" cua layer nay.</summary>
        public Color NoDataColor { get { return _noData; } }

        /// <summary>Mau vung (loai region).</summary>
        public Color RegionColor { get { return _regionColor; } }

        /// <summary>Danh sach chu giai hien tai.</summary>
        public List<LegendItem> GetLegendItems()
        {
            return new List<LegendItem>(_legend);
        }

        /// <summary>Co quoc gia nao trong pham vi dang bi to mau "Chua co du lieu" khong (bins hoac category).</summary>
        public bool HasNoDataInScope(LayerContext ctx)
        {
            if (_def.type != "bins" && _def.type != "category") return false;
            foreach (var c in DataStore.Countries)
            {
                if (!ctx.InScope(c)) continue;
                if (IsNoData(DataStore.Resolve(c))) return true;
            }
            return false;
        }

        bool IsNoData(Country rc)
        {
            if (_def.type == "bins" && HasBins)
            {
                float v = Number(rc, _def.field);
                if (v < 0f) return true;
                for (int i = 0; i < _def.bins.Length; i++)
                    if (v >= _def.bins[i].min) return false;
                return true;
            }
            if (_def.type == "category" && HasCats)
            {
                string key = Text(rc, _def.field);
                for (int i = 0; i < _def.cats.Length; i++)
                    if (_def.cats[i].value == key) return false;
                return true;
            }
            return false;
        }

        public void Show(LayerContext ctx)
        {
            foreach (var c in DataStore.Countries)
            {
                // Dien tinh theo display_as de pham vi va mau, nhung to mau o ma ID goc c.id.
                var rc = DataStore.Resolve(c);

                // L4_EU: Cyprus (chau A theo ban do) van la thanh vien EU nen luon duoc to
                bool forced = _def.id == "L4_EU" && rc.eu_member == 1;
                if (!ctx.InScope(c) && !forced) continue;
                ctx.view.SetCountry(c.id, ColorFor(rc));
            }
        }

        public void Hide() { }   // LayerManager xoa palette truoc khi ve lai

        Color ColorFor(Country rc)
        {
            switch (_def.type)
            {
                case "region":
                    return _regionColor;

                case "bins":
                {
                    float v = Number(rc, _def.field);
                    if (v < 0f) return _noData;
                    for (int i = 0; i < _def.bins.Length; i++)
                        if (v >= _def.bins[i].min) return _binColors[i];
                    return _noData;
                }

                case "category":
                {
                    string key = Text(rc, _def.field);
                    for (int i = 0; i < _def.cats.Length; i++)
                        if (_def.cats[i].value == key) return _catColors[i];
                    return _noData;
                }

                default:
                    return _noData;
            }
        }

        static float Number(Country c, string field)
        {
            switch (field)
            {
                case "density_2020": return c.density_2020;
                case "urban_pct_2020": return c.urban_pct_2020;
                case "area_km2": return c.area_km2;
                case "population": return c.population;
                default: return -1f;
            }
        }

        static string Text(Country c, string field)
        {
            switch (field)
            {
                case "eu_member": return c.eu_member.ToString();
                case "asia_region": return c.asia_region;
                case "region_sgk": return c.region_sgk;
                default: return "";
            }
        }
    }
}
