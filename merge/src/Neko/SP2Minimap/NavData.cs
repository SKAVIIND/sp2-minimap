using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using Jundroo.Common.Utils;
using Newtonsoft.Json;
using UnityEngine;

namespace SP2Minimap;

/// <summary>
/// 永久航点 / 机场 / 终端区 / 航线组的数据模型与持久化。
/// 组文件扩展名：.sp2nav（内容为 JSON）。
/// </summary>
[JsonObject(MemberSerialization.Fields)]
[Serializable]
public class NavFile
{
	public int schemaVersion = 1;

	public string type = "group";

	public NavGroupData group;

	public SavedRouteData route;
}

[JsonObject(MemberSerialization.Fields)]
[Serializable]
public class NavGroupData
{
	public string name = "Default";

	public bool visible = true;

	public List<NavPointData> points = new List<NavPointData>();

	public List<TerminalData> terminals = new List<TerminalData>();

	[JsonIgnore]
	public List<SavedRouteData> routes = new List<SavedRouteData>();

	public List<ProcedureData> procedures = new List<ProcedureData>();}

[JsonObject(MemberSerialization.Fields)]
[Serializable]
public class NavPointData
{
	// AIRPORT / VOR / DME / VORTAC / NDB / FIX
	public string kind = "FIX";

	// ICAO（机场）/ 5LNC / 5ANNC
	public string codeType = "5LNC";

	public string code = "";

	public string name = "";

	// 所属终端区（4 个大写字母）；5ANNC 必填
	public string terminal = "";

	// LANDING 点所属机场的 ICAO
	public string parent = "";

	// LANDING 点的跑道编号（如 09L）
	public string designator = "";

	// 降落点参数
	public float glideAngle = 3f;

	public float glideLength = 5000f;

	public bool ils;

	// 游戏世界全局坐标（米）
	public float x;

	public float z;

	// 海拔（米，海平面基准）
	public float elevation;

	// 导航台频率（MHz / kHz 由界面说明）
	public float frequency;

	// 跑道/机场方向手柄（同临时降落点的第二点）
	public bool hasDir;

	public float dirX;

	public float dirZ;

	public List<RunwayData> runways = new List<RunwayData>();

	public bool IsAirport()
	{
		return kind == "AIRPORT";
	}

	public bool IsLandingPoint()
	{
		return kind == "LANDING";
	}

	public bool IsNavaid()
	{
		return kind == "VOR" || kind == "DME" || kind == "VORTAC" || kind == "NDB";
	}
}

[JsonObject(MemberSerialization.Fields)]
[Serializable]
public class RunwayData
{
	public float heading;

	public float length;

	public float width;

	public bool ils;
}

[JsonObject(MemberSerialization.Fields)]
[Serializable]
public class TerminalData
{
	public string name = "";

	// 终端区主机场 ICAO
	public string airport = "";

	// 成员：机场 ICAO 或 5ANNC 航点代码
	public List<string> waypoints = new List<string>();
}

[JsonObject(MemberSerialization.Fields)]
[Serializable]
public class ProcedureData
{
	public string name = "PROC";

	// ARR / DEP
	public string type = "ARR";

	public string airport = "";

	public string tma = "";

	public List<RouteEntryData> waypoints = new List<RouteEntryData>();
}

[JsonObject(MemberSerialization.Fields)]
[Serializable]
public class SavedRouteData
{
	public string name = "Route";

	public string group = "";

	public List<RouteEntryData> waypoints = new List<RouteEntryData>();
}

[JsonObject(MemberSerialization.Fields)]
[Serializable]
public class RouteEntryData
{
	// permanent / custom
	public string kind = "custom";

	// permanent 引用
	public string group = "";

	public string code = "";

	public string codeType = "5LNC";

	public string tma = "";

	// custom 数据（沿用临时航点字段）
	public string label;

	public float x;

	public float z;

	public float altitude;

	public float speed;

	public float radius;

	public bool radiusManual;

	public bool landing;

	public float glideAngle = 3f;

	public float glideLength = 5000f;

	public bool hasDir;

	public bool dirOwned;

	public float dirX;

	public float dirZ;
}

[JsonObject(MemberSerialization.Fields)]
public class NavUndoState
{
	public int activeIndex;

	public List<NavUndoGroup> groups = new List<NavUndoGroup>();
}

[JsonObject(MemberSerialization.Fields)]
public class NavUndoGroup
{
	public string name;

	public bool visible;

	public List<NavPointData> points;

	public List<TerminalData> terminals;

	public List<SavedRouteData> routes;

	public List<ProcedureData> procedures;
}

/// <summary>
/// 组文件的读写、命名、冲突解析、导入导出。
/// </summary>
public static class NavDataStore
{
	public const int SchemaVersion = 1;

	public const string Extension = ".sp2nav";

	public static readonly List<NavGroupData> Groups = new List<NavGroupData>();

	public static int ActiveIndex;

	public static bool Dirty;

	private static readonly List<string> _undoStack = new List<string>();

	private static readonly List<string> _redoStack = new List<string>();

	public static int UndoCount
	{
		get
		{
			return _undoStack.Count;
		}
	}

	public static int RedoCount
	{
		get
		{
			return _redoStack.Count;
		}
	}

	private static bool _loaded;

	public static NavGroupData Active
	{
		get
		{
			if (Groups.Count == 0)
			{
				Groups.Add(new NavGroupData());
				ActiveIndex = 0;
			}
			ActiveIndex = Mathf.Clamp(ActiveIndex, 0, Groups.Count - 1);
			return Groups[ActiveIndex];
		}
	}

	public static string GroupsDir
	{
		get
		{
			string text = Path.Combine(Paths.ConfigPath, "SP2Minimap", "groups");
			if (!Directory.Exists(text))
			{
				Directory.CreateDirectory(text);
			}
			return text;
		}
	}

	public static string RoutesDir
	{
		get
		{
			string text = Path.Combine(Paths.ConfigPath, "SP2Minimap", "routes");
			if (!Directory.Exists(text))
			{
				Directory.CreateDirectory(text);
			}
			return text;
		}
	}

	public static void EnsureLoaded()
	{
		if (!_loaded)
		{
			LoadAll();
		}
	}

	public static void ClearHistory()
	{
		_undoStack.Clear();
		_redoStack.Clear();
	}

	/// <summary>
	/// 在修改数据之前调用，记录当前状态。
	/// </summary>
	public static void MarkUndo()
	{
		try
		{
			string text = SerializeUndo();
			if (_undoStack.Count > 0 && _undoStack[_undoStack.Count - 1] == text)
			{
				return;
			}
			_undoStack.Add(text);
			if (_undoStack.Count > 200)
			{
				_undoStack.RemoveAt(0);
			}
			_redoStack.Clear();
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning((object)("[NAV] undo mark failed: " + ex.Message));
		}
	}

	public static bool Undo()
	{
		if (_undoStack.Count == 0)
		{
			return false;
		}
		try
		{
			string text = SerializeUndo();
			string json = _undoStack[_undoStack.Count - 1];
			_undoStack.RemoveAt(_undoStack.Count - 1);
			_redoStack.Add(text);
			RestoreUndo(json);
			return true;
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning((object)("[NAV] undo failed: " + ex.Message));
			return false;
		}
	}

	public static bool Redo()
	{
		if (_redoStack.Count == 0)
		{
			return false;
		}
		try
		{
			string text = SerializeUndo();
			string json = _redoStack[_redoStack.Count - 1];
			_redoStack.RemoveAt(_redoStack.Count - 1);
			_undoStack.Add(text);
			RestoreUndo(json);
			return true;
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning((object)("[NAV] redo failed: " + ex.Message));
			return false;
		}
	}

	private static string SerializeUndo()
	{
		NavUndoState navUndoState = new NavUndoState();
		navUndoState.activeIndex = ActiveIndex;
		foreach (NavGroupData group in Groups)
		{
			NavUndoGroup navUndoGroup = new NavUndoGroup();
			navUndoGroup.name = group.name;
			navUndoGroup.visible = group.visible;
			navUndoGroup.points = group.points;
			navUndoGroup.terminals = group.terminals;
			navUndoGroup.routes = group.routes;
			navUndoGroup.procedures = group.procedures;
			navUndoState.groups.Add(navUndoGroup);
		}
		return JsonConvert.SerializeObject((object)navUndoState, Formatting.None);
	}

	private static void RestoreUndo(string json)
	{
		NavUndoState navUndoState = JsonConvert.DeserializeObject<NavUndoState>(json);
		if (navUndoState == null || navUndoState.groups == null)
		{
			return;
		}
		Groups.Clear();
		foreach (NavUndoGroup undoGroup in navUndoState.groups)
		{
			NavGroupData navGroupData = new NavGroupData();
			navGroupData.name = undoGroup.name ?? "Group";
			navGroupData.visible = undoGroup.visible;
			navGroupData.points = undoGroup.points ?? new List<NavPointData>();
			navGroupData.terminals = undoGroup.terminals ?? new List<TerminalData>();
			navGroupData.routes = undoGroup.routes ?? new List<SavedRouteData>();
			navGroupData.procedures = undoGroup.procedures ?? new List<ProcedureData>();
			Groups.Add(navGroupData);
		}
		if (Groups.Count == 0)
		{
			NavGroupData navGroupData2 = new NavGroupData();
			navGroupData2.name = "Default";
			Groups.Add(navGroupData2);
		}
		ActiveIndex = Mathf.Clamp(navUndoState.activeIndex, 0, Groups.Count - 1);
		Dirty = true;
	}

	public static void LoadAll()
	{
		_loaded = true;
		Groups.Clear();
		try
		{
			foreach (string file in Directory.GetFiles(GroupsDir, "*" + Extension))
			{
				try
				{
					NavFile navFile = Parse(file);
					if (navFile != null && navFile.group != null && navFile.type != "route")
					{
						Sanitize(navFile.group);
						if (Groups.Any((NavGroupData g) => g != null && g.name == navFile.group.name))
						{
							string oldName = navFile.group.name;
							navFile.group.name = UniqueGroupName(navFile.group.name);
							foreach (SavedRouteData route in navFile.group.routes)
							{
								if (route == null || route.waypoints == null)
								{
									continue;
								}
								foreach (RouteEntryData entry in route.waypoints)
								{
									if (entry != null && entry.kind == "permanent" && entry.group == oldName)
									{
										entry.group = navFile.group.name;
									}
								}
							}
						}
						Groups.Add(navFile.group);
						Plugin.Log.LogInfo((object)("[NAV] loaded " + navFile.group.name + " points=" + navFile.group.points.Count + " routes=" + navFile.group.routes.Count));
					}
					else if (navFile != null && navFile.type != "route")
					{
						Plugin.Log.LogWarning((object)("[NAV] file has no group data: " + file));
					}
				}
				catch (Exception ex)
				{
					Plugin.Log.LogWarning((object)("[NAV] load failed " + file + ": " + ex.Message));
				}
			}
		}
		catch (Exception ex2)
		{
			Plugin.Log.LogWarning((object)("[NAV] groups dir: " + ex2.Message));
		}
		if (Groups.Count == 0)
		{
			NavGroupData navGroupData = new NavGroupData();
			navGroupData.name = UniqueGroupName("Default");
			Groups.Add(navGroupData);
			ActiveIndex = 0;
		}
		string active = Plugin.CfgNavActiveGroup.Value;
		if (!string.IsNullOrEmpty(active))
		{
			int num = Groups.FindIndex((NavGroupData g) => g.name == active);
			if (num >= 0)
			{
				ActiveIndex = num;
			}
		}
		LoadRoutes();
		ClearHistory();
		Dirty = false;
	}

	public static NavFile Parse(string path)
	{
		return ParseText(File.ReadAllText(path));
	}

	public static NavFile ParseText(string json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return null;
		}
		NavFile navFile = JsonConvert.DeserializeObject<NavFile>(json);
		if (navFile == null)
		{
			return null;
		}
		if (navFile.schemaVersion <= 0)
		{
			navFile.schemaVersion = 1;
		}
		return navFile;
	}

	public static string ToJson(NavFile file)
	{
		return JsonConvert.SerializeObject((object)file, Formatting.Indented);
	}

	public static string GroupPath(NavGroupData group)
	{
		return Path.Combine(GroupsDir, SafeFileName(group.name) + Extension);
	}

	public static void SaveActive()
	{
		SaveGroup(Active);
		Dirty = false;
	}

	public static void SaveGroup(NavGroupData group, bool markClean = true)
	{
		if (group == null)
		{
			return;
		}
		string path = GroupPath(group);
		try
		{
			NavFile navFile = new NavFile();
			navFile.type = "group";
			navFile.group = group;
			string contents = ToJson(navFile);
			string text = path + ".tmp";
			File.WriteAllText(text, contents);
			if (File.Exists(path))
			{
				try
				{
					File.Copy(path, path + ".bak", true);
				}
				catch
				{
				}
				File.Delete(path);
			}
			File.Move(text, path);
			if (group == Active)
			{
				Plugin.CfgNavActiveGroup.Value = Active.name;
			}
			Plugin.Cfg.Save();
			if (markClean)
			{
				Dirty = false;
			}
			Plugin.Log.LogInfo((object)("[NAV] saved " + path + " points=" + group.points.Count + " terminals=" + group.terminals.Count + " routes=" + group.routes.Count));
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning((object)("[NAV] save failed: " + ex.Message));
		}
	}

	public static string RoutePath(SavedRouteData route)
	{
		string text = (string.IsNullOrEmpty(route.group) ? "active" : SafeFileName(route.group));
		return Path.Combine(RoutesDir, text + "__" + SafeFileName(route.name) + Extension);
	}

	/// <summary>
	/// 单条航线单独保存（不经过组保存）。
	/// </summary>
	public static string SaveRoute(SavedRouteData route)
	{
		if (route == null)
		{
			return "";
		}
		SanitizeRoute(route);
		if (string.IsNullOrEmpty(route.group))
		{
			route.group = Active.name;
		}
		NavFile navFile = new NavFile();
		navFile.type = "route";
		navFile.route = route;
		string text = RoutePath(route);
		try
		{
			File.WriteAllText(text, ToJson(navFile));
			Plugin.Log.LogInfo((object)("[NAV] saved route " + route.group + "/" + route.name + " -> " + text));
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning((object)("[NAV] save route failed: " + ex.Message));
		}
		return text;
	}

	public static void DeleteRoute(SavedRouteData route)
	{
		if (route == null)
		{
			return;
		}
		try
		{
			string path = RoutePath(route);
			if (File.Exists(path))
			{
				File.Delete(path);
			}
			if (File.Exists(path + ".bak"))
			{
				File.Delete(path + ".bak");
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning((object)("[NAV] delete route failed: " + ex.Message));
		}
	}

	private static void LoadRoutes()
	{
		try
		{
			foreach (string file in Directory.GetFiles(RoutesDir, "*" + Extension))
			{
				try
				{
					NavFile navFile = Parse(file);
					if (navFile == null || navFile.type != "route" || navFile.route == null)
					{
						continue;
					}
					SanitizeRoute(navFile.route);
					NavGroupData navGroupData = Groups.FirstOrDefault((NavGroupData g) => g.name == navFile.route.group);
					if (navGroupData == null)
					{
						navGroupData = Active;
						navFile.route.group = navGroupData.name;
					}
					if (navGroupData.routes == null)
					{
						navGroupData.routes = new List<SavedRouteData>();
					}
					if (!navGroupData.routes.Any((SavedRouteData r) => r != null && r.name == navFile.route.name))
					{
						navGroupData.routes.Add(navFile.route);
					}
					Plugin.Log.LogInfo((object)("[NAV] loaded route " + navFile.route.group + "/" + navFile.route.name + " (" + navFile.route.waypoints.Count + " wp)"));
				}
				catch (Exception ex)
				{
					Plugin.Log.LogWarning((object)("[NAV] route load failed " + file + ": " + ex.Message));
				}
			}
		}
		catch (Exception ex2)
		{
			Plugin.Log.LogWarning((object)("[NAV] routes dir: " + ex2.Message));
		}
	}

	public static string ExportRoute(SavedRouteData route)
	{
		SaveRoute(route);
		return RoutePath(route);
	}

	public static string ExportGroup(NavGroupData group)
	{
		if (group == null)
		{
			return "";
		}
		NavFile navFile = new NavFile();
		navFile.type = "group";
		navFile.group = group;
		string text = Path.Combine(GroupsDir, SafeFileName(group.name) + Extension);
		try
		{
			File.WriteAllText(text, ToJson(navFile));
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning((object)("[NAV] export group failed: " + ex.Message));
		}
		return text;
	}

	public static bool ImportText(string json, out string message)
	{
		message = "";
		try
		{
			NavFile navFile = ParseText(json);
			if (navFile == null)
			{
				message = "empty or invalid JSON";
				return false;
			}
			if (navFile.type == "route" && navFile.route != null)
			{
				SanitizeRoute(navFile.route);
				navFile.route.name = UniqueRouteName(Active, navFile.route.name);
				navFile.route.group = Active.name;
				Active.routes.Add(navFile.route);
				SaveRoute(navFile.route);
				message = "imported route " + navFile.route.name;
				return true;
			}
			if (navFile.group != null)
			{
				Sanitize(navFile.group);
				navFile.group.name = UniqueGroupName(navFile.group.name);
				navFile.group.visible = true;
				Groups.Add(navFile.group);
				ActiveIndex = Groups.Count - 1;
				Dirty = true;
				message = "imported group " + navFile.group.name;
				return true;
			}
			message = "no group/route in file";
			return false;
		}
		catch (Exception ex)
		{
			message = ex.Message;
			return false;
		}
	}

	public static bool ImportFile(string path, out string message)
	{
		try
		{
			return ImportText(File.ReadAllText(path), out message);
		}
		catch (Exception ex)
		{
			message = ex.Message;
			return false;
		}
	}

	/// <summary>
	/// 校验并修复导入数据：坐标范围、代码格式、终端区引用。
	/// </summary>
	public static void Sanitize(NavGroupData group)
	{
		group.name = group.name ?? "Group";
		if (group.points == null)
		{
			group.points = new List<NavPointData>();
		}
		if (group.terminals == null)
		{
			group.terminals = new List<TerminalData>();
		}
		if (group.routes == null)
		{
			group.routes = new List<SavedRouteData>();
		}
		if (group.procedures == null)
		{
			group.procedures = new List<ProcedureData>();
		}
		foreach (NavPointData point in group.points)
		{
			if (point == null)
			{
				continue;
			}
			point.x = Mathf.Clamp(point.x, -1E+07f, 1E+07f);
			point.z = Mathf.Clamp(point.z, -1E+07f, 1E+07f);
			point.elevation = Mathf.Clamp(point.elevation, -1000f, 100000f);
			point.kind = point.kind ?? "FIX";
			point.codeType = point.codeType ?? "5LNC";
			point.code = point.code ?? "";
			point.name = point.name ?? "";
			point.terminal = point.terminal ?? "";
			if (point.runways == null)
			{
				point.runways = new List<RunwayData>();
			}
			if (point.kind == "AIRPORT")
			{
				point.codeType = "ICAO";
				point.code = NormalizeAirportCode(point.code);
				point.terminal = NormalizeTma(point.terminal);
				if (point.code.Length != 4)
				{
					point.code = RandomIcao(group);
				}
				continue;
			}
			if (point.kind == "LANDING")
			{
				point.codeType = "RWY";
				point.parent = NormalizeAirportCode(point.parent);
				point.terminal = NormalizeTma(point.terminal);
				point.code = NormalizeLandingCode(point.code);
				point.name = point.name ?? "";
				point.designator = point.designator ?? "";
				if (point.designator.Length == 0)
				{
					RunwayData rw0 = point.runways.FirstOrDefault();
					point.designator = RunwayNumber((rw0 != null) ? rw0.heading : 0f);
				}
				if (point.code.Length == 0)
				{
					point.code = point.parent + "RWY";
				}
				if (!point.hasDir)
				{
					RunwayData rw = point.runways.FirstOrDefault();
					float heading = ((rw != null) ? rw.heading : 0f) * ((float)Math.PI / 180f);
					point.hasDir = true;
					point.dirX = point.x + Mathf.Sin(heading) * 1000f;
					point.dirZ = point.z + Mathf.Cos(heading) * 1000f;
				}
				continue;
			}
			point.code = NormalizeCode(point.code, point.codeType, out bool _);
			// 非终端区不允许 5ANNC
			if (point.codeType == "5ANNC")
			{
				point.terminal = NormalizeTma(point.terminal);
				bool flag = group.terminals.Any((TerminalData t) => t.name == point.terminal);
				if (point.terminal.Length != 4 || !flag)
				{
					point.codeType = "5LNC";
					point.terminal = "";
				}
			}
			else
			{
				point.codeType = "5LNC";
				point.terminal = "";
			}
			if (point.codeType == "5ANNC")
			{
				if (point.code.Length != 5 || !char.IsLetter(point.code[0]))
				{
					point.code = Random5AnNC(group, point.terminal);
				}
			}
			else if (point.code.Length != 5)
			{
				point.code = Random5LNC(group);
			}
		}
		HashSet<string> usedLnc = new HashSet<string>();
		HashSet<string> usedIcao = new HashSet<string>();
		Dictionary<string, HashSet<string>> usedAnnc = new Dictionary<string, HashSet<string>>();
		foreach (NavPointData point2 in group.points)
		{
			if (point2 == null || point2.IsLandingPoint())
			{
				continue;
			}
			if (point2.IsAirport())
			{
				if (point2.code.Length != 4 || !usedIcao.Add(point2.code))
				{
					point2.code = RandomIcao(group);
					usedIcao.Add(point2.code);
				}
			}
			else if (point2.codeType == "5ANNC")
			{
				if (!usedAnnc.TryGetValue(point2.terminal, out HashSet<string> value))
				{
					value = new HashSet<string>();
					usedAnnc[point2.terminal] = value;
				}
				if (!value.Add(point2.code))
				{
					point2.code = Random5AnNC(group, point2.terminal);
					value.Add(point2.code);
				}
			}
			else if (!usedLnc.Add(point2.code))
			{
				point2.code = Random5LNC(group);
				usedLnc.Add(point2.code);
			}
		}
		// 每个机场至少包含两端降落点
		List<NavPointData> landings = new List<NavPointData>();
		foreach (NavPointData airport in group.points.Where((NavPointData p) => p != null && p.IsAirport()).ToList())
		{
			if (!group.points.Any((NavPointData p) => p != null && p.IsLandingPoint() && p.parent == airport.code))
			{
				landings.AddRange(BuildLandingPoints(group, airport));
			}
		}
		group.points.AddRange(landings);
		foreach (TerminalData terminal in group.terminals)
		{
			if (terminal == null)
			{
				continue;
			}
			terminal.name = NormalizeTma(terminal.name);
			terminal.airport = NormalizeAirportCode(terminal.airport);
			if (terminal.waypoints == null)
			{
				terminal.waypoints = new List<string>();
			}
			terminal.waypoints = terminal.waypoints.Where((string c) => !string.IsNullOrEmpty(c)).Distinct().ToList();
		}
		// 同名终端区在本组内去重
		HashSet<string> usedTma = new HashSet<string>();
		foreach (TerminalData terminal2 in group.terminals)
		{
			if (terminal2 != null && (terminal2.name.Length != 4 || !usedTma.Add(terminal2.name)))
			{
				terminal2.name = UniqueTmaName(group, terminal2.name);
				usedTma.Add(terminal2.name);
			}
		}
		foreach (SavedRouteData route in group.routes)
		{
			SanitizeRoute(route);
		}
		foreach (ProcedureData procedure in group.procedures)
		{
			SanitizeProcedure(procedure);
		}
		// 终端区成员与点的 terminal 字段保持一致
		foreach (NavPointData point3 in group.points)
		{
			if (point3 == null || string.IsNullOrEmpty(point3.terminal))
			{
				continue;
			}
			TerminalData terminalData = group.terminals.FirstOrDefault((TerminalData t) => t != null && t.name == point3.terminal);
			if (terminalData != null)
			{
				if (terminalData.waypoints == null)
				{
					terminalData.waypoints = new List<string>();
				}
				if (!terminalData.waypoints.Contains(point3.code))
				{
					terminalData.waypoints.Add(point3.code);
				}
			}
		}
	}

	public static void SanitizeRoute(SavedRouteData route)
	{
		route.name = route.name ?? "Route";
		if (route.waypoints == null)
		{
			route.waypoints = new List<RouteEntryData>();
		}
		foreach (RouteEntryData waypoint in route.waypoints)
		{
			if (waypoint == null)
			{
				continue;
			}
			if (waypoint.kind != "permanent")
			{
				waypoint.kind = "custom";
			}
			waypoint.group = waypoint.group ?? "";
			waypoint.code = waypoint.code ?? "";
			waypoint.codeType = waypoint.codeType ?? "5LNC";
			waypoint.tma = waypoint.tma ?? "";
			waypoint.label = waypoint.label ?? "";
			waypoint.x = Mathf.Clamp(waypoint.x, -1E+07f, 1E+07f);
			waypoint.z = Mathf.Clamp(waypoint.z, -1E+07f, 1E+07f);
			waypoint.altitude = Mathf.Clamp(waypoint.altitude, -1000f, 100000f);
			waypoint.speed = Mathf.Clamp(waypoint.speed, 10f, 500f);
			waypoint.radius = Mathf.Max(0f, waypoint.radius);
		}
	}

	public static void SanitizeProcedure(ProcedureData procedure)
	{
		if (procedure == null)
		{
			return;
		}
		procedure.name = (string.IsNullOrEmpty(procedure.name) ? "PROC" : procedure.name);
		procedure.type = ((procedure.type == "DEP") ? "DEP" : "ARR");
		procedure.airport = NormalizeAirportCode(procedure.airport);
		procedure.tma = NormalizeTma(procedure.tma);
		if (procedure.waypoints == null)
		{
			procedure.waypoints = new List<RouteEntryData>();
		}
		SavedRouteData savedRouteData = new SavedRouteData();
		savedRouteData.name = procedure.name;
		savedRouteData.waypoints = procedure.waypoints;
		SanitizeRoute(savedRouteData);
		procedure.waypoints = savedRouteData.waypoints;
	}

	public static string SafeFileName(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return "group";
		}
		char[] invalid = Path.GetInvalidFileNameChars();
		char[] array = name.Select((char c) => (Array.IndexOf(invalid, c) >= 0) ? '_' : c).ToArray();
		string text = new string(array).Trim();
		if (text.Length == 0)
		{
			text = "group";
		}
		return text;
	}

	public static string NormalizeCode(string code, string codeType, out bool valid)
	{
		valid = false;
		if (string.IsNullOrEmpty(code))
		{
			return "";
		}
		string text = new string(code.ToUpperInvariant().Where((char c) => char.IsLetterOrDigit(c)).ToArray());
		if (text.Length > 5)
		{
			text = text.Substring(0, 5);
		}
		if (codeType == "5ANNC")
		{
			if (text.Length == 5 && char.IsLetter(text[0]))
			{
				valid = true;
				return text;
			}
			return text;
		}
		text = new string(text.Where(char.IsLetter).ToArray());
		if (text.Length > 5)
		{
			text = text.Substring(0, 5);
		}
		valid = text.Length == 5;
		return text;
	}

	public static string NormalizeAirportCode(string code)
	{
		if (string.IsNullOrEmpty(code))
		{
			return "";
		}
		string text = new string(code.ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
		return (text.Length > 4) ? text.Substring(0, 4) : text;
	}

	public static string NormalizeLandingCode(string code)
	{
		if (string.IsNullOrEmpty(code))
		{
			return "";
		}
		string text = new string(code.ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
		return (text.Length > 10) ? text.Substring(0, 10) : text;
	}

	public static string RunwayNumber(float heading)
	{
		int num = Mathf.RoundToInt(heading / 10f) % 36;
		if (num <= 0)
		{
			num += 36;
		}
		return num.ToString("00");
	}

	/// <summary>
	/// 为一个机场生成两端降落点（阈值 + 跑道编号 + 方向手柄）。
	/// </summary>
	public static List<NavPointData> BuildLandingPoints(NavGroupData group, NavPointData airport)
	{
		List<NavPointData> list = new List<NavPointData>();
		if (airport == null)
		{
			return list;
		}
		RunwayData runwayData = airport.runways.FirstOrDefault();
		if (runwayData == null)
		{
			runwayData = new RunwayData();
			runwayData.heading = 0f;
			runwayData.length = 1200f;
			runwayData.width = 30f;
			airport.runways.Add(runwayData);
		}
		float heading = runwayData.heading;
		float num = heading * ((float)Math.PI / 180f);
		float dirX = Mathf.Sin(num);
		float dirZ = Mathf.Cos(num);
		float half = Mathf.Max(100f, runwayData.length * 0.5f);
		AddLandingPoint(group, airport, list, runwayData, -1f, dirX, dirZ, half, heading);
		AddLandingPoint(group, airport, list, runwayData, 1f, dirX, dirZ, half, heading + 180f);
		return list;
	}

	private static void AddLandingPoint(NavGroupData group, NavPointData airport, List<NavPointData> list, RunwayData runway, float endSign, float dirX, float dirZ, float half, float landingHeading)
	{
		string text = RunwayNumber(landingHeading);
		string text2 = airport.code + text;
		int num = 1;
		string text3 = text2;
		while ((group != null && group.points.Any((NavPointData p) => p != null && p.code == text3)) || list.Any((NavPointData p) => p.code == text3))
		{
			text3 = text2 + (char)(64 + num);
			num++;
		}
		float num2 = ((endSign < 0f) ? (0f - dirX) : dirX);
		float num3 = ((endSign < 0f) ? (0f - dirZ) : dirZ);
		NavPointData navPointData = new NavPointData();
		navPointData.kind = "LANDING";
		navPointData.codeType = "RWY";
		navPointData.code = text3;
		navPointData.name = airport.name + " RWY " + text;
		navPointData.designator = text;
		navPointData.parent = airport.code;
		navPointData.terminal = airport.terminal;
		navPointData.x = airport.x + num2 * half;
		navPointData.z = airport.z + num3 * half;
		navPointData.elevation = airport.elevation;
		navPointData.hasDir = true;
		navPointData.dirX = navPointData.x - dirX * endSign * 1000f;
		navPointData.dirZ = navPointData.z - dirZ * endSign * 1000f;
		navPointData.glideAngle = 3f;
		navPointData.glideLength = 5000f;
		navPointData.ils = runway.ils;
		navPointData.runways.Add(new RunwayData
		{
			heading = landingHeading,
			length = runway.length,
			width = runway.width,
			ils = runway.ils
		});
		list.Add(navPointData);
	}

	/// <summary>
	/// 手动给机场增加一个降落点（跑道端）。
	/// </summary>
	public static NavPointData AddLandingPoint(NavGroupData group, NavPointData airport)
	{
		if (group == null || airport == null || !airport.IsAirport())
		{
			return null;
		}
		RunwayData runway = airport.runways.FirstOrDefault();
		float heading = ((runway != null) ? runway.heading : 0f);
		float length = ((runway != null) ? runway.length : 1200f);
		string baseDesignator = RunwayNumber(heading);
		string designator = baseDesignator;
		string[] suffixes = new string[6] { "L", "R", "C", "A", "B", "D" };
		int suffixIndex = 0;
		while (group.points.Any((NavPointData p) => p != null && p.IsLandingPoint() && p.parent == airport.code && p.designator == designator))
		{
			designator = baseDesignator + suffixes[suffixIndex % suffixes.Length];
			suffixIndex++;
			if (suffixIndex > 200)
			{
				designator = baseDesignator + suffixIndex;
				break;
			}
		}
		string code = airport.code + designator;
		int codeSuffix = 1;
		while (group.points.Any((NavPointData p) => p != null && p.code == code))
		{
			code = airport.code + designator + (char)(64 + codeSuffix);
			codeSuffix++;
		}
		float rad = heading * ((float)Math.PI / 180f);
		float dirX = Mathf.Sin(rad);
		float dirZ = Mathf.Cos(rad);
		int existing = group.points.Count((NavPointData p) => p != null && p.IsLandingPoint() && p.parent == airport.code);
		float side = ((existing % 2 == 0) ? 1f : (-1f)) * (250f + (float)(existing / 2) * 200f);
		NavPointData navPointData = new NavPointData();
		navPointData.kind = "LANDING";
		navPointData.codeType = "RWY";
		navPointData.code = code;
		navPointData.designator = designator;
		navPointData.name = airport.name + " RWY " + designator;
		navPointData.parent = airport.code;
		navPointData.terminal = airport.terminal;
		// 新点默认放在机场附近，用户再拖到阈值
		navPointData.x = airport.x + dirZ * side;
		navPointData.z = airport.z - dirX * side;
		navPointData.elevation = airport.elevation;
		navPointData.hasDir = true;
		navPointData.dirX = navPointData.x + dirX * 1000f;
		navPointData.dirZ = navPointData.z + dirZ * 1000f;
		navPointData.glideAngle = 3f;
		navPointData.glideLength = 5000f;
		navPointData.ils = runway != null && runway.ils;
		navPointData.runways.Add(new RunwayData
		{
			heading = heading,
			length = length,
			width = ((runway != null) ? runway.width : 30f),
			ils = runway != null && runway.ils
		});
		group.points.Add(navPointData);
		Dirty = true;
		return navPointData;
	}

	/// <summary>
	/// 确保机场拥有降落点；返回是否新增。
	/// </summary>
	public static bool EnsureAirportLandings(NavGroupData group, NavPointData airport)
	{
		if (group == null || airport == null || !airport.IsAirport())
		{
			return false;
		}
		if (group.points.Any((NavPointData p) => p != null && p.IsLandingPoint() && p.parent == airport.code))
		{
			return false;
		}
		List<NavPointData> list = BuildLandingPoints(group, airport);
		group.points.AddRange(list);
		return list.Count > 0;
	}

	public static string NormalizeTma(string tma)
	{
		if (string.IsNullOrEmpty(tma))
		{
			return "";
		}
		string text = new string(tma.ToUpperInvariant().Where(char.IsLetter).ToArray());
		return (text.Length > 4) ? text.Substring(0, 4) : text;
	}

	public static bool CodeInUse(NavGroupData group, string code, string codeType, string tma, NavPointData ignore = null)
	{
		if (group == null || string.IsNullOrEmpty(code))
		{
			return false;
		}
		foreach (NavPointData point in group.points)
		{
			if (point == null || point == ignore || point.IsAirport())
			{
				continue;
			}
			if (point.code != code)
			{
				continue;
			}
			if (codeType == "5ANNC")
			{
				if (point.codeType == "5ANNC" && point.terminal == tma)
				{
					return true;
				}
			}
			else if (point.codeType == "5LNC")
			{
				return true;
			}
		}
		return false;
	}

	public static string RandomIcao(NavGroupData group)
	{
		for (int i = 0; i < 5000; i++)
		{
			char[] array = new char[4];
			for (int j = 0; j < 4; j++)
			{
				array[j] = (char)(65 + UnityEngine.Random.Range(0, 26));
			}
			string text = new string(array);
			if (group == null || group.points.All((NavPointData p) => p == null || p.code != text))
			{
				return text;
			}
		}
		return "KJFK";
	}

	public static string Random5LNC(NavGroupData group)
	{		for (int i = 0; i < 5000; i++)
		{
			char[] array = new char[5];
			for (int j = 0; j < 5; j++)
			{
				array[j] = (char)(65 + UnityEngine.Random.Range(0, 26));
			}
			string text = new string(array);
			if (!CodeInUse(group, text, "5LNC", ""))
			{
				return text;
			}
		}
		return "WAYPT";
	}

	public static string Random5AnNC(NavGroupData group, string tma)
	{
		for (int i = 0; i < 5000; i++)
		{
			char[] array = new char[5];
			array[0] = (char)(65 + UnityEngine.Random.Range(0, 26));
			for (int j = 1; j < 5; j++)
			{
				array[j] = ((UnityEngine.Random.value < 0.5f) ? ((char)(65 + UnityEngine.Random.Range(0, 26))) : ((char)(48 + UnityEngine.Random.Range(0, 10))));
			}
			string text = new string(array);
			if (!CodeInUse(group, text, "5ANNC", tma))
			{
				return text;
			}
		}
		return "A1B2C";
	}

	/// <summary>
	/// 复制航点：同时随机改变第 1、3 个字符，直到与作用域内已有代码不重复。
	/// </summary>
	public static string DuplicateCode(NavGroupData group, string code, string codeType, string tma)
	{
		string text = NormalizeCode(code, codeType, out bool _);
		if (text.Length != 5)
		{
			return (codeType == "5ANNC") ? Random5AnNC(group, tma) : Random5LNC(group);
		}
		for (int i = 0; i < 5000; i++)
		{
			char[] array = text.ToCharArray();
			array[0] = (char)(65 + UnityEngine.Random.Range(0, 26));
			array[2] = (char)(65 + UnityEngine.Random.Range(0, 26));
			string text2 = new string(array);
			if (!CodeInUse(group, text2, codeType, tma))
			{
				return text2;
			}
		}
		return (codeType == "5ANNC") ? Random5AnNC(group, tma) : Random5LNC(group);
	}

	public static string RandomTma(NavGroupData group)
	{
		for (int i = 0; i < 5000; i++)
		{
			char[] array = new char[4];
			for (int j = 0; j < 4; j++)
			{
				array[j] = (char)(65 + UnityEngine.Random.Range(0, 26));
			}
			string text = new string(array);
			if (group == null || group.terminals.All((TerminalData t) => t == null || t.name != text))
			{
				return text;
			}
		}
		return "TMA1";
	}

	public static string UniqueTmaName(NavGroupData group, string baseName)
	{
		string text = NormalizeTma(baseName);
		if (text.Length != 4)
		{
			text = RandomTma(group);
		}
		HashSet<string> hashSet = new HashSet<string>((group != null) ? group.terminals.Where((TerminalData t) => t != null).Select((TerminalData t) => t.name) : Enumerable.Empty<string>());
		string text2 = text;
		int num = 2;
		while (hashSet.Contains(text2))
		{
			char[] array = text.ToCharArray();
			array[0] = (char)(65 + UnityEngine.Random.Range(0, 26));
			array[2] = (char)(65 + UnityEngine.Random.Range(0, 26));
			text2 = new string(array);
			num++;
			if (num > 5000)
			{
				text2 = RandomTma(group);
				break;
			}
		}
		return text2;
	}

	public static string UniqueProcedureName(NavGroupData group, string baseName)
	{
		if (group == null || group.procedures == null)
		{
			return baseName;
		}
		string text = string.IsNullOrWhiteSpace(baseName) ? "PROC" : baseName.Trim();
		string text2 = text;
		int num = 2;
		while (group.procedures.Any((ProcedureData p) => p != null && p.name == text2))
		{
			text2 = text + " " + num;
			num++;
		}
		return text2;
	}

	public static string UniqueRouteName(NavGroupData group, string baseName)
	{		if (group == null || group.routes == null)
		{
			return baseName;
		}
		string text = baseName;
		int num = 2;
		while (group.routes.Any((SavedRouteData r) => r != null && r.name == text))
		{
			text = baseName + " " + num;
			num++;
		}
		return text;
	}

	public static string UniqueGroupName(string baseName)
	{
		string text = baseName;
		int num = 2;
		while (Groups.Any((NavGroupData g) => g != null && g.name == text))
		{
			text = baseName + " " + Callsign();
			num++;
			if (num > 200)
			{
				text = baseName + " " + Guid.NewGuid().ToString("N").Substring(0, 4);
				break;
			}
		}
		return text;
	}

	/// <summary>
	/// 游戏自带的随机 AI 呼号；失败时用本地回退。
	/// </summary>
	public static string Callsign()
	{
		try
		{
			string text = NameGeneratorUtility.Callsign(true);
			if (!string.IsNullOrWhiteSpace(text))
			{
				return text.Trim();
			}
		}
		catch
		{
		}
		string[] array = new string[12]
		{
			"Falcon", "Viper", "Osprey", "Raven", "Kestrel", "Bison", "Cougar", "Dagger", "Harrier", "Lancer",
			"Mantis", "Nomad"
		};
		return array[UnityEngine.Random.Range(0, array.Length)] + " " + UnityEngine.Random.Range(1, 99);
	}

	public static bool IsCodeVisible(NavPointData point)
	{
		if (point == null)
		{
			return false;
		}
		NavGroupData navGroupData = Groups.FirstOrDefault((NavGroupData g) => g.points != null && g.points.Contains(point));
		return navGroupData != null && navGroupData.visible && Plugin.CfgShowNavData.Value;
	}

	public static NavPointData FindPoint(string group, string code, string tma)
	{
		if (string.IsNullOrEmpty(code))
		{
			return null;
		}
		IEnumerable<NavGroupData> enumerable = Groups;
		if (!string.IsNullOrEmpty(group))
		{
			List<NavGroupData> list = Groups.Where((NavGroupData g) => g.name == group).ToList();
			if (list.Count > 0)
			{
				enumerable = list;
			}
		}
		foreach (NavGroupData item in enumerable)
		{
			if (item.points == null)
			{
				continue;
			}
			foreach (NavPointData point in item.points)
			{
				if (point == null || point.code != code)
				{
					continue;
				}
				if (point.IsLandingPoint())
				{
					return point;
				}
				bool tmaMatch = string.IsNullOrEmpty(tma)
					? (point.IsAirport() ? string.IsNullOrEmpty(point.terminal) : point.codeType == "5LNC")
					: (point.terminal == tma);
				if (tmaMatch)
				{
					return point;
				}
			}
		}
		return null;
	}

	public static List<NavPointData> FindPointCandidates(string code, string tma, float nearX, float nearZ)
	{
		List<NavPointData> list = new List<NavPointData>();
		foreach (NavGroupData group in Groups)
		{
			if (group.points == null)
			{
				continue;
			}
			foreach (NavPointData point in group.points)
			{
				if (point == null || point.code != code)
				{
					continue;
				}
				if (point.IsLandingPoint())
				{
					list.Add(point);
					continue;
				}
				bool tmaMatch = string.IsNullOrEmpty(tma)
					? (point.IsAirport() ? string.IsNullOrEmpty(point.terminal) : point.codeType == "5LNC")
					: (point.terminal == tma);
				if (tmaMatch)
				{
					list.Add(point);
				}
			}
		}
		list.Sort((NavPointData a, NavPointData b) => ((a.x - nearX) * (a.x - nearX) + (a.z - nearZ) * (a.z - nearZ)).CompareTo((b.x - nearX) * (b.x - nearX) + (b.z - nearZ) * (b.z - nearZ)));
		return list;
	}

	public static NavGroupData GroupOf(NavPointData point)
	{
		return Groups.FirstOrDefault((NavGroupData g) => g.points != null && g.points.Contains(point));
	}

	public static TerminalData FindTerminal(NavGroupData group, string name)
	{
		if (group == null || group.terminals == null)
		{
			return null;
		}
		return group.terminals.FirstOrDefault((TerminalData t) => t != null && t.name == name);
	}

	public static void AssignPointTerminal(NavGroupData group, NavPointData point, string tma)
	{
		if (group == null || point == null)
		{
			return;
		}
		string text = NormalizeTma(tma);
		// 从旧终端区移除
		foreach (TerminalData terminal in group.terminals)
		{
			if (terminal != null && terminal.waypoints != null)
			{
				terminal.waypoints.Remove(point.code);
			}
		}
		point.terminal = text;
		if (text.Length == 4)
		{
			TerminalData terminalData = FindTerminal(group, text);
			if (terminalData == null)
			{
				terminalData = new TerminalData();
				terminalData.name = text;
				group.terminals.Add(terminalData);
			}
			if (terminalData.waypoints == null)
			{
				terminalData.waypoints = new List<string>();
			}
			if (!terminalData.waypoints.Contains(point.code))
			{
				terminalData.waypoints.Add(point.code);
			}
			if (point.IsAirport())
			{
				terminalData.airport = point.code;
			}
		}
		Dirty = true;
	}

	public static void RemovePoint(NavGroupData group, NavPointData point)
	{
		if (group == null || point == null)
		{
			return;
		}
		group.points.Remove(point);
		if (point.IsAirport())
		{
			group.points.RemoveAll((NavPointData p) => p != null && p.IsLandingPoint() && p.parent == point.code);
		}
		foreach (TerminalData terminal in group.terminals)
		{
			if (terminal != null && terminal.waypoints != null)
			{
				terminal.waypoints.Remove(point.code);
			}
		}
		Dirty = true;
	}
}
