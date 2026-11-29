using System;
using System.Collections.Generic;
using UnityEngine;

namespace SP2Minimap;

public partial class MinimapGui : MonoBehaviour
{
	private const int VnavSlots = 8;

	private Rect _miniToolbarRect;

	private Rect _vnavRect;

	private int _vnavStartIndex;

	private bool _vnavUserScrolled;

	private int _vnavLastActiveId = int.MinValue;

	private readonly List<Waypoint> _vnavVisible = new List<Waypoint>();

	private readonly List<Rect> _vnavHitRects = new List<Rect>();

	private Waypoint _vnavDragWp;

	private bool _vnavDragSpeedOnly;

	private GUIStyle _vnavSmallStyle;

	private GUIStyle _vnavLabelStyle;

	private bool _vnavLogged;

	private void DrawVnavPanel()
	{
		if (!Plugin.CfgShowVnav.Value || !Plugin.MinimapVisible || Plugin.Minimized || Plugin.IsFullscreen)
		{
			_vnavRect = default(Rect);
			_vnavVisible.Clear();
			_vnavHitRects.Clear();
			return;
		}
		MinimapRenderer renderer = Plugin.Renderer;
		if ((Object)(object)renderer == (Object)null)
		{
			_vnavRect = default(Rect);
			_vnavVisible.Clear();
			_vnavHitRects.Clear();
			return;
		}
		if (_vnavDragWp != null && !Input.GetMouseButton(0))
		{
			FinishVnavDrag();
		}
		float height = Mathf.Clamp(Plugin.CfgVnavHeightPx.Value, 80f, 240f);
		float top = Mathf.Max(_rect.yMax + 6f, _miniToolbarRect.yMax + 6f);
		float y = top;
		if (y + height > (float)Screen.height - 4f)
		{
			y = _rect.y - height - 6f;
			if (_miniToolbarRect.height > 0f && _miniToolbarRect.yMax <= _rect.y)
			{
				y = _miniToolbarRect.y - height - 6f;
			}
			if (y < 2f)
			{
				y = 2f;
			}
		}
		_vnavRect = new Rect(_rect.x, y, _rect.width, height);
		if (!_vnavLogged)
		{
			_vnavLogged = true;
			Plugin.Log.LogInfo((object)("[VNAV] panel rect=" + _vnavRect + " total=" + renderer.Waypoints.Count + " screen=" + Screen.width + "x" + Screen.height + " show=" + Plugin.CfgShowVnav.Value));
		}
		HandleVnavInput();
		if ((int)Event.current.type != 7)
		{
			return;
		}
		DrawVnavContent(renderer);
	}

	private void DrawVnavContent(MinimapRenderer renderer)
	{
		InitVnavStyles();
		FillRect(_vnavRect, new Color(0.035f, 0.045f, 0.055f, 0.97f));
		FrameRect(_vnavRect, ColAmber, 1f);
		FillRect(new Rect(_vnavRect.x + 1f, _vnavRect.y + 1f, _vnavRect.width - 2f, 19f), new Color(0.10f, 0.12f, 0.13f, 1f));
		FillRect(new Rect(_vnavRect.x, _vnavRect.y + 20f, _vnavRect.width, 1f), ColAmber);

		int total = renderer.Waypoints.Count;
		int maxStart = Mathf.Max(0, total - VnavSlots);
		int activeIndex = renderer.Waypoints.IndexOf(renderer.GetActiveWaypoint());
		Waypoint activeWp = ((activeIndex >= 0) ? renderer.Waypoints[activeIndex] : null);
		int activeId = ((activeWp != null) ? activeWp.Id : int.MinValue);
		bool activeChanged = activeId != _vnavLastActiveId;
		bool activeOutside = activeIndex >= 0 && (activeIndex < _vnavStartIndex || activeIndex >= _vnavStartIndex + VnavSlots);
		if (activeIndex >= 0 && (activeChanged || activeOutside) && (!_vnavUserScrolled || activeChanged))
		{
			_vnavStartIndex = Mathf.Clamp(activeIndex - 2, 0, maxStart);
			_vnavUserScrolled = false;
		}
		_vnavLastActiveId = activeId;
		_vnavStartIndex = Mathf.Clamp(_vnavStartIndex, 0, maxStart);
		_vnavVisible.Clear();
		_vnavHitRects.Clear();
		for (int i = _vnavStartIndex; i < total && _vnavVisible.Count < VnavSlots; i++)
		{
			if (renderer.Waypoints[i] != null)
			{
				_vnavVisible.Add(renderer.Waypoints[i]);
			}
		}
		int shown = _vnavVisible.Count;
		GUI.Label(new Rect(_vnavRect.x + 8f, _vnavRect.y, 48f, 20f), "VNAV", _mcpTitle);
		string mode = ((Plugin.CfgVnavAxisMode.Value == "EVEN") ? "EVEN" : "DIST");
		string page = ((total <= 0) ? "0/0" : ((_vnavStartIndex + 1) + "-" + (_vnavStartIndex + shown) + "/" + total));
		GUI.Label(new Rect(_vnavRect.x + 56f, _vnavRect.y, _vnavRect.width - 62f, 20f),
			mode + "   " + page + "   " + UnitSystem.HeightUnitLabel + " / " + UnitSystem.SpeedUnitLabel, _vnavHint());
		if (total == 0)
		{
			Rect empty = new Rect(_vnavRect.x + 33f, _vnavRect.y + 25f, _vnavRect.width - 39f, _vnavRect.height - 30f);
			FillRect(empty, new Color(0.02f, 0.03f, 0.04f, 0.9f));
			FrameRect(empty, new Color(0.18f, 0.22f, 0.24f, 1f), 1f);
			GUIStyle center = new GUIStyle(_mcpHint);
			center.alignment = TextAnchor.MiddleCenter;
			GUI.Label(empty, "NO ROUTE — LOAD A ROUTE FROM WPT", center);
			return;
		}
		if (shown == 0 || _vnavRect.width < 150f)
		{
			return;
		}

		float leftPad = 33f;
		Rect plot = new Rect(_vnavRect.x + leftPad, _vnavRect.y + 25f, _vnavRect.width - leftPad - 6f, _vnavRect.height - 30f);
		if (plot.width < 40f || plot.height < 20f)
		{
			return;
		}
		FillRect(plot, new Color(0.02f, 0.03f, 0.04f, 0.9f));
		FrameRect(plot, new Color(0.18f, 0.22f, 0.24f, 1f), 1f);

		float[] xs = ComputeVnavX(plot, shown, mode == "DIST");
		List<float> alts = new List<float>();
		for (int i = 0; i < shown; i++)
		{
			alts.Add(_vnavVisible[i].Altitude);
		}
		List<Vector2> profile = BuildVnavProfile(renderer, xs, alts, shown);
		List<List<KeyValuePair<int, float>>> guides = new List<List<KeyValuePair<int, float>>>();
		float altMin = float.MaxValue;
		float altMax = float.MinValue;
		for (int i = 0; i < alts.Count; i++)
		{
			altMin = Mathf.Min(altMin, alts[i]);
			altMax = Mathf.Max(altMax, alts[i]);
		}
		for (int i = 0; i < profile.Count; i++)
		{
			altMin = Mathf.Min(altMin, profile[i].y);
			altMax = Mathf.Max(altMax, profile[i].y);
		}
		for (int i = 0; i < shown; i++)
		{
			if (!_vnavVisible[i].IsLanding)
			{
				continue;
			}
			List<KeyValuePair<int, float>> guide = BuildVnavGlideAlts(renderer, i);
			if (guide.Count > 1)
			{
				guides.Add(guide);
				for (int g = 0; g < guide.Count; g++)
				{
					altMin = Mathf.Min(altMin, guide[g].Value);
					altMax = Mathf.Max(altMax, guide[g].Value);
				}
			}
		}
		if (altMax - altMin < 200f)
		{
			float mid = (altMax + altMin) * 0.5f;
			altMin = mid - 150f;
			altMax = mid + 150f;
		}
		float pad = (altMax - altMin) * 0.12f;
		altMin -= pad;
		altMax += pad;
		float AltToY(float alt)
		{
			return plot.yMax - (alt - altMin) / Mathf.Max(1f, altMax - altMin) * plot.height;
		}

		for (int i = 0; i <= 2; i++)
		{
			float t = (float)i / 2f;
			float alt = Mathf.Lerp(altMin, altMax, t);
			float gy = AltToY(alt);
			DrawVnavLine(plot, new Vector2(plot.x, gy), new Vector2(plot.xMax, gy), new Color(0.25f, 0.3f, 0.32f, 0.55f), 1f);
			GUI.Label(new Rect(_vnavRect.x + 2f, gy - 7f, leftPad - 4f, 14f), UnitSystem.MetersToDisplay(alt).ToString("F0"), _vnavSmall());
		}

		for (int i = 0; i < profile.Count - 1; i++)
		{
			Vector2 a = new Vector2(profile[i].x, AltToY(profile[i].y));
			Vector2 b = new Vector2(profile[i + 1].x, AltToY(profile[i + 1].y));
			DrawVnavLine(plot, a, b, new Color(0f, 0f, 0f, 0.65f), 3.5f);
			DrawVnavLine(plot, a, b, new Color(0.3f, 0.9f, 1f, 1f), 1.8f);
		}

		for (int i = 0; i < guides.Count; i++)
		{
			int landingIdx = guides[i][0].Key;
			DrawVnavGlideGuide(plot, xs, guides[i], altMin, altMax, _vnavVisible[landingIdx].GlideAngleDeg);
		}

		float slotWidth = plot.width / (float)VnavSlots;
		for (int i = 0; i < shown; i++)
		{
			Waypoint wp = _vnavVisible[i];
			float px = xs[i];
			float py = AltToY(wp.Altitude);
			bool isActive = wp == activeWp;
			bool isProperty = wp == _propertyWaypoint;
			Color color;
			if (isProperty)
			{
				color = new Color(0.3f, 0.95f, 1f, 1f);
			}
			else if (isActive)
			{
				color = ColAmber;
			}
			else if (wp.IsLanding)
			{
				color = new Color(1f, 0.6f, 0.2f, 1f);
			}
			else if (wp.Passed)
			{
				color = new Color(0.55f, 0.55f, 0.6f, 0.75f);
			}
			else
			{
				color = new Color(0.9f, 0.95f, 1f, 1f);
			}
			if (isActive || isProperty)
			{
				float halo = 18f;
				GUI.color = (isProperty ? new Color(0.3f, 0.95f, 1f, 0.5f) : new Color(1f, 0.8f, 0.2f, 0.45f));
				GUI.DrawTexture(new Rect(px - halo * 0.5f, py - halo * 0.5f, halo, halo), (Texture)(object)_dotTex);
			}
			GUI.color = new Color(0f, 0f, 0f, 0.75f);
			GUI.DrawTexture(new Rect(px - 6.5f, py - 6.5f, 13f, 13f), (Texture)(object)_dotTex);
			GUI.color = color;
			GUI.DrawTexture(new Rect(px - 4.5f, py - 4.5f, 9f, 9f), (Texture)(object)_dotTex);
			GUI.color = Color.white;

			_vnavHitRects.Add(new Rect(px - 10f, py - 10f, 20f, 20f));
			string spd = UnitSystem.MpsToDisplay(wp.Speed).ToString("F0");
			string alt = UnitSystem.MetersToDisplay(wp.Altitude).ToString("F0");
			string idx = (renderer.Waypoints.IndexOf(wp)).ToString();
			bool above = (i % 2 == 0);
			if (above && py - 30f < plot.y + 2f)
			{
				above = false;
			}
			if (!above && py + 30f > plot.yMax - 2f)
			{
				above = true;
			}
			float labelW = Mathf.Clamp(Mathf.Max(slotWidth + 12f, 42f), 42f, 74f);
			float labelX = Mathf.Clamp(px - labelW * 0.5f, plot.x, Mathf.Max(plot.x, plot.xMax - labelW));
			float labelY = (above ? (py - 29f) : (py + 7f));
			if (labelY + 28f > plot.yMax)
			{
				labelY = py - 29f;
			}
			if (labelY < plot.y)
			{
				labelY = py + 7f;
			}
			GUI.Label(new Rect(labelX, labelY, labelW, 12f), spd, _vnavLabel());
			GUI.Label(new Rect(labelX, labelY + 11f, labelW, 12f), alt, _vnavLabel());
			GUI.Label(new Rect(labelX, labelY + 22f, labelW, 12f), "#" + idx, _vnavSmall());
		}
	}

	private List<KeyValuePair<int, float>> BuildVnavGlideAlts(MinimapRenderer renderer, int landingIndex)
	{
		List<KeyValuePair<int, float>> list = new List<KeyValuePair<int, float>>();
		Waypoint landing = _vnavVisible[landingIndex];
		Vector3 dir = renderer.LandingDirection(landing);
		dir.y = 0f;
		if (dir.sqrMagnitude < 0.0001f)
		{
			return list;
		}
		dir.Normalize();
		Vector3 thr = landing.WorldPos;
		thr.y = 0f;
		float tan = Mathf.Tan(Mathf.Clamp(landing.GlideAngleDeg, 0.5f, 10f) * ((float)Math.PI / 180f));
		list.Add(new KeyValuePair<int, float>(landingIndex, landing.Altitude));
		for (int i = landingIndex - 1; i >= 0; i--)
		{
			Vector3 p = _vnavVisible[i].WorldPos;
			p.y = 0f;
			float along = Vector3.Dot(thr - p, dir);
			if (along <= 1f)
			{
				continue;
			}
			float alt = landing.Altitude + tan * along;
			list.Add(new KeyValuePair<int, float>(i, alt));
		}
		return list;
	}

	private void DrawVnavGlideGuide(Rect plot, float[] xs, List<KeyValuePair<int, float>> guide, float altMin, float altMax, float glideAngle)
	{
		if (guide.Count < 2)
		{
			return;
		}
		List<Vector2> pts = new List<Vector2>();
		for (int i = 0; i < guide.Count; i++)
		{
			float alt = guide[i].Value;
			float y = plot.yMax - (alt - altMin) / Mathf.Max(1f, altMax - altMin) * plot.height;
			pts.Add(new Vector2(xs[guide[i].Key], y));
		}
		Vector2 last = pts[pts.Count - 1];
		Vector2 prev = pts[pts.Count - 2];
		float dx = last.x - prev.x;
		float dy = last.y - prev.y;
		if (Mathf.Abs(dx) + Mathf.Abs(dy) > 0.1f)
		{
			float tTop = ((dy < -0.001f) ? ((plot.y - last.y) / dy) : float.MaxValue);
			float tLeft = ((dx < -0.001f) ? ((plot.x - last.x) / dx) : float.MaxValue);
			float t = Mathf.Min(tTop, tLeft);
			if (t > 0f && t < 1000f)
			{
				Vector2 end = last + new Vector2(dx, dy) * t;
				end.x = Mathf.Clamp(end.x, plot.x, plot.xMax);
				end.y = Mathf.Clamp(end.y, plot.y, plot.yMax);
				pts.Add(end);
			}
		}
		Color guideColor = new Color(1f, 0.62f, 0.18f, 0.92f);
		for (int i = 0; i < pts.Count - 1; i++)
		{
			DrawVnavDashedLine(plot, pts[i], pts[i + 1], guideColor, 1.4f, 6f, 4f);
		}
		for (int i = 1; i < guide.Count; i++)
		{
			Vector2 tick = pts[i];
			DrawVnavLine(plot, new Vector2(tick.x - 3f, tick.y), new Vector2(tick.x + 3f, tick.y), guideColor, 1.8f);
		}
		Vector2 labelAt = pts[pts.Count - 1];
		Rect labelRect = new Rect(Mathf.Clamp(labelAt.x + 3f, plot.x + 1f, Mathf.Max(plot.x + 1f, plot.xMax - 54f)), Mathf.Clamp(labelAt.y - 14f, plot.y + 1f, Mathf.Max(plot.y + 1f, plot.yMax - 14f)), 54f, 14f);
		GUIStyle gsStyle = new GUIStyle(_vnavSmall());
		gsStyle.normal.textColor = guideColor;
		GUI.Label(labelRect, "GS " + glideAngle.ToString("F1") + "°", gsStyle);
	}

	private static void DrawVnavDashedLine(Rect clip, Vector2 a, Vector2 b, Color color, float width, float dash, float gap)
	{
		Vector2 d = b - a;
		float len = d.magnitude;
		if (len < 0.01f)
		{
			return;
		}
		Vector2 n = d / len;
		float t = 0f;
		while (t < len)
		{
			float e = Mathf.Min(len, t + dash);
			DrawVnavLine(clip, a + n * t, a + n * e, color, width);
			t = e + gap;
		}
	}

	private float[] ComputeVnavX(Rect plot, int shown, bool byDistance)
	{
		float[] xs = new float[shown];
		if (shown <= 1)
		{
			if (shown == 1)
			{
				xs[0] = plot.center.x;
			}
			return xs;
		}
		if (!byDistance)
		{
			float slot = plot.width / (float)VnavSlots;
			float offset = (VnavSlots - shown) * 0.5f * slot;
			for (int i = 0; i < shown; i++)
			{
				xs[i] = plot.x + offset + slot * ((float)i + 0.5f);
			}
			return xs;
		}
		float[] dist = new float[shown];
		float span = 0f;
		for (int i = 1; i < shown; i++)
		{
			Vector3 a = _vnavVisible[i - 1].WorldPos;
			Vector3 b = _vnavVisible[i].WorldPos;
			dist[i] = dist[i - 1] + Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
			span = dist[i];
		}
		if (span < 1f)
		{
			float slot = plot.width / (float)VnavSlots;
			float offset = (VnavSlots - shown) * 0.5f * slot;
			for (int i = 0; i < shown; i++)
			{
				xs[i] = plot.x + offset + slot * ((float)i + 0.5f);
			}
		}
		else
		{
			float x0 = plot.x + 10f;
			float x1 = plot.xMax - 10f;
			for (int i = 0; i < shown; i++)
			{
				xs[i] = Mathf.Lerp(x0, x1, dist[i] / span);
			}
		}
		return xs;
	}

	private List<Vector2> BuildVnavProfile(MinimapRenderer renderer, float[] xs, List<float> alts, int shown)
	{
		List<Vector2> list = new List<Vector2>();
		for (int i = 0; i < shown; i++)
		{
			if (i == 0 || i == shown - 1)
			{
				list.Add(new Vector2(xs[i], alts[i]));
			}
			if (i >= shown - 1)
			{
				break;
			}
			Waypoint prev = _vnavVisible[i];
			Waypoint cur = _vnavVisible[i + 1];
			for (int k = 1; k < 24; k++)
			{
				float t = (float)k / 24f;
				float x = Mathf.Lerp(xs[i], xs[i + 1], t);
				float alt;
				if (cur.IsLanding)
				{
					Vector3 sample = Vector3.Lerp(prev.WorldPos, cur.WorldPos, t);
					alt = renderer.LandingTargetAlt(cur, sample);
				}
				else
				{
					alt = Mathf.Lerp(prev.Altitude, cur.Altitude, t);
				}
				list.Add(new Vector2(x, alt));
			}
		}
		if (list.Count == 0 && shown > 0)
		{
			list.Add(new Vector2(xs[0], alts[0]));
		}
		return list;
	}

	private void HandleVnavInput()
	{
		Event e = Event.current;
		if (e == null)
		{
			return;
		}
		Vector2 mp = e.mousePosition;
		if (_propertyWaypoint != null && _propertyRect.Contains(mp))
		{
			return;
		}
		if (_vnavDragWp != null)
		{
			if (e.type == EventType.MouseDrag && e.button == 0)
			{
				ApplyVnavDrag(e);
				e.Use();
				return;
			}
			if (e.type == EventType.MouseUp && e.button == 0)
			{
				FinishVnavDrag();
				e.Use();
				return;
			}
		}
		if (!_vnavRect.Contains(mp))
		{
			return;
		}
		if (e.type == EventType.ScrollWheel)
		{
			int total = (Plugin.Renderer != null) ? Plugin.Renderer.Waypoints.Count : 0;
			int maxStart = Mathf.Max(0, total - VnavSlots);
			int dir = ((e.delta.y > 0f) ? (-1) : 1);
			_vnavStartIndex = Mathf.Clamp(_vnavStartIndex + dir, 0, maxStart);
			_vnavUserScrolled = true;
			Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
			e.Use();
			return;
		}
		if (e.type == EventType.MouseDown && e.button == 1)
		{
			int idx = VnavHitIndex(mp);
			if (idx >= 0)
			{
				OpenWaypointProperties(_vnavVisible[idx], mp);
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				e.Use();
			}
			return;
		}
		if (e.type == EventType.MouseDown && e.button == 0)
		{
			int idx = VnavHitIndex(mp);
			if (idx >= 0)
			{
				Waypoint wp = _vnavVisible[idx];
				_vnavDragWp = wp;
				_vnavDragSpeedOnly = wp.IsLanding;
				if ((Object)(object)Plugin.Renderer != (Object)null)
				{
					Plugin.Renderer.BeginTargetEdit("vnav waypoint edit");
				}
				Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
				e.Use();
			}
		}
	}

	private void ApplyVnavDrag(Event e)
	{
		Waypoint wp = _vnavDragWp;
		if (wp == null)
		{
			return;
		}
		float dx = e.delta.x;
		float dy = e.delta.y;
		if (Mathf.Abs(dx) + Mathf.Abs(dy) < 0.001f)
		{
			return;
		}
		float dt = Mathf.Max(0.001f, Time.unscaledDeltaTime);
		if (!_vnavDragSpeedOnly)
		{
			float multY = Mathf.Clamp(1f + Mathf.Abs(dy) / dt / 2500f * 9f, 1f, 10f);
			float altRate = 0.1f * 20000f / Mathf.Max(1f, (float)Screen.height);
			float newAlt = Mathf.Clamp(wp.Altitude + dy * altRate * multY, 0f, 20000f);
			SetWaypointAltitude(wp, newAlt);
		}
		float multX = Mathf.Clamp(1f + Mathf.Abs(dx) / dt / 2500f * 9f, 1f, 10f);
		float spdRate = 0.1f * 390f / Mathf.Max(1f, _vnavRect.width);
		wp.Speed = Mathf.Clamp(wp.Speed + dx * spdRate * multX, 10f, 400f);
		Plugin.BlockMouseInputUntil = Time.unscaledTime + 0.2f;
	}

	private void FinishVnavDrag()
	{
		Waypoint wp = _vnavDragWp;
		_vnavDragWp = null;
		if (wp != null)
		{
			if (!_vnavDragSpeedOnly)
			{
				float altStep = ((UnitSystem.Kind == UnitKind.Metric) ? 10f : 50f);
				float disp = UnitSystem.MetersToDisplay(wp.Altitude);
				SetWaypointAltitude(wp, UnitSystem.DisplayToMeters(Mathf.Round(disp / altStep) * altStep));
			}
			float speedStep = UnitSystem.MpsToDisplay(2f);
			float speedDisp = UnitSystem.MpsToDisplay(wp.Speed);
			wp.Speed = UnitSystem.DisplayToMps(Mathf.Round(speedDisp / speedStep) * speedStep);
			wp.Speed = Mathf.Clamp(wp.Speed, 10f, 400f);
		}
		if ((Object)(object)Plugin.Renderer != (Object)null)
		{
			Plugin.Renderer.EndTargetEdit();
		}
	}

	private int VnavHitIndex(Vector2 mp)
	{
		for (int i = 0; i < _vnavHitRects.Count && i < _vnavVisible.Count; i++)
		{
			if (_vnavHitRects[i].Contains(mp))
			{
				return i;
			}
		}
		return -1;
	}

	private void InitVnavStyles()
	{
		if (_vnavSmallStyle == null)
		{
			_vnavSmallStyle = new GUIStyle(GUI.skin.label);
			_vnavSmallStyle.fontSize = 8;
			_vnavSmallStyle.alignment = TextAnchor.MiddleCenter;
			_vnavSmallStyle.clipping = TextClipping.Overflow;
			_vnavSmallStyle.normal.textColor = new Color(0.66f, 0.72f, 0.75f, 1f);
		}
		if (_vnavLabelStyle == null)
		{
			_vnavLabelStyle = new GUIStyle(GUI.skin.label);
			_vnavLabelStyle.fontSize = 9;
			_vnavLabelStyle.fontStyle = FontStyle.Bold;
			_vnavLabelStyle.alignment = TextAnchor.MiddleCenter;
			_vnavLabelStyle.clipping = TextClipping.Overflow;
			_vnavLabelStyle.normal.textColor = new Color(0.88f, 0.94f, 1f, 1f);
		}
	}

	private GUIStyle _vnavSmall()
	{
		InitVnavStyles();
		return _vnavSmallStyle;
	}

	private GUIStyle _vnavLabel()
	{
		InitVnavStyles();
		return _vnavLabelStyle;
	}

	private GUIStyle _vnavHint()
	{
		return _mcpHint;
	}

	private static void DrawVnavLine(Rect clip, Vector2 a, Vector2 b, Color color, float width)
	{
		if (!ClipSegment(clip, ref a, ref b))
		{
			return;
		}
		Vector2 d = b - a;
		float len = d.magnitude;
		if (len < 0.01f)
		{
			return;
		}
		Matrix4x4 matrix = GUI.matrix;
		Color old = GUI.color;
		GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * 57.29578f, a);
		GUI.color = color;
		GUI.DrawTexture(new Rect(a.x, a.y - width * 0.5f, len, width), (Texture)(object)Texture2D.whiteTexture);
		GUI.matrix = matrix;
		GUI.color = old;
	}
}
