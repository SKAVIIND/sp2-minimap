using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace SP2Minimap;

public partial class MinimapGui
{
	private bool _navEditMode;

	private int _dataTab;

	private Vector2 _navScroll;

	private Rect _navPanelRect;

	private NavPointData _selNavPoint;

	private NavPointData _navPropPoint;

	private Rect _navPropRect;

	private Vector2 _navPropPos;

	private Vector2 _navPropScroll;

	private Vector2 _navPropDragStart;

	private bool _navPropDragging;

	private NavPointData _navBufPoint;

	private string _navCodeBuf = "";

	private string _navNameBuf = "";

	private string _navElevBuf = "";

	private string _navFreqBuf = "";

	private string _navRwyHdgBuf = "";

	private string _navRwyLenBuf = "";

	private string _navGlideAngleBuf = "";

	private string _navGlideLenBuf = "";

	private string _navGroupRenameBuf = "";

	private string _navRouteNameBuf = "";

	private string _navTmaNameBuf = "";

	private string _navTmaRenameBuf = "";

	private string _navStatus = "";

	private string _navUrl = "";

	private List<string> _navFiles = new List<string>();

	private float _navFilesAt;

	private int _placeNavKind = -1;

	private NavPointData _dragNavPoint;

	private NavPointData _dragNavDir;

	private Vector2 _lastNavMouse;

	private readonly List<NavPointData> _packSel = new List<NavPointData>();

	private string _selTma = "";

	private string _selProc = "";

	private string _navProcNameBuf = "";

	private string _navProcType = "ARR";

	private string _navProcAirportBuf = "";

	private string _navProcTmaBuf = "";

	private List<NavPointData> _conflictList;

	private string _conflictPurpose;

	private Vector2 _conflictClick;

	private bool _saveRouteDialog;

	private int _saveRouteGroup;

	private string _saveRouteName = "";

	private Texture2D _airportTex;

	private Texture2D _vorTex;

	private Texture2D _ndbTex;

	private Texture2D _vortacTex;

	private Texture2D _fixTex;

	private Texture2D _landingTex;

	// ---------------- 鍥炬爣 ----------------

	private void InitNavTextures()
	{
		_airportTex = MakeNavIcon(56, delegate(Texture2D t, Color c)
		{
			float num = 26f;
			for (int i = 0; i < 6; i++)
			{
				float num2 = (float)i / 6f * (float)Math.PI * 2f;
				int x = 28 + Mathf.RoundToInt(Mathf.Cos(num2) * num);
				int y = 28 + Mathf.RoundToInt(Mathf.Sin(num2) * num);
				IconLineW(t, 28, 28, x, y, c, 3);
			}
			IconRing(t, 28, 28, 20, c);
			// runway bars
			IconLineW(t, 18, 28, 38, 28, c, 4);
			IconLineW(t, 18, 32, 38, 32, c, 4);
		});
		_vorTex = MakeNavIcon(48, delegate(Texture2D t, Color c)
		{
			IconHex(t, 24, 24, 19, c);
			IconDot(t, 24, 24, 5, c);
		});
		_vortacTex = MakeNavIcon(48, delegate(Texture2D t, Color c)
		{
			IconHex(t, 24, 24, 19, c);
			IconDot(t, 24, 24, 5, c);
			IconRect(t, 16, 16, 16, 16, c);
		});
		_ndbTex = MakeNavIcon(48, delegate(Texture2D t, Color c)
		{
			IconDot(t, 24, 24, 5, c);
			for (int i = 0; i < 36; i++)
			{
				if (i % 4 < 2)
				{
					float num = (float)i / 36f * (float)Math.PI * 2f;
					int x = 24 + Mathf.RoundToInt(Mathf.Cos(num) * 17f);
					int y = 24 + Mathf.RoundToInt(Mathf.Sin(num) * 17f);
					IconDot(t, x, y, 2, c);
				}
			}
		});
		_fixTex = MakeNavIcon(48, delegate(Texture2D t, Color c)
		{
			IconLineW(t, 24, 7, 10, 38, c, 3);
			IconLineW(t, 24, 7, 38, 38, c, 3);
			IconLineW(t, 10, 38, 38, 38, c, 3);
		});
		_landingTex = MakeNavIcon(48, delegate(Texture2D t, Color c)
		{
			IconLineW(t, 8, 24, 38, 24, c, 5);
			IconLineW(t, 12, 15, 12, 33, c, 3);
			IconLineW(t, 17, 15, 17, 33, c, 3);
			IconLineW(t, 29, 15, 40, 24, c, 3);
			IconLineW(t, 29, 33, 40, 24, c, 3);
		});
	}

	private static Texture2D MakeNavIcon(int size, Action<Texture2D, Color> draw)
	{
		Texture2D texture2D = new Texture2D(size, size, (TextureFormat)4, false);
		for (int i = 0; i < size; i++)
		{
			for (int j = 0; j < size; j++)
			{
				texture2D.SetPixel(j, i, Color.clear);
			}
		}
		draw(texture2D, Color.white);
		texture2D.Apply();
		return texture2D;
	}

	private static void IconSet(Texture2D t, int x, int y, Color c)
	{
		if (x >= 0 && y >= 0 && x < t.width && y < t.height)
		{
			t.SetPixel(x, y, c);
		}
	}

	private static void IconDot(Texture2D t, int cx, int cy, int r, Color c)
	{
		for (int i = -r; i <= r; i++)
		{
			for (int j = -r; j <= r; j++)
			{
				if (i * i + j * j <= r * r + 1)
				{
					IconSet(t, cx + i, cy + j, c);
				}
			}
		}
	}

	private static void IconLine(Texture2D t, int x0, int y0, int x1, int y1, Color c)
	{
		int num = Mathf.Abs(x1 - x0);
		int num2 = Mathf.Abs(y1 - y0);
		int num3 = ((x0 < x1) ? 1 : (-1));
		int num4 = ((y0 < y1) ? 1 : (-1));
		int num5 = num - num2;
		while (true)
		{
			IconSet(t, x0, y0, c);
			if (x0 == x1 && y0 == y1)
			{
				break;
			}
			int num6 = num5 * 2;
			if (num6 > -num2)
			{
				num5 -= num2;
				x0 += num3;
			}
			if (num6 < num)
			{
				num5 += num;
				y0 += num4;
			}
		}
	}

	private static void IconLineW(Texture2D t, int x0, int y0, int x1, int y1, Color c, int width = 3)
	{
		int num = Mathf.Max(1, width);
		int num2 = num / 2;
		for (int i = -num2; i <= num2; i++)
		{
			for (int j = -num2; j <= num2; j++)
			{
				IconLine(t, x0 + i, y0 + j, x1 + i, y1 + j, c);
			}
		}
	}

	private static void IconRing(Texture2D t, int cx, int cy, int r, Color c)
	{
		for (int i = 0; i < 360; i += 8)
		{
			float num = (float)i * ((float)Math.PI / 180f);
			IconDot(t, cx + Mathf.RoundToInt(Mathf.Cos(num) * r), cy + Mathf.RoundToInt(Mathf.Sin(num) * r), 1, c);
		}
	}

	private static void IconHex(Texture2D t, int cx, int cy, int r, Color c)
	{
		for (int i = 0; i < 6; i++)
		{
			float num = (float)i / 6f * (float)Math.PI * 2f + (float)Math.PI / 6f;
			float num2 = (float)(i + 1) / 6f * (float)Math.PI * 2f + (float)Math.PI / 6f;
			IconLineW(t, cx + Mathf.RoundToInt(Mathf.Cos(num) * r), cy + Mathf.RoundToInt(Mathf.Sin(num) * r), cx + Mathf.RoundToInt(Mathf.Cos(num2) * r), cy + Mathf.RoundToInt(Mathf.Sin(num2) * r), c, 3);
		}
	}

	private static void IconRect(Texture2D t, int x0, int y0, int w, int h, Color c)
	{
		IconLineW(t, x0, y0, x0 + w, y0, c, 3);
		IconLineW(t, x0, y0 + h, x0 + w, y0 + h, c, 3);
		IconLineW(t, x0, y0, x0, y0 + h, c, 3);
		IconLineW(t, x0 + w, y0, x0 + w, y0 + h, c, 3);
	}

	private Texture2D NavIcon(NavPointData p)
	{
		if (p.IsAirport())
		{
			return _airportTex;
		}
		if (p.IsLandingPoint())
		{
			return _landingTex;
		}
		switch (p.kind)
		{
		case "VOR":
			return _vorTex;
		case "VORTAC":
			return _vortacTex;
		case "DME":
			return _vorTex;
		case "NDB":
			return _ndbTex;
		default:
			return _fixTex;
		}
	}

	private static Color NavColor(NavPointData p)
	{
		if (p.IsAirport())
		{
			return new Color(0.55f, 0.85f, 1f, 1f);
		}
		if (p.IsLandingPoint())
		{
			return new Color(1f, 0.65f, 0.2f, 1f);
		}
		return p.kind switch
		{
			"VOR" => new Color(0.55f, 1f, 0.75f, 1f), 
			"VORTAC" => new Color(0.55f, 1f, 0.75f, 1f), 
			"DME" => new Color(0.55f, 1f, 0.75f, 1f), 
			"NDB" => new Color(1f, 0.8f, 0.45f, 1f), 
			_ => new Color(0.95f, 0.95f, 0.95f, 1f), 
		};
	}

	// ---------------- 缁樺埗 ----------------

	private void DrawNavData(MinimapRenderer r, Vector3 center, float range, float heading)
	{
		if (!Plugin.CfgShowNavData.Value)
		{
			return;
		}
		if (_airportTex == null)
		{
			InitNavTextures();
		}
		NavDataStore.EnsureLoaded();
		bool showAirport = Plugin.CfgShowNavAirport.Value;
		bool showLanding = Plugin.CfgShowNavLanding.Value;
		bool showNavaid = Plugin.CfgShowNavNavaid.Value;
		bool showFix = Plugin.CfgShowNavFix.Value;
		Vector3 floatingOriginOffset = r.GetFloatingOriginOffset();
		float num = Mathf.Clamp(_rect.width / 1200f, 0.8f, 1.6f) * Plugin.CfgWaypointIconScale.Value;
		foreach (NavGroupData group in NavDataStore.Groups)
		{
			if (group == null || !group.visible || group.points == null)
			{
				continue;
			}
			foreach (NavPointData point in group.points)
			{
				if (point == null)
				{
					continue;
				}
				bool forceShow = _navEditMode && (_selNavPoint == point || _packSel.Contains(point));
				if (!forceShow)
				{
					if (point.IsAirport())
					{
						if (!showAirport)
						{
							continue;
						}
					}
					else if (point.IsLandingPoint())
					{
						if (!showLanding)
						{
							continue;
						}
					}
					else if (point.IsNavaid())
					{
						if (!showNavaid)
						{
							continue;
						}
					}
					else if (!showFix)
					{
						continue;
					}
				}
				Vector3 world = new Vector3(point.x, point.elevation, point.z) - floatingOriginOffset;
				Vector3 vector = world - center;
				if (vector.sqrMagnitude > range * range * 4f)
				{
					continue;
				}
				Vector2 vector2 = WorldToMap(world, center, range, heading);
				float num2 = _rect.x + _rect.width * 0.5f + vector2.x;
				float num3 = _rect.y + _rect.height * 0.5f + vector2.y;
				if (!_rect.Contains(new Vector2(num2, num3)))
				{
					continue;
				}
				Texture2D texture2D = NavIcon(point);
				float num4 = (point.IsAirport() ? 18f : 14f) * 2.5f * num;
				Color color = NavColor(point);
				bool flag = _navEditMode && _selNavPoint == point;
				bool flag2 = _packSel.Contains(point);
				Color color2 = GUI.color;
				if (flag || flag2)
				{
					float num5 = num4 + 12f;
					GUI.color = (flag2 ? new Color(1f, 0.85f, 0.2f, 0.9f) : new Color(0.3f, 0.95f, 1f, 0.9f));
					GUI.DrawTexture(new Rect(num2 - num5 * 0.5f, num3 - num5 * 0.5f, num5, num5), (Texture)(object)_dotTex);
				}
				Matrix4x4 oldMatrix = GUI.matrix;
				if (point.IsLandingPoint())
				{
					RunwayData runway = point.runways.FirstOrDefault();
					float th = ((runway != null) ? runway.heading : 0f);
					float phi = (Plugin.CfgRotateWithHeading.Value ? heading : 0f);
					float rad = (th - phi) * ((float)Math.PI / 180f);
					float ang = Mathf.Atan2(0f - Mathf.Cos(rad), Mathf.Sin(rad)) * 57.29578f;
					GUIUtility.RotateAroundPivot(ang, new Vector2(num2, num3));
				}
				GUI.color = new Color(0f, 0f, 0f, 0.55f);
				GUI.DrawTexture(new Rect(num2 - num4 * 0.5f - 2f, num3 - num4 * 0.5f - 2f, num4 + 4f, num4 + 4f), (Texture)(object)texture2D);
				GUI.color = color;
				GUI.DrawTexture(new Rect(num2 - num4 * 0.5f, num3 - num4 * 0.5f, num4, num4), (Texture)(object)texture2D);
				GUI.matrix = oldMatrix;
				GUI.color = color2;
				if (point.IsLandingPoint() && point.hasDir)
				{
					Vector3 dirWorld = new Vector3(point.dirX, point.elevation, point.dirZ) - floatingOriginOffset;
					Vector2 vector3 = WorldToMap(dirWorld, center, range, heading);
					float dirX = _rect.x + _rect.width * 0.5f + vector3.x;
					float dirY = _rect.y + _rect.height * 0.5f + vector3.y;
					Vector2 vector4 = new Vector2(num2, num3);
					Vector2 rawDir = new Vector2(dirX, dirY);
					if (_rect.Contains(vector4))
					{
						bool clipped = !_rect.Contains(rawDir);
						Vector2 vector5 = ClampHandlePoint(vector4, rawDir);
						Color dirCol = new Color(0.45f, 1f, 0.55f, 0.95f);
						DrawSolidLine(vector4, vector5, new Color(0f, 0f, 0f, 0.55f), 4.5f);
						DrawSolidLine(vector4, vector5, dirCol, 2f);
						Vector2 vector6 = vector5 - vector4;
						float magnitude = vector6.magnitude;
						if (magnitude > 20f)
						{
							Vector2 vector7 = vector6 / magnitude;
							Vector2 vector8 = new Vector2(0f - vector7.y, vector7.x);
							Vector2 vector9 = vector5 - vector7 * 8f;
							DrawSolidLine(vector9, vector9 - vector7 * 12f + vector8 * 5.5f, dirCol, 2.2f);
							DrawSolidLine(vector9, vector9 - vector7 * 12f - vector8 * 5.5f, dirCol, 2.2f);
						}
						Color oldGui2 = GUI.color;
						GUI.color = new Color(0f, 0f, 0f, 0.8f);
						GUI.DrawTexture(new Rect(vector5.x - 10f, vector5.y - 10f, 20f, 20f), (Texture)(object)_dotTex);
						GUI.color = dirCol;
						GUI.DrawTexture(new Rect(vector5.x - 7f, vector5.y - 7f, 14f, 14f), (Texture)(object)_dotTex);
						if (clipped)
						{
							FrameRect(new Rect(vector5.x - 8f, vector5.y - 8f, 16f, 16f), dirCol, 1.5f);
						}
						GUI.color = oldGui2;
					}
				}
				if (Plugin.CfgShowNavLabels.Value || flag)
				{
					if (_wpStyle == null)
					{
						_wpStyle = new GUIStyle(GUI.skin.label);
						_wpStyle.fontSize = 11;
						_wpStyle.fontStyle = (FontStyle)1;
					}
					string text = (point.IsLandingPoint() ? (string.IsNullOrEmpty(point.name) ? (point.parent + " RWY" + point.designator) : point.name) : point.code);
					if (string.IsNullOrEmpty(text))
					{
						text = "?";
					}
					Color color3 = _wpStyle.normal.textColor;
					_wpStyle.normal.textColor = (flag ? Color.white : color);
					_wpStyle.fontSize = 11;
					float labelX = Mathf.Clamp(num2 + num4 * 0.5f + 3f, _rect.x + 2f, Mathf.Max(_rect.x + 2f, _rect.xMax - 130f));
					float labelY1 = Mathf.Clamp(num3 - 11f, _rect.y + 2f, Mathf.Max(_rect.y + 2f, _rect.yMax - 21f));
					GUI.Label(new Rect(labelX, labelY1, 126f, 20f), text, _wpStyle);
					float labelY2 = Mathf.Clamp(num3 + 9f, _rect.y + 2f, Mathf.Max(_rect.y + 2f, _rect.yMax - 21f));
					if (point.IsNavaid() && point.frequency > 0f)
					{
						GUI.Label(new Rect(labelX, labelY2, 126f, 20f), point.frequency.ToString("0.00"), _wpStyle);
					}
					else if (flag && (!string.IsNullOrEmpty(point.name) || point.terminal.Length == 4))
					{
						string sub = point.name;
						if (point.terminal.Length == 4)
						{
							sub = sub + "  TMA " + point.terminal;
						}
						GUI.Label(new Rect(labelX, labelY2, 206f, 20f), sub, _wpStyle);
					}
					_wpStyle.fontSize = 11;
					_wpStyle.normal.textColor = color3;
				}
			}
		}
	}

	// ---------------- 杈撳叆 ----------------

	private bool HandleNavInput(Event e, Vector2 mp)
	{
		if (!_navEditMode || !Plugin.IsFullscreen || e == null || (Object)Plugin.Renderer == (Object)null)
		{
			return false;
		}
		if (_navPanelRect.Contains(mp) || (_navPropPoint != null && _navPropRect.Contains(mp)) || mp.y < 42f || (Plugin.GuiVisible && _panelRect.Contains(mp)) || (_propertyWaypoint != null && _propertyRect.Contains(mp)))
		{
			return false;
		}
		if ((_legendOpen && _legendRect.Contains(mp)) || (!_legendOpen && _legendTabRect.Contains(mp)))
		{
			return false;
		}
		if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Delete && _selNavPoint != null)
		{
			NavGroupData group = NavDataStore.GroupOf(_selNavPoint);
			NavDataStore.MarkUndo();
			NavDataStore.RemovePoint(group, _selNavPoint);
			_selNavPoint = null;
			_navStatus = "deleted (unsaved)";
			e.Use();
			return true;
		}
		if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape && _placeNavKind >= 0)
		{
			_placeNavKind = -1;
			_navStatus = "placement cancelled";
			e.Use();
			return true;
		}
		bool control = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
		if (e.type == EventType.MouseDown && e.button == 1 && _rect.Contains(mp))
		{
			NavPointData navPointAtScreen = GetNavPointAtScreen(mp);
			if (navPointAtScreen != null)
			{
				if (control)
				{
					NavGroupData navGroupData = NavDataStore.GroupOf(navPointAtScreen);
					if (navGroupData != NavDataStore.Active)
					{
						_navStatus = "point belongs to " + ((navGroupData != null) ? navGroupData.name : "?") + ", switch group first";
					}
					else if (_packSel.Contains(navPointAtScreen))
					{
						_packSel.Remove(navPointAtScreen);
						_navStatus = "TMA pack selection: " + _packSel.Count;
					}
					else
					{
						_packSel.Add(navPointAtScreen);
						_navStatus = "TMA pack selection: " + _packSel.Count;
					}
				}
				else
				{
					OpenNavProperty(navPointAtScreen, mp);
				}
				e.Use();
				return true;
			}
		}
		if (e.type == EventType.MouseDown && e.button == 0 && _rect.Contains(mp))
		{
			NavPointData navDirAtScreen = GetNavDirAtScreen(mp);
			if (navDirAtScreen != null)
			{
				Plugin.Log.LogInfo((object)("[NAV] dir grab " + navDirAtScreen.code));
				NavDataStore.MarkUndo();
				SelectNavPoint(navDirAtScreen);
				_dragNavDir = navDirAtScreen;
				_lastNavMouse = mp;
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				e.Use();
				return true;
			}
			NavPointData navPointAtScreen2 = GetNavPointAtScreen(mp);
			if (navPointAtScreen2 != null)
			{
				NavDataStore.MarkUndo();
				SelectNavPoint(navPointAtScreen2);
				_dragNavPoint = navPointAtScreen2;
				_lastNavMouse = mp;
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				e.Use();
				return true;
			}
			if (_placeNavKind >= 0)
			{
				PlaceNavPoint(mp, _placeNavKind);
				e.Use();
				return true;
			}
		}
		if (e.type == EventType.MouseDrag && _dragNavDir != null)
		{
			MinimapRenderer renderer = Plugin.Renderer;
			if ((Object)(object)renderer != (Object)null)
			{
				Vector2 mouseMap = mp;
				Vector3 mouseWorld = ScreenToWorldXZ(mouseMap, renderer);
				Vector3 flat = mouseWorld - new Vector3(_dragNavDir.x, 0f, _dragNavDir.z);
				flat.y = 0f;
				if (flat.sqrMagnitude > 0.01f && !float.IsNaN(flat.x) && !float.IsNaN(flat.z) && !float.IsInfinity(flat.x) && !float.IsInfinity(flat.z))
				{
					float len = Mathf.Clamp(Mathf.Sqrt((_dragNavDir.dirX - _dragNavDir.x) * (_dragNavDir.dirX - _dragNavDir.x) + (_dragNavDir.dirZ - _dragNavDir.z) * (_dragNavDir.dirZ - _dragNavDir.z)), 300f, 2000f);
					if (!float.IsNaN(len) && !float.IsInfinity(len))
					{
						flat.Normalize();
						_dragNavDir.dirX = _dragNavDir.x + flat.x * len;
						_dragNavDir.dirZ = _dragNavDir.z + flat.z * len;
					}
				}
			}
			RunwayData runwayData = _dragNavDir.runways.FirstOrDefault();
			if (runwayData != null)
			{
				runwayData.heading = Mathf.Atan2(_dragNavDir.dirX - _dragNavDir.x, _dragNavDir.dirZ - _dragNavDir.z) * 57.29578f;
				if (runwayData.heading < 0f)
				{
					runwayData.heading += 360f;
				}
				_navRwyHdgBuf = runwayData.heading.ToString("F0");
			}
			NavDataStore.Dirty = true;
			_navStatus = "landing direction (unsaved)";
			_lastNavMouse = mp;
			Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
			e.Use();
			return true;
		}
		if (e.type == EventType.MouseDrag && _dragNavPoint != null)
		{
			NavGroupData group = NavDataStore.GroupOf(_dragNavPoint);
			if (group != null)
			{
				Vector3 vector = ScreenDeltaToWorld(mp - _lastNavMouse, Plugin.Renderer.CurrentHeading);
				_dragNavPoint.x += vector.x;
				_dragNavPoint.z += vector.z;
				if (_dragNavPoint.IsLandingPoint() && _dragNavPoint.hasDir)
				{
					_dragNavPoint.dirX += vector.x;
					_dragNavPoint.dirZ += vector.z;
				}
				if (_dragNavPoint.IsAirport())
				{
					foreach (NavPointData child in group.points)
					{
						if (child != null && child.IsLandingPoint() && child.parent == _dragNavPoint.code)
						{
							child.x += vector.x;
							child.z += vector.z;
							if (child.hasDir)
							{
								child.dirX += vector.x;
								child.dirZ += vector.z;
							}
						}
					}
				}
				if (_dragNavPoint.IsLandingPoint())
				{
					Vector3 offset2 = Plugin.Renderer.GetFloatingOriginOffset();
					Vector3 local = new Vector3(_dragNavPoint.x - offset2.x, 0f, _dragNavPoint.z - offset2.z);
					_dragNavPoint.elevation = Plugin.Renderer.SampleGroundHeight(local);
					_navElevBuf = _dragNavPoint.elevation.ToString("F0");
				}
				NavDataStore.Dirty = true;
				_navStatus = "moved (unsaved)";
			}
			_lastNavMouse = mp;
			Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
			e.Use();
			return true;
		}
		if (e.type == EventType.MouseUp && (_dragNavPoint != null || _dragNavDir != null))
		{
			_dragNavPoint = null;
			_dragNavDir = null;
			e.Use();
			return true;
		}
		return false;
	}

	private void SelectNavPoint(NavPointData p)
	{
		_selNavPoint = p;
		if (p != null && _navBufPoint != p)
		{
			_navBufPoint = p;
			_navCodeBuf = p.code;
			_navNameBuf = p.name;
			_navElevBuf = p.elevation.ToString("F0");
			_navFreqBuf = p.frequency.ToString("F2");
			RunwayData runwayData = p.runways.FirstOrDefault();
			_navRwyHdgBuf = ((runwayData != null) ? runwayData.heading.ToString("F0") : "0");
			_navRwyLenBuf = ((runwayData != null) ? runwayData.length.ToString("F0") : "1200");
			_navGlideAngleBuf = p.glideAngle.ToString("F1");
			_navGlideLenBuf = p.glideLength.ToString("F0");
		}
	}

	private List<NavPointData> GetNavPointCandidatesAtScreen(Vector2 mp, float px)
	{
		List<NavPointData> list = new List<NavPointData>();
		if (!Plugin.CfgShowNavData.Value || (Object)Plugin.Renderer == (Object)null)
		{
			return list;
		}
		foreach (NavGroupData group in NavDataStore.Groups)
		{
			if (group == null || !group.visible || group.points == null)
			{
				continue;
			}
			foreach (NavPointData point in group.points)
			{
				if (point == null)
				{
					continue;
				}
				Vector3 world = new Vector3(point.x, point.elevation, point.z) - Plugin.Renderer.GetFloatingOriginOffset();
				Vector2 vector = WorldToMap(world, Plugin.Renderer.CurrentCenter, Plugin.CfgRangeM.Value, Plugin.Renderer.CurrentHeading);
				float num = _rect.x + _rect.width * 0.5f + vector.x;
				float num2 = _rect.y + _rect.height * 0.5f + vector.y;
				float num3 = num - mp.x;
				float num4 = num2 - mp.y;
				if (num3 * num3 + num4 * num4 <= px * px)
				{
					list.Add(point);
				}
			}
		}
		list.Sort((NavPointData a, NavPointData b) => ScreenDistance2(a, mp).CompareTo(ScreenDistance2(b, mp)));
		return list;
	}

	private float ScreenDistance2(NavPointData point, Vector2 mp)
	{
		Vector3 world = new Vector3(point.x, point.elevation, point.z) - Plugin.Renderer.GetFloatingOriginOffset();
		Vector2 vector = WorldToMap(world, Plugin.Renderer.CurrentCenter, Plugin.CfgRangeM.Value, Plugin.Renderer.CurrentHeading);
		float num = _rect.x + _rect.width * 0.5f + vector.x - mp.x;
		float num2 = _rect.y + _rect.height * 0.5f + vector.y - mp.y;
		return num * num + num2 * num2;
	}

	private NavPointData GetNavPointAtScreen(Vector2 mp)
	{
		List<NavPointData> navPointCandidatesAtScreen = GetNavPointCandidatesAtScreen(mp, 14f);
		return navPointCandidatesAtScreen.FirstOrDefault();
	}

	private NavPointData GetNavDirAtScreen(Vector2 mp)
	{
		MinimapRenderer renderer = Plugin.Renderer;
		if ((Object)renderer == (Object)null)
		{
			return null;
		}
		Vector3 floatingOriginOffset = renderer.GetFloatingOriginOffset();
		foreach (NavGroupData group in NavDataStore.Groups)
		{
			if (group == null || !group.visible || group.points == null)
			{
				continue;
			}
			foreach (NavPointData point in group.points)
			{
				if (point == null || !point.IsLandingPoint() || !point.hasDir)
				{
					continue;
				}
				Vector3 world = new Vector3(point.dirX, point.elevation, point.dirZ) - floatingOriginOffset;
				Vector3 pointWorld = new Vector3(point.x, point.elevation, point.z) - floatingOriginOffset;
				Vector2 vector = WorldToScreen(world, renderer, Plugin.CfgRangeM.Value);
				Vector2 thr = WorldToScreen(pointWorld, renderer, Plugin.CfgRangeM.Value);
				if (!_rect.Contains(thr))
				{
					continue;
				}
				vector = ClampHandlePoint(thr, vector);
				float num3 = vector.x - mp.x;
				float num4 = vector.y - mp.y;
				if (num3 * num3 + num4 * num4 <= 484f)
				{
					return point;
				}
			}
		}
		return null;
	}

	private void PlaceNavPoint(Vector2 mp, int kind)
	{
		NavGroupData active = NavDataStore.Active;
		if (active == null)
		{
			return;
		}
		Vector3 vector = ScreenToWorldXZ(mp, Plugin.Renderer);
		Vector3 floatingOriginOffset = Plugin.Renderer.GetFloatingOriginOffset();
		Vector3 pos = vector + floatingOriginOffset;
		float elevation = Plugin.Renderer.SampleGroundHeight(new Vector3(vector.x, 0f, vector.z));
		NavPointData navPointData = new NavPointData();
		navPointData.x = pos.x;
		navPointData.z = pos.z;
		navPointData.elevation = elevation;
		switch (kind)
		{
		case 0:
			navPointData.kind = "AIRPORT";
			navPointData.codeType = "ICAO";
			navPointData.code = RandomIcao(active);
			navPointData.name = "Airport";
			navPointData.runways.Add(new RunwayData
			{
				heading = 0f,
				length = 1200f,
				width = 30f,
				ils = false
			});
			break;
		case 1:
			navPointData.kind = "VOR";
			navPointData.codeType = "5LNC";
			navPointData.code = NavDataStore.Random5LNC(active);
			navPointData.name = navPointData.code;
			navPointData.frequency = 113.5f;
			break;
		case 2:
			navPointData.kind = "DME";
			navPointData.codeType = "5LNC";
			navPointData.code = NavDataStore.Random5LNC(active);
			navPointData.name = navPointData.code;
			navPointData.frequency = 110.5f;
			break;
		case 3:
			navPointData.kind = "VORTAC";
			navPointData.codeType = "5LNC";
			navPointData.code = NavDataStore.Random5LNC(active);
			navPointData.name = navPointData.code;
			navPointData.frequency = 114.5f;
			break;
		case 4:
			navPointData.kind = "NDB";
			navPointData.codeType = "5LNC";
			navPointData.code = NavDataStore.Random5LNC(active);
			navPointData.name = navPointData.code;
			navPointData.frequency = 350f;
			break;
		default:
			navPointData.kind = "FIX";
			navPointData.codeType = "5LNC";
			navPointData.code = NavDataStore.Random5LNC(active);
			navPointData.name = navPointData.code;
			break;
		}
		NavDataStore.MarkUndo();
		active.points.Add(navPointData);
		NavDataStore.EnsureAirportLandings(active, navPointData);
		NavDataStore.Dirty = true;
		SelectNavPoint(navPointData);
		_placeNavKind = -1;
		_navStatus = "added " + navPointData.code + " (unsaved)";
	}

	private static string RandomIcao(NavGroupData group)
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

	private bool TryInsertPermanentRefAtScreen(Vector2 screenPos)
	{
		if (Plugin.PlacementMode)
		{
			return false;
		}
		List<NavPointData> candidates = GetNavPointCandidatesAtScreen(screenPos, 14f);
		if (candidates.Count == 0)
		{
			return false;
		}
		NavPointData nearest = candidates[0];
		List<NavPointData> sameCode = candidates.Where((NavPointData c) => c.code == nearest.code).ToList();
		if (sameCode.Count > 1)
		{
			OpenNavConflict(sameCode, "route-insert", screenPos);
		}
		else
		{
			InsertPermanentRef(nearest, _selectedWaypoint);
		}
		return true;
	}

	private void InsertPermanentRef(NavPointData point, Waypoint anchor)
	{
		MinimapRenderer renderer = Plugin.Renderer;
		if ((Object)renderer == null || point == null)
		{
			return;
		}
		int index = renderer.Waypoints.Count;
		float altitude = point.elevation;
		float speed = 100f;
		if (anchor != null)
		{
			int num = renderer.Waypoints.IndexOf(anchor);
			if (num >= 0)
			{
				index = num + 1;
			}
			altitude = anchor.Altitude;
			speed = anchor.Speed;
		}
		else if (renderer.Waypoints.Count > 0)
		{
			Waypoint waypoint = renderer.Waypoints[renderer.Waypoints.Count - 1];
			altitude = waypoint.Altitude;
			speed = waypoint.Speed;
		}
		Vector3 floatingOriginOffset = renderer.GetFloatingOriginOffset();
		Vector3 worldPos = new Vector3(point.x - floatingOriginOffset.x, altitude, point.z - floatingOriginOffset.z);
		Waypoint waypoint2 = renderer.InsertWaypoint(index, worldPos, altitude, speed);
		NavGroupData navGroupData = NavDataStore.GroupOf(point);
		waypoint2.PermGroup = ((navGroupData != null) ? navGroupData.name : "");
		waypoint2.PermCode = point.code;
		waypoint2.PermCodeType = point.codeType;
		waypoint2.PermTma = point.terminal;
		waypoint2.Label = point.code;
		if (point.IsLandingPoint())
		{
			waypoint2.IsLanding = true;
			waypoint2.Altitude = point.elevation;
			waypoint2.WorldPos = new Vector3(point.x - floatingOriginOffset.x, point.elevation, point.z - floatingOriginOffset.z);
			waypoint2.GlobalPos = new Vector3(point.x, point.elevation + floatingOriginOffset.y, point.z);
			waypoint2.GlideAngleDeg = point.glideAngle;
			waypoint2.GlideLengthM = point.glideLength;
			waypoint2.HasDir = point.hasDir;
			waypoint2.DirPos = new Vector3(point.dirX - floatingOriginOffset.x, point.elevation, point.dirZ - floatingOriginOffset.z);
			waypoint2.Label = (string.IsNullOrEmpty(point.name) ? (point.parent + " RWY" + point.designator) : point.name);
		}
		_selectedWaypoint = null;
		_navStatus = "route ref +" + point.code;
	}

	// ---------------- 闈㈡澘 ----------------

	private void OpenNavProperty(NavPointData p, Vector2 mouse)
	{
		if (p == null || !Plugin.IsFullscreen)
		{
			return;
		}
		_navEditMode = true;
		_navPropPoint = p;
		SelectNavPoint(p);
		float w = 430f;
		float h = Mathf.Min(560f, (float)Screen.height - 70f);
		float x = Mathf.Clamp(mouse.x + 16f, 4f, Mathf.Max(4f, (float)Screen.width - w - 4f));
		float y = Mathf.Clamp(mouse.y + 16f, 46f, Mathf.Max(46f, (float)Screen.height - h - 4f));
		_navPropPos = new Vector2(x, y);
		_navPropRect = new Rect(x, y, w, h);
		Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.3f;
	}

	private void HandleNavPropertyDrag(Rect title)
	{
		Event e = Event.current;
		if (e == null)
		{
			return;
		}
		Vector2 mousePosition = e.mousePosition;
		if (e.type == EventType.MouseDown && e.button == 0 && title.Contains(mousePosition))
		{
			_navPropDragging = true;
			_navPropDragStart = mousePosition - _navPropPos;
			e.Use();
		}
		else if (e.type == EventType.MouseDrag && _navPropDragging)
		{
			_navPropPos = new Vector2(
				Mathf.Clamp(mousePosition.x - _navPropDragStart.x, 0f, Mathf.Max(0f, (float)Screen.width - _navPropRect.width)),
				Mathf.Clamp(mousePosition.y - _navPropDragStart.y, 0f, Mathf.Max(0f, (float)Screen.height - _navPropRect.height)));
			e.Use();
		}
		else if (e.type == EventType.MouseUp && _navPropDragging)
		{
			_navPropDragging = false;
			e.Use();
		}
	}

	private void DrawNavPropertyWindow()
	{
		if (_navPropPoint == null)
		{
			return;
		}
		if (!Plugin.IsFullscreen)
		{
			_navPropPoint = null;
			return;
		}
		if (_selNavPoint == null)
		{
			_navPropPoint = null;
			return;
		}
		if (_selNavPoint != _navPropPoint)
		{
			_navPropPoint = _selNavPoint;
		}
		NavGroupData group = NavDataStore.GroupOf(_navPropPoint);
		if (group == null)
		{
			_navPropPoint = null;
			return;
		}
		InitMcp();
		float w = 430f;
		float h = Mathf.Min(560f, (float)Screen.height - 70f);
		_navPropRect = new Rect(_navPropPos.x, _navPropPos.y, w, h);
		FillRect(_navPropRect, new Color(0.045f, 0.06f, 0.07f, 0.98f));
		DrawBezelFrame(_navPropRect, true);
		FillRect(new Rect(_navPropRect.x + 2f, _navPropRect.y + 2f, w - 4f, 22f), new Color(0.13f, 0.145f, 0.155f, 1f));
		FillRect(new Rect(_navPropRect.x + 2f, _navPropRect.y + 23f, w - 4f, 1f), ColAmber);
		FillRect(new Rect(_navPropRect.x, _navPropRect.y, 3f, 24f), ColAmber);
		GUI.Label(new Rect(_navPropRect.x + 10f, _navPropRect.y, w - 50f, 24f), "NAV POINT " + _navPropPoint.code, _mcpTitle);
		if (FlatButton(new Rect(_navPropRect.x + w - 24f, _navPropRect.y + 3f, 18f, 18f), "x", false))
		{
			_navPropPoint = null;
			return;
		}
		HandleNavPropertyDrag(new Rect(_navPropRect.x, _navPropRect.y, w - 30f, 24f));
		GUILayout.BeginArea(new Rect(_navPropRect.x + 8f, _navPropRect.y + 28f, w - 16f, h - 36f));
		_navPropScroll = GUILayout.BeginScrollView(_navPropScroll, Array.Empty<GUILayoutOption>());
		DrawNavPointEditor(group);
		GUILayout.EndScrollView();
		GUILayout.EndArea();
		if (_selNavPoint == null)
		{
			_navPropPoint = null;
		}
	}

	private void DoUndo()
	{
		if (NavDataStore.Undo())
		{
			_selNavPoint = null;
			_packSel.Clear();
			_navStatus = "undo (unsaved)";
			Plugin.Log.LogInfo((object)"[NAV] undo");
		}
		else
		{
			_navStatus = "nothing to undo";
		}
	}

	private void DoRedo()
	{
		if (NavDataStore.Redo())
		{
			_selNavPoint = null;
			_packSel.Clear();
			_navStatus = "redo (unsaved)";
			Plugin.Log.LogInfo((object)"[NAV] redo");
		}
		else
		{
			_navStatus = "nothing to redo";
		}
	}

	private void DrawNavDataPanel()
	{
		InitMcp();
		NavDataStore.EnsureLoaded();
		float num = 430f;
		float num2 = Mathf.Min(num, (float)Screen.width - 16f);
		_navPanelRect = new Rect((float)Screen.width - num2 - 8f, 50f, num2, (float)Screen.height - 60f);
		FillRect(_navPanelRect, new Color(0.07f, 0.08f, 0.095f, 0.98f));
		FrameRect(_navPanelRect, ColBezel, 1f);
		FillRect(new Rect(_navPanelRect.x, _navPanelRect.y, _navPanelRect.width, 24f), ColPanelBg);
		FillRect(new Rect(_navPanelRect.x, _navPanelRect.y, 3f, 24f), ColAmber);
		GUI.Label(new Rect(_navPanelRect.x + 10f, _navPanelRect.y, _navPanelRect.width - 190f, 24f), "NAV DATA  " + (NavDataStore.Dirty ? "* UNSAVED" : "SAVED"), _mcpTitle);
		if (FlatButton(new Rect(_navPanelRect.x + _navPanelRect.width - 166f, _navPanelRect.y + 2f, 76f, 20f), "UNDO " + NavDataStore.UndoCount, false))
		{
			DoUndo();
		}
		if (FlatButton(new Rect(_navPanelRect.x + _navPanelRect.width - 86f, _navPanelRect.y + 2f, 76f, 20f), "REDO " + NavDataStore.RedoCount, false))
		{
			DoRedo();
		}
		GUILayout.BeginArea(new Rect(_navPanelRect.x + 8f, _navPanelRect.y + 28f, _navPanelRect.width - 16f, _navPanelRect.height - 36f));
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		if (BtnW("GROUPS", 78f, _dataTab == 0, 24f))
		{
			_dataTab = 0;
		}
		if (BtnW("TMA", 60f, _dataTab == 1, 24f))
		{
			_dataTab = 1;
		}
		if (BtnW("PROC", 60f, _dataTab == 2, 24f))
		{
			_dataTab = 2;
		}
		if (BtnW("ROUTES", 76f, _dataTab == 3, 24f))
		{
			_dataTab = 3;
		}
		if (BtnW("SYNC", 56f, _dataTab == 4, 24f))
		{
			_dataTab = 4;
		}
		GUILayout.EndHorizontal();
		GUILayout.Space(4f);
		_navScroll = GUILayout.BeginScrollView(_navScroll, Array.Empty<GUILayoutOption>());
		switch (_dataTab)
		{
		case 0:
			DrawNavGroupTab();
			break;
		case 1:
			DrawNavTerminalTab();
			break;
		case 2:
			DrawNavProcTab();
			break;
		case 3:
			DrawNavRouteTab();
			break;
		default:
			DrawNavSyncTab();
			break;
		}
		GUILayout.EndScrollView();
		GUILayout.EndArea();
	}

	private void DrawNavGroupTab()
	{
		NavGroupData active = NavDataStore.Active;
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		if (GUILayout.Button("<", GUILayout.Width(28f)))
		{
			NavDataStore.ActiveIndex = (NavDataStore.ActiveIndex + NavDataStore.Groups.Count - 1) % NavDataStore.Groups.Count;
			_selNavPoint = null;
			_packSel.Clear();
			_navGroupRenameBuf = "";
		}
		GUILayout.Label(active.name, _mcpLabel, GUILayout.Width(210f));
		if (GUILayout.Button(">", GUILayout.Width(28f)))
		{
			NavDataStore.ActiveIndex = (NavDataStore.ActiveIndex + 1) % NavDataStore.Groups.Count;
			_selNavPoint = null;
			_packSel.Clear();
			_navGroupRenameBuf = "";
		}
		if (BtnW(active.visible ? "VISIBLE" : "HIDDEN", 86f, active.visible))
		{
			NavDataStore.MarkUndo();
			active.visible = !active.visible;
			NavDataStore.Dirty = true;
		}
		GUILayout.EndHorizontal();
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		if (BtnW("NEW", 52f))
		{
			NavDataStore.MarkUndo();
			NavGroupData navGroupData = new NavGroupData();
			navGroupData.name = NavDataStore.UniqueGroupName("Group");
			NavDataStore.Groups.Add(navGroupData);
			NavDataStore.ActiveIndex = NavDataStore.Groups.Count - 1;
			NavDataStore.Dirty = true;
			_navStatus = "new group (unsaved)";
		}
		if (BtnW("DUPLICATE", 92f))
		{
			NavDataStore.MarkUndo();
			NavGroupData navGroupData2 = new NavGroupData();
			navGroupData2.name = NavDataStore.UniqueGroupName(active.name);
			navGroupData2.visible = true;
			navGroupData2.points = active.points.Select((NavPointData p) => ClonePoint(p)).ToList();
			navGroupData2.terminals = active.terminals.Select((TerminalData t) => new TerminalData
			{
				name = t.name,
				waypoints = new List<string>(t.waypoints)
			}).ToList();
			navGroupData2.routes = active.routes.Select((SavedRouteData r) => CloneRoute(r)).ToList();
			navGroupData2.procedures = active.procedures.Select((ProcedureData p) => CloneProcedure(p)).ToList();
			foreach (SavedRouteData route in navGroupData2.routes)
			{
				route.group = navGroupData2.name;
				foreach (RouteEntryData entry in route.waypoints)
				{
					if (entry.kind == "permanent" && entry.group == active.name)
					{
						entry.group = navGroupData2.name;
					}
				}
				NavDataStore.SaveRoute(route);
			}
			NavDataStore.Groups.Add(navGroupData2);
			NavDataStore.ActiveIndex = NavDataStore.Groups.Count - 1;
			NavDataStore.Dirty = true;
		}
		if (BtnW("DELETE", 66f))
		{
			NavDataStore.MarkUndo();
			NavGroupData navGroupData3 = NavDataStore.Active;
			foreach (SavedRouteData route in navGroupData3.routes)
			{
				NavDataStore.DeleteRoute(route);
			}
			try
			{
				string groupPath = NavDataStore.GroupPath(navGroupData3);
				if (File.Exists(groupPath))
				{
					File.Delete(groupPath);
				}
				if (File.Exists(groupPath + ".bak"))
				{
					File.Delete(groupPath + ".bak");
				}
			}
			catch
			{
			}
			NavDataStore.Groups.RemoveAt(NavDataStore.ActiveIndex);
			NavDataStore.ActiveIndex = Mathf.Clamp(NavDataStore.ActiveIndex, 0, Mathf.Max(0, NavDataStore.Groups.Count - 1));
			NavDataStore.Dirty = true;
			_selNavPoint = null;
		}
		if (BtnW("SAVE", 58f, NavDataStore.Dirty))
		{
			NavDataStore.SaveActive();
			_navStatus = "group saved";
		}
		if (BtnW("DISCARD", 76f))
		{
			NavDataStore.LoadAll();
			_selNavPoint = null;
			_navStatus = "changes discarded";
		}
		GUILayout.EndHorizontal();
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		GUILayout.Label("NAME", _mcpHint, GUILayout.Width(46f));
		string text = GUILayout.TextField(string.IsNullOrEmpty(_navGroupRenameBuf) ? active.name : _navGroupRenameBuf, GUILayout.Width(220f));
		if (text != active.name)
		{
			_navGroupRenameBuf = text;
		}
		if (BtnW("RENAME", 72f))
		{
			if (!string.IsNullOrWhiteSpace(text))
			{
				NavDataStore.MarkUndo();
				string oldName = active.name;
				active.name = NavDataStore.UniqueGroupName(text.Trim());
				foreach (SavedRouteData route in active.routes)
				{
					if (route == null || route.waypoints == null)
					{
						continue;
					}
					string oldPath = NavDataStore.RoutePath(route);
					route.group = active.name;
					foreach (RouteEntryData entry in route.waypoints)
					{
						if (entry != null && entry.kind == "permanent" && entry.group == oldName)
						{
							entry.group = active.name;
						}
					}
					NavDataStore.SaveRoute(route);
					string newPath = NavDataStore.RoutePath(route);
					if (oldPath != newPath)
					{
						try
						{
							if (File.Exists(oldPath))
							{
								File.Delete(oldPath);
							}
						}
						catch
						{
						}
					}
				}
				_navGroupRenameBuf = "";
				NavDataStore.Dirty = true;
			}
		}
		GUILayout.EndHorizontal();
		if (!string.IsNullOrEmpty(_navStatus))
		{
			GUILayout.Label(_navStatus, _mcpHint);
		}
		GUILayout.Space(4f);
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		if (BtnW("+ AIRPORT", 78f, _placeNavKind == 0))
		{
			_placeNavKind = 0;
			_navStatus = "click map to place airport";
		}
		if (BtnW("+ VOR", 58f, _placeNavKind == 1))
		{
			_placeNavKind = 1;
		}
		if (BtnW("+ DME", 58f, _placeNavKind == 2))
		{
			_placeNavKind = 2;
		}
		if (BtnW("+ VORTAC", 74f, _placeNavKind == 3))
		{
			_placeNavKind = 3;
		}
		if (BtnW("+ NDB", 58f, _placeNavKind == 4))
		{
			_placeNavKind = 4;
		}
		if (BtnW("+ FIX", 58f, _placeNavKind == 5))
		{
			_placeNavKind = 5;
		}
		GUILayout.EndHorizontal();
		if (_placeNavKind >= 0)
		{
			GUILayout.Label("PLACEMENT ARMED: click map to place, ESC to cancel", _mcpHint);
		}
		GUILayout.Space(4f);
		GUILayout.Label("POINTS (" + active.points.Count + ")", _mcpLabel);
		foreach (NavPointData point in active.points.ToList())
		{
			if (point == null || point.IsLandingPoint())
			{
				continue;
			}
			DrawNavPointListRow(point, 0);
			if (point.IsAirport())
			{
				foreach (NavPointData child in active.points.Where((NavPointData p) => p != null && p.IsLandingPoint() && p.parent == point.code).ToList())
				{
					DrawNavPointListRow(child, 1);
				}
			}
		}
		if (_selNavPoint != null && _navPropPoint == null)
		{
			DrawNavPointEditor(NavDataStore.GroupOf(_selNavPoint));
		}
	}

	private void DrawNavPointListRow(NavPointData point, int indent)
	{
		bool flag = _selNavPoint == point;
		string text;
		if (point.IsLandingPoint())
		{
			text = "RWY " + point.designator + "  " + point.parent + "  " + point.name;
		}
		else
		{
			text = point.kind + "  " + point.code + "  " + point.name + (point.terminal.Length == 4 ? ("  TMA " + point.terminal) : "");
		}
		string text2 = new string(' ', indent * 3);
		if (GUILayout.Button((flag ? "> " : "  ") + text2 + text, GUILayout.Height(22f)))
		{
			SelectNavPoint(point);
		}
	}

	private void DrawNavPointEditor(NavGroupData group)
	{
		NavPointData sel = _selNavPoint;
		if (sel == null || group == null)
		{
			return;
		}
		GUILayout.Space(6f);
		GUILayout.Label("EDIT " + sel.kind, _mcpLabel);
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		GUILayout.Label("CODE", _mcpHint, GUILayout.Width(46f));
		string text = GUILayout.TextField(_navCodeBuf, GUILayout.Width(110f)).ToUpperInvariant();
		_navCodeBuf = text;
		if (sel.IsAirport())
		{
			sel.codeType = "ICAO";
			string text2 = NavDataStore.NormalizeAirportCode(text);
			if (text2.Length == 4 && text2 != sel.code)
			{
				NavDataStore.MarkUndo();
				string oldCode = sel.code;
				sel.code = text2;
				foreach (NavPointData child in group.points)
				{
					if (child != null && child.IsLandingPoint() && child.parent == oldCode)
					{
						child.parent = text2;
						if (child.code == oldCode + child.designator)
						{
							child.code = text2 + child.designator;
						}
					}
				}
				SyncTerminalMembership(group, sel, oldCode);
				NavDataStore.Dirty = true;
			}
		}
		else if (sel.IsLandingPoint())
		{
			sel.codeType = "RWY";
			string text2 = NavDataStore.NormalizeLandingCode(text);
			if (text2.Length > 0 && text2 != sel.code)
			{
				NavDataStore.MarkUndo();
				sel.code = text2;
				NavDataStore.Dirty = true;
			}
		}
		else
		{
			NavDataStore.NormalizeCode(text, sel.codeType, out bool valid);
			if (valid && text != sel.code)
			{
				string oldCode = sel.code;
				if (NavDataStore.CodeInUse(group, text, sel.codeType, sel.terminal, sel))
				{
					sel.code = ((sel.codeType == "5ANNC") ? NavDataStore.Random5AnNC(group, sel.terminal) : NavDataStore.Random5LNC(group));
					_navCodeBuf = sel.code;
				}
				else
				{
					sel.code = text;
				}
				SyncTerminalMembership(group, sel, oldCode);
				SyncPointName(sel, oldCode);
				_navNameBuf = sel.name;
				NavDataStore.Dirty = true;
			}
			if (BtnW("5LNC", 56f, sel.codeType == "5LNC"))
			{
				NavDataStore.MarkUndo();
				string oldCode = sel.code;
				sel.codeType = "5LNC";
				NavDataStore.AssignPointTerminal(group, sel, "");
				if (NavDataStore.CodeInUse(group, sel.code, "5LNC", "", sel))
				{
					sel.code = NavDataStore.Random5LNC(group);
				}
				SyncTerminalMembership(group, sel, oldCode);
				SyncPointName(sel, oldCode);
				_navCodeBuf = sel.code;
				_navNameBuf = sel.name;
				NavDataStore.Dirty = true;
			}
			if (BtnW("5ANNC", 62f, sel.codeType == "5ANNC"))
			{
				NavDataStore.MarkUndo();
				if (group.terminals.Count == 0)
				{
					TerminalData terminalData = new TerminalData();
					terminalData.name = NavDataStore.RandomTma(group);
					group.terminals.Add(terminalData);
				}
				string oldCode = sel.code;
				sel.codeType = "5ANNC";
				sel.terminal = ((sel.terminal.Length == 4) ? sel.terminal : group.terminals[0].name);
				sel.code = NavDataStore.Random5AnNC(group, sel.terminal);
				NavDataStore.AssignPointTerminal(group, sel, sel.terminal);
				SyncTerminalMembership(group, sel, oldCode);
				SyncPointName(sel, oldCode);
				_navCodeBuf = sel.code;
				_navNameBuf = sel.name;
				NavDataStore.Dirty = true;
			}
		}
		if (BtnW("DUP", 48f))
		{
			NavPointData navPointData = ClonePoint(sel);
			if (sel.IsAirport())
			{
				navPointData.code = RandomIcao(group);
			}
			else if (sel.IsLandingPoint())
			{
				string baseCode = sel.parent + sel.designator;
				string candidate = baseCode;
				int suffix = 1;
				while (group.points.Any((NavPointData p) => p != null && p.code == candidate))
				{
					candidate = baseCode + (char)(64 + suffix);
					suffix++;
				}
				navPointData.code = candidate;
				navPointData.parent = sel.parent;
				navPointData.designator = sel.designator;
			}
			else
			{
				navPointData.code = NavDataStore.DuplicateCode(group, sel.code, sel.codeType, sel.terminal);
			}
			navPointData.kind = sel.kind;
			navPointData.codeType = sel.codeType;
			navPointData.terminal = sel.terminal;
			if (!navPointData.IsAirport() && !navPointData.IsLandingPoint())
			{
				SyncPointName(navPointData, sel.code);
			}
			NavDataStore.MarkUndo();
			group.points.Add(navPointData);
			if (navPointData.terminal.Length == 4)
			{
				NavDataStore.AssignPointTerminal(group, navPointData, navPointData.terminal);
			}
			if (navPointData.IsAirport())
			{
				NavDataStore.EnsureAirportLandings(group, navPointData);
			}
			NavDataStore.Dirty = true;
			SelectNavPoint(navPointData);
		}
		if (BtnW("DEL", 48f))
		{
			NavDataStore.MarkUndo();
			NavDataStore.RemovePoint(group, sel);
			_selNavPoint = null;
			GUILayout.EndHorizontal();
			return;
		}
		GUILayout.EndHorizontal();
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		GUILayout.Label("NAME", _mcpHint, GUILayout.Width(46f));
		_navNameBuf = GUILayout.TextField(_navNameBuf, GUILayout.Width(260f));
		if (_navNameBuf != sel.name)
		{
			NavDataStore.MarkUndo();
			sel.name = _navNameBuf;
			NavDataStore.Dirty = true;
		}
		if (!sel.IsAirport() && !sel.IsLandingPoint() && BtnW("NAME=CODE", 86f))
		{
			NavDataStore.MarkUndo();
			sel.name = sel.code;
			_navNameBuf = sel.name;
			NavDataStore.Dirty = true;
		}
		GUILayout.EndHorizontal();
		if (sel.codeType == "5ANNC")
		{
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			GUILayout.Label("TERMINAL", _mcpHint, GUILayout.Width(70f));
			foreach (TerminalData terminal in group.terminals)
			{
				if (terminal != null && BtnW(terminal.name, 60f, sel.terminal == terminal.name))
				{
					NavDataStore.MarkUndo();
					string oldCode = sel.code;
					sel.terminal = terminal.name;
					if (NavDataStore.CodeInUse(group, sel.code, "5ANNC", terminal.name, sel))
					{
						sel.code = NavDataStore.Random5AnNC(group, terminal.name);
						_navCodeBuf = sel.code;
					}
					NavDataStore.AssignPointTerminal(group, sel, terminal.name);
					SyncTerminalMembership(group, sel, oldCode);
					NavDataStore.Dirty = true;
				}
			}
			if (BtnW("+TMA", 56f))
			{
				NavDataStore.MarkUndo();
				TerminalData terminalData2 = new TerminalData();
				terminalData2.name = NavDataStore.UniqueTmaName(group, NavDataStore.RandomTma(group));
				group.terminals.Add(terminalData2);
				sel.terminal = terminalData2.name;
				NavDataStore.AssignPointTerminal(group, sel, terminalData2.name);
				NavDataStore.Dirty = true;
			}
			GUILayout.EndHorizontal();
		}
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		GUILayout.Label("ELEV m", _mcpHint, GUILayout.Width(60f));
		_navElevBuf = GUILayout.TextField(_navElevBuf, GUILayout.Width(70f));
		if (float.TryParse(_navElevBuf, out var result) && Mathf.Abs(result - sel.elevation) > 0.5f)
		{
			NavDataStore.MarkUndo();
			sel.elevation = result;
			NavDataStore.Dirty = true;
		}
		GUILayout.Label("FREQ", _mcpHint, GUILayout.Width(40f));
		_navFreqBuf = GUILayout.TextField(_navFreqBuf, GUILayout.Width(70f));
		if (float.TryParse(_navFreqBuf, out var result2) && Mathf.Abs(result2 - sel.frequency) > 0.001f)
		{
			NavDataStore.MarkUndo();
			sel.frequency = result2;
		}
		if (BtnW("ADD TO ROUTE", 120f))
		{
			InsertPermanentRef(sel, _selectedWaypoint);
		}
		GUILayout.EndHorizontal();
		if (sel.IsAirport())
		{
			RunwayData runwayData = sel.runways.FirstOrDefault();
			if (runwayData == null)
			{
				runwayData = new RunwayData();
				runwayData.heading = 0f;
				runwayData.length = 1200f;
				runwayData.width = 30f;
				sel.runways.Add(runwayData);
			}
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			GUILayout.Label("RWY HDG", _mcpHint, GUILayout.Width(64f));
			_navRwyHdgBuf = GUILayout.TextField(_navRwyHdgBuf, GUILayout.Width(56f));
			if (float.TryParse(_navRwyHdgBuf, out var result3) && Mathf.Abs(result3 - runwayData.heading) > 0.1f)
			{
				NavDataStore.MarkUndo();
				runwayData.heading = result3;
			}
			GUILayout.Label("LEN", _mcpHint, GUILayout.Width(32f));
			_navRwyLenBuf = GUILayout.TextField(_navRwyLenBuf, GUILayout.Width(64f));
			if (float.TryParse(_navRwyLenBuf, out var result4) && Mathf.Abs(result4 - runwayData.length) > 1f)
			{
				NavDataStore.MarkUndo();
				runwayData.length = result4;
			}
			if (BtnW("REBUILD LANDINGS", 128f))
			{
				NavDataStore.MarkUndo();
				group.points.RemoveAll((NavPointData p) => p != null && p.IsLandingPoint() && p.parent == sel.code);
				group.points.AddRange(NavDataStore.BuildLandingPoints(group, sel));
				NavDataStore.Dirty = true;
			}
			GUILayout.EndHorizontal();
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			if (BtnW("+ LANDING", 90f))
			{
				NavDataStore.MarkUndo();
				NavPointData navPointData2 = NavDataStore.AddLandingPoint(group, sel);
				if (navPointData2 != null)
				{
					Vector3 offset = Plugin.Renderer.GetFloatingOriginOffset();
					Vector3 local = new Vector3(navPointData2.x - offset.x, 0f, navPointData2.z - offset.z);
					navPointData2.elevation = Plugin.Renderer.SampleGroundHeight(local);
					SelectNavPoint(navPointData2);
					_navNameBuf = navPointData2.name;
					_navCodeBuf = navPointData2.code;
					_navElevBuf = navPointData2.elevation.ToString("F0");
					_navStatus = "landing point added (unsaved)";
				}
			}
			GUILayout.EndHorizontal();
			GUILayout.Label("LANDING POINTS", _mcpHint);
			foreach (NavPointData child in group.points.Where((NavPointData p) => p != null && p.IsLandingPoint() && p.parent == sel.code).ToList())
			{
				string text3 = "RWY " + child.designator + "   " + child.code + "   " + child.name;
				if (GUILayout.Button((_selNavPoint == child ? "> " : "  ") + text3, GUILayout.Height(20f)))
				{
					SelectNavPoint(child);
				}
			}
		}
		else if (sel.IsLandingPoint())
		{
			RunwayData runwayData2 = sel.runways.FirstOrDefault();
			if (runwayData2 == null)
			{
				runwayData2 = new RunwayData();
				sel.runways.Add(runwayData2);
			}
			GUILayout.Label("PARENT " + sel.parent + "   RWY " + sel.designator, _mcpHint);
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			GUILayout.Label("DESIG", _mcpHint, GUILayout.Width(46f));
			string desig = GUILayout.TextField(sel.designator, GUILayout.Width(54f)).ToUpperInvariant();
			if (desig != sel.designator && desig.Length > 0)
			{
				NavDataStore.MarkUndo();
				NavPointData parentAirport = group.points.FirstOrDefault((NavPointData p) => p != null && p.IsAirport() && p.code == sel.parent);
				string airportName = ((parentAirport != null) ? parentAirport.name : sel.parent);
				sel.designator = desig;
				string newCode = sel.parent + desig;
				int codeSuffix = 1;
				while (group.points.Any((NavPointData p) => p != null && p != sel && p.code == newCode))
				{
					newCode = sel.parent + desig + (char)(64 + codeSuffix);
					codeSuffix++;
				}
				sel.code = newCode;
				// 名称完全手动：只有空名称时才自动填
				if (string.IsNullOrEmpty(sel.name))
				{
					sel.name = airportName + " RWY " + desig;
					_navNameBuf = sel.name;
				}
				_navCodeBuf = sel.code;
				NavDataStore.Dirty = true;
			}
			GUILayout.Label("RWY HDG", _mcpHint, GUILayout.Width(64f));
			string newHdg = GUILayout.TextField(_navRwyHdgBuf, GUILayout.Width(56f));
			if (newHdg != _navRwyHdgBuf)
			{
				_navRwyHdgBuf = newHdg;
				if (float.TryParse(newHdg, out var result5))
				{
					NavDataStore.MarkUndo();
					runwayData2.heading = result5;
					float rad = result5 * ((float)Math.PI / 180f);
					sel.dirX = sel.x + Mathf.Sin(rad) * 1000f;
					sel.dirZ = sel.z + Mathf.Cos(rad) * 1000f;
					NavDataStore.Dirty = true;
				}
			}
			GUILayout.Label("LEN", _mcpHint, GUILayout.Width(32f));
			_navRwyLenBuf = GUILayout.TextField(_navRwyLenBuf, GUILayout.Width(64f));
			if (float.TryParse(_navRwyLenBuf, out var result6) && Mathf.Abs(result6 - runwayData2.length) > 1f)
			{
				NavDataStore.MarkUndo();
				runwayData2.length = result6;
			}
			if (BtnW(runwayData2.ils ? "ILS ON" : "ILS OFF", 72f, runwayData2.ils))
			{
				NavDataStore.MarkUndo();
				runwayData2.ils = !runwayData2.ils;
				sel.ils = runwayData2.ils;
				NavDataStore.Dirty = true;
			}
			GUILayout.EndHorizontal();
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			GUILayout.Label("GLIDE", _mcpHint, GUILayout.Width(46f));
			_navGlideAngleBuf = GUILayout.TextField(_navGlideAngleBuf, GUILayout.Width(48f));
			if (float.TryParse(_navGlideAngleBuf, out var result7))
			{
				float glideA = Mathf.Clamp(result7, 1f, 10f);
				if (Mathf.Abs(glideA - sel.glideAngle) > 0.01f)
				{
					NavDataStore.MarkUndo();
					sel.glideAngle = glideA;
				}
			}
			GUILayout.Label("LEN", _mcpHint, GUILayout.Width(32f));
			_navGlideLenBuf = GUILayout.TextField(_navGlideLenBuf, GUILayout.Width(70f));
			if (float.TryParse(_navGlideLenBuf, out var result8))
			{
				float glideL = Mathf.Clamp(result8, 300f, 30000f);
				if (Mathf.Abs(glideL - sel.glideLength) > 1f)
				{
					NavDataStore.MarkUndo();
					sel.glideLength = glideL;
				}
			}
			GUILayout.EndHorizontal();
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			if (BtnW("SNAP GROUND", 96f))
			{
				NavDataStore.MarkUndo();
				Vector3 offset = Plugin.Renderer.GetFloatingOriginOffset();
				Vector3 local = new Vector3(sel.x - offset.x, 0f, sel.z - offset.z);
				sel.elevation = Plugin.Renderer.SampleGroundHeight(local);
				_navElevBuf = sel.elevation.ToString("F0");
				NavDataStore.Dirty = true;
			}
			GUILayout.Label("DIR " + runwayData2.heading.ToString("F0") + " deg  (drag green dot on map)", _mcpHint);
			GUILayout.EndHorizontal();
		}
		GUILayout.Label(sel.x.ToString("F0") + " , " + sel.z.ToString("F0"), _mcpHint);
	}

	private void DrawNavTerminalTab()
	{
		NavGroupData active = NavDataStore.Active;
		GUILayout.Label("TMA MANAGEMENT (" + active.terminals.Count + ")", _mcpLabel);
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		GUILayout.Label("NAME", _mcpHint, GUILayout.Width(46f));
		_navTmaNameBuf = GUILayout.TextField(_navTmaNameBuf, GUILayout.Width(64f)).ToUpperInvariant();
		if (BtnW("NEW TMA", 86f))
		{
			NavDataStore.MarkUndo();
			string text0 = NavDataStore.NormalizeTma(_navTmaNameBuf);
			if (text0.Length != 4)
			{
				text0 = NavDataStore.RandomTma(active);
			}
			TerminalData terminalData0 = new TerminalData();
			terminalData0.name = NavDataStore.UniqueTmaName(active, text0);
			active.terminals.Add(terminalData0);
			_selTma = terminalData0.name;
			_navTmaRenameBuf = terminalData0.name;
			_navTmaNameBuf = "";
			NavDataStore.Dirty = true;
		}
		if (BtnW("PACK SELECTION", 130f, _packSel.Count > 0))
		{
			NavDataStore.MarkUndo();
			PackTerminalSelection(active);
		}
		if (BtnW("CLEAR SEL", 86f))
		{
			_packSel.Clear();
		}
		GUILayout.EndHorizontal();
		GUILayout.Label("TMA = 4 letters. Ctrl+Right-click points, then PACK SELECTION.", _mcpHint);
		foreach (TerminalData terminal in active.terminals.ToList())
		{
			if (terminal == null)
			{
				continue;
			}
			bool flag = _selTma == terminal.name;
			string airportTxt = (string.IsNullOrEmpty(terminal.airport) ? "no airport" : terminal.airport);
			if (GUILayout.Button((flag ? "> " : "  ") + terminal.name + "  [" + airportTxt + "]  (" + terminal.waypoints.Count + ")", GUILayout.Height(22f)))
			{
				_selTma = terminal.name;
				_navTmaRenameBuf = terminal.name;
			}
		}
		TerminalData terminalData2 = NavDataStore.FindTerminal(active, _selTma);
		if (terminalData2 == null)
		{
			return;
		}
		GUILayout.Space(4f);
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		GUILayout.Label("NAME", _mcpHint, GUILayout.Width(46f));
		_navTmaRenameBuf = GUILayout.TextField(string.IsNullOrEmpty(_navTmaRenameBuf) ? terminalData2.name : _navTmaRenameBuf, GUILayout.Width(80f)).ToUpperInvariant();
		if (BtnW("RENAME", 72f))
		{
			NavDataStore.MarkUndo();
			string text = NavDataStore.UniqueTmaName(active, _navTmaRenameBuf);
			string old = terminalData2.name;
			terminalData2.name = text;
			foreach (NavPointData point in active.points)
			{
				if (point != null && point.terminal == old)
				{
					point.terminal = text;
				}
			}
			foreach (SavedRouteData route in active.routes)
			{
				if (route == null || route.waypoints == null)
				{
					continue;
				}
				foreach (RouteEntryData entry in route.waypoints)
				{
					if (entry != null && entry.kind == "permanent" && entry.tma == old)
					{
						entry.tma = text;
					}
				}
			}
			_selTma = text;
			NavDataStore.Dirty = true;
		}
		if (BtnW("DEL TMA", 74f))
		{
			NavDataStore.MarkUndo();
			foreach (NavPointData point2 in active.points)
			{
				if (point2 != null && point2.terminal == terminalData2.name)
				{
					point2.terminal = "";
					if (point2.codeType == "5ANNC")
					{
						point2.codeType = "5LNC";
						point2.code = NavDataStore.Random5LNC(active);
					}
				}
			}
			active.terminals.Remove(terminalData2);
			_selTma = "";
			NavDataStore.Dirty = true;
			GUILayout.EndHorizontal();
			return;
		}
		GUILayout.EndHorizontal();
		GUILayout.Label("AIRPORT " + (string.IsNullOrEmpty(terminalData2.airport) ? "(none)" : terminalData2.airport), _mcpHint);
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		foreach (NavPointData airport in active.points.Where((NavPointData p) => p != null && p.IsAirport()).ToList())
		{
			if (BtnW(airport.code, 60f, terminalData2.airport == airport.code))
			{
				AddPointToTma(active, terminalData2, airport);
			}
		}
		GUILayout.EndHorizontal();
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		if (BtnW("ADD SELECTED", 100f) && _selNavPoint != null)
		{
			AddPointToTma(active, terminalData2, _selNavPoint);
		}
		if (BtnW("REMOVE SELECTED", 120f) && _selNavPoint != null)
		{
			RemovePointFromTma(active, terminalData2, _selNavPoint);
		}
		GUILayout.EndHorizontal();
		GUILayout.Label("MEMBERS (" + terminalData2.waypoints.Count + ")", _mcpHint);
		foreach (string item in terminalData2.waypoints.ToList())
		{
			NavPointData navPointData = active.points.FirstOrDefault((NavPointData p) => p != null && p.code == item);
			string text2;
			if (navPointData == null)
			{
				text2 = item + " (missing)";
			}
			else if (navPointData.IsAirport())
			{
				text2 = navPointData.code + "  " + navPointData.name;
			}
			else if (navPointData.IsLandingPoint())
			{
				text2 = navPointData.parent + " RWY" + navPointData.designator + "  " + navPointData.name;
			}
			else
			{
				text2 = navPointData.code + "  " + navPointData.name;
			}
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			GUILayout.Label(text2, _mcpStatus, GUILayout.Width(300f));
			if (BtnW("X", 30f))
			{
				RemovePointFromTma(active, terminalData2, navPointData);
			}
			GUILayout.EndHorizontal();
		}
	}

	private void AddPointToTma(NavGroupData group, TerminalData tma, NavPointData point)
	{
		if (group == null || tma == null || point == null || !group.points.Contains(point))
		{
			return;
		}
		NavDataStore.MarkUndo();
		string oldCode = point.code;
		if (!point.IsAirport() && point.codeType != "5ANNC")
		{
			point.codeType = "5ANNC";
			point.code = NavDataStore.Random5AnNC(group, tma.name);
		}
		NavDataStore.AssignPointTerminal(group, point, tma.name);
		SyncTerminalMembership(group, point, oldCode);
		SyncPointName(point, oldCode);
		if (point.IsAirport())
		{
			tma.airport = point.code;
			foreach (NavPointData child in group.points.Where((NavPointData p) => p != null && p.IsLandingPoint() && p.parent == point.code))
			{
				child.terminal = tma.name;
				if (!tma.waypoints.Contains(child.code))
				{
					tma.waypoints.Add(child.code);
				}
			}
		}
		if (point.code != oldCode)
		{
			foreach (SavedRouteData route in group.routes)
			{
				if (route == null || route.waypoints == null)
				{
					continue;
				}
				foreach (RouteEntryData entry in route.waypoints)
				{
					if (entry != null && entry.kind == "permanent" && entry.code == oldCode)
					{
						entry.code = point.code;
						entry.codeType = point.codeType;
						entry.tma = tma.name;
					}
				}
			}
		}
		NavDataStore.Dirty = true;
	}

	private void RemovePointFromTma(NavGroupData group, TerminalData tma, NavPointData point)
	{
		if (group == null || tma == null)
		{
			return;
		}
		NavDataStore.MarkUndo();
		string text = point?.code;
		if (point != null)
		{
			string oldCode = point.code;
			if (point.IsAirport() && tma.airport == point.code)
			{
				tma.airport = "";
			}
			if (point.IsAirport())
			{
				foreach (NavPointData child in group.points)
				{
					if (child != null && child.IsLandingPoint() && child.parent == point.code)
					{
						child.terminal = "";
						tma.waypoints.Remove(child.code);
					}
				}
			}
			point.terminal = "";
			if (point.codeType == "5ANNC")
			{
				point.codeType = "5LNC";
				point.code = NavDataStore.Random5LNC(group);
			}
			SyncTerminalMembership(group, point, oldCode);
			SyncPointName(point, oldCode);
			if (point.code != oldCode)
			{
				foreach (SavedRouteData route in group.routes)
				{
					if (route == null || route.waypoints == null)
					{
						continue;
					}
					foreach (RouteEntryData entry in route.waypoints)
					{
						if (entry != null && entry.kind == "permanent" && entry.code == oldCode)
						{
							entry.code = point.code;
							entry.codeType = point.codeType;
							entry.tma = "";
						}
					}
				}
			}
		}
		if (!string.IsNullOrEmpty(text))
		{
			tma.waypoints.Remove(text);
		}
		NavDataStore.Dirty = true;
	}

	private void PackTerminalSelection(NavGroupData group)
	{
		if (_packSel.Count == 0)
		{
			return;
		}
		TerminalData terminalData = new TerminalData();
		terminalData.name = NavDataStore.UniqueTmaName(group, NavDataStore.RandomTma(group));
		group.terminals.Add(terminalData);
		foreach (NavPointData item in _packSel)
		{
			if (!group.points.Contains(item))
			{
				continue;
			}
			string oldCode = item.code;
			if (!item.IsAirport() && item.codeType != "5ANNC")
			{
				item.codeType = "5ANNC";
				item.code = NavDataStore.Random5AnNC(group, terminalData.name);
			}
			NavDataStore.AssignPointTerminal(group, item, terminalData.name);
			if (item.IsAirport())
			{
				foreach (NavPointData child in group.points.Where((NavPointData p) => p != null && p.IsLandingPoint() && p.parent == item.code))
				{
					child.terminal = terminalData.name;
					if (!terminalData.waypoints.Contains(child.code))
					{
						terminalData.waypoints.Add(child.code);
					}
				}
			}
			SyncTerminalMembership(group, item, oldCode);
			SyncPointName(item, oldCode);
		}
		_packSel.Clear();
		_selTma = terminalData.name;
		NavDataStore.Dirty = true;
		_navStatus = "packed TMA " + terminalData.name + " (unsaved)";
	}

	private Waypoint BuildRouteWaypoint(RouteEntryData entry, Vector3 floatingOriginOffset, int number)
	{
		Waypoint waypoint = new Waypoint();
		waypoint.Altitude = entry.altitude;
		waypoint.Speed = entry.speed;
		waypoint.RadiusManual = entry.radiusManual;
		waypoint.TurnRadiusM = entry.radius;
		waypoint.IsLanding = entry.landing;
		waypoint.GlideAngleDeg = entry.glideAngle;
		waypoint.GlideLengthM = entry.glideLength;
		waypoint.HasDir = entry.hasDir;
		waypoint.DirRouteOwned = entry.dirOwned;
		waypoint.Enabled = true;
		if (entry.kind == "permanent")
		{
			NavPointData navPointData = NavDataStore.FindPoint(entry.group, entry.code, entry.tma);
			if (navPointData != null)
			{
				NavGroupData navGroupData = NavDataStore.GroupOf(navPointData);
				waypoint.PermGroup = ((navGroupData != null) ? navGroupData.name : entry.group);
				waypoint.PermCode = navPointData.code;
				waypoint.PermCodeType = navPointData.codeType;
				waypoint.PermTma = navPointData.terminal;
				waypoint.Label = navPointData.code;
				waypoint.WorldPos = new Vector3(navPointData.x - floatingOriginOffset.x, entry.altitude, navPointData.z - floatingOriginOffset.z);
				waypoint.GlobalPos = new Vector3(navPointData.x, entry.altitude + floatingOriginOffset.y, navPointData.z);
				if (navPointData.IsLandingPoint())
				{
					waypoint.IsLanding = true;
					waypoint.Altitude = navPointData.elevation;
					waypoint.WorldPos = new Vector3(navPointData.x - floatingOriginOffset.x, navPointData.elevation, navPointData.z - floatingOriginOffset.z);
					waypoint.GlobalPos = new Vector3(navPointData.x, navPointData.elevation + floatingOriginOffset.y, navPointData.z);
					waypoint.GlideAngleDeg = navPointData.glideAngle;
					waypoint.GlideLengthM = navPointData.glideLength;
					if (entry.dirOwned && entry.hasDir)
					{
						waypoint.HasDir = true;
						waypoint.DirPos = new Vector3(entry.dirX - floatingOriginOffset.x, navPointData.elevation, entry.dirZ - floatingOriginOffset.z);
					}
					else
					{
						waypoint.HasDir = navPointData.hasDir;
						waypoint.DirPos = new Vector3(navPointData.dirX - floatingOriginOffset.x, navPointData.elevation, navPointData.dirZ - floatingOriginOffset.z);
					}
					waypoint.Label = (string.IsNullOrEmpty(navPointData.name) ? (navPointData.parent + " RWY" + navPointData.designator) : navPointData.name);
				}
				else if (entry.hasDir)
				{
					waypoint.DirPos = new Vector3(entry.dirX - floatingOriginOffset.x, entry.altitude + floatingOriginOffset.y, entry.dirZ - floatingOriginOffset.z);
				}
			}
			else
			{
				waypoint.PermGroup = entry.group;
				waypoint.PermCode = entry.code;
				waypoint.PermCodeType = entry.codeType;
				waypoint.PermTma = entry.tma;
				waypoint.Label = "?" + entry.code;
				waypoint.WorldPos = new Vector3(0f, entry.altitude, 0f);
				waypoint.GlobalPos = new Vector3(floatingOriginOffset.x, entry.altitude + floatingOriginOffset.y, floatingOriginOffset.z);
				waypoint.Enabled = false;
			}
		}
		else
		{
			waypoint.Label = (string.IsNullOrEmpty(entry.label) ? ("WP" + number) : entry.label);
			waypoint.WorldPos = new Vector3(entry.x - floatingOriginOffset.x, entry.altitude, entry.z - floatingOriginOffset.z);
			waypoint.GlobalPos = new Vector3(entry.x, entry.altitude + floatingOriginOffset.y, entry.z);
			waypoint.TurnRadiusM = (entry.radiusManual ? entry.radius : RouteMath.WaypointMinRadius(waypoint));
			if (entry.hasDir)
			{
				waypoint.DirPos = new Vector3(entry.dirX - floatingOriginOffset.x, entry.altitude + floatingOriginOffset.y, entry.dirZ - floatingOriginOffset.z);
			}
		}
		return waypoint;
	}

	private void InsertProcedure(ProcedureData procedure)
	{
		MinimapRenderer renderer = Plugin.Renderer;
		if ((Object)renderer == (Object)null || procedure == null || procedure.waypoints == null || procedure.waypoints.Count == 0)
		{
			return;
		}
		if (_selectedWaypoint == null)
		{
			_navStatus = "select a route waypoint first (left-click it)";
			return;
		}
		int num = renderer.Waypoints.IndexOf(_selectedWaypoint);
		if (num < 0)
		{
			_navStatus = "selected waypoint is not in the current route";
			return;
		}
		Vector3 floatingOriginOffset = renderer.GetFloatingOriginOffset();
		List<Waypoint> list = new List<Waypoint>(renderer.Waypoints);
		List<Waypoint> list2 = new List<Waypoint>();
		int num2 = 1;
		foreach (RouteEntryData waypoint in procedure.waypoints)
		{
			if (waypoint != null)
			{
				list2.Add(BuildRouteWaypoint(waypoint, floatingOriginOffset, num2++));
			}
		}
		if (list2.Count == 0)
		{
			return;
		}
		list.InsertRange(num + 1, list2);
		renderer.ReplaceWaypoints(list);
		_selectedWaypoint = list2[list2.Count - 1];
		_navStatus = "inserted " + procedure.name + " (" + list2.Count + " wp) after " + list[num].Label;
	}

	private void DrawNavProcTab()
	{
		NavGroupData active = NavDataStore.Active;
		GUILayout.Label("ARRIVAL / DEPARTURE PROCEDURES (" + active.procedures.Count + ")", _mcpLabel);
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		GUILayout.Label("NAME", _mcpHint, GUILayout.Width(46f));
		_navProcNameBuf = GUILayout.TextField(_navProcNameBuf, GUILayout.Width(120f));
		if (BtnW(_navProcType, 54f))
		{
			_navProcType = ((_navProcType == "ARR") ? "DEP" : "ARR");
		}
		if (BtnW("NEW", 50f))
		{
			NavDataStore.MarkUndo();
			ProcedureData procedureData = new ProcedureData();
			procedureData.name = NavDataStore.UniqueProcedureName(active, _navProcNameBuf);
			procedureData.type = _navProcType;
			active.procedures.Add(procedureData);
			_selProc = procedureData.name;
			_navProcAirportBuf = "";
			_navProcTmaBuf = "";
			NavDataStore.Dirty = true;
		}
		GUILayout.EndHorizontal();
		foreach (ProcedureData procedure in active.procedures.ToList())
		{
			if (procedure == null)
			{
				continue;
			}
			bool flag = _selProc == procedure.name;
			string text = "[" + procedure.type + "] " + procedure.name + "  " + procedure.airport + "  (" + procedure.waypoints.Count + ")";
			if (GUILayout.Button((flag ? "> " : "  ") + text, GUILayout.Height(22f)))
			{
				_selProc = procedure.name;
				_navProcNameBuf = procedure.name;
				_navProcType = procedure.type;
				_navProcAirportBuf = procedure.airport;
				_navProcTmaBuf = procedure.tma;
			}
		}
		ProcedureData procedureData2 = active.procedures.FirstOrDefault((ProcedureData p) => p != null && p.name == _selProc);
		if (procedureData2 == null)
		{
			return;
		}
		GUILayout.Space(4f);
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		GUILayout.Label("NAME", _mcpHint, GUILayout.Width(46f));
		_navProcNameBuf = GUILayout.TextField(_navProcNameBuf, GUILayout.Width(120f));
		if (BtnW("RENAME", 72f))
		{
			NavDataStore.MarkUndo();
			procedureData2.name = NavDataStore.UniqueProcedureName(active, _navProcNameBuf);
			_selProc = procedureData2.name;
			NavDataStore.Dirty = true;
		}
		if (BtnW(procedureData2.type, 54f))
		{
			NavDataStore.MarkUndo();
			procedureData2.type = ((procedureData2.type == "ARR") ? "DEP" : "ARR");
			_navProcType = procedureData2.type;
			NavDataStore.Dirty = true;
		}
		if (BtnW("DEL", 48f))
		{
			NavDataStore.MarkUndo();
			active.procedures.Remove(procedureData2);
			_selProc = "";
			NavDataStore.Dirty = true;
			GUILayout.EndHorizontal();
			return;
		}
		GUILayout.EndHorizontal();
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		GUILayout.Label("AIRPORT", _mcpHint, GUILayout.Width(58f));
		_navProcAirportBuf = GUILayout.TextField(_navProcAirportBuf, GUILayout.Width(60f)).ToUpperInvariant();
		if (_navProcAirportBuf != procedureData2.airport)
		{
			NavDataStore.MarkUndo();
			procedureData2.airport = NavDataStore.NormalizeAirportCode(_navProcAirportBuf);
			NavDataStore.Dirty = true;
		}
		GUILayout.Label("TMA", _mcpHint, GUILayout.Width(34f));
		_navProcTmaBuf = GUILayout.TextField(_navProcTmaBuf, GUILayout.Width(56f)).ToUpperInvariant();
		if (_navProcTmaBuf != procedureData2.tma)
		{
			NavDataStore.MarkUndo();
			procedureData2.tma = NavDataStore.NormalizeTma(_navProcTmaBuf);
			NavDataStore.Dirty = true;
		}
		GUILayout.EndHorizontal();
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		if (BtnW("FROM CURRENT ROUTE", 150f))
		{
			NavDataStore.MarkUndo();
			SavedRouteData savedRouteData = BuildCurrentRoute(procedureData2.name);
			procedureData2.waypoints = savedRouteData.waypoints;
			NavDataStore.Dirty = true;
		}
		if (BtnW("ADD SELECTED POINT", 140f) && _selNavPoint != null)
		{
			NavDataStore.MarkUndo();
			NavGroupData navGroupData = NavDataStore.GroupOf(_selNavPoint);
			RouteEntryData routeEntryData = new RouteEntryData();
			routeEntryData.kind = "permanent";
			routeEntryData.group = ((navGroupData != null) ? navGroupData.name : active.name);
			routeEntryData.code = _selNavPoint.code;
			routeEntryData.codeType = _selNavPoint.codeType;
			routeEntryData.tma = _selNavPoint.terminal;
			RouteEntryData routeEntryData2 = procedureData2.waypoints.LastOrDefault();
			routeEntryData.altitude = ((routeEntryData2 != null) ? routeEntryData2.altitude : _selNavPoint.elevation);
			routeEntryData.speed = ((routeEntryData2 != null) ? routeEntryData2.speed : 100f);
			if (_selNavPoint.IsLandingPoint())
			{
				routeEntryData.landing = true;
				routeEntryData.glideAngle = _selNavPoint.glideAngle;
				routeEntryData.glideLength = _selNavPoint.glideLength;
				routeEntryData.hasDir = _selNavPoint.hasDir;
				routeEntryData.dirX = _selNavPoint.dirX;
				routeEntryData.dirZ = _selNavPoint.dirZ;
			}
			procedureData2.waypoints.Add(routeEntryData);
			NavDataStore.Dirty = true;
		}
		GUILayout.EndHorizontal();
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		if (BtnW("INSERT AFTER SELECTED WPT", 210f, _selectedWaypoint != null))
		{
			InsertProcedure(procedureData2);
		}
		GUILayout.Label((_selectedWaypoint != null) ? ("anchor " + _selectedWaypoint.Label) : "select a route waypoint first", _mcpHint);
		GUILayout.EndHorizontal();
		GUILayout.Label("WAYPOINTS (" + procedureData2.waypoints.Count + ")", _mcpHint);
		for (int i = 0; i < procedureData2.waypoints.Count; i++)
		{
			RouteEntryData routeEntryData3 = procedureData2.waypoints[i];
			if (routeEntryData3 == null)
			{
				continue;
			}
			string text2 = ((routeEntryData3.kind == "permanent") ? (routeEntryData3.code + " " + routeEntryData3.codeType) : (routeEntryData3.label + " custom"));
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			GUILayout.Label((i + 1) + ". " + text2, _mcpStatus, GUILayout.Width(290f));
			if (BtnW("X", 30f))
			{
				NavDataStore.MarkUndo();
				procedureData2.waypoints.RemoveAt(i);
				NavDataStore.Dirty = true;
				GUILayout.EndHorizontal();
				break;
			}
			GUILayout.EndHorizontal();
		}
	}

	private void DrawNavRouteTab()
	{
		NavGroupData active = NavDataStore.Active;
		GUILayout.Label("CURRENT ROUTE", _mcpLabel);
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		GUILayout.Label("NAME", _mcpHint, GUILayout.Width(46f));
		_navRouteNameBuf = GUILayout.TextField(string.IsNullOrEmpty(_navRouteNameBuf) ? ("Route " + DateTime.Now.ToString("HHmm")) : _navRouteNameBuf, GUILayout.Width(190f));
		if (BtnW("SAVE CURRENT", 120f))
		{
			SaveCurrentRoute(active, _navRouteNameBuf);
		}
		if (BtnW("EXPORT", 74f))
		{
			SavedRouteData savedRouteData = BuildCurrentRoute(_navRouteNameBuf);
			string text = NavDataStore.ExportRoute(savedRouteData);
			_navStatus = "exported " + text;
		}
		GUILayout.EndHorizontal();
		GUILayout.Label("SAVED ROUTES (" + active.routes.Count + ")", _mcpLabel);
		foreach (SavedRouteData route in active.routes.ToList())
		{
			if (route == null)
			{
				continue;
			}
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			GUILayout.Label(route.name + "  (" + route.waypoints.Count + " wp)", _mcpStatus, GUILayout.Width(250f));
			if (BtnW("DUP", 48f))
			{
				SavedRouteData savedRouteData2 = CloneRoute(route);
				savedRouteData2.name = NavDataStore.UniqueRouteName(active, NavDataStore.Callsign() + " " + route.name);
				savedRouteData2.group = active.name;
				active.routes.Add(savedRouteData2);
				NavDataStore.SaveRoute(savedRouteData2);
			}
			if (BtnW("DEL", 48f))
			{
				NavDataStore.DeleteRoute(route);
				active.routes.Remove(route);
			}
			GUILayout.EndHorizontal();
		}
	}

	private void DrawNavSyncTab()
	{
		GUILayout.Label("IMPORT / EXPORT", _mcpLabel);
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		if (BtnW("EXPORT GROUP", 110f))
		{
			_navStatus = "exported " + NavDataStore.ExportGroup(NavDataStore.Active);
		}
		if (BtnW("EXPORT ROUTE", 110f))
		{
			_navStatus = "exported " + NavDataStore.ExportRoute(BuildCurrentRoute(_navRouteNameBuf));
		}
		if (BtnW("OPEN FOLDER", 100f))
		{
			Application.OpenURL("file://" + NavDataStore.GroupsDir.Replace("\\", "/"));
		}
		GUILayout.EndHorizontal();
		GUILayout.Label("FILES", _mcpHint);
		if (Time.unscaledTime >= _navFilesAt)
		{
			_navFilesAt = Time.unscaledTime + 2f;
			try
			{
				_navFiles = Directory.GetFiles(NavDataStore.GroupsDir, "*" + NavDataStore.Extension)
					.Concat(Directory.GetFiles(NavDataStore.RoutesDir, "*" + NavDataStore.Extension))
					.ToList();
			}
			catch (Exception ex)
			{
				_navFiles = new List<string>();
				_navStatus = ex.Message;
			}
		}
		foreach (string item in _navFiles.Take(60))
		{
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			GUILayout.Label(Path.GetFileName(item), _mcpStatus, GUILayout.Width(250f));
			if (BtnW("IMPORT", 70f))
			{
				NavDataStore.MarkUndo();
				string message;
				bool flag = NavDataStore.ImportFile(item, out message);
				_navStatus = message;
				if (flag && NavDataStore.Groups.Count > 0)
				{
					NavDataStore.ActiveIndex = NavDataStore.Groups.Count - 1;
				}
				_navFilesAt = 0f;
			}
			GUILayout.EndHorizontal();
		}
		GUILayout.Space(6f);
		GUILayout.Label("URL", _mcpLabel);
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		_navUrl = GUILayout.TextField(_navUrl, GUILayout.Width(300f));
		if (BtnW("DOWNLOAD", 96f) && !string.IsNullOrWhiteSpace(_navUrl))
		{
			StartCoroutine(DownloadNavUrl(_navUrl.Trim()));
		}
		GUILayout.EndHorizontal();
		if (!string.IsNullOrEmpty(_navStatus))
		{
			GUILayout.Label(_navStatus, _mcpHint);
		}
	}

	private IEnumerator DownloadNavUrl(string url)
	{
		if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
		{
			_navStatus = "only http/https allowed";
			yield break;
		}
		using (UnityWebRequest request = UnityWebRequest.Get(url))
		{
			request.timeout = 10;
			yield return request.SendWebRequest();
			if (request.result != UnityWebRequest.Result.Success)
			{
				_navStatus = "download failed: " + request.error;
				yield break;
			}
			string text = request.downloadHandler.text;
			if (text.Length > 2097152)
			{
				_navStatus = "file too large (>2 MB)";
				yield break;
			}
			string message;
			NavDataStore.MarkUndo();
			bool flag = NavDataStore.ImportText(text, out message);
			_navStatus = message;
			if (flag && NavDataStore.Groups.Count > 0)
			{
				NavDataStore.ActiveIndex = NavDataStore.Groups.Count - 1;
			}
		}
	}

	// ---------------- 鑸嚎淇濆瓨 / 鍔犺浇 ----------------

	private SavedRouteData BuildCurrentRoute(string name)
	{
		SavedRouteData savedRouteData = new SavedRouteData();
		savedRouteData.name = string.IsNullOrWhiteSpace(name) ? "Route" : name.Trim();
		MinimapRenderer renderer = Plugin.Renderer;
		if ((Object)renderer == null)
		{
			return savedRouteData;
		}
		Vector3 floatingOriginOffset = renderer.GetFloatingOriginOffset();
		foreach (Waypoint waypoint in renderer.Waypoints)
		{
			if (waypoint == null)
			{
				continue;
			}
			RouteEntryData routeEntryData = new RouteEntryData();
			routeEntryData.altitude = waypoint.Altitude;
			routeEntryData.speed = waypoint.Speed;
			routeEntryData.radiusManual = waypoint.RadiusManual;
			routeEntryData.radius = waypoint.TurnRadiusM;
			routeEntryData.landing = waypoint.IsLanding;
			routeEntryData.glideAngle = waypoint.GlideAngleDeg;
			routeEntryData.glideLength = waypoint.GlideLengthM;
			routeEntryData.hasDir = waypoint.HasDir;
			routeEntryData.dirOwned = waypoint.DirRouteOwned;
			routeEntryData.dirX = waypoint.DirPos.x + floatingOriginOffset.x;
			routeEntryData.dirZ = waypoint.DirPos.z + floatingOriginOffset.z;
			if (waypoint.IsPermRef())
			{
				routeEntryData.kind = "permanent";
				routeEntryData.group = waypoint.PermGroup;
				routeEntryData.code = waypoint.PermCode;
				routeEntryData.codeType = waypoint.PermCodeType;
				routeEntryData.tma = waypoint.PermTma;
			}
			else
			{
				routeEntryData.kind = "custom";
				routeEntryData.label = waypoint.Label;
				routeEntryData.x = waypoint.GlobalPos.x;
				routeEntryData.z = waypoint.GlobalPos.z;
			}
			savedRouteData.waypoints.Add(routeEntryData);
		}
		return savedRouteData;
	}

	private void LoadRoute(SavedRouteData route)
	{
		MinimapRenderer renderer = Plugin.Renderer;
		if ((Object)renderer == null || route == null || route.waypoints == null)
		{
			return;
		}
		NavDataStore.EnsureLoaded();
		Vector3 floatingOriginOffset = renderer.GetFloatingOriginOffset();
		List<Waypoint> list = new List<Waypoint>();
		int num = 1;
		foreach (RouteEntryData entry in route.waypoints)
		{
			if (entry == null)
			{
				continue;
			}
			Waypoint waypoint = new Waypoint();
			waypoint.Altitude = entry.altitude;
			waypoint.Speed = entry.speed;
			waypoint.RadiusManual = entry.radiusManual;
			waypoint.TurnRadiusM = entry.radius;
			waypoint.IsLanding = entry.landing;
			waypoint.GlideAngleDeg = entry.glideAngle;
			waypoint.GlideLengthM = entry.glideLength;
			waypoint.HasDir = entry.hasDir;
			waypoint.DirRouteOwned = entry.dirOwned;
			waypoint.Enabled = true;
			if (entry.kind == "permanent")
			{
				NavPointData navPointData = NavDataStore.FindPoint(entry.group, entry.code, entry.tma);
				if (navPointData != null)
				{
					NavGroupData navGroupData = NavDataStore.GroupOf(navPointData);
					waypoint.PermGroup = ((navGroupData != null) ? navGroupData.name : entry.group);
					waypoint.PermCode = navPointData.code;
					waypoint.PermCodeType = navPointData.codeType;
					waypoint.PermTma = navPointData.terminal;
					waypoint.Label = navPointData.code;
					waypoint.WorldPos = new Vector3(navPointData.x - floatingOriginOffset.x, entry.altitude, navPointData.z - floatingOriginOffset.z);
					waypoint.GlobalPos = new Vector3(navPointData.x, entry.altitude + floatingOriginOffset.y, navPointData.z);
					if (navPointData.IsLandingPoint())
					{
						waypoint.IsLanding = true;
						waypoint.Altitude = navPointData.elevation;
						waypoint.WorldPos = new Vector3(navPointData.x - floatingOriginOffset.x, navPointData.elevation, navPointData.z - floatingOriginOffset.z);
						waypoint.GlobalPos = new Vector3(navPointData.x, navPointData.elevation + floatingOriginOffset.y, navPointData.z);
						waypoint.GlideAngleDeg = navPointData.glideAngle;
						waypoint.GlideLengthM = navPointData.glideLength;
						if (entry.dirOwned && entry.hasDir)
						{
							waypoint.HasDir = true;
							waypoint.DirPos = new Vector3(entry.dirX - floatingOriginOffset.x, navPointData.elevation, entry.dirZ - floatingOriginOffset.z);
						}
						else
						{
							waypoint.HasDir = navPointData.hasDir;
							waypoint.DirPos = new Vector3(navPointData.dirX - floatingOriginOffset.x, navPointData.elevation, navPointData.dirZ - floatingOriginOffset.z);
						}
						waypoint.Label = (string.IsNullOrEmpty(navPointData.name) ? (navPointData.parent + " RWY" + navPointData.designator) : navPointData.name);
					}
					if (entry.hasDir && !navPointData.IsLandingPoint())
					{
						waypoint.DirPos = new Vector3(entry.dirX - floatingOriginOffset.x, entry.altitude + floatingOriginOffset.y, entry.dirZ - floatingOriginOffset.z);
					}
				}
				else
				{
					// unresolved ref
					waypoint.PermGroup = entry.group;
					waypoint.PermCode = entry.code;
					waypoint.PermCodeType = entry.codeType;
					waypoint.PermTma = entry.tma;
					waypoint.Label = "?" + entry.code;
					waypoint.WorldPos = new Vector3(0f, entry.altitude, 0f);
					waypoint.GlobalPos = new Vector3(0f, entry.altitude + floatingOriginOffset.y, 0f);
					waypoint.Enabled = false;
				}
			}
			else
			{
				waypoint.Label = string.IsNullOrEmpty(entry.label) ? ("WP" + num) : entry.label;
				waypoint.WorldPos = new Vector3(entry.x - floatingOriginOffset.x, entry.altitude, entry.z - floatingOriginOffset.z);
				waypoint.GlobalPos = new Vector3(entry.x, entry.altitude + floatingOriginOffset.y, entry.z);
				waypoint.TurnRadiusM = (entry.radiusManual ? entry.radius : RouteMath.WaypointMinRadius(waypoint));
				if (entry.hasDir)
				{
					waypoint.DirPos = new Vector3(entry.dirX - floatingOriginOffset.x, entry.altitude + floatingOriginOffset.y, entry.dirZ - floatingOriginOffset.z);
				}
			}
			list.Add(waypoint);
			num++;
		}
		renderer.ReplaceWaypoints(list);
		renderer.ResyncRouteTargets();
	}

	private void SaveCurrentRoute(NavGroupData group, string name)
	{
		if (group == null || (Object)Plugin.Renderer == (Object)null)
		{
			return;
		}
		if (Plugin.Renderer.Waypoints.Count == 0)
		{
			_navStatus = "current route is empty";
			return;
		}
		SavedRouteData savedRouteData = BuildCurrentRoute(name);
		string routeName = savedRouteData.name;
		SavedRouteData existing = group.routes.FirstOrDefault((SavedRouteData r) => r != null && r.name == routeName);
		if (existing != null)
		{
			existing.waypoints = savedRouteData.waypoints;
			existing.group = group.name;
			NavDataStore.SaveRoute(existing);
			_navStatus = "updated route " + existing.name;
			return;
		}
		savedRouteData.name = NavDataStore.UniqueRouteName(group, savedRouteData.name);
		savedRouteData.group = group.name;
		group.routes.Add(savedRouteData);
		NavDataStore.SaveRoute(savedRouteData);
		_navStatus = "saved route " + savedRouteData.name;
	}

	private void OpenSaveRouteDialog()
	{
		NavDataStore.EnsureLoaded();
		_saveRouteDialog = true;
		_saveRouteGroup = NavDataStore.ActiveIndex;
		if (string.IsNullOrEmpty(_saveRouteName))
		{
			_saveRouteName = "Route " + DateTime.Now.ToString("HHmm");
		}
	}

	private void HandleSaveShortcut()
	{
		if (_navEditMode)
		{
			NavDataStore.SaveActive();
			_navStatus = "group saved";
		}
		else
		{
			OpenSaveRouteDialog();
		}
	}

	private void DrawSaveRouteDialog()
	{
		if (!_saveRouteDialog)
		{
			return;
		}
		InitMcp();
		float num = 380f;
		float num2 = 70f + (float)NavDataStore.Groups.Count * 26f;
		Rect rect = new Rect(((float)Screen.width - num) * 0.5f, ((float)Screen.height - num2) * 0.5f, num, num2);
		FillRect(rect, new Color(0.05f, 0.06f, 0.07f, 0.99f));
		DrawBezelFrame(rect, true);
		GUI.Label(new Rect(rect.x + 10f, rect.y + 4f, rect.width - 20f, 22f), "SAVE CURRENT ROUTE TO GROUP", _mcpTitle);
		for (int i = 0; i < NavDataStore.Groups.Count; i++)
		{
			NavGroupData navGroupData = NavDataStore.Groups[i];
			if (FlatButton(new Rect(rect.x + 10f, rect.y + 30f + (float)i * 26f, rect.width - 20f, 22f), navGroupData.name, _saveRouteGroup == i))
			{
				_saveRouteGroup = i;
			}
		}
		float num3 = rect.y + 34f + (float)NavDataStore.Groups.Count * 26f;
		GUILayout.BeginArea(new Rect(rect.x + 10f, num3, rect.width - 20f, 26f));
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		_saveRouteName = GUILayout.TextField(_saveRouteName, GUILayout.Width(200f));
		if (BtnW("SAVE", 64f))
		{
			if (_saveRouteGroup >= 0 && _saveRouteGroup < NavDataStore.Groups.Count)
			{
				SaveCurrentRoute(NavDataStore.Groups[_saveRouteGroup], _saveRouteName);
			}
			_saveRouteDialog = false;
			GUIUtility.keyboardControl = 0;
		}
		if (BtnW("CANCEL", 74f))
		{
			_saveRouteDialog = false;
			GUIUtility.keyboardControl = 0;
		}
		GUILayout.EndHorizontal();
		GUILayout.EndArea();
	}

	// ---------------- 鍐茬獊寮圭獥 / 妯℃€?----------------

	private void OpenNavConflict(List<NavPointData> candidates, string purpose, Vector2 click)
	{
		_conflictList = candidates;
		_conflictPurpose = purpose;
		_conflictClick = click;
	}

	private void DrawNavModals()
	{
		DrawSaveRouteDialog();
		if (_conflictList == null || _conflictList.Count == 0)
		{
			return;
		}
		InitMcp();
		float num = 430f;
		float num2 = 46f + (float)_conflictList.Count * 24f;
		Rect rect = new Rect(((float)Screen.width - num) * 0.5f, ((float)Screen.height - num2) * 0.5f, num, num2);
		FillRect(rect, new Color(0.05f, 0.06f, 0.07f, 0.99f));
		DrawBezelFrame(rect, true);
		GUI.Label(new Rect(rect.x + 10f, rect.y + 4f, rect.width - 20f, 22f), "WAYPOINT GROUP CONFLICT - CHOOSE ONE", _mcpTitle);
		for (int i = 0; i < _conflictList.Count; i++)
		{
			NavPointData navPointData = _conflictList[i];
			NavGroupData navGroupData = NavDataStore.GroupOf(navPointData);
			string text = ((navGroupData != null) ? navGroupData.name : "?") + "   " + navPointData.code + "   " + navPointData.kind;
			if (navPointData.terminal.Length == 4)
			{
				text = text + "   TMA " + navPointData.terminal;
			}
			if (FlatButton(new Rect(rect.x + 10f, rect.y + 28f + (float)i * 24f, rect.width - 20f, 21f), text, false))
			{
				NavPointData chosen = navPointData;
				_conflictList = null;
				if (_conflictPurpose == "route-insert")
				{
					InsertPermanentRef(chosen, _selectedWaypoint);
				}
				else if (_conflictPurpose == "route-load")
				{
				}
				return;
			}
		}
		if (FlatButton(new Rect(rect.right - 80f, rect.y + 4f, 70f, 20f), "CANCEL", false))
		{
			_conflictList = null;
		}
	}

	// ---------------- 澶嶅埗 ----------------

	private static void SyncPointName(NavPointData point, string oldCode)
	{
		if (point != null && (string.IsNullOrEmpty(point.name) || point.name == oldCode))
		{
			point.name = point.code;
		}
	}

	private static void SyncTerminalMembership(NavGroupData group, NavPointData point, string oldCode)
	{
		if (group == null || point == null)
		{
			return;
		}
		foreach (TerminalData terminal in group.terminals)
		{
			if (terminal != null && terminal.waypoints != null && !string.IsNullOrEmpty(oldCode))
			{
				terminal.waypoints.Remove(oldCode);
			}
		}
		if (!string.IsNullOrEmpty(point.terminal))
		{
			TerminalData terminalData = NavDataStore.FindTerminal(group, point.terminal);
			if (terminalData != null)
			{
				if (terminalData.waypoints == null)
				{
					terminalData.waypoints = new List<string>();
				}
				if (!terminalData.waypoints.Contains(point.code))
				{
					terminalData.waypoints.Add(point.code);
				}
			}
		}
	}

	private static NavPointData ClonePoint(NavPointData p)
	{
		NavPointData navPointData = new NavPointData();
		navPointData.kind = p.kind;
		navPointData.codeType = p.codeType;
		navPointData.code = p.code;
		navPointData.name = p.name;
		navPointData.terminal = p.terminal;
		navPointData.x = p.x;
		navPointData.z = p.z;
		navPointData.elevation = p.elevation;
		navPointData.frequency = p.frequency;
		navPointData.parent = p.parent;
		navPointData.designator = p.designator;
		navPointData.glideAngle = p.glideAngle;
		navPointData.glideLength = p.glideLength;
		navPointData.ils = p.ils;
		navPointData.hasDir = p.hasDir;
		navPointData.dirX = p.dirX;
		navPointData.dirZ = p.dirZ;
		navPointData.runways = p.runways.Select((RunwayData r) => new RunwayData
		{
			heading = r.heading,
			length = r.length,
			width = r.width,
			ils = r.ils
		}).ToList();
		return navPointData;
	}

	private static ProcedureData CloneProcedure(ProcedureData p)
	{
		ProcedureData procedureData = new ProcedureData();
		procedureData.name = p.name;
		procedureData.type = p.type;
		procedureData.airport = p.airport;
		procedureData.tma = p.tma;
		SavedRouteData savedRouteData = new SavedRouteData();
		savedRouteData.waypoints = p.waypoints;
		procedureData.waypoints = CloneRoute(savedRouteData).waypoints;
		return procedureData;
	}

	private static SavedRouteData CloneRoute(SavedRouteData r)
	{
		SavedRouteData savedRouteData = new SavedRouteData();
		savedRouteData.name = r.name;
		foreach (RouteEntryData waypoint in r.waypoints)
		{
			savedRouteData.waypoints.Add(new RouteEntryData
			{
				kind = waypoint.kind,
				group = waypoint.group,
				code = waypoint.code,
				codeType = waypoint.codeType,
				tma = waypoint.tma,
				label = waypoint.label,
				x = waypoint.x,
				z = waypoint.z,
				altitude = waypoint.altitude,
				speed = waypoint.speed,
				radius = waypoint.radius,
				radiusManual = waypoint.radiusManual,
				landing = waypoint.landing,
				glideAngle = waypoint.glideAngle,
				glideLength = waypoint.glideLength,
				hasDir = waypoint.hasDir,
				dirOwned = waypoint.dirOwned,
				dirX = waypoint.dirX,
				dirZ = waypoint.dirZ
			});
		}
		return savedRouteData;
	}
}
