using System.Collections.Generic;
using UnityEngine;

namespace ARGlobe
{
    public struct LegendItem
    {
        public Color color;
        public string label;
        public LegendItem(Color c, string l) { color = c; label = l; }
    }

    /// <summary>Trang thai dung chung cho cac layer: pham vi (cac chau luc dang bat) va GlobeView.</summary>
    public class LayerContext
    {
        public GlobeView view;
        public HashSet<string> scope = new HashSet<string>();
        public Lesson lesson;   // bai dang ap dung (null neu dieu khien thu cong)

        public bool InScope(Country c)
        {
            // Dien tinh theo quoc gia chinh thuc (display_as): HKG/MAC o dung tai CHN,
            // CYN o dung tai CYP (Chau Au), KAS = Other => ngoai moi pham vi.
            var rc = DataStore.Resolve(c);
            if (scope.Contains(rc.region_sgk)) return true;
            if (rc.also_regions != null)
                foreach (var r in rc.also_regions) if (scope.Contains(r)) return true;
            return false;
        }
    }

    public interface IGlobeLayer
    {
        string Id { get; }
        string Title { get; }
        IList<LegendItem> Legend { get; }   // UI dung de ve chu giai
        void Show(LayerContext ctx);
        void Hide();
    }
}
