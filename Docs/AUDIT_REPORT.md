# AR Globe – Read-Only Audit Report

Generated: 2026-12-01. Read-only inspection; no files modified.

## 1. ENVIRONMENT

| Item | Finding |
|---|---|
| Unity version | `ProjectSettings/ProjectVersion.txt`: `m_EditorVersion: 6000.6.4f1` (Unity 6.6). |
| Packages manifest | `Packages/manifest.json`: Vuforia = `com.ptc.vuforia.engine` at `file:com.ptc.vuforia.engine-11.4.4.tgz` (11.4.4). `com.unity.inputsystem: 1.20.0` IS present in dependencies. |
| packages-lock dependents on inputsystem | `com.ptc.vuforia.engine` declares dependency on `com.unity.inputsystem` 1.11.2. No other package listed as depending on it (root deps only). |
| Active Input Handler | `ProjectSettings/ProjectSettings.asset` line 799: `activeInputHandler: 0` → **Input Manager (Old)**. Conforms to constraint. |
| Input System package present but unused by code | `com.unity.inputsystem` is in manifest but no script references `UnityEngine.InputSystem` / `InputSystemUIInputModule` / `StandaloneInputModule`. |
| Android target settings | `AndroidMinSdkVersion: 29`, `AndroidTargetSdkVersion: 0`, `AndroidBuildApkPerCpuArchitecture: 0`, `AndroidIsGame: 1`, `AndroidTVCompatibility: 0`. `defaultScreenOrientation: 4` (landscape). |
| Graphics API | `ProjectSettings.asset` `m_BuildTargetGraphicsAPIs` → `AndroidPlayer` APIs auto (`m_Automatic: 1`). Built-in pipeline confirmed. |
| Render pipeline | `GraphicsSettings.asset` `m_CustomRenderPipeline: {fileID: 0}` → Built-in. `QualitySettings.asset`: no SRP. Shader `ARGlobe/Choropleth` uses `UnityCG.cginc`, built-in. |
| Scene EventSystem | **NOT FOUND**: no `EventSystem`, `StandaloneInputModule`, or `InputSystemUIInputModule` anywhere in `Assets/Scenes/SampleScene.unity`. No UI raycast module present in scene. |

Scene in Build Settings: `EditorBuildSettings.asset` → only scene: `Assets/Scenes/SampleScene.unity` (enabled).

## 2. SCRIPTS

### 2.1 Inventory

| Path | Class name(s) | Namespace | MonoBehaviour? |
|---|---|---|---|
| `Assets/Scripts/Core/GlobeView.cs` | `GeoUtils` (static), `GlobeView` | `ARGlobe` | Yes (`GlobeView`) |
| `Assets/Scripts/Core/GlobeController.cs` | `GlobeController` | `ARGlobe` | Yes |
| `Assets/Scripts/Core/ARTrackingSmoother.cs` | `ARTrackingSmoother` | (none) | Yes |
| `Assets/Scripts/Core/ARInteractivity.cs` | `ARGestureController` | (none) | Yes |
| `Assets/Scripts/Core/Billboard.cs` | `Billboard` | `ARGlobe` | Yes |
| `Assets/Scripts/Core/CityRef.cs` | `CityRef` | `ARGlobe` | Yes |
| `Assets/Scripts/Data/GlobeData.cs` | `DataStore` + serializable DTOs (`Country`, `City`, `Lesson`, `Region`, `Stat`, `Bin`, `Cat`, `CityLevel`, `CityOverride`, `LayerDef`, `QuizItem`) | `ARGlobe` | No (static) |
| `Assets/Scripts/Layers/IGlobeLayer.cs` | `LegendItem` (struct), `LayerContext`, `IGlobeLayer` | `ARGlobe` | No |
| `Assets/Scripts/Layers/FillLayer.cs` | `FillLayer` | `ARGlobe` | No (implements `IGlobeLayer`) |
| `Assets/Scripts/Layers/CitiesLayer.cs` | `CitiesLayer` | `ARGlobe` | No (implements `IGlobeLayer`) |
| `Assets/Scripts/Layers/LayerManager.cs` | `LayerManager` | `ARGlobe` | Yes |
| `Assets/Scripts/GlobeQuickTest.cs` | `GlobeQuickTest` | (none) | Yes |
| `Assets/Editor/Migration/AddVuforiaEnginePackage.cs` | `AddVuforiaEnginePackage` | (none) | Editor `[InitializeOnLoad]` |

### 2.2 Naming / namespace / duplicate flags

- **File/class mismatch**: `Assets/Scripts/Core/ARInteractivity.cs` contains class `ARGestureController`. Context expects an `ARGestureController` class; file named `ARInteractivity.cs`. MISMATCH.
- `GlobeQuickTest.cs` contains `GlobeQuickTest` (no `ARGlobe` namespace). File/class match, but missing namespace `ARGlobe`.
- `ARTrackingSmoother.cs` contains `ARTrackingSmoother` with NO namespace. File/class match, missing namespace `ARGlobe`.
- `ARInteractivity.cs` contains `ARGestureController` with NO namespace. File/class mismatch AND missing namespace.
- No duplicate class names found across the 12 .cs files.

### 2.3 Public API & behavior per key class

**GlobeView** (`ARGlobe.GlobeView`, MonoBehaviour)
- Public fields: `Renderer globe`; `float radius = 0.5f`; `float lonOffsetDeg = 0f`.
- Public methods: `ClearPalette()`, `SetCountry(int id, Color color)`, `Apply()`, `SetHighlight(int countryId)`, `ShowParallels(bool on)`, `LatLonToLocal(float lat, float lon)`.
- Behavior:
  - Awake: grabs renderer material, instantiates a 256×1 RGBA32 palette texture (Point/Clamp), clears palette, applies, `SetHighlight(-1)`.
  - `CacheMesh()` reads `_vertices`, `_uvs`, `_triangles` from the globe mesh (readable required).
  - `LatLonToLocal` iterates all triangles doing UV→barycentric→vertex lookup, returns `local.normalized * radius`.

**GlobeController** (`ARGlobe.GlobeController`, MonoBehaviour)
- Public fields: `Transform globeRoot`; `GlobeView view`; `Camera arCamera`.
- Public methods: `FocusOn(float lat, float lon, float duration=0.8f)`, `FocusAsia()`.
- Behavior:
  - `FocusOn` starts coroutine `Rotate(lat, lon, duration)`, stopping any running one.
  - `FocusAsia()` calls `FocusOn(33f, 90f, 0.4f)` (comment: "Dùng để test Bài 6 từ sự kiện On Target Found").
  - `Rotate`: computes aim rotation so target points at camera, then applies roll correction via `Vector3.SignedAngle(projectedNorth, projectedScreenUp, toCamera)` (camera-up roll correction), then `Quaternion.Slerp` with `Mathf.SmoothStep`.
- **`FocusOn` is NOT called in `Awake`/`Start`** (no `Start` or `Awake` method at all in the class). Only `FocusAsia()` exists as a test entry point.
- `FocusAsia` **exists**.
- Camera-up roll correction: **YES** — uses projected north vs `cam.transform.up`, `Vector3.SignedAngle`.

**LayerManager** (`ARGlobe.LayerManager`, MonoBehaviour)
- Public fields: `GlobeView view`; `GlobeController controller`; `Material cityDotMaterial`; `GameObject cityLabelPrefab`; `int labelMaxLevel = 2`.
- Public methods: `GetLayer(string)`, `ApplyLesson(int)`, `ApplyLesson(Lesson)`, `SetScope(params string[])`, `SetFill(string)`, `ToggleObject(string,bool)`, `SetCityDetail(int)`, `Highlight(int)`. Events: `LessonApplied`, `FillChanged`, `ObjectToggled`, `PanelsChanged`.
- Behavior:
  - Awake: calls `DataStore.Load()`, builds layers from `DataStore.LayerDefs` (`cities` type → `CitiesLayer`, else `FillLayer`).
  - `ApplyLesson(int)` → `DataStore.FindLesson(lessonNumber)` → `ApplyLesson(Lesson)`. **Depends on lessons.json.**
  - `ApplyLesson(Lesson)`: hides active objects, sets scope from `l.scope`, sets `_fillId = l.fill`, activates `l.objects`, repaints, sets city detail, and **calls `controller.FocusOn(l.lat, l.lon)`** if controller assigned.
  - `Repaint()`: clears palette, shows current fill layer, `ShowParallels(CurrentFill == "L0")`, `SetHighlight(-1)`, re-shows active objects.
  - Layers selected via `SetFill(layerId)` / scoped via `SetScope(regions)` / applied via `ApplyLesson`. Objects (`L3`) toggled via `ToggleObject`.
- **No dropdown, no UI, no raycast, no selection/popup code in LayerManager.** Events exist for UI to bind to, but no UI code present.

**FillLayer** (implements `IGlobeLayer`)
- Constructor takes `LayerDef`; builds `_binColors`/`_catColors`/`_legend` from `def.bins`/`def.cats`.
- Public: `Id`, `Title`, `Legend`, `Show(LayerContext)`, `Hide()`.
- Behavior:
  - `Show`: for each country, if in scope (or forced for L4_EU `eu_member==1`), `SetCountry(c.id, ColorFor(c))`.
  - `ColorFor`: `region` → region color; `bins` → value from field, `-1` → `_noData` ("Chưa có dữ liệu"), else first bin with `v >= min`; `category` → match text field to cat value, else `_noData`.
  - Missing data (`-1`) treated as no-data, never 0.

**CitiesLayer** (implements `IGlobeLayer`)
- Constructor: `(LayerDef def, GlobeView view, Material dotMaterial, GameObject labelPrefab, int labelMaxLevel)`.
- Public: `Id`, `Title`, `Legend`, `Show(LayerContext)`, `Hide()`, `SetDetail(int maxLevel)`.
- Behavior:
  - `Show`: builds `_root = new GameObject("CitiesLayer")` parented to `view.globe.transform`. For each city in `DataStore.Cities`: skip if `city.region_sgk` not in scope; `ResolveLevel` (overrides first, else population thresholds); `level <= 0` → skip; creates a Sphere primitive at `dir * (radius + 0.002f)`, scale `lv.radius * 2`, material from color, adds `CityRef`; optional label via `_labelPrefab` if `level <= labelMaxLevel`, with `Billboard`.
  - `ResolveLevel`: override dict from `lesson.cityOverrides` keyed by city name; else iterate `levels` (sorted desc by `min`), first `population >= min` returns `level`; else 0.
  - **Reads `cityLevels`/`cityOverrides` from the active Lesson; falls back to `_def.levels` from layers.json.** Uses `city.region_sgk` for scope filtering.

**IGlobeLayer / LayerContext**
- `LayerContext.InScope(Country c)`: true if `scope.Contains(c.region_sgk)`, or `c.also_regions` contains any scoped region (RUS → Europe+Asia).

**GlobeData / DataStore** (static, no MonoBehaviour)
- `Load()` reads all 6 JSONs from `Assets/Resources/` via `Resources.Load<TextAsset>`.
- Public static: `Countries`, `Cities`, `Lessons`, `Regions`, `Stats`, `LayerDefs`, `CountryById`, `CountryByIso`; `FindLesson(int)`, `FindLayer(string)`, `ParseColor(string)`.
- Missing JSON values are `-1` (per comment).

**ARTrackingSmoother** (no namespace, MonoBehaviour)
- Public fields: `Transform trackingTarget`; `float positionSharpness = 12f`; `float rotationSharpness = 12f`.
- Public method: `ResetSmoothing()` (sets `_initialized = false`).
- Behavior: LateUpdate exponentially smoothes position/rotation toward `trackingTarget` offset pose. Sharpness default **12f** (scene overrides to 8). `ResetSmoothing()` **exists**.
- In scene: `trackingTarget` assigned to ImageTarget; `positionSharpness: 8`, `rotationSharpness: 8`.

**ARGestureController** (class in `ARInteractivity.cs`, no namespace, MonoBehaviour)
- Input API: `UnityEngine.Input` (`Input.touchCount`, `Input.GetTouch`, `Input.GetMouseButton`, `Input.GetAxis`). **Old Input Manager API** — conforms.
- Tap vs drag: **NOT distinguished.** `touch.phase == TouchPhase.Moved` rotates; no `Began`/`Ended` tap detection, no selection/popup logic.
- UI blocking: **NOT using `EventSystem.IsPointerOverGameObject(fingerId)`.** Editor path uses `IsPointerOverThisObject(screenPosition)` doing a `Physics.Raycast` and checking `hit.transform == transform`. No UI touch blocking at all.
- Transform rotated/scaled: `transform` (the GameObject it's on — the **Globe** GameObject, since component is on Globe).
- min/max scale in code: `minScale = 0.01f`, `maxScale = 0.2f` (field defaults). **Scene Inspector overrides:** `minScale: 0.5`, `maxScale: 1`, `zoomSpeed: 0.0005`, `rotationSpeed: 0.5`. Code defaults (0.01/0.2) contradict context (0.5/2) and scene (0.5/1).

### 2.4 Compile risks

- `ARGestureController` (in `ARInteractivity.cs`) is in **no namespace** while all other globe classes are in `ARGlobe`; references from other scripts (none found) would need fully-qualified name.
- `GlobeQuickTest` and `ARTrackingSmoother` lack `ARGlobe` namespace.
- `CitiesLayer.MatFor` calls `Shader.Find("Unlit/Color")` — comment warns shader stripping may remove it in build; `M_CityDot.mat` uses built-in Unlit/Color shader (fileID 10755).
- `GlobeView.LatLonToLocal` throws if UV not covered; requires **readable mesh**. Built-in Unity Sphere mesh may not be readable at runtime — needs `Read/Write Enabled` on the mesh asset or a custom mesh.
- `FillLayer.Show` forces L4_EU for `eu_member == 1` regardless of scope (Cyprus in Asia drawn under EU).
- `LayerManager.ApplyLesson(Lesson)` calls `controller.FocusOn(...)` — auto-rotates globe on lesson apply, contrary to "tap must never auto-rotate" product rule (though this is lesson-driven, not tap-driven).
- `ARInteractivity.cs` fields `minScale`/`maxScale` defaults (0.01/0.2) are unreachable because scene Inspector sets 0.5/1; code defaults are dead values but not compile errors.

## 3. JSON DATA

### 3.1 Files loaded by code (Resources.Load paths) and sizes

All loaded by `DataStore.Read<T>(file)` from `Assets/Resources/<file>.json`:

| File | Size | Loaded by code? |
|---|---|---|
| `countries.json` | 130,033 B | Yes (`Countries`) |
| `cities.json` | 108,737 B | Yes (`Cities`) |
| `layers.json` | 2,902 B | Yes (`LayerDefs`) |
| `lessons.json` | 6,828 B | Yes (`Lessons`) |
| `regions.json` | 638 B | Yes (`Regions`) |
| `continent_stats.json` | 4,429 B | Yes (`Stats`) |

### 3.2 countries.json

- Count: **242**. IDs unique, range **1–242**.
- Field names: `id, iso3, iso3_wb, name, name_vi, name_vi_source, region_sgk, continent_ne, subregion, asia_region, pop_source, population, density_2020, density_source, urban_pct_2020, urban_source, lat_anchor, lon_anchor, also_regions, eu_member, area_km2`.
- `urban_pct_2020 != -1`: **217**. `density_2020 != -1`: **242** (all).
- `also_regions` field: **present** (string array).
- `region_sgk` distribution: Africa, Antarctica, Asia, Europe, LatinAmerica, NorthAmerica, Oceania, Other.

Specific records:
- **ATC**: iso3_wb=AUS, population=25649248, density_2020=3.33, urban_pct_2020=87.27. (Note: iso3_wb is AUS, likely a data quirk.)
- **IOA**: iso3_wb=AUS, population=25649248, density_2020=3.33, urban_pct_2020=87.27. region_sgk=Other.
- **CYP**: region_sgk=Europe, asia_region="", eu_member=1.
- **RUS**: region_sgk=Europe, asia_region="Bắc Á", also_regions=["Asia"], eu_member=0, urban_pct_2020=74.69.
- `region_sgk == "Other"`: ATF, HMD present (and others).

### 3.3 cities.json

- Count: **508**.
- Field names: `name, name_vi, iso3, region_sgk, source, lat, lon, population, level, is_capital`.
- `name_vi` non-empty: **51**.
- **"Shenyeng" exists**: YES (1 record, CHN, Asia, lat 41.8069, lon 123.448, pop 4,787,000, level 4).
- Double spaces in names: "St.  Petersburg", "Washington,  D.C.", "Ft.  Worth".
- "Vila Velha": **2 records** (same name/pop, different lat/lon: one at 3.2167,-51.2167 likely data error — that's not Brazil; the real one at -20.3676,-40.318).
- Duplicate names: Hyderabad, Santiago, Birmingham, Suzhou, Vila Velha.

### 3.4 layers.json

| ID | Type | Title | Field | Bins (min, color, label) |
|---|---|---|---|---|
| L0 | region | Vị trí địa lí | — | — (region color) |
| L1 | bins | Mật độ dân số 2020 (người/km²) | density_2020 | (250.01, #B2182B, Trên 250), (100.01, #F26B38, 101–250), (25.0, #FDBE5D, 25–100), (0.0, #FFF3B0, Dưới 25) |
| L2 | bins | Tỉ lệ dân đô thị 2020 (%) | urban_pct_2020 | (90.0, #0B6E4F, Từ 90% trở lên), (80.0, #34A27F, 80 đến dưới 90), (70.0, #8FD0B0, 70 đến dưới 80), (0.0, #D9F0E3, Dưới 70) |
| L4_EU | category | Liên minh châu Âu (EU) | eu_member | cats: (1, #2A5CAA, Thành viên EU), (0, #8E8E8E, Ngoài EU) |
| L4_ASIA | category | Các khu vực châu Á | asia_region | cats: Bắc Á #5B7DB1, Trung Á #8E5EA2, Tây Á #29A0B1, Nam Á #76B041, Đông Á #E4572E, Đông Nam Á #F3A712 |
| L3 | cities | Đô thị lớn (triệu người) | — | levels: (1, 20M, #E53935, Từ 20 triệu, 0.02), (2, 10M, #2E9E4F, 10–20M, 0.015), (3, 5M, #E84393, 5–10M, 0.011), (4, 0, #2D9CDB, Dưới 5 triệu, 0.008) |

L1/L2 bin min/max and labels quoted above. Legend includes "Không có dữ liệu" (no-data) color appended for bins.

### 3.5 lessons.json

- Count: **13 lessons** (lessons 1,2,4,5,6,7,9,10,13,15,17,18,19).
- Lesson 10 has `fill:` **empty** (`"fill": `) with `panels: ['L5']` — no fill layer.
- Code **still requires lessons.json** via `LayerManager.ApplyLesson(int)` / `DataStore.FindLesson`.

### 3.6 regions.json

- Count: 7. IDs: Europe, Asia, Africa, NorthAmerica, LatinAmerica, Oceania, Antarctica. All have `name_vi` and lat/lon.

### 3.7 continent_stats.json

- Count: 32 stats. Fields: `region, metric, source, value, year`.
- Values equal to -1: NorthAmerica population_million, LatinAmerica population_million, Oceania population_million, LatinAmerica urban_pct, Oceania urban_pct (5 entries marked "SGK chưa nhập").

### 3.8 OLD vs NEW data set verdict

| Criterion | OLD (242/505, no cityLevels, all urban -1) | NEWER v2 | THIS PROJECT |
|---|---|---|---|
| country count | 242 | — | **242** |
| city count | 505 | 508 | **508** |
| cityLevels/overrides | no | yes | **yes** (in lessons + layers) |
| urban_pct_2020 != -1 count | 0 | ~217 | **217** |
| RUS also_regions | no | yes | **yes** (["Asia"]) |
| `also_regions` field | no | yes | **yes** |

**Verdict: MIXED / NEWER v2.** City count is 508 (v2), urban data present (217), `cityLevels`/`cityOverrides` used, RUS `also_regions=["Asia"]`. Country count 242 matches both. The data set is the **newer v2 set**, not the old one.

## 4. SCENE WIRING (SampleScene.unity)

Hierarchy under ImageTarget:
- `ImageTarget` (root) → `TrackingSmooth` → `GlobeRoot` → `Globe`.
- `Manager` is a separate scene root (not under ImageTarget).

### Transforms
| Object | LocalPosition | LocalRotation | LocalScale |
|---|---|---|---|
| TrackingSmooth | (0,0,0) | identity | (1,1,1) |
| GlobeRoot | (0, 0.12, 0) | identity | (0.15, 0.15, 0.15) |
| Globe | (0,0,0) | identity | (1,1,1) |
| Manager | (-0.00214, 0, 0.06664) | identity | (1,1,1) |

### Components on Globe
- MeshRenderer: material `M_Globe` (fileID b2df34b0…). Casts/receives shadows = 1.
- MeshFilter: mesh = built-in Sphere (`fileID: 10207`).
- MeshCollider: `m_Convex: 0`, mesh = built-in Sphere. **MeshCollider (not SphereCollider).**
- MonoBehaviours: `ARGlobe.GlobeView` (`globe` = self renderer, radius 0.5, lonOffset 0), `ARInteractivity` (ARGestureController; rotationSpeed 0.5, zoomSpeed 0.0005, minScale **0.5**, maxScale **1**).
- No `Billboard` on Globe; no `CitiesLayer` root present at edit time (created at runtime by CitiesLayer.Show).

### Components on Manager
- `ARGlobe.GlobeController`: `globeRoot` = GlobeRoot transform, `view` = GlobeView, `arCamera` = ARCamera camera. **All assigned.**
- `ARGlobe.LayerManager`: `view` = GlobeView, `controller` = GlobeController, `cityDotMaterial` = M_CityDot (assigned), `cityLabelPrefab` = **{fileID: 0} MISSING**, `labelMaxLevel: 2`.
- `GlobeQuickTest`: `layerManager` = LayerManager. **Assigned.**

### ARTrackingSmoother (on TrackingSmooth)
- `trackingTarget` = ImageTarget transform (fileID 1091034782). **Assigned.** `positionSharpness: 8`, `rotationSharpness: 8`.

### ImageTarget
- `DefaultObserverEventHandler`: `StatusFilter: 1`, `UsePoseSmoothing: 1`. `OnTargetFound`/`OnTargetLost` persistent calls: **empty (no listeners)**.
- `ImageTargetBehaviour`: `mTrackableName: marker_scaled`, width 0.2, height 0.1457. `RuntimeOcclusion: 0`, `RuntimeCollider: 0`.
- No explicit "Use Smooth Transition" field visible; `UsePoseSmoothing: 1` on observer handler.

**Missing references:** `LayerManager.cityLabelPrefab` (fileID 0). All other serialized references resolved.

## 5. TEXTURES & MATERIALS

### M_Globe material
- Shader: `ARGlobe/Choropleth` (guid 1c528124…).
- `_BaseTex`: earth_base_gray_4096 (guid 087135c5…), scale 1/1, offset 0/0.
- `_IdTex`: country_id_4096 (guid 21d6ab14…), scale 1/1, offset 0/0.
- `_Palette`: **{fileID: 0} NOT ASSIGNED** (set at runtime by GlobeView).
- `_BorderWidth: 1.5`, `_Highlight: -1`, `_ParallelsOn: 0`.
- `_BorderColor: (1,1,1,1)`, `_ParallelColor: (1,0.85,0.3,1)`.
- `_MainTex` unassigned (shader doesn't use it).

### Texture importer settings

| Texture | sRGB | isReadable | mipmaps | filterMode | wrapMode | maxSize | compression | Android override |
|---|---|---|---|---|---|---|---|---|
| country_id_4096.png | 0 | **1** | enable 0 | 0 (Point) | 1 (Repeat) | 2048 | Default -1 | Android: maxSize 2048, format -1, compression 1 |
| earth_base_gray_4096.png | **1** | 0 | enable 1 | 1 (Bilinear) | 0 (Clamp) | 2048 | Default -1 | Android: maxSize 2048, format -1, compression 1 |

- Country ID texture: **isReadable=1** (needed? GlobeView reads mesh UVs, not texture pixels; readable not strictly needed for shader but set). sRGB=0 (correct for ID data). Filter=Point (correct for ID lookup). Wrap=Repeat.
- Base gray texture: sRGB=1, isReadable=0, filter=Bilinear, wrap=Clamp.

### Globe mesh readability
- MeshFilter uses built-in Sphere (`fileID: 10207`). `GlobeView.CacheMesh()` accesses `mesh.vertices`/`uv`/`triangles`. **Built-in sphere mesh is NOT readable by default** — this is a runtime risk unless the mesh asset has Read/Write enabled or a custom readable mesh is assigned. UNCERTAIN whether the project assigns a readable mesh; scene uses built-in sphere.

## 6. SUMMARY

### Top 10 discrepancies vs PROJECT CONTEXT (by severity)

1. **No dropdown UI / "Lớp thông tin" layer picker exists anywhere.** No UI canvas, no dropdown, no selection/popup code. The product requires a single bottom dropdown choosing layer; none present. (BLOCKER for product direction)
2. **No EventSystem / input module in scene.** `activeInputHandler: 0` (Old) is correct, but there's no `StandaloneInputModule` and no `EventSystem` GameObject, so UI raycast and `IsPointerOverGameObject` cannot work. UI touches would pass through to globe.
3. **`ARGestureController` does not distinguish tap vs drag.** Only `TouchPhase.Moved` rotates; no tap detection, no selection, no popup. No `EventSystem.IsPointerOverGameObject(fingerId)` UI blocking.
4. **`ARInteractivity.cs` file/class mismatch** (`ARGestureController` class in `ARInteractivity.cs`) and `ARTrackingSmoother`/`GlobeQuickTest`/`ARGestureController` lack `ARGlobe` namespace.
5. **`GlobeView` uses built-in Sphere mesh** which is likely **not readable** (`CacheMesh()` reads vertices/uvs/triangles). Risk of `InvalidOperationException` at runtime unless Read/Write enabled.
6. **`LayerManager.ApplyLesson` calls `controller.FocusOn(l.lat, l.lon)`** — auto-rotates the globe on lesson apply, contrary to "changing layer must NOT change view angle" and "tap never auto-rotates."
7. **`ARGestureController` code defaults `minScale=0.01, maxScale=0.2`** contradict context (0.5/2) and scene Inspector (0.5/1). Context says Min 0.5 / Max 2 / Zoom Speed 0.001 — none match exactly (scene maxScale=1, code zoomSpeed=0.0005 field / 0.1 editor multiplier).
8. **`LayerManager.cityLabelPrefab` is missing (fileID 0)** in scene. L3 labels won't show.
9. **No `CitiesLayer` root ("CitiesLayer") exists in scene at edit time** — it's created at runtime by `CitiesLayer.Show`, so not a scene defect, but dots are parented to `view.globe.transform` (Globe), consistent with context.
10. **FocusOn camera-up roll correction present and correct** — uses `Vector3.SignedAngle(projectedNorth, projectedScreenUp, toCamera)`. (Conforms, listed for completeness.)

### Data-set match
**NEWER v2 set** (508 cities, 217 urban_pct != -1, cityLevels/overrides present, RUS also_regions=["Asia"]). Not the OLD set.

### Files to send to architect for review
- `Assets/Scripts/Core/ARInteractivity.cs` (contains ARGestureController — needs rewrite for tap/drag + UI blocking)
- `Assets/Scripts/Core/GlobeView.cs` (LatLonToLocal + readable mesh dependency)
- `Assets/Scripts/Layers/LayerManager.cs` (ApplyLesson auto-rotates; no UI events bound)
- `Assets/Scripts/Core/GlobeController.cs` (FocusOn called from ApplyLesson)
- `Assets/Scenes/SampleScene.unity` (missing cityLabelPrefab, no EventSystem, no dropdown UI)
- `Assets/Resources/layers.json` and `lessons.json` (layer/lesson definitions)
- `Assets/Resources/countries.json` and `cities.json` (data verification)
- `Assets/Shaders/GlobeChoropleth.shader` (UV-based, no _ST — conforms)
