# SP2 Minimap 更新日志：初版 → 2026-11-28

初版文章：  
https://blog.saraconik.dpdns.org/post/4/sp2-minimap-plugin

当前构建：`2026-11-29`，`SP2Minimap.dll` 2,174,976 bytes。

> 中间版本没有严格按版本号发布，下面按功能域汇总“初版之后”的全部主要更新。  
> 初版已有并保留：实时小地图 / 全屏地图、图层开关、空中交通、MCP 风格控制台、HDG / ALT / IAS 自动驾驶、低机动模式、单位制、航点拖动与列表编辑。
>
> 建议正式发版时把版本号从 `2.9` 提到 `3.0`，因为当前已经是完整的航图 / 航线 / VNAV 系统。

---

## 1. 地图与 HUD

### 新增

- 全屏 `DATA` 永久数据编辑模式，页签：
  - `GROUPS`
  - `TMA`
  - `PROC`
  - `ROUTES`
  - `SYNC`
- 完整 `LEGEND` 图例，分两栏：
  - `MAP`：PLAYER / TRAFFIC-AI / SCANNED AIRPORT / OBJECT / SPAWN / TARGET / OWN SHIP
  - `ROUTE`：ROUTE LINE / ARC / WAYPOINT / ACTIVE WPT / LANDING WPT / APPROACH / DIR HANDLE
  - `NAV DATA`：PERM AIRPORT / LANDING POINT / VOR-DME / VORTAC / NDB / FIX 5LNC-5ANNC
  - `ROUTE POINTS`：START / WP0 / MISSING REF / DISABLED WPT
  - `LABELS`：ROUTE LABELS / NAV LABELS
- 图例逐行点击开关，关闭的图层自动变暗；
- `NAV DATA` 总开关 + 机场 / 降落点 / 导航台 / FIX / 标签子开关；
- 小地图工具栏扩展并自动换行：
  `WPT / RTE / NAV / AIR / TRF / TGT / SPN / OBJ / LBL / AC / VNAV / DIST-EVEN / HDG-N`
- 新增 **VNAV 高度速度条**：
  - 小地图下方、ILS 上方；
  - 固定 8 航点窗口；
  - `DIST` 实际距离比例 / `EVEN` 等距切换；
  - 显示速度、高度、航点编号；
  - 航点间使用 AP 实际 VNAV 目标高度线连接；
  - 降落点显示橙色下滑道参考线，延伸到 VNAV 顶部/左边界，并在可见航点 x 位置提供高度对齐刻度；
  - 滚轮左右移动；
  - 上下拖改高度（旋钮方向：向下增加、向上降低）；
  - 左右拖改速度（向右增加）；
  - 非线性速率，松手吸附；
  - 降落航点高度锁定；
  - 右键航点打开属性框；
  - 无航线时显示 `NO ROUTE — LOAD A ROUTE FROM WPT`；
  - 鼠标在 VNAV 上时屏蔽游戏鼠标 / 相机缩放输入。
- 新增 ILS 窗口：
  - 航向道 / 下滑道指针；
  - LOC / GS / DME / CRS / XTE / ALT / PATH / THR；
  - 与 VNAV 目标高度、进近方向共用同一套方向手柄。
- 航图图标重做：
  - 约 2.5× 大小；
  - 加粗线条；
  - 绘制在航线与航点编号之上；
  - 机场 / 降落点 / VOR / VORTAC / NDB / FIX 独立图形。
- 地图光照独立：
  - 固定太阳方向 + 固定环境光；
  - 不随游戏昼夜、天气、世界灯光变化；
  - 地图地形亮度稳定。
- 小地图 / 全屏地图支持：
  - 缩放、平移、航向朝上 / 正北朝上；
  - 图层独立开关；
  - 标签与图标缩放；
  - 海面颜色优化；
  - 全屏顶部 `FOLLOW / FREE`：FREE 模式地图不随飞机移动，方便飞行中精调航线。
- 控制台可缩放、可滚动，页签：
  `AP / ATC / WPT / KEYS`
- `WPT` 页新增航线加载栏：
  - `GRP < >` 选组；
  - 航线 `< >` 选航线；
  - `LOAD` 加载当前飞行计划。

### 修复

- 修复地图光照随世界昼夜变化；
- 修复降落方向手柄超出地图后消失 / 不可抓取：现在贴到地图边缘显示空心框，仍可拖拽，不再时隐时现；
- 修复 VNAV 区域滚轮会传给游戏相机缩放；
- 修复永久点 / 航线图标过小、线太细、被航线覆盖；
- 修复小地图标签超出图框。

---

## 2. 航点与航线

### 新增 / 重做

- 航线模式统一为 **CURVE + XTE**，POLYLINE 完全移除；
- 圆弧航线：
  - 每个转角按半径生成圆弧；
  - 相邻弯共享航段；
  - 放不下圆弧时自动绕路；
  - 已通过航点保留在几何中，航线不会因通过而变形。
- 转弯半径自动公式：

  `R = TAS² / (g · tan(MaxBankDeg × 0.85))`

  - TAS 由航点 IAS + 该高度游戏 ISA 密度换算；
  - 手动半径不能低于最小值；
  - 新航点默认继承上一个航点的高度和速度。
- 通过半径统一为 `PassRadius`，默认 30 m：
  - 航点按沿线进度通过；
  - 降落点必须进入接地点 30 m 内；
  - 旧 `ArrivalRadius` 完全废弃。
- 第一个航点 `WP0 / START`：
  - 不画圆弧；
  - 一开始就视为已通过；
  - 航线从 `WP0 → WP1` 开始；
  - 航点编号从 0 开始。
- 航点插入：
  - 左键选中航点；
  - `Shift + 左键` 在其后插入；
  - 插入后自动退出插入模式；
  - `Ctrl + Shift + 左键` 强制添加自定义航点；
  - 靠近永久点 `Shift + 左键` 自动插入永久点引用，且优先于选中已对齐的路线航点；
  - 同一永久点重复引用时，后续紫色航点标记贴着前一个错开显示；
  - 多组同名点时弹窗选组。
- 降落航点：
  - 独立方向手柄；
  - 跑道方向 / 长度；
  - ILS；
  - 下滑角 / 下滑长度；
  - 进近方向由航线来向决定，避免下滑道反向；
  - 方向手柄超出地图时隐藏；
  - 接地点自动地形吸附；
  - `SNAP GROUND`；
  - 手动 `ELEV`；
  - 橙色虚线进近中心线；
  - `LDG 3.0deg 5.0km` 标签。
- 航点属性框：
  - 高度 / 速度 / 转弯半径；
  - `AUTO` 半径；
  - NORMAL / LANDING 切换；
  - 删除 / 禁用 / 关闭；
  - 高度 50 ft / 10 m 吸附；
  - 右键任意航点打开。
- 全屏地图右键永久点 / 机场 / 降落点：
  - 新的浮动 `NAV POINT` 属性窗口；
  - 可拖动标题栏；
  - 可编辑代码 / 名称 / 类型 / TMA / 高度 / 频率 / 跑道 / ILS / 下滑角 / 方向；
  - 支持 `DUP` / `DEL` / `ADD TO ROUTE`。

---

## 3. 自动驾驶

### 新增 / 重做

- 控制方式改为 `AircraftControls.SetInputOverride`：
  - 只接管 Pitch / Roll / Yaw / Throttle；
  - 不使用 `SetAiControlSystem`，避免游戏崩溃。
- 模式：
  - `HDG`
  - `ALT`
  - `IAS`
  - `VS`
  - `LNAV`
  - `VNAV`
  - `SPD NAV`
  - `APP`
- `VS` 模式：
  - 航迹角 + AOA 修正；
  - 到达目标高度自动捕获；
  - 新增 `VS GAIN`（0.1–10），抑制高度跟不上 / 振荡。
- `LNAV`：
  - FlightMap 式沿线制导；
  - 沿线进度 + 横向偏差 + 前方曲率；
  - 横偏积分；
  - 转弯前馈低通；
  - 新增 `RTE TREND`，抑制重机体左右 S 形摆动；
  - 新增 `RTE LEAD`，回正提前量 = `TAS × 秒数`（默认 8 s，最低 250 m）。
- `ALT / VNAV`：
  - 高度误差 → 俯仰；
  - 垂直速度阻尼；
  - 新增 `ALT TREND`，抑制高度浮沉 / 过冲。
- `APP`：
  - 一键 LNAV + VNAV + HDG + ALT + SPD NAV；
  - 自动关闭 VS；
  - 降落航点入口前过渡到下滑道入口高度；
  - 入口后按下滑角下降；
  - 速度收敛到 Landing IAS；
  - 进入接地点 `PassRadius` 后自动断开 AP。
- 航点更新 / 重载：
  - 清空旧 VS 捕获、横偏积分、油门积分、趋势滤波；
  - 防止旧目标抢新目标；
  - 加载航线后强制目标源回 `WAYPOINT`；
  - 关闭旧 VS 模式，避免固定 VS 压制 VNAV。
- 新增增益：
  - `RTE TREND`
  - `ALT TREND`
  - `RTE LEAD`
  - `VS GAIN`
  - 全部随 craft 预设保存。
- Landing IAS 范围改为 **10–400 kt**，与 AP IAS 使用同一单位换算。
- craft 参数分 `[Craft.<名称>]` 保存 / 读取。
- AP 状态 HUD、`[AP]` / `[Path]` / `[VNAV]` 诊断日志。

---

## 4. 永久航图数据 `.sp2nav`

### 新增

- 多组同时加载，每组独立 `VISIBLE`；
- 组文件：

  `BepInEx/config/SP2Minimap/groups/<组名>.sp2nav`

- 组内包含：
  - 永久点
  - TMA 终端区
  - 进场 / 离场程序 PROC
- `NEW / DUPLICATE / DELETE / RENAME / SAVE / DISCARD`
- 组名冲突自动追加游戏随机呼号；
- 撤销 / 重做：
  - `Ctrl+Z`
  - `Ctrl+Y` / `Ctrl+Shift+Z`
  - 最多 200 步快照；
- 手动保存：
  - `SAVE`
  - `Ctrl+S`
- `.bak` 自动备份；
- 导入 / 导出 / URL 下载；
- 永久点类型：
  - 机场 `ICAO`
  - `VOR`
  - `DME`
  - `VORTAC`
  - `NDB`
  - `FIX`
- 5LNC / 5ANNC：
  - 5LNC：5 个大写字母，组内唯一；
  - 5ANNC：5 位，首字符必须字母，必须属于 4 字母 TMA；
  - 复制时随机替换第 1、3 位直到唯一；
  - 5LNC ↔ 5ANNC 切换自动同步名称；
  - `NAME=CODE` 按钮。
- 机场：
  - 只保留 ICAO；
  - 无方向手柄；
  - 自动包含多个降落点；
  - 降落点名称 = 机场名 + 跑道号；
  - 每个降落点独立方向 / 跑道 / ILS / 下滑参数；
  - `REBUILD LANDINGS`；
  - `+ LANDING` 手动增加。
- TMA 管理页：
  - 4 字母名称；
  - 新建 / 重命名 / 删除；
  - 指定主机场；
  - `ADD SELECTED` / `REMOVE SELECTED`；
  - 成员逐项 `X`；
  - `Ctrl + 右键` 多选后 `PACK SELECTION`；
  - 删除 TMA 时 5ANNC 自动转回 5LNC。
- 进场 / 离场程序：
  - `ARR` / `DEP`；
  - `FROM CURRENT ROUTE`；
  - `ADD SELECTED POINT`；
  - 航点列表逐项删除；
  - `INSERT AFTER SELECTED WPT` 插入当前飞行计划。
- 航线库：
  - 独立文件：

    `BepInEx/config/SP2Minimap/routes/<组名>__<航线名>.sp2nav`

  - `SAVE CURRENT` / `DUP` / `DEL` / `EXPORT`；
  - 同名覆盖；
  - 保存组不会保存航线；
  - 航线永久点引用保存 `组 + 代码 + 类型 + TMA + 本航线高度/速度/半径`；
  - 自定义航点保存完整临时数据；
  - 永久点移动后引用自动更新；
  - 找不到的引用显示红色 `?`；
  - 加载在控制台 `WPT` 页侧栏。
- `CLEAR ROUTE` 只清空当前临时航线，不删除永久点 / TMA / 航线库。

### URL 导入说明

入口：

**全屏 → `DATA` → `SYNC` → 最下方 `URL` 输入框 → `DOWNLOAD`**

URL 必须是**直接返回 `.sp2nav` JSON 文本**的 `http://` 或 `https://` 地址，例如：

- 直链文件地址；
- GitHub `raw.githubusercontent.com/...`；
- Release 里的 `.sp2nav` 资源直链；
- Alist 等网盘的**直链下载**。

不能是：

- 浏览器打开的网页；
- GitHub `blob` 页面；
- 需要登录 / 验证码的页面；
- `.dll`、`.zip`、图片等非 `.sp2nav` 文件。

限制：

- 仅 `http/https`；
- 最大 2 MB；
- 10 秒超时；
- 内容必须是 group 或 route 类型的 `.sp2nav` JSON。

导入行为：

- group → 作为新组加入并选中；
- route → 加入当前组的航线库；
- 名称冲突自动去重；
- 导入前会记录一次撤销快照。

---

## 5. 输入、配置与稳定性

### 新增

- 所有快捷键可在 `KEYS` 页重绑；
- 支持 Ctrl / Shift / Alt 修饰；
- 任意文本框获得焦点时：
  - 所有插件快捷键屏蔽；
  - 游戏输入屏蔽；
- VNAV / 图例 / 面板悬停时屏蔽游戏鼠标输入；
- 新增全局快捷键：
  - `Ctrl+S`
  - `Ctrl+Z`
  - `Ctrl+Y`
  - `Ctrl+Shift+Z`
- 配置新增：
  - `[Layers]`
  - `[Waypoint] ShowRouteLine`
  - `[Data] ShowNav*`
  - `[Vnav] Show / HeightPx / AxisMode`
  - `[AutoPilot] VsGain / RouteTrendGain / RouteLeadSec / AltTrendGain`
- 日志标签扩展：

  `[Map] [Route] [Arc] [Nav] [NAV] [Path] [AP] [VNAV] [Key]`

### 修复

- 修复 `JsonUtility` 静默丢弃嵌套 `group`，导致 `.sp2nav` 变成 47 字节空文件；
- 改用 `Newtonsoft.Json`；
- 修复浮点原点偏移导致永久点落点偏到几公里外；
- 修复降落方向手柄无法拖动；
- 修复方向手柄超出地图不可见；
- 修复地图被世界光照影响；
- 修复旧 VS / 固定目标在航点更新后继续生效；
- 修复 VNAV 滚轮同时缩放游戏相机；
- 修复部分 UI 面板越界与重复 `EndHorizontal` 问题。

---

## 6. 相对初版的快捷键变化

| 初版 | 当前默认 |
|---|---|
| `F5` 全屏 | `Backspace` 全屏 |
| `F6` 小地图 | `小键盘 *` 小地图 |
| `F7` 设置 | 控制台 `KEYS` / 设置页 |
| `F8` 前方加航点 | `PageUp` |
| `F9 / Enter` AP | `PageDown` |
| — | `小键盘 /` 控制台 |

所有键都可以在 `KEYS` 页重新绑定，所以旧习惯可以改回去。

---

## 7. 已知限制

- AP 不接管起落架 / 襟翼 / 刹车 / VTOL；
- `PROC` 插入当前航线不进入 DATA 撤销栈；
- 永久数据只能在全屏 `DATA` 中编辑；
- 永久数据图层按类别共享开关；
- 地形高度采样少数位置可能回落到海平面；
- VNAV 条只在小地图模式显示，全屏不显示；
- 航线库条目不会自动加载，需要在 `WPT` 页 `LOAD`；
- 旧版空 `.sp2nav` 文件（47 字节）不可恢复。
