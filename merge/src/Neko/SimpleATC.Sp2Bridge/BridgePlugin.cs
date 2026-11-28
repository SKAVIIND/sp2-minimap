using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using SP2Minimap;
using UnityEngine;

namespace SimpleATC.Sp2Bridge;

[BepInPlugin("simpleatc.sp2bridge", "SimpleATC SP2 Bridge", "0.3.0")]
public sealed class BridgePlugin : BaseUnityPlugin
{
	public const string Guid = "simpleatc.sp2bridge";

	private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;

	private ConfigEntry<string> _callsign;

	private ConfigEntry<int> _telemetryPort;

	private ConfigEntry<int> _lNavPort;

	private ConfigEntry<int> _mapPort;

	private ConfigEntry<float> _sendInterval;

	private ConfigEntry<bool> _dumpApi;

	private UdpClient _telemetry;

	private UdpClient _lNav;

	private MapLinkServer _mapLink;

	private MapCaptureService _mapCapture;

	private bool _clientAttached;

	private bool _savedMinimapVisible;

	private bool _savedGuiVisible;

	private bool _savedMinimized;

	private bool _savedKeepMapLive;

	private Type _aircraftType;

	private Object[] _cache = Array.Empty<Object>();

	private readonly Dictionary<string, PropertyInfo> _props = new Dictionary<string, PropertyInfo>(StringComparer.Ordinal);

	private float _sendTimer;

	private float _statusTimer;

	private float _rescanTimer;

	private bool _firstScan = true;

	private string _lastReport = "-";

	private void Awake()
	{
		_callsign = ((BaseUnityPlugin)this).Config.Bind<string>("Identity", "Callsign", "SP2-001", "Callsign announced to SimpleATC.");
		_telemetryPort = ((BaseUnityPlugin)this).Config.Bind<int>("Network", "TelemetryPort", 19446, "UDP port SimpleATC listens on.");
		_lNavPort = ((BaseUnityPlugin)this).Config.Bind<int>("Network", "LNavPort", 47830, "UDP port to receive LNAV targets on.");
		_mapPort = ((BaseUnityPlugin)this).Config.Bind<int>("Network", "MapLinkPort", 19447, "TCP port for the local map link.");
		_sendInterval = ((BaseUnityPlugin)this).Config.Bind<float>("Network", "SendInterval", 0.5f, "Seconds between telemetry packets.");
		_dumpApi = ((BaseUnityPlugin)this).Config.Bind<bool>("Diagnostics", "DumpApi", false, "Log every AircraftScript member on startup.");
		_aircraftType = FindType("Assets.Scripts.Craft.AircraftScript");
		base.Logger.LogInfo((object)("[SimpleATC] plugin loaded. AircraftScript = " + (_aircraftType?.FullName ?? "NOT FOUND")));
		try
		{
			_mapLink = new MapLinkServer(base.Logger, _mapPort.Value);
			_mapLink.Start();
			base.Logger.LogInfo((object)$"[SimpleATC] idle — waiting for client on 127.0.0.1:{_mapPort.Value}");
		}
		catch (Exception ex)
		{
			base.Logger.LogWarning((object)("[SimpleATC] map link setup failed: " + ex.Message));
			_mapLink = null;
		}
	}

	private void StartBridgeServices()
	{
		if (_mapLink == null)
		{
			return;
		}
		if (_mapCapture == null)
		{
			_mapCapture = new MapCaptureService(base.Logger, _mapLink);
		}
		if (_telemetry == null)
		{
			try
			{
				_telemetry = new UdpClient();
			}
			catch (Exception ex)
			{
				base.Logger.LogWarning((object)("[SimpleATC] telemetry setup failed: " + ex.Message));
				_telemetry = null;
			}
		}
		if (_lNav == null)
		{
			try
			{
				_lNav = new UdpClient(_lNavPort.Value);
				_lNav.BeginReceive(OnLNav, null);
			}
			catch (Exception ex2)
			{
				base.Logger.LogWarning((object)("[SimpleATC] LNAV setup failed: " + ex2.Message));
				_lNav = null;
			}
		}
		_firstScan = true;
		_rescanTimer = 0f;
		_sendTimer = 0f;
		_statusTimer = 0f;
		_cache = Array.Empty<Object>();
		if (_dumpApi.Value)
		{
			DumpApi();
		}
		base.Logger.LogInfo((object)"[SimpleATC] client attached — bridge services started");
	}

	private void StopBridgeServices()
	{
		_mapCapture?.Dispose();
		_mapCapture = null;
		try
		{
			_telemetry?.Close();
		}
		catch
		{
		}
		_telemetry = null;
		try
		{
			_lNav?.Close();
		}
		catch
		{
		}
		_lNav = null;
		_cache = Array.Empty<Object>();
		_firstScan = true;
	}

	private void Update()
	{
		SyncClientAttached();
		if (!_clientAttached)
		{
			return;
		}
		PumpMapLink();
		HandleClientHotkeys();
		_sendTimer += Time.unscaledDeltaTime;
		_statusTimer += Time.unscaledDeltaTime;
		_rescanTimer += Time.unscaledDeltaTime;
		if (_firstScan || _rescanTimer >= 5f)
		{
			_firstScan = false;
			_rescanTimer = 0f;
			Component localAircraft = Plugin.LocalAircraft;
			_cache = ((!((Object)(object)localAircraft != (Object)null)) ? FindAircraft() : new Object[1] { (Object)localAircraft });
		}
		if (_sendTimer < _sendInterval.Value || _telemetry == null)
		{
			return;
		}
		_sendTimer = 0f;
		string text = BuildJson();
		if (text != null)
		{
			try
			{
				byte[] bytes = Encoding.UTF8.GetBytes(text);
				_telemetry.Send(bytes, bytes.Length, "127.0.0.1", _telemetryPort.Value);
			}
			catch (Exception ex)
			{
				base.Logger.LogWarning((object)("[SimpleATC] send failed: " + ex.Message));
			}
			if (_statusTimer >= 5f)
			{
				_statusTimer = 0f;
				base.Logger.LogInfo((object)("[SimpleATC] " + _lastReport));
			}
		}
	}

	private void SyncClientAttached()
	{
		bool flag = _mapLink != null && _mapLink.Connected;
		if (flag == _clientAttached)
		{
			return;
		}
		_clientAttached = flag;
		if (flag)
		{
			StartBridgeServices();
			_savedMinimapVisible = Plugin.MinimapVisible;
			_savedGuiVisible = Plugin.GuiVisible;
			_savedMinimized = Plugin.Minimized;
			_savedKeepMapLive = Plugin.KeepMapLive;
			Plugin.KeepMapLive = true;
			Plugin.MinimapVisible = false;
			Plugin.GuiVisible = false;
			Plugin.Minimized = true;
			Plugin.ClientHudOwned = true;
			base.Logger.LogInfo((object)"[SimpleATC] client attached — in-game minimap handed over to the client");
			return;
		}
		StopBridgeServices();
		Plugin.ClientHudOwned = false;
		Plugin.ExternalInputBlock = false;
		Plugin.BlockGameInputUntil = 0f;
		if (Plugin.NavEnabled)
		{
			Plugin.SetAutopilot(on: false);
		}
		Plugin.KeepMapLive = _savedKeepMapLive;
		Plugin.MinimapVisible = _savedMinimapVisible;
		Plugin.GuiVisible = _savedGuiVisible;
		Plugin.Minimized = _savedMinimized;
		Plugin.IsFullscreen = false;
		base.Logger.LogInfo((object)"[SimpleATC] client detached — in-game minimap restored");
	}

	private void HandleClientHotkeys()
	{
		if (_clientAttached && _mapLink != null)
		{
			if (Plugin.HotkeyDown(Plugin.CfgKeyToggle))
			{
				_mapLink.SendClientCommand("overlay.toggle");
			}
			else if (Plugin.HotkeyDown(Plugin.CfgKeyFullscreen))
			{
				_mapLink.SendClientCommand("overlay.fullscreen");
			}
			else if (Plugin.HotkeyDown(Plugin.CfgKeyGui))
			{
				_mapLink.SendClientCommand("overlay.show");
			}
		}
	}

	private void LateUpdate()
	{
		if (_clientAttached)
		{
			Plugin.MinimapVisible = false;
			Plugin.GuiVisible = false;
		}
	}

	private void PumpMapLink()
	{
		if (_mapLink == null || _mapCapture == null)
		{
			return;
		}
		string command;
		while (_mapLink.TryDequeueCommand(out command))
		{
			try
			{
				_mapCapture.ApplyCommand(command);
			}
			catch (Exception ex)
			{
				base.Logger.LogWarning((object)("[SimpleATC] map command failed: " + ex.Message));
			}
		}
		_mapCapture.Update();
	}

	private void OnDestroy()
	{
		StopBridgeServices();
		_mapLink?.Stop();
		_mapLink = null;
	}

	private Object[] FindAircraft()
	{
		if ((object)_aircraftType == null)
		{
			return Array.Empty<Object>();
		}
		try
		{
			return Resources.FindObjectsOfTypeAll(_aircraftType);
		}
		catch
		{
			return Array.Empty<Object>();
		}
	}

	private Object PickPlayer()
	{
		Component localAircraft = Plugin.LocalAircraft;
		if ((Object)(object)localAircraft != (Object)null)
		{
			return (Object)(object)localAircraft;
		}
		if (_cache.Length == 0)
		{
			return null;
		}
		Object[] cache = _cache;
		bool flag = default;
		foreach (Object val in cache)
		{
			object obj = Read(val, "IsPrimaryLocalPlayer");
			int num;
			if (obj is bool)
			{
				flag = (bool)obj;
				num = 1;
			}
			else
			{
				num = 0;
			}
			if (((uint)num & (flag ? 1u : 0u)) != 0)
			{
				return val;
			}
		}
		cache = _cache;
		foreach (Object val2 in cache)
		{
			if (Read(val2, "Player") is Object)
			{
				return val2;
			}
		}
		return _cache[0];
	}

	private string BuildJson()
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Expected Obj, but got Unknown
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_0263: Unknown result type (might be due to invalid IL or missing references)
		//IL_0334: Unknown result type (might be due to invalid IL or missing references)
		//IL_0357: Unknown result type (might be due to invalid IL or missing references)
		//IL_0375: Unknown result type (might be due to invalid IL or missing references)
		//IL_0403: Unknown result type (might be due to invalid IL or missing references)
		Object val = PickPlayer();
		if (val == null)
		{
			_lastReport = "no aircraft found";
			return null;
		}
		try
		{
			Component val2 = (Component)val;
			Vector3 val3 = ToVector3(Read(val, "GlobalPosition")) ?? val2.transform.position;
			Vector3 val4 = ToVector3(Read(val, "Position")) ?? val2.transform.position;
			Vector3 val5 = ToVector3(Read(val, "Velocity")) ?? Vector3.zero;
			Vector3 value = ToVector3(Read(val, "WindVelocity")) ?? Vector3.zero;
			float num = ReadFloat(val, "Altitude", val3.y);
			float num2 = ReadFloat(val, "AltitudeAgl", 0f);
			float num3 = ReadFloat(val, "Heading", val2.transform.eulerAngles.y);
			float num4 = ReadFloat(val, "PitchAngle", 0f);
			float num5 = ReadFloat(val, "RollAngle", 0f);
			float num6 = Mathf.Sqrt(val5.x * val5.x + val5.z * val5.z);
			Vector3 value2 = val3 - val4;
			float value3 = ReadFloat(val, "Fuel", 0f);
			float value4 = ReadFloat(val, "FuelCapacity", 0f);
			object obj = Read(val, "CriticallyDamaged");
			bool flag = default;
			int num7;
			if (obj is bool)
			{
				flag = (bool)obj;
				num7 = 1;
			}
			else
			{
				num7 = 0;
			}
			bool flag2 = (byte)((uint)num7 & (flag ? 1u : 0u)) != 0;
			StringBuilder stringBuilder = new StringBuilder(512);
			stringBuilder.Append('{');
			stringBuilder.Append("\"schema\":1,");
			stringBuilder.Append("\"t\":" + Num(Time.realtimeSinceStartup) + ",");
			stringBuilder.Append("\"inLevel\":true,");
			stringBuilder.Append("\"paused\":" + ((Time.timeScale <= 0f) ? "true" : "false") + ",");
			stringBuilder.Append("\"map\":\"\",");
			stringBuilder.Append("\"level\":\"\",");
			stringBuilder.Append("\"pos\":" + Vec3(val4) + ",");
			stringBuilder.Append("\"alt\":" + Num(num) + ",");
			stringBuilder.Append("\"agl\":" + Num(num2) + ",");
			stringBuilder.Append("\"hdg\":" + Num(num3) + ",");
			stringBuilder.Append("\"pitch\":" + Num(num4) + ",");
			stringBuilder.Append("\"roll\":" + Num(num5) + ",");
			stringBuilder.Append("\"gs\":" + Num(num6) + ",");
			stringBuilder.Append("\"vs\":" + Num(val5.y) + ",");
			stringBuilder.Append("\"vel\":" + Vec3(val5) + ",");
			stringBuilder.Append("\"wind\":" + Vec3(value) + ",");
			stringBuilder.Append("\"rho\":1.0,");
			stringBuilder.Append("\"fuel\":" + Num(value3) + ",");
			stringBuilder.Append("\"fuelCap\":" + Num(value4) + ",");
			stringBuilder.Append("\"damaged\":" + (flag2 ? "true" : "false") + ",");
			stringBuilder.Append("\"origin\":" + Vec3(value2));
			stringBuilder.Append('}');
			_lastReport = string.Format(CultureInfo.InvariantCulture, "alt {0:0} m  agl {1:0} m  hdg {2:000}  gs {3:0.0} m/s  pitch {4:0.0}  roll {5:0.0}", num, num2, num3, num6, num4, num5);
			return stringBuilder.ToString();
		}
		catch (Exception ex)
		{
			_lastReport = "read failed: " + ex.Message;
			return null;
		}
	}

	private static string Vec3(Vector3 value)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		return "{\"x\":" + Num(value.x) + ",\"y\":" + Num(value.y) + ",\"z\":" + Num(value.z) + "}";
	}

	private static string Num(float value)
	{
		return value.ToString("0.####", CultureInfo.InvariantCulture);
	}

	private void OnLNav(IAsyncResult result)
	{
		try
		{
			IPEndPoint remoteEP = new IPEndPoint(IPAddress.Any, 0);
			byte[] array = _lNav.EndReceive(result, ref remoteEP);
			if (array.Length >= 12)
			{
				float num = BitConverter.ToSingle(array, 0);
				float num2 = BitConverter.ToSingle(array, 4);
				float num3 = BitConverter.ToSingle(array, 8);
				base.Logger.LogInfo((object)$"[SimpleATC] LNAV target lat {num:0.00000} lon {num2:0.00000} alt {num3:0}");
			}
			_lNav.BeginReceive(OnLNav, null);
		}
		catch (ObjectDisposedException)
		{
		}
		catch (Exception ex2)
		{
			base.Logger.LogWarning((object)("[SimpleATC] LNAV receive failed: " + ex2.Message));
		}
	}

	private object Read(object target, string name)
	{
		if (target == null || (object)_aircraftType == null)
		{
			return null;
		}
		if (!_props.TryGetValue(name, out var value))
		{
			value = _aircraftType.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy);
			_props[name] = value;
			if ((object)value == null)
			{
				base.Logger.LogWarning((object)("[SimpleATC] AircraftScript has no property '" + name + "'"));
				_props[name] = null;
				return null;
			}
		}
		return value?.GetValue(target);
	}

	private float ReadFloat(object target, string name, float fallback)
	{
		object obj = Read(target, name);
		if (!(obj is float result))
		{
			if (!(obj is double num))
			{
				if (obj is int num2)
				{
					return num2;
				}
				return fallback;
			}
			return (float)num;
		}
		return result;
	}

	private static Vector3? ToVector3(object value)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		if (!(value is Vector3))
		{
			return null;
		}
		return (Vector3)value;
	}

	private static Type FindType(string fullName)
	{
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		for (int i = 0; i < assemblies.Length; i++)
		{
			Type type = assemblies[i].GetType(fullName, throwOnError: false);
			if ((object)type != null)
			{
				return type;
			}
		}
		return null;
	}

	private void DumpApi()
	{
		if ((object)_aircraftType == null)
		{
			return;
		}
		base.Logger.LogInfo((object)("[SimpleATC] --- " + _aircraftType.FullName + " members ---"));
		foreach (MemberInfo item in from m in _aircraftType.GetMembers(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy).Where((MemberInfo m) =>
			{
				MemberTypes memberType = m.MemberType;
				return (memberType == MemberTypes.Field || memberType == MemberTypes.Property) ? true : false;
			})
			orderby m.Name
			select m)
		{
			base.Logger.LogInfo((object)$"[SimpleATC]   {item.MemberType} {item.Name}");
		}
		base.Logger.LogInfo((object)"[SimpleATC] --- end ---");
	}
}
