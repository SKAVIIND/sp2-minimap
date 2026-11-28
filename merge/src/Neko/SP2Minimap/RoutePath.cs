using System;
using System.Collections.Generic;
using UnityEngine;

namespace SP2Minimap;

/// <summary>
/// 沿航线飞行的参考轨迹（xz 平面折线，按米累积）。
/// 思路来自 FlightMap 的 TrackPath + LateralGuidance：
/// 飞机不再追航点，而是投影到这条线上，按“沿线进度 + 横向偏差 + 前方曲率”控制。
/// </summary>
public class RoutePath
{
	private readonly List<Vector2> _points = new List<Vector2>();

	private readonly List<float> _cum = new List<float>();

	public float Length { get; private set; }

	public int Count => _points.Count;

	public void Clear()
	{
		_points.Clear();
		_cum.Clear();
		Length = 0f;
	}

	public void Add(Vector2 p)
	{
		if (_points.Count > 0)
		{
			Vector2 last = _points[_points.Count - 1];
			float d = Vector2.Distance(p, last);
			if (d < 0.05f)
			{
				return;
			}
			Length += d;
		}
		_points.Add(p);
		_cum.Add(Length);
	}

	public void Add(Vector3 p)
	{
		Add(new Vector2(p.x, p.z));
	}

	public Vector2 PositionAt(float s)
	{
		if (_points.Count == 0)
		{
			return Vector2.zero;
		}
		if (_points.Count == 1)
		{
			return _points[0];
		}
		s = Mathf.Clamp(s, 0f, Length);
		int i = SegmentIndex(s);
		float segLen = _cum[i + 1] - _cum[i];
		float t = (segLen > 0.0001f) ? ((s - _cum[i]) / segLen) : 0f;
		return Vector2.Lerp(_points[i], _points[i + 1], Mathf.Clamp01(t));
	}

	public float HeadingAt(float s)
	{
		if (_points.Count < 2)
		{
			return 0f;
		}
		s = Mathf.Clamp(s, 0f, Length);
		int i = SegmentIndex(s);
		Vector2 d = _points[i + 1] - _points[i];
		return Mathf.Atan2(d.x, d.y) * 57.29578f;
	}

	/// <summary>平滑切线：用 s 前后各 window/2 米的弦方向，消除折线采样造成的航向台阶。</summary>
	public float HeadingAtSmooth(float s, float window)
	{
		if (_points.Count < 2)
		{
			return 0f;
		}
		float half = Mathf.Max(5f, window * 0.5f);
		float a = Mathf.Clamp(s - half, 0f, Length);
		float b = Mathf.Clamp(s + half, 0f, Length);
		Vector2 d = PositionAt(b) - PositionAt(a);
		if (d.sqrMagnitude < 0.0001f)
		{
			return HeadingAt(s);
		}
		return Mathf.Atan2(d.x, d.y) * 57.29578f;
	}

	/// <summary>前方 look 米处的航向变化率（rad/m，右转为正）。</summary>
	public float CurvatureAt(float s, float look)
	{
		if (_points.Count < 2)
		{
			return 0f;
		}
		float a = Mathf.Clamp(s, 0f, Length);
		float b = Mathf.Clamp(a + Mathf.Max(10f, look), 0f, Length);
		if (b - a < 1f)
		{
			return 0f;
		}
		float smooth = Mathf.Max(10f, (b - a) * 0.6f);
		float h1 = HeadingAtSmooth(a, smooth);
		float h2 = HeadingAtSmooth(b, smooth);
		return Mathf.DeltaAngle(h1, h2) * 0.017453292f / (b - a);
	}

	public float Closest(Vector2 p, float from, float to)
	{
		if (_points.Count < 2)
		{
			return 0f;
		}
		from = Mathf.Clamp(from, 0f, Length);
		to = Mathf.Clamp(to, 0f, Length);
		if (to <= from)
		{
			return from;
		}
		float step = Mathf.Max(10f, (to - from) / 300f);
		float best = from;
		float bestDist = float.MaxValue;
		for (float s = from; s <= to + 0.01f; s += step)
		{
			float d = (PositionAt(s) - p).sqrMagnitude;
			if (d < bestDist)
			{
				bestDist = d;
				best = s;
			}
		}
		float lo = Mathf.Max(from, best - step);
		float hi = Mathf.Min(to, best + step);
		for (int i = 0; i < 20; i++)
		{
			float s = Mathf.Lerp(lo, hi, (float)i / 19f);
			float d = (PositionAt(s) - p).sqrMagnitude;
			if (d < bestDist)
			{
				bestDist = d;
				best = s;
			}
		}
		return best;
	}

	private int SegmentIndex(float s)
	{
		int lo = 0;
		int hi = _points.Count - 2;
		while (lo < hi)
		{
			int mid = (lo + hi + 1) / 2;
			if (_cum[mid] <= s)
			{
				lo = mid;
			}
			else
			{
				hi = mid - 1;
			}
		}
		return lo;
	}
}
