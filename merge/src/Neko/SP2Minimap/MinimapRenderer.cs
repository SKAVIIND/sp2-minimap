using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Assets.Scripts.Craft;
using Assets.Scripts.Craft.Parts;
using Assets.Scripts.Flight;
using Assets.Scripts.Flight.AI;
using HarmonyLib;
using UnityEngine;

namespace SP2Minimap;

public class MinimapRenderer : MonoBehaviour
{
	public Vector3 MapPanOffset = Vector3.zero;

	private Vector3 _freeCenter;

	private bool _lastFollow = true;

	public void SetMapFollow(bool follow)
	{
		if (!follow)
		{
			_freeCenter = CurrentCenter;
			MapPanOffset = Vector3.zero;
		}
		else
		{
			MapPanOffset = Vector3.zero;
		}
		_lastFollow = follow;
	}

	public void RecenterMap()
	{
		MapPanOffset = Vector3.zero;
		if (!_lastFollow)
		{
			_freeCenter = AircraftPosition;
		}
	}

	public float DebugHeadingErrDeg;

	public float DebugAltErrM;

	public float DebugTargetHD;

	public float DebugTargetAlt;

	public float DebugTargetIAS;

	public float DebugCurrentHD;

	public float DebugCurrentAlt;

	public float DebugCurrentIAS;

	public float DebugTargetSpeed;

	public float DebugCurrentSpeed;

	public float DebugSpeedErr;

	public float DebugTAS;

	public float DebugArrivalThresholdM;

	public float DebugIAS;

	public float DebugAOA;

	public float DebugGForce;

	public float DebugSeaLevelLocal;

	public float DebugCamY;

	public float DebugFarClip;

	public float DebugHorizDist;

	public float DebugDot;

	public float DebugRoll;

	public float DebugPitch;

	public string DebugActiveLabel = "";

	public bool DebugApAttached;

	public bool DebugApHasOverrides;

	public bool DebugApInvertRoll;

	public bool DebugApInvertPitch;

	public string DebugApStatus = "?";

	public readonly List<MinimapEntry> SpawnEntries = new List<MinimapEntry>();

	public readonly List<MinimapEntry> AirportEntries = new List<MinimapEntry>();

	public readonly List<MinimapEntry> TargetEntries = new List<MinimapEntry>();

	public readonly List<MinimapEntry> CustomEntries = new List<MinimapEntry>();

	public readonly List<MinimapEntry> AiEntries = new List<MinimapEntry>();

	public readonly List<MinimapEntry> PlayerEntries = new List<MinimapEntry>();

	public readonly List<Waypoint> Waypoints = new List<Waypoint>();

	private int _nextWaypointId = 1;

	private GameObject _camObj;

	private int _lastSize = -1;

	private float _rescanTimer = 0f;

	private Vector3 _lastFloatingOffset;

	private bool _apWasActive;

	private bool _iasWasOn = true;

	private float _throttleIntegral = 0f;

	private bool _hasPrev;

	private float _prevPitch;

	private float _prevBank;

	private float _pitchRateLp;

	private float _bankRateLp;

	private float _rollOut;

	private float _pitchOut;

	private bool _vyInit;

	private float _prevVy;

	private float _vyRateLp;

	private float _vsCmdFpm;

	private float _vsPitchIntegral;

	private float _vsCapturedAltM;

	private float _vsCapturedTargetFpm;

	private bool _lastVsActive;

	private int _orbitWaypointId = -1;

	private float _orbitStart;

	private float _orbitDir;

	private float _orbitSweep;

	private float _orbitLastHeading;

	private int _orbitExitedId = -1;

	private readonly RoutePath _routePath = new RoutePath();

	private readonly List<float> _wpProgress = new List<float>();

	private float _pathProgress;

	private float _pathIntegral;

	private bool _xteInit;

	private float _lastXte;

	private float _xteRateLp;

	private bool _altErrInit;

	private float _lastAltErr;

	private float _altErrRateLp;

	private bool _targetSigValid;

	private int _targetSigId = int.MinValue;

	private float _targetSigX;

	private float _targetSigZ;

	private float _targetSigAlt;

	private float _targetSigSpeed;

	private float _targetSigRadius;

	private bool _targetSigLanding;

	private float _apTargetLogAt;

	private float _pathLogAt;

	private float _vnavLogAt;

	private int _pathSignature;

	private bool _pathBuilt;

	private bool _routeBankValid;

	private float _routeBankCmd;

	private float _ffBankLp;

	private static MethodInfo _submitRenderRequest;

	private static Type _singleCameraRequestType;

	private static FieldInfo _singleRequestDestination;

	private static bool _renderRequestResolved;

	private static bool _renderRequestErrorLogged;

	private static MethodInfo _renderSingleCameraMethod;

	private static bool _renderSingleResolved;

	private bool _renderingSingle;

	private int _lastSingleFrame = -1;

	private int _submittedFrame = -1;

	private int _submitCount;

	private int _mapMode;

	private float _mapProbeAt;

	private bool _probeDone;

	private bool _probe2Done;

	private float _mapProbe2At;

	private float _mapDiagAt;

	private Light _mapSun;

	private GameObject _mapSunObj;

	private bool _mapLightingActive;

	private int _mapLightingFrame = -1;

	private bool _mapLightingLogged;

	private float _mapLightRefreshAt;

	private Light[] _mapDirLights;

	private readonly List<MapLightState> _mapLightStates = new List<MapLightState>();

	private UnityEngine.Rendering.AmbientMode _savedAmbientMode;

	private Color _savedAmbientLight;

	private Color _savedAmbientSky;

	private Color _savedAmbientEquator;

	private Color _savedAmbientGround;

	private float _savedAmbientIntensity;

	private bool _savedFog;

	private Color _savedFogColor;

	private FogMode _savedFogMode;

	private float _savedFogDensity;

	private float _savedFogStart;

	private float _savedFogEnd;

	private Light _savedSun;

	private sealed class MapLightState
	{
		public Light light;

		public float intensity;
	}

	private float _apLogAt;

	private float _routeLogAt;

	private static Vector3 _lastSetTarget = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);

	private static bool _typesResolved;

	private static Type _tFlightScene;

	private static Type _tGameWorld;

	private static Type _tAircraft;

	private static PropertyInfo _pFlightSceneInstance;

	private static PropertyInfo _pFlightSceneLocalPlayer;

	private static PropertyInfo _pFlightSceneStartLocationMgr;

	private static PropertyInfo _pFlightSceneTargetRegistry;

	private static PropertyInfo _pGameWorldInstance;

	private static PropertyInfo _pGameWorldFloatingOriginOffset;

	private static PropertyInfo _pGameWorldSeaLevel;

	private static PropertyInfo _pGameWorldFloatingOriginSeaLevel;

	private static FieldInfo _fPlayerAircraft;

	private static PropertyInfo _pPlayerAircraft;

	private static FieldInfo _fAcWorldBodies;

	private static PropertyInfo _pRbLinearVelocity;

	private static PropertyInfo _pRbVelocity;

	public Camera Cam { get; private set; }

	public RenderTexture Tex { get; private set; }

	public Vector3 CurrentCenter
	{
		[CompilerGenerated]
		get
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return field;
		}
		[CompilerGenerated]
		private set
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			field = value;
		}
	}

	public float CurrentHeading { get; private set; }

	public Vector3 AircraftPosition
	{
		[CompilerGenerated]
		get
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return field;
		}
		[CompilerGenerated]
		private set
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			field = value;
		}
	}

	public Component DebugLocalAircraft => GetLocalAircraft();

	public static Vector3 GetRigidbodyVelocity(Rigidbody rb)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)rb == (Object)null)
		{
			return Vector3.zero;
		}
		try
		{
			if (_pRbLinearVelocity == null)
			{
				_pRbLinearVelocity = typeof(Rigidbody).GetProperty("linearVelocity", BindingFlags.Instance | BindingFlags.Public);
				_pRbVelocity = typeof(Rigidbody).GetProperty("velocity", BindingFlags.Instance | BindingFlags.Public);
			}
			if (_pRbLinearVelocity != null)
			{
				return (Vector3)_pRbLinearVelocity.GetValue(rb);
			}
			if (_pRbVelocity != null)
			{
				return (Vector3)_pRbVelocity.GetValue(rb);
			}
		}
		catch
		{
		}
		return Vector3.zero;
	}

	private void OnEnable()
	{
		UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
		UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
	}

	private void OnDisable()
	{
		UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
		UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
		if (_mapLightingActive)
		{
			RestoreMapLighting();
		}
	}

	private void OnBeginCameraRendering(UnityEngine.Rendering.ScriptableRenderContext context, Camera camera)
	{
		if ((Object)(object)camera == (Object)(object)Cam)
		{
			ApplyMapLighting();
		}
		if (_mapMode != 2 || _renderingSingle)
		{
			return;
		}
		if ((Object)(object)Cam == (Object)null || (Object)(object)Tex == (Object)null)
		{
			return;
		}
		if ((Object)(object)camera == (Object)(object)Cam || _lastSingleFrame == Time.frameCount)
		{
			return;
		}
		_lastSingleFrame = Time.frameCount;
		if (!_renderSingleResolved)
		{
			_renderSingleResolved = true;
			try
			{
				Type type = AccessTools.TypeByName("UnityEngine.Rendering.Universal.UniversalRenderPipeline");
				_renderSingleCameraMethod = type?.GetMethod("RenderSingleCamera", BindingFlags.Public | BindingFlags.Static, null, new Type[2]
				{
					typeof(UnityEngine.Rendering.ScriptableRenderContext),
					typeof(Camera)
				}, null);
				Plugin.Log.LogInfo((object)("[Map] RenderSingleCamera=" + ((_renderSingleCameraMethod != null) ? "ok" : "missing")));
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning((object)("[Map] resolve RenderSingleCamera failed: " + ex));
			}
		}
		if (_renderSingleCameraMethod == null)
		{
			return;
		}
		_renderingSingle = true;
		try
		{
			_renderSingleCameraMethod.Invoke(null, new object[2] { context, Cam });
		}
		catch (Exception ex2)
		{
			if (!_renderRequestErrorLogged)
			{
				_renderRequestErrorLogged = true;
				Plugin.Log.LogWarning((object)("[Map] RenderSingleCamera: " + ex2));
			}
		}
		finally
		{
			_renderingSingle = false;
		}
	}

	private void OnEndCameraRendering(UnityEngine.Rendering.ScriptableRenderContext context, Camera camera)
	{
		if ((Object)(object)camera == (Object)(object)Cam && _mapLightingActive)
		{
			RestoreMapLighting();
		}
	}

	private void EnsureMapSun()
	{
		if ((Object)(object)_mapSun != (Object)null && (Object)(object)_mapSunObj != (Object)null)
		{
			return;
		}
		_mapSunObj = new GameObject("MinimapSun");
		_mapSunObj.hideFlags = HideFlags.HideAndDontSave;
		Object.DontDestroyOnLoad((Object)_mapSunObj);
		_mapSun = _mapSunObj.AddComponent<Light>();
		_mapSun.type = LightType.Directional;
		_mapSun.color = Color.white;
		_mapSun.intensity = 0f;
		_mapSun.shadows = LightShadows.None;
		((Behaviour)_mapSun).enabled = false;
	}

	private void ApplyMapLighting()
	{
		if (_mapLightingActive)
		{
			return;
		}
		EnsureMapSun();
		_mapLightingActive = true;
		_mapLightingFrame = Time.frameCount;
		_savedAmbientMode = RenderSettings.ambientMode;
		_savedAmbientLight = RenderSettings.ambientLight;
		_savedAmbientSky = RenderSettings.ambientSkyColor;
		_savedAmbientEquator = RenderSettings.ambientEquatorColor;
		_savedAmbientGround = RenderSettings.ambientGroundColor;
		_savedAmbientIntensity = RenderSettings.ambientIntensity;
		_savedFog = RenderSettings.fog;
		_savedFogColor = RenderSettings.fogColor;
		_savedFogMode = RenderSettings.fogMode;
		_savedFogDensity = RenderSettings.fogDensity;
		_savedFogStart = RenderSettings.fogStartDistance;
		_savedFogEnd = RenderSettings.fogEndDistance;
		_savedSun = RenderSettings.sun;
		if (Time.unscaledTime >= _mapLightRefreshAt || _mapDirLights == null)
		{
			_mapLightRefreshAt = Time.unscaledTime + 2f;
			_mapDirLights = Object.FindObjectsByType<Light>((FindObjectsSortMode)0);
		}
		_mapLightStates.Clear();
		if (_mapDirLights != null)
		{
			foreach (Light light in _mapDirLights)
			{
				if ((Object)(object)light == (Object)null || !((Behaviour)light).enabled || light.type != LightType.Directional)
				{
					continue;
				}
				MapLightState mapLightState = new MapLightState();
				mapLightState.light = light;
				mapLightState.intensity = light.intensity;
				_mapLightStates.Add(mapLightState);
				light.intensity = 0f;
			}
		}
		RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
		RenderSettings.ambientLight = new Color(0.33f, 0.35f, 0.37f, 1f);
		RenderSettings.ambientSkyColor = new Color(0.33f, 0.35f, 0.37f, 1f);
		RenderSettings.ambientEquatorColor = new Color(0.33f, 0.35f, 0.37f, 1f);
		RenderSettings.ambientGroundColor = new Color(0.33f, 0.35f, 0.37f, 1f);
		RenderSettings.ambientIntensity = 1f;
		RenderSettings.fog = false;
		RenderSettings.sun = _mapSun;
		Vector3 a = Cam.transform.right;
		Vector3 b = Cam.transform.up;
		Vector3 forward = (a * 0.45f - b * 0.65f + Vector3.down * 0.62f).normalized;
		_mapSun.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
		_mapSun.color = Color.white;
		_mapSun.intensity = 1.05f;
		((Behaviour)_mapSun).enabled = true;
		if (!_mapLightingLogged)
		{
			_mapLightingLogged = true;
			Plugin.Log.LogInfo((object)("[Map] lighting override: fixed sun + flat ambient (dirLights=" + _mapLightStates.Count + ")"));
		}
	}

	private void RestoreMapLighting()
	{
		if (!_mapLightingActive)
		{
			return;
		}
		_mapLightingActive = false;
		foreach (MapLightState mapLightState in _mapLightStates)
		{
			if ((Object)(object)mapLightState.light != (Object)null)
			{
				mapLightState.light.intensity = mapLightState.intensity;
			}
		}
		_mapLightStates.Clear();
		if ((Object)(object)_mapSun != (Object)null)
		{
			((Behaviour)_mapSun).enabled = false;
		}
		RenderSettings.ambientMode = _savedAmbientMode;
		RenderSettings.ambientLight = _savedAmbientLight;
		RenderSettings.ambientSkyColor = _savedAmbientSky;
		RenderSettings.ambientEquatorColor = _savedAmbientEquator;
		RenderSettings.ambientGroundColor = _savedAmbientGround;
		RenderSettings.ambientIntensity = _savedAmbientIntensity;
		RenderSettings.fog = _savedFog;
		RenderSettings.fogColor = _savedFogColor;
		RenderSettings.fogMode = _savedFogMode;
		RenderSettings.fogDensity = _savedFogDensity;
		RenderSettings.fogStartDistance = _savedFogStart;
		RenderSettings.fogEndDistance = _savedFogEnd;
		RenderSettings.sun = _savedSun;
	}

	private void Start()
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected Obj, but got Unknown
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		_camObj = new GameObject("MinimapCam");
		_camObj.transform.SetParent(((Component)this).transform, false);
		Cam = _camObj.AddComponent<Camera>();
		Cam.orthographic = true;
		Cam.orthographicSize = Plugin.CfgRangeM.Value;
		Cam.clearFlags = (CameraClearFlags)2;
		Cam.backgroundColor = Plugin.SeaColorDefault;
		Cam.nearClipPlane = 0.1f;
		Cam.farClipPlane = 30000f;
		Cam.depth = -100f;
		Cam.allowHDR = false;
		Cam.allowMSAA = false;
		Cam.cullingMask = -1;
		((Behaviour)Cam).enabled = false;
		_lastFloatingOffset = GetFloatingOriginOffset();
		ResolveTypes();
		Rescan();
		EnsureMapSun();
		Plugin.Log.LogInfo((object)"[Map] camera created");
	}

	public void SetVisible(bool visible)
	{
		if ((Object)(object)_camObj != (Object)null && !Plugin.KeepMapLive)
		{
			_camObj.SetActive(visible);
		}
	}

	public void ResetApState()
	{
		_apWasActive = false;
		_hasPrev = false;
		_rollOut = 0f;
		_pitchOut = 0f;
		_throttleIntegral = 0f;
		_vyInit = false;
		_vyRateLp = 0f;
		_vsCmdFpm = 0f;
		_vsPitchIntegral = 0f;
		_vsCapturedAltM = 0f;
		_vsCapturedTargetFpm = 0f;
		_lastVsActive = false;
		Plugin.VsCaptured = false;
		TargetEditActive = false;
		_xteInit = false;
		_lastXte = 0f;
		_xteRateLp = 0f;
		_altErrInit = false;
		_lastAltErr = 0f;
		_altErrRateLp = 0f;
	}

	public bool TargetEditActive { get; private set; }

	public void BeginTargetEdit(string reason)
	{
		ResetTargetState(reason);
		TargetEditActive = true;
	}

	public void EndTargetEdit()
	{
		TargetEditActive = false;
	}

	private void ResetTargetState(string reason)
	{
		Plugin.VsCaptured = false;
		_vsCapturedAltM = 0f;
		_vsCapturedTargetFpm = 0f;
		_vsCmdFpm = 0f;
		_vsPitchIntegral = 0f;
		_lastVsActive = false;
		_vyInit = false;
		_vyRateLp = 0f;
		_throttleIntegral = 0f;
		_pathIntegral = 0f;
		_ffBankLp = 0f;
		_xteInit = false;
		_lastXte = 0f;
		_xteRateLp = 0f;
		_altErrInit = false;
		_lastAltErr = 0f;
		_altErrRateLp = 0f;
		_routeBankValid = false;
		_routeBankCmd = 0f;
		_orbitWaypointId = -1;
		_orbitExitedId = -1;
		_lastSetTarget = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
		Plugin.ApVsTarget = float.NaN;
		Plugin.SyncControlOverrides();
		if (Time.unscaledTime >= _apTargetLogAt)
		{
			_apTargetLogAt = Time.unscaledTime + 1f;
			Plugin.Log.LogInfo((object)("[AP] target state reset: " + reason));
		}
	}

	private void TrackTargetChange(Waypoint wp)
	{
		if (wp == null)
		{
			if (_targetSigValid)
			{
				ResetTargetState("no active waypoint");
			}
			_targetSigValid = false;
			_targetSigId = int.MinValue;
			return;
		}
		bool changed = !_targetSigValid
			|| _targetSigId != wp.Id
			|| Mathf.Abs(wp.Altitude - _targetSigAlt) > 0.5f
			|| Mathf.Abs(wp.Speed - _targetSigSpeed) > 0.5f
			|| Mathf.Abs(wp.TurnRadiusM - _targetSigRadius) > 1f
			|| wp.IsLanding != _targetSigLanding
			|| new Vector2(wp.GlobalPos.x - _targetSigX, wp.GlobalPos.z - _targetSigZ).sqrMagnitude > 4f;
		if (changed && !TargetEditActive)
		{
			ResetTargetState("target " + (string.IsNullOrEmpty(wp.Label) ? ("WP" + wp.Id) : wp.Label));
		}
		_targetSigValid = true;
		_targetSigId = wp.Id;
		_targetSigX = wp.GlobalPos.x;
		_targetSigZ = wp.GlobalPos.z;
		_targetSigAlt = wp.Altitude;
		_targetSigSpeed = wp.Speed;
		_targetSigRadius = wp.TurnRadiusM;
		_targetSigLanding = wp.IsLanding;
	}

	private int DesiredRTSize()
	{
		if (Plugin.IsFullscreen)
		{
			return Mathf.Clamp(Mathf.Min(Screen.width, Screen.height) - (int)(Plugin.CfgFullscreenMargin.Value * 2f), 256, 2048);
		}
		return Mathf.Max(64, (int)Plugin.CfgSizePx.Value);
	}

	private void LateUpdate()
	{
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0173: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0211: Unknown result type (might be due to invalid IL or missing references)
		//IL_0216: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0223: Unknown result type (might be due to invalid IL or missing references)
		//IL_0228: Unknown result type (might be due to invalid IL or missing references)
		//IL_022a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0207: Unknown result type (might be due to invalid IL or missing references)
		//IL_020c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		if (_mapLightingActive && _mapLightingFrame != Time.frameCount)
		{
			RestoreMapLighting();
		}
		if ((Object)(object)_mapSun == (Object)null)
		{
			EnsureMapSun();
		}
		if ((Object)(object)Cam == (Object)null || (!Plugin.MinimapVisible && !Plugin.KeepMapLive))
		{
			return;
		}
		AircraftDataReflect.Bind(GetLocalAircraft());
		int num = DesiredRTSize();
		if (num != _lastSize)
		{
			RebuildRT(num);
		}
		Vector3 floatingOriginOffset = GetFloatingOriginOffset();
		Vector3 val = floatingOriginOffset - _lastFloatingOffset;
		if (val.sqrMagnitude > 0.5f)
		{
			foreach (Waypoint waypoint in Waypoints)
			{
				waypoint.WorldPos = waypoint.GlobalPos - floatingOriginOffset;
			}
			_lastFloatingOffset = floatingOriginOffset;
		}
		AircraftPosition = GetAircraftPosition();
		RefreshPermanentRefs();
		bool follow = !Plugin.IsFullscreen || Plugin.CfgFullscreenFollow.Value;
		if (follow != _lastFollow)
		{
			if (!follow)
			{
				_freeCenter = AircraftPosition + MapPanOffset;
				MapPanOffset = Vector3.zero;
			}
			else
			{
				MapPanOffset = Vector3.zero;
			}
			_lastFollow = follow;
		}
		if (!Plugin.IsFullscreen)
		{
			MapPanOffset = Vector3.zero;
		}
		if (follow)
		{
			CurrentCenter = AircraftPosition + MapPanOffset;
		}
		else
		{
			if (val.sqrMagnitude > 0.5f)
			{
				_freeCenter -= val;
			}
			CurrentCenter = _freeCenter + MapPanOffset;
		}
		CurrentHeading = GetAircraftHeading();
		float num2 = (DebugSeaLevelLocal = GetFloatingOriginSeaLevelOrZero());
		float num3 = Mathf.Max(10000f, Plugin.CfgRangeM.Value * 2f);
		float num4 = num2 + num3;
		// 相机在海平面以 num3 的高度向下看；把远裁剪面放在海平面，
		// 海平面以下的地形会被裁掉，露出海水底色。
		float num5 = num3 + 0.25f;
		float nearClip = Mathf.Max(0.1f, num3 - 20000f);
		DebugCamY = num4;
		DebugFarClip = num5;
		Cam.backgroundColor = Plugin.SeaColorDefault;
		Cam.clearFlags = (CameraClearFlags)2;
		Cam.nearClipPlane = nearClip;
		Cam.orthographic = true;
		((Component)Cam).transform.position = new Vector3(CurrentCenter.x, num4, CurrentCenter.z);
		Cam.farClipPlane = num5;
		Vector3 val2;
		if (Plugin.CfgRotateWithHeading.Value)
		{
			float num6 = CurrentHeading * ((float)Math.PI / 180f);
			val2 = new Vector3(Mathf.Sin(num6), 0f, Mathf.Cos(num6));
			if (val2.sqrMagnitude < 1E-06f)
			{
				val2 = Vector3.forward;
			}
		}
		else
		{
			val2 = Vector3.forward;
		}
		((Component)Cam).transform.rotation = Quaternion.LookRotation(Vector3.down, val2);
		Cam.orthographicSize = Plugin.CfgRangeM.Value;
		int num7 = 0;
		if (Plugin.CfgShowTerrain.Value)
		{
			if (Plugin.CfgUseAllLayers.Value)
			{
				num7 = -1;
				Component localAircraft = GetLocalAircraft();
				if ((Object)(object)localAircraft != (Object)null)
				{
					Transform[] componentsInChildren = localAircraft.GetComponentsInChildren<Transform>();
					foreach (Transform val3 in componentsInChildren)
					{
						num7 &= ~(1 << ((Component)val3).gameObject.layer);
					}
				}
				int[] array = ParseLayers(Plugin.CfgExcludeLayers.Value);
				foreach (int num8 in array)
				{
					if (num8 >= 0 && num8 < 32)
					{
						num7 &= ~(1 << num8);
					}
				}
			}
			else
			{
				num7 = Plugin.CfgTerrainLayerMask.Value;
			}
		}
		if (Plugin.CfgShowTerrain.Value)
		{
			// 确保配置的地形层始终可见（飞机子物体可能恰好也在该层）。
			num7 |= Plugin.CfgTerrainLayerMask.Value;
		}
		Cam.cullingMask = num7;
		_rescanTimer -= Time.unscaledDeltaTime;
		if (_rescanTimer <= 0f)
		{
			_rescanTimer = 2f;
			Rescan();
		}
		UpdateWaypointDistances();
		Plugin.LocalAircraft = GetLocalAircraft();
		Plugin.NavActive = Plugin.NavEnabled;
		if (!_probeDone && Time.unscaledTime >= _mapProbeAt)
		{
			_probeDone = true;
			float lum = ProbeMapLuminance();
			Plugin.Log.LogInfo((object)("[Map] state vis=" + Plugin.MinimapVisible + " active=" + _camObj.activeInHierarchy + " camEn=" + ((Behaviour)Cam).enabled + " camActive=" + Cam.isActiveAndEnabled + " tex=" + ((Object)(object)Tex != (Object)null) + " target=" + ((Object)(object)Cam.targetTexture == (Object)(object)Tex) + " pos=" + ((Component)Cam).transform.position + " far=" + Cam.farClipPlane + " mask=" + Cam.cullingMask + " bg=" + Cam.backgroundColor));
			Plugin.Log.LogInfo((object)("[Map] mode=auto lum=" + lum.ToString("F3")));
			if (lum < 0.02f)
			{
				_mapMode = 1;
				_mapProbe2At = Time.unscaledTime + 2f;
				((Behaviour)Cam).enabled = false;
				Plugin.Log.LogWarning((object)"[Map] auto-render black -> SubmitRenderRequest");
			}
		}
		if (_mapMode == 1)
		{
			((Behaviour)Cam).enabled = false;
			SubmitMapRender();
			if (!_probe2Done && Time.unscaledTime >= _mapProbe2At)
			{
				_probe2Done = true;
				float num10 = ProbeMapLuminance();
				Plugin.Log.LogInfo((object)("[Map] mode=submit lum=" + num10.ToString("F3") + " submits=" + _submitCount));
				if (num10 < 0.02f)
				{
					_mapMode = 2;
					((Behaviour)Cam).enabled = false;
					Plugin.Log.LogWarning((object)"[Map] submit black -> RenderSingleCamera");
				}
			}
		}
		if (Time.unscaledTime >= _mapDiagAt)
		{
			_mapDiagAt = Time.unscaledTime + 10f;
			Plugin.Log.LogInfo((object)("[Map] diag mode=" + _mapMode + " vis=" + Plugin.MinimapVisible + " active=" + _camObj.activeInHierarchy + " camEn=" + ((Behaviour)Cam).enabled + " tex=" + ((Object)(object)Tex != (Object)null) + " target=" + ((Object)(object)Cam.targetTexture == (Object)(object)Tex) + " far=" + Cam.farClipPlane + " mask=" + Cam.cullingMask + " lum=" + ProbeMapLuminance().ToString("F3")));
		}
	}

	private void FixedUpdate()
	{
		if (Plugin.NavEnabled)
		{
			if (!_apWasActive)
			{
				_apWasActive = true;
				_hasPrev = false;
				_throttleIntegral = 0f;
				_rollOut = (_pitchOut = 0f);
				_xteInit = false;
				_xteRateLp = 0f;
				_altErrInit = false;
				_altErrRateLp = 0f;
				Plugin.CmdThrottle = CurrentThrottle();
			}
			bool value = Plugin.ArmedSpd;
			if (value && !_iasWasOn)
			{
				_throttleIntegral = 0f;
				Plugin.CmdThrottle = CurrentThrottle();
			}
			_iasWasOn = value;
			Plugin.SyncLoopOverrides();
			ComputeControl();
		}
		else
		{
			_apWasActive = false;
		}
		if (!Plugin.NavEnabled || !Plugin.ArmedLnav)
		{
			CheckManualWaypointPass();
		}
	}

	/// <summary>
	/// NAV 没开时也判断航点通过：靠近当前航点（降落点按接地点距离）就自动置为已通过。
	/// </summary>
	private void CheckManualWaypointPass()
	{
		Waypoint active = GetActiveWaypoint();
		if (active == null)
		{
			return;
		}
		Vector3 pos = GetAircraftPosition();
		float radius = Mathf.Max(5f, Plugin.CfgPassRadius.Value);
		bool passed = false;
		if (active.IsLanding)
		{
			Vector3 d = active.WorldPos - pos;
			d.y = 0f;
			passed = d.magnitude <= radius;
		}
		else
		{
			Vector3 d = active.WorldPos - pos;
			d.y = 0f;
			passed = d.magnitude <= radius;
		}
		if (passed)
		{
			bool wasLanding = active.IsLanding;
			Plugin.Log.LogInfo((object)("[Nav] PASSED (manual) #" + active.Id + " " + active.Label));
			active.Enabled = false;
			active.Passed = true;
			_orbitWaypointId = -1;
			_orbitExitedId = -1;
			if (wasLanding && Plugin.NavEnabled)
			{
				Plugin.SetAutopilot(false);
				Plugin.Log.LogInfo((object)"[AP] landing waypoint reached (manual), autopilot disengaged");
			}
		}
	}

	private static float CurrentThrottle()
	{
		try
		{
			Component localAircraft = Plugin.LocalAircraft;
			AircraftScript val = (AircraftScript)(object)((localAircraft is AircraftScript) ? localAircraft : null);
			if ((Object)(object)val != (Object)null)
			{
				return Mathf.Clamp01(val.Controls.Throttle);
			}
		}
		catch
		{
		}
		return 0.5f;
	}

	private void ComputeControl()
	{
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0295: Unknown result type (might be due to invalid IL or missing references)
		//IL_029a: Unknown result type (might be due to invalid IL or missing references)
		//IL_030f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0314: Unknown result type (might be due to invalid IL or missing references)
		//IL_0320: Unknown result type (might be due to invalid IL or missing references)
		//IL_0327: Unknown result type (might be due to invalid IL or missing references)
		//IL_032c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0331: Unknown result type (might be due to invalid IL or missing references)
		//IL_034a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0351: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_044c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0727: Unknown result type (might be due to invalid IL or missing references)
		AircraftControls localControls = Plugin.GetLocalControls();
		DebugApAttached = localControls != null;
		DebugApHasOverrides = localControls != null && localControls.HasInputOverrides;
		if (localControls == null)
		{
			DebugApStatus = "NO LOCAL AIRCRAFT";
			return;
		}
		AircraftScript localAircraft = Plugin.GetLocalAircraftScript();
		Rigidbody aiRigidbody = null;
		try
		{
			if ((Object)(object)localAircraft != (Object)null)
			{
				aiRigidbody = localAircraft.MainCockpit.Body.GetComponent<Rigidbody>();
			}
		}
		catch
		{
		}
		if ((Object)(object)aiRigidbody == (Object)null)
		{
			try
			{
				if ((Object)(object)localAircraft != (Object)null)
				{
					aiRigidbody = ((Component)localAircraft).GetComponentInChildren<Rigidbody>();
				}
			}
			catch
			{
			}
		}
		if ((Object)(object)aiRigidbody == (Object)null)
		{
			DebugApStatus = "BODY NULL";
			return;
		}
		Transform transform = ((Component)aiRigidbody).transform;
		float num = Mathf.Clamp(Time.fixedDeltaTime, 0.005f, 0.1f);
		float num2 = Mathf.Asin(Mathf.Clamp(transform.forward.y, -1f, 1f)) * 57.29578f;
		float num3 = Mathf.Asin(Mathf.Clamp(0f - transform.right.y, -1f, 1f)) * 57.29578f;
		float num4 = Mathf.Atan2(transform.forward.x, transform.forward.z) * 57.29578f;
		float num5 = (_hasPrev ? (Mathf.DeltaAngle(_prevPitch, num2) / num) : 0f);
		float num6 = (_hasPrev ? (Mathf.DeltaAngle(_prevBank, num3) / num) : 0f);
		_prevPitch = num2;
		_prevBank = num3;
		_hasPrev = true;
		float num7 = 1f - Mathf.Exp((0f - num) / 0.12f);
		_pitchRateLp += (num5 - _pitchRateLp) * num7;
		_bankRateLp += (num6 - _bankRateLp) * num7;
		float pitchRateLp = _pitchRateLp;
		float bankRateLp = _bankRateLp;
		Waypoint activeWaypoint = GetActiveWaypoint();
		EnsureRoutePath();
		TrackTargetChange(activeWaypoint);
		int activeIdx = (activeWaypoint != null) ? Waypoints.IndexOf(activeWaypoint) : -1;
		bool pathActive = Plugin.ArmedLnav && activeWaypoint != null && activeIdx > 0 && activeIdx < _wpProgress.Count && _routePath.Length > 1f;
		bool flag = activeWaypoint == null;
		DebugActiveLabel = ((activeWaypoint != null) ? activeWaypoint.Label : "(none)");
		string text = Plugin.CfgHdMode.Value;
		string text2 = Plugin.CfgAltMode.Value;
		string text3 = Plugin.CfgIasMode.Value;
		if ((text == "WAYPOINT") & flag)
		{
			text = "FIXED";
		}
		if ((text2 == "WAYPOINT") & flag)
		{
			text2 = "FIXED";
		}
		if ((text3 == "WAYPOINT") & flag)
		{
			text3 = "FIXED";
		}
		// LNAV / VNAV 采用 sk 的简单逻辑：直接把目标源切到当前航点。
		if (Plugin.ArmedLnav && activeWaypoint != null)
		{
			text = "WAYPOINT";
			Plugin.ArmedHdg = true;
		}
		if (Plugin.ArmedVnav && activeWaypoint != null)
		{
			text2 = "WAYPOINT";
			Plugin.ArmedAlt = true;
		}
		if (Plugin.ArmedSpdNav && activeWaypoint != null)
		{
			// 速度 NAV：油门目标跟随当前航点设定的速度。
			text3 = "WAYPOINT";
			Plugin.ArmedSpd = true;
		}
		Vector3 position = transform.position;
		float floatingOriginSeaLevelOrZero = GetFloatingOriginSeaLevelOrZero();
		bool landingWp = activeWaypoint != null && activeWaypoint.IsLanding;
		float num8 = (DebugTargetAlt = ((text2 == "FIXED") ? Plugin.CfgFixedAlt.Value : activeWaypoint.Altitude));
		if (landingWp && (Plugin.ArmedVnav || Plugin.ArmedLnav))
		{
			// 下滑道：入口前按上一航点高度线性过渡，入口后严格沿下滑角下降。
			num8 = (DebugTargetAlt = LandingTargetAlt(activeWaypoint, position));
			if (Time.unscaledTime >= _vnavLogAt)
			{
				_vnavLogAt = Time.unscaledTime + 2f;
				Plugin.Log.LogInfo((object)("[VNAV] landing target=" + num8.ToString("F0") + "m alt=" + (position.y - floatingOriginSeaLevelOrZero).ToString("F0") + "m vnav=" + Plugin.ArmedVnav + " vs=" + Plugin.ArmedVs));
			}
		}
		if (Plugin.ArmedVnav && !landingWp && activeWaypoint != null)
		{
			// 航点高度按前后航点线性渐变，而不是一直朝当前航点高度飞。
			Waypoint prevAltWp = GetPreviousRoute(activeWaypoint);
			if (prevAltWp != null)
			{
				Vector3 legGrad = activeWaypoint.WorldPos - prevAltWp.WorldPos;
				legGrad.y = 0f;
				float gradLen = legGrad.magnitude;
				if (gradLen > 1f)
				{
					float passed = Vector3.Dot(position - prevAltWp.WorldPos, legGrad / gradLen);
					float f = Mathf.Clamp01(passed / gradLen);
					num8 = Mathf.Lerp(prevAltWp.Altitude, activeWaypoint.Altitude, f);
					DebugTargetAlt = num8;
				}
			}
		}
		float num9;
		_routeBankValid = false;
		if (text == "FIXED")
		{
			num9 = Plugin.CfgFixedHD.Value;
		}
		else if (pathActive)
		{
			// FlightMap 式沿线制导：投影到航线，按沿线进度 + 横偏 + 前方曲率控制。
			float tas = Mathf.Max(10f, AircraftDataReflect.TAS);
			Vector2 posXZ = new Vector2(position.x, position.z);
			float from = (_pathProgress > 1f) ? Mathf.Max(0f, _pathProgress - 150f) : 0f;
			float to = (_pathProgress > 1f) ? Mathf.Min(_routePath.Length, _pathProgress + 250f + tas * 2f) : _routePath.Length;
			_pathProgress = _routePath.Closest(posXZ, from, to);
			float pathHdg = _routePath.HeadingAtSmooth(_pathProgress, Mathf.Max(20f, tas * 0.8f));
			Vector2 pathPos = _routePath.PositionAt(_pathProgress);
			Vector2 dir = new Vector2(Mathf.Sin(pathHdg * 0.017453292f), Mathf.Cos(pathHdg * 0.017453292f));
			Vector2 right = new Vector2(dir.y, 0f - dir.x);
			float xte = Vector2.Dot(posXZ - pathPos, right);
			float xteRateRaw = (_xteInit ? ((xte - _lastXte) / num) : 0f);
			_lastXte = xte;
			_xteInit = true;
			_xteRateLp += (xteRateRaw - _xteRateLp) * (1f - Mathf.Exp(0f - num / 0.35f));
			if (Mathf.Abs(xte) < 150f)
			{
				_pathIntegral = Mathf.Clamp(_pathIntegral + xte * num * 0.02f, -60f, 60f);
			}
			else
			{
				_pathIntegral *= Mathf.Max(0f, 1f - num * 0.5f);
			}
			float intercept = 0f - Mathf.Clamp(Mathf.Atan2(xte + _pathIntegral, Mathf.Max(250f, tas * Plugin.CfgApRouteLeadSec.Value)) * 57.29578f, -30f, 30f);
			float course = pathHdg + intercept;
			float kappa = _routePath.CurvatureAt(_pathProgress + tas, Mathf.Max(20f, tas * 1.5f));
			float ffRaw = Mathf.Atan(tas * tas * kappa / 9.81f) * 57.29578f;
			// 前馈坡度低通，消除折线曲率造成的台阶和低频振荡。
			_ffBankLp += (ffRaw - _ffBankLp) * (1f - Mathf.Exp(0f - num / 0.6f));
			float ffBank = _ffBankLp;
			float maxBank = Mathf.Abs(Plugin.CfgApMaxBank.Value);
			float hdgErr = Mathf.DeltaAngle(num4, course);
			float trendBank = Mathf.Clamp(0f - _xteRateLp * Plugin.CfgApRouteTrendGain.Value, -15f, 15f);
			_routeBankCmd = Mathf.Clamp(ffBank + 0.8f * hdgErr + trendBank, 0f - maxBank, maxBank);
			_routeBankValid = true;
			num9 = course;
			Plugin.AutoCrossTrack = xte;
			if (Time.unscaledTime >= _pathLogAt)
			{
				_pathLogAt = Time.unscaledTime + 2f;
				Plugin.Log.LogInfo((object)("[Path] prog=" + _pathProgress.ToString("F0") + "/" + _routePath.Length.ToString("F0") + " wpProg=" + _wpProgress[activeIdx].ToString("F0") + " xte=" + xte.ToString("F0") + " xteR=" + _xteRateLp.ToString("F2") + " trend=" + trendBank.ToString("F1") + " hdg=" + course.ToString("F0") + " bank=" + _routeBankCmd.ToString("F0")));
			}
			float passRadius = Mathf.Max(5f, Plugin.CfgPassRadius.Value);
			Vector2 thrXZ = new Vector2(activeWaypoint.WorldPos.x, activeWaypoint.WorldPos.z);
			float distToWp = Vector2.Distance(posXZ, thrXZ);
			bool atPathEnd = _wpProgress[activeIdx] >= _routePath.Length - 1f;
			bool passedNow = (activeWaypoint.IsLanding || atPathEnd)
				? (distToWp <= passRadius)
				: (_pathProgress >= _wpProgress[activeIdx] + passRadius);
			if (passedNow)
			{
				bool reachedLanding = activeWaypoint.IsLanding;
				Plugin.Log.LogInfo((object)("[Nav] PASSED #" + activeWaypoint.Id + " " + activeWaypoint.Label + " along=" + _pathProgress.ToString("F0")));
				activeWaypoint.Enabled = false;
				activeWaypoint.Passed = true;
				_routeBankValid = false;
				ResetTargetState("waypoint passed");
				if (reachedLanding && Plugin.NavEnabled)
				{
					Plugin.SetAutopilot(false);
					Plugin.Log.LogInfo((object)"[AP] landing waypoint reached, autopilot disengaged");
				}
			}
		}
		else
		{
			RouteSolution route = SolveRoute(activeWaypoint, position);
			num9 = route.Heading;
			if (Time.unscaledTime >= _routeLogAt)
			{
				_routeLogAt = Time.unscaledTime + 2f;
				Plugin.Log.LogInfo((object)("[Route] mode=CURVE wp=" + activeWaypoint.Label + " hdg=" + num9.ToString("F0") + " xte=" + Plugin.AutoCrossTrack.ToString("F0") + " adv=" + route.Advance + " orbit=" + route.Orbit));
			}
			Waypoint previousWp = GetPreviousWaypoint(activeWaypoint);
			if (previousWp != null)
			{
				Plugin.AutoCrossTrack = RouteMath.CrossTrack(previousWp.WorldPos, activeWaypoint.WorldPos, position);
			}
			if (route.Advance && activeWaypoint != null)
			{
				bool reachedLanding = activeWaypoint.IsLanding;
				Plugin.Log.LogInfo((object)("[Nav] PASSED #" + activeWaypoint.Id + " " + activeWaypoint.Label + " mode=CURVE" + (route.Orbit ? " (reverse orbit)" : "")));
				activeWaypoint.Enabled = false;
				activeWaypoint.Passed = true;
				_orbitWaypointId = -1;
				_orbitExitedId = -1;
				ResetTargetState("waypoint passed (curve)");
				if (reachedLanding && Plugin.NavEnabled)
				{
					Plugin.SetAutopilot(false);
					Plugin.Log.LogInfo((object)"[AP] landing waypoint reached, autopilot disengaged");
				}
			}
		}
		if (num9 < 0f)
		{
			num9 += 360f;
		}
		DebugTargetHD = num9;
		float num10 = ((text3 == "FIXED") ? Plugin.CfgFixedIAS.Value : activeWaypoint.Speed);
		if (landingWp && (Plugin.ArmedLnav || Plugin.ArmedVnav))
		{
			num10 = Mathf.Min(num10, Plugin.CfgLandingIas.Value);
		}
		Plugin.AutoTargetHD = num9;
		Plugin.AutoTargetAlt = num8;
		Plugin.AutoTargetIAS = num10;
		Plugin.AutoTargetVS = Plugin.EffectiveVsFpm;
		Plugin.AutoTargetSource = ((activeWaypoint != null) ? (activeWaypoint.Label ?? "(wp)") : "FIXED");
		float iAS = AircraftDataReflect.IAS;
		float num11 = position.y - floatingOriginSeaLevelOrZero;
		float num12 = Mathf.Max(0.05f, Plugin.CfgApRespGain.Value);
		float num13 = Mathf.DeltaAngle(num4, num9);
		float num14 = Mathf.Abs(Plugin.CfgApMaxBank.Value);
		float num15 = ((!Plugin.ArmedHdg) ? 0f : Mathf.Clamp(num13 * Plugin.CfgApHdgToBank.Value * num12, 0f - num14, num14));
		if (_routeBankValid)
		{
			num15 = _routeBankCmd;
		}
		float num16 = num8 - num11;
		float altErrRateRaw = (_altErrInit ? ((num16 - _lastAltErr) / num) : 0f);
		_lastAltErr = num16;
		_altErrInit = true;
		_altErrRateLp += (altErrRateRaw - _altErrRateLp) * (1f - Mathf.Exp(0f - num / 0.35f));
		float altTrend = Mathf.Clamp(_altErrRateLp * Plugin.CfgApAltTrendGain.Value, -10f, 10f);
		float y = aiRigidbody.linearVelocity.y;
		float vsCmdFpm = y * 196.8504f;
		float numVy = (_vyInit ? ((y - _prevVy) / num) : 0f);
		_prevVy = y;
		_vyInit = true;
		_vyRateLp += (numVy - _vyRateLp) * (1f - Mathf.Exp((0f - num) / 0.25f));
		if (Plugin.VsCaptured)
		{
			bool vsChanged = Mathf.Abs(Plugin.EffectiveVsFpm - _vsCapturedTargetFpm) > 50f;
			bool altChanged = Mathf.Abs(num8 - _vsCapturedAltM) > 5f;
			if (!Plugin.ArmedVs || vsChanged || altChanged)
			{
				Plugin.VsCaptured = false;
				_vsCmdFpm = vsCmdFpm;
				_vsPitchIntegral = 0f;
				Plugin.Log.LogInfo((object)"[AP] VS re-engaged");
			}
		}
		if (Plugin.ArmedVs && !_lastVsActive)
		{
			_vsCmdFpm = vsCmdFpm;
			_vsPitchIntegral = 0f;
		}
		_lastVsActive = Plugin.ArmedVs;
		float num17;
		if (Plugin.ArmedVs && !Plugin.VsCaptured)
		{
			_vsCmdFpm = Mathf.MoveTowards(_vsCmdFpm, Plugin.EffectiveVsFpm, 600f * num);
			float targetVy = _vsCmdFpm * 0.00508f;
			if (Mathf.Abs(num16) <= 15f && Mathf.Abs(targetVy) > 0.05f)
			{
				Plugin.VsCaptured = true;
				Plugin.ArmedAlt = true;
				_vsCapturedAltM = num8;
				_vsCapturedTargetFpm = Plugin.EffectiveVsFpm;
				_vsPitchIntegral = 0f;
				num17 = num16 * Plugin.CfgApAltToPitch.Value * num12 - y * Plugin.CfgApVsDamp.Value + altTrend;
				Plugin.Log.LogInfo((object)("[AP] VS captured ALT " + num8.ToString("F0") + "m"));
			}
			else
			{
				// VS -> 航迹角 -> 俯仰角（加上当前攻角校正），再进入俯仰回路。
				float tas = Mathf.Max(10f, AircraftDataReflect.TAS);
				float gammaDeg = Mathf.Asin(Mathf.Clamp(targetVy / tas, -0.95f, 0.95f)) * 57.29578f;
				float aoaDeg = AircraftDataReflect.AOA;
				float trim = Mathf.Clamp(num16 * 0.02f, -4f, 4f);
				num17 = gammaDeg + aoaDeg + trim;
				num17 += Mathf.Clamp((targetVy - y) * Plugin.CfgApVsGain.Value, -12f, 12f);
			}
		}
		else if (Plugin.ArmedAlt)
		{
			num17 = num16 * Plugin.CfgApAltToPitch.Value * num12 - y * Plugin.CfgApVsDamp.Value + altTrend;
		}
		else
		{
			num17 = num2;
		}
		float num18 = 0f - Mathf.Abs(Plugin.CfgApPitchDownMax.Value);
		float num19 = Mathf.Abs(Plugin.CfgApPitchUpMax.Value);
		if (Plugin.CfgApLowManeuver.Value)
		{
			num18 = 0f - Mathf.Abs(Plugin.CfgApLowPitchDown.Value);
			num19 = Mathf.Abs(Plugin.CfgApLowPitchUp.Value);
		}
		num17 = Mathf.Clamp(num17, num18, num19);
		float num20 = num15 - num3;
		float num21 = num20 * Plugin.CfgApRollKp.Value - bankRateLp * Plugin.CfgApRollKd.Value;
		float num22 = num17 - num2;
		float num23 = 0f - (num22 * Plugin.CfgApPitchKp.Value - pitchRateLp * Plugin.CfgApPitchKd.Value);
		float num24 = Mathf.Max(0.02f, Plugin.CfgApSmooth.Value);
		float num25 = 1f - Mathf.Exp((0f - num) / num24);
		_rollOut += (Mathf.Clamp(num21, -1f, 1f) - _rollOut) * num25;
		_pitchOut += (Mathf.Clamp(num23, -1f, 1f) - _pitchOut) * num25;
		// 速度-幅度修正：基准 200 节。低速时舵面效率低，放大俯仰/滚转指令；
		// 高速时同样误差只需要更小的幅度。
		float speedKt = Mathf.Max(30f, iAS / 0.514444f);
		float amplitudeScale = Mathf.Clamp(200f / speedKt, 1f, 2.5f);
		Plugin.CmdRoll = Mathf.Clamp(_rollOut * 0.25f * amplitudeScale * Plugin.CfgApRollScale.Value, -1f, 1f);
		Plugin.CmdPitch = Mathf.Clamp(_pitchOut * 0.25f * amplitudeScale * Plugin.CfgApPitchScale.Value, -1f, 1f);
		if (Plugin.ArmedHdg && Plugin.HdgYawCoupling)
		{
			float yawRateDeg = Vector3.Dot(aiRigidbody.angularVelocity, transform.up) * 57.29578f;
			Plugin.CmdYaw = Mathf.Clamp(0f - yawRateDeg * 0.05f, -0.5f, 0.5f);
		}
		else
		{
			Plugin.CmdYaw = 0f;
		}
		float num26 = num10 - iAS;
		if (Plugin.ArmedSpd)
		{
			_throttleIntegral += num26 * num;
			_throttleIntegral = Mathf.Clamp(_throttleIntegral, -300f, 300f);
			float num27 = Mathf.Clamp01(num10 / 150f);
			Plugin.CmdThrottle = Mathf.Clamp01(num27 + num26 * Plugin.CfgThrottleKp.Value + _throttleIntegral * Plugin.CfgThrottleKi.Value);
		}
		DebugApStatus = (flag ? "无航点→固定 " : "AP ") + "坡" + num15.ToString("F0") + " 俯" + num17.ToString("F0");
		DebugTargetSpeed = num10;
		DebugCurrentSpeed = iAS;
		DebugSpeedErr = num26;
		DebugTargetIAS = num10;
		DebugCurrentIAS = iAS;
		DebugAltErrM = num16;
		DebugCurrentHD = num4;
		DebugCurrentAlt = num11;
		DebugHeadingErrDeg = num13;
		DebugIAS = iAS;
		DebugAOA = AircraftDataReflect.AOA;
		DebugGForce = AircraftDataReflect.GForce;
		DebugTAS = AircraftDataReflect.TAS;
		DebugRoll = num3;
		DebugPitch = num2;
		if (Time.unscaledTime >= _apLogAt)
		{
			_apLogAt = Time.unscaledTime + 2f;
			Plugin.Log.LogInfo((object)("[AP] pitch=" + num2.ToString("F1") + " targetPitch=" + num17.ToString("F1") + " out=" + _pitchOut.ToString("F3") + " cmd=" + Plugin.CmdPitch.ToString("F3") + " altErr=" + num16.ToString("F0") + " vs=" + Plugin.ArmedVs + " cap=" + Plugin.VsCaptured + " aoa=" + AircraftDataReflect.AOA.ToString("F1") + " spd=" + iAS.ToString("F0")));
		}
	}

	private void CheckPass(Waypoint wp, Vector3 pos, float tasMps)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0195: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		Vector3 val = wp.WorldPos - pos;
		float num = val.x * val.x + val.z * val.z;
		float num2 = (DebugHorizDist = Mathf.Sqrt(num));
		float num3 = (DebugArrivalThresholdM = Mathf.Max(50f, tasMps * Plugin.CfgArrivalTimeSec.Value));
		Vector3 val2 = (((Object)(object)AircraftDataReflect.CockpitTransform != (Object)null) ? AircraftDataReflect.CockpitTransform.forward : Vector3.forward);
		Vector3 val3 = new Vector3(val2.x, 0f, val2.z);
		Vector3 val4 = new Vector3(val.x, 0f, val.z);
		float num4 = -99f;
		if (val3.sqrMagnitude > 0.0001f && val4.sqrMagnitude > 0.0001f)
		{
			num4 = Vector3.Dot(val3.normalized, val4.normalized);
		}
		DebugDot = num4;
		bool flag = num2 < num3;
		bool flag2 = num2 < num3 * 3f && num4 < -0.3f;
		if (flag | flag2)
		{
			Plugin.Log.LogInfo((object)string.Format("[Nav] PASSED #{0} {1} horiz={2:F0}m thr={3:F0}m dot={4:F2} reason={5}", wp.Id, wp.Label, num2, num3, num4, flag ? "dist" : "past"));
			wp.Enabled = false;
			_lastSetTarget = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
			ResetTargetState("waypoint passed (manual)");
		}
	}

	private void RebuildRT(int size)
	{
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Expected Obj, but got Unknown
		_lastSize = size;
		if ((Object)(object)Tex != (Object)null)
		{
			Cam.targetTexture = null;
			Tex.Release();
			Object.Destroy((Object)(object)Tex);
			Tex = null;
		}
		Tex = new RenderTexture(size, size, 24, (RenderTextureFormat)0);
		((Object)Tex).name = "MinimapRT";
		Tex.Create();
		Cam.targetTexture = Tex;
		((Behaviour)Cam).enabled = true;
		_mapProbeAt = Time.unscaledTime + 2f;
		_mapProbe2At = Time.unscaledTime + 2f;
		_probeDone = false;
		_probe2Done = false;
	}

	private float ProbeMapLuminance()
	{
		if ((Object)(object)Tex == (Object)null || !Tex.IsCreated())
		{
			return 0f;
		}
		float num = 0f;
		try
		{
			RenderTexture active = RenderTexture.active;
			RenderTexture.active = Tex;
			Texture2D texture2D = new Texture2D(1, 1, (TextureFormat)4, false);
			int[] array = new int[5] { 2, Tex.width - 3, 2, Tex.width - 3, Tex.width / 2 };
			int[] array2 = new int[5] { 2, 2, Tex.height - 3, Tex.height - 3, Tex.height / 2 };
			for (int i = 0; i < array.Length; i++)
			{
				texture2D.ReadPixels(new Rect((float)array[i], (float)array2[i], 1f, 1f), 0, 0);
				texture2D.Apply();
				Color pixel = texture2D.GetPixel(0, 0);
				num = Mathf.Max(num, pixel.r + pixel.g + pixel.b);
			}
			RenderTexture.active = active;
			Object.Destroy((Object)(object)texture2D);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning((object)("[Map] probe failed: " + ex.Message));
		}
		return num;
	}

	private void EnsureRenderRequest()
	{
		if (_renderRequestResolved)
		{
			return;
		}
		_renderRequestResolved = true;
		try
		{
			Type type = AccessTools.TypeByName("UnityEngine.Rendering.Universal.UniversalRenderPipeline");
			_singleCameraRequestType = AccessTools.TypeByName("UnityEngine.Rendering.Universal.UniversalRenderPipeline+SingleCameraRequest") ?? type?.GetNestedType("SingleCameraRequest");
			if (_singleCameraRequestType == null)
			{
				Plugin.Log.LogWarning((object)"[Map] SingleCameraRequest type not found");
				return;
			}
			_singleRequestDestination = _singleCameraRequestType.GetField("destination");
			MethodInfo[] methods = typeof(UnityEngine.Rendering.RenderPipeline).GetMethods(BindingFlags.Public | BindingFlags.Static);
			foreach (MethodInfo methodInfo in methods)
			{
				if (methodInfo.Name == "SubmitRenderRequest" && methodInfo.IsGenericMethodDefinition)
				{
					_submitRenderRequest = methodInfo.MakeGenericMethod(_singleCameraRequestType);
					break;
				}
			}
			Plugin.Log.LogInfo((object)("[Map] SubmitRenderRequest=" + ((_submitRenderRequest != null) ? "ok" : "missing")));
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning((object)("[Map] resolve render request failed: " + ex));
		}
	}

	private void SubmitMapRender()
	{
		EnsureRenderRequest();
		if (_submitRenderRequest == null || _singleCameraRequestType == null || _singleRequestDestination == null)
		{
			return;
		}
		if (_submittedFrame == Time.frameCount)
		{
			return;
		}
		_submittedFrame = Time.frameCount;
		try
		{
			object obj = Activator.CreateInstance(_singleCameraRequestType);
			_singleRequestDestination.SetValue(obj, Tex);
			_submitRenderRequest.Invoke(null, new object[2] { Cam, obj });
			_submitCount++;
		}
		catch (Exception ex)
		{
			if (!_renderRequestErrorLogged)
			{
				_renderRequestErrorLogged = true;
				Plugin.Log.LogWarning((object)("[Map] SubmitRenderRequest: " + ex));
			}
		}
	}

	private static int[] ParseLayers(string s)
	{
		if (string.IsNullOrWhiteSpace(s))
		{
			return new int[0];
		}
		string[] array = s.Split(',', StringSplitOptions.None);
		List<int> list = new List<int>();
		string[] array2 = array;
		foreach (string text in array2)
		{
			if (int.TryParse(text.Trim(), out var result))
			{
				list.Add(result);
			}
		}
		return list.ToArray();
	}

	private void ResolveTypes()
	{
		if (!_typesResolved)
		{
			_tFlightScene = AccessTools.TypeByName("Assets.Scripts.Flight.FlightSceneScript");
			_tGameWorld = AccessTools.TypeByName("Assets.Scripts.GameWorld");
			_tAircraft = AccessTools.TypeByName("Assets.Scripts.Craft.AircraftScript");
			if (_tFlightScene != null)
			{
				_pFlightSceneInstance = _tFlightScene.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public);
				_pFlightSceneLocalPlayer = _tFlightScene.GetProperty("LocalPlayer", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				_pFlightSceneStartLocationMgr = _tFlightScene.GetProperty("StartLocationManager", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				_pFlightSceneTargetRegistry = _tFlightScene.GetProperty("TargetRegistry", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			}
			if (_pFlightSceneLocalPlayer != null)
			{
				Type propertyType = _pFlightSceneLocalPlayer.PropertyType;
				_fPlayerAircraft = propertyType.GetField("Aircraft", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				_pPlayerAircraft = propertyType.GetProperty("Aircraft", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			}
			if (_tGameWorld != null)
			{
				_pGameWorldInstance = _tGameWorld.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public);
				_pGameWorldFloatingOriginOffset = _tGameWorld.GetProperty("FloatingOriginOffset", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				_pGameWorldSeaLevel = _tGameWorld.GetProperty("SeaLevel", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				_pGameWorldFloatingOriginSeaLevel = _tGameWorld.GetProperty("FloatingOriginSeaLevel", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			}
			if (_tAircraft != null)
			{
				_fAcWorldBodies = _tAircraft.GetField("WorldRigidBodies", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			}
			_typesResolved = true;
		}
	}

	private object GetFlightSceneInstance()
	{
		try
		{
			ResolveTypes();
			return _pFlightSceneInstance?.GetValue(null);
		}
		catch
		{
			return null;
		}
	}

	private object GetLocalPlayer()
	{
		try
		{
			object flightSceneInstance = GetFlightSceneInstance();
			if (flightSceneInstance == null)
			{
				return null;
			}
			return _pFlightSceneLocalPlayer?.GetValue(flightSceneInstance);
		}
		catch
		{
			return null;
		}
	}

	public Component GetLocalAircraft()
	{
		object localPlayer = GetLocalPlayer();
		if (localPlayer == null)
		{
			return null;
		}
		try
		{
			if (_fPlayerAircraft != null)
			{
				object value = _fPlayerAircraft.GetValue(localPlayer);
				return (Component)((value is Component) ? value : null);
			}
			if (_pPlayerAircraft != null)
			{
				object value2 = _pPlayerAircraft.GetValue(localPlayer);
				return (Component)((value2 is Component) ? value2 : null);
			}
		}
		catch
		{
		}
		return null;
	}

	private Transform GetWorldBodies()
	{
		Component localAircraft = GetLocalAircraft();
		if ((Object)(object)localAircraft == (Object)null)
		{
			return null;
		}
		if (_fAcWorldBodies != null)
		{
			object value = _fAcWorldBodies.GetValue(localAircraft);
			Transform val = (Transform)((value is Transform) ? value : null);
			if ((Object)(object)val != (Object)null && ((Component)val).gameObject.activeInHierarchy)
			{
				return val;
			}
		}
		return null;
	}

	public Vector3 GetAircraftPosition()
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		Vector3 currentPosition = AircraftDataReflect.CurrentPosition;
		if (currentPosition.sqrMagnitude > 0.01f)
		{
			return currentPosition;
		}
		Transform worldBodies = GetWorldBodies();
		if ((Object)(object)worldBodies != (Object)null)
		{
			return worldBodies.position;
		}
		return Vector3.zero;
	}

	public float GetAircraftHeading()
	{
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		if (AircraftDataReflect.Ready)
		{
			float heading = AircraftDataReflect.Heading;
			if (heading != 0f || AircraftDataReflect.PitchAngle != 0f)
			{
				return heading;
			}
		}
		Transform worldBodies = GetWorldBodies();
		if ((Object)(object)worldBodies != (Object)null)
		{
			Vector3 forward = worldBodies.forward;
			forward.y = 0f;
			if (forward.sqrMagnitude > 1E-06f)
			{
				return Mathf.Atan2(forward.x, forward.z) * 57.29578f;
			}
		}
		return 0f;
	}

	public Vector3 GetFloatingOriginOffset()
	{
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			object obj = _pGameWorldInstance?.GetValue(null);
			if (obj != null && _pGameWorldFloatingOriginOffset?.GetValue(obj) is Vector3 result)
			{
				return result;
			}
		}
		catch
		{
		}
		return Vector3.zero;
	}

	public float GetFloatingOriginSeaLevelOrZero()
	{
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			object obj = _pGameWorldInstance?.GetValue(null);
			if (obj == null)
			{
				return 0f;
			}
			if (_pGameWorldFloatingOriginSeaLevel != null)
			{
				object value = _pGameWorldFloatingOriginSeaLevel.GetValue(obj);
				float? num = value as float?;
				if (num.HasValue)
				{
					return num.Value;
				}
			}
			Vector3 floatingOriginOffset = GetFloatingOriginOffset();
			if (_pGameWorldSeaLevel != null)
			{
				object value2 = _pGameWorldSeaLevel.GetValue(obj);
				float? num2 = value2 as float?;
				if (num2.HasValue)
				{
					return num2.Value - floatingOriginOffset.y;
				}
			}
			return 0f - floatingOriginOffset.y;
		}
		catch
		{
			return 0f;
		}
	}

	public float SampleGroundHeight(Vector3 worldPos)
	{
		try
		{
			int mask = Plugin.CfgTerrainLayerMask.Value;
			if (mask <= 0)
			{
				mask = Physics.DefaultRaycastLayers;
			}
			Vector3 origin = new Vector3(worldPos.x, worldPos.y + 20000f, worldPos.z);
			if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 60000f, mask, QueryTriggerInteraction.Ignore))
			{
				return hit.point.y - GetFloatingOriginSeaLevelOrZero();
			}
			// 掩码没命中时再试一次全层，最后直接采样 Unity Terrain。
			if (Physics.Raycast(origin, Vector3.down, out hit, 60000f, ~0, QueryTriggerInteraction.Ignore))
			{
				return hit.point.y - GetFloatingOriginSeaLevelOrZero();
			}
			Terrain[] terrains = Terrain.activeTerrains;
			if (terrains != null)
			{
				for (int i = 0; i < terrains.Length; i++)
				{
					Terrain terrain = terrains[i];
					if (terrain == null || terrain.terrainData == null)
					{
						continue;
					}
					Vector3 tp = terrain.transform.position;
					Vector3 size = terrain.terrainData.size;
					if (worldPos.x < tp.x || worldPos.x > tp.x + size.x || worldPos.z < tp.z || worldPos.z > tp.z + size.z)
					{
						continue;
					}
					float h = terrain.SampleHeight(new Vector3(worldPos.x, 0f, worldPos.z));
					return h - GetFloatingOriginSeaLevelOrZero();
				}
			}
		}
		catch
		{
		}
		return 0f;
	}

	public void SnapWaypointToGround(Waypoint wp)
	{
		if (wp != null && wp.IsLanding)
		{
			MoveWaypointTo(wp, wp.WorldPos, SampleGroundHeight(wp.WorldPos));
		}
	}

	public void AddWaypoint(Vector3 scenePos, float altitudeM, float speedMps)
	{
		// 新航点默认沿用上一个航点的高度和速度。
		if (Waypoints.Count > 0)
		{
			Waypoint last = Waypoints[Waypoints.Count - 1];
			altitudeM = last.Altitude;
			speedMps = last.Speed;
		}
		Vector3 floatingOriginOffset = GetFloatingOriginOffset();
		Waypoint waypoint = new Waypoint
		{
			Id = _nextWaypointId++,
			GlobalPos = scenePos + floatingOriginOffset,
			WorldPos = new Vector3(scenePos.x, altitudeM, scenePos.z),
			Altitude = altitudeM,
			Speed = speedMps,
			Enabled = true,
			Label = "WP" + _nextWaypointId
		};
		waypoint.GlobalPos.y = altitudeM + floatingOriginOffset.y;
		waypoint.TurnRadiusM = RouteMath.WaypointMinRadius(waypoint);
		Waypoints.Add(waypoint);
		_lastSetTarget = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
		ResetTargetState("waypoint added");
	}

	public Waypoint InsertWaypoint(int index, Vector3 worldPos, float altitudeM, float speedMps)
	{
		Vector3 floatingOriginOffset = GetFloatingOriginOffset();
		Waypoint waypoint = new Waypoint
		{
			Id = _nextWaypointId++,
			GlobalPos = worldPos + floatingOriginOffset,
			WorldPos = new Vector3(worldPos.x, altitudeM, worldPos.z),
			Altitude = altitudeM,
			Speed = speedMps,
			Enabled = true,
			Label = "WP" + _nextWaypointId
		};
		waypoint.GlobalPos.y = altitudeM + floatingOriginOffset.y;
		waypoint.TurnRadiusM = RouteMath.WaypointMinRadius(waypoint);
		index = Mathf.Clamp(index, 0, Waypoints.Count);
		Waypoints.Insert(index, waypoint);
		_lastSetTarget = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
		ResetTargetState("waypoint inserted");
		return waypoint;
	}

	/// <summary>
	/// 用给定列表整体替换当前临时航线（加载航线组时使用）。
	/// </summary>
	public void ReplaceWaypoints(List<Waypoint> list)
	{
		Waypoints.Clear();
		if (list != null)
		{
			foreach (Waypoint wp in list)
			{
				if (wp != null)
				{
					wp.Id = _nextWaypointId++;
					Waypoints.Add(wp);
				}
			}
		}
		_orbitWaypointId = -1;
		_orbitExitedId = -1;
		_pathBuilt = false;
		_pathSignature = 0;
		_lastSetTarget = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
		ResetTargetState("route replaced");
	}

	/// <summary>
	/// 航线重载后强制目标源回到航点值，避免 AP 继续使用上一次的固定 HDG/ALT/IAS。
	/// </summary>
	public void ResyncRouteTargets()
	{
		if (Waypoints.Count == 0)
		{
			return;
		}
		Plugin.CfgHdMode.Value = "WAYPOINT";
		Plugin.CfgAltMode.Value = "WAYPOINT";
		Plugin.CfgIasMode.Value = "WAYPOINT";
		// 航线重载后不要让旧的 VS/FIXED 目标继续压住新的 VNAV/ALT 目标。
		Plugin.ArmedVs = false;
		Plugin.VsCaptured = false;
		ResetTargetState("route targets resynced");
		Plugin.Log.LogInfo((object)"[AP] route targets resynced to waypoint values");
	}

	/// <summary>
	/// 永久点引用每帧同步位置/名称；坐标跟随永久数据，航线自己的高度/速度/半径保持不变。
	/// </summary>
	private void RefreshPermanentRefs()
	{
		if (Waypoints.Count == 0)
		{
			return;
		}
		Vector3 offset = GetFloatingOriginOffset();
		foreach (Waypoint wp in Waypoints)
		{
			if (wp == null || !wp.IsPermRef())
			{
				continue;
			}
			NavPointData point = NavDataStore.FindPoint(wp.PermGroup, wp.PermCode, wp.PermTma);
			if (point == null)
			{
				continue;
			}
			NavGroupData group = NavDataStore.GroupOf(point);
			if (group != null)
			{
				wp.PermGroup = group.name;
			}
			wp.Label = point.code;
			if (point.IsLandingPoint())
			{
				wp.IsLanding = true;
				wp.Altitude = point.elevation;
				wp.GlideAngleDeg = point.glideAngle;
				wp.GlideLengthM = point.glideLength;
				if (!wp.DirRouteOwned)
				{
					wp.HasDir = point.hasDir;
					wp.DirPos = new Vector3(point.dirX - offset.x, point.elevation, point.dirZ - offset.z);
				}
				wp.Label = (string.IsNullOrEmpty(point.name) ? (point.parent + " RWY" + point.designator) : point.name);
			}
			wp.WorldPos = new Vector3(point.x - offset.x, wp.Altitude, point.z - offset.z);
			wp.GlobalPos = new Vector3(point.x, wp.Altitude + offset.y, point.z);
		}
	}

	public void AddWaypointAhead(float distance)	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		Vector3 val = CurrentCenter + Quaternion.Euler(0f, CurrentHeading, 0f) * Vector3.forward * distance;
		float num = CurrentCenter.y - GetFloatingOriginSeaLevelOrZero();
		float speedMps = 100f;
		Component localAircraft = GetLocalAircraft();
		if ((Object)(object)localAircraft != (Object)null)
		{
			Rigidbody componentInChildren = localAircraft.GetComponentInChildren<Rigidbody>();
			if ((Object)(object)componentInChildren != (Object)null)
			{
				Vector3 rigidbodyVelocity = GetRigidbodyVelocity(componentInChildren);
				speedMps = Mathf.Max(50f, rigidbodyVelocity.magnitude);
			}
		}
		AddWaypoint(new Vector3(val.x, num, val.z), num, speedMps);
	}

	public void RemoveWaypoint(Waypoint w)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		Waypoints.Remove(w);
		_orbitWaypointId = -1;
		_orbitExitedId = -1;
		_lastSetTarget = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
		ResetTargetState("waypoint removed");
	}

	public void ClearWaypoints()
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		Waypoints.Clear();
		_orbitWaypointId = -1;
		_orbitExitedId = -1;
		_lastSetTarget = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
		ResetTargetState("route cleared");
	}

	public void MoveWaypointTo(Waypoint wp, Vector3 newWorldPosXZ, float keepAltitude)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		if (wp != null)
		{
			Vector3 floatingOriginOffset = GetFloatingOriginOffset();
			Vector3 oldPos = wp.WorldPos;
			wp.Altitude = keepAltitude;
			wp.WorldPos = new Vector3(newWorldPosXZ.x, keepAltitude, newWorldPosXZ.z);
			wp.GlobalPos = new Vector3(newWorldPosXZ.x + floatingOriginOffset.x, keepAltitude + floatingOriginOffset.y, newWorldPosXZ.z + floatingOriginOffset.z);
			if (wp.IsLanding && wp.HasDir)
			{
				wp.DirPos += new Vector3(wp.WorldPos.x - oldPos.x, 0f, wp.WorldPos.z - oldPos.z);
			}
			_orbitWaypointId = -1;
			_orbitExitedId = -1;
			_lastSetTarget = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
		}
	}

	public Waypoint GetActiveWaypoint()
	{
		Waypoint firstEnabled = null;
		foreach (Waypoint waypoint in Waypoints)
		{
			if (waypoint == null || !waypoint.Enabled)
			{
				continue;
			}
			if (firstEnabled == null)
			{
				firstEnabled = waypoint;
				// 圆弧航线：第一个航点是航线锚点（WP0），一开始就视为已通过，
				// 直接飞 wp0 -> wp1 的航段。
			}
			else
			{
				return waypoint;
			}
		}
		return firstEnabled;
	}

	public Waypoint GetPreviousWaypoint(Waypoint current)
	{
		Waypoint result = null;
		foreach (Waypoint waypoint in Waypoints)
		{
			if (waypoint == current)
			{
				return result;
			}
			if (waypoint != null && waypoint.Enabled)
			{
				result = waypoint;
			}
		}
		return null;
	}

	/// <summary>
	/// 列表里紧邻的前一个航点（不管是否已通过），用于转弯几何，
	/// 这样通过后的上一个航点仍然决定当前航点的入航向。
	/// </summary>
	public Waypoint GetPreviousAny(Waypoint current)
	{
		int idx = Waypoints.IndexOf(current);
		return (idx > 0) ? Waypoints[idx - 1] : null;
	}

	/// <summary>
	/// 航线几何里的前一个航点：包含已通过的，排除被手动关掉的。
	/// </summary>
	public Waypoint GetPreviousRoute(Waypoint current)
	{
		int idx = Waypoints.IndexOf(current);
		for (int i = idx - 1; i >= 0; i--)
		{
			Waypoint wp = Waypoints[i];
			if (wp != null && (wp.Enabled || wp.Passed))
			{
				return wp;
			}
		}
		return null;
	}

	public Waypoint GetNextWaypoint(Waypoint current)
	{
		bool flag = false;
		foreach (Waypoint waypoint in Waypoints)
		{
			if (waypoint == current)
			{
				flag = true;
			}
			else if (flag && waypoint != null && waypoint.Enabled)
			{
				return waypoint;
			}
		}
		return null;
	}

	private struct RouteSolution
	{
		public float Heading;

		public bool Advance;

		public bool Orbit;

		public bool Fits;
	}

	/// <summary>
	/// 降落方向：有方向手柄时使用手柄轴线（正负由航线来向决定），
	/// 否则使用上一航点 → 接地点方向。
	/// </summary>
	public Vector3 LandingDirection(Waypoint wp)
	{
		// 有方向手柄时优先用它；否则用列表中紧邻的前一个航点。
		if (wp.HasDir)
		{
			// 方向点位于接地点前方，方向点 - 接地点 = 进近/跑道方向。
			Vector3 manual = wp.DirPos - wp.WorldPos;
			manual.y = 0f;
			if (manual.sqrMagnitude > 1f)
			{
				manual.Normalize();
				if (wp.PermCodeType != "RWY")
				{
					Waypoint prevSign = GetPreviousRoute(wp);
					if (prevSign != null)
					{
						// 手柄只决定轴线；正负由航线来向决定，保证下滑道高度始终朝来向一侧升高。
						Vector3 incoming = wp.WorldPos - prevSign.WorldPos;
						incoming.y = 0f;
						if (incoming.sqrMagnitude > 1f && Vector3.Dot(manual, incoming) < 0f)
						{
							manual = -manual;
						}
					}
				}
				return manual;
			}
		}
		int idx = Waypoints.IndexOf(wp);
		Waypoint prev = GetPreviousRoute(wp);
		Vector3 dir = ((prev != null) ? (wp.WorldPos - prev.WorldPos) : transform.forward);
		dir.y = 0f;
		if (dir.sqrMagnitude < 1f)
		{
			dir = new Vector3(transform.forward.x, 0f, transform.forward.z);
		}
		if (dir.sqrMagnitude < 1f)
		{
			dir = Vector3.forward;
		}
		return dir.normalized;
	}

	/// <summary>
	/// 降落航点的目标高度：下滑道入口（距离入口 length 处）以前，
	/// 从上一航点高度线性过渡到入口高度；入口之后按下滑角下降。
	/// </summary>
	public float LandingTargetAlt(Waypoint wp, Vector3 pos)
	{
		Vector3 dir = LandingDirection(wp);
		Vector3 thr = wp.WorldPos;
		thr.y = 0f;
		Vector3 p = pos;
		p.y = 0f;
		float along = Vector3.Dot(thr - p, dir);
		float length = Mathf.Max(200f, wp.GlideLengthM);
		float tan = Mathf.Tan(Mathf.Clamp(wp.GlideAngleDeg, 0.5f, 10f) * ((float)Math.PI / 180f));
		float startAlt = wp.Altitude + length * tan;
		if (along >= length)
		{
			Waypoint prev = GetPreviousRoute(wp);
			if (prev != null)
			{
				float prevAlong = Vector3.Dot(thr - prev.WorldPos, dir);
				float span = Mathf.Max(1f, prevAlong - length);
				float t = Mathf.Clamp((prevAlong - along) / span, 0f, 1f);
				return Mathf.Lerp(prev.Altitude, startAlt, t);
			}
			return startAlt;
		}
		return wp.Altitude + Mathf.Max(0f, along) * tan;
	}

	private int RouteSignature()
	{
		int h = 17;
		for (int i = 0; i < Waypoints.Count; i++)
		{
			Waypoint wp = Waypoints[i];
			if (wp == null || (!wp.Enabled && !wp.Passed))
			{
				continue;
			}
			h = h * 31 + wp.Id;
			h = h * 31 + Mathf.RoundToInt(wp.WorldPos.x * 0.5f);
			h = h * 31 + Mathf.RoundToInt(wp.WorldPos.z * 0.5f);
			h = h * 31 + Mathf.RoundToInt(wp.Altitude * 0.5f);
			h = h * 31 + Mathf.RoundToInt(wp.Speed * 2f);
			h = h * 31 + Mathf.RoundToInt(RouteMath.WaypointRadius(wp) * 0.5f);
		}
		h = h * 31 + Mathf.RoundToInt(Plugin.CfgApMaxBank.Value * 10f);
		h = h * 31 + Mathf.RoundToInt(Plugin.CfgLandingIas.Value * 10f);
		return h;
	}

	/// <summary>
	/// 按当前航线生成一条沿航线折线（含圆弧和绕路），供 AP 投影/沿线飞行。
	/// </summary>
	private void EnsureRoutePath()
	{
		int sig = RouteSignature();
		if (_pathBuilt && sig == _pathSignature)
		{
			return;
		}
		_pathSignature = sig;
		_pathBuilt = true;
		_routePath.Clear();
		_wpProgress.Clear();
		for (int i = 0; i < Waypoints.Count; i++)
		{
			_wpProgress.Add(0f);
		}
		List<Waypoint> route = new List<Waypoint>();
		foreach (Waypoint wp in Waypoints)
		{
			if (wp != null && (wp.Enabled || wp.Passed))
			{
				route.Add(wp);
			}
		}
		if (route.Count < 2)
		{
			return;
		}
		int n = route.Count;
		Vector3[] pts = new Vector3[n];
		for (int i = 0; i < n; i++)
		{
			pts[i] = route[i].WorldPos;
		}
		Waypoint[] rwps = route.ToArray();
		RouteMath.SolveRouteModes(pts, rwps, out bool[] isLoop, out float[] radius, out float[] tan, out float[] angle, out float[] lin, out float[] lout);
		_routePath.Add(pts[0]);
		Vector3 prev = pts[0];
		for (int i = 1; i <= n - 2; i++)
		{
			Vector3 wp = pts[i];
			Vector3 next = pts[i + 1];
			bool fits = !isLoop[i];
			if (fits)
			{
				RouteMath.Fillet(prev, wp, next, radius[i], out Vector3 entry, out Vector3 exit, out Vector3 center, out float turnSign, out float angleRad, out bool unusedFits);
				if (angleRad >= 0.03f)
				{
					_routePath.Add(entry);
					int samples = Mathf.Clamp(Mathf.Max((int)(radius[i] * angleRad / 4f), (int)(angleRad * 57.29578f / 0.35f)), 8, 1440);
					List<Vector3> arcPts = RouteMath.ArcPoints(center, entry, exit, radius[i], samples);
					for (int k = 0; k < arcPts.Count; k++)
					{
						_routePath.Add(arcPts[k]);
					}
				}
				else
				{
					_routePath.Add(wp);
				}
			}
			else
			{
				Vector3 d1 = wp - prev;
				d1.y = 0f;
				d1.Normalize();
				Vector3 d2 = next - wp;
				d2.y = 0f;
				d2.Normalize();
				float revSign = Mathf.Sign(Vector3.Cross(d1, d2).y);
				if (revSign == 0f)
				{
					revSign = 1f;
				}
				Vector3 right = new Vector3(d1.z, 0f, 0f - d1.x) * revSign;
				float revRadius = radius[i];
				float runOut = revRadius * Mathf.Tan(angle[i] * 0.5f);
				Vector3 loopStart = wp + d1 * runOut;
				Vector3 loopExit = wp - d2 * runOut;
				Vector3 cRev = loopStart - right * revRadius;
				Vector3 rad0 = loopStart - cRev;
				Vector3 rad1 = loopExit - cRev;
				float a0 = Mathf.Atan2(rad0.z, rad0.x);
				float a1 = Mathf.Atan2(rad1.z, rad1.x);
				float deltaShort = Mathf.DeltaAngle(a0 * 57.29578f, a1 * 57.29578f) * 0.017453292f;
				float sweep = (revSign > 0f)
					? ((deltaShort > 0f) ? deltaShort : (deltaShort + Mathf.PI * 2f))
					: ((deltaShort < 0f) ? deltaShort : (deltaShort - Mathf.PI * 2f));
				_routePath.Add(loopStart);
				int nRev = Mathf.Clamp(Mathf.Max((int)(Mathf.Abs(sweep) * revRadius / 4f), (int)(Mathf.Abs(sweep) * 57.29578f / 0.35f)), 12, 1440);
				for (int k = 1; k <= nRev; k++)
				{
					float aa = a0 + sweep * ((float)k / nRev);
					_routePath.Add(new Vector3(cRev.x + Mathf.Cos(aa) * revRadius, 0f, cRev.z + Mathf.Sin(aa) * revRadius));
				}
			}
			prev = wp;
		}
		_routePath.Add(pts[n - 1]);
		for (int i = 0; i < n; i++)
		{
			int wi = Waypoints.IndexOf(route[i]);
			if (wi >= 0)
			{
				_wpProgress[wi] = _routePath.Closest(new Vector2(pts[i].x, pts[i].z), 0f, _routePath.Length);
			}
		}
		float keepProgress = _pathProgress;
		float fullLen = _routePath.Length;
		if (keepProgress > 1f && keepProgress < fullLen - 1f)
		{
			_pathProgress = _routePath.Closest(new Vector2(AircraftPosition.x, AircraftPosition.z), Mathf.Max(0f, keepProgress - 300f), Mathf.Min(fullLen, keepProgress + 300f));
		}
		else
		{
			_pathProgress = _routePath.Closest(new Vector2(AircraftPosition.x, AircraftPosition.z), 0f, fullLen);
		}
	}

	private RouteSolution SolveRoute(Waypoint active, Vector3 pos)
	{
		RouteSolution result = default(RouteSolution);
		if (active == null)
		{
			result.Heading = Plugin.CfgFixedHD.Value;
			return result;
		}
		Vector3 vector = active.WorldPos;
		vector.y = 0f;
		pos.y = 0f;
		if (active.IsLanding)
		{
			// 先直飞下滑道入口，再沿跑道中心线（带横向修正）飞向接地点。
			Vector3 dir = LandingDirection(active);
			float length = Mathf.Max(200f, active.GlideLengthM);
			Vector3 start = vector - dir * length;
			float along = Vector3.Dot(vector - pos, dir);
			if (along > length)
			{
				result.Heading = RouteMath.CourseTo(pos, start);
			}
			else
			{
				result.Heading = RouteMath.LegCourseWithCorrection(start, vector, pos);
				Vector3 dv = vector - pos;
				dv.y = 0f;
				result.Advance = dv.magnitude <= Mathf.Max(5f, Plugin.CfgPassRadius.Value);
			}
			return result;
		}
		Waypoint previousWaypoint = GetPreviousRoute(active);
		Waypoint nextWaypoint = GetNextWaypoint(active);
		if (nextWaypoint == null)
		{
			result.Heading = RouteMath.CourseTo(pos, vector);
			result.Advance = Vector3.Distance(pos, vector) <= Mathf.Max(5f, Plugin.CfgPassRadius.Value);
			return result;
		}
		int activeIdx = Waypoints.IndexOf(active);
		if (activeIdx <= 0 || previousWaypoint == null)
		{
			// 起点航点：直飞，不做圆弧。
			result.Heading = RouteMath.CourseTo(pos, vector);
			result.Advance = Vector3.Distance(pos, vector) <= Mathf.Max(5f, Plugin.CfgPassRadius.Value);
			return result;
		}
		Vector3 vector2 = previousWaypoint.WorldPos;
		vector2.y = 0f;
		Vector3 vector3 = nextWaypoint.WorldPos;
		vector3.y = 0f;
		Vector3 d = vector - vector2;
		d.y = 0f;
		float magnitude = d.magnitude;
		if (magnitude > 1f)
		{
			d /= magnitude;
		}
		else
		{
			d = Vector3.forward;
		}
		Vector3 d2 = vector3 - vector;
		d2.y = 0f;
		float magnitude2 = d2.magnitude;
		if (magnitude2 > 1f)
		{
			d2 /= magnitude2;
		}
		else
		{
			d2 = d;
		}
		float passDist = Mathf.Max(5f, Plugin.CfgPassRadius.Value);
		float turnAngle = Mathf.Acos(Mathf.Clamp(Vector3.Dot(d, d2), -1f, 1f));
		float desiredRadius = Mathf.Clamp(RouteMath.WaypointRadius(active), 60f, 19000f);
		float radius = desiredRadius;
		RouteMath.Fillet(vector2, vector, vector3, radius, out Vector3 entry, out Vector3 exit, out Vector3 center, out float turnSign, out float angleRad, out bool unusedFilletFits);
		if (angleRad < 0.03f)
		{
			result.Heading = RouteMath.CourseTo(pos, vector3);
			result.Advance = Vector3.Distance(pos, vector) <= passDist;
			return result;
		}
		if (angleRad > 2.6f)
		{
			// 近 180 度：直接过点，不绕圈。
			if (Vector3.Dot(pos - vector, d) < 0f)
			{
				result.Heading = RouteMath.CourseTo(pos, vector);
				result.Advance = Vector3.Distance(pos, vector) <= passDist;
			}
			else
			{
				result.Heading = RouteMath.CourseTo(pos, vector3);
				result.Advance = true;
			}
			return result;
		}
		float activeT = radius * Mathf.Tan(angleRad * 0.5f);
		float prevT = 0f;
		Waypoint prevPrev = GetPreviousRoute(previousWaypoint);
		if (prevPrev != null)
		{
			float rPrev = Mathf.Clamp(RouteMath.WaypointRadius(previousWaypoint), 60f, 19000f);
			prevT = RouteMath.CornerTangent(prevPrev.WorldPos, vector2, vector, rPrev, out float prevAngle, out float prevLegIn, out float prevLegOut);
		}
		float nextT = 0f;
		Waypoint nextNext = GetNextWaypoint(nextWaypoint);
		if (nextNext != null)
		{
			float rNext = Mathf.Clamp(RouteMath.WaypointRadius(nextWaypoint), 60f, 19000f);
			nextT = RouteMath.CornerTangent(vector, vector3, nextNext.WorldPos, rNext, out float nextAngle, out float nextLegIn, out float nextLegOut);
		}
		// 只有相邻弯共享航段真的放不下时才绕路；不再使用 Fillet 的 48% 保守判断。
		bool fits = (prevT + activeT) <= 0.98f * magnitude
			&& (activeT + nextT) <= 0.98f * magnitude2;
		result.Fits = fits;
		if (fits)
		{
			float beforeEntry = Vector3.Dot(pos - entry, d);
			float beforeExit = Vector3.Dot(pos - exit, d2);
			float lead = Mathf.Clamp(AircraftDataReflect.TAS * 1.2f, 150f, 3000f);
			float alongOut = Vector3.Dot(pos - vector, d2);
			if (beforeExit >= 0f)
			{
				result.Heading = RouteMath.LegCourseWithCorrection(vector, vector3, pos);
			}
			else if (beforeEntry >= 0f || (0f - beforeEntry) < lead)
			{
				result.Heading = RouteMath.ArcHeading(center, pos, turnSign, radius);
			}
			else
			{
				result.Heading = RouteMath.LegCourseWithCorrection(vector2, vector, pos);
			}
			// 沿线通过：沿出航向已经越过航点 passDist 米即算通过，而不是飞到航点附近。
			if (beforeExit >= 0f && alongOut >= passDist)
			{
				result.Advance = true;
			}
			else if (alongOut > Mathf.Max(3000f, radius * 3f))
			{
				result.Advance = true;
			}
			return result;
		}
		if (_orbitExitedId == active.Id)
		{
			result.Heading = RouteMath.LegCourseWithCorrection(vector, vector3, pos);
			float alongOut = Vector3.Dot(pos - vector, d2);
			if (alongOut >= passDist || alongOut > Mathf.Max(3000f, radius * 3f))
			{
				result.Advance = true;
				_orbitExitedId = -1;
				_orbitWaypointId = -1;
			}
			return result;
		}
		float naturalSign = Mathf.Sign(Vector3.Cross(d, d2).y);
		if (naturalSign == 0f)
		{
			naturalSign = 1f;
		}
		Vector3 rightVec = new Vector3(d.z, 0f, 0f - d.x) * naturalSign;
		float orbitRadius = radius;
		float runOut = orbitRadius * Mathf.Tan(angleRad * 0.5f);
		Vector3 loopStart = vector + d * runOut;
		Vector3 orbitCenter = loopStart - rightVec * orbitRadius;
		if (Vector3.Dot(pos - vector, d) < runOut)
		{
			result.Heading = RouteMath.LegCourseWithCorrection(vector2, vector, pos);
			return result;
		}
		if (_orbitWaypointId != active.Id)
		{
			_orbitWaypointId = active.Id;
			_orbitStart = Time.unscaledTime;
			_orbitDir = 0f - naturalSign;
			_orbitSweep = 0f;
			_orbitLastHeading = GetAircraftHeading();
		}
		Vector3 vector4 = pos - orbitCenter;
		vector4.y = 0f;
		float magnitude3 = vector4.magnitude;
		if (magnitude3 < 1f)
		{
			result.Heading = RouteMath.CourseTo(pos, vector + d * 100f);
			return result;
		}
		Vector3 vector5 = new Vector3(vector4.z, 0f, 0f - vector4.x) * _orbitDir / magnitude3;
		Vector3 vector6 = vector4 / magnitude3;
		Vector3 vector7 = vector5 + vector6 * Mathf.Clamp((orbitRadius - magnitude3) * 0.01f, -0.6f, 0.6f);
		result.Heading = Mathf.Atan2(vector7.x, vector7.z) * 57.29578f;
		result.Orbit = true;
		float dHeading = Mathf.DeltaAngle(_orbitLastHeading, result.Heading);
		if (Mathf.Abs(dHeading) < 35f)
		{
			_orbitSweep += Mathf.Abs(dHeading);
		}
		_orbitLastHeading = result.Heading;
		float outboundCourse = RouteMath.CourseTo(vector, vector3);
		bool aligned = Mathf.Abs(Mathf.DeltaAngle(result.Heading, outboundCourse)) < 14f;
		bool sweptEnough = _orbitSweep > 300f;
		bool timedOut = Time.unscaledTime - _orbitStart > 25f;
		if ((aligned && Time.unscaledTime - _orbitStart > 2f) || sweptEnough || timedOut)
		{
			_orbitExitedId = active.Id;
			_orbitWaypointId = -1;
			_orbitSweep = 0f;
			result.Heading = RouteMath.LegCourseWithCorrection(vector, vector3, pos);
		}
		return result;
	}
	private void UpdateWaypointDistances()
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		foreach (Waypoint waypoint in Waypoints)
		{
			Vector3 val = waypoint.WorldPos - CurrentCenter;
			waypoint.DistanceM = val.magnitude;
			waypoint.BearingDeg = Mathf.Atan2(val.x, val.z) * 57.29578f;
		}
	}

	public void Rescan()
	{
		SpawnEntries.Clear();
		AirportEntries.Clear();
		TargetEntries.Clear();
		CustomEntries.Clear();
		AiEntries.Clear();
		PlayerEntries.Clear();
		try
		{
			ScanSpawnPoints();
			ScanAirports();
			ScanCustomOBJs();
			ScanTargets();
			ScanAircraft();
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning((object)("Rescan: " + ex.Message));
		}
	}

	private void ScanAircraft()
	{
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Expected Obj, but got Unknown
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			FlightSceneScript instance = FlightSceneScript.Instance;
			if ((Object)(object)instance == (Object)null || (Object)(object)instance.AircraftContainer == (Object)null)
			{
				return;
			}
			Component localAircraft = GetLocalAircraft();
			foreach (Transform item2 in instance.AircraftContainer)
			{
				Transform val = item2;
				if ((Object)(object)val == (Object)null)
				{
					continue;
				}
				AircraftScript componentInChildren = ((Component)val).GetComponentInChildren<AircraftScript>(true);
				if ((Object)(object)componentInChildren == (Object)null || (Object)(object)componentInChildren == (Object)(object)localAircraft)
				{
					continue;
				}
				PartScript mainCockpit = componentInChildren.MainCockpit;
				if (!((Object)(object)mainCockpit == (Object)null))
				{
					bool flag = (Object)(object)((Component)componentInChildren).GetComponent<AiControlledAircraftScript>() != (Object)null;
					string text = ((componentInChildren.Aircraft != null) ? componentInChildren.Aircraft.Name : "?");
					MinimapEntry item = new MinimapEntry
					{
						Transform = ((Component)mainCockpit).transform,
						WorldPos = ((Component)mainCockpit).transform.position,
						Category = MinimapCategory.Target,
						Label = (flag ? "AI " : "PLR ") + text
					};
					if (flag)
					{
						AiEntries.Add(item);
					}
					else
					{
						PlayerEntries.Add(item);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogDebug((object)("ScanAircraft: " + ex.Message));
		}
	}

	private void ScanSpawnPoints()
	{
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			object flightSceneInstance = GetFlightSceneInstance();
			if (flightSceneInstance == null)
			{
				return;
			}
			object obj = _pFlightSceneStartLocationMgr?.GetValue(flightSceneInstance);
			if (obj == null)
			{
				return;
			}
			object obj2 = null;
			Type type = obj.GetType();
			PropertyInfo property = type.GetProperty("Locations");
			if (property != null)
			{
				obj2 = property.GetValue(obj);
			}
			else
			{
				FieldInfo fieldInfo = type.GetField("Locations", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) ?? type.GetField("_locations", BindingFlags.Instance | BindingFlags.NonPublic);
				if (fieldInfo != null)
				{
					obj2 = fieldInfo.GetValue(obj);
				}
			}
			if (!(obj2 is IEnumerable enumerable))
			{
				return;
			}
			Vector3 floatingOriginOffset = GetFloatingOriginOffset();
			foreach (object item in enumerable)
			{
				if (item != null)
				{
					Type type2 = item.GetType();
					if ((type2.GetField("Position")?.GetValue(item) ?? type2.GetProperty("Position")?.GetValue(item)) is Vector3 val)
					{
						object obj3 = type2.GetProperty("Id")?.GetValue(item) ?? type2.GetField("Id")?.GetValue(item);
						SpawnEntries.Add(new MinimapEntry
						{
							WorldPos = val - floatingOriginOffset,
							Category = MinimapCategory.SpawnPoint,
							Label = ((obj3 as string) ?? "Spawn")
						});
					}
				}
			}
		}
		catch
		{
		}
	}

	private void ScanAirports()
	{
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		string[] array = SplitLower(Plugin.CfgAirportKeywords.Value);
		if (array.Length == 0)
		{
			return;
		}
		MeshRenderer[] array2 = Object.FindObjectsByType<MeshRenderer>((FindObjectsSortMode)0);
		foreach (MeshRenderer val in array2)
		{
			if ((Object)(object)val == (Object)null || !((Component)val).gameObject.activeInHierarchy)
			{
				continue;
			}
			string text = ((Object)((Component)val).gameObject).name.ToLowerInvariant();
			bool flag = false;
			for (int j = 0; j < array.Length; j++)
			{
				if (text.Contains(array[j]))
				{
					flag = true;
					break;
				}
			}
			if (flag)
			{
				List<MinimapEntry> airportEntries = AirportEntries;
				MinimapEntry minimapEntry = new MinimapEntry
				{
					Transform = ((Component)val).transform
				};
				Bounds bounds = ((Renderer)val).bounds;
				minimapEntry.WorldPos = bounds.center;
				minimapEntry.Category = MinimapCategory.Airport;
				minimapEntry.Label = ((Object)((Component)val).gameObject).name;
				airportEntries.Add(minimapEntry);
			}
		}
	}

	private void ScanCustomOBJs()
	{
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		string[] array = SplitLower(Plugin.CfgCustomOBJPrefix.Value);
		if (array.Length == 0)
		{
			return;
		}
		Transform[] array2 = Object.FindObjectsByType<Transform>((FindObjectsSortMode)0);
		foreach (Transform val in array2)
		{
			if ((Object)(object)val == (Object)null || !((Component)val).gameObject.activeInHierarchy)
			{
				continue;
			}
			string text = ((Object)((Component)val).gameObject).name.ToLowerInvariant();
			bool flag = false;
			for (int j = 0; j < array.Length; j++)
			{
				if (text.Contains(array[j]))
				{
					flag = true;
					break;
				}
			}
			if (flag)
			{
				Vector3 worldPos = val.position;
				MeshFilter componentInChildren = ((Component)val).GetComponentInChildren<MeshFilter>();
				if ((Object)(object)componentInChildren != (Object)null && (Object)(object)componentInChildren.sharedMesh != (Object)null)
				{
					Transform transform = ((Component)componentInChildren).transform;
					Bounds bounds = componentInChildren.sharedMesh.bounds;
					worldPos = transform.TransformPoint(bounds.center);
				}
				CustomEntries.Add(new MinimapEntry
				{
					Transform = val,
					WorldPos = worldPos,
					Category = MinimapCategory.CustomOBJ,
					Label = ((Object)((Component)val).gameObject).name
				});
			}
		}
	}

	private void ScanTargets()
	{
		//IL_02bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c6: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			object flightSceneInstance = GetFlightSceneInstance();
			if (flightSceneInstance != null)
			{
				object obj = _pFlightSceneTargetRegistry?.GetValue(flightSceneInstance);
				if (obj != null)
				{
					Type type = obj.GetType();
					object obj2 = null;
					string[] array = new string[4] { "All", "Targets", "RegisteredTargets", "Entries" };
					foreach (string name in array)
					{
						PropertyInfo property = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
						if (property != null)
						{
							obj2 = property.GetValue(obj);
							break;
						}
					}
					if (obj2 == null)
					{
						FieldInfo fieldInfo = type.GetField("_targets", BindingFlags.Instance | BindingFlags.NonPublic) ?? type.GetField("_allTargets", BindingFlags.Instance | BindingFlags.NonPublic);
						if (fieldInfo != null)
						{
							obj2 = fieldInfo.GetValue(obj);
						}
					}
					if (obj2 is IEnumerable enumerable)
					{
						foreach (object item in enumerable)
						{
							if (item == null)
							{
								continue;
							}
							Component val = (Component)((item is Component) ? item : null);
							if ((Object)(object)val == (Object)null)
							{
								PropertyInfo propertyInfo = item.GetType().GetProperty("Transform") ?? item.GetType().GetProperty("Target");
								if (propertyInfo != null)
								{
									object value = propertyInfo.GetValue(item);
									val = (Component)((value is Component) ? value : null);
								}
							}
							if ((Object)(object)val != (Object)null)
							{
								TargetEntries.Add(new MinimapEntry
								{
									Transform = val.transform,
									WorldPos = val.transform.position,
									Category = MinimapCategory.Target,
									Label = ((Object)val.gameObject).name
								});
							}
						}
					}
				}
			}
		}
		catch
		{
		}
		if (TargetEntries.Count != 0 || !(_tAircraft != null))
		{
			return;
		}
		try
		{
			Component localAircraft = GetLocalAircraft();
			Object[] array2 = Object.FindObjectsByType(_tAircraft, (FindObjectsSortMode)0);
			foreach (Object val2 in array2)
			{
				if (!(val2 == (Object)null))
				{
					Component val3 = (Component)(object)((val2 is Component) ? val2 : null);
					if (!((Object)(object)val3 == (Object)null) && !((Object)(object)val3 == (Object)(object)localAircraft))
					{
						TargetEntries.Add(new MinimapEntry
						{
							Transform = val3.transform,
							WorldPos = val3.transform.position,
							Category = MinimapCategory.Target,
							Label = ((Object)val3.gameObject).name
						});
					}
				}
			}
		}
		catch
		{
		}
	}

	private static string[] SplitLower(string s)
	{
		if (string.IsNullOrWhiteSpace(s))
		{
			return new string[0];
		}
		string[] array = s.Split(',', StringSplitOptions.None);
		List<string> list = new List<string>();
		string[] array2 = array;
		foreach (string text in array2)
		{
			string text2 = text.Trim().ToLowerInvariant();
			if (text2.Length > 0)
			{
				list.Add(text2);
			}
		}
		return list.ToArray();
	}

	public MinimapRenderer()
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
	}

	static MinimapRenderer()
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
	}
}
