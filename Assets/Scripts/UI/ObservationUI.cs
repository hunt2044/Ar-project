using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ARGlobe
{
    /// <summary>
    /// UI quan sat: dropdown "Lop thong tin" (duoi), bang chu giai (duoi trai),
    /// ghep de theo doi (tren giua). Su dung uGUI co ban (Text/Dropdown, khong TMP)
    /// vi font mac dinh TMP thieu ky tu tieng Viet.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class ObservationUI : MonoBehaviour
    {
        [Header("Tham chieu")]
        public LayerManager layerManager;
        public Font uiFont;   // duoc ap dung cho tat ca text cua UI

        [Header("Nut chinh")]
        public Dropdown viewDropdown;
        public RectTransform caption;
        public RectTransform legendPanel;
        public Text legendTitle;
        public RectTransform legendRows;
        public Text legendNote;
        public Text legendSource;
        public RectTransform hintPanel;
        public Text hintText;

        Canvas _canvas;
        bool _trackingFound;

        void Awake()
        {
            _canvas = GetComponent<Canvas>();
            if (viewDropdown != null)
                viewDropdown.onValueChanged.AddListener(OnDropdownChanged);

            // an tat ca panel khoi dau
            if (legendPanel != null) legendPanel.gameObject.SetActive(false);
            if (hintPanel != null) hintPanel.gameObject.SetActive(_trackingFound == false);
        }

        void Start()
        {
            if (layerManager != null)
            {
                layerManager.ViewChanged += OnViewChanged;
                layerManager.LegendChanged += OnLegendChanged;
                RebuildDropdown();
                RebuildLegend();
            }
            ApplySafeArea();
        }

        void OnDestroy()
        {
            if (viewDropdown != null)
                viewDropdown.onValueChanged.RemoveListener(OnDropdownChanged);
            if (layerManager != null)
            {
                layerManager.ViewChanged -= OnViewChanged;
                layerManager.LegendChanged -= OnLegendChanged;
            }
        }

        public void OnDropdownChanged(int index)
        {
            if (layerManager == null) return;
            var views = layerManager.Views;
            if (index >= 0 && index < views.Count)
                layerManager.SetView(views[index].id);
        }

        void OnViewChanged(ObservationView v)
        {
            SyncDropdown(v.id);
            RebuildLegend();
        }

        void OnLegendChanged()
        {
            RebuildLegend();
        }

        //--------------------------------------------------------------------
        // du lieu dropdown
        //--------------------------------------------------------------------
        void RebuildDropdown()
        {
            if (viewDropdown == null || layerManager == null) return;
            viewDropdown.ClearOptions();
            var options = new List<string>();
            var views = layerManager.Views;
            for (int i = 0; i < views.Count; i++)
                options.Add(views[i].label);
            viewDropdown.AddOptions(options);
            SyncDropdown(layerManager.CurrentViewId);
            ApplyFonts();
        }

        void SyncDropdown(string viewId)
        {
            if (viewDropdown == null || layerManager == null) return;
            var views = layerManager.Views;
            for (int i = 0; i < views.Count; i++)
                if (views[i].id == viewId)
                {
                    viewDropdown.value = i;
                    return;
                }
            viewDropdown.value = 0;
        }

        //--------------------------------------------------------------------
        // bang chu giai
        //--------------------------------------------------------------------
        void RebuildLegend()
        {
            if (layerManager == null) return;
            var data = layerManager.GetLegend();

            bool empty = data.items == null || data.items.Count == 0;
            if (legendPanel != null)
                legendPanel.gameObject.SetActive(!empty);

            if (empty) return;

            if (legendTitle != null)
            {
                legendTitle.text = data.title;
                if (uiFont != null) legendTitle.font = uiFont;
            }
            if (legendNote != null)
            {
                legendNote.text = data.note;
                if (uiFont != null) legendNote.font = uiFont;
            }
            if (legendSource != null)
            {
                legendSource.text = string.IsNullOrEmpty(data.source) ? "" : "Nguon: " + data.source;
                if (uiFont != null) legendSource.font = uiFont;
            }

            // xoa hang cu
            if (legendRows != null)
            {
                foreach (Transform child in legendRows)
                    Destroy(child.gameObject);

                foreach (var item in data.items)
                {
                    var row = new GameObject("LegendRow");
                    row.transform.SetParent(legendRows, false);
                    var rt = row.AddComponent<RectTransform>();
                    rt.sizeDelta = new Vector2(0, 26);

                    var swatch = new GameObject("Swatch");
                    swatch.transform.SetParent(rt, false);
                    var srt = swatch.AddComponent<RectTransform>();
                    srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.zero;
                    srt.pivot = new Vector2(0, 0.5f);
                    srt.anchoredPosition = new Vector2(4, 0);
                    srt.sizeDelta = new Vector2(18, 18);
                    var simg = swatch.AddComponent<Image>();
                    simg.color = item.color;
                    simg.raycastTarget = true;

                    var txt = new GameObject("Label");
                    txt.transform.SetParent(rt, false);
                    var trt = txt.AddComponent<RectTransform>();
                    trt.anchorMin = new Vector2(0, 0); trt.anchorMax = new Vector2(1, 1);
                    trt.offsetMin = new Vector2(26, 0); trt.offsetMax = new Vector2(-4, 0);
                    var t = txt.AddComponent<Text>();
                    t.text = item.label;
                    t.font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    t.fontSize = 20;
                    t.alignment = TextAnchor.MiddleLeft;
                    t.raycastTarget = false;
                }
            }
        }

        //--------------------------------------------------------------------
        // ghep de theo doi
        //--------------------------------------------------------------------
        public void OnTrackingFound()
        {
            _trackingFound = true;
            if (hintPanel != null) hintPanel.gameObject.SetActive(false);
        }

        public void OnTrackingLost()
        {
            _trackingFound = false;
            if (hintPanel != null) hintPanel.gameObject.SetActive(true);
        }

        //--------------------------------------------------------------------
        // safe area
        //--------------------------------------------------------------------
        void ApplySafeArea()
        {
            if (_canvas == null || _canvas.renderMode != RenderMode.ScreenSpaceOverlay) return;
            var safe = Screen.safeArea;
            var anchorMin = safe.position;
            var anchorMax = safe.position + safe.size;
            anchorMin.x /= Screen.width; anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width; anchorMax.y /= Screen.height;
            var root = GetComponent<RectTransform>();
            if (root != null)
            {
                root.anchorMin = anchorMin;
                root.anchorMax = anchorMax;
                root.offsetMin = Vector2.zero;
                root.offsetMax = Vector2.zero;
            }
        }

        void ApplyFonts()
        {
            Font f = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (legendTitle != null) legendTitle.font = f;
            if (legendNote != null) legendNote.font = f;
            if (legendSource != null) legendSource.font = f;
        }
    }
}
