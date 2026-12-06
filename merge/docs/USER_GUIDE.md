# SP2 Minimap / Skaviind Flight Console 使用指南

适用于 SimplePlanes 2 + BepInEx 5。

> 文档版本：2026-11-29，对应 `SP2Minimap.dll` 2,174,976 bytes。

---

## 1. 这个 Mod 能做什么

- 小地图 / 全屏地图，支持缩放、平移、图层开关、航向朝上或正北朝上
- 完整图例：所有地图图标 / 航线 / 进近 / 永久数据图标都可单独点击开关
- VNAV 高度速度条：8 航点窗口、实际距离/等距切换、拖拽改高度/速度
- 本地航点：添加、拖动、删除、属性编辑
- 航线：圆弧 + 横向修正
- 航线库：保存 / 复制 / 删除 / 导出，在控制台 `WPT` 页选择并加载
- 永久数据组（`.sp2nav`）：机场 / 5LNC / 5ANNC / 终端区 / 航线库 / 进场离场程序
- 航图风格永久航点图标
- 航点手动转弯半径（可大于等于最小 TAS 转弯半径）
- 降落航点：下滑角、下滑道长度、ILS 窗口
- 自动驾驶：HDG / ALT / IAS / VS / LNAV / VNAV / SPD NAV / APP
- 航线 / 高度回归趋势阻尼：抑制舵效低、机体重时的左右摆动和高度浮沉
- 控制台可缩到很小，用滚轮滚动查看全部内容

---

## 2. 安装

1. 安装 BepInEx 5（x64）。
2. 把 `SP2Minimap.dll` 放进：

   ```
   SimplePlanes 2\BepInEx\plugins\
   ```

3. 启动游戏，控制台出现 `SP2 Minimap` 日志即加载成功。
4. 配置文件自动生成在：

   ```
   SimplePlanes 2\BepInEx\config\com.sp2.minimap.cfg
   ```

卸载：删除 `plugins\SP2Minimap.dll`，配置文件可保留或删除。

---

## 3. 快速上手（5 分钟）

1. 按 `小键盘 *` 打开小地图。
2. 按 `小键盘 /` 打开飞行控制台。
3. 在地图上 **Shift + 左键** 添加航点（或按 `PageUp` 在当前航向前方 500 m 添加）；新航点默认沿用上一个航点的高度和速度。
   先 **左键单击** 一个航点（黄色高亮 + 提示），再 **Shift + 左键** 可以在该航点之后插入航点。
4. 右键航点 → 打开属性窗口，设置高度、速度、转弯半径，或改成 **LANDING**。
5. WPT 页确认航线是 `CURVE + XTE`（唯一模式）。
6. 点 `ENGAGE` 或按 `PageDown` 接通自动驾驶。
7. 打开 `LNAV`（水平导航）和 `VNAV`（高度导航），或直接点 `APP`。
8. **全屏**下点顶部 `DATA` 进入永久数据编辑；页签为 `GROUPS / TMA / PROC / ROUTES / SYNC`；`Ctrl+S` 保存。
9. 保存的航线在控制台 `WPT` 页侧栏选择 `LOAD` 加载；保存/编辑仍在 `DATA > ROUTES`。

---

## 4. 默认快捷键

| 功能 | 默认键 |
|---|---|
| 显示 / 隐藏小地图 | `小键盘 *` |
| 显示 / 隐藏控制台 | `小键盘 /` |
| 全屏地图 | `Backspace` |
| 在前方 500 m 添加航点 | `PageUp` |
| 接通 / 断开自动驾驶 | `PageDown` |
| 保存（组 / 当前航线） | `Ctrl + S` |
| 靠近永久点插入引用 | `Shift + 左键` |
| 强制添加自定义航点 | `Ctrl + Shift + 左键` |
| 选择永久点打包终端区 | `Ctrl + 右键` |
| 撤销 DATA 修改 | `Ctrl + Z` |
| 重做 DATA 修改 | `Ctrl + Y` / `Ctrl + Shift + Z` |

- 所有按键都可以在控制台 **KEYS** 页重新绑定；
- 支持可选的组合键修饰（Ctrl / Shift / Alt）；
- **任意文本框获得焦点时，所有快捷键和游戏输入都会被屏蔽**，回车或点空白处退出输入。
- 设置会写入配置文件并持久化。

---

## 5. 界面总览

### 5.1 小地图

- 鼠标滚轮：缩放；
- 左键拖拽地图：移动小地图窗口；
- 左键单击航点：选中（黄色高亮 + 插入提示）；
- `Shift + 左键`：添加航点；若已有选中航点，则插入到该航点之后（高度/速度沿用该航点），插入后自动退出插入模式；
- 左键拖拽航点：移动航点；
- 拖拽航点时按 `Delete`：删除该航点；
- 右键航点：打开属性窗口（同时取消插入模式）。

小地图下方工具栏（窗口较窄时自动换行）：

```
WPT  RTE  NAV  AIR  TRF  TGT  SPN  OBJ  LBL  AC  VNAV  DIST/EVEN  HDG/N
```

- `WPT`：航线航点图标 / 标签 / 进近线；
- `RTE`：航线路径与转弯圆弧；
- `NAV`：永久数据总开关（机场 / 降落点 / 导航台 / 5LNC / 5ANNC）；
- `AIR/TRF/TGT/SPN/OBJ`：扫描机场 / 其他飞机 / 目标 / 出生点 / 自定义物体；
- `LBL`：航线标签；
- `AC`：本机图标；
- `VNAV`：显示 / 隐藏小地图下方的 VNAV 高度速度条；
- `DIST` / `EVEN`：VNAV 横轴切换，实际距离比例 / 8 航点等距；
- 最后一个按钮：
  - `HDG`：飞机航向朝上；
  - `N`：正北朝上。

> 地图使用独立的地图光照：固定太阳方向 + 固定环境光，**不随游戏昼夜、天气或世界灯光变亮/变暗**，地形亮度保持稳定。

#### VNAV 高度速度条

小地图下方、ILS 窗口上方新增长方形 VNAV 显示条（仅小地图模式，全屏不显示）。

```
小地图
小地图工具栏
VNAV 条
ILS 窗口
```

- 固定显示 **8 个航点**，顶部显示当前窗口，例如 `3-10/24`；
- 没有当前航线时显示 `NO ROUTE — LOAD A ROUTE FROM WPT`（航线库条目不会自动加载，需要在控制台 `WPT` 页点 `LOAD`）；
- 横轴：
  - `DIST`：按航点间实际航程距离比例；
  - `EVEN`：8 个航点等距排列；
  - 工具栏按钮切换；
- 纵轴为高度，左侧显示 3 个高度刻度；
- 每个航点显示：速度、高度、航点编号；
- 航点之间用 **AP 实际使用的 VNAV 目标高度线**连接：
  - 普通航段：前后航点高度线性插值；
  - 降落航段：包含下滑道入口和下滑角；
- 降落点额外显示 **橙色下滑道参考线**：
  - 从接地点按 `GLIDE ANGLE` 向回延伸；
  - 一直画到 VNAV 顶部或左边界，先到者为准；
  - 在可见航点的 x 位置画橙色对齐刻度，表示该航点要在下滑道上所需的高度；
  - `DIST` 模式按实际距离比例；`EVEN` 模式按分段映射，逐段连接各航点的高度；
- 当前活动航点高亮，已通过航点变暗；
- 鼠标滚轮在 VNAV 条上滚动：上滚左移、下滚右移；鼠标停在 VNAV 条上时会屏蔽游戏鼠标/缩放输入；
- 活动航点跑出窗口时自动跟随。

左键拖拽航点标记：

- **上下拖**：改高度，与旋钮方向一致：向下增加、向上降低；
- **左右拖**：改速度，向右增加（保持原逻辑）；
- 两轴可同时修改；
- 非线性速率与旋钮相同，拖得越快变化越快；
- 松手吸附：高度米制 10 m / 英制 50 ft，速度 2 m/s 对应显示步进；
- 高度范围 `0 – 20000 m`，速度范围 `10 – 400 m/s`；
- 降落航点：**高度锁定**（阈值高度由地形控制），只允许左右拖改速度；
- 右键航点：打开与小地图右键相同的航点属性框。

配置：

```ini
[Vnav]
Show = true
HeightPx = 120
AxisMode = DIST
```

### 5.2 全屏地图

- `Backspace` 进入 / 退出；
- 只显示地图、图例和控制台；
- 地图拖拽 = 平移地图内容；
- 顶部 `FOLLOW` / `FREE`：
  - `FOLLOW`：地图中心跟随飞机；
  - `FREE`：地图中心冻结在世界坐标，飞机移动时地图不动，方便飞行中精细调整航线；
  - `FREE` 下仍可拖拽平移，`RECENTER` 重新把地图中心对到飞机；
- 添加 / 拖动 / 删除航点与小地图逻辑相同；
- 控制台浮在地图上层，可拖动、缩放。

#### 图例（LEGEND）

全屏地图左下角为完整图例，分两栏：

- `MAP`：`PLAYER` / `TRAFFIC-AI` / `SCANNED AIRPORT` / `OBJECT` / `SPAWN` / `TARGET` / `OWN SHIP`；
- `ROUTE`：`ROUTE LINE / ARC` / `WAYPOINT` / `ACTIVE WPT` / `LANDING WPT` / `APPROACH` / `DIR HANDLE`；
- `NAV DATA`：`PERM AIRPORT` / `LANDING POINT` / `VOR-DME` / `VORTAC` / `NDB` / `FIX 5LNC-5ANNC`；
- `ROUTE POINTS`：`START / WP0` / `MISSING REF` / `DISABLED WPT`；
- `LABELS`：`ROUTE LABELS` / `NAV LABELS`。

用法：

- **点击任意一行**即可切换该图层；右侧小方框显示开 / 关；
- 关闭的图层图标会变暗；
- `NAV DATA` 标题行是永久数据总开关，子项（机场 / 降落点 / 导航台 / FIX）可单独关闭；
- 点击 `LEGEND` 标题栏或 `LEGEND ON` 按钮可收起；收起后点左下角 `LEGEND +` 重新展开。

### 5.3 控制台

- 拖动标题栏移动；
- 拖右下角 `SIZE` 握把缩放；
- 最小高度约 240 px；
- 缩小时在内容区 **滚动鼠标滚轮** 查看剩余内容（右侧有滚动条）；
- 页签：`AP` / `ATC` / `WPT` / `KEYS`。

`WPT` 页顶部是**航线加载栏**（保存/编辑仍在全屏 `DATA > ROUTES`）：

```
GRP <组名>  <  >    LOAD ROUTE
<航线名> (航点数)  <  >  [LOAD]
```

1. `GRP < >` 选择航线所在的组（同时切换当前组）；
2. 下一行 `< >` 选择已保存航线；
3. 点 `LOAD` 把该航线加载为当前飞行计划；
4. 下方是当前航线航点列表。

---

## 6. 航点

### 6.1 添加与移动

- `Shift + 左键` 点地图：在该位置添加（高度/速度默认沿用上一个航点）；
- 左键单击已有航点：进入插入模式（黄色高亮 + `SHIFT+CLICK: INSERT AFTER ...` 提示）；
  - 此时 `Shift + 左键` 点地图：在该航点之后插入新航点，插入后自动退出插入模式；
  - 点击空白地图或右键任意航点：退出插入模式；
- `PageUp`：沿当前航向前方 500 m 添加；
- 左键拖拽已有航点：移动；
- 拖拽时按 `Delete`：删除；
- `Shift + 左键` 靠近永久点时优先 **插入永久点引用**，即使该位置已经有一个对齐的紫色路线航点也不会先选中它；
- 同一永久点在航线中重复引用时：
  - 第一个紫色航点仍在原位；
  - 后续紫色航点会贴着前一个向右/向左错开一个图标间距（约 28–46 px，随图标缩放）；
  - 只改变屏幕显示和点击命中，不改变航线几何与 AP 目标。

### 6.2 属性窗口

右键航点（或 WPT 页 `PROPS`）打开：

- 类型：`NORMAL` / `LANDING`
- 距离显示、使能状态
- `HEIGHT`：高度（普通航点，按 50 ft / 10 m 吸附）
- `SPEED`：目标速度
- `TURN RADIUS`：转弯半径（圆弧航线使用）
  - `AUTO` 默认值按公式计算，不是固定 30 m：
    ```
    TAS = 该航点目标速度（IAS；降落点用 LandingIAS）
          按该航点高度的游戏 ISA 密度换算
    R   = TAS² / (g · tan(MaxBankDeg × 0.85))
    ```
  - 手动值只能大于等于该最小值；
  - `AUTO` 恢复为公式值（跟随速度/高度变化）；
  - 典型巡航速度下转弯半径为几百米到上千米；30 m 是下面 `PassRadius` 的默认值，两者不是一回事。
- `DELETE` / `DISABLE` / `CLOSE`（标题栏也有 `DEL` 快捷删除）
- 属性窗口对应的航点显示青色光环；左键选中的航点为黄色高亮并显示插入提示

### 6.3 降落航点

切换到 `LANDING` 后：

- `GLIDE ANGLE`：下滑角（1.5°–6.0°）
- `GLIDE LENGTH`：下滑道长度（500–20000 m）
- 接地点高度自动采样地形
- 显示 `THR`（接地点高度）和 `INTERCEPT`（下滑道入口高度）

地图上会显示：

- 橙色降落航点；
- 橙色虚线进近中心线；
- 跑道入口短横线；
- 方向手柄（绿色圆点）：定义跑道/进近的**轴线**；
  - 绿色箭头始终画成**实际进近方向**（接地点 → 前方），不会因为手柄被拖到后方而反过来；
  - 进近方向的正负由航线来向决定（`上一航点 → 接地点` 一侧为进近侧），所以下滑道高度不会算反；
  - 拖拽手柄只改变方向；手柄离接地点至少 100 m；
  - 如果手柄被拖到接地点后方，会有一条细线把手柄和接地点连起来；
  - **方向手柄超出地图边界时会贴到地图边缘显示**，并用绿色空心框标出，仍然可以拖拽调整方向，不再时隐时现；
  - 永久降落点的方向手柄同样处理。
- 拖拽橙色接地点本身只改变接地点位置（方向手柄会一起平移）；
- `LDG 3.0deg 5.0km` 标签。

---

## 7. 航线（CURVE + XTE）

- 每个转角按航点速度/高度/半径生成圆弧；
- 第一个航点是 **起点（WP0 / START）**，不画圆弧，并且**一开始就视为已通过**：飞机直接加入 `WP0 → WP1` 航段，不再先飞到 WP0；
- 航点序号从 **0** 开始显示（第二个航点是 1，依次类推）；
- 相邻两个弯共享同一条航段，按“切线预算”自动决定是否绕路；
- 绕路出口会落在出航线上，并用反向大弯接回；
- 已通过航点仍保留在航线几何里，航线不会因为通过而变形；
- 手动关闭（不是通过）的航点会从航线中移除。

当前航线可以保存成航线库条目：

- 全屏 `DATA > ROUTES` → 输入名称 → `SAVE CURRENT`；
- 控制台 `WPT` 页侧栏 → 选组、选航线 → `LOAD`；
- 保存组（`SAVE` / `Ctrl+S`）**不会**保存航线。

转弯半径（`AUTO` 默认值）：

```
TAS = 航点目标速度 IAS（降落点用 LandingIAS）
      按该航点高度的游戏 ISA 密度换算
R   = TAS² / (g · tan(MaxBankDeg × 0.85))
```

- 手动 `TURN RADIUS` 只能大于等于该最小值；
- 自动模式下实时跟随速度和高度；
- `MaxBankDeg` 默认 35°，公式里的 `0.85` 是安全系数；
- `PassRadius`（默认 30 m）是通过半径，和这里的转弯半径不是同一个值。

---

## 8. 自动驾驶

### 8.1 接通与断开

- 控制台 `ENGAGE` / `DISENGAGE`；
- 或按 `PageDown`。

AP 只接管：

- Pitch / Roll / Yaw / Throttle

不会改动：

- 起落架、VTOL、刹车、武器、目标选择、激活组。

### 8.2 模式

| 模式 | 作用 |
|---|---|
| `HDG` | 航向保持（航向误差 → 坡度） |
| `ALT` | 高度保持（高度误差 → 俯仰，带 VS 阻尼） |
| `IAS` | 速度保持（油门） |
| `SPD NAV` | 跟随当前航点设定的速度 |
| `VS` | 垂直速度模式（航迹角 + AOA 修正 + VS 误差增益），到目标高度自动捕获 |
| `LNAV` | 水平导航：沿航线飞行 |
| `VNAV` | 高度导航：航段内按前后航点高度线性渐变 / 降落下滑道 |
| `APP` | 一键进近：LNAV + VNAV + HDG + ALT + SPD NAV（同时关闭 VS） |

`ALT` 与 `VS` 互斥：打开一个会关闭另一个；打开 `VNAV` 或 `APP` 也会关闭 `VS`。

### 8.3 旋钮

- 左键上下拖动；
- 显示值永远吸附到步进，实际值拖动时连续，松手再吸附；
- **滚轮不会修改旋钮值**，只滚动面板；
- ALT 步进 100 ft。

AP 页 `GAINS` / `FINE` / `TREND` 段的增益旋钮：

- `HDG>BANK`：航向误差 → 坡度；
- `ALT>PITCH`：高度误差 → 俯仰；
- `VS DAMP`：高度保持时的垂直速度阻尼；
- `VS GAIN`：**VS 模式**下垂直速度误差 → 俯仰的增益（deg per m/s），默认 `1.00`，范围 `0.1 – 10`；
  - VS 跟踪偏慢/爬升不足 → 调大；
  - VS 上下振荡 → 调小；
- `RESP`：整体响应增益；
- `PITCH GAIN` / `ROLL GAIN`：输出比例；
- `RTE TREND`：**回归航线趋势阻尼**（横偏变化率 → 坡度），默认 `0.60`，范围 `0 – 3`：
  - 舵效低、机体重的飞机在航线上左右摆动 → 调大；
  - 切弯迟钝 / 回航线太慢 → 调小；
- `RTE LEAD`：**回正航线提前量**（秒），实际提前距离 = `TAS × RTE LEAD`（最低 250 m），默认 `8.0 s`，范围 `2 – 20 s`：
  - 回正太晚、贴线太慢 → 调大；
  - 回正太猛、冲过航线 → 调小；
- `ALT TREND`：**高度回归趋势阻尼**（高度误差变化率 → 俯仰），默认 `0.25`，范围 `0 – 2`：
  - 高度上下“浮沉”/过冲 → 调大；
  - 高度响应太迟钝 → 调小。

### 8.4 沿线飞行与通过逻辑

- 飞机会投影到航线折线上，按“沿线进度 + 横向偏差 + 前方曲率”控制；
- 横偏变化率会经过 `RTE TREND` 阻尼，抑制重机体左右 S 形摆动；
- 转弯有提前量（约 `TAS × 1.2 s`）；
- 航点按**沿线进度**通过：
  - 已越过该航点，并且沿出航向超出 `PassRadius`（默认 30 m）即算通过；
  - 降落点按“距接地点 ≤ `PassRadius`”判定，不再提前通过。

### 8.5 降落

- 当前目标是降落航点时：
  - 入口前：从上一航点高度线性过渡到下滑道入口高度（入口 = 接地点后方 `GLIDE LENGTH` 处）；
  - 入口后：按 `GLIDE ANGLE` 下降到接地点；
  - 速度收敛到 `LandingIAS`；可在 AP 页 `APPROACH` 段的 `LANDING IAS` 旋钮调整（10–400 kt，换算与 AP `IAS` 旋钮一致）；
- ILS 窗口、VNAV 下滑道和地图上的进近方向使用同一个方向手柄；
- 距接地点 ≤ `PassRadius`（默认 30 m）时自动断开 AP。

---

## 9. ILS 窗口

当**当前目标航点是 LANDING** 时：

- 小地图下方出现一个与地图同尺寸的 ILS 窗口（下方放不下时显示在上方）；
- 显示：
  - 航向道指针（左右）；
  - 下滑道指针（上下）；
  - `LOC` 偏差、`GS` 偏差；
  - `DME`、`CRS`、`XTE`；
  - `ALT / PATH / THR`；
- 指针指向“应该飞的方向”。

---

## 10. 配置文件常用项

文件：

```
SimplePlanes 2\BepInEx\config\com.sp2.minimap.cfg
```

常用：

```ini
[Behavior]
RotateWithHeading = true   # true = 航向朝上；false = 正北朝上

[Route]
PassRadius = 30            # 航点/接地点通过半径（米），默认 30
LandingIAS = 67            # 进近目标 IAS（m/s，UI 范围 10–400 kt）

[AutoPilot]
MaxBankDeg = 35            # 最大坡度（同时决定 AUTO 转弯半径）
PitchUpMaxDeg = 30
PitchDownMaxDeg = 15
HdgToBank = 2.1            # 航向误差 → 坡度
AltToPitchGain = 0.74      # 高度误差 → 俯仰
VsDamp = 0.35
VsGain = 1.0               # VS 模式垂直速度误差 → 俯仰增益（deg per m/s，范围 0.1–10）
RouteTrendGain = 0.60      # 横偏变化率 → 坡度阻尼（回归航线趋势）
RouteLeadSec = 8.0         # 横偏回正提前时间（秒），× TAS = 提前距离
AltTrendGain = 0.25        # 高度误差变化率 → 俯仰阻尼（高度回归趋势）
RespGain = 1.35
PitchScale = 1.0
RollScale = 1.0
YawCoupling = true         # 航向 → 方向舵耦合（会持久化）

[Console]
W = 461
H = 700                    # 最小可缩到约 240
FullW = 520
FullH = 700

[Layout]
SizePx = 400               # 小地图尺寸
RangeM = 14462             # 当前缩放范围
OffsetX = 2123             # 小地图位置
OffsetY = 57
FullscreenFollow = true    # 全屏地图是否跟随飞机；false = FREE 自由地图

[Layers]
ShowTerrain = true
ShowSpawn = true
ShowAirport = true         # 扫描到的机场
ShowTarget = true
ShowCustomOBJ = true
ShowAircraftMarker = true  # 本机图标
ShowTraffic = true         # 其他玩家 / AI
ShowLabels = true          # 航线标签

[Waypoint]
ShowWaypoints = true       # 航线航点 / 标签 / 进近线
ShowRouteLine = true       # 航线路径与转弯圆弧
IconScale = 1.0
UnitSystem = Nautical      # Metric / Imperial / Nautical

[Data]
ShowNavData = true         # 永久数据总开关
ShowNavAirport = true      # 永久机场
ShowNavLanding = true      # 降落点
ShowNavNavaid = true       # VOR / VORTAC / DME / NDB
ShowNavFix = true          # 5LNC / 5ANNC
ShowNavLabels = true       # 永久点名称 / 频率

[Vnav]
Show = true                # 小地图下方 VNAV 条
HeightPx = 120             # 面板高度
AxisMode = DIST            # DIST = 实际距离比例 / EVEN = 8 航点等距
```

说明：

- 旧版 `[Route] ArrivalRadius` 已不再参与任何判定，会被忽略；统一使用 `PassRadius`；
- 不同 craft 的 AP/GAINS 参数保存在 `[Craft.<名称>]` 段，切换 craft 时自动保存/读取。

---

## 11. 常见问题

### 地图是黑的

- 确认游戏是 URP 版本；
- 检查 `Player.log` 中是否有 `[Map] diag ... lum=...`；
- 如果 `lum` 接近 0，调大 `[Layout] CameraHeight` 或切换 `ClipBelowSeaLevel`。

### 航点不通过

- 需要越过航点并沿出航向超出 `PassRadius`（默认 30 m）；
- 降落点：必须在接地点 `PassRadius` 内才通过；
- 检查 cfg 的 `[Route] PassRadius`（不是旧的 `ArrivalRadius`，后者已忽略）；
- 仪表盘 `[Path] prog=... wpProg=...` 可直接看出进度；
- 手动飞行（NAV 关闭）也会判断通过。

### 第一个航点不飞 / 序号从 0 开始

- WP0 是航线锚点，一开始就视为已通过，飞机直接飞 `WP0 → WP1`；
- 航点序号从 0 开始显示。

### 转弯半径很大 / 调不小

- `TURN RADIUS` 的下限由 `TAS² / (g · tan(MaxBankDeg × 0.85))` 决定，不能设得更小；
- 想减小半径：提高 `MaxBankDeg`，或降低航点速度；
- `PassRadius`（默认 30 m）是通过半径，不是转弯半径。

### 航向朝上 / 正北朝上不对

- 点工具栏最后的 `HDG / N`；
- 或改 `[Behavior] RotateWithHeading`。

### 旋钮拖不动

- 确认不是在滚轮滚动内容；
- 旋钮需要左键按住上下拖；
- 面板缩得很小时先滚轮把旋钮滚到可视区域。

### 控制台缩不小

- 最小高度约 240 px；
- 拖右下角 `SIZE` 握把；
- 内容放不下时用滚轮滚动。

### AP 接通后不转向

- 确认 `LNAV` 已打开（或点 `APP`）；
- 确认航线模式是 `CURVE + XTE`；
- 查看 `[Path]` 日志中的 `xte` / `bank`。

### 重新加载航线后 AP 还在用固定值

- 加载航线时会自动把 `HDG / ALT / IAS` 目标源切回 `WAYPOINT`；
- 同时清空上一次的 VS 捕获、横偏积分、油门积分和趋势滤波；
- 旧的 `VS` 模式会被关闭，避免固定 VS 目标压住新的 `VNAV / ALT` 目标；
- 如果仍不跟随航点，确认 `LNAV / VNAV / SPD NAV` 已打开；
- 只有手动转动 AP 页的 `HDG / ALT / IAS` 旋钮才会重新切回 `FIXED`。

### VS 模式高度跟不上 / 上下振荡

- 控制台 `AP` 页 → `FINE` 段 → `VS GAIN`：
  - 实际 VS 跟不上目标 → 调大；
  - 高度/俯仰上下振荡 → 调小；
- 默认 `1.00`，范围 `0.1 – 10`，对应 `[AutoPilot] VsGain`；
- 仍不稳时再调小 `RESP` 或 `VS DAMP`。

### 航线左右摆动 / 高度上下浮沉

- 机体重、舵效低时，先调 AP 页 `TREND` 段：
  - 航线上左右 S 形摆动 → 调大 `RTE TREND`；
  - 高度上下浮沉 / 过冲 → 调大 `ALT TREND`；
- 如果修正太慢、切弯迟钝 → 适当调小；
- 对应配置：`[AutoPilot] RouteTrendGain` / `AltTrendGain`；
- `[Path]` 日志里新增 `xteR`（横偏变化率）和 `trend`（趋势阻尼产生的坡度），可直接看阻尼是否在起作用。

### 降落时没有 ILS 窗口

- 当前目标航点必须是 `LANDING`；
- 且该航点处于激活状态（第一个未通过航点）。

### 图例 / 图标不显示

- 全屏左下角图例中，对应行右侧方框未勾选；
- 小地图工具栏 `WPT / RTE / NAV / AIR / TRF / TGT / SPN / OBJ / LBL / AC` 被关闭；
- `NAV` 总开关关闭时，所有永久机场 / 降落点 / 导航台 / FIX 都会隐藏；
- `NAV DATA` 下的子项（机场 / 降落点 / 导航台 / FIX）也可以单独关闭；
- 被关闭的图例行会变暗，点击该行即可恢复。

### `DATA > ROUTES` 里没有 `LOAD`

- 这是有意设计：`ROUTES` 只负责**保存 / 编辑 / 导出**；
- 加载航线在控制台 `WPT` 页顶部：`GRP < >` 选组 → 航线 `< >` → `LOAD`。

### 5ANNC 的 NAME 和 CODE 不一致

- 从 5LNC 转 5ANNC、打包/移出 TMA、复制、改 code 时，如果 `NAME` 原本为空或等于旧 code，会自动同步成新 code；
- 手动改过的自定义 `NAME` 不会被覆盖；
- 想强制同步，选中该点，在属性面板点 `NAME=CODE`。

### 永久点无法编辑

- 永久数据只能在**全屏**下编辑：`Backspace` → 顶部 `DATA`；
- 小地图和非 `DATA` 模式只编辑当前临时航线；
- 全屏地图上**右键**永久点 / 机场 / 降落点打开浮动属性窗口。

---

## 12. 已知限制

- 不使用游戏原生 AI 接管，AP 通过输入覆盖控制，因此不处理起落架/襟翼等非操纵面；
- 航段太短、放不下圆弧时，该转角会自动改为绕路（反向大弯），而不是缩小半径；
- 接近 180° 的掉头会用绕路（反向大弯），不会画成普通圆弧；
- `PROC` 把程序插入当前航线后，这次插入属于当前临时航线修改，**不在 DATA 的 `Ctrl+Z` 撤销范围内**；需要回退时重新加载航线或手动删除插入的航点；
- 永久数据（组 / TMA / PROC / 航线库）只能在全屏 `DATA` 中编辑；
- 图层开关按类别生效：同一类图标共用一个开关（例如 VOR / VORTAC / DME / NDB 共用 `ShowNavNavaid`）；
- 地形高度采样依赖地形碰撞体/地形对象，少数位置可能回落到海平面。

---

## 13. 日志排查

日志位置：

```
%USERPROFILE%\AppData\LocalLow\Jundroo\SimplePlanes 2\Player.log
```

常用标签：

- `[Key]`：快捷键保存
- `[Map]`：地图渲染状态
- `[Route]` / `[Arc]`：航线与圆弧参数
- `[Nav]`：航点通过
- `[NAV]`：永久数据读写、航线加载 / 保存、`Ctrl+S`、TMA / 方向手柄操作
- `[Path]`：沿线制导（进度、横偏、目标坡度）
- `[VNAV]`：高度导航 / 下滑道目标
- `[AP]`：自动驾驶状态

反馈问题时附上对应标签附近的日志即可。

---

## 14. 永久数据组（.sp2nav）

### 进入与保存

- **只有全屏**才能修改永久数据：全屏 → 顶部 `DATA`；
- DATA 页签：`GROUPS` / `TMA` / `PROC` / `ROUTES` / `SYNC`；
- `SAVE` 或 `Ctrl+S` 保存；未保存时显示 `* UNSAVED`；
- `Ctrl+S` 在编辑模式保存当前组；在非编辑模式弹出“保存当前航线”对话框，航线单独保存；
- **撤销 / 重做**：
  - `Ctrl+Z` 撤销 DATA 编辑；
  - `Ctrl+Y` 或 `Ctrl+Shift+Z` 重做；
  - 面板标题栏也显示 `UNDO n` / `REDO n` 按钮；
  - 输入框聚焦时 `Ctrl+Z` 优先用于文本撤销，点一下地图再对数据撤销；
- 小地图和非编辑模式只能编辑**当前临时航线**；
- 组文件：`BepInEx/config/SP2Minimap/groups/<名称>.sp2nav`；
- 航线文件：`BepInEx/config/SP2Minimap/routes/<组名>__<航线名>.sp2nav`；
- 组内的 `PROC` 预设随组文件保存。

### 组

- 多组同时加载，每组有独立 `VISIBLE` 开关；
- 一组内包含：永久点、终端区（TMA）、进场/离场程序（PROC）、航线库；
- `GROUPS` 页换组：`<` `>`；控制台 `WPT` 页顶部的 `GRP < >` 也可以切换；
- `NEW / DUPLICATE / DELETE / RENAME / SAVE`；
- `DISCARD` 放弃未保存修改，从磁盘重新加载；
- `DUPLICATE` 会复制点、TMA、PROC 和航线库；
- `DELETE` 会同时删除该组的组文件和航线文件；
- 组名冲突时，后一个组名自动追加随机呼号。

### 永久点

- 类型：机场（ICAO）、`VOR / DME / VORTAC / NDB / FIX`；
- 编辑模式：`+ AIRPORT / + VOR / ...` 后点地图放置，拖动移动，`DEL` 删除，`DUP` 复制；
- 全屏地图上**右键**永久点/机场/降落点，会打开浮动属性窗口（可拖动标题栏、右上角关闭）；
- 机场只保留 ICAO 编码；
- 航路点使用 **5LNC**：5 个大写字母，同一组内唯一；
- 终端区点使用 **5ANNC**：5 位大写字母/数字，首字符必须是字母，**必须属于一个 4 字母终端区**；
- 复制时同时随机替换第 1、3 位，直到不重复；
- `5ANNC` 转换后如果原来的 `NAME` 等于旧 code 或为空，会自动改成新 code；
- 属性面板有 `NAME=CODE` 按钮，可手动把名称同步为 5LNC/5ANNC 代码；自定义名称不会被自动覆盖；
- **机场不再有方向手柄**，机场下自动包含一系列**降落点**（跑道两端）；
- 每个降落点显示“机场名 + 跑道编号”（如 `Springfield RWY 09L`），有独立的：
  - 绿色方向手柄（拖拽设置进近方向）；
  - 跑道长度/方向、ILS；
  - `GLIDE ANGLE` / `GLIDE LENGTH`；
- 机场属性里 `REBUILD LANDINGS` 可按当前跑道模板重新生成两端降落点；
- 机场属性里 `+ LANDING` 可手动增加降落点（默认放在机场旁 250 m，拖到阈值即可）；
- 选中降落点后可修改：
  - `DESIG`：跑道编号（如 `09L`，会更新代码；名称仅在为空或等于旧代码时自动跟随）；
  - `NAME`：完全手动输入，不会被跑道号或机场名覆盖；
  - 跑道方向/长度、ILS、`GLIDE ANGLE`、`GLIDE LENGTH`；
  - `ELEV`：可手动输入，`SNAP GROUND` 按地形吸附；拖动降落点也会自动吸附地形；
- 航图图标放大（约 2.5×）并加粗，绘制在航线与航点编号上方；
- 图例包含 `PERM AIRPORT / LANDING POINT / VOR-DME / VORTAC / NDB / FIX 5LNC-5ANNC`，并可逐项开关。

### 终端区（TMA）

`DATA > TMA` 是完整的终端区管理页：

- 名称：4 个大写字母；
- `NAME` 输入 → `NEW TMA` 新建；名称不合法会自动生成；
- 列表显示 `名称 [主机场] (成员数)`，点击选中；
- 选中后可 `RENAME` / `DEL TMA`；
- 一排机场按钮用于指定**主机场**；指定后机场及其降落点会自动加入 TMA；
- `ADD SELECTED` / `REMOVE SELECTED`：把地图上选中的永久点加入 / 移出当前 TMA；
- `MEMBERS` 列表逐项 `X` 移出；
- `PACK SELECTION`：先 `Ctrl + 右键` 在地图上多选机场/航点（黄色高亮），再一键打包成新 TMA；
- 5ANNC 点必须属于一个 4 字母 TMA；非 TMA 点不能使用 5ANNC；
- 删除 TMA 时，原 5ANNC 点会转回 5LNC 并重新分配代码。

### 进场 / 离场程序（PROC）

`PROC` 页用于保存可复用的程序预设：

- `NAME` 输入名称，`ARR/DEP` 切换类型 → `NEW`；
- 可设置 `AIRPORT` / `TMA`；
- `FROM CURRENT ROUTE`：把当前航线复制成程序预设；
- `ADD SELECTED POINT`：把当前选中的永久点（包括降落点）加入预设；
- 每个程序有独立的航点列表，可 `X` 删除单个航点；
- **插入到当前飞行计划**：
  1. 在地图上左键选中一个当前航线航点（黄色高亮）；
  2. `PROC` 页选中程序；
  3. 点 `INSERT AFTER SELECTED WPT`；
  4. 程序的航点会按顺序插入到该航点之后；
- 程序预设保存在组 `.sp2nav` 里，随 `SAVE` 保存；
- 程序编辑支持 `Ctrl+Z` / `Ctrl+Y`；
- 注意：把程序插入当前航线属于“当前临时航线修改”，**不进入 DATA 的撤销栈**；插入错了请重新加载航线或手动删除插入的航点。

### 航线库

- `ROUTES` 页 `SAVE CURRENT` 保存当前航线到独立文件：
  `BepInEx/config/SP2Minimap/routes/<组名>__<航线名>.sp2nav`
- **保存和编辑在 DATA → ROUTES**；**加载在控制台 WPT 页侧栏**（`GRP` 选择组，`< >` 选择航线，`LOAD` 加载）；
- **保存组（SAVE / Ctrl+S）不会保存航线**，航线必须在 `ROUTES` 页单独保存；
- `DUP` / `DEL` / `EXPORT`；`SAVE CURRENT` 同名会覆盖更新该航线；
- 永久点引用保存：`组 + 航点名 + 终端区` + 本航线目标高度/速度/转弯半径；
- 自定义航点保存完整临时航点数据；
- 航线引用随永久点移动自动更新；
- 找不到的永久点显示红色 `?` 占位；
- `SYNC` 页也有 `EXPORT ROUTE`，可把当前航线直接导出成文件。

### 加入航线

- 普通 `Shift + 左键`：
  - 靠近永久点（≤14 px）→ 接永久点引用；
  - 否则加自定义航点；
- `Ctrl + Shift + 左键`：无视永久点，强制加自定义航点；
- 多个组存在同名点时，弹出窗口选择使用哪个组；
- `CLEAR ROUTE` 只清空当前临时航线，不删除永久点、终端区、航线库。

### 导入 / 导出 / URL

- `SYNC` 页：
  - 导入/导出 `.sp2nav`；
  - `OPEN FOLDER` 打开组目录；
  - **URL 下载入口**：全屏 → `DATA` → `SYNC` → 最下方 `URL` 输入框 + `DOWNLOAD`；
  - URL 必须是 **直接返回 `.sp2nav` JSON 文本** 的 `http/https` 直链，例如 GitHub `raw.githubusercontent.com/...`、Release 资源直链、网盘直链；
  - 不能是浏览器网页、GitHub `blob` 页面、`.dll` / `.zip` / 图片；
  - 限制：最大 2 MB，10 秒超时；
  - group 导入后成为新组并选中；route 导入后加入当前组的航线库；
- 导入作为新副本，不覆盖现有组；文件同名冲突按组名规则追加随机呼号。

---

## 15. 文件与目录

```
BepInEx/config/
├─ com.sp2.minimap.cfg
└─ SP2Minimap/
   ├─ groups/
   │  ├─ <组名>.sp2nav          # 永久点 + TMA + PROC
   │  └─ <组名>.sp2nav.bak      # 上一次保存的备份
   └─ routes/
      ├─ <组名>__<航线名>.sp2nav
      └─ <组名>__<航线名>.sp2nav.bak
```

- 组文件只保存：永久点、TMA、PROC；
- 航线库**不在**组文件里，每个航线一个独立文件；
- 保存组不会保存航线；保存航线也不会修改组文件；
- 每次写入会先生成 `.bak` 备份；
- `SYNC > OPEN FOLDER` 打开 `groups` 目录；
- 旧版空组文件（只有几十字节、没有 `group` 数据）会在加载时提示 `[NAV] file has no group data`，需要重新建立。
