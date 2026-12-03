using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ARGlobe
{
    /// <summary>Mot o so lieu tren the thong tin (vd. "Mat do" / "154" / "nguoi/km²").</summary>
    [Serializable]
    public class InfoStat
    {
        public string label, value, unit;
        public InfoStat(string label, string value, string unit) { this.label = label; this.value = value; this.unit = unit; }
    }

    /// <summary>
    /// UI quan sat - phong cach "dung cu do / ky thuat": nen trang dac, vien muc dam, goc vuong,
    /// 1 mau nhan cam, chu Barlow + so IBM Plex Mono. Dung toan bo bang code luc chay.
    ///  - Khung "LOP THONG TIN" + dropdown (o chon co vach ngan mui ten).
    ///  - The thong tin: mac dinh hien CHU GIAI cua lop; Task D goi ShowInfo(...) de hien doi tuong
    ///    duoc chon (co nut dong). Noi dung dai -> cuon trong the.
    ///  - Man hinh doc: the nam tren khung lop. Man hinh ngang: khung lop + the cung 1 hang.
    ///  - Goi y tracking: thanh den, den bao cam nhap nhay.
    /// Khong quay / di chuyen qua cau. Doi lop chi goi LayerManager.SetView va dong the thong tin.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class ObservationUI : MonoBehaviour
    {
        [Header("Tham chieu")]
        public LayerManager layerManager;
        [Tooltip("Assets/Fonts/Barlow-Regular.ttf (Setup tu gan). Trong = font mac dinh Unity.")]
        public Font fontRegular;
        [Tooltip("Assets/Fonts/Barlow-SemiBold.ttf (Setup tu gan).")]
        public Font fontSemiBold;
        [Tooltip("Assets/Fonts/IBMPlexMono-Medium.ttf - chu so (Setup tu gan).")]
        public Font fontMono;

        [Header("Bo cuc")]
        [Tooltip("Phong to / thu nho toan bo UI.")]
        [Range(0.6f, 1.6f)] public float uiScale = 1f;
        [Tooltip("Man hinh ngang: ti le chieu rong khung Lop tren ca hang.")]
        [Range(0.25f, 0.6f)] public float landscapeSheetRatio = 0.38f;
        [Tooltip("Man hinh ngang: chieu rong toi da cua hang (don vi canvas, cao chuan 1080).")]
        public float landscapeMaxRowWidth = 1800f;
        [Tooltip("Man hinh ngang: the thong tin cao toi da = chieu cao khung Lop x he so nay; dai hon thi cuon.")]
        [Range(1f, 2f)] public float landscapeCardMaxHeightRatio = 1.3f;
        [Tooltip("Man hinh doc: the thong tin cao toi da = chieu cao vung an toan x he so nay; dai hon thi cuon.")]
        [Range(0.2f, 0.6f)] public float portraitCardMaxHeightRatio = 0.36f;

        [Header("Mau")]
        public Color accentColor = new Color(1f, 0.353f, 0.122f);   // #FF5A1F

        /// <summary>Nguoi dung bam nut dong (hoac doi lop) khi the dang hien thong tin doi tuong.</summary>
        public event Action InfoClosed;

        public bool IsTracked { get { return _trackingFound; } }
        public bool IsShowingInfo { get { return _infoMode; } }

        //--------------------------------------------------------------------
        // mau
        //--------------------------------------------------------------------
        static readonly Color CPanel = Color.white;
        static readonly Color CInk   = Hex("#121416");
        static readonly Color CMuted = Hex("#5E6368");
        static readonly Color CHair  = Hex("#D5D8DB");
        static readonly Color CHover = Hex("#EEF0F1");
        static readonly Color CHintBg = new Color(0.071f, 0.078f, 0.086f, 0.94f);
        const string MutedHex = "#5E6368";

        static readonly string[] LegacyChildNames = { "SafeArea", "Caption", "ViewDropdown", "LegendPanel", "HintPanel", "ARGlobeUI" };

        //--------------------------------------------------------------------
        // phan tu UI (tao trong Build)
        //--------------------------------------------------------------------
        CanvasScaler _scaler;
        RectTransform _root, _hint, _hintLed, _card, _sheet, _sheetLed, _scroll, _content, _rows, _stats,
                      _divider, _headerLine, _close, _closeIcon, _ddMarker, _ddSep, _itemLine;
        Text _hintText, _title, _subtitle, _note, _source, _sheetLabel, _sheetIndex;
        Image _closeBg, _hintLedImg;
        readonly List<Image> _frames = new List<Image>();   // vien 1.5 px thiet ke
        ScrollRect _scrollRect;
        GridLayoutGroup _rowsGrid;
        HorizontalLayoutGroup _statsLayout;
        Dropdown _dropdown;
        bool _built;

        // trang thai
        bool _trackingFound;
        bool _infoMode;
        string _infoTitle = "", _infoSubtitle = "", _infoBody = "", _infoSource = "";
        readonly List<InfoStat> _infoStats = new List<InfoStat>();
        bool _portrait = true;
        float _m = 2.7f;            // so don vi canvas cho 1 "px" thiet ke
        float _cardMaxH, _cardMinH;
        int _legendCols = 1;
        Rect _lastSafe;
        Vector2Int _lastScreen;

        //====================================================================
        // vong doi
        //====================================================================
        void Awake()
        {
            Build();
        }

        void Start()
        {
            if (layerManager == null) layerManager = FindFirstObjectByType<LayerManager>();
            if (layerManager != null)
            {
                layerManager.ViewChanged += OnViewChanged;
                layerManager.LegendChanged += OnLegendChanged;
                RebuildDropdown();
            }
            else Debug.LogWarning("[ARGlobe] ObservationUI: chua gan LayerManager.");

            ApplyLayout();
        }

        void Update()
        {
            if (Screen.width != _lastScreen.x || Screen.height != _lastScreen.y || Screen.safeArea != _lastSafe)
                ApplyLayout();

            // den bao nhap nhay khi dang tim the danh dau
            if (_hintLedImg != null && _hint.gameObject.activeSelf)
            {
                var c = accentColor;
                c.a = Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f ? 1f : 0.25f;
                _hintLedImg.color = c;
            }
        }

        void OnDestroy()
        {
            if (_dropdown != null) _dropdown.onValueChanged.RemoveListener(OnDropdownChanged);
            if (layerManager != null)
            {
                layerManager.ViewChanged -= OnViewChanged;
                layerManager.LegendChanged -= OnLegendChanged;
            }
        }

        //====================================================================
        // API cong khai
        //====================================================================
        /// <summary>Task D: hien thong tin doi tuong duoc chon tren the (thay cho chu giai).</summary>
        public void ShowInfo(string title, string subtitle, IList<InfoStat> stats, string body, string source)
        {
            _infoMode = true;
            _infoTitle = title ?? "";
            _infoSubtitle = subtitle ?? "";
            _infoBody = body ?? "";
            _infoSource = source ?? "";
            _infoStats.Clear();
            if (stats != null) _infoStats.AddRange(stats);
            RefreshCard();
        }

        /// <summary>Dong thong tin doi tuong, quay ve chu giai. Phat InfoClosed neu dang mo.</summary>
        public void CloseInfo()
        {
            if (!_infoMode) return;
            _infoMode = false;
            _infoStats.Clear();
            RefreshCard();
            if (InfoClosed != null) InfoClosed();
        }

        public void OnDropdownChanged(int index)
        {
            if (layerManager == null) return;
            var views = layerManager.Views;
            if (index >= 0 && index < views.Count)
                layerManager.SetView(views[index].id);
        }

        public void OnTrackingFound()
        {
            _trackingFound = true;
            if (_hint != null) _hint.gameObject.SetActive(false);
        }

        public void OnTrackingLost()
        {
            _trackingFound = false;
            if (_hint != null) _hint.gameObject.SetActive(true);
        }

        //====================================================================
        // su kien LayerManager
        //====================================================================
        void OnViewChanged(ObservationView v)
        {
            if (v != null) SyncDropdown(v.id);
            if (_infoMode) CloseInfo();   // doi lop -> dong the thong tin (LayerManager da xoa chon)
            else RefreshCard();
        }

        void OnLegendChanged()
        {
            if (!_infoMode) RefreshCard();
        }

        //====================================================================
        // dung UI
        //====================================================================
        void Build()
        {
            if (_built) return;
            _built = true;

            // xoa UI cu (ban Setup truoc) neu con trong scene
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var c = transform.GetChild(i);
                if (Array.IndexOf(LegacyChildNames, c.name) >= 0) { c.gameObject.SetActive(false); Destroy(c.gameObject); }
            }

            _scaler = GetComponent<CanvasScaler>();
            if (_scaler == null) _scaler = gameObject.AddComponent<CanvasScaler>();
            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

            _root = NewRect("ARGlobeUI", transform);
            Stretch(_root);

            // --- goi y tracking ---
            _hint = NewRect("Hint", _root);
            AddImage(_hint, CHintBg, false);
            _hintLed = NewRect("Led", _hint);
            _hintLedImg = AddImage(_hintLed, accentColor, false);
            _hintText = NewText("Text", _hint, true, Color.white, TextAnchor.MiddleCenter);
            Stretch(_hintText.rectTransform);
            _hintText.text = Upper("Hướng camera vào thẻ đánh dấu");
            _hint.gameObject.SetActive(!_trackingFound);

            // --- the thong tin / chu giai ---
            _card = NewRect("InfoCard", _root);
            AddImage(_card, CPanel, true);                  // chan cham xuyen xuong qua cau

            _title = NewText("Title", _card, true, CInk, TextAnchor.UpperLeft);
            _subtitle = NewText("Subtitle", _card, true, CMuted, TextAnchor.UpperLeft);
            _headerLine = NewRect("HeaderLine", _card);
            AddImage(_headerLine, CHair, false);

            _close = NewRect("Close", _card);
            _closeBg = AddImage(_close, CPanel, true);
            var btn = _close.gameObject.AddComponent<Button>();
            btn.targetGraphic = _closeBg;
            var cb = btn.colors;
            cb.normalColor = Color.white; cb.highlightedColor = CHover; cb.pressedColor = CHair; cb.selectedColor = Color.white;
            btn.colors = cb;
            btn.onClick.AddListener(CloseInfo);
            AddFrame(_close, CInk);
            _closeIcon = NewRect("Icon", _close);
            var ci = AddImage(_closeIcon, CInk, false);
            ci.sprite = UISprites.Close; ci.type = Image.Type.Simple; ci.preserveAspect = true;
            _closeIcon.anchorMin = _closeIcon.anchorMax = new Vector2(0.5f, 0.5f);

            _scroll = NewRect("Scroll", _card);
            var vpImg = _scroll.gameObject.AddComponent<Image>();
            vpImg.color = new Color(1f, 1f, 1f, 0f);        // nhan keo de cuon
            vpImg.raycastTarget = true;
            _scroll.gameObject.AddComponent<RectMask2D>();
            _scrollRect = _scroll.gameObject.AddComponent<ScrollRect>();
            _scrollRect.horizontal = false;
            _scrollRect.vertical = true;
            _scrollRect.movementType = ScrollRect.MovementType.Clamped;
            _scrollRect.inertia = true;
            _scrollRect.scrollSensitivity = 20f;

            _content = NewRect("Content", _scroll);
            _content.anchorMin = new Vector2(0f, 1f);
            _content.anchorMax = new Vector2(1f, 1f);
            _content.pivot = new Vector2(0.5f, 1f);
            _content.anchoredPosition = Vector2.zero;
            _content.sizeDelta = Vector2.zero;
            var vlg = _content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            var fit = _content.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _scrollRect.viewport = _scroll;
            _scrollRect.content = _content;

            _rows = NewRect("Rows", _content);
            _rowsGrid = _rows.gameObject.AddComponent<GridLayoutGroup>();
            _rowsGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            _rowsGrid.startAxis = GridLayoutGroup.Axis.Horizontal;
            _rowsGrid.childAlignment = TextAnchor.UpperLeft;

            _stats = NewRect("Stats", _content);
            _statsLayout = _stats.gameObject.AddComponent<HorizontalLayoutGroup>();
            _statsLayout.childAlignment = TextAnchor.UpperLeft;
            _statsLayout.childControlWidth = true;
            _statsLayout.childControlHeight = true;
            _statsLayout.childForceExpandWidth = false;
            _statsLayout.childForceExpandHeight = true;

            _note = NewText("Note", _content, false, CMuted, TextAnchor.UpperLeft);
            _divider = NewRect("Divider", _content);
            AddImage(_divider, CHair, false);
            _divider.gameObject.AddComponent<LayoutElement>();
            _source = NewText("Source", _content, false, CMuted, TextAnchor.UpperLeft);

            AddFrame(_card, CInk);                          // ve sau cung -> nam tren noi dung

            // --- khung "LOP THONG TIN" ---
            _sheet = NewRect("LayerSheet", _root);
            AddImage(_sheet, CPanel, true);
            _sheetLed = NewRect("Led", _sheet);
            AddImage(_sheetLed, accentColor, false);
            _sheetLabel = NewText("Label", _sheet, true, CMuted, TextAnchor.MiddleLeft);
            _sheetLabel.text = Upper("Lớp thông tin");
            _sheetIndex = NewText("Index", _sheet, false, CMuted, TextAnchor.MiddleRight);
            _dropdown = BuildDropdown(_sheet);
            AddFrame(_sheet, CInk);
        }

        Dropdown BuildDropdown(RectTransform parent)
        {
            var res = new DefaultControls.Resources
            {
                standard = null,              // null = hinh chu nhat dac (goc vuong)
                background = null,
                inputField = null,
                knob = null,
                checkmark = null,
                dropdown = UISprites.Chevron,
                mask = null,
            };
            var go = DefaultControls.CreateDropdown(res);
            go.name = "LayerDropdown";
            go.transform.SetParent(parent, false);
            var dd = go.GetComponent<Dropdown>();

            var bg = go.GetComponent<Image>();
            bg.sprite = null;
            bg.type = Image.Type.Simple;
            bg.color = CPanel;
            bg.raycastTarget = true;
            var cbd = dd.colors;
            cbd.normalColor = Color.white; cbd.highlightedColor = Color.white; cbd.pressedColor = CHover; cbd.selectedColor = Color.white;
            dd.colors = cbd;
            AddFrame((RectTransform)go.transform, CInk);

            // o vuong cam ben trai + vach ngan o mui ten
            _ddMarker = NewRect("Marker", go.transform);
            AddImage(_ddMarker, accentColor, false);
            _ddSep = NewRect("Separator", go.transform);
            AddImage(_ddSep, CInk, false);

            if (dd.captionText != null) { dd.captionText.color = CInk; dd.captionText.alignment = TextAnchor.MiddleLeft; }
            var arrow = go.transform.Find("Arrow");
            if (arrow != null)
            {
                var ai = arrow.GetComponent<Image>();
                if (ai != null) { ai.sprite = UISprites.Chevron; ai.color = CInk; ai.preserveAspect = true; }
            }

            // danh sach xo xuong
            var tpl = dd.template;
            if (tpl != null)
            {
                var ti = tpl.GetComponent<Image>();
                if (ti != null) { ti.sprite = null; ti.type = Image.Type.Simple; ti.color = CPanel; }
                var sr = tpl.GetComponent<ScrollRect>();
                if (sr != null && sr.verticalScrollbar != null)
                {
                    var bar = sr.verticalScrollbar.gameObject;
                    sr.verticalScrollbar = null;
                    Destroy(bar);
                }
                var vp = tpl.Find("Viewport");
                if (vp != null)
                {
                    var vi = vp.GetComponent<Image>();
                    if (vi != null) { vi.sprite = null; vi.type = Image.Type.Simple; vi.color = Color.white; }
                }
                AddFrame(tpl, CInk);
            }
            if (dd.itemText != null)
            {
                dd.itemText.color = CInk;
                var item = dd.itemText.transform.parent;
                var toggle = item != null ? item.GetComponent<Toggle>() : null;
                if (toggle != null)
                {
                    var ib = toggle.targetGraphic as Image;
                    if (ib != null) { ib.sprite = null; ib.type = Image.Type.Simple; ib.color = CHover; }
                    var cb = toggle.colors;
                    cb.normalColor = new Color(1f, 1f, 1f, 0f);
                    cb.highlightedColor = Color.white;
                    cb.pressedColor = Color.white;
                    cb.selectedColor = new Color(1f, 1f, 1f, 0f);
                    cb.colorMultiplier = 1f;
                    cb.fadeDuration = 0.05f;
                    toggle.colors = cb;
                    // muc dang chon: thanh cam ben trai (thay dau tick)
                    var mark = toggle.graphic as Image;
                    if (mark != null) { mark.sprite = null; mark.type = Image.Type.Simple; mark.color = accentColor; }
                    // vach manh giua cac muc
                    _itemLine = NewRect("Item Line", item);
                    AddImage(_itemLine, CHair, false);
                }
            }

            dd.ClearOptions();
            dd.onValueChanged.AddListener(OnDropdownChanged);
            return dd;
        }

        //====================================================================
        // dropdown
        //====================================================================
        void RebuildDropdown()
        {
            if (_dropdown == null || layerManager == null) return;
            _dropdown.ClearOptions();
            var options = new List<string>();
            var views = layerManager.Views;
            for (int i = 0; i < views.Count; i++) options.Add(views[i].label);
            _dropdown.AddOptions(options);
            SyncDropdown(layerManager.CurrentViewId);
        }

        void SyncDropdown(string viewId)
        {
            if (_dropdown == null || layerManager == null) return;
            var views = layerManager.Views;
            int index = 0;
            for (int i = 0; i < views.Count; i++)
                if (views[i].id == viewId) { index = i; break; }
            _dropdown.SetValueWithoutNotify(index);
            _dropdown.RefreshShownValue();
            if (_sheetIndex != null)
                _sheetIndex.text = (index + 1).ToString("00") + " / " + Mathf.Max(1, views.Count).ToString("00");
        }

        //====================================================================
        // bo cuc
        //====================================================================
        void ApplyLayout()
        {
            if (!_built) return;
            _lastScreen = new Vector2Int(Screen.width, Screen.height);
            _lastSafe = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return;

            _portrait = Screen.height >= Screen.width;
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            _scaler.referenceResolution = _portrait ? new Vector2(1080f, 1920f) : new Vector2(1920f, 1080f);
            _scaler.matchWidthOrHeight = _portrait ? 0f : 1f;
            _scaler.referencePixelsPerUnit = 100f;
            float unitsPerPx = _portrait ? 1080f / Screen.width : 1080f / Screen.height;

            // vung an toan
            Rect safe = _lastSafe;
            _root.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            _root.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            _root.offsetMin = Vector2.zero;
            _root.offsetMax = Vector2.zero;
            float safeW = safe.width * unitsPerPx;
            float safeH = safe.height * unitsPerPx;

            float M = (_portrait ? 2.7f : 2.3f) * uiScale;
            _m = M;
            float line = Mathf.Max(2f, 1.5f * M);
            foreach (var f in _frames) UISprites.SetFrame(f, line);

            // so do khung Lop
            float edge = 8f * M;
            float padX = 20f * M;
            float topPad = 18f * M;
            float labelH = 14f * M;
            float labelGap = 10f * M;
            float ddH = 44f * M;
            float botPad = 18f * M;
            float sheetH = topPad + labelH + labelGap + ddH + botPad;
            float sheetW, cardW;

            if (_portrait)
            {
                sheetW = safeW - 2f * edge;
                cardW = sheetW - 2f * padX;
                Place(_sheet, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, edge), new Vector2(sheetW, sheetH));
                Place(_card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, edge + sheetH + 12f * M), new Vector2(cardW, 100f));
                _cardMaxH = safeH * portraitCardMaxHeightRatio;
                _cardMinH = 0f;
                _legendCols = 1;
            }
            else
            {
                float gap = 12f * M;
                float rowW = Mathf.Min(safeW - 2f * edge, landscapeMaxRowWidth * uiScale);
                sheetW = rowW * landscapeSheetRatio;
                cardW = rowW - sheetW - gap;
                float left = -rowW * 0.5f;
                Place(_sheet, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(left, edge), new Vector2(sheetW, sheetH));
                Place(_card, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(left + sheetW + gap, edge), new Vector2(cardW, sheetH));
                _cardMaxH = sheetH * landscapeCardMaxHeightRatio;
                _cardMinH = sheetH;
                _legendCols = 2;
            }

            // hang nhan: [den cam] LOP THONG TIN ............ 02 / 06
            float led = 6f * M;
            Place(_sheetLed, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(padX, -topPad - labelH * 0.5f), new Vector2(led, led));
            var lr = _sheetLabel.rectTransform;
            Place(lr, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(padX + led + 8f * M, -topPad), new Vector2(sheetW * 0.6f, labelH));
            SetFont(_sheetLabel, FontKind.SemiBold, 11.5f * M);
            var ir = _sheetIndex.rectTransform;
            Place(ir, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-padX, -topPad), new Vector2(sheetW * 0.3f, labelH));
            SetFont(_sheetIndex, FontKind.Mono, 11f * M);

            var ddRt = _dropdown.GetComponent<RectTransform>();
            ddRt.anchorMin = new Vector2(0f, 0f);
            ddRt.anchorMax = new Vector2(1f, 0f);
            ddRt.pivot = new Vector2(0.5f, 0f);
            ddRt.sizeDelta = new Vector2(-2f * padX, ddH);
            ddRt.anchoredPosition = new Vector2(0f, botPad);
            StyleDropdown(ddH, M, line);

            // goi y tracking
            float hintH = 34f * M;
            Place(_hint, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -edge * 2f),
                new Vector2(Mathf.Min(safeW - 2f * edge, 300f * M), hintH));
            Place(_hintLed, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f * M, 0f), new Vector2(6f * M, 6f * M));
            _hintText.rectTransform.offsetMin = new Vector2(24f * M, 0f);
            _hintText.rectTransform.offsetMax = new Vector2(-12f * M, 0f);
            SetFont(_hintText, FontKind.SemiBold, 12f * M);

            // nut dong
            float closeS = 28f * M;
            _close.sizeDelta = new Vector2(closeS, closeS);
            _closeIcon.sizeDelta = new Vector2(closeS * 0.6f, closeS * 0.6f);
            _closeIcon.anchoredPosition = Vector2.zero;

            RefreshCard();
        }

        void StyleDropdown(float ddH, float M, float line)
        {
            float cell = ddH;                                     // o mui ten vuong
            float marker = 8f * M;
            Place(_ddMarker, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f * M, 0f), new Vector2(marker, marker));
            _ddSep.anchorMin = new Vector2(1f, 0f);
            _ddSep.anchorMax = new Vector2(1f, 1f);
            _ddSep.pivot = new Vector2(0.5f, 0.5f);
            _ddSep.sizeDelta = new Vector2(line, 0f);
            _ddSep.anchoredPosition = new Vector2(-cell, 0f);

            if (_dropdown.captionText != null)
            {
                SetFont(_dropdown.captionText, FontKind.SemiBold, 16.5f * M);
                var r = _dropdown.captionText.rectTransform;
                r.offsetMin = new Vector2(14f * M + marker + 12f * M, 2f);
                r.offsetMax = new Vector2(-(cell + 10f * M), -2f);
            }
            var arrow = _dropdown.transform.Find("Arrow") as RectTransform;
            if (arrow != null)
            {
                arrow.anchorMin = arrow.anchorMax = new Vector2(1f, 0.5f);
                arrow.pivot = new Vector2(0.5f, 0.5f);
                arrow.sizeDelta = new Vector2(20f * M, 20f * M);
                arrow.anchoredPosition = new Vector2(-cell * 0.5f, 0f);
            }

            float itemH = 44f * M;
            int count = layerManager != null ? Mathf.Max(1, layerManager.Views.Count) : 6;
            var tpl = _dropdown.template;
            if (tpl != null)
            {
                tpl.sizeDelta = new Vector2(0f, count * itemH + 2f * line);
                tpl.anchoredPosition = new Vector2(0f, -4f * M);
                var vp = tpl.Find("Viewport") as RectTransform;
                if (vp != null)
                {
                    vp.anchorMin = Vector2.zero; vp.anchorMax = Vector2.one; vp.pivot = new Vector2(0f, 1f);
                    vp.offsetMin = new Vector2(line, line); vp.offsetMax = new Vector2(-line, -line);
                }
            }
            if (_dropdown.itemText != null)
            {
                SetFont(_dropdown.itemText, FontKind.Regular, 16f * M);
                var item = _dropdown.itemText.transform.parent as RectTransform;
                if (item != null)
                {
                    item.sizeDelta = new Vector2(item.sizeDelta.x, itemH);
                    var content = item.parent as RectTransform;
                    if (content != null) content.sizeDelta = new Vector2(content.sizeDelta.x, itemH);
                    var toggle = item.GetComponent<Toggle>();
                    if (toggle != null)
                    {
                        var ib = toggle.targetGraphic as Image;
                        if (ib != null) Stretch(ib.rectTransform);
                        var mark = toggle.graphic as Image;
                        if (mark != null)
                        {
                            var mr = mark.rectTransform;
                            mr.anchorMin = new Vector2(0f, 0f); mr.anchorMax = new Vector2(0f, 1f);
                            mr.pivot = new Vector2(0f, 0.5f);
                            mr.sizeDelta = new Vector2(4f * M, 0f);
                            mr.anchoredPosition = Vector2.zero;
                        }
                    }
                }
                if (_itemLine != null)
                {
                    _itemLine.anchorMin = new Vector2(0f, 0f); _itemLine.anchorMax = new Vector2(1f, 0f);
                    _itemLine.pivot = new Vector2(0.5f, 0f);
                    _itemLine.sizeDelta = new Vector2(0f, Mathf.Max(1f, 1f * M));
                    _itemLine.anchoredPosition = Vector2.zero;
                }
                var lr = _dropdown.itemText.rectTransform;
                lr.offsetMin = new Vector2(18f * M, 1f);
                lr.offsetMax = new Vector2(-12f * M, -1f);
            }
        }

        //====================================================================
        // the thong tin / chu giai
        //====================================================================
        void RefreshCard()
        {
            if (!_built) return;
            float M = _m;

            string title, subtitle, note, source;
            List<LegendItem> items = null;
            bool circles = false;

            if (_infoMode)
            {
                title = _infoTitle; subtitle = _infoSubtitle; note = _infoBody; source = _infoSource;
            }
            else
            {
                var data = layerManager != null ? layerManager.GetLegend() : null;
                if (data == null) { _card.gameObject.SetActive(false); return; }
                title = data.title ?? "";
                note = data.note ?? "";
                source = data.source ?? "";
                items = data.items;
                subtitle = items != null && items.Count > 0 ? "Chú giải" : "";
                var cv = layerManager.CurrentView;
                circles = cv != null && cv.fill == "SCOPE_TINT";   // L3: cham do thi -> o mau tron
            }

            bool hasRows = !_infoMode && items != null && items.Count > 0;
            bool hasStats = _infoMode && _infoStats.Count > 0;
            bool show = _infoMode || hasRows || !string.IsNullOrEmpty(note);
            _card.gameObject.SetActive(show);
            if (!show) return;

            // dau the
            _title.text = title;
            SetFont(_title, FontKind.SemiBold, 18f * M);
            _subtitle.text = Upper(subtitle);
            SetFont(_subtitle, FontKind.SemiBold, 10.5f * M);
            _subtitle.gameObject.SetActive(!string.IsNullOrEmpty(subtitle));
            _close.gameObject.SetActive(_infoMode);

            // noi dung
            _rows.gameObject.SetActive(hasRows);
            ClearChildren(_rows);
            if (hasRows) foreach (var it in items) CreateLegendRow(it, circles, M);

            _stats.gameObject.SetActive(hasStats);
            ClearChildren(_stats);
            if (hasStats) BuildStats(M);

            _note.text = note;
            SetFont(_note, FontKind.Regular, 13f * M);
            _note.color = _infoMode ? CInk : CMuted;
            _note.gameObject.SetActive(!string.IsNullOrEmpty(note));

            _source.text = string.IsNullOrEmpty(source) ? "" : "Nguồn: " + source;
            SetFont(_source, FontKind.Regular, 10.5f * M);
            _source.gameObject.SetActive(!string.IsNullOrEmpty(source));

            bool beforeSource = hasRows || hasStats || _note.gameObject.activeSelf;
            _divider.gameObject.SetActive(_source.gameObject.activeSelf && beforeSource);
            var dle = _divider.GetComponent<LayoutElement>();
            dle.minHeight = dle.preferredHeight = Mathf.Max(1f, 1f * M);

            var vlg = _content.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f * M;

            LayoutCard();
        }

        void LayoutCard()
        {
            float M = _m;
            float p = 14f * M;
            float w = _card.sizeDelta.x;
            float closeS = 28f * M;
            bool closeOn = _close.gameObject.activeSelf;

            // dau the
            float textW = w - 2f * p - (closeOn ? closeS + 8f * M : 0f);
            var tr = _title.rectTransform;
            Place(tr, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(p, -p), new Vector2(textW, 10f));
            float th = Mathf.Ceil(_title.preferredHeight);
            tr.sizeDelta = new Vector2(textW, th);
            float headerH = th;
            if (_subtitle.gameObject.activeSelf)
            {
                var sr = _subtitle.rectTransform;
                Place(sr, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(p, -p - th - 3f * M), new Vector2(textW, 10f));
                float sh = Mathf.Ceil(_subtitle.preferredHeight);
                sr.sizeDelta = new Vector2(textW, sh);
                headerH += 3f * M + sh;
            }
            if (closeOn)
            {
                Place(_close, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-p * 0.7f, -p * 0.7f), new Vector2(closeS, closeS));
                headerH = Mathf.Max(headerH, closeS - p * 0.3f);
            }

            // vach duoi dau the
            float hairH = Mathf.Max(1f, 1f * M);
            float lineGap = 8f * M;
            _headerLine.anchorMin = new Vector2(0f, 1f); _headerLine.anchorMax = new Vector2(1f, 1f);
            _headerLine.pivot = new Vector2(0.5f, 1f);
            _headerLine.sizeDelta = new Vector2(-2f * p, hairH);
            _headerLine.anchoredPosition = new Vector2(0f, -(p + headerH + lineGap));

            // vung cuon
            float cw = w - 2f * p;
            _scroll.anchorMin = new Vector2(0f, 1f);
            _scroll.anchorMax = new Vector2(1f, 1f);
            _scroll.pivot = new Vector2(0.5f, 1f);
            _scroll.sizeDelta = new Vector2(-2f * p, 10f);

            if (_rows.gameObject.activeSelf)
            {
                int cols = _rows.childCount >= 4 ? _legendCols : 1;
                float gx = 16f * M;
                _rowsGrid.constraintCount = cols;
                _rowsGrid.spacing = new Vector2(gx, (_portrait ? 4f : 2f) * M);
                _rowsGrid.cellSize = new Vector2((cw - gx * (cols - 1)) / cols, (_portrait ? 24f : 22f) * M);
            }
            if (_stats.gameObject.activeSelf) _statsLayout.spacing = 14f * M;

            LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
            float contentH = LayoutUtility.GetPreferredHeight(_content);
            float top = p + headerH + lineGap + hairH + lineGap;   // noi dung bat dau duoi vach

            float maxScroll = Mathf.Max(40f * M, _cardMaxH - (top + p));
            float scrollH = Mathf.Min(contentH, maxScroll);
            float cardH = top + scrollH + p;
            if (_cardMinH > 0f && cardH < _cardMinH)
            {
                cardH = _cardMinH;
                scrollH = Mathf.Min(contentH, cardH - (top + p));
            }

            _scroll.sizeDelta = new Vector2(-2f * p, scrollH);
            _scroll.anchoredPosition = new Vector2(0f, -top);
            _content.anchoredPosition = Vector2.zero;             // ve dau danh sach
            _scrollRect.velocity = Vector2.zero;
            _scrollRect.enabled = contentH > scrollH + 0.5f;     // khong cuon neu vua
            _card.sizeDelta = new Vector2(w, cardH);
        }

        void CreateLegendRow(LegendItem item, bool circle, float M)
        {
            var row = NewRect("Row", _rows);
            float s = 12f * M;
            var sw = NewRect("Swatch", row);
            Place(sw, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(s, s));
            var si = AddImage(sw, item.color, false);
            if (circle)
            {
                UISprites.SetRadius(si, s * 0.5f);              // cham do thi: tron
            }
            else
            {
                var fr = AddFrame(sw, CInk);                    // o mau: vuong, vien muc
                UISprites.SetFrame(fr, Mathf.Max(1f, 1f * M));
                _frames.Remove(fr);                             // vien mong hon, khong theo vien 1.5
            }

            var t = NewText("Label", row, false, CInk, TextAnchor.MiddleLeft);
            var trt = t.rectTransform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(s + 8f * M, 0f); trt.offsetMax = Vector2.zero;
            t.text = item.label;
            SetFont(t, FontKind.Regular, 13.5f * M);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.resizeTextForBestFit = true;                     // nhan dai thi thu nho chu vua o
            t.resizeTextMinSize = Mathf.RoundToInt(10f * M);
            t.resizeTextMaxSize = Mathf.RoundToInt(13.5f * M);
        }

        void BuildStats(float M)
        {
            for (int i = 0; i < _infoStats.Count; i++)
            {
                if (i > 0)
                {
                    var div = NewRect("Divider", _stats);
                    AddImage(div, CHair, false);
                    var le = div.gameObject.AddComponent<LayoutElement>();
                    le.minWidth = le.preferredWidth = Mathf.Max(1f, 1f * M);
                }
                var st = _infoStats[i];
                var cell = NewRect("Stat", _stats);
                var cle = cell.gameObject.AddComponent<LayoutElement>();
                cle.flexibleWidth = 1f;
                var v = cell.gameObject.AddComponent<VerticalLayoutGroup>();
                v.childControlWidth = true; v.childControlHeight = true;
                v.childForceExpandWidth = true; v.childForceExpandHeight = false;
                v.spacing = 2f * M;

                var l = NewText("Label", cell, true, CMuted, TextAnchor.UpperLeft);
                l.text = Upper(st.label ?? "");
                SetFont(l, FontKind.SemiBold, 10f * M);

                var val = NewText("Value", cell, false, CInk, TextAnchor.LowerLeft);
                val.supportRichText = true;
                int unitSize = Mathf.RoundToInt(11f * M);
                string unit = string.IsNullOrEmpty(st.unit) ? "" :
                    " <size=" + unitSize + "><color=" + MutedHex + ">" + st.unit + "</color></size>";
                val.text = (st.value ?? "") + unit;
                SetFont(val, FontKind.Mono, 20f * M);
            }
        }

        //====================================================================
        // tien ich
        //====================================================================
        enum FontKind { Regular, SemiBold, Mono }

        Font FontFor(FontKind kind)
        {
            if (kind == FontKind.Mono && fontMono != null) return fontMono;
            if (kind == FontKind.SemiBold && fontSemiBold != null) return fontSemiBold;
            if (fontRegular != null) return fontRegular;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        void SetFont(Text t, FontKind kind, float size)
        {
            if (t == null) return;
            t.font = FontFor(kind);
            bool fakeBold = kind == FontKind.SemiBold && fontSemiBold == null;
            t.fontStyle = fakeBold ? FontStyle.Bold : FontStyle.Normal;
            t.fontSize = Mathf.Max(8, Mathf.RoundToInt(size));
        }

        Text NewText(string name, Transform parent, bool semibold, Color color, TextAnchor align)
        {
            var rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = FontFor(semibold ? FontKind.SemiBold : FontKind.Regular);
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = false;
            return t;
        }

        /// <summary>Khung vien (con cua parent, phu kin, khong nhan cham).</summary>
        Image AddFrame(RectTransform parent, Color color)
        {
            var fr = NewRect("Frame", parent);
            Stretch(fr);
            var img = fr.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            UISprites.SetFrame(img, Mathf.Max(2f, 1.5f * _m));
            _frames.Add(img);
            return img;
        }

        static string Upper(string s)
        {
            return string.IsNullOrEmpty(s) ? "" : s.ToUpperInvariant();
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        static Image AddImage(RectTransform rt, Color color, bool raycast)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        static void ClearChildren(RectTransform rt)
        {
            for (int i = rt.childCount - 1; i >= 0; i--)
            {
                var c = rt.GetChild(i).gameObject;
                c.SetActive(false);
                c.transform.SetParent(null, false);
                Destroy(c);
            }
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        static Color Hex(string hex)
        {
            Color c;
            return ColorUtility.TryParseHtmlString(hex, out c) ? c : Color.magenta;
        }
    }
}
