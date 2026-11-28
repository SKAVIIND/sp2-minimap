using System;
using System.Collections.Generic;
using UnityEngine;

namespace SP2Minimap;

/// <summary>
/// 航点航线的纯几何计算：转弯半径、圆弧内切、横向偏差修正。
/// AP 与地图绘制共用同一套算法。
/// </summary>
public static class RouteMath
{
	public static float TurnRadius(float speedMps, float bankDeg)
	{
		float bank = Mathf.Clamp(bankDeg, 5f, 60f) * ((float)Math.PI / 180f);
		return speedMps * speedMps / (9.81f * Mathf.Tan(bank));
	}

	/// <summary>
	/// 把指示空速（IAS）换算成该高度上的真实空速（TAS），用游戏自己的 ISA 密度。
	/// </summary>
	public static float TasFromIas(float iasMps, float altitudeM)
	{
		float rho = 1.225f;
		try
		{
			rho = Assets.Scripts.Craft.Wings.Physics.Atmosphere.ISA(altitudeM).density;
		}
		catch
		{
		}
		return iasMps * Mathf.Sqrt(1.225f / Mathf.Max(0.0001f, rho));
	}

	/// <summary>
	/// 航点的最小转弯半径：按航点 IAS + 设定高度换算 TAS 后计算。
	/// </summary>
	public static float WaypointMinRadius(Waypoint wp)
	{
		float ias = Mathf.Max(30f, wp.IsLanding ? Plugin.CfgLandingIas.Value : wp.Speed);
		float tas = TasFromIas(ias, wp.Altitude);
		return TurnRadius(tas, Plugin.CfgApMaxBank.Value * 0.85f);
	}

	/// <summary>
	/// 航点实际使用的转弯半径：手动值只能大于等于最小半径。
	/// </summary>
	public static float WaypointRadius(Waypoint wp)
	{
		float minRadius = WaypointMinRadius(wp);
		if (wp.RadiusManual && wp.TurnRadiusM > 0f)
		{
			return Mathf.Max(wp.TurnRadiusM, minRadius);
		}
		return minRadius;
	}

	/// <summary>
	/// 计算在 b 点转弯时占用的切线长度；l1/l2 是两侧航段长度。
	/// </summary>
	public static float CornerTangent(Vector3 a, Vector3 b, Vector3 c, float radius, out float angle, out float l1, out float l2)
	{
		Vector3 d1 = b - a;
		d1.y = 0f;
		l1 = d1.magnitude;
		Vector3 d2 = c - b;
		d2.y = 0f;
		l2 = d2.magnitude;
		if (l1 < 1f || l2 < 1f)
		{
			angle = 0f;
			return 0f;
		}
		d1 /= l1;
		d2 /= l2;
		angle = Mathf.Acos(Mathf.Clamp(Vector3.Dot(d1, d2), -1f, 1f));
		return radius * Mathf.Tan(angle * 0.5f);
	}

	/// <summary>
	/// 决定每个转角是圆弧还是绕路。考虑绕路出口落在出航线上的那段直线：
	/// 前一个弯绕路后，出口在航点后方 runOut 米，下一弯可用的入航段变成 L+runOut。
	/// 每次把“超出航段预算最多”的弯改成绕路，再重新计算，直到所有弯都能放下。
	/// </summary>
	public static void SolveRouteModes(Vector3[] pts, Waypoint[] wps, out bool[] isLoop, out float[] radius, out float[] tanLen, out float[] angle, out float[] lin, out float[] lout)
	{
		int n = pts.Length;
		isLoop = new bool[n];
		radius = new float[n];
		tanLen = new float[n];
		angle = new float[n];
		lin = new float[n];
		lout = new float[n];
		float[] runOut = new float[n];
		for (int i = 1; i <= n - 2; i++)
		{
			radius[i] = Mathf.Clamp(WaypointRadius(wps[i]), 60f, 19000f);
			tanLen[i] = CornerTangent(pts[i - 1], pts[i], pts[i + 1], radius[i], out float ang, out float l1, out float l2);
			angle[i] = ang;
			lin[i] = l1;
			lout[i] = l2;
			runOut[i] = radius[i] * Mathf.Tan(ang * 0.5f);
		}
		for (int guard = 0; guard < n; guard++)
		{
			int worst = -1;
			float worstExcess = 0f;
			for (int i = 1; i <= n - 2; i++)
			{
				if (isLoop[i])
				{
					continue;
				}
				float inAvail = lin[i] + (((i - 1 >= 1) && isLoop[i - 1]) ? runOut[i - 1] : 0f);
				float outAvail = lout[i];
				float prevUse = (((i - 1 >= 1) && !isLoop[i - 1]) ? tanLen[i - 1] : 0f);
				float nextUse = (((i + 1 <= n - 2) && !isLoop[i + 1]) ? tanLen[i + 1] : 0f);
				float excessIn = (tanLen[i] + prevUse) - 0.98f * inAvail;
				float excessOut = (tanLen[i] + nextUse) - 0.98f * outAvail;
				float excess = Mathf.Max(excessIn, excessOut);
				if (angle[i] >= 2.6f)
				{
					excess = Mathf.Max(excess, 1f);
				}
				if (excess > worstExcess)
				{
					worstExcess = excess;
					worst = i;
				}
			}
			if (worst < 0)
			{
				break;
			}
			isLoop[worst] = true;
		}
	}

	public static float CourseTo(Vector3 from, Vector3 to)
	{
		Vector3 d = to - from;
		d.y = 0f;
		if (d.sqrMagnitude < 1E-06f)
		{
			return 0f;
		}
		return Mathf.Atan2(d.x, d.z) * 57.29578f;
	}

	public static float CrossTrack(Vector3 a, Vector3 b, Vector3 p)
	{
		Vector3 d = b - a;
		d.y = 0f;
		float len = d.magnitude;
		if (len < 1f)
		{
			return 0f;
		}
		d /= len;
		return Vector3.Dot(p - a, new Vector3(d.z, 0f, 0f - d.x));
	}

	public static float LegCourseWithCorrection(Vector3 a, Vector3 b, Vector3 p, float gain = 0.03f, float limit = 25f)
	{
		float corr = Mathf.Clamp((0f - CrossTrack(a, b, p)) * gain, 0f - limit, limit);
		return CourseTo(a, b) + corr;
	}

	/// <summary>
	/// 在 b 点计算 a→b→c 的圆弧内切。半径不够时 fits=false。
	/// </summary>
	public static bool Fillet(Vector3 a, Vector3 b, Vector3 c, float radius,
		out Vector3 entry, out Vector3 exit, out Vector3 center, out float turnSign,
		out float angleRad, out bool fits)
	{
		entry = b;
		exit = b;
		center = b;
		turnSign = 1f;
		angleRad = 0f;
		fits = false;
		Vector3 d1 = b - a;
		Vector3 d2 = c - b;
		d1.y = 0f;
		d2.y = 0f;
		float l1 = d1.magnitude;
		float l2 = d2.magnitude;
		if (l1 < 1f || l2 < 1f)
		{
			return false;
		}
		d1 /= l1;
		d2 /= l2;
		angleRad = Mathf.Acos(Mathf.Clamp(Vector3.Dot(d1, d2), -1f, 1f));
		if (angleRad < 0.02f)
		{
			fits = true;
			return true;
		}
		if (angleRad > (float)Math.PI - 0.02f)
		{
			return false;
		}
		float t = radius * Mathf.Tan(angleRad * 0.5f);
		entry = b - d1 * t;
		exit = b + d2 * t;
		turnSign = Mathf.Sign(Vector3.Cross(d1, d2).y);
		Vector3 right = new Vector3(d1.z, 0f, 0f - d1.x) * turnSign;
		center = entry + right * radius;
		fits = t < l1 * 0.48f && t < l2 * 0.48f && radius < 20000f;
		return fits;
	}

	public static float ArcHeading(Vector3 center, Vector3 pos, float turnSign, float radius)
	{
		Vector3 r = pos - center;
		r.y = 0f;
		float rl = r.magnitude;
		if (rl < 0.001f)
		{
			return 0f;
		}
		Vector3 tangent = new Vector3(r.z, 0f, 0f - r.x) * turnSign / rl;
		Vector3 radial = r / rl;
		Vector3 dir = tangent + radial * Mathf.Clamp((radius - rl) * 0.01f, -0.6f, 0.6f);
		return Mathf.Atan2(dir.x, dir.z) * 57.29578f;
	}

	public static List<Vector3> ArcPoints(Vector3 center, Vector3 entry, Vector3 exit, float radius, int samples = 16)
	{
		List<Vector3> list = new List<Vector3>();
		float a0 = Mathf.Atan2(entry.x - center.x, entry.z - center.z);
		float a1 = Mathf.Atan2(exit.x - center.x, exit.z - center.z);
		float delta = Mathf.DeltaAngle(a0 * 57.29578f, a1 * 57.29578f) * ((float)Math.PI / 180f);
		for (int i = 0; i <= samples; i++)
		{
			float a = a0 + delta * ((float)i / (float)samples);
			list.Add(new Vector3(center.x + Mathf.Sin(a) * radius, 0f, center.z + Mathf.Cos(a) * radius));
		}
		return list;
	}
}
