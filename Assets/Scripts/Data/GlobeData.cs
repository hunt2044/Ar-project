using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARGlobe
{
    // ---- Cac class nay khop voi file JSON trong Assets/Resources (JsonUtility chi doc duoc field public, khong doc Dictionary).
    // Gia tri thieu trong JSON duoc ghi la -1 (vi du urban_pct_2020 chua nhap).

    [Serializable]
    public class Country
    {
        public int id;                 // 1..242, khop voi kenh R cua country_id_4096.png
        public string iso3, iso3_wb;
        public string name, name_vi;
        public string region_sgk;      // Europe, Asia, Africa, NorthAmerica, LatinAmerica, Oceania, Antarctica, Other
        public string subregion, asia_region, pop_source;
        public string[] also_regions;  // vung phu: LB Nga thuoc Europe va con duoc tinh vao Asia (SGK to ca Nga tren ban do chau A)
        public int eu_member;          // 1 = thanh vien EU27
        public float area_km2;
        public long population;
        public float density_2020, urban_pct_2020;
        public float lat_anchor, lon_anchor;
        // v3 moi them
        public string display_as;           // neu khong rong: lay thong tin tu quoc gia co id iso3 nay (vi du HKG/MAC -> CHN)
        public int eu_join_year = -1;       // nam gia nhap EU, -1 neu chua co / khong phai EU
        public string eu_join_source;       // nguon thong tin gia nhap EU
    }

    [Serializable]
    public class City
    {
        public string name, name_vi, iso3, region_sgk, source;
        public float lat, lon;
        public long population;
        public int level;              // muc mac dinh theo layers.json: 1: >=20 trieu, 2: 10-20, 3: 5-10, 4: <5 (tung bai co the doi, xem Lesson.cityLevels)
        public int is_capital;
        // v3 moi them
        public int sgk;                         // 1 = co tren luoc do SGK, 0 = khong
        public int sgk_level;                   // nhom do thi theo SGK
        public string sgk_name;                 // ten dien tu SGK
        public int sgk_population = -1;         // so dan theo SGK (-1 = chua co)
        public string sgk_ref;                  // trang trinh / nguon SGK
    }

    [Serializable] public class QuizItem { public string q; public string[] options; public int answer; }

    [Serializable]
    public class Lesson
    {
        public int lesson;
        public string title;
        public string[] scope;         // cac region_sgk duoc bat
        public string fill;            // L0, L1, L2, L4_EU, L4_ASIA hoac "" (chi to sang chau luc)
        public string[] objects;       // layer doi tuong, vi du "L3"
        public string[] panels;        // panel UI, vi du "L5"
        public float lat, lon;         // diem quay qua cau toi
        public CityLevel[] cityLevels;       // chu giai do thi rieng cua bai (khop ban do SGK); rong = dung layers.json
        public CityOverride[] cityOverrides; // do thi co muc khac so voi tinh theo dan so (theo mau cham tren hinh SGK); level 0 = an
        public int cityMaxLevel;             // >0: chi hien do thi co level <= gia tri nay
        public QuizItem[] quiz;
    }

    [Serializable] public class Region { public string id, name_vi; public float lat, lon; public string location_text; public string location_ref; }
    [Serializable] public class Stat { public string region, metric, source; public float value; public int year; public string period; }
    [Serializable] public class ParallelDef { public string id; public string name_vi; public float lat; }

    [Serializable] public class Bin { public float min; public string color, label; }
    [Serializable] public class Cat { public string value, color, label; }
    [Serializable] public class CityLevel { public int level; public long min; public string color, label; public float radius; }   // min: so dan toi thieu cua muc
    [Serializable] public class CityOverride { public string name; public string iso3; public int level; }

    [Serializable] public class ObservationView
    {
        public string id;           // L0, L1, L2, L3, L4_EU, L4_ASIA
        public string label;        // hien thi tren dropdown
        public string fill;         // L0, L1, L2, L4_EU, L4_ASIA hoac SCOPE_TINT
        public string[] objects;    // layer doi tuong, vi du ["L3"]
        public string[] scope;      // cac region_sgk duoc bat
        public bool parallels;      // ve vĩ tuyến đặc biệt
        public string selectable;   // region | country | city | asia_region
    }

    [Serializable] public class CityLevelSet
    {
        public string region;          // region_sgk
        public string legendTitle;
        public string sourceRef;
        public string legendNote;
        public CityLevel[] levels;     // su dung class CityLevel co san: level, min, color, label, radius
    }

    [Serializable] class ObservationViewsFile
    {
        public ObservationView[] views;
        public string cityFilter;     // "sgk" hoac "legacy"
        public CityLevelSet[] cityLevelSets;
    }

    [Serializable]
    public class LayerDef
    {
        public string id, type, field, title, color, noDataColor;   // type: region | bins | category | cities
        public Bin[] bins;             // bins: sap giam dan theo min, lay bin dau tien co value >= min
        public Cat[] cats;
        public CityLevel[] levels;
    }

    [Serializable] class CountryFile { public Country[] countries; }
    [Serializable] class CityFile { public City[] cities; }
    [Serializable] class LessonFile { public Lesson[] lessons; }
    [Serializable] class RegionFile { public Region[] regions; public ParallelDef[] parallels; public string parallels_ref; }
    [Serializable] class StatFile { public Stat[] stats; }
    [Serializable] class LayerFile { public LayerDef[] layers; }

    /// <summary>Nap du lieu mot lan tu Assets/Resources/*.json. Dung Resources (khong dung StreamingAssets)
    /// vi tren Android StreamingAssets nam trong APK, File.ReadAllText khong doc duoc.</summary>
    public static class DataStore
    {
        public static Country[] Countries { get; private set; }
        public static City[] Cities { get; private set; }
        public static Lesson[] Lessons { get; private set; }
        public static Region[] Regions { get; private set; }
        public static ParallelDef[] Parallels { get; private set; }
        public static string ParallelsRef { get; private set; }
        public static Stat[] Stats { get; private set; }
        public static LayerDef[] LayerDefs { get; private set; }
        public static IReadOnlyList<ObservationView> Views { get; private set; }
        public static string CityFilter { get; private set; }
        public static CityLevelSet[] CityLevelSets { get; private set; }
        public static Dictionary<int, Country> CountryById { get; private set; }
        public static Dictionary<string, Country> CountryByIso { get; private set; }
        static bool _loaded;

        public static void Load()
        {
            if (_loaded) return;
            Countries = Read<CountryFile>("countries").countries;
            Cities = Read<CityFile>("cities").cities;
            Lessons = Read<LessonFile>("lessons").lessons;
            var regionFile = Read<RegionFile>("regions");
            Regions = regionFile.regions;
            Parallels = regionFile.parallels;
            ParallelsRef = regionFile.parallels_ref;
            Stats = Read<StatFile>("continent_stats").stats;
            LayerDefs = Read<LayerFile>("layers").layers;

            // observation_views.json: duoc cap nhat boi Task C, khong duoc chinh sua du lieu.
            var viewsFile = Read<ObservationViewsFile>("observation_views");
            Views = viewsFile.views;
            CityFilter = viewsFile.cityFilter;
            CityLevelSets = viewsFile.cityLevelSets;

            CountryById = new Dictionary<int, Country>();
            CountryByIso = new Dictionary<string, Country>();
            foreach (var c in Countries)
            {
                CountryById[c.id] = c;
                CountryByIso[c.iso3] = c;
            }
            _loaded = true;
        }

        /// <summary>Tra ve quoc gia chinh thuc de hien thi: neu co display_as va tim thay theo iso3
        /// thi tra ve quoc gia do, nguoc lai tra ve c.</summary>
        public static Country Resolve(Country c)
        {
            if (!string.IsNullOrEmpty(c.display_as) && CountryByIso.TryGetValue(c.display_as, out var target))
                return target;
            return c;
        }

        /// <summary>Tra ve chu giai do thi cua mot vung (theo CityLevelSet), hoac null neu khong co.</summary>
        public static CityLevelSet FindCityLevelSet(string region)
        {
            if (CityLevelSets == null) return null;
            foreach (var s in CityLevelSets)
                if (s.region == region) return s;
            return null;
        }
        /// <summary>Tim bai hoc theo so (thich hop, khong duoc goi tu SetView).</summary>
        public static Lesson FindLesson(int lessonNumber)
        {
            if (Lessons == null) return null;
            foreach (var l in Lessons) if (l.lesson == lessonNumber) return l;
            return null;
        }

        public static LayerDef FindLayer(string id)
        {
            foreach (var d in LayerDefs) if (d.id == id) return d;
            return null;
        }

        public static Color ParseColor(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
        }

        static T Read<T>(string file)
        {
            var ta = Resources.Load<TextAsset>(file);
            if (ta == null) throw new Exception("Thieu Assets/Resources/" + file + ".json");
            return JsonUtility.FromJson<T>(ta.text);
        }
    }
}
