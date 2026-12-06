using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace SP2Minimap;

public partial class MinimapGui : MonoBehaviour
{
	private Texture2D _dotTex;

	private Texture2D _triTex;

	private Texture2D _squareTex;

	private Texture2D _wpTex;

	private Rect _rect;

	private Rect _panelRect;

	private Vector2 _scroll;

	private GUIStyle _labelStyle;

	private GUIStyle _wpStyle;

	private GUIStyle _wpNumStyle;

	private GUIStyle _insertHintStyle;

	private bool _isDragging;

	private bool _isDraggingPanel;

	private bool _isResizingPanel;

	private Vector2 _dragStart;

	private Vector2 _panelDragStart;

	private Vector2 _panelResizeStart;

	private float _dragStartOffsetX;

	private float _dragStartOffsetY;

	private float _panelStartX;

	private float _panelStartY;

	private float _panelStartW;

	private float _panelStartH;

	private Vector3 _dragStartPanOffset;

	private Waypoint _draggingWaypoint;

	private Vector2 _lastWpMousePos;

	private bool _lastFullscreen;

	private bool _fullEditOpen;

	private bool _navTabOpen = true;

	private int _navTab;

	private readonly E6BGui _e6b = new E6BGui();

	private bool _mapInPanel;

	private bool _noteOpen;

	private bool _noteLoaded;

	private bool _noteDirty;

	private float _noteSaveAt;

	private string _noteText = string.Empty;

	private bool _quickMouseOverInput;

	private string _quickInputMode;

	private string _quickInputText = string.Empty;

	private Rect _quickInputRect;

	private Rect _quickInputCellRect;

	private Rect _quickKeepRect;

	private bool _quickInputFocusPending;

	private GUIStyle _mcpInput;

	private GUIStyle _mcpCellLabel;

	private GUIStyle _mcpCellValue;

	private GUIStyle _mcpHint;

	private GUIStyle _mcpHintC;

	private GUIStyle _mcpStatusRight;

	private int _editingWaypointId = -1;

	private float _arcLogAt;

	private float _dirLogAt;

	private bool _legendOpen = true;

	private Rect _legendRect;

	private Rect _legendHeaderRect;

	private Rect _legendTabRect;

	private readonly List<Rect> _legendHitRects = new List<Rect>();

	private readonly List<ConfigEntry<bool>> _legendHitToggles = new List<ConfigEntry<bool>>();

	private sealed class LegendRow
	{
		public string label;

		public Texture2D tex;

		public string textIcon;

		public Color color;

		public ConfigEntry<bool> toggle;

		public ConfigEntry<bool> master;

		public bool line;

		public bool dashed;

		public bool arrow;

		public bool section;
	}

	private Waypoint _propertyWaypoint;

	private Rect _propertyRect;

	private Vector2 _propertyPos;

	private bool _propertyDragging;

	private Vector2 _propertyDragStart;

	private Rect _ilsRect;

	// 当前选中的航点（仅用于地图上高亮）。
	private Waypoint _selectedWaypoint;

	// 正在拖拽的降落方向手柄。
	private Waypoint _draggingLandingDir;

	private string _mcpPressMode;

	private string _mcpSelectorMode;

	private Vector2 _mcpPressPos;

	private float _mcpPressTime;

	private float _mcpNextRepeat;

	private bool _mcpSelectorOpen;

	private int _mcpStepIndex;

	private Rect _settingsRect;

	private ConfigEntry<KeyCode> _rebindEntry;

	private string _rebindLabel;

	private int _rebindStartFrame;

	private static readonly Color ColRowBg = new Color(0.175f, 0.185f, 0.205f, 1f);

	private static readonly Color ColBezel = new Color(0.34f, 0.36f, 0.4f, 1f);

	private static readonly Color ColDisplay = new Color(0.015f, 0.02f, 0.025f, 1f);

	private static readonly Color ColAmber = new Color(0.21f, 0.85f, 0.8f, 1f);

	private static readonly Color ColGreen = new Color(0.22f, 0.75f, 0.48f, 1f);

	private static readonly Color ColDim = new Color(0.86f, 0.88f, 0.92f, 1f);

	private static readonly Color ColText = new Color(0.95f, 0.96f, 0.98f, 1f);

	private static readonly Color ColBtn = new Color(0.2f, 0.21f, 0.24f, 1f);

	private static readonly Color ColBtnOn = new Color(0.1f, 0.3f, 0.28f, 1f);

	private static readonly Color ColPanelBg = new Color(0.1f, 0.11f, 0.125f, 1f);

	private static readonly Color ColWp = new Color(0.8f, 0.4f, 1f, 1f);

	private static readonly Color ColWpActive = new Color(1f, 0.62f, 1f, 1f);

	private static readonly Color ColWpLine = new Color(0.72f, 0.36f, 0.98f, 0.6f);

	private GUIStyle _mcpTitle;

	private GUIStyle _mcpLabel;

	private GUIStyle _mcpDisplay;

	private GUIStyle _mcpBtn;

	private GUIStyle _mcpBtnOn;

	private GUIStyle _mcpStatus;

	private bool _mcpReady;

	private static string NotePath => Path.Combine(Application.persistentDataPath, "SimpleATC-notepad.txt");

	private void NumberField(string id, ref string buf, ref bool editing, float value, float min, float max, string fmt, float width, Action<float> apply)
	{
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Invalid comparison between Unknown and I4
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Invalid comparison between Unknown and I4
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Invalid comparison between Unknown and I4
		if (!(GUI.GetNameOfFocusedControl() == id) && !editing)
		{
			buf = value.ToString(fmt);
		}
		GUI.SetNextControlName(id);
		string text = GUILayout.TextField(buf, new GUILayoutOption[1] { GUILayout.Width(width) });
		if (GUI.GetNameOfFocusedControl() == id)
		{
			buf = text;
			editing = true;
			if ((int)Event.current.type == 4 && ((int)Event.current.keyCode == 13 || (int)Event.current.keyCode == 271))
			{
				if (float.TryParse(buf, out var result))
				{
					apply(Mathf.Clamp(result, min, max));
				}
				editing = false;
				GUI.FocusControl((string)null);
				Event.current.Use();
			}
		}
		else if (editing)
		{
			if (float.TryParse(buf, out var result2))
			{
				apply(Mathf.Clamp(result2, min, max));
			}
			editing = false;
		}
	}

	private void Start()
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		_dotTex = MakeCircleTex(Color.white, 16);
		_triTex = MakeTriangleTex(Color.white, 16);
		_squareTex = MakeSquareTex(Color.white, 16);
		_wpTex = MakeDiamondTex(Color.white, 16);
		InitNavTextures();
		_lastFullscreen = Plugin.IsFullscreen;
	}

	private void Update()
	{
		if (_lastFullscreen != Plugin.IsFullscreen)
		{
			_lastFullscreen = Plugin.IsFullscreen;
			_isDragging = false;
			_draggingWaypoint = null;
			_draggingLandingDir = null;
			Plugin.Renderer?.EndTargetEdit();
		}
		ReleaseStuckKnob();
		if (!Input.GetMouseButton(0) && _draggingWaypoint == null && _draggingLandingDir == null && _vnavDragWp == null)
		{
			Plugin.Renderer?.EndTargetEdit();
		}
		if (_navEditMode && !Plugin.IsFullscreen)
		{
			_navEditMode = false;
			try
			{
				GUIUtility.keyboardControl = 0;
			}
			catch
			{
			}
		}
		// Ctrl+S：编辑模式保存当前组；否则弹出“保存当前航线”对话框。
		// 使用 Input System 回退，legacy Input 失效时也能工作。
		if (Plugin.SaveShortcutDown())
		{
			Plugin.Log.LogInfo((object)"[NAV] Ctrl+S");
			HandleSaveShortcut();
		}
		if (_navEditMode && !Plugin.TextInputActive)
		{
			if (Plugin.UndoShortcutDown())
			{
				DoUndo();
			}
			else if (Plugin.RedoShortcutDown())
			{
				DoRedo();
			}
		}
		// 拖拽航点时按 DEL 删除该航点。
		if (!Plugin.TextInputActive && _draggingWaypoint != null && Input.GetKeyDown(KeyCode.Delete))
		{
			MinimapRenderer dragRenderer = Plugin.Renderer;
			if ((Object)dragRenderer != (Object)null)
			{
				dragRenderer.RemoveWaypoint(_draggingWaypoint);
			}
			if (_propertyWaypoint == _draggingWaypoint)
			{
				_propertyWaypoint = null;
			}
			if (_selectedWaypoint == _draggingWaypoint)
			{
				_selectedWaypoint = null;
			}
			_draggingWaypoint = null;
		}
		// GUI 坐标原点在左上，Input.mousePosition 原点在左下。
		Vector2 mouse = new Vector2(Input.mousePosition.x, (float)Screen.height - Input.mousePosition.y);
		bool hover = Plugin.IsFullscreen
			|| (Plugin.GuiVisible && !Plugin.Minimized && _panelRect.Contains(mouse))
			|| (Plugin.MinimapVisible && !Plugin.Minimized && _rect.Contains(mouse))
			|| (Plugin.MinimapVisible && !Plugin.Minimized && _vnavRect.width > 0f && _vnavRect.Contains(mouse))
			|| (_ilsRect.width > 0f && _ilsRect.Contains(mouse))
			|| (_propertyWaypoint != null && _propertyRect.Contains(mouse))
			|| (_e6b.Open && _e6b.WindowRect.Contains(mouse));
		// 正在拖旋钮/拖面板/拖航点时，即使鼠标滑出 UI 也继续屏蔽，直到松手。
		bool interacting = _knobActive >= 0 || _consoleResizing || _miniResizing || _isDragging || _draggingWaypoint != null || _vnavDragWp != null || _propertyDragging || _rebindEntry != null;
		Plugin.SetInputBlock(hover || interacting || Plugin.TextInputActive);
	}

	private void OnDisable()
	{
		Plugin.SetInputBlock(false);
	}

	private void OnDestroy()
	{
		Plugin.SetInputBlock(false);
	}

	private void OnApplicationFocus(bool focus)
	{
		if (!focus)
		{
			Plugin.SetInputBlock(false);
		}
	}

	private static Texture2D MakeCircleTex(Color color, int size)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Expected Obj, but got Unknown
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		Texture2D val = new Texture2D(size, size, (TextureFormat)4, false);
		float num = (float)size * 0.5f;
		for (int i = 0; i < size; i++)
		{
			for (int j = 0; j < size; j++)
			{
				float num2 = (float)j - num + 0.5f;
				float num3 = (float)i - num + 0.5f;
				val.SetPixel(j, i, (Mathf.Sqrt(num2 * num2 + num3 * num3) <= num) ? color : Color.clear);
			}
		}
		val.Apply();
		return val;
	}

	private static Texture2D MakeTriangleTex(Color color, int size)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Expected Obj, but got Unknown
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		Texture2D val = new Texture2D(size, size, (TextureFormat)4, false);
		float num = (float)size * 0.5f;
		for (int i = 0; i < size; i++)
		{
			float num2 = (float)i / (float)(size - 1);
			float num3 = (1f - num2) * (float)size * 0.5f + 1f;
			for (int j = 0; j < size; j++)
			{
				val.SetPixel(j, i, (Mathf.Abs((float)j - num) <= num3) ? color : Color.clear);
			}
		}
		val.Apply();
		return val;
	}

	private static Texture2D MakeSquareTex(Color color, int size)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Expected Obj, but got Unknown
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		Texture2D val = new Texture2D(size, size, (TextureFormat)4, false);
		for (int i = 0; i < size; i++)
		{
			for (int j = 0; j < size; j++)
			{
				val.SetPixel(j, i, (j < 2 || j >= size - 2 || i < 2 || i >= size - 2) ? color : Color.clear);
			}
		}
		val.Apply();
		return val;
	}

	private static Texture2D MakeDiamondTex(Color color, int size)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Expected Obj, but got Unknown
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		Texture2D val = new Texture2D(size, size, (TextureFormat)4, false);
		float num = (float)size * 0.5f;
		float num2 = (float)size * 0.5f;
		for (int i = 0; i < size; i++)
		{
			for (int j = 0; j < size; j++)
			{
				val.SetPixel(j, i, (Mathf.Abs((float)j - num) + Mathf.Abs((float)i - num2) <= num * 0.9f) ? color : Color.clear);
			}
		}
		val.Apply();
		return val;
	}

	private void OnGUI()
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		InitMcp();
		Plugin.CaptureHotkeyEvent(Event.current);
		Vector2 val = ((Event.current != null) ? Event.current.mousePosition : Vector2.zero);
		Plugin.QuickInputActive = false;
		_quickInputMode = null;
		Plugin.NoteOpen = false;
		_noteOpen = false;
		Plugin.SettingsOpen = false;
		// Input blocking is computed in Update() from the real mouse position.
		if (Plugin.GuiVisible || Plugin.IsFullscreen || Plugin.Minimized)
		{
			if (Plugin.Minimized)
			{
				DrawMinimizedButton();
			}
			else if (Plugin.IsFullscreen)
			{
				DrawFullscreen();
				if (Plugin.GuiVisible)
				{
					DrawPanel();
				}
			}
			else
			{
				DrawPanel();
			}
		}
		_ilsRect = default(Rect);
		if (Plugin.MinimapVisible && !Plugin.Minimized && !Plugin.IsFullscreen)
		{
			DrawMini();
			DrawMiniToolbar();
			DrawVnavPanel();
			DrawIlsWindow();
		}
		DrawQuickInputOverlay();
		_e6b.DrawWindow(Plugin.Renderer);
		DrawWaypointProperties();
		DrawNavModals();
		DrawNavPropertyWindow();
		if (Plugin.SettingsOpen)
		{
			DrawSettingsOverlay();
		}
		DrawActiveLandingHandle(Plugin.Renderer);
		try
		{
			Plugin.TextInputFocused = GUIUtility.keyboardControl != 0;
		}
		catch
		{
			Plugin.TextInputFocused = false;
		}
	}

	private void DrawSettingsOverlay()
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_0168: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_0213: Unknown result type (might be due to invalid IL or missing references)
		//IL_023b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0245: Unknown result type (might be due to invalid IL or missing references)
		//IL_0283: Unknown result type (might be due to invalid IL or missing references)
		//IL_0289: Invalid comparison between Unknown and I4
		//IL_02fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_028d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0294: Invalid comparison between Unknown and I4
		//IL_02cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0348: Unknown result type (might be due to invalid IL or missing references)
		//IL_0351: Unknown result type (might be due to invalid IL or missing references)
		//IL_035a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0363: Unknown result type (might be due to invalid IL or missing references)
		//IL_036c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0375: Unknown result type (might be due to invalid IL or missing references)
		//IL_037e: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_0385: Unknown result type (might be due to invalid IL or missing references)
		//IL_0387: Unknown result type (might be due to invalid IL or missing references)
		//IL_0389: Unknown result type (might be due to invalid IL or missing references)
		//IL_0383: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_039a: Unknown result type (might be due to invalid IL or missing references)
		int depth = GUI.depth;
		GUI.depth = -1000;
		FillRect(new Rect(0f, 0f, (float)Screen.width, (float)Screen.height), new Color(0f, 0f, 0f, 0.55f));
		Rect val = (_settingsRect = new Rect(((float)Screen.width - 460f) * 0.5f, ((float)Screen.height - 330f) * 0.5f, 460f, 330f));
		FillRect(val, ColPanelBg);
		FrameRect(val, ColAmber, 2f);
		GUI.Label(new Rect(val.x + 14f, val.y + 10f, val.width - 50f, 22f), "SETTINGS · HOTKEYS", _mcpTitle);
		if (FlatButton(new Rect(val.xMax - 30f, val.y + 8f, 22f, 18f), "x", on: false))
		{
			Plugin.SettingsOpen = false;
		}
		float y = val.y + 46f;
		SettingRow(ref y, val, "MODIFIER", Plugin.CfgKeyModifier);
		SettingRow(ref y, val, "FULLSCREEN", Plugin.CfgKeyFullscreen);
		SettingRow(ref y, val, "MINIMAP", Plugin.CfgKeyToggle);
		SettingRow(ref y, val, "PANEL", Plugin.CfgKeyGui);
		SettingRow(ref y, val, "ADD WAYPOINT", Plugin.CfgKeyAddWaypointAtCenter);
		SettingRow(ref y, val, "AUTOPILOT", Plugin.CfgKeyToggleNav);
		GUI.Label(new Rect(val.x + 14f, val.yMax - 34f, val.width - 140f, 20f), (_rebindEntry == null) ? "Click REBIND, then press a key or mouse button." : "PRESS A KEY OR MOUSE BUTTON (Esc cancels)…", _mcpStatus);
		if (FlatButton(new Rect(val.xMax - 116f, val.yMax - 38f, 102f, 20f), "RESET KEYS", on: false))
		{
			Plugin.ResetHotkeys();
			_rebindEntry = null;
		}
		Event current = Event.current;
		if (current != null && (int)current.type == 0 && !val.Contains(current.mousePosition))
		{
			Plugin.SettingsOpen = false;
			_rebindEntry = null;
			current.Use();
			GUI.depth = depth;
			return;
		}
		if (_rebindEntry != null)
		{
			Event current2 = Event.current;
			if (current2 != null && (int)current2.type == 4)
			{
				if ((int)current2.keyCode == 27 || (_rebindEntry == Plugin.CfgKeyModifier && (int)current2.keyCode != 0 && !Plugin.IsModifierKey(current2.keyCode)))
				{
					_rebindEntry = null;
				}
				else
				{
					_rebindEntry.Value = current2.keyCode;
					Plugin.Cfg.Save();
					_rebindEntry = null;
				}
				current2.Use();
			}
			else if (current2 != null && (int)current2.type == 0 && Time.frameCount > _rebindStartFrame)
			{
				KeyCode val2 = current2.button switch
				{
					0 => (KeyCode)323, 
					1 => (KeyCode)324, 
					2 => (KeyCode)325, 
					3 => (KeyCode)326, 
					4 => (KeyCode)327, 
					5 => (KeyCode)328, 
					6 => (KeyCode)329, 
					_ => (KeyCode)0, 
				};
				if ((int)val2 != 0)
				{
					if (_rebindEntry == Plugin.CfgKeyModifier && !Plugin.IsModifierKey(val2))
					{
						_rebindEntry = null;
					}
					else
					{
						_rebindEntry.Value = val2;
						Plugin.Cfg.Save();
						_rebindEntry = null;
					}
					current2.Use();
				}
			}
		}
		GUI.depth = depth;
	}

	private void SettingRow(ref float y, Rect panel, string label, ConfigEntry<KeyCode> entry)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		Rect r = new Rect(panel.x + 14f, y, panel.width - 28f, 26f);
		FillRect(r, ColRowBg);
		GUI.Label(new Rect(r.x + 8f, r.y + 4f, r.width - 170f, 18f), label, _mcpLabel);
		GUI.Label(new Rect(r.xMax - 160f, r.y + 4f, 90f, 18f), ((object)entry.Value/*cast due to constrained. prefix*/).ToString(), _mcpStatus);
		if (FlatButton(new Rect(r.xMax - 66f, r.y + 4f, 58f, 18f), "REBIND", _rebindEntry == entry))
		{
			_rebindEntry = entry;
			_rebindLabel = label;
			_rebindStartFrame = Time.frameCount;
			Event.current.Use();
		}
		y += 30f;
	}

	private void DrawMinimizedButton()
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Expected Obj, but got Unknown
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_0152: Unknown result type (might be due to invalid IL or missing references)
		float num = 44f;
		Rect val = new Rect(Plugin.CfgOffsetX.Value, Plugin.CfgOffsetY.Value, num, num);
		Color color = GUI.color;
		GUI.color = new Color(0f, 0f, 0f, 0.8f);
		GUI.DrawTexture(new Rect(val.x - 2f, val.y - 2f, num + 4f, num + 4f), (Texture)(object)_dotTex, (ScaleMode)0);
		GUI.color = new Color(0.25f, 0.55f, 0.9f, 0.95f);
		GUI.DrawTexture(val, (Texture)(object)_dotTex, (ScaleMode)0);
		GUI.color = new Color(0.4f, 0.75f, 1f, 1f);
		GUI.DrawTexture(new Rect(val.x + 3f, val.y + 3f, num - 6f, num - 6f), (Texture)(object)_dotTex, (ScaleMode)0);
		GUI.color = Color.white;
		GUIStyle val2 = new GUIStyle(GUI.skin.label)
		{
			alignment = (TextAnchor)4,
			fontSize = 12,
			fontStyle = (FontStyle)1
		};
		val2.normal.textColor = Color.white;
		GUI.Label(val, "MAP", val2);
		GUI.color = color;
		if (GUI.Button(val, GUIContent.none, GUIStyle.none))
		{
			Plugin.Minimized = false;
		}
	}

	private void DrawMini()
	{
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Invalid comparison between Unknown and I4
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Expected Obj, but got Unknown
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		MinimapRenderer renderer = Plugin.Renderer;
		if ((Object)(object)renderer == (Object)null)
		{
			return;
		}
		_mapInPanel = false;
		float num = Mathf.Clamp(Plugin.CfgSizePx.Value, 120f, 1024f);
		float maxX = Mathf.Max(0f, (float)Screen.width - num);
		float maxY = Mathf.Max(0f, (float)Screen.height - num);
		float px = Mathf.Clamp(Plugin.CfgOffsetX.Value, 0f, maxX);
		float py = Mathf.Clamp(Plugin.CfgOffsetY.Value, 0f, maxY);
		if (!Mathf.Approximately(px, Plugin.CfgOffsetX.Value))
		{
			Plugin.CfgOffsetX.Value = px;
		}
		if (!Mathf.Approximately(py, Plugin.CfgOffsetY.Value))
		{
			Plugin.CfgOffsetY.Value = py;
		}
		_rect = new Rect(px, py, num, num);
		if (!HandleMiniResize()) HandleMiniInput();
		if ((int)Event.current.type == 7)
		{
			FillRect(_rect, ColPanelBg);
			Color oldColor = GUI.color;
			if ((Object)(object)renderer.Tex != (Object)null)
			{
				GUI.DrawTexture(_rect, (Texture)(object)renderer.Tex, (ScaleMode)0, false);
			}
			GUI.color = oldColor;
			DrawBezelFrame(_rect, Plugin.PlacementMode);
			FillRect(new Rect(_rect.xMax - 18f, _rect.yMax - 18f, 16f, 16f), new Color(0.08f, 0.09f, 0.09f, 0.85f));
			for (int gi = 0; gi < 4; gi++) FillRect(new Rect(_rect.xMax - 16f + gi * 4f, _rect.yMax - 4f, 3f, 1f), ColAmber);
			DrawAllIcons(renderer);
			DrawAircraftIcon(renderer);
			if (Plugin.PlacementMode)
			{
				Rect val = new Rect(_rect.x, _rect.yMax - 18f, _rect.width, 18f);
				FillRect(val, new Color(0.85f, 0.55f, 0.05f, 0.85f));
				GUIStyle val2 = new GUIStyle(_mcpStatus);
				val2.alignment = (TextAnchor)4;
				val2.normal.textColor = Color.black;
				GUI.Label(val, "PLACEMENT MODE — CLICK MAP TO ADD WAYPOINT", val2);
			}
		}
	}

	private void DrawMiniToolbar()
	{
		if (_rect.width < 80f)
		{
			_miniToolbarRect = default(Rect);
			return;
		}
		string[] labels = new string[10] { "WPT", "RTE", "NAV", "AIR", "TRF", "TGT", "SPN", "OBJ", "LBL", "AC" };
		ConfigEntry<bool>[] entries = new ConfigEntry<bool>[10]
		{
			Plugin.CfgShowWaypoints,
			Plugin.CfgShowRouteLine,
			Plugin.CfgShowNavData,
			Plugin.CfgShowAirport,
			Plugin.CfgShowTraffic,
			Plugin.CfgShowTarget,
			Plugin.CfgShowSpawn,
			Plugin.CfgShowCustomOBJ,
			Plugin.CfgShowLabels,
			Plugin.CfgShowAircraftMarker
		};
		float gap = 3f;
		int count = labels.Length + 3;
		int perRow = Mathf.Max(4, Mathf.FloorToInt((_rect.width + gap) / 35f));
		perRow = Mathf.Min(perRow, count);
		int rows = Mathf.CeilToInt((float)count / (float)perRow);
		float bw = Mathf.Clamp((_rect.width - gap * (float)(perRow - 1)) / (float)perRow, 22f, 54f);
		float total = bw * (float)perRow + gap * (float)(perRow - 1);
		float totalH = 20f * (float)rows + gap * (float)(rows - 1);
		float y = _rect.yMax + 6f;
		if (y + totalH > (float)Screen.height)
		{
			y = _rect.y - totalH - 6f;
		}
		_miniToolbarRect = new Rect(_rect.x, y, _rect.width, totalH);
		bool headingUp = Plugin.CfgRotateWithHeading.Value;
		bool axisDistance = Plugin.CfgVnavAxisMode.Value != "EVEN";
		string axisLabel = (axisDistance ? "DIST" : "EVEN");
		for (int row = 0; row < rows; row++)
		{
			float x = _rect.x + Mathf.Max(0f, (_rect.width - total) * 0.5f);
			for (int col = 0; col < perRow; col++)
			{
				int num = row * perRow + col;
				if (num >= count)
				{
					break;
				}
				Rect rect = new Rect(x + (bw + gap) * (float)col, y + (20f + gap) * (float)row, bw, 20f);
				if (num < labels.Length)
				{
					if (FlatButton(rect, labels[num], entries[num].Value))
					{
						entries[num].Value = !entries[num].Value;
					}
				}
				else if (num == labels.Length)
				{
					if (FlatButton(rect, "VNAV", Plugin.CfgShowVnav.Value))
					{
						Plugin.CfgShowVnav.Value = !Plugin.CfgShowVnav.Value;
					}
				}
				else if (num == labels.Length + 1)
				{
					if (FlatButton(rect, axisLabel, axisDistance))
					{
						Plugin.CfgVnavAxisMode.Value = (axisDistance ? "EVEN" : "DIST");
					}
				}
				else if (FlatButton(rect, headingUp ? "HDG" : "N", headingUp))
				{
					Plugin.CfgRotateWithHeading.Value = !headingUp;
				}
			}
		}
	}

	private void DrawIlsWindow()
	{
		MinimapRenderer r = Plugin.Renderer;
		Waypoint wp = ((Object)r != (Object)null) ? r.GetActiveWaypoint() : null;
		if (wp == null || !wp.IsLanding || !wp.Enabled)
		{
			return;
		}
		float w = _rect.width;
		float h = _rect.height;
		float x = _rect.x;
		bool vnavBelow = _vnavRect.height > 0f && _vnavRect.y >= _rect.yMax - 1f;
		bool vnavAbove = _vnavRect.height > 0f && _vnavRect.yMax <= _rect.y + 1f;
		float y;
		if (vnavBelow)
		{
			y = _vnavRect.yMax + 8f;
			if (y + h > (float)Screen.height)
			{
				y = _rect.y - 30f - h;
			}
		}
		else if (vnavAbove)
		{
			y = _rect.yMax + 30f;
			if (y + h > (float)Screen.height)
			{
				y = _vnavRect.y - 8f - h;
				if (y < 0f)
				{
					y = _rect.y - 30f - h;
				}
			}
		}
		else
		{
			y = _rect.yMax + 30f;
			if (y + h > (float)Screen.height)
			{
				y = _rect.y - 30f - h;
			}
		}
		y = Mathf.Clamp(y, 0f, Mathf.Max(0f, (float)Screen.height - h));
		_ilsRect = new Rect(x, y, w, h);
		if ((int)Event.current.type != 7)
		{
			return;
		}
		FillRect(_ilsRect, new Color(0.02f, 0.03f, 0.035f, 0.96f));
		DrawBezelFrame(_ilsRect, true);
		FillRect(new Rect(_ilsRect.x + 2f, _ilsRect.y + 2f, w - 4f, 22f), new Color(0.10f, 0.12f, 0.13f, 1f));
		FillRect(new Rect(_ilsRect.x + 2f, _ilsRect.y + 23f, w - 4f, 1f), ColAmber);
		GUI.Label(new Rect(_ilsRect.x + 10f, _ilsRect.y, w - 20f, 24f), "ILS  " + wp.Label + "   " + wp.GlideAngleDeg.ToString("F1") + " deg", _mcpTitle);

		Vector3 pos = r.AircraftPosition;
		Vector3 dir = r.LandingDirection(wp);
		Vector3 thr = wp.WorldPos;
		float length = Mathf.Max(200f, wp.GlideLengthM);
		Vector3 start = thr - dir * length;
		Vector3 p0 = new Vector3(pos.x, 0f, pos.z);
		Vector3 thr0 = new Vector3(thr.x, 0f, thr.z);
		float along = Vector3.Dot(thr0 - p0, dir);
		float sea = r.GetFloatingOriginSeaLevelOrZero();
		float alt = pos.y - sea;
		float tanGs = Mathf.Tan(Mathf.Clamp(wp.GlideAngleDeg, 0.5f, 10f) * ((float)Math.PI / 180f));
		float pathAlt = wp.Altitude + Mathf.Max(0f, along) * tanGs;
		Vector3 right = new Vector3(dir.z, 0f, 0f - dir.x);
		float offRight = Vector3.Dot(p0 - new Vector3(start.x, 0f, start.z), right);
		float locDeg = Mathf.Atan2(offRight, Mathf.Max(along, 100f)) * 57.29578f;
		float gsErrM = alt - pathAlt;
		float gsNeedle = Mathf.Clamp(gsErrM / Mathf.Max(1f, Mathf.Tan(0.7f * ((float)Math.PI / 180f)) * Mathf.Max(along, 100f)), -1f, 1f);
		float locNeedle = Mathf.Clamp(0f - locDeg / 2.5f, -1f, 1f);

		float cx = _ilsRect.center.x;
		float cy = _ilsRect.y + h * 0.42f;
		float s = Mathf.Min(w, h) * 0.26f;
		Color scaleCol = new Color(0.35f, 0.42f, 0.45f, 1f);
		FillRect(new Rect(cx - s, cy - 1f, s * 2f, 2f), scaleCol);
		FillRect(new Rect(cx - 1f, cy - s, 2f, s * 2f), scaleCol);
		for (int i = -2; i <= 2; i++)
		{
			if (i != 0)
			{
				float tx = cx + s * (i * 0.5f);
				FillRect(new Rect(tx - 0.5f, cy - 7f, 1f, 14f), scaleCol);
				float ty = cy + s * (i * 0.5f);
				FillRect(new Rect(cx - 7f, ty - 0.5f, 14f, 1f), scaleCol);
			}
		}
		Color locCol = ((Mathf.Abs(locNeedle) < 0.5f) ? new Color(0.35f, 1f, 0.55f) : ((Mathf.Abs(locNeedle) < 1f) ? new Color(1f, 0.8f, 0.3f) : new Color(1f, 0.35f, 0.3f)));
		Color gsCol = ((Mathf.Abs(gsNeedle) < 0.5f) ? new Color(0.35f, 1f, 0.55f) : ((Mathf.Abs(gsNeedle) < 1f) ? new Color(1f, 0.8f, 0.3f) : new Color(1f, 0.35f, 0.3f)));
		FillRect(new Rect(cx + s * locNeedle - 1.5f, cy - 18f, 3f, 36f), locCol);
		FillRect(new Rect(cx - 18f, cy + s * gsNeedle - 1.5f, 36f, 3f), gsCol);
		FillRect(new Rect(cx - 2f, cy - 2f, 4f, 4f), Color.white);

		GUIStyle big = new GUIStyle(_mcpStatus);
		big.fontSize = 12;
		string locTxt = (Mathf.Abs(locDeg) < 0.05f) ? "0.0" : (Mathf.Abs(locDeg).ToString("F1") + ((locDeg > 0f) ? "R" : "L"));
		GUI.Label(new Rect(_ilsRect.x + 10f, cy + s + 12f, w - 20f, 16f), "LOC " + locTxt + " deg   GS " + gsErrM.ToString("F0") + " m", big);
		GUI.Label(new Rect(_ilsRect.x + 10f, cy + s + 30f, w - 20f, 16f), "DME " + UnitSystem.FormatDistance(Mathf.Max(0f, along)) + "   CRS " + (Mathf.Atan2(dir.x, dir.z) * 57.29578f).ToString("F0") + " deg   XTE " + offRight.ToString("F0") + " m", _mcpHint);
		GUI.Label(new Rect(_ilsRect.x + 10f, cy + s + 46f, w - 20f, 16f), "ALT " + (alt / 0.3048f).ToString("F0") + " ft   PATH " + (pathAlt / 0.3048f).ToString("F0") + " ft   THR " + (wp.Altitude / 0.3048f).ToString("F0") + " ft", _mcpHint);
	}

	private static LegendRow LIcon(string label, Texture2D tex, Color color, ConfigEntry<bool> toggle, ConfigEntry<bool> master = null)
	{
		LegendRow legendRow = new LegendRow();
		legendRow.label = label;
		legendRow.tex = tex;
		legendRow.color = color;
		legendRow.toggle = toggle;
		legendRow.master = master;
		return legendRow;
	}

	private static LegendRow LText(string label, string icon, Color color, ConfigEntry<bool> toggle, ConfigEntry<bool> master = null)
	{
		LegendRow legendRow = LIcon(label, null, color, toggle, master);
		legendRow.textIcon = icon;
		return legendRow;
	}

	private static LegendRow LLine(string label, Color color, ConfigEntry<bool> toggle, bool dashed = false, bool arrow = false, ConfigEntry<bool> master = null)
	{
		LegendRow legendRow = LIcon(label, null, color, toggle, master);
		legendRow.line = true;
		legendRow.dashed = dashed;
		legendRow.arrow = arrow;
		return legendRow;
	}

	private static LegendRow LSection(string label, ConfigEntry<bool> toggle = null)
	{
		LegendRow legendRow = new LegendRow();
		legendRow.label = label;
		legendRow.section = true;
		legendRow.toggle = toggle;
		return legendRow;
	}

	private static float LegendColumnHeight(List<LegendRow> rows)
	{
		float num = 0f;
		foreach (LegendRow row in rows)
		{
			num += (row.section ? 16f : 17f);
		}
		return num;
	}

	private static bool LegendOn(LegendRow row)
	{
		if (row == null)
		{
			return true;
		}
		if (row.master != null && !row.master.Value)
		{
			return false;
		}
		if (row.toggle != null && !row.toggle.Value)
		{
			return false;
		}
		return true;
	}

	private static void DrawLegendCheck(float x, float y, bool on)
	{
		FillRect(new Rect(x, y, 9f, 9f), on ? new Color(0.2f, 0.8f, 0.38f, 0.95f) : new Color(0.1f, 0.12f, 0.13f, 0.95f));
		FrameRect(new Rect(x, y, 9f, 9f), on ? ColGreen : ColBezel, 1f);
	}

	private void DrawLegendColumn(List<LegendRow> rows, float x, float y, float w)
	{
		Vector2 mouse = Event.current.mousePosition;
		foreach (LegendRow row in rows)
		{
			float num = (row.section ? 16f : 17f);
			Rect rect = new Rect(x, y, w, num);
			bool flag = LegendOn(row);
			if (row.section)
			{
				if (row.toggle != null && rect.Contains(mouse))
				{
					FillRect(new Rect(x - 2f, y, w + 4f, num), new Color(1f, 1f, 1f, 0.05f));
				}
				Color color = GUI.color;
				GUI.color = ((row.toggle == null) ? new Color(0.85f, 0.68f, 0.32f, 1f) : (flag ? ColAmber : new Color(0.45f, 0.36f, 0.16f, 1f)));
				GUI.Label(new Rect(x, y - 1f, w - 16f, num + 2f), row.label, _mcpHint);
				GUI.color = color;
				if (row.toggle != null)
				{
					DrawLegendCheck(x + w - 11f, y + 3f, flag);
					_legendHitRects.Add(rect);
					_legendHitToggles.Add(row.toggle);
				}
			}
			else
			{
				if (row.toggle != null && rect.Contains(mouse))
				{
					FillRect(new Rect(x - 2f, y, w + 4f, num), new Color(1f, 1f, 1f, 0.055f));
				}
				float num2 = (flag ? 1f : 0.28f);
				Color color2 = GUI.color;
				if (!string.IsNullOrEmpty(row.textIcon))
				{
					GUI.color = new Color(row.color.r, row.color.g, row.color.b, num2);
					GUI.Label(new Rect(x + 2f, y - 1f, 14f, num + 2f), row.textIcon, _mcpHint);
				}
				else if (row.line)
				{
					Color c = new Color(row.color.r, row.color.g, row.color.b, row.color.a * num2);
					float num3 = y + num * 0.5f;
					if (row.dashed)
					{
						DrawSolidLine(new Vector2(x + 1f, num3), new Vector2(x + 7f, num3), c, 1.6f);
						DrawSolidLine(new Vector2(x + 10f, num3), new Vector2(x + 16f, num3), c, 1.6f);
					}
					else
					{
						DrawSolidLine(new Vector2(x + 1f, num3), new Vector2(x + 17f, num3), c, 2f);
					}
					if (row.arrow)
					{
						DrawSolidLine(new Vector2(x + 11f, num3), new Vector2(x + 17f, num3 - 4f), c, 1.8f);
						DrawSolidLine(new Vector2(x + 11f, num3), new Vector2(x + 17f, num3 + 4f), c, 1.8f);
					}
				}
				else if (row.tex != null)
				{
					GUI.color = new Color(0f, 0f, 0f, 0.5f * num2);
					GUI.DrawTexture(new Rect(x + 1f, y + 3f, 14f, 14f), (Texture)(object)row.tex);
					GUI.color = new Color(row.color.r, row.color.g, row.color.b, num2);
					GUI.DrawTexture(new Rect(x, y + 2f, 14f, 14f), (Texture)(object)row.tex);
				}
				GUI.color = new Color(1f, 1f, 1f, num2);
				GUI.Label(new Rect(x + 20f, y - 1f, w - 32f, num + 2f), row.label, _mcpStatus);
				GUI.color = color2;
				if (row.toggle != null)
				{
					DrawLegendCheck(x + w - 11f, y + 4f, flag);
					_legendHitRects.Add(rect);
					_legendHitToggles.Add(row.toggle);
				}
			}
			y += num;
		}
	}

	private void DrawLegend(Rect map)
	{
		if (_airportTex == null)
		{
			InitNavTextures();
		}
		_legendHitRects.Clear();
		_legendHitToggles.Clear();
		if (!_legendOpen)
		{
			_legendRect = default(Rect);
			_legendHeaderRect = default(Rect);
			_legendTabRect = new Rect(map.x + 12f, map.yMax - 28f, 92f, 20f);
			FillRect(_legendTabRect, new Color(0.03f, 0.04f, 0.05f, 0.92f));
			FrameRect(_legendTabRect, ColAmber, 1f);
			GUI.Label(new Rect(_legendTabRect.x + 8f, _legendTabRect.y, 80f, 20f), "LEGEND +", _mcpStatus);
			return;
		}
		_legendTabRect = default(Rect);
		Color wpColor = ColWp;
		Color activeColor = ColWpActive;
		Color airportColor = new Color(0.55f, 0.85f, 1f);
		Color landingColor = new Color(1f, 0.65f, 0.2f);
		Color navaidColor = new Color(0.55f, 1f, 0.75f);
		Color ndbColor = new Color(1f, 0.8f, 0.45f);
		Color fixColor = new Color(0.95f, 0.95f, 0.95f);
		List<LegendRow> list = new List<LegendRow>
		{
			LSection("MAP"),
			LIcon("PLAYER", _triTex, new Color(0.35f, 0.9f, 1f), Plugin.CfgShowTraffic),
			LIcon("TRAFFIC / AI", _triTex, new Color(1f, 0.45f, 0.25f), Plugin.CfgShowTraffic),
			LIcon("SCANNED AIRPORT", _squareTex, new Color(0.3f, 0.7f, 1f), Plugin.CfgShowAirport),
			LIcon("OBJECT", _squareTex, new Color(0.3f, 1f, 0.3f), Plugin.CfgShowCustomOBJ),
			LIcon("SPAWN", _dotTex, new Color(1f, 0.9f, 0.2f), Plugin.CfgShowSpawn),
			LIcon("TARGET", _dotTex, new Color(1f, 0.3f, 0.3f), Plugin.CfgShowTarget),
			LIcon("OWN SHIP", _triTex, Color.white, Plugin.CfgShowAircraftMarker),
			LSection("ROUTE"),
			LLine("ROUTE LINE / ARC", new Color(0.72f, 0.36f, 0.98f), Plugin.CfgShowRouteLine),
			LIcon("WAYPOINT", _wpTex, wpColor, Plugin.CfgShowWaypoints),
			LIcon("ACTIVE WPT", _wpTex, activeColor, Plugin.CfgShowWaypoints),
			LIcon("LANDING WPT", _wpTex, new Color(1f, 0.55f, 0.2f), Plugin.CfgShowWaypoints),
			LLine("APPROACH", new Color(1f, 0.68f, 0.28f), Plugin.CfgShowWaypoints, true),
			LLine("DIR HANDLE", new Color(0.45f, 1f, 0.55f), Plugin.CfgShowWaypoints, false, true)
		};
		List<LegendRow> list2 = new List<LegendRow>
		{
			LSection("NAV DATA", Plugin.CfgShowNavData),
			LIcon("PERM AIRPORT", _airportTex, airportColor, Plugin.CfgShowNavAirport, Plugin.CfgShowNavData),
			LIcon("LANDING POINT", _landingTex, landingColor, Plugin.CfgShowNavLanding, Plugin.CfgShowNavData),
			LIcon("VOR / DME", _vorTex, navaidColor, Plugin.CfgShowNavNavaid, Plugin.CfgShowNavData),
			LIcon("VORTAC", _vortacTex, navaidColor, Plugin.CfgShowNavNavaid, Plugin.CfgShowNavData),
			LIcon("NDB", _ndbTex, ndbColor, Plugin.CfgShowNavNavaid, Plugin.CfgShowNavData),
			LIcon("FIX 5LNC / 5ANNC", _fixTex, fixColor, Plugin.CfgShowNavFix, Plugin.CfgShowNavData),
			LSection("ROUTE POINTS"),
			LIcon("START / WP0", _wpTex, new Color(0.35f, 1f, 0.5f), Plugin.CfgShowWaypoints),
			LIcon("MISSING REF", _wpTex, new Color(1f, 0.3f, 0.3f), Plugin.CfgShowWaypoints),
			LIcon("DISABLED WPT", _wpTex, new Color(0.55f, 0.5f, 0.62f), Plugin.CfgShowWaypoints),
			LSection("LABELS"),
			LText("ROUTE LABELS", "A", wpColor, Plugin.CfgShowLabels),
			LText("NAV LABELS", "A", navaidColor, Plugin.CfgShowNavLabels, Plugin.CfgShowNavData)
		};
		float num = 10f;
		float num2 = 22f;
		float num3 = 14f;
		float num4 = LegendColumnHeight(list);
		float num5 = LegendColumnHeight(list2);
		float num6 = Mathf.Min(376f, Mathf.Max(180f, map.width - 24f));
		bool flag = num6 < 330f;
		float num7 = (flag ? (num6 - num * 2f) : ((num6 - num * 2f - num3) * 0.5f));
		float num8 = (flag ? (num4 + 6f + num5) : Mathf.Max(num4, num5));
		float num9 = num2 + num8 + 8f;
		float num10 = map.x + 12f;
		float num11 = map.yMax - num9 - 12f;
		if (num11 < map.y + 12f)
		{
			num11 = map.y + 12f;
		}
		_legendRect = new Rect(num10, num11, num6, num9);
		FillRect(_legendRect, new Color(0.03f, 0.04f, 0.05f, 0.93f));
		FrameRect(_legendRect, ColAmber, 1f);
		_legendHeaderRect = new Rect(num10, num11, num6, num2);
		FillRect(new Rect(num10 + 1f, num11 + 1f, num6 - 2f, num2 - 2f), new Color(0.1f, 0.12f, 0.13f, 1f));
		FillRect(new Rect(num10, num11 + num2, num6, 1f), ColAmber);
		GUI.Label(new Rect(num10 + 9f, num11, num6 - 80f, num2), "LEGEND", _mcpTitle);
		GUI.Label(new Rect(num10 + num6 - 52f, num11, 44f, num2), "HIDE", _mcpHint);
		float num12 = num11 + num2 + 4f;
		DrawLegendColumn(list, num10 + num, num12, num7);
		if (flag)
		{
			DrawLegendColumn(list2, num10 + num, num12 + num4 + 6f, num7);
		}
		else
		{
			DrawLegendColumn(list2, num10 + num + num7 + num3, num12, num7);
		}
	}

	private void HandleLegendClick(Vector2 mp)
	{
		if (!_legendOpen)
		{
			if (_legendTabRect.Contains(mp))
			{
				_legendOpen = true;
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.15f;
			}
			return;
		}
		if (_legendHeaderRect.Contains(mp))
		{
			_legendOpen = false;
			Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.15f;
			return;
		}
		for (int i = 0; i < _legendHitRects.Count && i < _legendHitToggles.Count; i++)
		{
			if (_legendHitRects[i].Contains(mp))
			{
				ConfigEntry<bool> configEntry = _legendHitToggles[i];
				if (configEntry != null)
				{
					configEntry.Value = !configEntry.Value;
					Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.15f;
				}
				return;
			}
		}
	}

	private void DrawFullscreen()
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Invalid comparison between Unknown and I4
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_0196: Unknown result type (might be due to invalid IL or missing references)
		//IL_01af: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ee: Expected Obj, but got Unknown
		//IL_01f5: Unknown result type (might be due to invalid IL or missing references)
		MinimapRenderer renderer = Plugin.Renderer;
		if ((Object)(object)renderer == (Object)null)
		{
			return;
		}
		_mapInPanel = false;
		Color color = GUI.color;
		GUI.color = new Color(0f, 0f, 0f, 0.96f);
		GUI.DrawTexture(new Rect(0f, 0f, (float)Screen.width, (float)Screen.height), (Texture)(object)Texture2D.whiteTexture);
		GUI.color = color;
		float num = 8f;
		float num2 = 8f;
		float num3 = 8f;
		float num4 = 8f;
		float availW = Mathf.Max(120f, (float)Screen.width - num - num3);
		float availH = Mathf.Max(120f, (float)Screen.height - num2 - num4);
		float size = Mathf.Max(120f, Mathf.Min(availW, availH));
		_rect = new Rect(num + Mathf.Max(0f, (availW - size) * 0.5f), num2 + Mathf.Max(0f, (availH - size) * 0.5f), size, size);
		_mapInPanel = true;
		HandleMiniInput();
		if ((int)Event.current.type == 7)
		{
			Color oldColor = GUI.color;
			if ((Object)(object)renderer.Tex != (Object)null)
			{
				GUI.DrawTexture(_rect, (Texture)(object)renderer.Tex, (ScaleMode)0, false);
			}
			GUI.color = oldColor;
			DrawBezelFrame(_rect, Plugin.PlacementMode);
			DrawAllIcons(renderer);
			DrawAircraftIcon(renderer);
			DrawLegend(_rect);
		}
		DrawFullscreenToolbar();
		if (_navEditMode)
		{
			DrawNavDataPanel();
		}
	}

	private void DrawAircraftIcon(MinimapRenderer r)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01de: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Unknown result type (might be due to invalid IL or missing references)
		//IL_0240: Unknown result type (might be due to invalid IL or missing references)
		//IL_0268: Unknown result type (might be due to invalid IL or missing references)
		//IL_0273: Unknown result type (might be due to invalid IL or missing references)
		//IL_0278: Unknown result type (might be due to invalid IL or missing references)
		//IL_027f: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0310: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)_triTex == (Object)null) && Plugin.CfgShowAircraftMarker.Value)
		{
			Vector2 val = WorldToMap(r.AircraftPosition, r.CurrentCenter, Plugin.CfgRangeM.Value, r.CurrentHeading);
			float num = _rect.x + _rect.width * 0.5f + val.x;
			float num2 = _rect.y + _rect.height * 0.5f + val.y;
			if (num >= _rect.x && num <= _rect.xMax && num2 >= _rect.y && num2 <= _rect.yMax)
			{
				float num3 = 18f * Plugin.CfgIconScale.Value;
				float num4 = (Plugin.CfgRotateWithHeading.Value ? 0f : r.GetAircraftHeading());
				Color color = GUI.color;
				GUI.color = Color.white;
				Matrix4x4 matrix = GUI.matrix;
				GUI.matrix = Matrix4x4.TRS(new Vector3(num, num2, 0f), Quaternion.Euler(0f, 0f, num4), Vector3.one);
				GUI.color = new Color(0f, 0f, 0f, 0.55f);
				GUI.DrawTexture(new Rect((0f - num3) * 0.62f, (0f - num3) * 0.62f, num3 * 1.24f, num3 * 1.24f), (Texture)(object)_triTex);
				GUI.color = Color.white;
				GUI.DrawTexture(new Rect((0f - num3) * 0.5f, (0f - num3) * 0.5f, num3, num3), (Texture)(object)_triTex);
				GUI.color = ColAmber;
				GUI.DrawTexture(new Rect(-1f, (0f - num3) * 0.5f - 11f, 2f, 9f), (Texture)(object)Texture2D.whiteTexture);
				GUI.matrix = matrix;
				GUI.color = color;
			}
			else
			{
				Vector2 val2 = new Vector2(num - (_rect.x + _rect.width * 0.5f), num2 - (_rect.y + _rect.height * 0.5f));
				Vector2 val3 = new Vector2(_rect.width * 0.5f - 10f, _rect.height * 0.5f - 10f);
				float num5 = Mathf.Min(val3.x / Mathf.Max(Mathf.Abs(val2.x), 1E-06f), val3.y / Mathf.Max(Mathf.Abs(val2.y), 1E-06f));
				Vector2 val4 = new Vector2(_rect.x + _rect.width * 0.5f + val2.x * num5, _rect.y + _rect.height * 0.5f + val2.y * num5);
				float num6 = Mathf.Atan2(val2.y, val2.x) * 57.29578f - 90f;
				float num7 = 16f * Plugin.CfgIconScale.Value;
				Color color2 = GUI.color;
				GUI.color = new Color(1f, 0.9f, 0.2f, 0.9f);
				Matrix4x4 matrix2 = GUI.matrix;
				GUI.matrix = Matrix4x4.TRS(val4, Quaternion.Euler(0f, 0f, num6), Vector3.one);
				GUI.DrawTexture(new Rect((0f - num7) * 0.5f, (0f - num7) * 0.5f, num7, num7), (Texture)(object)_triTex);
				GUI.matrix = matrix2;
				GUI.color = color2;
			}
		}
	}

	private void DrawFullscreenToolbar()
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		MinimapRenderer renderer = Plugin.Renderer;
		InitMcp();
		Rect r = new Rect(0f, 0f, (float)Screen.width, 42f);
		FillRect(r, new Color(0.095f, 0.105f, 0.11f, 0.98f));
		FillRect(new Rect(r.x, r.yMax - 2f, r.width, 2f), ColAmber);
		FillRect(new Rect(r.x, r.yMax - 1f, r.width, 1f), ColBezel);
		GUILayout.BeginArea(new Rect(10f, 7f, (float)(Screen.width - 20), 28f));
		GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
		if (BtnW(_navEditMode ? "DATA ON" : "DATA", 82f, _navEditMode))
		{
			_navEditMode = !_navEditMode;
			Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
		}
		if (BtnW(NavDataStore.Dirty ? "SAVE *" : "SAVE", 76f, NavDataStore.Dirty))
		{
			if (_navEditMode)
			{
				NavDataStore.SaveActive();
			}
			else
			{
				OpenSaveRouteDialog();
			}
			Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
		}
		if (BtnW(Plugin.PlacementMode ? "EXIT PLACEMENT" : "PLACEMENT", 100f, Plugin.PlacementMode))
		{
			Plugin.PlacementMode = !Plugin.PlacementMode;
		}
		if (BtnW(Plugin.NavEnabled ? "AP ON" : "AP OFF", 90f, Plugin.NavEnabled))
		{
			Plugin.ToggleAutopilot();
			if (!Plugin.NavEnabled)
			{
				Plugin.NavActive = false;
				Plugin.CmdThrottle = -1f;
			}
		}
		if (BtnW("RECENTER", 70f) && (Object)(object)renderer != (Object)null)
		{
			renderer.RecenterMap();
		}
		if (BtnW(Plugin.CfgFullscreenFollow.Value ? "FOLLOW" : "FREE", 74f, !Plugin.CfgFullscreenFollow.Value) && (Object)(object)renderer != (Object)null)
		{
			Plugin.CfgFullscreenFollow.Value = !Plugin.CfgFullscreenFollow.Value;
			renderer.SetMapFollow(Plugin.CfgFullscreenFollow.Value);
			Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.15f;
		}
		if (BtnW("CLEAR ROUTE", 90f) && (Object)(object)renderer != (Object)null)
		{
			renderer.ClearWaypoints();
		}
		GUILayout.Space(10f);
		if ((Object)(object)renderer != (Object)null)
		{
			GUILayout.Label("R " + UnitSystem.FormatDistance(Plugin.CfgRangeM.Value), _mcpStatus, new GUILayoutOption[1] { GUILayout.Width(130f) });
			GUILayout.Label("HDG " + renderer.CurrentHeading.ToString("F0") + "°", _mcpStatus, new GUILayoutOption[1] { GUILayout.Width(80f) });
			GUILayout.Label("WP " + renderer.Waypoints.Count, _mcpStatus, new GUILayoutOption[1] { GUILayout.Width(60f) });
		}
		GUILayout.FlexibleSpace();
		if (BtnW(_legendOpen ? "LEGEND ON" : "LEGEND", 86f, _legendOpen))
		{
			_legendOpen = !_legendOpen;
			Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.15f;
		}
		if (BtnW("MIN", 70f))
		{
			Plugin.BlockGameInputUntil = Time.unscaledTime + 0.5f;
			Plugin.Minimized = true;
			Plugin.IsFullscreen = false;
		}
		if (BtnW("EXIT", 60f))
		{
			Plugin.BlockGameInputUntil = Time.unscaledTime + 0.5f;
			Plugin.IsFullscreen = false;
		}
		GUILayout.EndHorizontal();
		GUILayout.EndArea();
	}

	private void DrawFullscreenEditPanel()
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		MinimapRenderer renderer = Plugin.Renderer;
		if (!((Object)(object)renderer == (Object)null))
		{
			InitMcp();
			Rect r = new Rect((float)(Screen.width - 380), 50f, 370f, (float)(Screen.height - 60));
			FillRect(r, new Color(0.1f, 0.11f, 0.125f, 0.97f));
			FrameRect(r, ColBezel, 1f);
			Rect r2 = new Rect(r.x, r.y, r.width, 22f);
			FillRect(r2, ColPanelBg);
			FillRect(new Rect(r2.x, r2.y, 3f, r2.height), ColAmber);
			GUI.Label(new Rect(r2.x + 10f, r2.y, r2.width - 10f, r2.height), "AUTOPILOT / WAYPOINTS", _mcpTitle);
			GUILayout.BeginArea(new Rect(r.x + 8f, r.y + 26f, r.width - 16f, r.height - 34f));
			_scroll = GUILayout.BeginScrollView(_scroll, Array.Empty<GUILayoutOption>());
			DrawTargetControls(renderer, new Vector2(r.x + 8f, r.y + 26f - _scroll.y));
			DrawWaypointListContent(renderer);
			GUILayout.EndScrollView();
			GUILayout.EndArea();
		}
	}

	private void DrawPanelLegacy()
	{
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_0185: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_026d: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0306: Unknown result type (might be due to invalid IL or missing references)
		//IL_0356: Unknown result type (might be due to invalid IL or missing references)
		//IL_039d: Unknown result type (might be due to invalid IL or missing references)
		//IL_041a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0479: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_04dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0510: Unknown result type (might be due to invalid IL or missing references)
		//IL_05be: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_05cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_05fb: Unknown result type (might be due to invalid IL or missing references)
		InitMcp();
		MinimapRenderer renderer = Plugin.Renderer;
		float num = (_navTabOpen ? 250f : 0f);
		float num2 = (Plugin.MinimapVisible ? 380f : 0f);
		float num3 = Mathf.Max(280f, num + num2 + 16f);
		float num4 = 420f;
		float num5 = ((Plugin.CfgPanelX.Value < 0f) ? ((float)Screen.width - num3 - 20f) : Plugin.CfgPanelX.Value);
		float num6 = ((Plugin.CfgPanelY.Value < 0f) ? 20f : Plugin.CfgPanelY.Value);
		num5 = Mathf.Clamp(num5, 0f, Mathf.Max(0f, (float)Screen.width - num3));
		num6 = Mathf.Clamp(num6, 0f, Mathf.Max(0f, (float)Screen.height - num4));
		_panelRect = new Rect(num5, num6, num3, num4);
		FillRect(_panelRect, new Color(0.05f, 0.067f, 0.078f, 0.97f));
		FrameRect(_panelRect, ColGreen, 2f);
		Rect r = new Rect(_panelRect.x, _panelRect.y, _panelRect.width, 22f);
		FillRect(r, ColPanelBg);
		FillRect(new Rect(r.x, r.y, 3f, r.height), ColAmber);
		GUI.Label(new Rect(r.x + 10f, r.y, r.width - 200f, r.height), "SIMPLEATC", _mcpTitle);
		float num7 = _panelRect.xMax - 6f;
		if (FlatButton(new Rect(num7 - 18f, r.y + 3f, 18f, 16f), "x", on: false))
		{
			if (_noteOpen)
			{
				_noteOpen = false;
				Plugin.NoteOpen = false;
				SaveNote();
			}
			Plugin.BlockGameInputUntil = Time.unscaledTime + 0.5f;
			Plugin.GuiVisible = false;
			return;
		}
		num7 -= 20f;
		if (FlatButton(new Rect(num7 - 40f, r.y + 3f, 40f, 16f), Plugin.IsFullscreen ? "EXIT" : "FULL", Plugin.IsFullscreen))
		{
			Plugin.ToggleFullscreen();
		}
		num7 -= 42f;
		if (FlatButton(new Rect(num7 - 32f, r.y + 3f, 32f, 16f), "SET", Plugin.SettingsOpen))
		{
			Plugin.SettingsOpen = true;
		}
		num7 -= 34f;
		if (FlatButton(new Rect(num7 - 34f, r.y + 3f, 34f, 16f), "NAV", _navTabOpen))
		{
			_navTabOpen = !_navTabOpen;
		}
		num7 -= 36f;
		if (FlatButton(new Rect(num7 - 34f, r.y + 3f, 34f, 16f), "NOTE", _noteOpen))
		{
			ToggleNote();
		}
		num7 -= 36f;
		if (FlatButton(new Rect(num7 - 34f, r.y + 3f, 34f, 16f), "MAP", Plugin.MinimapVisible))
		{
			Plugin.MinimapVisible = !Plugin.MinimapVisible;
			if ((Object)(object)Plugin.Renderer != (Object)null)
			{
				Plugin.Renderer.SetVisible(Plugin.MinimapVisible);
			}
		}
		num7 -= 36f;
		num7 -= 36f;
		if (FlatButton(new Rect(num7 - 34f, r.y + 3f, 34f, 16f), "ATC", Plugin.ShowTcas))
		{
			Plugin.ShowTcas = !Plugin.ShowTcas;
		}
		num7 -= 36f;
		if (FlatButton(new Rect(num7 - 34f, r.y + 3f, 34f, 16f), "WPT", _navTabOpen && _navTab == 2))
		{
			if (_navTabOpen && _navTab == 2)
			{
				_navTabOpen = false;
			}
			else
			{
				_navTabOpen = true;
				_navTab = 2;
			}
		}
		num7 -= 36f;
		if (FlatButton(new Rect(num7 - 34f, r.y + 3f, 34f, 16f), "KEYS", Plugin.SettingsOpen))
		{
			Plugin.SettingsOpen = !Plugin.SettingsOpen;
		}
		HandlePanelDrag(new Rect(_panelRect.x, _panelRect.y, Mathf.Max(40f, num7 - _panelRect.x), 22f));
		float num8 = _panelRect.y + 25f;
		float num9 = _panelRect.height - 31f;
		if (_noteOpen)
		{
			DrawInGameNotepad(new Rect(_panelRect.x + 8f, num8, _panelRect.width - 16f, num9));
			return;
		}
		if (Plugin.MinimapVisible && num2 > 0f)
		{
			Rect rect = new Rect(_panelRect.x + num + 8f, num8, num2 - 8f, num9);
			DrawPanelMap(rect, renderer);
		}
		else
		{
			_rect = new Rect(0f, 0f, 0f, 0f);
			_mapInPanel = false;
		}
		if (_navTabOpen)
		{
			GUILayout.BeginArea(new Rect(_panelRect.x + 6f, num8, num - 2f, num9));
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			if (BtnW("MCP", 62f, _navTab == 0, 20f))
			{
				_navTab = 0;
			}
			if (BtnW("E6B", 62f, _e6b.Open, 20f))
			{
				_e6b.Open = !_e6b.Open;
			}
			if (BtnW("WP", 62f, _navTab == 2, 20f))
			{
				_navTab = 2;
			}
			GUILayout.EndHorizontal();
			GUILayout.Space(3f);
			_scroll = GUILayout.BeginScrollView(_scroll, Array.Empty<GUILayoutOption>());
			if (_navTab == 0)
			{
				DrawTargetControls(renderer, new Vector2(_panelRect.x + 6f, num8 - _scroll.y));
			}
			else
			{
				DrawWaypointListContent(renderer);
			}
			GUILayout.EndScrollView();
			GUILayout.EndArea();
		}
	}

	private void ToggleNote()
	{
		_noteOpen = !_noteOpen;
		Plugin.NoteOpen = _noteOpen;
		if (_noteOpen)
		{
			LoadNote();
		}
		else
		{
			SaveNote();
		}
	}

	private void LoadNote()
	{
		if (_noteLoaded)
		{
			return;
		}
		_noteLoaded = true;
		try
		{
			if (File.Exists(NotePath))
			{
				_noteText = File.ReadAllText(NotePath);
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning((object)("[NOTE] load: " + ex.Message));
		}
	}

	private void SaveNote()
	{
		try
		{
			File.WriteAllText(NotePath, _noteText ?? string.Empty);
			_noteDirty = false;
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning((object)("[NOTE] save: " + ex.Message));
		}
	}

	private void DrawInGameNotepad(Rect rect)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Expected Obj, but got Unknown
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Expected Obj, but got Unknown
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		LoadNote();
		FillRect(rect, new Color(0.05f, 0.067f, 0.078f, 1f));
		Rect r = new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, rect.height - 6f);
		FillRect(r, new Color(0.97f, 0.98f, 1f, 1f));
		FrameRect(r, ColBezel, 1f);
		GUIStyle val = new GUIStyle(GUI.skin.textArea);
		val.fontSize = 12;
		val.wordWrap = true;
		val.normal.background = Texture2D.whiteTexture;
		val.normal.textColor = Color.black;
		val.focused.background = Texture2D.whiteTexture;
		val.focused.textColor = Color.black;
		val.padding = new RectOffset(8, 8, 8, 8);
		string text = GUI.TextArea(new Rect(r.x + 6f, r.y + 6f, r.width - 12f, r.height - 12f), _noteText ?? string.Empty, val);
		if (text != _noteText)
		{
			_noteText = text;
			_noteDirty = true;
		}
		if (_noteDirty && Time.unscaledTime >= _noteSaveAt)
		{
			SaveNote();
			_noteSaveAt = Time.unscaledTime + 1.5f;
		}
	}

	private void DrawPanelMap(Rect rect, MinimapRenderer r)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Invalid comparison between Unknown and I4
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Expected Obj, but got Unknown
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)r == (Object)null)
		{
			return;
		}
		_mapInPanel = true;
		_rect = rect;
		HandleMiniInput();
		if ((int)Event.current.type == 7)
		{
			FillRect(rect, ColPanelBg);
			if ((Object)(object)r.Tex != (Object)null)
			{
				GUI.DrawTexture(rect, (Texture)(object)r.Tex, (ScaleMode)0, false);
			}
			DrawBorder(rect, (Color)(Plugin.PlacementMode ? new Color(1f, 0.75f, 0.2f, 1f) : ColBezel), Plugin.PlacementMode ? 2f : 1f);
			DrawAllIcons(r);
			DrawAircraftIcon(r);
			if (Plugin.ShowTcas) DrawTcas(rect, r);
			if (Plugin.PlacementMode)
			{
				Rect val = new Rect(rect.x, rect.yMax - 18f, rect.width, 18f);
				FillRect(val, new Color(0.85f, 0.55f, 0.05f, 0.85f));
				GUIStyle val2 = new GUIStyle(_mcpStatus);
				val2.alignment = (TextAnchor)4;
				val2.normal.textColor = Color.black;
				GUI.Label(val, "PLACEMENT MODE — CLICK MAP TO ADD WAYPOINT", val2);
			}
		}
	}

	private void DrawTcas(Rect mapRect, MinimapRenderer r)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ea: Expected Obj, but got Unknown
		//IL_01fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_022d: Unknown result type (might be due to invalid IL or missing references)
		//IL_025a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0261: Expected Obj, but got Unknown
		//IL_02e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_02af: Unknown result type (might be due to invalid IL or missing references)
		//IL_0377: Unknown result type (might be due to invalid IL or missing references)
		Vector3 own = r.AircraftPosition;
		List<(string Label, float RangeNm, float RelFt, int Level)> rows = new List<(string, float, float, int)>();
		foreach (MinimapEntry playerEntry in r.PlayerEntries)
		{
			Consider(playerEntry);
		}
		foreach (MinimapEntry aiEntry in r.AiEntries)
		{
			Consider(aiEntry);
		}
		if (rows.Count != 0)
		{
			rows.Sort(((string Label, float RangeNm, float RelFt, int Level) a, (string Label, float RangeNm, float RelFt, int Level) b) =>
			{
				int num6 = b.Level.CompareTo(a.Level);
				return (num6 == 0) ? a.RangeNm.CompareTo(b.RangeNm) : num6;
			});
			int item = rows[0].Level;
			int num = Mathf.Min(5, rows.Count);
			float num2 = 120f;
			float num3 = 18f + (float)num * 13f;
			Rect r2 = new Rect(mapRect.xMax - num2 - 6f, mapRect.y + 6f, num2, num3);
			bool flag = Mathf.FloorToInt(Time.unscaledTime * 3f) % 2 == 0;
			Color textColor = item switch
			{
				1 => new Color(1f, 0.82f, 0.25f, 1f), 
				2 => flag ? new Color(1f, 0.2f, 0.15f, 1f) : new Color(0.45f, 0.1f, 0.08f, 1f), 
				_ => new Color(0.85f, 0.9f, 0.95f, 1f), 
			};
			FillRect(r2, new Color(0f, 0f, 0f, 0.78f));
			FrameRect(r2, ColBezel, 1f);
			GUIStyle val = new GUIStyle(_mcpStatus);
			val.fontSize = 9;
			val.normal.textColor = textColor;
			GUI.Label(new Rect(r2.x + 5f, r2.y + 2f, r2.width - 8f, 14f), item switch
			{
				1 => "TCAS TA", 
				2 => "TCAS RA", 
				_ => "TCAS", 
			}, val);
			GUIStyle val2 = new GUIStyle(_mcpStatus);
			val2.fontSize = 8;
			for (int num4 = 0; num4 < num; num4++)
			{
				(string, float, float, int) tuple = rows[num4];
				val2.normal.textColor = ((tuple.Item4 == 2) ? new Color(1f, 0.25f, 0.2f, 1f) : ((tuple.Item4 == 1) ? new Color(1f, 0.82f, 0.25f, 1f) : new Color(0.8f, 0.86f, 0.9f, 1f)));
				int num5 = Mathf.RoundToInt(tuple.Item3 / 100f);
				string text = ((num5 >= 0) ? ("+" + num5.ToString("00")) : ("-" + Mathf.Abs(num5).ToString("00")));
				GUI.Label(new Rect(r2.x + 5f, r2.y + 16f + (float)num4 * 13f, r2.width - 8f, 13f), tuple.Item1 + "  " + text + "  " + tuple.Item2.ToString("0.0"), val2);
			}
		}
		void Consider(MinimapEntry entry)
		{
			//IL_0020: Unknown result type (might be due to invalid IL or missing references)
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			//IL_0025: Unknown result type (might be due to invalid IL or missing references)
			//IL_0026: Unknown result type (might be due to invalid IL or missing references)
			//IL_0039: Unknown result type (might be due to invalid IL or missing references)
			//IL_0068: Unknown result type (might be due to invalid IL or missing references)
			if (entry != null)
			{
				Vector3 val3 = (((Object)(object)entry.Transform != (Object)null) ? entry.Transform.position : entry.WorldPos);
				float num6 = val3.x - own.x;
				float num7 = val3.z - own.z;
				float num8 = Mathf.Sqrt(num6 * num6 + num7 * num7) / 1852f;
				if (!(num8 > 12f))
				{
					float num9 = (val3.y - own.y) * 3.28084f;
					if (!(Mathf.Abs(num9) > 3000f))
					{
						int item2 = ((num8 < 3f && Mathf.Abs(num9) < 1000f) ? 2 : ((num8 < 6f && Mathf.Abs(num9) < 1200f) ? 1 : 0));
						string text2 = entry.Label ?? "?";
						if (text2.StartsWith("AI "))
						{
							text2 = text2.Substring(3);
						}
						else if (text2.StartsWith("PLR "))
						{
							text2 = text2.Substring(4);
						}
						rows.Add((text2, num8, num9, item2));
					}
				}
			}
		}
	}

	private void HandlePanelDrag(Rect titleRect)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Invalid comparison between Unknown and I4
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Invalid comparison between Unknown and I4
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		Event current = Event.current;
		if (current != null)
		{
			Vector2 mousePosition = current.mousePosition;
			if ((int)current.type == 0 && current.button == 0 && titleRect.Contains(mousePosition))
			{
				_isDraggingPanel = true;
				_panelDragStart = mousePosition;
				_panelStartX = _panelRect.x;
				_panelStartY = _panelRect.y;
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				current.Use();
			}
			else if ((int)current.type == 3 && current.button == 0 && _isDraggingPanel)
			{
				Vector2 val = mousePosition - _panelDragStart;
				float nx = Mathf.Clamp(_panelStartX + val.x, 0f, Mathf.Max(0f, (float)Screen.width - _panelRect.width));
				float ny = Mathf.Clamp(_panelStartY + val.y, 0f, Mathf.Max(0f, (float)Screen.height - _panelRect.height));
				if (Plugin.IsFullscreen)
				{
					Plugin.CfgConsoleFullX.Value = nx;
					Plugin.CfgConsoleFullY.Value = ny;
				}
				else
				{
					Plugin.CfgPanelX.Value = nx;
					Plugin.CfgPanelY.Value = ny;
				}
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				current.Use();
			}
			else if ((int)current.type == 1 && current.button == 0 && _isDraggingPanel)
			{
				_isDraggingPanel = false;
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				current.Use();
			}
		}
	}

	private void HandlePanelResize(Rect resizeRect)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Invalid comparison between Unknown and I4
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Invalid comparison between Unknown and I4
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		Event current = Event.current;
		if (current != null)
		{
			Vector2 mousePosition = current.mousePosition;
			if ((int)current.type == 0 && current.button == 0 && resizeRect.Contains(mousePosition))
			{
				_isResizingPanel = true;
				_panelResizeStart = mousePosition;
				_panelStartW = Plugin.CfgPanelW.Value;
				_panelStartH = Plugin.CfgPanelH.Value;
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				current.Use();
			}
			else if ((int)current.type == 3 && current.button == 0 && _isResizingPanel)
			{
				Vector2 val = mousePosition - _panelResizeStart;
				Plugin.CfgPanelW.Value = Mathf.Clamp(_panelStartW + val.x, 300f, (float)Screen.width - 40f);
				Plugin.CfgPanelH.Value = Mathf.Clamp(_panelStartH + val.y, 300f, (float)Screen.height - 40f);
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				current.Use();
			}
			else if ((int)current.type == 1 && current.button == 0 && _isResizingPanel)
			{
				_isResizingPanel = false;
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				current.Use();
			}
		}
	}

	private void HandleMiniInput()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Invalid comparison between Unknown and I4
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_019e: Invalid comparison between Unknown and I4
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0322: Unknown result type (might be due to invalid IL or missing references)
		//IL_0328: Invalid comparison between Unknown and I4
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0205: Unknown result type (might be due to invalid IL or missing references)
		//IL_020c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0214: Unknown result type (might be due to invalid IL or missing references)
		//IL_022a: Unknown result type (might be due to invalid IL or missing references)
		//IL_022b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0252: Unknown result type (might be due to invalid IL or missing references)
		//IL_0254: Unknown result type (might be due to invalid IL or missing references)
		//IL_0259: Unknown result type (might be due to invalid IL or missing references)
		//IL_025e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0276: Unknown result type (might be due to invalid IL or missing references)
		//IL_0282: Unknown result type (might be due to invalid IL or missing references)
		//IL_0287: Unknown result type (might be due to invalid IL or missing references)
		//IL_028f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0294: Unknown result type (might be due to invalid IL or missing references)
		//IL_0296: Unknown result type (might be due to invalid IL or missing references)
		//IL_029b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		Event current = Event.current;
		if (current == null)
		{
			return;
		}
		if (_saveRouteDialog || (_conflictList != null && _conflictList.Count > 0))
		{
			return;
		}
		Vector2 mousePosition = current.mousePosition;
		if (Plugin.IsFullscreen && mousePosition.y < 42f)
		{
			return;
		}
		if (HandleNavInput(current, mousePosition))
		{
			return;
		}
		if (Plugin.IsFullscreen && Plugin.GuiVisible && _panelRect.Contains(mousePosition))
		{
			// 全屏时控制窗口画在地图上层，点击面板不要触发地图拖拽/加航点。
			return;
		}
		if (_navEditMode && _navPanelRect.Contains(mousePosition))
		{
			return;
		}
		if (_navPropPoint != null && _navPropRect.Contains(mousePosition))
		{
			return;
		}
		if (_propertyWaypoint != null && _propertyRect.Contains(mousePosition))
		{
			return;
		}
		if (Plugin.IsFullscreen && _legendOpen && _legendRect.Contains(mousePosition))
		{
			if ((int)current.type == 0 && current.button == 0)
			{
				HandleLegendClick(mousePosition);
				current.Use();
			}
			return;
		}
		if (Plugin.IsFullscreen && !_legendOpen && _legendTabRect.Contains(mousePosition))
		{
			if ((int)current.type == 0 && current.button == 0)
			{
				HandleLegendClick(mousePosition);
				current.Use();
			}
			return;
		}
		if ((int)current.type == 6 && _rect.Contains(mousePosition))
		{
			float num = Mathf.Max(1.01f, Plugin.CfgMiniScrollStep.Value);
			float num2 = ((current.delta.y > 0f) ? num : (1f / num));
			Plugin.CfgRangeM.Value = Mathf.Clamp(Plugin.CfgRangeM.Value * num2, 1f, 500000f);
			current.Use();
		}
		else if ((int)current.type == 0 && current.button == 1)
		{
			if (_rect.Contains(mousePosition))
			{
				Waypoint wpRight = GetWaypointAtScreen(mousePosition);
				if (wpRight != null)
				{
					_selectedWaypoint = null;
					OpenWaypointProperties(wpRight, mousePosition);
					current.Use();
				}
				else
				{
					NavPointData navPointAtScreen = Plugin.IsFullscreen ? GetNavPointAtScreen(mousePosition) : null;
					if (navPointAtScreen != null)
					{
						OpenNavProperty(navPointAtScreen, mousePosition);
						current.Use();
					}
					else if (_propertyWaypoint != null)
					{
						_propertyWaypoint = null;
						current.Use();
					}
					else
					{
						_navPropPoint = null;
					}
				}
			}
		}
		else if ((int)current.type == 0 && current.button == 0)
		{
			Rect val = CloseButtonRect();
			if (!_mapInPanel && val.Contains(mousePosition))
			{
				Plugin.Minimized = true;
				_isDragging = false;
				current.Use();
			}
			else
			{
				if (!_rect.Contains(mousePosition))
				{
					return;
				}
				bool shiftDown = current.shift || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
				bool ctrlDown = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
				if (shiftDown && !ctrlDown && TryInsertPermanentRefAtScreen(mousePosition))
				{
					Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
					current.Use();
					return;
				}
				Waypoint waypointAtScreen = GetWaypointAtScreen(mousePosition);
				Waypoint dirHandle = (waypointAtScreen == null) ? GetLandingHandleAtScreen(mousePosition) : null;
				if (dirHandle != null)
				{
					_draggingLandingDir = dirHandle;
					dirHandle.DirRouteOwned = true;
					_lastWpMousePos = mousePosition;
					Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
					current.Use();
					return;
				}
				if (waypointAtScreen != null)
				{
					_selectedWaypoint = waypointAtScreen;
					_draggingWaypoint = waypointAtScreen;
					Plugin.Renderer?.BeginTargetEdit("map waypoint drag");
					_lastWpMousePos = mousePosition;
					Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
					current.Use();
					return;
				}
				if (current.shift || Plugin.PlacementMode)
				{
					AddWaypointFromScreen(mousePosition);
					current.Use();
					return;
				}
				_selectedWaypoint = null;
				_isDragging = true;
				_dragStart = mousePosition;
				if (_mapInPanel && (Object)(object)Plugin.Renderer != (Object)null)
				{
					_dragStartPanOffset = Plugin.Renderer.MapPanOffset;
				}
				else
				{
					_dragStartOffsetX = Plugin.CfgOffsetX.Value;
					_dragStartOffsetY = Plugin.CfgOffsetY.Value;
				}
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				current.Use();
			}
		}
		else if ((int)current.type == 3 && current.button == 0)
		{
			if (_draggingLandingDir != null)
			{
				MinimapRenderer renderer = Plugin.Renderer;
				if ((Object)(object)renderer != (Object)null)
				{
					Vector2 mouseMap = mousePosition;
					Vector3 mouseWorld = ScreenToWorldXZ(mouseMap, renderer);
					Vector3 flat = mouseWorld - _draggingLandingDir.WorldPos;
					flat.y = 0f;
					if (flat.sqrMagnitude > 0.01f && !float.IsNaN(flat.x) && !float.IsNaN(flat.z) && !float.IsInfinity(flat.x) && !float.IsInfinity(flat.z))
					{
						float len = Mathf.Clamp((_draggingLandingDir.DirPos - _draggingLandingDir.WorldPos).magnitude, 100f, 2000f);
						if (!float.IsNaN(len) && !float.IsInfinity(len))
						{
							flat.Normalize();
							_draggingLandingDir.DirPos = new Vector3(_draggingLandingDir.WorldPos.x + flat.x * len, _draggingLandingDir.WorldPos.y, _draggingLandingDir.WorldPos.z + flat.z * len);
						}
					}
				}
				_lastWpMousePos = mousePosition;
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				current.Use();
			}
			else if (_draggingWaypoint != null)
			{
				Vector3 val2 = ScreenDeltaToWorld(mousePosition - _lastWpMousePos, Plugin.Renderer.CurrentHeading);
				Vector3 worldPos = _draggingWaypoint.WorldPos;
				Plugin.Renderer.MoveWaypointTo(_draggingWaypoint, new Vector3(worldPos.x + val2.x, worldPos.y, worldPos.z + val2.z), _draggingWaypoint.Altitude);
				Plugin.Renderer.SnapWaypointToGround(_draggingWaypoint);
				_lastWpMousePos = mousePosition;
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				current.Use();
			}
			else if (_isDragging)
			{
				Vector2 val3 = mousePosition - _dragStart;
				if (_mapInPanel && (Object)(object)Plugin.Renderer != (Object)null)
				{
					Vector3 val4 = ScreenDeltaToWorld(val3, Plugin.Renderer.CurrentHeading);
					Plugin.Renderer.MapPanOffset = _dragStartPanOffset - val4;
				}
				else
				{
					Plugin.CfgOffsetX.Value = Mathf.Clamp(_dragStartOffsetX + val3.x, 0f, (float)Screen.width - _rect.width);
					Plugin.CfgOffsetY.Value = Mathf.Clamp(_dragStartOffsetY + val3.y, 0f, (float)Screen.height - _rect.height);
				}
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				current.Use();
			}
		}
		else if ((int)current.type == 1 && current.button == 0)
		{
			bool num3 = _isDragging || _draggingWaypoint != null || _draggingLandingDir != null;
			_isDragging = false;
			_draggingWaypoint = null;
			_draggingLandingDir = null;
			Plugin.Renderer?.EndTargetEdit();
			if (num3)
			{
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				current.Use();
			}
		}
	}

	private void HandleFullscreenInput()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Expected Obj, but got Unknown
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Invalid comparison between Unknown and I4
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Invalid comparison between Unknown and I4
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0260: Unknown result type (might be due to invalid IL or missing references)
		//IL_0266: Invalid comparison between Unknown and I4
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_0187: Unknown result type (might be due to invalid IL or missing references)
		//IL_0189: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0199: Unknown result type (might be due to invalid IL or missing references)
		//IL_019e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0217: Unknown result type (might be due to invalid IL or missing references)
		//IL_0219: Unknown result type (might be due to invalid IL or missing references)
		//IL_021e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0223: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		//IL_022e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0233: Unknown result type (might be due to invalid IL or missing references)
		//IL_0237: Unknown result type (might be due to invalid IL or missing references)
		//IL_023c: Unknown result type (might be due to invalid IL or missing references)
		//IL_023e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		Event current = Event.current;
		if (current == null)
		{
			return;
		}
		Vector2 mousePosition = current.mousePosition;
		if (_propertyWaypoint != null && _propertyRect.Contains(mousePosition))
		{
			return;
		}
		if (mousePosition.y < 42f || (_fullEditOpen && mousePosition.x > (float)(Screen.width - 380)))
		{
			return;
		}
		MinimapRenderer renderer = Plugin.Renderer;
		if ((Object)renderer == (Object)null)
		{
			return;
		}
		if ((int)current.type == 6 && _rect.Contains(mousePosition))
		{
			float num = Mathf.Max(1.01f, Plugin.CfgMiniScrollStep.Value);
			float num2 = ((current.delta.y > 0f) ? num : (1f / num));
			Plugin.CfgRangeM.Value = Mathf.Clamp(Plugin.CfgRangeM.Value * num2, 1f, 500000f);
			current.Use();
		}
		else if ((int)current.type == 0 && current.button == 1)
		{
			if (_rect.Contains(mousePosition))
			{
				Waypoint wpRight = GetWaypointAtScreen(mousePosition);
				if (wpRight != null)
				{
					OpenWaypointProperties(wpRight, mousePosition);
					current.Use();
				}
				else if (_propertyWaypoint != null)
				{
					_propertyWaypoint = null;
					current.Use();
				}
			}
		}
		else if ((int)current.type == 0 && current.button == 0 && _rect.Contains(mousePosition))
		{
			bool shiftDown = current.shift || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
			bool ctrlDown = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
			if (shiftDown && !ctrlDown && TryInsertPermanentRefAtScreen(mousePosition))
			{
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				current.Use();
				return;
			}
			Waypoint waypointAtScreen = GetWaypointAtScreen(mousePosition);
			if (waypointAtScreen != null)
			{
				_draggingWaypoint = waypointAtScreen;
				Plugin.Renderer?.BeginTargetEdit("map waypoint drag");
				_lastWpMousePos = mousePosition;
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				current.Use();
			}
			else if (Plugin.PlacementMode)
			{
				AddWaypointFromScreen(mousePosition);
				current.Use();
			}
			else
			{
				_isDragging = true;
				_dragStart = mousePosition;
				_dragStartPanOffset = renderer.MapPanOffset;
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				current.Use();
			}
		}
		else if ((int)current.type == 3 && current.button == 0)
		{
			if (_draggingWaypoint != null)
			{
				Vector3 val = ScreenDeltaToWorld(mousePosition - _lastWpMousePos, renderer.CurrentHeading);
				Vector3 worldPos = _draggingWaypoint.WorldPos;
				renderer.MoveWaypointTo(_draggingWaypoint, new Vector3(worldPos.x + val.x, worldPos.y, worldPos.z + val.z), _draggingWaypoint.Altitude);
				renderer.SnapWaypointToGround(_draggingWaypoint);
				_lastWpMousePos = mousePosition;
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				current.Use();
			}
			else if (_isDragging)
			{
				Vector2 sDelta = mousePosition - _dragStart;
				Vector3 val2 = ScreenDeltaToWorld(sDelta, renderer.CurrentHeading);
				renderer.MapPanOffset = _dragStartPanOffset - val2;
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				current.Use();
			}
		}
		else if ((int)current.type == 1 && current.button == 0)
		{
			bool num3 = _isDragging || _draggingWaypoint != null;
			_isDragging = false;
			_draggingWaypoint = null;
			Plugin.Renderer?.EndTargetEdit();
			if (num3)
			{
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				current.Use();
			}
		}
	}

	private Dictionary<int, Vector2> ComputeWaypointMarkerOffsets(MinimapRenderer renderer)
	{
		Dictionary<int, Vector2> offsets = new Dictionary<int, Vector2>();
		if ((Object)(object)renderer == (Object)null)
		{
			return offsets;
		}
		Dictionary<string, List<Waypoint>> groups = new Dictionary<string, List<Waypoint>>();
		foreach (Waypoint waypoint in renderer.Waypoints)
		{
			if (waypoint == null || !waypoint.IsPermRef())
			{
				continue;
			}
			string key = (waypoint.PermGroup ?? "") + "\u001f" + (waypoint.PermCode ?? "") + "\u001f" + (waypoint.PermTma ?? "");
			if (!groups.TryGetValue(key, out List<Waypoint> list))
			{
				list = new List<Waypoint>();
				groups[key] = list;
			}
			list.Add(waypoint);
		}
		foreach (List<Waypoint> list in groups.Values)
		{
			if (list.Count <= 1)
			{
				continue;
			}
			Waypoint first = list[0];
			Vector2 firstMap = WorldToMap(first.WorldPos, renderer.CurrentCenter, Plugin.CfgRangeM.Value, renderer.CurrentHeading);
			float baseX = _rect.x + _rect.width * 0.5f + firstMap.x;
			float navScale = Mathf.Clamp(_rect.width / 1200f, 0.8f, 1.6f) * Plugin.CfgWaypointIconScale.Value;
			float step = 18f * 2.5f * navScale * 0.5f + 14f * Plugin.CfgWaypointIconScale.Value * 0.5f + 3f;
			float total = step * (float)(list.Count - 1);
			float dir = 1f;
			if (baseX + total > _rect.xMax - 8f)
			{
				dir = -1f;
			}
			if (baseX + dir * total < _rect.x + 8f)
			{
				dir = 1f;
			}
			for (int i = 1; i < list.Count; i++)
			{
				offsets[list[i].Id] = new Vector2(dir * step * (float)i, 0f);
			}
		}
		return offsets;
	}

	private void DrawActiveLandingHandle(MinimapRenderer renderer)
	{
		if ((int)Event.current.type != 7 || (Object)(object)renderer == (Object)null)
		{
			return;
		}
		if (_draggingLandingDir != null && _draggingLandingDir.IsLanding && _draggingLandingDir.HasDir)
		{
			DrawLandingHandleOverlay(renderer, _draggingLandingDir.WorldPos, _draggingLandingDir.DirPos);
		}
		else if (_dragNavDir != null && _dragNavDir.hasDir)
		{
			Vector3 offset = renderer.GetFloatingOriginOffset();
			Vector3 thr = new Vector3(_dragNavDir.x - offset.x, _dragNavDir.elevation, _dragNavDir.z - offset.z);
			Vector3 handle = new Vector3(_dragNavDir.dirX - offset.x, _dragNavDir.elevation, _dragNavDir.dirZ - offset.z);
			DrawLandingHandleOverlay(renderer, thr, handle);
		}
	}

	private void DrawLandingHandleOverlay(MinimapRenderer renderer, Vector3 thresholdWorld, Vector3 handleWorld)
	{
		float range = Plugin.CfgRangeM.Value;
		Vector2 b = WorldToScreen(thresholdWorld, renderer, range);
		if (!_rect.Contains(b))
		{
			return;
		}
		Vector2 raw = WorldToScreen(handleWorld, renderer, range);
		Vector2 h = ClampHandlePoint(b, raw);
		if (Time.unscaledTime >= _dirLogAt)
		{
			_dirLogAt = Time.unscaledTime + 2f;
			Plugin.Log.LogInfo((object)("[DIR] drag full=" + Plugin.IsFullscreen + " rect=" + _rect + " thr=" + b + " raw=" + raw + " draw=" + h + " rawIn=" + _rect.Contains(raw)));
		}
		Color arrowCol = new Color(0.45f, 1f, 0.55f, 1f);
		DrawSolidLine(b, h, new Color(0f, 0f, 0f, 0.6f), 5f);
		DrawSolidLine(b, h, arrowCol, 2.4f);
		Color old = GUI.color;
		GUI.color = new Color(0f, 0f, 0f, 0.85f);
		GUI.DrawTexture(new Rect(h.x - 9f, h.y - 9f, 18f, 18f), (Texture)(object)_dotTex);
		GUI.color = arrowCol;
		GUI.DrawTexture(new Rect(h.x - 6f, h.y - 6f, 12f, 12f), (Texture)(object)_dotTex);
		if (!_rect.Contains(raw))
		{
			FrameRect(new Rect(h.x - 9f, h.y - 9f, 18f, 18f), arrowCol, 1.5f);
		}
		GUI.color = old;
	}

	private Waypoint GetWaypointAtScreen(Vector2 mp)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Expected Obj, but got Unknown
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		MinimapRenderer renderer = Plugin.Renderer;
		if ((Object)renderer == (Object)null)
		{
			return null;
		}
		Dictionary<int, Vector2> offsets = ComputeWaypointMarkerOffsets(renderer);
		foreach (Waypoint waypoint in renderer.Waypoints)
		{
			if (waypoint == null)
			{
				continue;
			}
			Vector2 val = WorldToMap(waypoint.WorldPos, renderer.CurrentCenter, Plugin.CfgRangeM.Value, renderer.CurrentHeading);
			if (offsets.TryGetValue(waypoint.Id, out Vector2 offset))
			{
				val += offset;
			}
			float num = _rect.x + _rect.width * 0.5f + val.x;
			float num2 = _rect.y + _rect.height * 0.5f + val.y;
			float num3 = num - mp.x;
			float num4 = num2 - mp.y;
			if (num3 * num3 + num4 * num4 < 144f)
			{
				return waypoint;
			}
		}
		return null;
	}

	/// <summary>
	/// 降落方向手柄命中测试。
	/// </summary>
	private Waypoint GetLandingHandleAtScreen(Vector2 mp)
	{
		MinimapRenderer renderer = Plugin.Renderer;
		if ((Object)renderer == (Object)null)
		{
			return null;
		}
		foreach (Waypoint wp in renderer.Waypoints)
		{
			if (wp == null || !wp.IsLanding || !wp.HasDir)
			{
				continue;
			}
			Vector2 val = WorldToScreen(wp.DirPos, renderer, Plugin.CfgRangeM.Value);
			Vector2 thr = WorldToScreen(wp.WorldPos, renderer, Plugin.CfgRangeM.Value);
			if (!_rect.Contains(thr))
			{
				continue;
			}
			val = ClampHandlePoint(thr, val);
			float dx = val.x - mp.x;
			float dy = val.y - mp.y;
			if (dx * dx + dy * dy < 144f)
			{
				return wp;
			}
		}
		return null;
	}

	private Vector3 ScreenToWorldXZ(Vector2 screenPos, MinimapRenderer renderer)
	{
		Vector2 centerScreen = new Vector2(_rect.x + _rect.width * 0.5f, _rect.y + _rect.height * 0.5f);
		Vector3 delta = ScreenDeltaToWorld(screenPos - centerScreen, renderer.CurrentHeading);
		Vector3 world = renderer.CurrentCenter + delta;
		return new Vector3(world.x, 0f, world.z);
	}

	/// <summary>
	/// 降落航点需要一个独立的方向手柄点；没有时按上一航点方向自动放一个。
	/// </summary>
	private void EnsureLandingHandle(Waypoint wp)
	{
		if (wp == null || wp.HasDir)
		{
			return;
		}
		MinimapRenderer renderer = Plugin.Renderer;
		Vector3 dir = transform.forward;
		if ((Object)renderer != (Object)null)
		{
			dir = renderer.LandingDirection(wp);
		}
		dir.y = 0f;
		if (dir.sqrMagnitude < 1f)
		{
			dir = Vector3.forward;
		}
		float len = Mathf.Clamp(wp.GlideLengthM * 0.15f, 300f, 1200f);
		wp.DirPos = wp.WorldPos + dir.normalized * len;
		wp.HasDir = true;
	}

	private void OpenWaypointProperties(Waypoint wp, Vector2 mouse)
	{
		if (wp == null)
		{
			return;
		}
		_navPropPoint = null;
		_propertyWaypoint = wp;
		if (wp.IsLanding)
		{
			EnsureLandingHandle(wp);
		}
		if (!wp.IsLanding)
		{
			// 高度按 50 ft（米制 10 m）近似，避免出现 9473 ft 这类数值。
			float step = (UnitSystem.Kind == UnitKind.Metric) ? 10f : 50f;
			float disp = UnitSystem.MetersToDisplay(wp.Altitude);
			SetWaypointAltitude(wp, UnitSystem.DisplayToMeters(Mathf.Max(0f, Mathf.Round(disp / step) * step)));
		}
		float w = 330f;
		float h = 470f;
		float x = Mathf.Clamp(mouse.x + 16f, 4f, Mathf.Max(4f, (float)Screen.width - w - 4f));
		float y = Mathf.Clamp(mouse.y + 16f, 4f, Mathf.Max(4f, (float)Screen.height - h - 4f));
		_propertyPos = new Vector2(x, y);
		Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.3f;
	}

	private void HandlePropertyDrag(Rect title)
	{
		Event e = Event.current;
		if (e == null)
		{
			return;
		}
		Vector2 m = e.mousePosition;
		if (e.type == EventType.MouseDown && e.button == 0 && title.Contains(m))
		{
			_propertyDragging = true;
			_propertyDragStart = m - _propertyPos;
			e.Use();
		}
		else if (e.type == EventType.MouseDrag && _propertyDragging)
		{
			_propertyPos = new Vector2(
				Mathf.Clamp(m.x - _propertyDragStart.x, 0f, Mathf.Max(0f, (float)Screen.width - _propertyRect.width)),
				Mathf.Clamp(m.y - _propertyDragStart.y, 0f, Mathf.Max(0f, (float)Screen.height - _propertyRect.height)));
			e.Use();
		}
		else if (e.type == EventType.MouseUp && _propertyDragging)
		{
			_propertyDragging = false;
			e.Use();
		}
	}

	private void SetWaypointAltitude(Waypoint wp, float alt)
	{
		MinimapRenderer r = Plugin.Renderer;
		if ((Object)r != (Object)null)
		{
			r.MoveWaypointTo(wp, wp.WorldPos, alt);
			return;
		}
		wp.Altitude = alt;
		wp.WorldPos = new Vector3(wp.WorldPos.x, alt, wp.WorldPos.z);
	}

	private void DrawWaypointProperties()
	{
		Waypoint wp = _propertyWaypoint;
		MinimapRenderer r = Plugin.Renderer;
		if (!Plugin.IsFullscreen && (!Plugin.MinimapVisible || Plugin.Minimized))
		{
			_propertyWaypoint = null;
			return;
		}
		if (wp == null || (Object)r == (Object)null || !r.Waypoints.Contains(wp))
		{
			_propertyWaypoint = null;
			return;
		}
		InitMcp();
		float w = 330f;
		float h = wp.IsLanding ? 466f : 444f;
		_propertyRect = new Rect(_propertyPos.x, _propertyPos.y, w, h);
		FillRect(_propertyRect, new Color(0.045f, 0.06f, 0.07f, 0.98f));
		DrawBezelFrame(_propertyRect, false);
		FillRect(new Rect(_propertyRect.x + 2f, _propertyRect.y + 2f, w - 4f, 22f), new Color(0.13f, 0.145f, 0.155f, 1f));
		FillRect(new Rect(_propertyRect.x + 2f, _propertyRect.y + 23f, w - 4f, 1f), ColAmber);
		FillRect(new Rect(_propertyRect.x, _propertyRect.y, 3f, 24f), ColAmber);
		GUI.Label(new Rect(_propertyRect.x + 10f, _propertyRect.y, w - 116f, 24f), "WAYPOINT " + wp.Label, _mcpTitle);
		if (FlatButton(new Rect(_propertyRect.x + w - 72f, _propertyRect.y + 3f, 42f, 18f), "DEL", false))
		{
			r.RemoveWaypoint(wp);
			if (_selectedWaypoint == wp)
			{
				_selectedWaypoint = null;
			}
			_propertyWaypoint = null;
			return;
		}
		if (FlatButton(new Rect(_propertyRect.x + w - 24f, _propertyRect.y + 3f, 18f, 18f), "x", false))
		{
			_propertyWaypoint = null;
			return;
		}
		HandlePropertyDrag(new Rect(_propertyRect.x, _propertyRect.y, w - 30f, 24f));

		float x = _propertyRect.x + 10f;
		float y = _propertyRect.y + 32f;
		if (FlatButton(new Rect(x, y, 145f, 24f), "NORMAL", !wp.IsLanding))
		{
			wp.IsLanding = false;
		}
		if (FlatButton(new Rect(x + 155f, y, 145f, 24f), "LANDING", wp.IsLanding))
		{
			wp.IsLanding = true;
			MinimapRenderer groundRenderer = Plugin.Renderer;
			float ground = ((Object)groundRenderer != (Object)null) ? groundRenderer.SampleGroundHeight(wp.WorldPos) : 0f;
			SetWaypointAltitude(wp, ground);
			EnsureLandingHandle(wp);
		}
		y += 32f;
		GUI.Label(new Rect(x, y, w - 20f, 16f), "DIST " + UnitSystem.FormatDistance(wp.DistanceM) + "   " + (wp.Enabled ? "ENABLED" : "DISABLED"), _mcpHint);
		y += 18f;

		float kw = (w - 30f) * 0.5f;
		if (!wp.IsLanding)
		{
			// 高度按 50 ft（米制 10 m）取整，避免出现 9473 ft 这种数。
			float altStep = (UnitSystem.Kind == UnitKind.Metric) ? 10f : 50f;
			DrawKnob(new Rect(x, y, kw, 112f), 700, "HEIGHT", UnitSystem.HeightUnitLabel,
				UnitSystem.MetersToDisplay(wp.Altitude), 0f, UnitSystem.MetersToDisplay(20000f), altStep, false,
				delegate (float v) { SetWaypointAltitude(wp, UnitSystem.DisplayToMeters(v)); },
				delegate (float v) { return v.ToString("F0"); }, null);
			DrawKnob(new Rect(x + kw + 10f, y, kw, 112f), 701, "SPEED", UnitSystem.SpeedUnitLabel,
				UnitSystem.MpsToDisplay(wp.Speed), UnitSystem.MpsToDisplay(10f), UnitSystem.MpsToDisplay(400f),
				UnitSystem.MpsToDisplay(2f), false,
				delegate (float v) { wp.Speed = UnitSystem.DisplayToMps(v); },
				delegate (float v) { return v.ToString("F0"); }, null);
		}
		else
		{
			DrawKnob(new Rect(x, y, kw, 112f), 702, "GLIDE ANGLE", "deg",
				wp.GlideAngleDeg, 1.5f, 6f, 0.1f, false,
				delegate (float v) { wp.GlideAngleDeg = v; },
				delegate (float v) { return v.ToString("F1"); }, null);
			DrawKnob(new Rect(x + kw + 10f, y, kw, 112f), 703, "GLIDE LENGTH", "m",
				wp.GlideLengthM, 500f, 20000f, 100f, false,
				delegate (float v) { wp.GlideLengthM = v; },
				delegate (float v) { return v.ToString("F0"); },
				delegate (float v) { return UnitSystem.FormatDistance(v); });
		}

		float minR = RouteMath.WaypointMinRadius(wp);
		float curR = wp.RadiusManual ? Mathf.Max(wp.TurnRadiusM, minR) : minR;
		float maxR = Mathf.Max(minR * 4f, minR + 3000f);
		float rowY = y + 126f;
		DrawKnob(new Rect(x, rowY, kw, 112f), 704, "TURN RADIUS", "m",
			curR, minR, maxR, Mathf.Max(10f, minR * 0.02f), false,
			delegate (float v) { wp.RadiusManual = true; wp.TurnRadiusM = Mathf.Max(v, minR); },
			delegate (float v) { return v.ToString("F0"); },
			delegate (float v) { return "min " + minR.ToString("F0"); });
		GUI.Label(new Rect(x + kw + 12f, rowY + 18f, kw, 60f),
			"MIN " + minR.ToString("F0") + " m\n" + UnitSystem.FormatDistance(minR) + "\n" + (wp.IsLanding ? "landing turn" : "cruise turn"), _mcpHint);
		if (FlatButton(new Rect(x + kw + 12f, rowY + 78f, 74f, 22f), "AUTO", !wp.RadiusManual))
		{
			wp.RadiusManual = false;
			wp.TurnRadiusM = minR;
		}
		if (wp.IsLanding)
		{
			float tan = Mathf.Tan(wp.GlideAngleDeg * ((float)Math.PI / 180f));
			float intercept = wp.Altitude + wp.GlideLengthM * tan;
			GUI.Label(new Rect(x, rowY + 116f, w - 20f, 16f), "THR " + (wp.Altitude / 0.3048f).ToString("F0") + " ft   INTERCEPT " + (intercept / 0.3048f).ToString("F0") + " ft", _mcpHint);
		}

		float by = _propertyRect.yMax - 34f;
		if (FlatButton(new Rect(x, by, 104f, 24f), "DELETE", false))
		{
			r.RemoveWaypoint(wp);
			_propertyWaypoint = null;
			return;
		}
		if (FlatButton(new Rect(x + 112f, by, 104f, 24f), wp.Enabled ? "DISABLE" : "ENABLE", wp.Enabled))
		{
			wp.Enabled = !wp.Enabled;
			if (wp.Enabled)
			{
				wp.Passed = false;
			}
		}
		if (FlatButton(new Rect(x + 224f, by, 86f, 24f), "CLOSE", false))
		{
			_propertyWaypoint = null;
		}
	}

	private Vector3 ScreenDeltaToWorld(Vector2 sDelta, float heading)
	{
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		float num = Plugin.CfgRangeM.Value * 2f / Mathf.Max(1f, _rect.width);
		float num2 = Plugin.CfgRangeM.Value * 2f / Mathf.Max(1f, _rect.height);
		float num3 = sDelta.x * num;
		float num4 = (Plugin.CfgFlipY.Value ? ((0f - sDelta.y) * num2) : (sDelta.y * num2));
		if (Plugin.CfgRotateWithHeading.Value)
		{
			float num5 = heading * ((float)Math.PI / 180f);
			float num6 = Mathf.Cos(num5);
			float num7 = Mathf.Sin(num5);
			return new Vector3(num3 * num6 + num4 * num7, 0f, (0f - num3) * num7 + num4 * num6);
		}
		return new Vector3(num3, 0f, num4);
	}

	private void AddWaypointFromScreen(Vector2 screenPos)
	{
		MinimapRenderer renderer = Plugin.Renderer;
		if ((Object)renderer == (Object)null)
		{
			return;
		}
		Vector3 worldXZ = ScreenToWorldXZ(screenPos, renderer);
		Waypoint anchor = _selectedWaypoint;
		bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
		bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
		// Shift+左键：靠近永久点时接永久点引用；Ctrl+Shift 强制自定义。
		if (shift && !ctrl && !Plugin.PlacementMode && TryInsertPermanentRefAtScreen(screenPos))
		{
			return;
		}
		if (anchor != null)
		{
			int anchorIdx = renderer.Waypoints.IndexOf(anchor);
			if (anchorIdx >= 0)
			{
				// 插入模式：新航点放在选中航点之后，高度/速度沿用选中航点。
				float anchorAlt = anchor.Altitude;
				float anchorSpeed = anchor.Speed;
				renderer.InsertWaypoint(anchorIdx + 1, new Vector3(worldXZ.x, anchorAlt, worldXZ.z), anchorAlt, anchorSpeed);
				_selectedWaypoint = null;
				return;
			}
		}
		float alt = renderer.CurrentCenter.y - renderer.GetFloatingOriginSeaLevelOrZero();
		float speedMps = 100f;
		Component localAircraft = renderer.GetLocalAircraft();
		if ((Object)localAircraft != (Object)null)
		{
			Rigidbody componentInChildren = localAircraft.GetComponentInChildren<Rigidbody>();
			if ((Object)componentInChildren != (Object)null)
			{
				Vector3 rigidbodyVelocity = MinimapRenderer.GetRigidbodyVelocity(componentInChildren);
				speedMps = Mathf.Max(50f, rigidbodyVelocity.magnitude);
			}
		}
		renderer.AddWaypoint(new Vector3(worldXZ.x, alt, worldXZ.z), alt, speedMps);
	}

	private void DrawAllIcons(MinimapRenderer r)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		Vector3 currentCenter = r.CurrentCenter;
		float currentHeading = r.CurrentHeading;
		float value = Plugin.CfgRangeM.Value;
		if (Plugin.CfgShowSpawn.Value)
		{
			DrawIcons(r.SpawnEntries, new Color(1f, 0.9f, 0.2f), 8f, currentCenter, value, currentHeading, _dotTex);
		}
		if (Plugin.CfgShowAirport.Value)
		{
			DrawIcons(r.AirportEntries, new Color(0.3f, 0.7f, 1f), 10f, currentCenter, value, currentHeading, _squareTex);
		}
		if (Plugin.CfgShowTarget.Value)
		{
			DrawIcons(r.TargetEntries, new Color(1f, 0.3f, 0.3f), 8f, currentCenter, value, currentHeading, _dotTex);
		}
		if (Plugin.CfgShowCustomOBJ.Value)
		{
			DrawIcons(r.CustomEntries, new Color(0.3f, 1f, 0.3f), 8f, currentCenter, value, currentHeading, _squareTex);
		}
		if (Plugin.CfgShowTraffic.Value)
		{
			DrawIcons(r.PlayerEntries, new Color(0.35f, 0.9f, 1f), 9f, currentCenter, value, currentHeading, _triTex);
			DrawIcons(r.AiEntries, new Color(1f, 0.45f, 0.25f), 9f, currentCenter, value, currentHeading, _triTex);
		}
		if (r.Waypoints.Count > 0)
		{
			// 航线始终绘制；SHOW 开关只控制航点图标/标签。
			DrawWaypoints(r, currentCenter, value, currentHeading);
		}
		DrawNavData(r, currentCenter, value, currentHeading);
	}

	private Vector2 WorldToScreen(Vector3 world, MinimapRenderer r, float range)
	{
		Vector2 vector = WorldToMap(world, r.CurrentCenter, range, r.CurrentHeading);
		return new Vector2(_rect.center.x + vector.x, _rect.center.y + vector.y);
	}

	private Vector2 ClampMapRay(Vector2 origin, Vector2 target, float margin)
	{
		float topExtra = (Plugin.IsFullscreen ? 40f : 0f);
		Rect rect = new Rect(_rect.x + margin, _rect.y + margin + topExtra, Mathf.Max(0f, _rect.width - margin * 2f), Mathf.Max(0f, _rect.height - margin * 2f - topExtra));
		if (!rect.Contains(origin))
		{
			if (_rect.Contains(origin))
			{
				return new Vector2(Mathf.Clamp(target.x, rect.x, rect.xMax), Mathf.Clamp(target.y, rect.y, rect.yMax));
			}
			return target;
		}
		if (rect.Contains(target))
		{
			return target;
		}
		Vector2 vector = target - origin;
		float num = 1f;
		if (vector.x > 0.0001f)
		{
			num = Mathf.Min(num, (rect.xMax - origin.x) / vector.x);
		}
		else if (vector.x < -0.0001f)
		{
			num = Mathf.Min(num, (rect.x - origin.x) / vector.x);
		}
		if (vector.y > 0.0001f)
		{
			num = Mathf.Min(num, (rect.yMax - origin.y) / vector.y);
		}
		else if (vector.y < -0.0001f)
		{
			num = Mathf.Min(num, (rect.y - origin.y) / vector.y);
		}
		num = Mathf.Clamp01(num);
		return origin + vector * num;
	}

	private Vector2 ClampHandlePoint(Vector2 origin, Vector2 target)
	{
		if (float.IsNaN(origin.x) || float.IsNaN(origin.y) || float.IsInfinity(origin.x) || float.IsInfinity(origin.y))
		{
			return _rect.center;
		}
		if (float.IsNaN(target.x) || float.IsNaN(target.y) || float.IsInfinity(target.x) || float.IsInfinity(target.y))
		{
			target = origin;
		}
		float margin = 10f;
		float topExtra = (Plugin.IsFullscreen ? 40f : 0f);
		float minX = _rect.x + margin;
		float maxX = _rect.xMax - margin;
		float minY = _rect.y + margin + topExtra;
		float maxY = _rect.yMax - margin;
		Vector2 p = ClampMapRay(origin, target, margin);
		Vector2 d = p - origin;
		if (d.magnitude < 22f)
		{
			d = target - origin;
			if (d.sqrMagnitude < 0.0001f)
			{
				d = Vector2.up;
			}
			p = origin + d.normalized * 22f;
		}
		p.x = Mathf.Clamp(p.x, minX, maxX);
		p.y = Mathf.Clamp(p.y, minY, maxY);
		return p;
	}

	private void DrawOrbit(Vector3 center, float radius, MinimapRenderer r, float range, Color color)
	{
		int num = 48;
		Vector2 a = WorldToScreen(new Vector3(center.x + radius, 0f, center.z), r, range);
		for (int i = 1; i <= num; i++)
		{
			float f = (float)i / (float)num * ((float)Math.PI * 2f);
			Vector2 b = WorldToScreen(new Vector3(center.x + Mathf.Sin(f) * radius, 0f, center.z + Mathf.Cos(f) * radius), r, range);
			DrawMapLine(a, b, color, 1.6f);
			a = b;
		}
	}

	/// <summary>
	/// 曲线模式：画直线航段 + 实际转弯圆弧；半径不够时画反向绕点圆。
	/// </summary>
	private void DrawCurveRoute(MinimapRenderer r, float range)
	{
		List<Waypoint> list = new List<Waypoint>();
		foreach (Waypoint waypoint in r.Waypoints)
		{
			if (waypoint != null && (waypoint.Enabled || waypoint.Passed))
			{
				list.Add(waypoint);
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		Color leg = new Color(0.72f, 0.36f, 0.98f, 0.98f);
		float lw = Mathf.Clamp(_rect.width / 420f, 1.6f, 2.4f);
		int n = list.Count;
		Vector3[] pts = new Vector3[n];
		for (int i = 0; i < n; i++)
		{
			pts[i] = list[i].WorldPos;
		}
		Waypoint[] rwps = list.ToArray();
		RouteMath.SolveRouteModes(pts, rwps, out bool[] isLoop, out float[] radiusArr, out float[] tanLen, out float[] angleArr, out float[] lin, out float[] lout);
		List<Vector2> path = new List<Vector2>();
		Vector2 startScreen = WorldToScreen(pts[0], r, range);
		// 圆弧航线从 WP0（START）开始，不再画 飞机 -> WP0。
		path.Add(startScreen);
		GUIStyle startStyle = new GUIStyle(GUI.skin.label);
		startStyle.fontSize = 10;
		startStyle.fontStyle = (FontStyle)1;
		startStyle.normal.textColor = new Color(0.35f, 1f, 0.5f, 1f);
		float startLx = Mathf.Clamp(startScreen.x + 8f, _rect.x + 2f, Mathf.Max(_rect.x + 2f, _rect.xMax - 44f));
		float startLy = Mathf.Clamp(startScreen.y + 4f, _rect.y + 2f, Mathf.Max(_rect.y + 2f, _rect.yMax - 14f));
		GUI.Label(new Rect(startLx, startLy, 90f, 14f), "START", startStyle);
		Vector3 prev = pts[0];
		for (int i = 1; i < n; i++)
		{
			Waypoint cornerWp = list[i];
			Vector3 wp = pts[i];
			Vector2 wpScreen = WorldToScreen(wp, r, range);
			if (i >= n - 1)
			{
				path.Add(wpScreen);
				break;
			}
			Vector3 next = pts[i + 1];
			float angle = angleArr[i];
			float drawRadius = radiusArr[i];
			Vector3 d1 = wp - prev;
			d1.y = 0f;
			float l1 = d1.magnitude;
			Vector3 d2 = next - wp;
			d2.y = 0f;
			float l2 = d2.magnitude;
			if (l1 < 1f || l2 < 1f)
			{
				path.Add(wpScreen);
				prev = wp;
				continue;
			}
			d1 /= l1;
			d2 /= l2;
			bool fits = !isLoop[i];
			RouteMath.Fillet(prev, wp, next, drawRadius, out Vector3 entry, out Vector3 exit, out Vector3 center, out float turnSign, out float angleRad, out bool filletOk);
			// 绘制与 AP 用同一判定：几何不贴合也画绕路，避免某些角度图上没有绕路。
			if (!fits)
			{
				float revSign = Mathf.Sign(Vector3.Cross(d1, d2).y);
				if (revSign == 0f)
				{
					revSign = 1f;
				}
				Vector3 right = new Vector3(d1.z, 0f, 0f - d1.x) * revSign;
				float revRadius = drawRadius;
				float runOut = revRadius * Mathf.Tan(angle * 0.5f);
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
				Vector2 loopStartScreen = WorldToScreen(loopStart, r, range);
				float rPxRev = (loopStartScreen - WorldToScreen(cRev, r, range)).magnitude;
				int nRev = Mathf.Clamp((int)(rPxRev * Mathf.Abs(sweep) / 4f), 12, 360);
				path.Add(wpScreen);
				path.Add(loopStartScreen);
				for (int k = 1; k <= nRev; k++)
				{
					float aa = a0 + sweep * ((float)k / nRev);
					Vector3 pp = cRev + new Vector3(Mathf.Cos(aa) * revRadius, 0f, Mathf.Sin(aa) * revRadius);
					path.Add(WorldToScreen(pp, r, range));
				}
			}
			else if (angle < 0.03f)
			{
				path.Add(wpScreen);
			}
			else
			{
				Vector2 entryScreen = WorldToScreen(entry, r, range);
				Vector2 exitScreen = WorldToScreen(exit, r, range);
				Vector2 cS = WorldToScreen(center, r, range);
				float rPx = (entryScreen - cS).magnitude;
				path.Add(entryScreen);
				if (rPx >= 0.75f)
				{
					float aa0 = Mathf.Atan2(entryScreen.y - cS.y, entryScreen.x - cS.x);
					float aa1 = Mathf.Atan2(exitScreen.y - cS.y, exitScreen.x - cS.x);
					float delta = Mathf.DeltaAngle(aa0 * 57.29578f, aa1 * 57.29578f) * 0.017453292f;
					float arcLen = Mathf.Abs(delta) * rPx;
					int samples = Mathf.Clamp((int)(arcLen / 4f), 4, 360);
					for (int j = 1; j <= samples; j++)
					{
						float ang = aa0 + delta * ((float)j / samples);
						path.Add(cS + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rPx);
					}
				}
				else
				{
					path.Add(wpScreen);
				}
			}
			if (i == 1 && Time.unscaledTime >= _arcLogAt)
			{
				_arcLogAt = Time.unscaledTime + 5f;
				Plugin.Log.LogInfo((object)("[Arc] start=" + list[0].Label + " wp=" + cornerWp.Label + " rDraw=" + drawRadius.ToString("F0") + " minR=" + RouteMath.WaypointMinRadius(cornerWp).ToString("F0") + " angle=" + (angle * 57.29578f).ToString("F0") + " l1=" + l1.ToString("F0") + " l2=" + l2.ToString("F0") + " fit=" + fits + " range=" + range.ToString("F0")));
			}
			prev = wp;
		}
		DrawPath(path, leg, lw);
	}
	private void DrawWaypoints(MinimapRenderer r, Vector3 center, float range, float heading)
	{
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Expected Obj, but got Unknown
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_017e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0182: Unknown result type (might be due to invalid IL or missing references)
		//IL_0187: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_024a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0255: Unknown result type (might be due to invalid IL or missing references)
		//IL_025a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0273: Unknown result type (might be due to invalid IL or missing references)
		//IL_0278: Unknown result type (might be due to invalid IL or missing references)
		//IL_0295: Unknown result type (might be due to invalid IL or missing references)
		//IL_026c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0271: Unknown result type (might be due to invalid IL or missing references)
		//IL_0263: Unknown result type (might be due to invalid IL or missing references)
		//IL_0268: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c7: Expected Obj, but got Unknown
		//IL_031b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0314: Unknown result type (might be due to invalid IL or missing references)
		//IL_033b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0386: Unknown result type (might be due to invalid IL or missing references)
		if (r.Waypoints.Count == 0)
		{
			return;
		}
		if (_wpStyle == null)
		{
			_wpStyle = new GUIStyle(GUI.skin.label);
			_wpStyle.fontSize = 11;
			_wpStyle.fontStyle = (FontStyle)1;
		}
		_wpStyle.normal.textColor = ColWp;
		Waypoint activeWaypoint = r.GetActiveWaypoint();
		float num = 14f * Plugin.CfgWaypointIconScale.Value;
		Dictionary<int, Vector2> markerOffsets = ComputeWaypointMarkerOffsets(r);
		if (Plugin.CfgShowRouteLine.Value)
		{
			DrawCurveRoute(r, range);
		}
		if (Plugin.CfgShowWaypoints.Value)
		{
			DrawLandingPaths(r, center, range, heading);
		}
		for (int i = 0; i < r.Waypoints.Count; i++)
		{
			Waypoint waypoint = r.Waypoints[i];
			if (waypoint == null || !Plugin.CfgShowWaypoints.Value)
			{
				continue;
			}
			Vector3 val = waypoint.WorldPos - center;
			if (val.sqrMagnitude > range * range * 4f)
			{
				continue;
			}
			Vector2 val2 = WorldToMap(waypoint.WorldPos, center, range, heading);
			float num2 = _rect.x + _rect.width * 0.5f + val2.x;
			float num3 = _rect.y + _rect.height * 0.5f + val2.y;
			if (markerOffsets.TryGetValue(waypoint.Id, out Vector2 markerOffset))
			{
				num2 += markerOffset.x;
				num3 += markerOffset.y;
			}
			if (!(num2 < _rect.x) && !(num2 > _rect.xMax) && !(num3 < _rect.y) && !(num3 > _rect.yMax))
			{
				bool flag = _draggingWaypoint == waypoint;
				bool insertMode = _selectedWaypoint == waypoint;
				bool propertyMode = _propertyWaypoint == waypoint;
				bool missingRef = waypoint.IsPermRef() && NavDataStore.FindPoint(waypoint.PermGroup, waypoint.PermCode, waypoint.PermTma) == null;
				Color color;
				if (missingRef)
				{
					color = new Color(1f, 0.3f, 0.3f, 1f);
				}
				else if (waypoint.Enabled)
				{
					if (flag)
					{
						color = Color.white;
					}
					else if (insertMode)
					{
						color = new Color(1f, 0.9f, 0.22f, 1f);
					}
					else if (waypoint.IsLanding)
					{
						color = new Color(1f, 0.55f, 0.2f, 1f);
					}
					else
					{
						color = ((waypoint != activeWaypoint) ? ColWp : ColWpActive);
					}
				}
				else
				{
					color = new Color(0.55f, 0.5f, 0.62f, 0.6f);
				}
				Color color2 = GUI.color;
				if (insertMode || propertyMode)
				{
					float halo = num + 12f;
					GUI.color = (insertMode ? new Color(1f, 0.9f, 0.22f, 0.92f) : new Color(0.3f, 0.85f, 1f, 0.92f));
					GUI.DrawTexture(new Rect(num2 - halo * 0.5f, num3 - halo * 0.5f, halo, halo), (Texture)(object)_dotTex);
				}
				GUI.color = new Color(0f, 0f, 0f, 0.5f);
				GUI.DrawTexture(new Rect(num2 - num * 0.5f - 2f, num3 - num * 0.5f - 2f, num + 4f, num + 4f), (Texture)(object)_wpTex);
				GUI.color = color;
				GUI.DrawTexture(new Rect(num2 - num * 0.5f, num3 - num * 0.5f, num, num), (Texture)(object)_wpTex);
				GUI.color = color2;
				if (_wpNumStyle == null)
				{
					_wpNumStyle = new GUIStyle(GUI.skin.label);
					_wpNumStyle.fontSize = 10;
					_wpNumStyle.fontStyle = (FontStyle)1;
					_wpNumStyle.alignment = (TextAnchor)4;
				}
				_wpNumStyle.normal.textColor = (Color)(waypoint.Enabled ? Color.black : new Color(0.15f, 0.15f, 0.15f, 0.7f));
				int shownIndex = i;
				GUI.Label(new Rect(num2 - num * 0.5f, num3 - num * 0.5f, num, num), shownIndex.ToString(), _wpNumStyle);
				if (Plugin.CfgShowLabels.Value)
				{
					string label = missingRef ? ("?" + waypoint.PermCode) : waypoint.Label;
					string text = UnitSystem.FormatDistance(waypoint.DistanceM);
					string text2;
					if (waypoint.Enabled)
					{
						text2 = ((waypoint == activeWaypoint) ? " [A]" : "");
					}
					else
					{
						text2 = " (off)";
					}
					string fullText = label + " " + text + (waypoint.IsLanding ? " [LDG]" : "") + text2;
					if ((insertMode || propertyMode) && waypoint.IsPermRef() && !string.IsNullOrEmpty(waypoint.PermTma))
					{
						fullText += "  TMA " + waypoint.PermTma;
					}
					// 标签始终留在图框内：右侧放不下就翻到左侧。
					float lw = Mathf.Min(190f, _wpStyle.CalcSize(new GUIContent(fullText)).x + 4f);
					float lx = num2 + num * 0.5f + 3f;
					float ly = num3 - 10f;
					if (lx + lw > _rect.xMax - 2f)
					{
						lx = num2 - num * 0.5f - 3f - lw;
					}
					lx = Mathf.Clamp(lx, _rect.x + 2f, Mathf.Max(_rect.x + 2f, _rect.xMax - lw - 2f));
					ly = Mathf.Clamp(ly, _rect.y + 2f, Mathf.Max(_rect.y + 2f, _rect.yMax - 20f));
					Color labelOld = _wpStyle.normal.textColor;
					_wpStyle.normal.textColor = (insertMode ? Color.white : labelOld);
					GUI.Label(new Rect(lx, ly, lw, 20f), fullText, _wpStyle);
					_wpStyle.normal.textColor = labelOld;
				}
				if (insertMode)
				{
					// 插入模式提示：Shift+左键 在选中航点之后插入。
					if (_insertHintStyle == null)
					{
						_insertHintStyle = new GUIStyle(GUI.skin.label);
						_insertHintStyle.fontSize = 10;
						_insertHintStyle.fontStyle = (FontStyle)1;
					}
					_insertHintStyle.normal.textColor = new Color(1f, 0.9f, 0.22f, 1f);
					string hint = "SHIFT+CLICK: INSERT AFTER " + waypoint.Label;
					float hw = _insertHintStyle.CalcSize(new GUIContent(hint)).x + 10f;
					float hx = Mathf.Clamp(num2 - hw * 0.5f, _rect.x + 2f, Mathf.Max(_rect.x + 2f, _rect.xMax - hw - 2f));
					float hy = Mathf.Clamp(num3 + num * 0.5f + 14f, _rect.y + 2f, Mathf.Max(_rect.y + 2f, _rect.yMax - 16f));
					FillRect(new Rect(hx, hy, hw, 15f), new Color(0.03f, 0.05f, 0.06f, 0.88f));
					GUI.Label(new Rect(hx + 5f, hy, hw - 10f, 15f), hint, _insertHintStyle);
				}
			}
		}
	}

	private void DrawLandingPaths(MinimapRenderer r, Vector3 center, float range, float heading)
	{
		for (int i = 0; i < r.Waypoints.Count; i++)
		{
			Waypoint wp = r.Waypoints[i];
			if (wp == null || !wp.IsLanding)
			{
				continue;
			}
			if (!wp.HasDir)
			{
				EnsureLandingHandle(wp);
			}
			Vector3 dir = r.LandingDirection(wp);
			if (dir.sqrMagnitude < 1f)
			{
				continue;
			}
			dir.Normalize();
			float len = Mathf.Max(200f, wp.GlideLengthM);
			Vector3 start = wp.WorldPos - dir * len;
			Vector2 a = WorldToScreen(start, r, range);
			Vector2 b = WorldToScreen(wp.WorldPos, r, range);
			Vector2 d = b - a;
			float total = d.magnitude;
			if (total < 2f)
			{
				continue;
			}
			// 下滑道中心线（虚线）
			int dashes = Mathf.Clamp((int)(total / 12f), 4, 80);
			for (int k = 0; k < dashes; k += 2)
			{
				Vector2 p0 = a + d * ((float)k / dashes);
				Vector2 p1 = a + d * ((float)(k + 1) / dashes);
				DrawSolidLine(p0, p1, new Color(1f, 0.68f, 0.28f, 0.7f), 1.5f);
			}
			// 跑道入口短横线
			Vector2 side = new Vector2(0f - d.y, d.x) / total * 9f;
			DrawSolidLine(b - side, b + side, new Color(1f, 0.75f, 0.3f, 0.95f), 2.4f);
			// 方向手柄：从手柄指向接地点，箭头表示进近方向。
			if (wp.HasDir)
			{
				Vector2 hRaw = WorldToScreen(wp.DirPos, r, range);
				if (_rect.Contains(b))
				{
					Vector2 hDraw = ClampHandlePoint(b, hRaw);
					bool clipped = !_rect.Contains(hRaw);
					Vector2 hArrow = hDraw;
					Color arrowCol = new Color(0.45f, 1f, 0.55f, 1f);
					DrawSolidLine(b, hArrow, new Color(0f, 0f, 0f, 0.55f), 4.5f);
					DrawSolidLine(b, hArrow, arrowCol, 2.2f);
					// 箭头：接地点 → 方向点，即进近/跑道方向；箭头头放在方向手柄前。
					Vector2 ad = hArrow - b;
					float al = ad.magnitude;
					if (al > 24f)
					{
						Vector2 an = ad / al;
						Vector2 perp = new Vector2(0f - an.y, an.x);
						Vector2 tip = hArrow - an * 7f;
						DrawSolidLine(tip, tip - an * 12f + perp * 5.5f, new Color(0f, 0f, 0f, 0.55f), 4f);
						DrawSolidLine(tip, tip - an * 12f - perp * 5.5f, new Color(0f, 0f, 0f, 0.55f), 4f);
						DrawSolidLine(tip, tip - an * 12f + perp * 5.5f, arrowCol, 2.2f);
						DrawSolidLine(tip, tip - an * 12f - perp * 5.5f, arrowCol, 2.2f);
					}
					Color oldGui = GUI.color;
					GUI.color = new Color(0f, 0f, 0f, 0.8f);
					GUI.DrawTexture(new Rect(hDraw.x - 8f, hDraw.y - 8f, 16f, 16f), (Texture)(object)_dotTex);
					GUI.color = arrowCol;
					GUI.DrawTexture(new Rect(hDraw.x - 5.5f, hDraw.y - 5.5f, 11f, 11f), (Texture)(object)_dotTex);
					if (clipped)
					{
						FrameRect(new Rect(hDraw.x - 8f, hDraw.y - 8f, 16f, 16f), arrowCol, 1.5f);
					}
					GUI.color = oldGui;
				}
			}
			GUIStyle st = new GUIStyle(GUI.skin.label);
			st.fontSize = 9;
			st.fontStyle = (FontStyle)1;
			st.normal.textColor = new Color(1f, 0.75f, 0.3f, 1f);
			string ldgText = wp.Label + " LDG " + wp.GlideAngleDeg.ToString("F1") + "deg  " + UnitSystem.FormatDistance(wp.GlideLengthM);
			float ldgW = Mathf.Min(200f, st.CalcSize(new GUIContent(ldgText)).x + 4f);
			float ldgX = Mathf.Clamp(a.x + 4f, _rect.x + 2f, Mathf.Max(_rect.x + 2f, _rect.xMax - ldgW - 2f));
			float ldgY = Mathf.Clamp(a.y - 16f, _rect.y + 2f, Mathf.Max(_rect.y + 2f, _rect.yMax - 18f));
			GUI.Label(new Rect(ldgX, ldgY, ldgW, 18f), ldgText, st);
		}
	}

	private void DrawMapLine(Vector2 a, Vector2 b, Color c, float w)
	{
		DrawSolidLine(a, b, c, w);
	}

	/// <summary>
	/// 航线夹心渲染：黑边、外晕、实色芯分三层整条画完，
	/// 避免后一段的黑边盖住前一段的芯，也保证缩放时三层始终对齐。
	/// </summary>
	private void DrawPath(List<Vector2> pts, Color c, float w)
	{
		if (pts == null || pts.Count < 2)
		{
			return;
		}
		DrawPathPass(pts, new Color(0f, 0f, 0f, 0.85f), w + 2f);
		DrawPathPass(pts, new Color(c.r, c.g, c.b, c.a * 0.35f), w + 1f);
		DrawPathPass(pts, c, w);
	}

	private void DrawPathPass(List<Vector2> pts, Color c, float w)
	{
		for (int i = 0; i < pts.Count - 1; i++)
		{
			DrawSolidLine(pts[i], pts[i + 1], c, w);
		}
		// 转角补圆，消除折线接缝（各层同样处理，所以始终对齐）。
		float r = w * 0.5f;
		Rect clip = new Rect(_rect.x + 1f, _rect.y + 1f, _rect.width - 2f, _rect.height - 2f);
		for (int i = 1; i < pts.Count - 1; i++)
		{
			if (!clip.Contains(pts[i]))
			{
				continue;
			}
			Color old = GUI.color;
			GUI.color = c;
			GUI.DrawTexture(new Rect(pts[i].x - r, pts[i].y - r, r * 2f, r * 2f), (Texture)(object)_dotTex, (ScaleMode)0, true);
			GUI.color = old;
		}
	}

	private void DrawSolidLine(Vector2 a, Vector2 b, Color c, float w)
	{
		if (!ClipSegment(new Rect(_rect.x + 1f, _rect.y + 1f, _rect.width - 2f, _rect.height - 2f), ref a, ref b))
		{
			return;
		}
		Vector2 d = b - a;
		float len = d.magnitude;
		if (len < 0.01f)
		{
			return;
		}
		float ext = w * 0.5f;
		Matrix4x4 matrix = GUI.matrix;
		Color old = GUI.color;
		GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * 57.29578f, a);
		GUI.color = c;
		GUI.DrawTexture(new Rect(a.x - ext, a.y - w * 0.5f, len + ext * 2f, w), (Texture)(object)Texture2D.whiteTexture);
		GUI.matrix = matrix;
		GUI.color = old;
	}

	private static bool ClipSegment(Rect r, ref Vector2 a, ref Vector2 b)
	{
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		float t = 0f;
		float t2 = 1f;
		float num = b.x - a.x;
		float num2 = b.y - a.y;
		if (!ClipEdge(0f - num, a.x - r.x, ref t, ref t2))
		{
			return false;
		}
		if (!ClipEdge(num, r.xMax - a.x, ref t, ref t2))
		{
			return false;
		}
		if (!ClipEdge(0f - num2, a.y - r.y, ref t, ref t2))
		{
			return false;
		}
		if (!ClipEdge(num2, r.yMax - a.y, ref t, ref t2))
		{
			return false;
		}
		Vector2 val = a;
		if (t2 < 1f)
		{
			b = new Vector2(val.x + t2 * num, val.y + t2 * num2);
		}
		if (t > 0f)
		{
			a = new Vector2(val.x + t * num, val.y + t * num2);
		}
		return true;
	}

	private static bool ClipEdge(float p, float q, ref float t0, ref float t1)
	{
		if (Mathf.Abs(p) < 1E-06f)
		{
			return q >= 0f;
		}
		float num = q / p;
		if (p < 0f)
		{
			if (num > t1)
			{
				return false;
			}
			if (num > t0)
			{
				t0 = num;
			}
		}
		else
		{
			if (num < t0)
			{
				return false;
			}
			if (num < t1)
			{
				t1 = num;
			}
		}
		return true;
	}

	private Rect CloseButtonRect()
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		return new Rect(_rect.xMax - 20f, _rect.y + 2f, 18f, 18f);
	}

	private void DrawCloseButton(Rect rect)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		Rect val = CloseButtonRect();
		FillRect(val, new Color(0.42f, 0.14f, 0.14f, 0.95f));
		FrameRect(val, new Color(0.78f, 0.32f, 0.32f, 1f), 1f);
		GUI.Label(val, "x", _mcpBtn);
	}

	private void DrawIcons(List<MinimapEntry> entries, Color color, float baseSize, Vector3 center, float range, float heading, Texture2D tex)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Expected Obj, but got Unknown
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Expected Obj, but got Unknown
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Expected Obj, but got Unknown
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0195: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Expected Obj, but got Unknown
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0207: Unknown result type (might be due to invalid IL or missing references)
		if (entries == null || entries.Count == 0 || (Object)tex == (Object)null)
		{
			return;
		}
		float num = baseSize * Plugin.CfgIconScale.Value;
		Color color2 = GUI.color;
		if (_labelStyle == null)
		{
			_labelStyle = new GUIStyle(GUI.skin.label)
			{
				fontSize = 10
			};
			_labelStyle.normal.textColor = Color.white;
		}
		foreach (MinimapEntry entry in entries)
		{
			if (entry == null)
			{
				continue;
			}
			Vector3 val = (((Object)entry.Transform != (Object)null) ? entry.Transform.position : entry.WorldPos);
			Vector3 val2 = val - center;
			if (val2.sqrMagnitude > range * range * 4f)
			{
				continue;
			}
			Vector2 val3 = WorldToMap(val, center, range, heading);
			float num2 = _rect.x + _rect.width * 0.5f + val3.x;
			float num3 = _rect.y + _rect.height * 0.5f + val3.y;
			if (!(num2 < _rect.x) && !(num2 > _rect.xMax) && !(num3 < _rect.y) && !(num3 > _rect.yMax))
			{
				GUI.color = new Color(0f, 0f, 0f, 0.45f);
				GUI.DrawTexture(new Rect(num2 - num * 0.5f - 2f, num3 - num * 0.5f - 2f, num + 4f, num + 4f), (Texture)tex);
				GUI.color = color;
				GUI.DrawTexture(new Rect(num2 - num * 0.5f, num3 - num * 0.5f, num, num), (Texture)tex);
				GUI.color = color2;
				if (Plugin.CfgShowLabels.Value && !string.IsNullOrEmpty(entry.Label))
				{
					string text = ((entry.Label.Length > 20) ? entry.Label.Substring(0, 20) : entry.Label);
					GUI.Label(new Rect(num2 + num * 0.5f + 2f, num3 - 6f, 200f, 14f), text, _labelStyle);
				}
			}
		}
	}

	private Vector2 WorldToMap(Vector3 world, Vector3 center, float range, float heading)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		float num = world.x - center.x;
		float num2 = world.z - center.z;
		if (Plugin.CfgRotateWithHeading.Value && Mathf.Abs(heading) > 0.01f)
		{
			float num3 = heading * ((float)Math.PI / 180f);
			float num4 = Mathf.Cos(num3);
			float num5 = Mathf.Sin(num3);
			float num6 = num * num4 - num2 * num5;
			float num7 = num * num5 + num2 * num4;
			num = num6;
			num2 = num7;
		}
		float num8 = _rect.width / (range * 2f);
		float num9 = _rect.height / (range * 2f);
		float num10 = num * num8;
		float num11 = num2 * num9;
		if (Plugin.CfgFlipY.Value)
		{
			num11 = 0f - num11;
		}
		return new Vector2(num10, num11);
	}

	private void DrawBorder(Rect r, Color c, float t)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Expected Obj, but got Unknown
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Expected Obj, but got Unknown
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Expected Obj, but got Unknown
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Expected Obj, but got Unknown
		Color color = GUI.color;
		GUI.color = c;
		GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), (Texture)Texture2D.whiteTexture);
		GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), (Texture)Texture2D.whiteTexture);
		GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), (Texture)Texture2D.whiteTexture);
		GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), (Texture)Texture2D.whiteTexture);
		GUI.color = color;
	}

	private void InitMcp()
	{
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Expected Obj, but got Unknown
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Expected Obj, but got Unknown
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Expected Obj, but got Unknown
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Expected Obj, but got Unknown
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0168: Expected Obj, but got Unknown
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0212: Unknown result type (might be due to invalid IL or missing references)
		//IL_0227: Unknown result type (might be due to invalid IL or missing references)
		//IL_0231: Expected Obj, but got Unknown
		//IL_0269: Unknown result type (might be due to invalid IL or missing references)
		//IL_0273: Expected Obj, but got Unknown
		//IL_02c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_0301: Unknown result type (might be due to invalid IL or missing references)
		//IL_0312: Unknown result type (might be due to invalid IL or missing references)
		//IL_031c: Expected Obj, but got Unknown
		//IL_0330: Unknown result type (might be due to invalid IL or missing references)
		//IL_033a: Expected Obj, but got Unknown
		//IL_034e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0358: Expected Obj, but got Unknown
		//IL_036c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0376: Expected Obj, but got Unknown
		//IL_038d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0397: Expected Obj, but got Unknown
		//IL_03bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_03cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d6: Expected Obj, but got Unknown
		//IL_03e1: Unknown result type (might be due to invalid IL or missing references)
		if (!_mcpReady)
		{
			_mcpReady = true;
			Font val = null;
			try
			{
				val = Font.CreateDynamicFontFromOSFont(new string[3] { "Consolas", "Courier New", "Lucida Console" }, 20);
			}
			catch
			{
				val = null;
			}
			_mcpTitle = new GUIStyle(GUI.skin.label);
			_mcpTitle.fontSize = 12;
			_mcpTitle.fontStyle = (FontStyle)1;
			_mcpTitle.normal.textColor = ColText;
			_mcpLabel = new GUIStyle(GUI.skin.label);
			_mcpLabel.fontSize = 11;
			_mcpLabel.normal.textColor = ColDim;
			_mcpStatus = new GUIStyle(GUI.skin.label);
			if ((Object)(object)val != (Object)null)
			{
				_mcpStatus.font = val;
			}
			_mcpStatus.fontSize = 11;
			_mcpStatus.normal.textColor = ColDim;
			_mcpDisplay = new GUIStyle(GUI.skin.textField);
			if ((Object)(object)val != (Object)null)
			{
				_mcpDisplay.font = val;
			}
			_mcpDisplay.fontSize = 22;
			_mcpDisplay.fontStyle = (FontStyle)1;
			_mcpDisplay.alignment = (TextAnchor)5;
			_mcpDisplay.padding = new RectOffset(6, 8, 2, 2);
			_mcpDisplay.clipping = (TextClipping)1;
			_mcpDisplay.fixedHeight = 0f;
			_mcpDisplay.normal.background = null;
			_mcpDisplay.focused.background = null;
			_mcpDisplay.hover.background = null;
			_mcpDisplay.active.background = null;
			_mcpDisplay.normal.textColor = ColAmber;
			_mcpDisplay.focused.textColor = ColAmber;
			_mcpDisplay.hover.textColor = ColAmber;
			_mcpDisplay.active.textColor = ColAmber;
			_mcpInput = new GUIStyle(GUI.skin.textField);
			if ((Object)(object)val != (Object)null)
			{
				_mcpInput.font = val;
			}
			_mcpInput.fontSize = 12;
			_mcpInput.alignment = (TextAnchor)3;
			_mcpInput.padding = new RectOffset(5, 5, 2, 2);
			_mcpInput.normal.background = null;
			_mcpInput.focused.background = null;
			_mcpInput.hover.background = null;
			_mcpInput.active.background = null;
			_mcpInput.normal.textColor = ColAmber;
			_mcpInput.focused.textColor = ColAmber;
			_mcpInput.hover.textColor = ColAmber;
			_mcpInput.active.textColor = ColAmber;
			_mcpCellLabel = new GUIStyle(_mcpLabel);
			_mcpCellLabel.fontSize = 9;
			_mcpCellValue = new GUIStyle(_mcpStatus);
			_mcpCellValue.fontSize = 11;
			_mcpHint = new GUIStyle(_mcpLabel);
			_mcpHint.fontSize = 9;
			_mcpHintC = new GUIStyle(_mcpHint);
			_mcpHintC.alignment = (TextAnchor)4;
			_mcpStatusRight = new GUIStyle(_mcpStatus);
			_mcpStatusRight.alignment = (TextAnchor)5;
			_mcpBtn = new GUIStyle(GUI.skin.label);
			_mcpBtn.fontSize = 12;
			_mcpBtn.alignment = (TextAnchor)4;
			_mcpBtn.normal.textColor = ColText;
			_mcpBtnOn = new GUIStyle(_mcpBtn);
			_mcpBtnOn.normal.textColor = ColGreen;
		}
	}

	private static void FillRect(Rect r, Color c)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		Color color = GUI.color;
		GUI.color = c;
		GUI.DrawTexture(r, (Texture)(object)Texture2D.whiteTexture);
		GUI.color = color;
	}

	private static void FrameRect(Rect r, Color c, float t)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		FillRect(new Rect(r.x, r.y, r.width, t), c);
		FillRect(new Rect(r.x, r.yMax - t, r.width, t), c);
		FillRect(new Rect(r.x, r.y, t, r.height), c);
		FillRect(new Rect(r.xMax - t, r.y, t, r.height), c);
	}

	private bool FlatButton(Rect r, string text, bool on)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		FillRect(r, on ? ColBtnOn : ColBtn);
		FrameRect(r, on ? ColGreen : ColBezel, 1f);
		GUI.Label(r, text, on ? _mcpBtnOn : _mcpBtn);
		return GUI.Button(r, GUIContent.none, GUIStyle.none);
	}

	private bool BtnW(string text, float w, bool on = false, float h = 24f)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		Rect rect = GUILayoutUtility.GetRect(w, h, new GUILayoutOption[2]
		{
			GUILayout.Width(w),
			GUILayout.Height(h)
		});
		return FlatButton(rect, text, on);
	}

	private bool Btn(string text, bool on = false, float h = 24f)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		Rect rect = GUILayoutUtility.GetRect(0f, h, new GUILayoutOption[1] { GUILayout.ExpandWidth(true) });
		return FlatButton(rect, text, on);
	}

	private void SectionLabel(string text)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		GUILayout.Space(6f);
		Rect rect = GUILayoutUtility.GetRect(0f, 18f, new GUILayoutOption[1] { GUILayout.ExpandWidth(true) });
		FillRect(rect, ColPanelBg);
		FillRect(new Rect(rect.x, rect.y, 3f, rect.height), ColAmber);
		GUI.Label(new Rect(rect.x + 10f, rect.y, rect.width - 10f, rect.height), text, _mcpTitle);
	}

	private void McpChannel(string id, string label, string unit, ref string buf, ref bool editing, float shown, float min, float max, float step, string fmt, Action<float> apply, string tgtAct, bool isFixed, Action toFixed, Action toWpt)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_01de: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e4: Invalid comparison between Unknown and I4
		//IL_027c: Unknown result type (might be due to invalid IL or missing references)
		//IL_029d: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f2: Invalid comparison between Unknown and I4
		//IL_02c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Invalid comparison between Unknown and I4
		Rect rect = GUILayoutUtility.GetRect(0f, 66f, new GUILayoutOption[1] { GUILayout.ExpandWidth(true) });
		FillRect(rect, ColRowBg);
		float num = 7f;
		float num2 = 52f;
		GUI.Label(new Rect(rect.x + num, rect.y + 5f, rect.width - num2 - num * 3f, 18f), label + "  " + unit + "    " + tgtAct, _mcpLabel);
		Rect r = new Rect(rect.xMax - num - num2, rect.y + 4f, num2, 18f);
		if (FlatButton(r, isFixed ? "FIXED" : "WPT", isFixed))
		{
			if (isFixed)
			{
				toWpt();
			}
			else
			{
				toFixed();
			}
		}
		float num3 = 30f;
		float num4 = 5f;
		Rect r2 = new Rect(rect.x + num, rect.y + 28f, rect.width - num * 2f - (num3 + num4) * 2f, 32f);
		FillRect(r2, ColDisplay);
		FrameRect(r2, ColBezel, 1f);
		if (!(GUI.GetNameOfFocusedControl() == id) && !editing)
		{
			buf = shown.ToString(fmt);
		}
		GUI.SetNextControlName(id);
		string text = GUI.TextField(new Rect(r2.x + 2f, r2.y + 1f, r2.width - 4f, r2.height - 2f), buf, _mcpDisplay);
		if (GUI.GetNameOfFocusedControl() == id)
		{
			buf = text;
			editing = true;
			if ((int)Event.current.type == 4 && ((int)Event.current.keyCode == 13 || (int)Event.current.keyCode == 271))
			{
				if (float.TryParse(buf, out var result))
				{
					apply(Mathf.Clamp(result, min, max));
				}
				editing = false;
				GUI.FocusControl((string)null);
				Event.current.Use();
			}
		}
		else if (editing)
		{
			if (float.TryParse(buf, out var result2))
			{
				apply(Mathf.Clamp(result2, min, max));
			}
			editing = false;
		}
		Rect r3 = new Rect(r2.xMax + num4, r2.y, num3, r2.height);
		Rect r4 = new Rect(r3.xMax + num4, r2.y, num3, r2.height);
		if (FlatButton(r3, "-", on: false))
		{
			apply(Mathf.Clamp(shown - step, min, max));
		}
		if (FlatButton(r4, "+", on: false))
		{
			apply(Mathf.Clamp(shown + step, min, max));
		}
	}

	private void McpBar(string label, ConfigEntry<float> cfg, float min, float max, string fmt)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_0161: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_019e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d9: Unknown result type (might be due to invalid IL or missing references)
		Rect rect = GUILayoutUtility.GetRect(0f, 34f, new GUILayoutOption[1] { GUILayout.ExpandWidth(true) });
		FillRect(rect, ColRowBg);
		float num = 7f;
		GUI.Label(new Rect(rect.x + num, rect.y + 2f, rect.width * 0.6f, 16f), label, _mcpLabel);
		GUI.Label(new Rect(rect.x + rect.width * 0.6f, rect.y + 2f, rect.width * 0.4f - num, 16f), cfg.Value.ToString(fmt), _mcpStatusRight);
		Rect r = new Rect(rect.x + num, rect.y + 19f, rect.width - num * 2f, 9f);
		FillRect(r, ColDisplay);
		FrameRect(r, ColBezel, 1f);
		int num2 = 24;
		float num3 = Mathf.InverseLerp(min, max, cfg.Value);
		float num4 = (r.width - 2f) / (float)num2;
		for (int i = 0; i < num2; i++)
		{
			Color c = (Color)((((float)i + 0.5f) / (float)num2 <= num3) ? ColGreen : new Color(0.18f, 0.2f, 0.22f, 1f));
			FillRect(new Rect(r.x + 1f + (float)i * num4, r.y + 1f, num4 - 1f, r.height - 2f), c);
		}
		if ((int)Event.current.type == 0 && r.Contains(Event.current.mousePosition))
		{
			float num5 = Mathf.Clamp01((Event.current.mousePosition.x - r.x) / r.width);
			cfg.Value = Mathf.Lerp(min, max, num5);
			Event.current.Use();
		}
	}

	private void DrawTargetControls(MinimapRenderer r, Vector2 origin)
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0184: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0239: Unknown result type (might be due to invalid IL or missing references)
		//IL_029d: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0348: Unknown result type (might be due to invalid IL or missing references)
		//IL_037f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0383: Unknown result type (might be due to invalid IL or missing references)
		//IL_038a: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_039c: Unknown result type (might be due to invalid IL or missing references)
		//IL_040e: Unknown result type (might be due to invalid IL or missing references)
		//IL_04fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ff: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)r == (Object)null))
		{
			InitMcp();
			GUILayout.Space(6f);
			Rect rect = GUILayoutUtility.GetRect(0f, 216f, new GUILayoutOption[1] { GUILayout.ExpandWidth(true) });
			float num = 4f;
			float num2 = (rect.width - num * 2f) / 3f;
			float num3 = (rect.height - num * 2f) / 3f;
			string value = ((Plugin.CfgFixedAlt.Value / 0.3048f >= 22000f) ? ("M" + Plugin.MachTarget.ToString("F2")) : ((Plugin.CfgFixedIAS.Value * 1.943844f).ToString("F0") + " KT"));
			DrawMcpCell(new Rect(rect.x, rect.y, num2, num3), "AP", Plugin.NavEnabled ? "ENGAGED" : "OFF", Plugin.NavEnabled, Plugin.NavEnabled);
			DrawMcpCell(new Rect(rect.x + num2 + num, rect.y, num2, num3), "ALT", (Plugin.CfgFixedAlt.Value / 0.3048f).ToString("F0") + " FT", Plugin.ArmedAlt, Plugin.NavEnabled && Plugin.ArmedAlt);
			DrawMcpCell(new Rect(rect.x + (num2 + num) * 2f, rect.y, num2, num3), "VS", ((Plugin.CfgFixedVS.Value > 0.5f) ? "+" : string.Empty) + Plugin.CfgFixedVS.Value.ToString("F0") + " FPM", Plugin.ArmedVs, Plugin.NavEnabled && Plugin.ArmedVs);
			DrawMcpCell(new Rect(rect.x, rect.y + num3 + num, num2, num3), "SPD", value, Plugin.ArmedSpd, Plugin.NavEnabled && Plugin.ArmedSpd);
			DrawMcpCell(new Rect(rect.x + num2 + num, rect.y + num3 + num, num2, num3), "HDG", Plugin.CfgFixedHD.Value.ToString("000") + "°", Plugin.ArmedHdg, Plugin.NavEnabled && Plugin.ArmedHdg);
			DrawMcpCell(new Rect(rect.x + (num2 + num) * 2f, rect.y + num3 + num, num2, num3), "LOW", Plugin.CfgApLowManeuver.Value ? "ON" : "OFF", Plugin.CfgApLowManeuver.Value, Plugin.CfgApLowManeuver.Value);
			DrawMcpCell(new Rect(rect.x, rect.y + (num3 + num) * 2f, num2, num3), "LNAV", Plugin.ArmedLnav ? "ON" : "OFF", Plugin.ArmedLnav, Plugin.NavEnabled && Plugin.ArmedLnav);
			DrawMcpCell(new Rect(rect.x + num2 + num, rect.y + (num3 + num) * 2f, num2, num3), "VNAV", Plugin.ArmedVnav ? "ON" : "OFF", Plugin.ArmedVnav, Plugin.NavEnabled && Plugin.ArmedVnav);
			UpdateQuickInput(rect, num2, num3, num, origin);
			HandleMcpPointer(rect, num2, num3, num);
			if (_mcpSelectorOpen)
			{
				DrawMcpSelector(rect, num2, num3, num);
			}
			GUILayout.Space(4f);
			GUI.Label(GUILayoutUtility.GetRect(0f, 16f, new GUILayoutOption[1] { GUILayout.ExpandWidth(true) }), "RIGHT-CLICK VALUE = DIRECT ENTRY", _mcpHint);
			MinimapRenderer renderer = Plugin.Renderer;
			if ((Object)(object)renderer != (Object)null && Plugin.NavEnabled)
			{
				GUI.Label(GUILayoutUtility.GetRect(0f, 14f, new GUILayoutOption[1] { GUILayout.ExpandWidth(true) }), $"ALT {renderer.DebugCurrentAlt / 0.3048f:F0} / TGT {renderer.DebugTargetAlt / 0.3048f:F0} / ERR {renderer.DebugAltErrM / 0.3048f:+0;-0;0} FT", _mcpHint);
			}
			GUILayout.Space(5f);
			if (Btn("HDG→YAW " + (Plugin.HdgYawCoupling ? "ON" : "OFF"), Plugin.HdgYawCoupling))
			{
				Plugin.HdgYawCoupling = !Plugin.HdgYawCoupling;
				Plugin.SyncControlOverrides();
			}
			GUILayout.Space(5f);
			if (Btn("PLACE ON MAP", Plugin.PlacementMode))
			{
				Plugin.PlacementMode = !Plugin.PlacementMode;
			}
			GUILayout.Space(5f);
			FillRect(GUILayoutUtility.GetRect(0f, 1f, new GUILayoutOption[1] { GUILayout.ExpandWidth(true) }), ColBezel);
		}
	}

	private void DrawMcpCell(Rect rect, string label, string value, bool armed, bool active)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		FillRect(rect, ColBtn);
		FrameRect(rect, armed ? ColAmber : ColBezel, 1f);
		_mcpCellLabel.normal.textColor = (armed ? ColAmber : ColDim);
		GUI.Label(new Rect(rect.x + 6f, rect.y + 3f, rect.width - 12f, 15f), label, _mcpCellLabel);
		_mcpCellValue.normal.textColor = (active ? ColGreen : ColText);
		GUI.Label(new Rect(rect.x + 6f, rect.yMax - 20f, rect.width - 12f, 18f), value, _mcpCellValue);
	}

	private static bool IsQuickInputMode(string mode)
	{
		switch (mode)
		{
		default:
			return mode == "HDG";
		case "ALT":
		case "VS":
		case "SPD":
			return true;
		}
	}

	private string QuickInputValue(string mode)
	{
		switch (mode)
		{
		case "ALT":
			return (Plugin.CfgFixedAlt.Value / 0.3048f).ToString("F0");
		case "VS":
			return Plugin.CfgFixedVS.Value.ToString("F0");
		case "SPD":
			if (!(Plugin.CfgFixedAlt.Value / 0.3048f >= 22000f))
			{
				return (Plugin.CfgFixedIAS.Value * 1.943844f).ToString("F0");
			}
			return Plugin.MachTarget.ToString("F2");
		case "HDG":
			return Plugin.CfgFixedHD.Value.ToString("F0");
		default:
			return string.Empty;
		}
	}

	private void OpenQuickInput(string mode, Rect cell, Vector2 origin)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		_quickInputMode = mode;
		_quickInputText = QuickInputValue(mode);
		_quickInputFocusPending = true;
		_quickInputCellRect = new Rect(origin.x + cell.x, origin.y + cell.y, cell.width, cell.height);
		float num = _quickInputCellRect.xMax + 6f;
		float num2 = _quickInputCellRect.y + (_quickInputCellRect.height - 24f) * 0.5f;
		if (num + 104f > (float)Screen.width - 4f)
		{
			num = Mathf.Max(4f, _quickInputCellRect.x - 104f - 6f);
		}
		_quickInputRect = new Rect(num, num2, 104f, 24f);
		_quickKeepRect = Rect.MinMaxRect(Mathf.Min(_quickInputCellRect.xMin, _quickInputRect.xMin) - 4f, Mathf.Min(_quickInputCellRect.yMin, _quickInputRect.yMin) - 4f, Mathf.Max(_quickInputCellRect.xMax, _quickInputRect.xMax) + 4f, Mathf.Max(_quickInputCellRect.yMax, _quickInputRect.yMax) + 4f);
		Plugin.QuickInputActive = true;
	}

	private void CloseQuickInput(bool apply)
	{
		if (_quickInputMode == null)
		{
			Plugin.QuickInputActive = false;
			return;
		}
		if (apply)
		{
			CommitQuickInput(_quickInputMode, _quickInputText);
		}
		_quickInputMode = null;
		_quickInputText = string.Empty;
		_quickInputFocusPending = false;
		Plugin.QuickInputActive = false;
		GUI.FocusControl((string)null);
	}

	private void CommitQuickInput(string mode, string text)
	{
		if (!float.TryParse(text.Trim(), out var result))
		{
			return;
		}
		switch (mode)
		{
		case "ALT":
			Plugin.CfgAltMode.Value = "FIXED";
			Plugin.CfgFixedAlt.Value = Mathf.Clamp(result, 400f, 44000f) * 0.3048f;
			Plugin.ArmedAlt = true;
			Plugin.ArmedVnav = false;
			break;
		case "VS":
			Plugin.CfgAltMode.Value = "FIXED";
			Plugin.CfgFixedVS.Value = Mathf.Clamp(result, -6000f, 6000f);
			Plugin.ArmedVs = true;
			Plugin.VsCaptured = false;
			Plugin.ArmedVnav = false;
			break;
		case "SPD":
			Plugin.CfgIasMode.Value = "FIXED";
			Plugin.ArmedSpd = true;
			if (Plugin.CfgFixedAlt.Value / 0.3048f >= 22000f)
			{
				Plugin.SetMachTarget(Mathf.Clamp(result, 0.35f, 0.92f));
			}
			else
			{
				Plugin.CfgFixedIAS.Value = Mathf.Clamp(result, 130f, 340f) / 1.943844f;
			}
			break;
		case "HDG":
			Plugin.CfgHdMode.Value = "FIXED";
			Plugin.CfgFixedHD.Value = Mathf.Clamp(result, 0f, 360f);
			Plugin.ArmedHdg = true;
			Plugin.ArmedLnav = false;
			break;
		}
		Plugin.SyncControlOverrides();
	}

	private void UpdateQuickInput(Rect grid, float cw, float ch, float gap, Vector2 origin)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Invalid comparison between Unknown and I4
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		Event current = Event.current;
		if (current == null)
		{
			return;
		}
		Vector2 mousePosition = current.mousePosition;
		Vector2 val = origin + mousePosition;
		_quickMouseOverInput = _quickInputMode != null && _quickInputRect.Contains(val);
		if (_quickInputMode != null && !_quickKeepRect.Contains(val))
		{
			CloseQuickInput(apply: true);
		}
		if (_quickInputMode == null && _mcpPressMode == null && !_mcpSelectorOpen && ((int)current.type == 0 || (int)current.type == 16) && current.button == 1)
		{
			_mcpPressMode = null;
			_mcpSelectorOpen = false;
			string mode = McpModeAt(mousePosition, grid, cw, ch, gap);
			if (IsQuickInputMode(mode))
			{
				OpenQuickInput(mode, ModeRect(mode, grid, cw, ch, gap), origin);
				current.Use();
			}
		}
	}

	private void DrawQuickInputOverlay()
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Invalid comparison between Unknown and I4
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Invalid comparison between Unknown and I4
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Invalid comparison between Unknown and I4
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Invalid comparison between Unknown and I4
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Invalid comparison between Unknown and I4
		if (_quickInputMode != null)
		{
			FillRect(_quickInputRect, ColDisplay);
			FrameRect(_quickInputRect, ColAmber, 1.5f);
			Event current = Event.current;
			bool num = current != null && (int)current.type == 4 && ((int)current.keyCode == 13 || (int)current.keyCode == 271);
			bool flag = current != null && (int)current.type == 4 && (int)current.keyCode == 27;
			GUI.SetNextControlName("SP2QuickInput");
			string quickInputText = GUI.TextField(new Rect(_quickInputRect.x + 3f, _quickInputRect.y + 2f, _quickInputRect.width - 6f, _quickInputRect.height - 4f), _quickInputText, 32, _mcpInput);
			if (_quickInputFocusPending)
			{
				GUI.FocusControl("SP2QuickInput");
				_quickInputFocusPending = false;
			}
			if (GUI.GetNameOfFocusedControl() == "SP2QuickInput")
			{
				_quickInputText = quickInputText;
			}
			if (num)
			{
				CommitQuickInput(_quickInputMode, _quickInputText);
				CloseQuickInput(apply: false);
				current.Use();
			}
			else if (flag)
			{
				CloseQuickInput(apply: false);
				current.Use();
			}
		}
	}

	private static Rect ModeRect(string mode, Rect grid, float cw, float ch, float gap)
	{
		//IL_0209: Unknown result type (might be due to invalid IL or missing references)
		//IL_020e: Unknown result type (might be due to invalid IL or missing references)
		//IL_020f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		return mode switch
		{
			"ALT" => new Rect(grid.x + cw + gap, grid.y, cw, ch), 
			"VS" => new Rect(grid.x + (cw + gap) * 2f, grid.y, cw, ch), 
			"SPD" => new Rect(grid.x, grid.y + ch + gap, cw, ch), 
			"HDG" => new Rect(grid.x + cw + gap, grid.y + ch + gap, cw, ch), 
			"LOW" => new Rect(grid.x + (cw + gap) * 2f, grid.y + ch + gap, cw, ch), 
			"LNAV" => new Rect(grid.x, grid.y + (ch + gap) * 2f, cw, ch), 
			"VNAV" => new Rect(grid.x + cw + gap, grid.y + (ch + gap) * 2f, cw, ch), 
			_ => new Rect(grid.x, grid.y, cw, ch), 
		};
	}

	private static string McpModeAt(Vector2 mp, Rect grid, float cw, float ch, float gap)
	{
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		for (int i = 0; i < 8; i++)
		{
			string text = i switch
			{
				0 => "AP", 
				1 => "ALT", 
				2 => "VS", 
				3 => "SPD", 
				4 => "HDG", 
				5 => "LOW", 
				6 => "LNAV", 
				_ => "VNAV", 
			};
			Rect val = ModeRect(text, grid, cw, ch, gap);
			if (val.Contains(mp))
			{
				return text;
			}
		}
		return null;
	}

	private static (string Label, float Step)[] McpSteps(string mode)
	{
		bool flag = Plugin.CfgFixedAlt.Value / 0.3048f >= 22000f;
		switch (mode)
		{
		case "ALT":
			return new (string, float)[7]
			{
				("+1000", 1000f),
				("+100", 100f),
				("+50", 50f),
				("+0", 0f),
				("-50", -50f),
				("-100", -100f),
				("-1000", -1000f)
			};
		case "VS":
			return new (string, float)[5]
			{
				("+500", 500f),
				("+100", 100f),
				("+0", 0f),
				("-100", -100f),
				("-500", -500f)
			};
		case "SPD":
			if (flag)
			{
				return new (string, float)[7]
				{
					("+0.10", 0.1f),
					("+0.05", 0.05f),
					("+0.01", 0.01f),
					("+0", 0f),
					("-0.01", -0.01f),
					("-0.05", -0.05f),
					("-0.10", -0.1f)
				};
			}
			return new (string, float)[5]
			{
				("+20", 20f),
				("+5", 5f),
				("+0", 0f),
				("-5", -5f),
				("-20", -20f)
			};
		case "HDG":
			return new (string, float)[5]
			{
				("+5", 5f),
				("+1", 1f),
				("+0", 0f),
				("-1", -1f),
				("-5", -5f)
			};
		default:
			return new (string, float)[0];
		}
	}

	private void HandleMcpPointer(Rect grid, float cw, float ch, float gap)
	{
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_018d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Invalid comparison between Unknown and I4
		//IL_01fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0200: Invalid comparison between Unknown and I4
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		Event current = Event.current;
		if (current == null || (_quickInputMode != null && _quickMouseOverInput))
		{
			return;
		}
		if (_mcpPressMode != null && !_mcpSelectorOpen && _mcpPressMode != "AP" && _mcpPressMode != "LOW" && _mcpPressMode != "LNAV" && _mcpPressMode != "VNAV" && Time.unscaledTime - _mcpPressTime >= 0.5f)
		{
			_mcpSelectorOpen = true;
			_mcpSelectorMode = _mcpPressMode;
			_mcpStepIndex = McpSteps(_mcpSelectorMode).Length / 2;
			_mcpNextRepeat = Time.unscaledTime + 0.4f;
		}
		if (_mcpSelectorOpen && Time.unscaledTime >= _mcpNextRepeat)
		{
			(string, float)[] array = McpSteps(_mcpSelectorMode);
			if (array.Length != 0)
			{
				ApplyMcpStep(_mcpSelectorMode, array[Mathf.Clamp(_mcpStepIndex, 0, array.Length - 1)].Item2);
			}
			_mcpNextRepeat = Time.unscaledTime + 0.4f;
		}
		Vector2 mousePosition = current.mousePosition;
		if ((int)current.type == 0 && current.button == 0 && grid.Contains(mousePosition))
		{
			string text = McpModeAt(mousePosition, grid, cw, ch, gap);
			if (text != null)
			{
				_mcpPressMode = text;
				_mcpPressPos = mousePosition;
				_mcpPressTime = Time.unscaledTime;
				_mcpSelectorOpen = false;
				_mcpSelectorMode = null;
				_mcpStepIndex = 0;
				current.Use();
			}
		}
		else if ((int)current.type == 3 && _mcpPressMode != null && _mcpSelectorOpen)
		{
			(string, float)[] array2 = McpSteps(_mcpSelectorMode);
			int num = array2.Length / 2 + Mathf.RoundToInt((mousePosition.y - _mcpPressPos.y) / 18f);
			_mcpStepIndex = Mathf.Clamp(num, 0, Mathf.Max(0, array2.Length - 1));
			current.Use();
		}
		else if ((int)current.type == 1 && current.button == 0 && _mcpPressMode != null)
		{
			if (_mcpSelectorOpen)
			{
				_mcpSelectorOpen = false;
				_mcpSelectorMode = null;
			}
			else if (_mcpPressMode == "AP")
			{
				Plugin.ToggleAutopilot();
			}
			else
			{
				ToggleMcpMode(_mcpPressMode);
			}
			_mcpPressMode = null;
			current.Use();
		}
	}

	private void DrawMcpSelector(Rect grid, float cw, float ch, float gap)
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		(string, float)[] array = McpSteps(_mcpSelectorMode);
		if (array.Length != 0)
		{
			Rect val = ModeRect(_mcpSelectorMode, grid, cw, ch, gap);
			float num = 18f;
			float num2 = 54f;
			float num3 = val.xMax - num2;
			float num4 = Mathf.Clamp(_mcpPressPos.y - (float)array.Length * num * 0.5f, grid.y, grid.yMax - (float)array.Length * num);
			for (int i = 0; i < array.Length; i++)
			{
				Rect val2 = new Rect(num3, num4 + (float)i * num, num2, num - 1f);
				bool flag = i == _mcpStepIndex;
				FillRect(val2, flag ? ColAmber : ColDisplay);
				FrameRect(val2, ColAmber, 1f);
				GUI.Label(val2, array[i].Item1, flag ? _mcpBtnOn : _mcpStatus);
			}
		}
	}

	private void ApplyMcpStep(string mode, float step)
	{
		if (Mathf.Abs(step) < 0.0001f)
		{
			return;
		}
		switch (mode)
		{
		case "ALT":
		{
			float num = Plugin.CfgFixedAlt.Value / 0.3048f;
			Plugin.CfgAltMode.Value = "FIXED";
			Plugin.CfgFixedAlt.Value = Mathf.Clamp((num + step) * 0.3048f, 0f, 20000f);
			Plugin.ArmedAlt = true;
			Plugin.ArmedVnav = false;
			break;
		}
		case "VS":
			Plugin.CfgAltMode.Value = "FIXED";
			Plugin.CfgFixedVS.Value = Mathf.Clamp(Plugin.CfgFixedVS.Value + step, -6000f, 6000f);
			Plugin.ArmedVs = true;
			Plugin.ArmedVnav = false;
			break;
		case "SPD":
			Plugin.CfgIasMode.Value = "FIXED";
			Plugin.ArmedSpd = true;
			if (Plugin.CfgFixedAlt.Value / 0.3048f >= 22000f)
			{
				Plugin.SetMachTarget(Plugin.MachTarget + step);
			}
			else
			{
				Plugin.CfgFixedIAS.Value = Mathf.Clamp(Plugin.CfgFixedIAS.Value + step / 1.943844f, 10f, 400f);
			}
			break;
		case "HDG":
			Plugin.CfgHdMode.Value = "FIXED";
			Plugin.CfgFixedHD.Value = (Plugin.CfgFixedHD.Value + step + 360f) % 360f;
			Plugin.ArmedHdg = true;
			Plugin.ArmedLnav = false;
			break;
		}
		Plugin.SyncControlOverrides();
	}

	private static void ToggleMcpMode(string mode)
	{
		//IL_0199: Unknown result type (might be due to invalid IL or missing references)
		switch (mode)
		{
		case "ALT":
			Plugin.ArmedAlt = !Plugin.ArmedAlt;
			if (Plugin.ArmedAlt)
			{
				Plugin.CfgAltMode.Value = "FIXED";
			}
			else
			{
				Plugin.ArmedVnav = false;
			}
			break;
		case "VS":
			Plugin.ArmedVs = !Plugin.ArmedVs;
			Plugin.VsCaptured = false;
			if (!Plugin.ArmedVs)
			{
				break;
			}
			Plugin.ArmedVnav = false;
			Plugin.CfgAltMode.Value = "FIXED";
			if (Plugin.ArmedAlt && Mathf.Abs(Plugin.CfgFixedVS.Value) < 10f)
			{
				MinimapRenderer renderer = Plugin.Renderer;
				float num = 0f;
				if ((Object)(object)renderer != (Object)null)
				{
					num = renderer.GetAircraftPosition().y - renderer.GetFloatingOriginSeaLevelOrZero();
				}
				Plugin.CfgFixedVS.Value = ((Plugin.CfgFixedAlt.Value >= num) ? 500f : (-500f));
			}
			break;
		case "SPD":
			Plugin.ArmedSpd = !Plugin.ArmedSpd;
			Plugin.CfgIasMode.Value = "FIXED";
			break;
		case "HDG":
			Plugin.ArmedHdg = !Plugin.ArmedHdg;
			if (Plugin.ArmedHdg)
			{
				Plugin.CfgHdMode.Value = "FIXED";
			}
			else
			{
				Plugin.ArmedLnav = false;
			}
			break;
		case "LOW":
			Plugin.CfgApLowManeuver.Value = !Plugin.CfgApLowManeuver.Value;
			break;
		case "LNAV":
			Plugin.ArmedLnav = !Plugin.ArmedLnav;
			if (Plugin.ArmedLnav)
			{
				Plugin.ArmedHdg = true;
				Plugin.CfgHdMode.Value = "FIXED";
			}
			break;
		case "VNAV":
			Plugin.ArmedVnav = !Plugin.ArmedVnav;
			if (Plugin.ArmedVnav)
			{
				Plugin.ArmedVs = true;
				Plugin.ArmedAlt = true;
				Plugin.VsCaptured = false;
				Plugin.CfgAltMode.Value = "FIXED";
			}
			break;
		}
		Plugin.SyncControlOverrides();
	}

	private void DrawWaypointListContent(MinimapRenderer r)
	{
		//IL_02cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d0: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)r == (Object)null)
		{
			return;
		}
		InitMcp();
		GUILayout.Space(6f);
		GUILayout.Label("LOCAL WAYPOINTS", _mcpTitle, Array.Empty<GUILayoutOption>());
		if (r.Waypoints.Count == 0)
		{
			GUILayout.Space(4f);
			GUILayout.Label("  (no local waypoints)", _mcpLabel, Array.Empty<GUILayoutOption>());
		}
		Waypoint activeWaypoint = r.GetActiveWaypoint();
		for (int i = 0; i < r.Waypoints.Count; i++)
		{
			Waypoint waypoint = r.Waypoints[i];
			if (waypoint == null)
			{
				continue;
			}
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			GUILayout.Label(((waypoint == activeWaypoint) ? "▶ " : "   ") + waypoint.Label + (waypoint.IsLanding ? " [LDG]" : "") + "  " + UnitSystem.FormatDistance(waypoint.DistanceM), _mcpStatus, new GUILayoutOption[1] { GUILayout.ExpandWidth(true) });
			GUI.enabled = i > 0;
			if (BtnW("UP", 30f))
			{
				Waypoint value = r.Waypoints[i - 1];
				r.Waypoints[i - 1] = r.Waypoints[i];
				r.Waypoints[i] = value;
				GUI.enabled = true;
				return;
			}
			GUI.enabled = i < r.Waypoints.Count - 1;
			if (BtnW("DN", 30f))
			{
				Waypoint value2 = r.Waypoints[i + 1];
				r.Waypoints[i + 1] = r.Waypoints[i];
				r.Waypoints[i] = value2;
				GUI.enabled = true;
				return;
			}
			GUI.enabled = true;
			if (BtnW("PROPS", 52f, _propertyWaypoint == waypoint))
			{
				OpenWaypointProperties(waypoint, new Vector2(_panelRect.x + 20f, _panelRect.y + 60f));
			}
			if (BtnW(waypoint.Enabled ? "ON" : "OFF", 38f, waypoint.Enabled))
			{
				waypoint.Enabled = !waypoint.Enabled;
				if (waypoint.Enabled)
				{
					waypoint.Passed = false;
				}
			}
			if (BtnW("DEL", 34f))
			{
				r.RemoveWaypoint(waypoint);
				if (_propertyWaypoint == waypoint)
				{
					_propertyWaypoint = null;
				}
				return;
			}
			GUILayout.EndHorizontal();
		}
		if (r.Waypoints.Count > 0)
		{
			GUILayout.Space(4f);
			if (Btn("CLEAR ALL"))
			{
				r.ClearWaypoints();
			}
		}
		GUILayout.Label("NAV · " + ((r.Waypoints.Count == 0) ? "NO LOCAL WAYPOINTS" : (r.Waypoints.Count + " WAYPOINT(S)")), _mcpLabel, Array.Empty<GUILayoutOption>());
	}

	static MinimapGui()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
	}
}
