using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace SP2Minimap;

internal sealed class E6BGui
{
	public bool Open;

	public Rect WindowRect = new Rect(80f, 60f, 340f, 624f);

	private const float FrontAspect = 0.56694216f;

	private const float BackAspect = 0.43484226f;

	private Texture2D _card;

	private Texture2D _frontInner;

	private Texture2D _frontOuter;

	private Texture2D _backRing;

	private bool _assets;

	private GUIStyle _title;

	private GUIStyle _small;

	private int _side;

	private float _angle;

	private float _ringOffset;

	private int _dragPart;

	private Vector2 _dragLast;

	private float _dragStartValue;

	private float Aspect
	{
		get
		{
			if (_side != 0)
			{
				return 0.43484226f;
			}
			return 0.56694216f;
		}
	}

	private Rect Content
	{
		get
		{
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			return new Rect(WindowRect.x, WindowRect.y + 24f, WindowRect.width, Mathf.Max(1f, WindowRect.height - 24f));
		}
	}

	private void EnsureAssets()
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Expected Obj, but got Unknown
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Expected Obj, but got Unknown
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		if (!_assets)
		{
			_assets = true;
			_title = new GUIStyle(GUI.skin.label)
			{
				fontSize = 11,
				fontStyle = (FontStyle)1
			};
			_title.normal.textColor = Color.white;
			_small = new GUIStyle(GUI.skin.label)
			{
				fontSize = 9
			};
			_small.normal.textColor = new Color(0.65f, 0.72f, 0.76f);
			string path = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? ".", "E6B");
			_card = LoadEmbedded("SP2Minimap.E6B.1.png") ?? LoadPng(Path.Combine(path, "1.png"));
			_frontInner = LoadEmbedded("SP2Minimap.E6B.2.png") ?? LoadPng(Path.Combine(path, "2.png"));
			_frontOuter = LoadEmbedded("SP2Minimap.E6B.3.png") ?? LoadPng(Path.Combine(path, "3.png"));
			_backRing = LoadEmbedded("SP2Minimap.E6B.4.png") ?? LoadPng(Path.Combine(path, "4.png"));
		}
	}

	private static Texture2D LoadEmbedded(string name)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Expected Obj, but got Unknown
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Expected Obj, but got Unknown
		try
		{
			using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
			if (stream == null)
			{
				return null;
			}
			using MemoryStream memoryStream = new MemoryStream();
			stream.CopyTo(memoryStream);
			Texture2D val = new Texture2D(2, 2, (TextureFormat)4, false);
			ImageConversion.LoadImage(val, memoryStream.ToArray());
			((Texture)val).wrapMode = (TextureWrapMode)1;
			((Texture)val).filterMode = (FilterMode)1;
			return val;
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning((object)("[E6B] embedded " + name + ": " + ex.Message));
			return null;
		}
	}

	private static Texture2D LoadPng(string path)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Expected Obj, but got Unknown
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Expected Obj, but got Unknown
		try
		{
			if (!File.Exists(path))
			{
				return null;
			}
			Texture2D val = new Texture2D(2, 2, (TextureFormat)4, false);
			ImageConversion.LoadImage(val, File.ReadAllBytes(path));
			((Texture)val).wrapMode = (TextureWrapMode)1;
			((Texture)val).filterMode = (FilterMode)1;
			return val;
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning((object)("[E6B] " + path + ": " + ex.Message));
			return null;
		}
	}

	public void DrawWindow(MinimapRenderer renderer)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_0234: Unknown result type (might be due to invalid IL or missing references)
		//IL_0279: Unknown result type (might be due to invalid IL or missing references)
		//IL_0293: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02af: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_0303: Unknown result type (might be due to invalid IL or missing references)
		if (Open)
		{
			EnsureAssets();
			Rect content = Content;
			if (Mathf.Abs(content.height - content.width / Aspect) > 1f)
			{
				WindowRect.height = content.width / Aspect + 24f;
			}
			WindowRect.x = Mathf.Clamp(WindowRect.x, 0f, Mathf.Max(0f, (float)Screen.width - WindowRect.width));
			WindowRect.y = Mathf.Clamp(WindowRect.y, 0f, Mathf.Max(0f, (float)Screen.height - WindowRect.height));
			Fill(WindowRect, new Color(0.06f, 0.07f, 0.08f, 0.98f));
			Frame(WindowRect, new Color(0.2f, 0.85f, 0.75f), 2f);
			Rect val = new Rect(WindowRect.x, WindowRect.y, WindowRect.width, 24f);
			Fill(val, new Color(0.08f, 0.11f, 0.13f));
			Fill(new Rect(val.x, val.y, 3f, val.height), new Color(0.95f, 0.7f, 0.2f));
			GUI.Label(new Rect(val.x + 10f, val.y, 60f, val.height), "E6B", _title);
			if (Btn(new Rect(val.x + 62f, val.y + 3f, 56f, 18f), "FRONT", _side == 0))
			{
				SetSide(0);
			}
			if (Btn(new Rect(val.x + 120f, val.y + 3f, 56f, 18f), "BACK", _side == 1))
			{
				SetSide(1);
			}
			if (Btn(new Rect(val.xMax - 24f, val.y + 3f, 18f, 18f), "x", on: false))
			{
				Open = false;
			}
			HandleTitleDrag(val);
			HandleResize();
			content = Content;
			if (_side == 0)
			{
				DrawFront(content);
			}
			else
			{
				DrawBack(content);
			}
			Fill(new Rect(WindowRect.xMax - 14f, WindowRect.yMax - 14f, 12f, 12f), new Color(0.2f, 0.85f, 0.75f, 0.55f));
		}
	}

	private void SetSide(int side)
	{
		_side = side;
		WindowRect.height = WindowRect.width / Aspect + 24f;
	}

	private void DrawFront(Rect content)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)_frontOuter != (Object)null)
		{
			GUI.DrawTexture(content, (Texture)(object)_frontOuter, (ScaleMode)0, true);
		}
		if (!((Object)(object)_frontInner == (Object)null))
		{
			float num = content.x + content.width * 0.50728863f;
			float num2 = content.y + content.height * 0.40991735f;
			Matrix4x4 matrix = GUI.matrix;
			GUIUtility.RotateAroundPivot(_angle, new Vector2(num, num2));
			GUI.DrawTexture(content, (Texture)(object)_frontInner, (ScaleMode)0, true);
			GUI.matrix = matrix;
			HandleFrontInput(content, new Vector2(num, num2));
		}
	}

	private void DrawBack(Rect content)
	{
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)_card != (Object)null)
		{
			float num = content.width * 0.89432174f;
			GUI.DrawTexture(new Rect(content.x + (content.width - num) * 0.5f, content.y, num, content.height), (Texture)(object)_card, (ScaleMode)0, true);
		}
		if (!((Object)(object)_backRing == (Object)null))
		{
			float width = content.width;
			float num2 = width * 1.1498423f;
			float num3 = content.x + content.width * 0.5f;
			float num4 = content.y + content.height * 0.12688614f + width * 0.5f + _ringOffset * content.height * 0.22f;
			GUI.DrawTexture(new Rect(num3 - width * 0.5f, num4 - width * 0.5f, width, num2), (Texture)(object)_backRing, (ScaleMode)0, true);
			HandleBackInput(content);
		}
	}

	private void HandleTitleDrag(Rect bar)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Invalid comparison between Unknown and I4
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Invalid comparison between Unknown and I4
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		Event current = Event.current;
		if (current != null)
		{
			Vector2 mousePosition = current.mousePosition;
			if ((int)current.type == 0 && current.button == 0 && bar.Contains(mousePosition))
			{
				_dragPart = 1;
				_dragLast = mousePosition;
				current.Use();
			}
			else if ((int)current.type == 3 && _dragPart == 1)
			{
				ref Rect windowRect = ref WindowRect;
				windowRect.x += mousePosition.x - _dragLast.x;
				ref Rect windowRect2 = ref WindowRect;
				windowRect2.y += mousePosition.y - _dragLast.y;
				_dragLast = mousePosition;
				current.Use();
			}
			else if ((int)current.type == 1 && _dragPart == 1)
			{
				_dragPart = 0;
				current.Use();
			}
		}
	}

	private void HandleResize()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Invalid comparison between Unknown and I4
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Invalid comparison between Unknown and I4
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		Event current = Event.current;
		if (current != null)
		{
			Vector2 mousePosition = current.mousePosition;
			Rect val = new Rect(WindowRect.xMax - 16f, WindowRect.yMax - 16f, 16f, 16f);
			if ((int)current.type == 0 && current.button == 0 && val.Contains(mousePosition))
			{
				_dragPart = 4;
				_dragLast = mousePosition;
				current.Use();
			}
			else if ((int)current.type == 3 && _dragPart == 4)
			{
				float num = Mathf.Clamp(WindowRect.width + (mousePosition.x - _dragLast.x), 220f, 900f);
				WindowRect.width = num;
				WindowRect.height = num / Aspect + 24f;
				_dragLast = mousePosition;
				current.Use();
			}
			else if ((int)current.type == 1 && _dragPart == 4)
			{
				_dragPart = 0;
				current.Use();
			}
		}
	}

	private void HandleFrontInput(Rect content, Vector2 center)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Invalid comparison between Unknown and I4
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Invalid comparison between Unknown and I4
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Invalid comparison between Unknown and I4
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		Event current = Event.current;
		if (current != null)
		{
			Vector2 mousePosition = current.mousePosition;
			if ((int)current.type == 0 && current.button == 0 && content.Contains(mousePosition))
			{
				_dragPart = 2;
				_dragLast = mousePosition;
				_dragStartValue = _angle;
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				current.Use();
			}
			else if ((int)current.type == 3 && _dragPart == 2)
			{
				_angle = Wrap(_dragStartValue + (mousePosition.x - _dragLast.x) * 0.8f);
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				current.Use();
			}
			else if ((int)current.type == 1 && _dragPart == 2)
			{
				_dragPart = 0;
				current.Use();
			}
			else if ((int)current.type == 6 && content.Contains(mousePosition))
			{
				_angle = Wrap(_angle - current.delta.y * 3f);
				current.Use();
			}
		}
	}

	private void HandleBackInput(Rect content)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Invalid comparison between Unknown and I4
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Invalid comparison between Unknown and I4
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Invalid comparison between Unknown and I4
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		Event current = Event.current;
		if (current != null)
		{
			Vector2 mousePosition = current.mousePosition;
			if ((int)current.type == 0 && current.button == 0 && content.Contains(mousePosition))
			{
				_dragPart = 3;
				_dragLast = mousePosition;
				_dragStartValue = _ringOffset;
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				current.Use();
			}
			else if ((int)current.type == 3 && _dragPart == 3)
			{
				_ringOffset = Mathf.Clamp(_dragStartValue + (mousePosition.y - _dragLast.y) / Mathf.Max(1f, content.height) * 2.5f, -1f, 1f);
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				current.Use();
			}
			else if ((int)current.type == 1 && _dragPart == 3)
			{
				_dragPart = 0;
				current.Use();
			}
			else if ((int)current.type == 6 && content.Contains(mousePosition))
			{
				_ringOffset = Mathf.Clamp(_ringOffset + current.delta.y * 0.03f, -1f, 1f);
				current.Use();
			}
		}
	}

	private static bool Btn(Rect r, string text, bool on)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Expected Obj, but got Unknown
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		GUIStyle val = new GUIStyle(GUI.skin.button)
		{
			fontSize = 9
		};
		if (on)
		{
			val.normal.textColor = new Color(0.2f, 0.95f, 0.8f);
		}
		return GUI.Button(r, text, val);
	}

	private static void Fill(Rect r, Color c)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		Color color = GUI.color;
		GUI.color = c;
		GUI.DrawTexture(r, (Texture)(object)Texture2D.whiteTexture);
		GUI.color = color;
	}

	private static void Frame(Rect r, Color c, float t)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		Fill(new Rect(r.x, r.y, r.width, t), c);
		Fill(new Rect(r.x, r.yMax - t, r.width, t), c);
		Fill(new Rect(r.x, r.y, t, r.height), c);
		Fill(new Rect(r.xMax - t, r.y, t, r.height), c);
	}

	private static float Wrap(float d)
	{
		d %= 360f;
		if (!(d < 0f))
		{
			return d;
		}
		return d + 360f;
	}

	public E6BGui()
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
	}
}
