using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Assets.Scripts.Craft;
using Assets.Scripts.Flight.AI;
using Assets.Scripts.Flight.AI.ControlSystems;
using Assets.Scripts.Input;
using Assets.Scripts.Levels;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using SimpleATC.Sp2Bridge;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace SP2Minimap;

[BepInPlugin("com.sp2.minimap", "SP2 Minimap", "2.9.0")]
public class Plugin : BaseUnityPlugin
{
	private struct PendingHotkey
	{
		public KeyCode Key;

		public bool Alt;

		public bool Ctrl;

		public bool Shift;

		public bool Cmd;

		public int Frame;
	}

	public static Plugin Instance;

	public static ManualLogSource Log;

	public static ConfigFile Cfg;

	public static bool MinimapVisible = true;

	public static bool KeepMapLive = false;

	public static bool Minimized = false;

	public static bool GuiVisible = true;

	public static bool IsFullscreen = false;

	public static bool PlacementMode = false;

	public static bool NavEnabled = false;

	public static bool SettingsOpen = false;
	public static bool ShowTcas = true;

	public static bool BlockGameInput = false;

	public static bool BlockGameMouse = false;

	public static bool BlockGameActions = false;

	public static float BlockGameInputUntil = 0f;

	public static bool ExternalInputBlock = false;

	public static bool NoteOpen = false;

	public static bool QuickInputActive = false;

	public static bool ClientHudOwned = false;

	public static MinimapRenderer Renderer;

	public static MinimapGui Gui;

	public static Component LocalAircraft;

	public static float CmdThrottle = -1f;

	public static float CmdPitch;

	public static float CmdRoll;

	public static float CmdYaw;

	public static bool NavActive;

	public static float BlockMouseInputUntil = 0f;

	public static ConfigEntry<KeyCode> CfgKeyToggle;

	public static ConfigEntry<KeyCode> CfgKeyGui;

	public static ConfigEntry<KeyCode> CfgKeyFullscreen;

	public static ConfigEntry<KeyCode> CfgKeyAddWaypointAtCenter;

	public static ConfigEntry<KeyCode> CfgKeyToggleNav;

	public static ConfigEntry<KeyCode> CfgKeyModifier;

	public static ConfigEntry<float> CfgOffsetX;

	public static ConfigEntry<float> CfgOffsetY;

	public static ConfigEntry<float> CfgSizePx;

	public static ConfigEntry<float> CfgRangeM;

	public static ConfigEntry<float> CfgIconScale;

	public static ConfigEntry<float> CfgFullscreenMargin;

	public static ConfigEntry<bool> CfgFullscreenFollow;

	public static ConfigEntry<float> CfgMiniScrollStep;

	public const float ResetRangeM = 500f;

	public const float KnotToMps = 0.514444f;

	public const float CameraHeightDefault = 10000f;

	public static readonly Color SeaColorDefault = new Color(0.025f, 0.085f, 0.16f, 1f);

	public static ConfigEntry<bool> CfgRotateWithHeading;

	public static ConfigEntry<bool> CfgFlipY;

	public static ConfigEntry<bool> CfgShowTerrain;

	public static ConfigEntry<bool> CfgShowSpawn;

	public static ConfigEntry<bool> CfgShowAirport;

	public static ConfigEntry<bool> CfgShowTarget;

	public static ConfigEntry<bool> CfgShowCustomOBJ;

	public static ConfigEntry<bool> CfgShowAircraftMarker;

	public static ConfigEntry<bool> CfgShowLabels;

	public static ConfigEntry<bool> CfgShowTraffic;

	public static ConfigEntry<int> CfgTerrainLayerMask;

	public static ConfigEntry<bool> CfgUseAllLayers;

	public static ConfigEntry<string> CfgExcludeLayers;

	public static ConfigEntry<string> CfgCustomOBJPrefix;

	public static ConfigEntry<string> CfgAirportKeywords;

	public static ConfigEntry<bool> CfgShowWaypoints;

	public static ConfigEntry<bool> CfgShowRouteLine;

	public static ConfigEntry<float> CfgWaypointIconScale;

	public static ConfigEntry<string> CfgUnitSystem;

	public static ConfigEntry<float> CfgArrivalTimeSec;

	public static ConfigEntry<float> CfgLandingIas;

	public static ConfigEntry<float> CfgPassRadius;

	public static ConfigEntry<bool> CfgShowNavData;

	public static ConfigEntry<bool> CfgShowNavAirport;

	public static ConfigEntry<bool> CfgShowNavLanding;

	public static ConfigEntry<bool> CfgShowNavNavaid;

	public static ConfigEntry<bool> CfgShowNavFix;

	public static ConfigEntry<bool> CfgShowNavLabels;

	public static ConfigEntry<bool> CfgShowVnav;

	public static ConfigEntry<float> CfgVnavHeightPx;

	public static ConfigEntry<string> CfgVnavAxisMode;

	public static ConfigEntry<string> CfgNavActiveGroup;

	public static ConfigEntry<float> CfgPanelX;

	public static ConfigEntry<float> CfgPanelY;

	public static ConfigEntry<float> CfgPanelW;

	public static ConfigEntry<float> CfgPanelH;
	public static ConfigEntry<float> CfgConsoleW;
	public static ConfigEntry<float> CfgConsoleH;
	public static ConfigEntry<float> CfgConsoleFullX;
	public static ConfigEntry<float> CfgConsoleFullY;
	public static ConfigEntry<float> CfgConsoleFullW;
	public static ConfigEntry<float> CfgConsoleFullH;

	public static ConfigEntry<string> CfgHdMode;

	public static ConfigEntry<string> CfgAltMode;

	public static ConfigEntry<string> CfgIasMode;

	public static ConfigEntry<float> CfgFixedHD;

	public static ConfigEntry<float> CfgFixedAlt;

	public static ConfigEntry<float> CfgFixedIAS;

	public static ConfigEntry<float> CfgThrottleKp;

	public static ConfigEntry<float> CfgThrottleKi;

	public static ConfigEntry<float> CfgApMaxBank;

	public static ConfigEntry<float> CfgApPitchUpMax;

	public static ConfigEntry<float> CfgApPitchDownMax;

	public static ConfigEntry<bool> CfgApLowManeuver;

	public static ConfigEntry<float> CfgApLowPitchUp;

	public static ConfigEntry<float> CfgApLowPitchDown;

	public static ConfigEntry<float> CfgApHdgToBank;

	public static ConfigEntry<float> CfgApAltToPitch;

	public static ConfigEntry<float> CfgApVsDamp;

	public static ConfigEntry<float> CfgApVsGain;

	public static ConfigEntry<float> CfgApRouteTrendGain;

	public static ConfigEntry<float> CfgApRouteLeadSec;

	public static ConfigEntry<float> CfgApAltTrendGain;

	public static ConfigEntry<float> CfgApRespGain;

	public static ConfigEntry<float> CfgApRollKp;

	public static ConfigEntry<float> CfgApRollKd;

	public static ConfigEntry<float> CfgApPitchKp;

	public static ConfigEntry<float> CfgApPitchKd;

	public static ConfigEntry<float> CfgApSmooth;

	public static ConfigEntry<float> CfgApPitchScale;

	public static ConfigEntry<float> CfgApRollScale;

	public static ConfigEntry<float> CfgFixedVS;

	public static bool ArmedAlt = true;

	public static bool ArmedVs;

	public static bool VsCaptured;

	public static bool ArmedSpd = true;

	public static bool ArmedHdg = true;

	public static bool ArmedLnav;

	public static bool ArmedVnav;

	public static bool ArmedSpdNav;

	public static bool ApprArmed;

	public static ConfigEntry<bool> CfgYawCoupling;

	public static bool HdgYawCoupling
	{
		get
		{
			return (CfgYawCoupling != null) && CfgYawCoupling.Value;
		}
		set
		{
			if (CfgYawCoupling != null)
			{
				CfgYawCoupling.Value = value;
			}
		}
	}

	public static string ApprAirport = "KWRT";

	public static string ApprRunway = "36L";

	private static int _lastOverrideMask = -1;

	public static float MachTarget = 0.78f;

	public static ConfigEntry<float> CfgAiTargetLeadKm;

	private static bool _legacyInputBroken;

	private static readonly Dictionary<KeyCode, Key> _mappedKeys = new Dictionary<KeyCode, Key>();

	private static readonly List<PendingHotkey> _pendingHotkeys = new List<PendingHotkey>();

	private static readonly Dictionary<ConfigEntry<KeyCode>, float> _hotkeyLastFire = new Dictionary<ConfigEntry<KeyCode>, float>();

	private static int _pendingHotkeyFrame = -1;

	private static bool _hotkeyErrorLogged;

	private static float _lastApAttachAttempt;

	private static float _apAttachGraceUntil;

	private static float _apSuppressAttachUntil;

	public static string LastApError = string.Empty;

	private static Type _passengerSeatsType;

	private static PropertyInfo _localPassengerProperty;

	private static bool _passengerSeatsLookupDone;

	private static readonly Func<float?> _ovPitch = () => Mathf.Clamp(CmdPitch, -1f, 1f);

	private static readonly Func<float?> _ovRoll = () => Mathf.Clamp(CmdRoll, -1f, 1f);

	private static readonly Func<float?> _ovThrottle = () => Mathf.Clamp01(CmdThrottle);

	private static readonly Func<float?> _ovYaw = () => Mathf.Clamp(CmdYaw, -0.5f, 0.5f);

	private static readonly Func<float?> _zeroInput = () => 0f;

	private static readonly Func<float?> _oneInput = () => 1f;

	private static readonly Func<float?> _manualInput = () => (float?)null;




	// VNAV 计算的 VS 目标放在运行时字段里，避免每帧写配置。
	public static float ApVsTarget = float.NaN;

	public static float EffectiveVsFpm => float.IsNaN(ApVsTarget) ? CfgFixedVS.Value : ApVsTarget;

	// 日志已证明当前游戏版本的 neko 原生 AI 接管会在 SetAiControlSystem 处原生崩溃，
	// 所以默认使用等价的 DIRECT（同样的 SetInputOverride 通道），NATIVE 仅保留用于排查。

	public static string ArmedModeSummary
	{
		get
		{
			string text = string.Empty;
			if (ArmedAlt) text += "ALT ";
			if (ArmedVs) text += "VS ";
			if (VsCaptured) text += "CAP ";
			if (ArmedHdg) text += "HDG ";
			if (ArmedLnav) text += "LNAV ";
			if (ArmedVnav) text += "VNAV ";
			if (ArmedSpdNav) text += "SPDNAV ";
			if (ArmedSpd) text += "SPD ";
			return (text.Length == 0) ? "NONE" : text.TrimEnd();
		}
	}

	// 数值 AP 的自动目标值（由当前航点航向 / 航线偏差计算）
	public static float AutoTargetHD;

	public static float AutoTargetAlt;

	public static float AutoTargetIAS;

	public static float AutoTargetVS;

	public static float AutoCrossTrack;

	public static float AutoAlongTrack;

	public static string AutoTargetSource = string.Empty;

	public static bool BlockMouseInput => Time.unscaledTime < BlockMouseInputUntil;

	/// <summary>
	/// 统一输入屏蔽入口。只在鼠标位于 UI 上或重绑快捷键时为 true，保证移开就恢复。
	/// </summary>
	public static void SetInputBlock(bool block)
	{
		BlockGameInput = block;
		BlockGameMouse = block;
		BlockGameActions = block;
		InputBlockFallback.Apply(block);
	}

	private void Awake()
	{
		//IL_0d50: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d55: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d5b: Expected Obj, but got Unknown
		//IL_0d5b: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Invalid comparison between Unknown and I4
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Invalid comparison between Unknown and I4
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Invalid comparison between Unknown and I4
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Invalid comparison between Unknown and I4
		//IL_0161: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Invalid comparison between Unknown and I4
		//IL_0268: Unknown result type (might be due to invalid IL or missing references)
		//IL_0249: Unknown result type (might be due to invalid IL or missing references)
		//IL_0253: Invalid comparison between Unknown and I4
		//IL_0274: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_030a: Unknown result type (might be due to invalid IL or missing references)
		//IL_03cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d5: Expected Obj, but got Unknown
		//IL_042a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0434: Expected Obj, but got Unknown
		//IL_0466: Unknown result type (might be due to invalid IL or missing references)
		//IL_0470: Expected Obj, but got Unknown
		//IL_06c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_06cb: Expected Obj, but got Unknown
		//IL_0720: Unknown result type (might be due to invalid IL or missing references)
		//IL_072a: Expected Obj, but got Unknown
		//IL_080b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0815: Expected Obj, but got Unknown
		//IL_086a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0874: Expected Obj, but got Unknown
		//IL_08c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_08d3: Expected Obj, but got Unknown
		//IL_094b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0955: Expected Obj, but got Unknown
		//IL_0987: Unknown result type (might be due to invalid IL or missing references)
		//IL_0991: Expected Obj, but got Unknown
		//IL_09c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_09cd: Expected Obj, but got Unknown
		//IL_09ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a09: Expected Obj, but got Unknown
		//IL_0a5a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a64: Expected Obj, but got Unknown
		//IL_0a96: Unknown result type (might be due to invalid IL or missing references)
		//IL_0aa0: Expected Obj, but got Unknown
		//IL_0ad2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0adc: Expected Obj, but got Unknown
		//IL_0b0e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b18: Expected Obj, but got Unknown
		//IL_0b4a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b54: Expected Obj, but got Unknown
		//IL_0b86: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b90: Expected Obj, but got Unknown
		//IL_0bc2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0bcc: Expected Obj, but got Unknown
		//IL_0bfe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c08: Expected Obj, but got Unknown
		//IL_0c3a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c44: Expected Obj, but got Unknown
		//IL_0c76: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c80: Expected Obj, but got Unknown
		//IL_0cb2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cbc: Expected Obj, but got Unknown
		//IL_0cee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cf8: Expected Obj, but got Unknown
		//IL_0d02: Unknown result type (might be due to invalid IL or missing references)
		Instance = this;
		Log = base.Logger;
		Cfg = ((BaseUnityPlugin)this).Config;
		string configFilePath = Cfg.ConfigFilePath;
		bool flag = ConfigHasSection(configFilePath, "Key");
		Dictionary<string, string> dictionary = (ConfigHasSection(configFilePath, "Hotkeys") ? ReadHotkeySection(configFilePath) : null);
		CfgKeyToggle = Cfg.Bind<KeyCode>("Key", "ToggleMinimap", (KeyCode)278, "");
		CfgKeyGui = Cfg.Bind<KeyCode>("Key", "ToggleGui", (KeyCode)277, "");
		CfgKeyFullscreen = Cfg.Bind<KeyCode>("Key", "ToggleFullscreen", (KeyCode)279, "");
		CfgKeyAddWaypointAtCenter = Cfg.Bind<KeyCode>("Key", "AddWaypointAtCenter", (KeyCode)280, "");
		CfgKeyToggleNav = Cfg.Bind<KeyCode>("Key", "ToggleNav", (KeyCode)281, "");
		CfgKeyModifier = Cfg.Bind<KeyCode>("Key", "Modifier", (KeyCode)0, "Optional modifier for in-game minimap hotkeys. None = bare keys.");
		bool flag2 = (int)CfgKeyFullscreen.Value == 286 && (int)CfgKeyToggle.Value == 287 && (int)CfgKeyGui.Value == 288 && (int)CfgKeyAddWaypointAtCenter.Value == 289 && (int)CfgKeyToggleNav.Value == 290;
		bool flag3 = false;
		if (dictionary != null && (!flag | flag2))
		{
			ApplyHotkey(dictionary, "Minimap", CfgKeyToggle);
			ApplyHotkey(dictionary, "Panel", CfgKeyGui);
			ApplyHotkey(dictionary, "Fullscreen", CfgKeyFullscreen);
			ApplyHotkey(dictionary, "Waypoint", CfgKeyAddWaypointAtCenter);
			ApplyHotkey(dictionary, "Autopilot", CfgKeyToggleNav);
			Log.LogInfo((object)"[Key] imported bindings from the legacy [Hotkeys] section");
			flag3 = true;
		}
		else if (flag2)
		{
			CfgKeyFullscreen.Value = (KeyCode)279;
			CfgKeyToggle.Value = (KeyCode)278;
			CfgKeyGui.Value = (KeyCode)277;
			CfgKeyAddWaypointAtCenter.Value = (KeyCode)280;
			CfgKeyToggleNav.Value = (KeyCode)281;
			flag3 = true;
		}
		if (ConfigHasSection(configFilePath, "Hotkeys"))
		{
			try
			{
				Cfg.Remove(new ConfigDefinition("Hotkeys", "Minimap"));
				Cfg.Remove(new ConfigDefinition("Hotkeys", "Panel"));
				Cfg.Remove(new ConfigDefinition("Hotkeys", "Fullscreen"));
				Cfg.Remove(new ConfigDefinition("Hotkeys", "Waypoint"));
				Cfg.Remove(new ConfigDefinition("Hotkeys", "Autopilot"));
				Cfg.Remove(new ConfigDefinition("Hotkeys", "Modifier"));
				Log.LogInfo((object)"[Key] removed legacy [Hotkeys] section; [Key] is authoritative");
				flag3 = true;
			}
			catch (Exception ex)
			{
				Log.LogWarning((object)("[Key] could not remove legacy [Hotkeys]: " + ex.Message));
			}
		}
		if (!ConfigHasEntry(configFilePath, "Modifier") || (flag2 && (int)CfgKeyModifier.Value == 308))
		{
			CfgKeyModifier.Value = (KeyCode)0;
			flag3 = true;
		}
		if ((int)CfgKeyModifier.Value != 0 && !IsModifierKey(CfgKeyModifier.Value))
		{
			CfgKeyModifier.Value = (KeyCode)0;
			flag3 = true;
		}
		if (flag3)
		{
			Cfg.Save();
		}
		Log.LogInfo((object)($"[Key] modifier={CfgKeyModifier.Value} map={CfgKeyToggle.Value}" + $" panel={CfgKeyGui.Value} fullscreen={CfgKeyFullscreen.Value}" + $" waypoint={CfgKeyAddWaypointAtCenter.Value} ap={CfgKeyToggleNav.Value}"));
		Log.LogInfo((object)("[Key] backends: inputSystem=" + InputSystemAvailable() + " legacyInput=" + LegacyInputAvailable()));
		CfgOffsetX = Cfg.Bind<float>("Layout", "OffsetX", 20f, "");
		CfgOffsetY = Cfg.Bind<float>("Layout", "OffsetY", 20f, "");
		CfgSizePx = Cfg.Bind<float>("Layout", "SizePx", 256f, new ConfigDescription("", (AcceptableValueBase)(object)new AcceptableValueRange<float>(64f, 1024f), Array.Empty<object>()));
		CfgFullscreenMargin = Cfg.Bind<float>("Layout", "FullscreenMargin", 40f, "");
		CfgFullscreenFollow = Cfg.Bind<bool>("Layout", "FullscreenFollow", true, "Fullscreen map follows the aircraft; false = free map for fine editing");
		CfgRangeM = Cfg.Bind<float>("Layout", "RangeM", 500f, new ConfigDescription("Zoom range (1m ~ 500km)", (AcceptableValueBase)(object)new AcceptableValueRange<float>(1f, 500000f), Array.Empty<object>()));
		CfgIconScale = Cfg.Bind<float>("Layout", "IconScale", 1f, new ConfigDescription("", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0.3f, 3f), Array.Empty<object>()));
		CfgMiniScrollStep = Cfg.Bind<float>("Layout", "MiniScrollStep", 1.15f, "");
		CfgRotateWithHeading = Cfg.Bind<bool>("Behavior", "RotateWithHeading", true, "");
		CfgFlipY = Cfg.Bind<bool>("Behavior", "FlipY", true, "");
		CfgShowTerrain = Cfg.Bind<bool>("Layers", "ShowTerrain", true, "");
		CfgShowSpawn = Cfg.Bind<bool>("Layers", "ShowSpawn", true, "");
		CfgShowAirport = Cfg.Bind<bool>("Layers", "ShowAirport", true, "");
		CfgShowTarget = Cfg.Bind<bool>("Layers", "ShowTarget", true, "");
		CfgShowCustomOBJ = Cfg.Bind<bool>("Layers", "ShowCustomOBJ", true, "");
		CfgShowAircraftMarker = Cfg.Bind<bool>("Layers", "ShowAircraftMarker", true, "");
		CfgShowTraffic = Cfg.Bind<bool>("Layers", "ShowTraffic", true, "Show Other Players/AI Airplanes");
		CfgShowLabels = Cfg.Bind<bool>("Layers", "ShowLabels", true, "");
		CfgTerrainLayerMask = Cfg.Bind<int>("Detection", "TerrainLayerMask", -1, "");
		CfgUseAllLayers = Cfg.Bind<bool>("Detection", "UseAllLayers", true, "");
		CfgExcludeLayers = Cfg.Bind<string>("Detection", "ExcludeLayers", "", "");
		CfgCustomOBJPrefix = Cfg.Bind<string>("Detection", "CustomOBJPrefix", "WorldModelRoot", "");
		CfgAirportKeywords = Cfg.Bind<string>("Detection", "AirportKeywords", "Runway,Hangar,Terminal,Tower,Airport,Airstrip", "");
		CfgShowWaypoints = Cfg.Bind<bool>("Waypoint", "ShowWaypoints", true, "");
		CfgShowRouteLine = Cfg.Bind<bool>("Waypoint", "ShowRouteLine", true, "Draw the active route path and turn arcs");
		CfgWaypointIconScale = Cfg.Bind<float>("Waypoint", "IconScale", 1f, new ConfigDescription("", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0.5f, 3f), Array.Empty<object>()));
		CfgUnitSystem = Cfg.Bind<string>("Waypoint", "UnitSystem", "Metric", "Metric / Imperial / Nautical");
		CfgArrivalTimeSec = Cfg.Bind<float>("Waypoint", "ArrivalTimeSec", 2f, new ConfigDescription("Pass threshold = TAS × sec (min 50m)", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0.2f, 10f), Array.Empty<object>()));
		CfgLandingIas = Cfg.Bind<float>("Route", "LandingIAS", 67f, new ConfigDescription("Landing approach IAS (m/s, 10-400 kt)", (AcceptableValueBase)(object)new AcceptableValueRange<float>(10f * KnotToMps, 400f * KnotToMps), Array.Empty<object>()));
		CfgPassRadius = Cfg.Bind<float>("Route", "PassRadius", 30f, new ConfigDescription("Waypoint / landing pass radius (m)", (AcceptableValueBase)(object)new AcceptableValueRange<float>(5f, 1000f), Array.Empty<object>()));
		CfgShowNavData = Cfg.Bind<bool>("Data", "ShowNavData", true, "Show permanent waypoints / airports from .sp2nav groups");
		CfgShowNavAirport = Cfg.Bind<bool>("Data", "ShowNavAirport", true, "Show permanent airport icons");
		CfgShowNavLanding = Cfg.Bind<bool>("Data", "ShowNavLanding", true, "Show permanent landing point icons");
		CfgShowNavNavaid = Cfg.Bind<bool>("Data", "ShowNavNavaid", true, "Show VOR / VORTAC / DME / NDB icons");
		CfgShowNavFix = Cfg.Bind<bool>("Data", "ShowNavFix", true, "Show 5LNC / 5ANNC fix icons");
		CfgShowNavLabels = Cfg.Bind<bool>("Data", "ShowNavLabels", true, "Show permanent point names / frequencies");
		CfgShowVnav = Cfg.Bind<bool>("Vnav", "Show", true, "Show the VNAV altitude/speed strip under the minimap");
		CfgVnavHeightPx = Cfg.Bind<float>("Vnav", "HeightPx", 120f, new ConfigDescription("VNAV strip height in pixels", (AcceptableValueBase)(object)new AcceptableValueRange<float>(80f, 240f), Array.Empty<object>()));
		CfgVnavAxisMode = Cfg.Bind<string>("Vnav", "AxisMode", "DIST", "DIST = distance-proportional / EVEN = equal spacing");
		CfgNavActiveGroup = Cfg.Bind<string>("Data", "ActiveGroup", "", "Last active permanent-data group");
		CfgPanelX = Cfg.Bind<float>("Panel", "X", -1f, "");
		CfgPanelY = Cfg.Bind<float>("Panel", "Y", -1f, "");
		CfgPanelW = Cfg.Bind<float>("Panel", "W", 340f, "");
		CfgPanelH = Cfg.Bind<float>("Panel", "H", 680f, "");
		CfgConsoleW = Cfg.Bind<float>("Console", "W", 520f, "");
		CfgConsoleH = Cfg.Bind<float>("Console", "H", 560f, "");
		CfgConsoleFullX = Cfg.Bind<float>("Console", "FullX", -1f, "");
		CfgConsoleFullY = Cfg.Bind<float>("Console", "FullY", -1f, "");
		CfgConsoleFullW = Cfg.Bind<float>("Console", "FullW", 520f, "");
		CfgConsoleFullH = Cfg.Bind<float>("Console", "FullH", 700f, "");
		CfgHdMode = Cfg.Bind<string>("Target", "HdMode", "WAYPOINT", "FIXED = fixed value / WAYPOINT = waypoint direction");
		CfgFixedHD = Cfg.Bind<float>("Target", "FixedHD", 0f, new ConfigDescription("Fixed heading (degrees, 0 = north)", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0f, 360f), Array.Empty<object>()));
		CfgAltMode = Cfg.Bind<string>("Target", "AltMode", "WAYPOINT", "FIXED = fixed value / WAYPOINT = waypoint altitude");
		CfgFixedAlt = Cfg.Bind<float>("Target", "FixedAlt", 1000f, new ConfigDescription("Fixed height (m)", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0f, 30000f), Array.Empty<object>()));
		CfgIasMode = Cfg.Bind<string>("Target", "IasMode", "WAYPOINT", "FIXED = fixed value / WAYPOINT = waypoint speed");
		CfgFixedIAS = Cfg.Bind<float>("Target", "FixedIAS", 100f, new ConfigDescription("Fixed IAS (m/s)", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0f, 520f), Array.Empty<object>()));
		CfgThrottleKp = Cfg.Bind<float>("Throttle", "Kp", 0.02f, "");
		CfgThrottleKi = Cfg.Bind<float>("Throttle", "Ki", 0.0005f, "");
		CfgAiTargetLeadKm = Cfg.Bind<float>("Throttle", "AimLeadKm", 10f, new ConfigDescription("Aim lead distance in fixed direction (km)", (AcceptableValueBase)(object)new AcceptableValueRange<float>(1f, 50f), Array.Empty<object>()));
		CfgApMaxBank = Cfg.Bind<float>("AutoPilot", "MaxBankDeg", 35f, new ConfigDescription("Maximum bank angle (deg, symmetric)", (AcceptableValueBase)(object)new AcceptableValueRange<float>(5f, 60f), Array.Empty<object>()));
		CfgApPitchUpMax = Cfg.Bind<float>("AutoPilot", "PitchUpMaxDeg", 30f, new ConfigDescription("Maximum nose-up pitch (deg)", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0f, 60f), Array.Empty<object>()));
		CfgApPitchDownMax = Cfg.Bind<float>("AutoPilot", "PitchDownMaxDeg", 15f, new ConfigDescription("Maximum nose-up pitch (deg)", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0f, 60f), Array.Empty<object>()));
		CfgApLowManeuver = Cfg.Bind<bool>("AutoPilot", "LowManeuver", false, "Low maneuver mode (reduced pitch limits)");
		CfgYawCoupling = Cfg.Bind<bool>("AutoPilot", "YawCoupling", true, "Heading -> yaw coupling (also saves from the console)");
		CfgApLowPitchUp = Cfg.Bind<float>("AutoPilot", "LowPitchUpDeg", 15f, new ConfigDescription("Low maneuver: maximum nose-up pitch (deg)", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0f, 45f), Array.Empty<object>()));
		CfgApLowPitchDown = Cfg.Bind<float>("AutoPilot", "LowPitchDownDeg", 8f, new ConfigDescription("Low maneuver: maximum nose-down pitch (deg)", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0f, 45f), Array.Empty<object>()));
		CfgApHdgToBank = Cfg.Bind<float>("AutoPilot", "HdgToBank", 3f, new ConfigDescription("Heading error to bank gain (deg/deg)", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0.5f, 10f), Array.Empty<object>()));
		CfgApAltToPitch = Cfg.Bind<float>("AutoPilot", "AltToPitchGain", 0.35f, new ConfigDescription("Altitude error to pitch gain (deg/m)", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0.05f, 1.5f), Array.Empty<object>()));
		CfgApVsDamp = Cfg.Bind<float>("AutoPilot", "VsDamp", 1f, new ConfigDescription("Vertical speed damping", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0f, 5f), Array.Empty<object>()));
		CfgApVsGain = Cfg.Bind<float>("AutoPilot", "VsGain", 1f, new ConfigDescription("VS mode vertical-speed error to pitch gain (deg per m/s)", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0.1f, 10f), Array.Empty<object>()));
		CfgApRouteTrendGain = Cfg.Bind<float>("AutoPilot", "RouteTrendGain", 0.6f, new ConfigDescription("Route following lateral trend damping (deg per m/s of cross-track rate)", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0f, 3f), Array.Empty<object>()));
		CfgApRouteLeadSec = Cfg.Bind<float>("AutoPilot", "RouteLeadSec", 8f, new ConfigDescription("Cross-track intercept lead time (s), multiplied by TAS", (AcceptableValueBase)(object)new AcceptableValueRange<float>(2f, 20f), Array.Empty<object>()));
		CfgApAltTrendGain = Cfg.Bind<float>("AutoPilot", "AltTrendGain", 0.25f, new ConfigDescription("Altitude hold trend damping (deg per m/s of altitude-error rate)", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0f, 2f), Array.Empty<object>()));
		CfgApRespGain = Cfg.Bind<float>("AutoPilot", "RespGain", 1f, new ConfigDescription("Overall response gain", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0.1f, 4f), Array.Empty<object>()));
		CfgApRollKp = Cfg.Bind<float>("AutoPilot", "RollKp", 0.023f, new ConfigDescription("Roll proportional gain", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0.001f, 0.2f), Array.Empty<object>()));
		CfgApRollKd = Cfg.Bind<float>("AutoPilot", "RollKd", 0.01f, new ConfigDescription("Roll damping gain", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0f, 0.2f), Array.Empty<object>()));
		CfgApPitchKp = Cfg.Bind<float>("AutoPilot", "PitchKp", 0.04f, new ConfigDescription("Pitch Proportional Gain", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0.001f, 0.3f), Array.Empty<object>()));
		CfgApPitchKd = Cfg.Bind<float>("AutoPilot", "PitchKd", 0.01f, new ConfigDescription("Pitch Damping Gain", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0f, 0.3f), Array.Empty<object>()));
		CfgApSmooth = Cfg.Bind<float>("AutoPilot", "SmoothTau", 0.12f, new ConfigDescription("Output smoothing time constant (s)", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0.02f, 0.5f), Array.Empty<object>()));
		CfgFixedVS = Cfg.Bind<float>("AutoPilot", "FixedVS", 0f, new ConfigDescription("MCP VS target (ft/min)", (AcceptableValueBase)(object)new AcceptableValueRange<float>(-6000f, 6000f), Array.Empty<object>()));
		CfgApPitchScale = Cfg.Bind<float>("AutoPilot", "PitchScale", 1f, new ConfigDescription("Pitch output scale", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0.2f, 3f), Array.Empty<object>()));
		CfgApRollScale = Cfg.Bind<float>("AutoPilot", "RollScale", 1f, new ConfigDescription("Roll output scale", (AcceptableValueBase)(object)new AcceptableValueRange<float>(0.2f, 3f), Array.Empty<object>()));
		try
		{
			new Harmony("simpleatc.sp2minimap.inputblock").PatchAll(typeof(Plugin).Assembly);
			Log.LogInfo((object)"[SimpleATC] input blocking patches applied");
		}
		catch (Exception ex)
		{
			Log.LogWarning((object)("[SimpleATC] input blocking patches failed: " + ex.Message));
		}
		try
		{
			NavDataStore.EnsureLoaded();
		}
		catch (Exception ex2)
		{
			Log.LogWarning((object)("[NAV] init failed: " + ex2.Message));
		}
		GameObject val = new GameObject("SP2Minimap");
		Object.DontDestroyOnLoad((Object)val);
		Renderer = val.AddComponent<MinimapRenderer>();
		Gui = val.AddComponent<MinimapGui>();
		Log.LogInfo((object)"SP2 Minimap v2.9 loaded");
	}

	private void Update()
	{
		UpdateCraftPresets();
		bool textInput = TextInputActive;
		if (!textInput && !NoteOpen && !QuickInputActive && !ClientHudOwned && HotkeyDown(CfgKeyToggle))
		{
			if (Minimized)
			{
				Minimized = false;
				MinimapVisible = true;
				if ((Object)(object)Renderer != (Object)null)
				{
					Renderer.SetVisible(visible: true);
				}
			}
			else
			{
				MinimapVisible = !MinimapVisible;
				if ((Object)(object)Renderer != (Object)null)
				{
					Renderer.SetVisible(MinimapVisible);
				}
			}
			GuiVisible = true;
		}
		if (!textInput && !NoteOpen && !QuickInputActive && !ClientHudOwned && HotkeyDown(CfgKeyGui))
		{
			GuiVisible = !GuiVisible;
			if (!GuiVisible)
			{
				BlockGameInputUntil = Time.unscaledTime + 0.5f;
			}
		}
		if (!textInput && !NoteOpen && !QuickInputActive && !ClientHudOwned && HotkeyDown(CfgKeyFullscreen))
		{
			ToggleFullscreen();
		}
		if (!textInput && !NoteOpen && !QuickInputActive && HotkeyDown(CfgKeyAddWaypointAtCenter) && (Object)(object)Renderer != (Object)null)
		{
			Renderer.AddWaypointAhead(500f);
		}
		if (!textInput && !NoteOpen && !QuickInputActive && HotkeyDown(CfgKeyToggleNav))
		{
			ToggleAutopilot();
		}
		SyncControlOverrides();
		Sp2RoleService.Tick();
	}

	public static bool TextInputFocused;

	/// <summary>
	/// 是否有 IMGUI 文本框正在接收键盘输入；此时屏蔽全部快捷键。
	/// </summary>
	public static bool TextInputActive
	{
		get
		{
			if (TextInputFocused)
			{
				return true;
			}
			try
			{
				return GUIUtility.keyboardControl != 0;
			}
			catch
			{
				return false;
			}
		}
	}

	public static bool IsModifierKey(KeyCode key)
	{		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Invalid comparison between Unknown and I4
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Invalid comparison between Unknown and I4
		if ((int)key - 303 <= 9 || (int)key - 326 <= 3)
		{
			return true;
		}
		return false;
	}

	public static bool IsMouseKey(KeyCode key)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Expected I4, but got Unknown
		int num = (int)key - 323;
		if (num >= 0)
		{
			return num <= 6;
		}
		return false;
	}

	private static bool LegacyInputAvailable()
	{
		if (_legacyInputBroken)
		{
			return false;
		}
		try
		{
			Input.GetKey((KeyCode)97);
			return true;
		}
		catch (Exception ex)
		{
			_legacyInputBroken = true;
			LogHotkeyInputError(ex);
			return false;
		}
	}

	public static bool SaveShortcutDown()
	{
		return (KeyHeld(KeyCode.LeftControl) || KeyHeld(KeyCode.RightControl)) && KeyPressed(KeyCode.S);
	}

	public static bool UndoShortcutDown()
	{
		bool flag = KeyHeld(KeyCode.LeftControl) || KeyHeld(KeyCode.RightControl);
		bool flag2 = KeyHeld(KeyCode.LeftShift) || KeyHeld(KeyCode.RightShift);
		return flag && !flag2 && KeyPressed(KeyCode.Z);
	}

	public static bool RedoShortcutDown()
	{
		bool flag = KeyHeld(KeyCode.LeftControl) || KeyHeld(KeyCode.RightControl);
		bool flag2 = KeyHeld(KeyCode.LeftShift) || KeyHeld(KeyCode.RightShift);
		if (!flag)
		{
			return false;
		}
		if (flag2)
		{
			return KeyPressed(KeyCode.Z);
		}
		return KeyPressed(KeyCode.Y);
	}

	private static bool KeyHeld(KeyCode key)
	{
		// 旧版 Input 是这台机器的实际输入后端，必须优先；
		// Input System 在 legacy-only 模式下不会被驱动，wasPressedThisFrame/isPressed
		// 会停留在按下状态，导致热键每帧重复触发。
		if (!_legacyInputBroken)
		{
			try
			{
				return IsMouseKey(key) ? Input.GetMouseButton((int)key - 323) : Input.GetKey(key);
			}
			catch (Exception ex)
			{
				_legacyInputBroken = true;
				LogHotkeyInputError(ex);
			}
		}
		return InputSystemKeyHeld(key);
	}

	private static bool KeyPressed(KeyCode key)
	{
		if (!_legacyInputBroken)
		{
			try
			{
				return IsMouseKey(key) ? Input.GetMouseButtonDown((int)key - 323) : Input.GetKeyDown(key);
			}
			catch (Exception ex)
			{
				_legacyInputBroken = true;
				LogHotkeyInputError(ex);
			}
		}
		return InputSystemKeyPressed(key);
	}

	private static bool InputSystemKeyHeld(KeyCode key)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			ButtonControl val = InputSystemControl(key);
			return val != null && val.isPressed;
		}
		catch
		{
			return false;
		}
	}

	private static bool InputSystemKeyPressed(KeyCode key)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			ButtonControl val = InputSystemControl(key);
			return val != null && val.wasPressedThisFrame;
		}
		catch
		{
			return false;
		}
	}

	private static bool InputSystemAvailable()
	{
		try
		{
			return Keyboard.current != null;
		}
		catch
		{
			return false;
		}
	}

	private static ButtonControl InputSystemControl(KeyCode key)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Expected I4, but got Unknown
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		Keyboard current = Keyboard.current;
		if (current != null && TryMapKey(key, out var mapped))
		{
			return (ButtonControl)(object)current[mapped];
		}
		Mouse current2 = Mouse.current;
		if (current2 != null)
		{
			switch ((int)key - 323)
			{
			case 0:
				return current2.leftButton;
			case 1:
				return current2.rightButton;
			case 2:
				return current2.middleButton;
			case 3:
				return current2.backButton;
			case 4:
				return current2.forwardButton;
			}
		}
		return null;
	}

	private static bool TryMapKey(KeyCode key, out Key mapped)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Invalid comparison between Unknown and I4
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Invalid comparison between Unknown and I4
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Expected I4, but got Unknown
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		if (_mappedKeys.TryGetValue(key, out mapped))
		{
			return (int)mapped != 0;
		}
		string value;
		if ((int)key == 13)
		{
			value = "Enter";
		}
		else
		{
			value = (((int)key == 271) ? "NumpadEnter" : (((int)key - 305) switch
			{
				1 => "LeftCtrl", 
				0 => "RightCtrl", 
				5 => "LeftCommand", 
				4 => "RightCommand", 
				6 => "LeftWindows", 
				7 => "RightWindows", 
				8 => "AltGr", 
				_ => ((object)key/*cast due to constrained. prefix*/).ToString(), 
			}));
		}
		bool flag = Enum.TryParse<Key>(value, true, out mapped);
		if (!flag)
		{
			mapped = (Key)0;
		}
		_mappedKeys[key] = mapped;
		return flag;
	}

	private static bool ConfigHasSection(string path, string section)
	{
		try
		{
			if (!File.Exists(path))
			{
				return false;
			}
			string[] array = File.ReadAllLines(path);
			for (int i = 0; i < array.Length; i++)
			{
				string text = array[i].Trim();
				if (text.Length > 2 && text[0] == '[' && text[text.Length - 1] == ']' && text.Substring(1, text.Length - 2).Trim().Equals(section, StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
		}
		catch
		{
		}
		return false;
	}

	private static bool ConfigHasEntry(string path, string name)
	{
		try
		{
			if (!File.Exists(path))
			{
				return false;
			}
			string[] array = File.ReadAllLines(path);
			for (int i = 0; i < array.Length; i++)
			{
				string text = array[i].Trim();
				if (text.Length != 0 && text[0] != '#' && text[0] != '[')
				{
					int num = text.IndexOf('=');
					if (num > 0 && text.Substring(0, num).Trim().Equals(name, StringComparison.OrdinalIgnoreCase))
					{
						return true;
					}
				}
			}
		}
		catch
		{
		}
		return false;
	}

	private static Dictionary<string, string> ReadHotkeySection(string path)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		try
		{
			if (!File.Exists(path))
			{
				return dictionary;
			}
			bool flag = false;
			string[] array = File.ReadAllLines(path);
			for (int i = 0; i < array.Length; i++)
			{
				string text = array[i].Trim();
				if (text.Length == 0 || text[0] == '#')
				{
					continue;
				}
				if (text[0] == '[')
				{
					flag = text.Length > 2 && text[text.Length - 1] == ']' && text.Substring(1, text.Length - 2).Trim().Equals("Hotkeys", StringComparison.OrdinalIgnoreCase);
				}
				else if (flag)
				{
					int num = text.IndexOf('=');
					if (num > 0)
					{
						dictionary[text.Substring(0, num).Trim()] = text.Substring(num + 1).Trim();
					}
				}
			}
		}
		catch
		{
		}
		return dictionary;
	}

	private static void ApplyHotkey(Dictionary<string, string> values, string name, ConfigEntry<KeyCode> entry)
	{
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		if (values != null && entry != null && values.TryGetValue(name, out var value))
		{
			if (value.StartsWith("KeyCode.", StringComparison.OrdinalIgnoreCase))
			{
				value = value.Substring("KeyCode.".Length);
			}
			if (Enum.TryParse<KeyCode>(value, true, out KeyCode result))
			{
				entry.Value = result;
			}
		}
	}

	public static void ResetHotkeys()
	{
		CfgKeyModifier.Value = (KeyCode)0;
		CfgKeyFullscreen.Value = (KeyCode)279;
		CfgKeyToggle.Value = (KeyCode)278;
		CfgKeyGui.Value = (KeyCode)277;
		CfgKeyAddWaypointAtCenter.Value = (KeyCode)280;
		CfgKeyToggleNav.Value = (KeyCode)281;
		SaveHotkeys();
	}

	/// <summary>
	/// 显式保存并回读日志，便于确认快捷键真的写进 com.sp2.minimap.cfg。
	/// </summary>
	public static void SaveHotkeys()
	{
		try
		{
			Cfg.Save();
			Log.LogInfo((object)("[Key] saved: modifier=" + CfgKeyModifier.Value + " map=" + CfgKeyToggle.Value + " panel=" + CfgKeyGui.Value + " fullscreen=" + CfgKeyFullscreen.Value + " waypoint=" + CfgKeyAddWaypointAtCenter.Value + " ap=" + CfgKeyToggleNav.Value + " file=" + Cfg.ConfigFilePath));
		}
		catch (Exception ex)
		{
			Log.LogWarning((object)("[Key] save failed: " + ex));
		}
	}

	public static void CaptureHotkeyEvent(Event e)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Invalid comparison between Unknown and I4
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		if (e != null && (int)e.type == 4 && (int)e.keyCode != 0 && !KeyPressed(e.keyCode))
		{
			if (_pendingHotkeyFrame != Time.frameCount)
			{
				_pendingHotkeyFrame = Time.frameCount;
				_pendingHotkeys.Clear();
			}
			_pendingHotkeys.Add(new PendingHotkey
			{
				Key = e.keyCode,
				Alt = e.alt,
				Ctrl = e.control,
				Shift = e.shift,
				Cmd = e.command,
				Frame = Time.frameCount
			});
		}
	}

	private static void PrunePendingHotkeys()
	{
		for (int num = _pendingHotkeys.Count - 1; num >= 0; num--)
		{
			if (Time.frameCount - _pendingHotkeys[num].Frame > 3)
			{
				_pendingHotkeys.RemoveAt(num);
			}
		}
	}

	private static bool PendingHotkeyMatches(PendingHotkey pending, KeyCode modifier)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Expected I4, but got Unknown
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		if ((int)modifier == 0)
		{
			return true;
		}
		switch ((int)modifier - 303)
		{
		case 4:
		case 5:
			return pending.Alt;
		case 2:
		case 3:
			return pending.Ctrl;
		case 0:
		case 1:
			return pending.Shift;
		case 6:
		case 7:
		case 8:
		case 9:
			return pending.Cmd;
		default:
			try
			{
				return KeyHeld(modifier);
			}
			catch
			{
				return false;
			}
		}
	}

	private static bool ConsumePendingHotkey(KeyCode key, KeyCode modifier)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		PrunePendingHotkeys();
		for (int i = 0; i < _pendingHotkeys.Count; i++)
		{
			PendingHotkey pending = _pendingHotkeys[i];
			if (pending.Key == key && PendingHotkeyMatches(pending, modifier))
			{
				_pendingHotkeys.RemoveAt(i);
				return true;
			}
		}
		return false;
	}

	public static bool HotkeyDown(ConfigEntry<KeyCode> key)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		if (key == null || (int)key.Value == 0)
		{
			return false;
		}
		float now = Time.unscaledTime;
		if (_hotkeyLastFire.TryGetValue(key, out float last) && now - last < 0.25f)
		{
			return false;
		}
		KeyCode val = (KeyCode)((CfgKeyModifier != null) ? ((int)CfgKeyModifier.Value) : 0);
		if ((int)val != 0 && !IsModifierKey(val))
		{
			val = (KeyCode)0;
		}
		bool fired = false;
		try
		{
			if ((int)val != 0 && !KeyHeld(val))
			{
				if (ConsumePendingHotkey(key.Value, val))
				{
					LogHotkey(key, "GUI");
					fired = true;
				}
			}
			else if (KeyPressed(key.Value))
			{
				ConsumePendingHotkey(key.Value, (KeyCode)0);
				LogHotkey(key, "Input");
				fired = true;
			}
		}
		catch (Exception ex)
		{
			LogHotkeyInputError(ex);
		}
		if (!fired && ConsumePendingHotkey(key.Value, val))
		{
			LogHotkey(key, "GUI");
			fired = true;
		}
		if (fired)
		{
			_hotkeyLastFire[key] = now;
		}
		return fired;
	}

	private static void LogHotkey(ConfigEntry<KeyCode> key, string source)
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			Log.LogDebug((object)("[Key] " + ((ConfigEntryBase)key).Definition.Key + "=" + ((object)key.Value/*cast due to constrained. prefix*/).ToString() + " via " + source));
		}
		catch
		{
		}
	}

	private static void LogHotkeyInputError(Exception ex)
	{
		if (!_hotkeyErrorLogged)
		{
			_hotkeyErrorLogged = true;
			Log.LogWarning((object)("[Key] legacy Input unavailable; using Input System/GUI events: " + ex.GetType().Name + ": " + ex.Message));
		}
	}

	public static bool LocalPlayerIsPassenger()
	{
		try
		{
			if (!_passengerSeatsLookupDone)
			{
				_passengerSeatsLookupDone = true;
				Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
				for (int i = 0; i < assemblies.Length; i++)
				{
					_passengerSeatsType = assemblies[i].GetType("PassengerSeats.Passengers", throwOnError: false);
					if (_passengerSeatsType != null)
					{
						break;
					}
				}
				if (_passengerSeatsType != null)
				{
					_localPassengerProperty = _passengerSeatsType.GetProperty("LocalPassenger", BindingFlags.Static | BindingFlags.Public);
				}
			}
			return _localPassengerProperty?.GetValue(null) != null;
		}
		catch
		{
			return false;
		}
	}

	public static void ToggleFullscreen()
	{
		IsFullscreen = !IsFullscreen;
		PlacementMode = false;
		if (!IsFullscreen)
		{
			BlockGameInputUntil = Time.unscaledTime + 0.5f;
		}
		if (IsFullscreen)
		{
			GuiVisible = true;
			MinimapVisible = true;
			Minimized = false;
			if ((Object)(object)Renderer != (Object)null)
			{
				Renderer.SetVisible(visible: true);
			}
		}
		else if ((Object)(object)Renderer != (Object)null)
		{
			Renderer.MapPanOffset = Vector3.zero;
		}
	}

	public static void ToggleAutopilot()
	{
		NavEnabled = !NavEnabled;
		if (NavEnabled)
		{
			AttachAutopilot();
		}
		else
		{
			DetachAutopilot();
		}
		Log.LogInfo((object)("[AP] " + (NavEnabled ? "ON" : "OFF")));
	}

	/// <summary>ATC bridge / UI 使用的显式开关，内部复用 sk 的 Toggle 逻辑。</summary>
	public static void SetAutopilot(bool on)
	{
		if (on == NavEnabled)
		{
			return;
		}
		ToggleAutopilot();
	}

	private static string _craftKey = string.Empty;

	private static float _craftSaveAt;

	public static string ActiveCraftName => _craftKey;

	private static string CurrentCraftKey()
	{
		try
		{
			AircraftScript ac = GetLocalAircraftScript();
			if (ac != null && ac.Aircraft != null && !string.IsNullOrEmpty(ac.Aircraft.Name))
			{
				string s = ac.Aircraft.Name.Trim();
				char[] bad = new char[6] { '[', ']', '=', '\r', '\n', '\t' };
				for (int i = 0; i < bad.Length; i++)
				{
					s = s.Replace(bad[i], '_');
				}
				return (s.Length > 0) ? s : "default";
			}
		}
		catch
		{
		}
		return string.Empty;
	}

	/// <summary>
	/// 每架 craft 单独保存 AP 参数；切换 craft 时自动保存旧机、载入新机。
	/// </summary>
	public static void UpdateCraftPresets()
	{
		string key = CurrentCraftKey();
		if (key.Length == 0)
		{
			return;
		}
		if (key != _craftKey)
		{
			if (_craftKey.Length > 0)
			{
				SaveCraftPreset(_craftKey);
			}
			_craftKey = key;
			LoadOrSeedPreset(key);
		}
		if (Time.unscaledTime >= _craftSaveAt)
		{
			_craftSaveAt = Time.unscaledTime + 2f;
			SaveCraftPreset(_craftKey);
		}
	}

	public static void SaveActiveCraftPreset()
	{
		if (_craftKey.Length > 0)
		{
			SaveCraftPreset(_craftKey);
		}
	}

	private static string PresetSection(string key)
	{
		return "Craft." + key;
	}

	private static void SaveCraftPreset(string key)
	{
		string sec = PresetSection(key);
		Cfg.Bind<float>(sec, "MaxBankDeg", 35f).Value = CfgApMaxBank.Value;
		Cfg.Bind<float>(sec, "PitchUpMaxDeg", 30f).Value = CfgApPitchUpMax.Value;
		Cfg.Bind<float>(sec, "PitchDownMaxDeg", 15f).Value = CfgApPitchDownMax.Value;
		Cfg.Bind<bool>(sec, "LowManeuver", false).Value = CfgApLowManeuver.Value;
		Cfg.Bind<float>(sec, "LowPitchUpDeg", 15f).Value = CfgApLowPitchUp.Value;
		Cfg.Bind<float>(sec, "LowPitchDownDeg", 8f).Value = CfgApLowPitchDown.Value;
		Cfg.Bind<float>(sec, "HdgToBank", 3f).Value = CfgApHdgToBank.Value;
		Cfg.Bind<float>(sec, "AltToPitchGain", 0.35f).Value = CfgApAltToPitch.Value;
		Cfg.Bind<float>(sec, "VsDamp", 1f).Value = CfgApVsDamp.Value;
		Cfg.Bind<float>(sec, "VsGain", 1f).Value = CfgApVsGain.Value;
		Cfg.Bind<float>(sec, "RouteTrendGain", 0.6f).Value = CfgApRouteTrendGain.Value;
		Cfg.Bind<float>(sec, "RouteLeadSec", 8f).Value = CfgApRouteLeadSec.Value;
		Cfg.Bind<float>(sec, "AltTrendGain", 0.25f).Value = CfgApAltTrendGain.Value;
		Cfg.Bind<float>(sec, "RespGain", 1f).Value = CfgApRespGain.Value;
		Cfg.Bind<float>(sec, "RollKp", 0.023f).Value = CfgApRollKp.Value;
		Cfg.Bind<float>(sec, "RollKd", 0.01f).Value = CfgApRollKd.Value;
		Cfg.Bind<float>(sec, "PitchKp", 0.04f).Value = CfgApPitchKp.Value;
		Cfg.Bind<float>(sec, "PitchKd", 0.01f).Value = CfgApPitchKd.Value;
		Cfg.Bind<float>(sec, "SmoothTau", 0.12f).Value = CfgApSmooth.Value;
		Cfg.Bind<float>(sec, "PitchScale", 1f).Value = CfgApPitchScale.Value;
		Cfg.Bind<float>(sec, "RollScale", 1f).Value = CfgApRollScale.Value;
		Cfg.Bind<bool>(sec, "YawCoupling", true).Value = HdgYawCoupling;
	}

	private static void LoadOrSeedPreset(string key)
	{
		string sec = PresetSection(key);
		ConfigEntry<bool> initialized = Cfg.Bind<bool>(sec, "__initialized", false);
		if (!initialized.Value)
		{
			SaveCraftPreset(key);
			initialized.Value = true;
		}
		else
		{
			LoadCraftPreset(key);
		}
	}

	private static void LoadCraftPreset(string key)
	{
		string sec = PresetSection(key);
		CfgApMaxBank.Value = Cfg.Bind<float>(sec, "MaxBankDeg", 35f).Value;
		CfgApPitchUpMax.Value = Cfg.Bind<float>(sec, "PitchUpMaxDeg", 30f).Value;
		CfgApPitchDownMax.Value = Cfg.Bind<float>(sec, "PitchDownMaxDeg", 15f).Value;
		CfgApLowManeuver.Value = Cfg.Bind<bool>(sec, "LowManeuver", false).Value;
		CfgApLowPitchUp.Value = Cfg.Bind<float>(sec, "LowPitchUpDeg", 15f).Value;
		CfgApLowPitchDown.Value = Cfg.Bind<float>(sec, "LowPitchDownDeg", 8f).Value;
		CfgApHdgToBank.Value = Cfg.Bind<float>(sec, "HdgToBank", 3f).Value;
		CfgApAltToPitch.Value = Cfg.Bind<float>(sec, "AltToPitchGain", 0.35f).Value;
		CfgApVsDamp.Value = Cfg.Bind<float>(sec, "VsDamp", 1f).Value;
		CfgApVsGain.Value = Cfg.Bind<float>(sec, "VsGain", 1f).Value;
		CfgApRouteTrendGain.Value = Cfg.Bind<float>(sec, "RouteTrendGain", 0.6f).Value;
		CfgApRouteLeadSec.Value = Cfg.Bind<float>(sec, "RouteLeadSec", 8f).Value;
		CfgApAltTrendGain.Value = Cfg.Bind<float>(sec, "AltTrendGain", 0.25f).Value;
		CfgApRespGain.Value = Cfg.Bind<float>(sec, "RespGain", 1f).Value;
		CfgApRollKp.Value = Cfg.Bind<float>(sec, "RollKp", 0.023f).Value;
		CfgApRollKd.Value = Cfg.Bind<float>(sec, "RollKd", 0.01f).Value;
		CfgApPitchKp.Value = Cfg.Bind<float>(sec, "PitchKp", 0.04f).Value;
		CfgApPitchKd.Value = Cfg.Bind<float>(sec, "PitchKd", 0.01f).Value;
		CfgApSmooth.Value = Cfg.Bind<float>(sec, "SmoothTau", 0.12f).Value;
		CfgApPitchScale.Value = Cfg.Bind<float>(sec, "PitchScale", 1f).Value;
		CfgApRollScale.Value = Cfg.Bind<float>(sec, "RollScale", 1f).Value;
		HdgYawCoupling = Cfg.Bind<bool>(sec, "YawCoupling", true).Value;
	}

	public static AircraftScript GetLocalAircraftScript()
	{
		Component component = LocalAircraft;
		if ((Object)(object)component == (Object)null && (Object)(object)Renderer != (Object)null)
		{
			component = Renderer.GetLocalAircraft();
		}
		return component as AircraftScript;
	}

	public static AircraftControls GetLocalControls()
	{
		AircraftScript localAircraftScript = GetLocalAircraftScript();
		if ((Object)(object)localAircraftScript == (Object)null)
		{
			return null;
		}
		try
		{
			return localAircraftScript.Controls;
		}
		catch
		{
			return null;
		}
	}

	public static void SyncLoopOverrides()
	{
		try
		{
			AircraftControls controls = GetLocalControls();
			if (controls == null)
			{
				return;
			}
			GameInputs instance = GameInputs.Instance;
			if (instance == null)
			{
				return;
			}
			if (BlockGameMouse && !NavEnabled)
			{
				// 只有手动飞行时才归零；AP 开启时 AP 继续控制，避免鼠标停在面板上把 AP 轴压掉。
				controls.SetInputOverride(instance.Pitch, _zeroInput);
				controls.SetInputOverride(instance.Roll, _zeroInput);
				controls.SetInputOverride(instance.Yaw, _zeroInput);
				_lastOverrideMask = -1;
				return;
			}
			if (!NavEnabled)
			{
				controls.SetInputOverride(instance.Pitch, null);
				controls.SetInputOverride(instance.Roll, null);
				controls.SetInputOverride(instance.Yaw, null);
				return;
			}
			controls.SetInputOverride(instance.Pitch, (ArmedAlt || ArmedVs) ? _ovPitch : null);
			controls.SetInputOverride(instance.Roll, ArmedHdg ? _ovRoll : null);
			controls.SetInputOverride(instance.Yaw, (ArmedHdg && HdgYawCoupling) ? _ovYaw : null);
			controls.SetInputOverride(instance.Throttle, ArmedSpd ? _ovThrottle : null);
			controls.SetInputOverride(instance.DesignerPitch, _manualInput);
			int num = (ArmedHdg ? 1 : 0) | (ArmedAlt ? 2 : 0) | (ArmedSpd ? 4 : 0) | (ArmedVs ? 8 : 0);
			if (num != _lastOverrideMask)
			{
				_lastOverrideMask = num;
				Log.LogInfo((object)("[AP] control loops mask=" + num + "  (1=HDG 2=ALT 4=IAS 8=VS)"));
			}
		}
		catch
		{
		}
	}

	private static void AttachAutopilot()
	{
		try
		{
			float cmdThrottle = 0.5f;
			try
			{
				AircraftScript localAircraftScript = GetLocalAircraftScript();
				if ((Object)(object)localAircraftScript != (Object)null)
				{
					cmdThrottle = Mathf.Clamp01(localAircraftScript.Controls.Throttle);
				}
			}
			catch
			{
			}
			AircraftControls controls = GetLocalControls();
			GameInputs instance = GameInputs.Instance;
			if (controls == null || instance == null)
			{
				Log.LogError((object)"[AP] no local aircraft controls");
				NavEnabled = false;
				return;
			}
			if (!ArmedSpd)
			{
				CmdThrottle = cmdThrottle;
			}
			_lastOverrideMask = -1;
			SyncLoopOverrides();
			NavActive = true;
			Log.LogInfo((object)"[AP] takeover complete (SP2Minimapsk loop, direct overrides)");
		}
		catch (Exception ex)
		{
			Log.LogError((object)("[AP] Attach: " + ex));
			NavEnabled = false;
		}
	}

	public static void DetachAutopilot()
	{
		NavActive = false;
		CmdThrottle = -1f;
		CmdPitch = (CmdRoll = (CmdYaw = 0f));
		try
		{
			AircraftControls controls = GetLocalControls();
			GameInputs instance = GameInputs.Instance;
			if (controls != null && instance != null)
			{
				// 只撤销 AP 自己的四个轴，保留其它组件/其它模组的 override。
				controls.SetInputOverride(instance.Pitch, null);
				controls.SetInputOverride(instance.Roll, null);
				controls.SetInputOverride(instance.Yaw, null);
				controls.SetInputOverride(instance.Throttle, null);
				controls.SetInputOverride(instance.DesignerPitch, null);
			}
		}
		catch (Exception ex)
		{
			Log.LogWarning((object)("[AP] Detach: " + ex.Message));
		}
		Renderer?.ResetApState();
		Log.LogInfo((object)"[AP] manual control returned");
	}

	public static void SyncControlOverrides()
	{
		SyncLoopOverrides();
	}

	public static void ApplyMachHold()
	{
		MinimapRenderer renderer = Renderer;
		if (!((Object)(object)renderer == (Object)null))
		{
			float num = Mathf.Max(0f, renderer.GetAircraftPosition().y - renderer.GetFloatingOriginSeaLevelOrZero());
			float num2 = ((num > 11000f) ? 0.7519f : Mathf.Max(0.5f, 1f - 6.8755858E-06f * num));
			float num3 = 340.294f * Mathf.Sqrt(num2);
			float num4 = MachTarget * num3;
			float tAS = AircraftDataReflect.TAS;
			float iAS = AircraftDataReflect.IAS;
			float num5 = ((tAS > 1f) ? Mathf.Clamp(iAS / tAS, 0.15f, 1f) : Mathf.Sqrt(num2));
			CfgIasMode.Value = "FIXED";
			CfgFixedIAS.Value = Mathf.Clamp(num4 * num5, 10f, 400f);
		}
	}

	public static void SetMachTarget(float mach)
	{
		MachTarget = Mathf.Clamp(mach, 0.1f, 0.92f);
		ApplyMachHold();
	}

	static Plugin()
	{
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
	}
}
