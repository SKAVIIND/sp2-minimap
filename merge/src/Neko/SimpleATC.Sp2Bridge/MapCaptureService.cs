using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Assets.Scripts;
using Assets.Scripts.Flight.AI;
using Assets.Scripts.Multiplayer;
using BepInEx.Logging;
using SP2Minimap;
using Unity.Collections;
using UnityEngine;

namespace SimpleATC.Sp2Bridge;

internal sealed class MapCaptureService : IDisposable
{
	private sealed class MapView
	{
		public int Id;

		public bool Enabled;

		public double CenterEast;

		public double CenterNorth;

		public float RangeMeters = 5000f;

		public float HeadingDegrees;

		public int Size = 512;

		public float Fps = 5f;

		public float NextFrame;

		public uint FrameId;

		public Camera Camera;

		public RenderTexture RenderTexture;

		public Texture2D Texture;

		public byte[] Pixels;

		public GameObject Root;
	}

	private readonly ManualLogSource _log;

	private readonly MapLinkServer _server;

	private readonly Dictionary<int, MapView> _views = new Dictionary<int, MapView>();

	private GameObject _root;

	private float _statusTimer;

	private float _metaTimer;

	private string _speedMode = "IAS";

	private double _machTarget = 0.78;

	private double _selectedAltitudeM = 1000.0;

	private double _iasTargetMps = 100.0;

	private bool _vsActive;

	private double _vsTargetFpm;

	public MapCaptureService(ManualLogSource log, MapLinkServer server)
	{
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Expected Obj, but got Unknown
		_log = log;
		_server = server;
		_root = new GameObject("SimpleATC Map Capture");
		Object.DontDestroyOnLoad((Object)(object)_root);
	}

	public void ApplyCommand(string json)
	{
		string text = FlatJson.String(json, "cmd");
		switch (text)
		{
		case "hello":
			SendStatus();
			break;
		case "ping":
			SendStatus();
			break;
		case "view":
			ApplyView(json);
			break;
		case "view.off":
		{
			double num = FlatJson.Number(json, "view", -1.0);
			if (num >= 0.0)
			{
				SetEnabled((int)num, enabled: false);
			}
			break;
		}
		case "role.claim":
		case "role.hello":
		case "role.stepdown":
		case "role.transfer":
		case "role.deputy":
		case "role.respond":
			Sp2RoleService.HandleCommand(json);
			break;
		case "map.off":
		{
			foreach (MapView value in _views.Values)
			{
				value.Enabled = false;
			}
			break;
		}
		case "input.block":
		{
			bool flag = FlatJson.Bool(json, "on", fallback: false);
			if (!flag)
			{
				Plugin.BlockGameInputUntil = Time.unscaledTime + 0.5f;
			}
			Plugin.ExternalInputBlock = flag;
			break;
		}
		case "wp.add":
			AddWaypoint(json);
			break;
		case "wp.move":
			MoveWaypoint(json);
			break;
		case "wp.del":
			DeleteWaypoint(json);
			break;
		case "wp.clear":
			Plugin.Renderer?.ClearWaypoints();
			break;
		case "wp.enable":
			SetWaypointEnabled(json);
			break;
		case "wp.up":
			MoveWaypointOrder(json, -1);
			break;
		case "wp.down":
			MoveWaypointOrder(json, 1);
			break;
		case "wp.alt":
			SetWaypointAltitude(json);
			break;
		case "wp.spd":
			SetWaypointSpeed(json);
			break;
		case "mcp.arm":
			ApplyMcpArm(json);
			break;
		case "mcp.yaw":
			Plugin.HdgYawCoupling = FlatJson.Bool(json, "on", fallback: true);
			Plugin.SyncControlOverrides();
			break;
		case "mcp.low":
			Plugin.CfgApLowManeuver.Value = FlatJson.Bool(json, "on", fallback: false);
			break;
		case "ap.toggle":
			Plugin.ToggleAutopilot();
			break;
		case "ap.on":
			Plugin.SetAutopilot(on: true);
			break;
		case "ap.off":
			Plugin.SetAutopilot(on: false);
			break;
		case "ap.hdg":
			Plugin.CfgFixedHD.Value = Mathf.Clamp((float)FlatJson.Number(json, "value", Plugin.CfgFixedHD.Value), 0f, 360f);
			Plugin.CfgHdMode.Value = "FIXED";
			Plugin.ArmedHdg = true;
			Plugin.SyncControlOverrides();
			break;
		case "ap.alt":
			_selectedAltitudeM = Mathf.Clamp((float)FlatJson.Number(json, "value", (float)_selectedAltitudeM), 0f, 20000f);
			_vsActive = false;
			Plugin.CfgAltMode.Value = "FIXED";
			Plugin.CfgFixedAlt.Value = (float)_selectedAltitudeM;
			Plugin.ArmedAlt = true;
			Plugin.SyncControlOverrides();
			break;
		case "ap.ias":
			_iasTargetMps = Mathf.Clamp((float)FlatJson.Number(json, "value", (float)_iasTargetMps), 10f, 400f);
			Plugin.CfgIasMode.Value = "FIXED";
			Plugin.CfgFixedIAS.Value = (float)_iasTargetMps;
			break;
		case "ap.speedMode":
			_speedMode = ((FlatJson.String(json, "mode").ToUpperInvariant() == "MACH") ? "MACH" : "IAS");
			Plugin.CfgIasMode.Value = "FIXED";
			if (_speedMode == "IAS")
			{
				Plugin.CfgFixedIAS.Value = (float)_iasTargetMps;
			}
			break;
		case "ap.mach":
			_machTarget = Mathf.Clamp((float)FlatJson.Number(json, "value", (float)_machTarget), 0.1f, 0.92f);
			Plugin.MachTarget = (float)_machTarget;
			Plugin.ArmedSpd = true;
			Plugin.SyncControlOverrides();
			break;
		case "ap.vs":
			_vsTargetFpm = Mathf.Clamp((float)FlatJson.Number(json, "value", (float)_vsTargetFpm), -6000f, 6000f);
			Plugin.CfgFixedVS.Value = (float)_vsTargetFpm;
			Plugin.ArmedVs = Math.Abs(_vsTargetFpm) > 0.5;
			Plugin.VsCaptured = false;
			if (Plugin.ArmedVs)
			{
				Plugin.ArmedVnav = false;
			}
			_vsActive = Plugin.ArmedVs;
			Plugin.SyncControlOverrides();
			break;
		case "ap.vsMode":
			Plugin.ArmedVs = FlatJson.Bool(json, "on", _vsActive);
			Plugin.VsCaptured = false;
			if (Plugin.ArmedVs)
			{
				Plugin.ArmedVnav = false;
			}
			_vsActive = Plugin.ArmedVs;
			Plugin.SyncControlOverrides();
			break;
		case "ap.mode":
			ApplyAutopilotMode(json);
			break;
		default:
			if (text.Length > 0)
			{
				_log.LogDebug((object)("[SimpleATC] map command ignored: " + text));
			}
			break;
		}
	}

	private static void ApplyMcpArm(string json)
	{
		string text = FlatJson.String(json, "channel").ToUpperInvariant();
		bool flag = FlatJson.Bool(json, "on", fallback: false);
		switch (text)
		{
		case "ALT":
			Plugin.ArmedAlt = flag;
			if (!flag)
			{
				Plugin.ArmedVnav = false;
			}
			break;
		case "VS":
			Plugin.ArmedVs = flag;
			Plugin.VsCaptured = false;
			if (flag)
			{
				Plugin.ArmedVnav = false;
			}
			break;
		case "SPD":
			Plugin.ArmedSpd = flag;
			break;
		case "HDG":
			Plugin.ArmedHdg = flag;
			if (!flag)
			{
				Plugin.ArmedLnav = false;
			}
			break;
		case "LNAV":
			Plugin.ArmedLnav = flag;
			break;
		case "VNAV":
			Plugin.ArmedVnav = flag;
			if (flag)
			{
				Plugin.ArmedVs = true;
				Plugin.ArmedAlt = true;
				Plugin.VsCaptured = false;
			}
			break;
		case "APPR":
			Plugin.ApprArmed = flag;
			break;
		}
		Plugin.SyncControlOverrides();
	}

	private static void ApplyAutopilotMode(string json)
	{
		string text = FlatJson.String(json, "channel").ToUpperInvariant();
		string value = ((FlatJson.String(json, "mode").ToUpperInvariant() == "FIXED") ? "FIXED" : "WAYPOINT");
		switch (text)
		{
		case "HDG":
			Plugin.CfgHdMode.Value = value;
			break;
		case "ALT":
			Plugin.CfgAltMode.Value = value;
			break;
		case "IAS":
			Plugin.CfgIasMode.Value = value;
			break;
		}
	}

	private void AddWaypoint(string json)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		MinimapRenderer renderer = Plugin.Renderer;
		if (renderer != null)
		{
			Vector3 floatingOriginOffset = renderer.GetFloatingOriginOffset();
			double num = FlatJson.Number(json, "e", 0.0);
			double num2 = FlatJson.Number(json, "n", 0.0);
			double num3 = FlatJson.Number(json, "alt", 0.0);
			double num4 = FlatJson.Number(json, "spd", 100.0);
			renderer.AddWaypoint(new Vector3((float)(num - (double)floatingOriginOffset.x), (float)num3, (float)(num2 - (double)floatingOriginOffset.z)), (float)num3, (float)num4);
		}
	}

	private void MoveWaypoint(string json)
	{
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		MinimapRenderer renderer = Plugin.Renderer;
		if (renderer != null)
		{
			int id = (int)FlatJson.Number(json, "id", -1.0);
			Waypoint waypoint = renderer.Waypoints.Find((Waypoint w) => w.Id == id);
			if (waypoint != null)
			{
				Vector3 floatingOriginOffset = renderer.GetFloatingOriginOffset();
				double num = FlatJson.Number(json, "e", 0.0);
				double num2 = FlatJson.Number(json, "n", 0.0);
				renderer.MoveWaypointTo(waypoint, new Vector3((float)(num - (double)floatingOriginOffset.x), waypoint.WorldPos.y, (float)(num2 - (double)floatingOriginOffset.z)), waypoint.Altitude);
			}
		}
	}

	private void DeleteWaypoint(string json)
	{
		MinimapRenderer renderer = Plugin.Renderer;
		if (renderer != null)
		{
			int id = (int)FlatJson.Number(json, "id", -1.0);
			Waypoint waypoint = renderer.Waypoints.Find((Waypoint w) => w.Id == id);
			if (waypoint != null)
			{
				renderer.RemoveWaypoint(waypoint);
			}
		}
	}

	private void MoveWaypointOrder(string json, int delta)
	{
		MinimapRenderer renderer = Plugin.Renderer;
		if (renderer != null)
		{
			int id = (int)FlatJson.Number(json, "id", -1.0);
			int num = renderer.Waypoints.FindIndex((Waypoint w) => w.Id == id);
			int num2 = num + delta;
			if (num >= 0 && num2 >= 0 && num2 < renderer.Waypoints.Count)
			{
				Waypoint value = renderer.Waypoints[num];
				renderer.Waypoints[num] = renderer.Waypoints[num2];
				renderer.Waypoints[num2] = value;
			}
		}
	}

	private void SetWaypointAltitude(string json)
	{
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		MinimapRenderer renderer = Plugin.Renderer;
		if (renderer != null)
		{
			int id = (int)FlatJson.Number(json, "id", -1.0);
			Waypoint waypoint = renderer.Waypoints.Find((Waypoint w) => w.Id == id);
			if (waypoint != null)
			{
				float keepAltitude = Mathf.Clamp((float)FlatJson.Number(json, "value", waypoint.Altitude), 0f, 20000f);
				renderer.MoveWaypointTo(waypoint, waypoint.WorldPos, keepAltitude);
			}
		}
	}

	private void SetWaypointSpeed(string json)
	{
		MinimapRenderer renderer = Plugin.Renderer;
		if (renderer != null)
		{
			int id = (int)FlatJson.Number(json, "id", -1.0);
			Waypoint waypoint = renderer.Waypoints.Find((Waypoint w) => w.Id == id);
			if (waypoint != null)
			{
				waypoint.Speed = Mathf.Clamp((float)FlatJson.Number(json, "value", waypoint.Speed), 10f, 400f);
			}
		}
	}

	private void SetWaypointEnabled(string json)
	{
		MinimapRenderer renderer = Plugin.Renderer;
		if (renderer != null)
		{
			int id = (int)FlatJson.Number(json, "id", -1.0);
			Waypoint waypoint = renderer.Waypoints.Find((Waypoint w) => w.Id == id);
			if (waypoint != null)
			{
				waypoint.Enabled = FlatJson.Bool(json, "on", fallback: true);
			}
		}
	}

	private void ApplyView(string json)
	{
		int id = (int)FlatJson.Number(json, "view", 0.0);
		MapView view = GetView(id);
		view.Enabled = FlatJson.Bool(json, "on", fallback: true);
		view.CenterEast = FlatJson.Number(json, "centerE", view.CenterEast);
		view.CenterNorth = FlatJson.Number(json, "centerN", view.CenterNorth);
		view.RangeMeters = Mathf.Clamp((float)FlatJson.Number(json, "rangeM", view.RangeMeters), 50f, 500000f);
		view.HeadingDegrees = (float)FlatJson.Number(json, "headingDeg", view.HeadingDegrees);
		view.Fps = Mathf.Clamp((float)FlatJson.Number(json, "fps", view.Fps), 1f, 5f);
		int num = Mathf.Clamp((int)FlatJson.Number(json, "size", view.Size), 128, 512);
		if (num != view.Size)
		{
			view.Size = num;
			Rebuild(view);
		}
		view.NextFrame = 0f;
	}

	private void SetEnabled(int id, bool enabled)
	{
		if (_views.TryGetValue(id, out var value))
		{
			value.Enabled = enabled;
		}
	}

	public void Update()
	{
		MinimapRenderer renderer = Plugin.Renderer;
		if (renderer == null)
		{
			return;
		}
		if (!_server.Connected)
		{
			foreach (MapView value in _views.Values)
			{
				value.Enabled = false;
			}
			return;
		}
		if (Plugin.NavEnabled)
		{
			ApplyMachHold(renderer);
		}
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		foreach (MapView value2 in _views.Values)
		{
			if (value2.Enabled && !(realtimeSinceStartup < value2.NextFrame))
			{
				value2.NextFrame = realtimeSinceStartup + 1f / Mathf.Max(1f, value2.Fps);
				try
				{
					Render(value2, renderer);
				}
				catch (Exception ex)
				{
					_log.LogWarning((object)$"[SimpleATC] map view {value2.Id} failed: {ex.Message}");
					value2.Enabled = false;
				}
			}
		}
		if (_server.Connected && realtimeSinceStartup >= _metaTimer)
		{
			_metaTimer = realtimeSinceStartup + 0.5f;
			SendMeta(renderer);
		}
		if (_server.Connected && realtimeSinceStartup >= _statusTimer)
		{
			_statusTimer = realtimeSinceStartup + 2f;
			SendStatus();
		}
	}

	private void ApplyMachHold(MinimapRenderer renderer)
	{
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		if (Plugin.NavEnabled && !(_speedMode != "MACH"))
		{
			float floatingOriginSeaLevelOrZero = renderer.GetFloatingOriginSeaLevelOrZero();
			float num = Mathf.Max(0f, renderer.GetAircraftPosition().y - floatingOriginSeaLevelOrZero);
			double num2 = SpeedOfSound(num);
			float num3 = (float)(_machTarget * num2);
			float tAS = AircraftDataReflect.TAS;
			float iAS = AircraftDataReflect.IAS;
			float num4 = ((tAS > 1f) ? Mathf.Clamp(iAS / tAS, 0.15f, 1f) : Mathf.Sqrt((float)IsaDensityRatio(num)));
			Plugin.CfgIasMode.Value = "FIXED";
			Plugin.CfgFixedIAS.Value = Mathf.Clamp(num3 * num4, 10f, 400f);
		}
	}

	private static double SpeedOfSound(double altitudeM)
	{
		double d = IsaTemperatureRatio(altitudeM);
		return 340.294 * Math.Sqrt(d);
	}

	private static double IsaTemperatureRatio(double altitudeM)
	{
		if (!(altitudeM > 11000.0))
		{
			return Math.Max(0.5, 1.0 - 6.8755856E-06 * altitudeM);
		}
		return 0.7519;
	}

	private static double IsaDensityRatio(double altitudeM)
	{
		double num = IsaTemperatureRatio(altitudeM);
		return Math.Pow(num, 5.25588) / num;
	}

	private void Render(MapView view, MinimapRenderer renderer)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ae: Unknown result type (might be due to invalid IL or missing references)
		EnsureBuilt(view);
		Vector3 floatingOriginOffset = renderer.GetFloatingOriginOffset();
		float floatingOriginSeaLevelOrZero = renderer.GetFloatingOriginSeaLevelOrZero();
		float num = Mathf.Max(50f, view.RangeMeters);
		float num2 = Mathf.Max(10000f, num * 2f);
		float num3 = floatingOriginSeaLevelOrZero + num2;
		float num4 = view.HeadingDegrees * ((float)Math.PI / 180f);
		Vector3 val = new Vector3(Mathf.Sin(num4), 0f, Mathf.Cos(num4));
		if (val.sqrMagnitude < 1E-06f)
		{
			val = Vector3.forward;
		}
		((Component)view.Camera).transform.position = new Vector3((float)(view.CenterEast - (double)floatingOriginOffset.x), num3, (float)(view.CenterNorth - (double)floatingOriginOffset.z));
		((Component)view.Camera).transform.rotation = Quaternion.LookRotation(Vector3.down, val);
		view.Camera.orthographicSize = num;
		view.Camera.nearClipPlane = 0.1f;
		view.Camera.farClipPlane = num2 + 0.5f;
		view.Camera.cullingMask = BuildMask(renderer);
		RenderTexture active = RenderTexture.active;
		try
		{
			view.Camera.targetTexture = view.RenderTexture;
			view.Camera.Render();
			RenderTexture.active = view.RenderTexture;
			view.Texture.ReadPixels(new Rect(0f, 0f, (float)view.Size, (float)view.Size), 0, 0);
			view.Texture.Apply(false, false);
		}
		finally
		{
			RenderTexture.active = active;
		}
		NativeArray<byte> rawTextureData = view.Texture.GetRawTextureData<byte>();
		if (view.Pixels == null || view.Pixels.Length != rawTextureData.Length)
		{
			view.Pixels = new byte[rawTextureData.Length];
		}
		NativeArray<byte>.Copy(rawTextureData, view.Pixels);
		view.FrameId++;
		_server.SendFrame(view.Id, view.FrameId, view.Size, view.Size, view.CenterEast, view.CenterNorth, view.RangeMeters, view.HeadingDegrees, "RGBA8", view.Pixels);
	}

	private int BuildMask(MinimapRenderer renderer)
	{
		if (Plugin.Cfg == null || !Plugin.CfgShowTerrain.Value)
		{
			return 0;
		}
		if (!Plugin.CfgUseAllLayers.Value)
		{
			return Plugin.CfgTerrainLayerMask.Value;
		}
		int num = -1;
		Component localAircraft = renderer.GetLocalAircraft();
		if ((Object)(object)localAircraft != (Object)null)
		{
			Transform[] componentsInChildren = localAircraft.GetComponentsInChildren<Transform>();
			foreach (Transform val in componentsInChildren)
			{
				num &= ~(1 << ((Component)val).gameObject.layer);
			}
		}
		string value = Plugin.CfgExcludeLayers.Value;
		if (!string.IsNullOrWhiteSpace(value))
		{
			string[] array = value.Split(',', StringSplitOptions.None);
			for (int i = 0; i < array.Length; i++)
			{
				if (int.TryParse(array[i].Trim(), out var result) && result >= 0 && result < 32)
				{
					num &= ~(1 << result);
				}
			}
		}
		return num;
	}

	private MapView GetView(int id)
	{
		if (_views.TryGetValue(id, out var value))
		{
			return value;
		}
		value = new MapView
		{
			Id = id
		};
		_views[id] = value;
		EnsureBuilt(value);
		return value;
	}

	private void EnsureBuilt(MapView view)
	{
		if (!((Object)(object)view.Camera != (Object)null) || !((Object)(object)view.RenderTexture != (Object)null) || !((Object)(object)view.Texture != (Object)null))
		{
			Rebuild(view);
		}
	}

	private void Rebuild(MapView view)
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Expected Obj, but got Unknown
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Expected Obj, but got Unknown
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Expected Obj, but got Unknown
		DestroyView(view);
		view.Size = Mathf.Clamp(view.Size, 128, 1024);
		GameObject val = new GameObject($"SimpleATC Map View {view.Id}");
		val.transform.SetParent(_root.transform, false);
		Camera val2 = val.AddComponent<Camera>();
		val2.orthographic = true;
		val2.orthographicSize = view.RangeMeters;
		val2.clearFlags = (CameraClearFlags)2;
		val2.backgroundColor = new Color(0.1f, 0.3f, 0.5f, 1f);
		val2.nearClipPlane = 0.1f;
		val2.farClipPlane = 30000f;
		val2.depth = -100f;
		val2.allowHDR = false;
		val2.allowMSAA = false;
		((Behaviour)val2).enabled = false;
		val2.cullingMask = -1;
		RenderTexture val3 = new RenderTexture(view.Size, view.Size, 24, (RenderTextureFormat)0)
		{
			name = $"SimpleATC Map RT {view.Id}"
		};
		val3.Create();
		Texture2D texture = new Texture2D(view.Size, view.Size, (TextureFormat)4, false)
		{
			name = $"SimpleATC Map Tex {view.Id}"
		};
		val2.targetTexture = val3;
		view.Root = val;
		view.Camera = val2;
		view.RenderTexture = val3;
		view.Texture = texture;
	}

	private void DestroyView(MapView view)
	{
		if ((Object)(object)view.Camera != (Object)null)
		{
			view.Camera.targetTexture = null;
		}
		if ((Object)(object)view.RenderTexture != (Object)null)
		{
			view.RenderTexture.Release();
			Object.Destroy((Object)(object)view.RenderTexture);
		}
		if ((Object)(object)view.Texture != (Object)null)
		{
			Object.Destroy((Object)(object)view.Texture);
		}
		if ((Object)(object)view.Root != (Object)null)
		{
			Object.Destroy((Object)(object)view.Root);
		}
		view.Camera = null;
		view.RenderTexture = null;
		view.Texture = null;
		view.Root = null;
	}

	private void SendStatus()
	{
		MinimapRenderer renderer = Plugin.Renderer;
		bool flag = (Object)(object)renderer != (Object)null;
		bool flag2 = flag && (Object)(object)renderer.GetLocalAircraft() != (Object)null;
		StringBuilder stringBuilder = new StringBuilder(256);
		stringBuilder.Append('{');
		stringBuilder.Append("\"plugin\":\"simpleatc.sp2link\",");
		stringBuilder.Append("\"minimap\":\"2.9.0\",");
		stringBuilder.Append("\"scene\":" + (flag ? "true" : "false") + ",");
		stringBuilder.Append("\"aircraft\":" + (flag2 ? "true" : "false") + ",");
		stringBuilder.Append("\"ap\":" + (Plugin.NavEnabled ? "true" : "false") + ",");
		stringBuilder.Append("\"views\":[");
		bool flag3 = true;
		foreach (MapView value in _views.Values)
		{
			if (value.Enabled)
			{
				if (!flag3)
				{
					stringBuilder.Append(',');
				}
				flag3 = false;
				stringBuilder.Append($"{{\"id\":{value.Id},\"size\":{value.Size},\"fps\":{Num(value.Fps)}}}");
			}
		}
		stringBuilder.Append("]}");
		_server.SendJson("status", stringBuilder.ToString());
	}

	private static bool LocalGearDown()
	{
		try
		{
			AiManagerScript instance = AiManagerScript.Instance;
			AiControlledAircraftScript val = (((Object)(object)instance != (Object)null) ? instance.PlayerAiScript : null);
			return (Object)(object)val == (Object)null || val.AiAircraftScript.Controls.LandingGearDown;
		}
		catch
		{
			return true;
		}
	}

	private void SendMeta(MinimapRenderer renderer)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_05cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_05e4: Unknown result type (might be due to invalid IL or missing references)
		Vector3 floatingOriginOffset = renderer.GetFloatingOriginOffset();
		float floatingOriginSeaLevelOrZero = renderer.GetFloatingOriginSeaLevelOrZero();
		Vector3 aircraftPosition = renderer.GetAircraftPosition();
		Waypoint activeWaypoint = renderer.GetActiveWaypoint();
		StringBuilder stringBuilder = new StringBuilder(1024);
		stringBuilder.Append('{');
		stringBuilder.Append("\"type\":\"meta\",");
		stringBuilder.Append("\"view\":0,");
		stringBuilder.Append("\"own\":{");
		stringBuilder.Append("\"e\":" + Num(aircraftPosition.x + floatingOriginOffset.x) + ",");
		stringBuilder.Append("\"n\":" + Num(aircraftPosition.z + floatingOriginOffset.z) + ",");
		stringBuilder.Append("\"alt\":" + Num(aircraftPosition.y - floatingOriginSeaLevelOrZero) + ",");
		stringBuilder.Append("\"hdg\":" + Num(renderer.CurrentHeading) + ",");
		stringBuilder.Append("\"gs\":" + Num((double)AircraftDataReflect.GS * 1.943844) + ",");
		stringBuilder.Append("\"gear\":" + (LocalGearDown() ? "true" : "false"));
		stringBuilder.Append("},");
		stringBuilder.Append("\"ap\":{\"on\":" + (Plugin.NavEnabled ? "true" : "false") + "," + $"\"activeId\":{activeWaypoint?.Id ?? 0}," + "\"hdg\":" + Num(Plugin.CfgFixedHD.Value) + ",\"alt\":" + Num(_selectedAltitudeM) + ",\"ias\":" + Num(_iasTargetMps) + ",\"mach\":" + Num(_machTarget) + ",\"speedMode\":\"" + _speedMode + "\",\"vs\":" + Num(Plugin.CfgFixedVS.Value) + ",\"vsActive\":" + (Plugin.ArmedVs ? "true" : "false") + ",\"armedAlt\":" + (Plugin.ArmedAlt ? "true" : "false") + ",\"armedVs\":" + (Plugin.ArmedVs ? "true" : "false") + ",\"armedSpd\":" + (Plugin.ArmedSpd ? "true" : "false") + ",\"armedHdg\":" + (Plugin.ArmedHdg ? "true" : "false") + ",\"lowManeuver\":" + (Plugin.CfgApLowManeuver.Value ? "true" : "false") + ",\"yawCoupling\":" + (Plugin.HdgYawCoupling ? "true" : "false") + ",\"armedLnav\":" + (Plugin.ArmedLnav ? "true" : "false") + ",\"armedVnav\":" + (Plugin.ArmedVnav ? "true" : "false") + ",\"appr\":" + (Plugin.ApprArmed ? "true" : "false") + ",\"apprAirport\":\"" + Escape(Plugin.ApprAirport) + "\",\"apprRunway\":\"" + Escape(Plugin.ApprRunway) + "\",\"hdgMode\":\"" + Plugin.CfgHdMode.Value + "\",\"altMode\":\"" + Plugin.CfgAltMode.Value + "\",\"iasMode\":\"" + Plugin.CfgIasMode.Value + "\",\"reason\":\"" + Escape(Plugin.LastApError) + "\"},");
		stringBuilder.Append("\"waypoints\":[");
		for (int i = 0; i < renderer.Waypoints.Count; i++)
		{
			Waypoint waypoint = renderer.Waypoints[i];
			if (waypoint != null)
			{
				if (i > 0)
				{
					stringBuilder.Append(',');
				}
				stringBuilder.Append('{');
				stringBuilder.Append($"\"id\":{waypoint.Id},");
				stringBuilder.Append("\"e\":" + Num(waypoint.GlobalPos.x) + ",");
				stringBuilder.Append("\"n\":" + Num(waypoint.GlobalPos.z) + ",");
				stringBuilder.Append("\"alt\":" + Num(waypoint.Altitude) + ",");
				stringBuilder.Append("\"spd\":" + Num(waypoint.Speed) + ",");
				stringBuilder.Append("\"enabled\":" + (waypoint.Enabled ? "true" : "false") + ",");
				stringBuilder.Append("\"label\":\"" + Escape(waypoint.Label) + "\",");
				stringBuilder.Append("\"distM\":" + Num(waypoint.DistanceM) + ",");
				stringBuilder.Append("\"bearingDeg\":" + Num(waypoint.BearingDeg));
				stringBuilder.Append('}');
			}
		}
		stringBuilder.Append("],\"traffic\":[");
		bool first = true;
		AppendTraffic(stringBuilder, renderer.AiEntries, floatingOriginOffset, "ai", ref first);
		AppendTraffic(stringBuilder, renderer.PlayerEntries, floatingOriginOffset, "player", ref first);
		stringBuilder.Append("],\"players\":[");
		AppendPlayers(stringBuilder);
		stringBuilder.Append("],\"roles\":");
		stringBuilder.Append(Sp2RoleService.BuildRolesJson());
		stringBuilder.Append('}');
		_server.SendJson("meta", stringBuilder.ToString());
	}

	private static void AppendPlayers(StringBuilder json)
	{
		try
		{
			Assets.Scripts.Game instance = Assets.Scripts.Game.Instance;
			NetworkGameManager val = ((instance != null) ? instance.NetworkGameManager : null);
			IReadOnlyList<NetworkPlayerScript> readOnlyList = (((Object)(object)val != (Object)null) ? val.Players : null);
			if (readOnlyList == null)
			{
				return;
			}
			bool flag = true;
			foreach (NetworkPlayerScript item in readOnlyList)
			{
				if (item != null)
				{
					if (!flag)
					{
						json.Append(',');
					}
					flag = false;
					json.Append('{');
					json.Append($"\"id\":{item.PlayerId},");
					json.Append("\"name\":\"" + Escape(item.Name ?? string.Empty) + "\",");
					json.Append($"\"steam\":{item.SteamId},");
					json.Append("\"server\":" + (item.IsServerPlayer ? "true" : "false") + ",");
					json.Append("\"local\":" + (item.IsLocal ? "true" : "false"));
					json.Append('}');
				}
			}
		}
		catch
		{
		}
	}

	private static void AppendTraffic(StringBuilder json, List<MinimapEntry> entries, Vector3 offset, string kind, ref bool first)
	{
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		if (entries == null)
		{
			return;
		}
		foreach (MinimapEntry entry in entries)
		{
			if (entry != null)
			{
				Vector3 val = (((Object)(object)entry.Transform != (Object)null) ? entry.Transform.position : entry.WorldPos);
				if (!first)
				{
					json.Append(',');
				}
				first = false;
				json.Append('{');
				json.Append("\"kind\":\"" + kind + "\",");
				json.Append("\"label\":\"" + Escape(entry.Label) + "\",");
				json.Append("\"e\":" + Num(val.x + offset.x) + ",");
				json.Append("\"n\":" + Num(val.z + offset.z) + ",");
				json.Append("\"alt\":" + Num(val.y + offset.y));
				json.Append('}');
			}
		}
	}

	private static string Escape(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return string.Empty;
		}
		return text.Replace("\\", "\\\\").Replace("\"", "\\\"");
	}

	private static string Num(float value)
	{
		return value.ToString("0.####", CultureInfo.InvariantCulture);
	}

	private static string Num(double value)
	{
		return value.ToString("0.####", CultureInfo.InvariantCulture);
	}

	public void Dispose()
	{
		foreach (MapView value in _views.Values)
		{
			DestroyView(value);
		}
		_views.Clear();
		if ((Object)(object)_root != (Object)null)
		{
			Object.Destroy((Object)(object)_root);
			_root = null;
		}
	}
}
