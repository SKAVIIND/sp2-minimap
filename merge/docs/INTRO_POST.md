# SP2 Minimap：把小地图、航线、航图和自动驾驶塞进《SimplePlanes 2》

> 从一张实时小地图，发展成一套完整的航图 / 航线 / VNAV / 自动驾驶系统。  
> 当前构建：2026-11-29。

初版文章：  
https://blog.saraconik.dpdns.org/post/4/sp2-minimap-plugin

---

## 这是什么

`SP2Minimap` 是一个《SimplePlanes 2》的 BepInEx 插件。

它最初只是：

- 一张实时小地图；
- 一个能保持航向 / 高度 / 速度的自动驾驶。

现在它已经包含：

- 小地图 / 全屏地图；
- 完整图例与图层开关；
- CURVE 圆弧航线；
- 降落航点与 ILS；
- VNAV 高度速度条；
- 永久航图数据组；
- 机场 / 降落点 / 5LNC / 5ANNC / TMA；
- 进场 / 离场程序；
- 航线库；
- 更完整的自动驾驶与趋势阻尼。

---

## 现在能做什么

### 1. 地图

- 实时正交俯视小地图；
- `Backspace` 全屏地图；
- 全屏顶部 `FOLLOW / FREE`：FREE 模式地图不随飞机移动，方便飞行中精调航线；
- 降落方向手柄超出地图时贴边显示，仍可拖拽；
- 缩放、平移、航向朝上 / 正北朝上；
- 图层开关：
  - 航点
  - 航线
  - 永久航图
  - 扫描机场
  - 空中交通
  - 目标
  - 出生点
  - 自定义物体
  - 标签
  - 本机图标
- 完整图例，所有图标都可点击开关；
- 地图光照固定，不受昼夜 / 天气影响。

### 2. 航线与航点

- `Shift + 左键` 添加航点；
- `PageUp` 在机头前方添加；
- 左键选中后 `Shift + 左键` 在其后插入；
- `Ctrl + Shift + 左键` 强制添加自定义航点；
- 靠近永久点自动插入永久点引用；
- CURVE 圆弧航线；
- 自动转弯半径：

  `TAS² / (g · tan(MaxBankDeg × 0.85))`

- 手动半径不能低于最小值；
- `PassRadius` 默认 30 m；
- `WP0` 起点自动通过；
- 航点编号从 0 开始；
- 航点拖动 / 删除 / 禁用 / 属性编辑；
- 高度 50 ft / 10 m 吸附；
- 降落航点：
  - 方向手柄；
  - 跑道方向 / 长度；
  - ILS；
  - 下滑角 / 下滑长度；
  - 地形吸附；
  - 橙色进近线。

### 3. VNAV 高度速度条

- 小地图下方、ILS 上方；
- 8 个航点窗口；
- `DIST` 实际距离 / `EVEN` 等距；
- 显示速度、高度、编号；
- 用 AP 实际 VNAV 目标高度线连接；
- 降落点显示橙色下滑道参考线，延伸至 VNAV 顶部/左边界，并带航点高度对齐刻度；
- 滚轮左右移动；
- 上下拖改高度（旋钮方向：向下增加、向上降低）；
- 左右拖改速度（向右增加）；
- 非线性速率，松手吸附；
- 降落航点高度锁定；
- 右键打开属性框；
- 无航线时显示 `NO ROUTE — LOAD A ROUTE FROM WPT`；
- 鼠标在 VNAV 上时屏蔽游戏鼠标 / 相机缩放输入。

### 4. 自动驾驶

- `HDG`
- `ALT`
- `IAS`
- `VS`
- `LNAV`
- `VNAV`
- `SPD NAV`
- `APP`

支持：

- VS 目标捕获；
- 航点速度 / 高度跟随；
- 下滑道进近；
- 自动断开；
- 低机动模式；
- 增益调节：
  - `VS GAIN`
  - `RTE TREND`
  - `ALT TREND`
  - `RTE LEAD`
- craft 参数独立保存；
- 航点更新时重置旧目标，避免旧值抢新值。

### 5. 永久航图数据

- `.sp2nav` 组文件；
- 多组同时加载；
- 每组独立显示；
- 机场 / 降落点 / VOR / DME / VORTAC / NDB / FIX；
- 5LNC / 5ANNC 编码；
- TMA 终端区管理；
- 进场 / 离场程序；
- 航线库；
- 导入 / 导出 / URL 下载；
- 撤销 / 重做；
- 自动 `.bak`。

### 6. 航线库

- 保存当前航线；
- 复制 / 删除 / 导出；
- 独立文件保存；
- 控制台 `WPT` 页加载；
- 保存组不会保存航线；
- 永久点引用自动更新。

### 7. 程序预设

- `ARR` / `DEP`；
- 从当前航线生成；
- 添加选中永久点；
- 插入到当前航点之后；
- 保存进组文件。

---

## 从初版到现在新增了什么

如果你是从初版文章来的，下面这些是初版没有的：

- CURVE 圆弧航线与 XTE 沿线制导；
- 降落航点、方向手柄、ILS、下滑道；
- VNAV 高度速度条；
- 完整图例与逐项开关；
- 永久航图数据组 `.sp2nav`；
- 机场 / 降落点 / 5LNC / 5ANNC / TMA；
- 进场 / 离场程序；
- 航线库；
- 撤销 / 重做；
- `Ctrl+S` / `Ctrl+Z` / `Ctrl+Y`；
- 航线加载栏；
- 地图固定光照；
- 重做的航图图标；
- 新的 AP 模式与增益；
- 航点更新时的目标重置；
- 大量稳定性修复。

---

## 快速上手

1. 安装 BepInEx 5；
2. 把 `SP2Minimap.dll` 放进 `BepInEx/plugins/`；
3. 进游戏；
4. `小键盘 *` 打开小地图；
5. `小键盘 /` 打开控制台；
6. `WPT` 页加载一条航线；
7. `PageDown` 接通自动驾驶；
8. 打开 `LNAV` / `VNAV`，或直接 `APP`；
9. 需要航图数据时，全屏 `DATA` 编辑并 `SAVE`。

---

## 永久航图数据怎么用

### 1. 进入 DATA

全屏地图 → 顶部 `DATA`。

页签：

- `GROUPS`：组与永久点
- `TMA`：终端区
- `PROC`：进场 / 离场程序
- `ROUTES`：航线库
- `SYNC`：导入 / 导出 / URL

### 2. 永久点

- `+ AIRPORT` / `+ VOR` / `+ NDB` / `+ FIX` 后点地图放置；
- 拖动移动；
- `DEL` 删除；
- `DUP` 复制；
- 右键地图上的永久点 / 机场 / 降落点打开属性框；
- 机场自动生成降落点；
- 降落点有独立方向、跑道、ILS、下滑参数；
- 雷达 / 导航台支持频率；
- 5LNC / 5ANNC 自动校验。

### 3. TMA

- 4 字母名称；
- `NEW TMA`；
- 指定主机场；
- `ADD SELECTED` / `REMOVE SELECTED`；
- `Ctrl + 右键` 多选后 `PACK SELECTION`；
- 成员逐项 `X`。

### 4. PROC

- `ARR` / `DEP`；
- `FROM CURRENT ROUTE`；
- `ADD SELECTED POINT`；
- 选中当前航线航点后 `INSERT AFTER SELECTED WPT`。

### 5. ROUTES

- `SAVE CURRENT` 保存当前航线；
- `DUP` / `DEL` / `EXPORT`；
- 保存组不会保存航线；
- 加载在控制台 `WPT` 页。

---

## URL 导入在哪里

入口：

**全屏 → `DATA` → `SYNC` → 最下方 `URL` 输入框 → `DOWNLOAD`**

URL 必须是**直接返回 `.sp2nav` JSON 文本**的地址，例如：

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

## 默认快捷键

| 功能 | 默认键 |
|---|---|
| 小地图 | `小键盘 *` |
| 控制台 | `小键盘 /` |
| 全屏地图 | `Backspace` |
| 前方添加航点 | `PageUp` |
| AP 接通 / 断开 | `PageDown` |
| 保存 | `Ctrl + S` |
| 撤销 | `Ctrl + Z` |
| 重做 | `Ctrl + Y` / `Ctrl + Shift + Z` |
| 永久点插入 | `Shift + 左键` |
| 强制自定义航点 | `Ctrl + Shift + 左键` |
| TMA 多选 | `Ctrl + 右键` |

---

## 文件位置

```text
BepInEx/config/
├─ com.sp2.minimap.cfg
└─ SP2Minimap/
   ├─ groups/
   │  └─ <组名>.sp2nav
   └─ routes/
      └─ <组名>__<航线名>.sp2nav
```

---

## 已知限制

- 不接管起落架 / 襟翼 / 刹车 / VTOL；
- 永久数据只能在全屏 `DATA` 编辑；
- VNAV 条只在小地图模式显示；
- 航线库不会自动加载，需要在 `WPT` 页 `LOAD`；
- `PROC` 插入当前航线不进入 DATA 撤销栈；
- 地形高度采样少数位置可能回落到海平面。

---

## 下载

- DLL：  
  https://alist.saraconik.dpdns.org/guest/sp2plugins/SP2Minimap.dll
- GitHub：  
  https://github.com/SKAVIIND/sp2-minimap
- 初版文章：  
  https://blog.saraconik.dpdns.org/post/4/sp2-minimap-plugin

---

> 建议正式发版时把版本号从 `2.9` 提到 `3.0`，因为现在已经是完整的航图 / 航线 / VNAV 系统，而不只是初版的小地图 + 三轴自动驾驶。
