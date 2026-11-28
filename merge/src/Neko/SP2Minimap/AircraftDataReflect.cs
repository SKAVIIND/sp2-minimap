using System;
using System.Reflection;
using UnityEngine;

namespace SP2Minimap;

public static class AircraftDataReflect
{
	private static Component _aircraft;

	private static PropertyInfo _pHeading;

	private static PropertyInfo _pPitchAngle;

	private static PropertyInfo _pRollAngle;

	private static PropertyInfo _pIAS;

	private static PropertyInfo _pTAS;

	private static PropertyInfo _pGS;

	private static PropertyInfo _pAOA;

	private static PropertyInfo _pAOS;

	private static PropertyInfo _pVelocity;

	private static PropertyInfo _pGForce;

	private static PropertyInfo _pWindVelocity;

	private static PropertyInfo _pPitchRate;

	private static PropertyInfo _pRollRate;

	private static PropertyInfo _pYawRate;

	private static PropertyInfo _pMainCockpit;

	private static bool _init;

	public static bool Ready => _init;

	public static float Heading => F(_pHeading);

	public static float PitchAngle => F(_pPitchAngle);

	public static float RollAngle => F(_pRollAngle);

	public static float IAS => F(_pIAS);

	public static float TAS => F(_pTAS);

	public static float GS => F(_pGS);

	public static float AOA => F(_pAOA);

	public static float AOS => F(_pAOS);

	public static Vector3 Velocity
	{
		get
		{
			//IL_0005: Unknown result type (might be due to invalid IL or missing references)
			return V(_pVelocity);
		}
	}

	public static Vector3 WindVelocity
	{
		get
		{
			//IL_0005: Unknown result type (might be due to invalid IL or missing references)
			return V(_pWindVelocity);
		}
	}

	public static float GForce => F(_pGForce);

	public static float PitchRate => F(_pPitchRate);

	public static float RollRate => F(_pRollRate);

	public static float YawRate => F(_pYawRate);

	public static Component MainCockpit => C(_pMainCockpit);

	public static Transform CockpitTransform
	{
		get
		{
			Component mainCockpit = MainCockpit;
			if (!((Object)(object)mainCockpit != (Object)null))
			{
				return null;
			}
			return mainCockpit.transform;
		}
	}

	public static Vector3 CurrentPosition
	{
		get
		{
			//IL_0016: Unknown result type (might be due to invalid IL or missing references)
			//IL_000f: Unknown result type (might be due to invalid IL or missing references)
			Transform cockpitTransform = CockpitTransform;
			if (!((Object)(object)cockpitTransform != (Object)null))
			{
				return Vector3.zero;
			}
			return cockpitTransform.position;
		}
	}

	public static float SpeedMps
	{
		get
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0005: Unknown result type (might be due to invalid IL or missing references)
			Vector3 velocity = Velocity;
			return velocity.magnitude;
		}
	}

	public static void Bind(Component ac)
	{
		if (!((Object)(object)ac == (Object)null) && !((Object)(object)ac == (Object)(object)_aircraft))
		{
			_aircraft = ac;
			Type type = ((object)ac).GetType();
			_pHeading = type.GetProperty("Heading", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_pPitchAngle = type.GetProperty("PitchAngle", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_pRollAngle = type.GetProperty("RollAngle", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_pIAS = type.GetProperty("IAS", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_pTAS = type.GetProperty("TAS", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_pGS = type.GetProperty("GS", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_pAOA = type.GetProperty("AngleOfAttack", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_pAOS = type.GetProperty("AngleOfSlip", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_pVelocity = type.GetProperty("Velocity", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_pGForce = type.GetProperty("GForce", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_pWindVelocity = type.GetProperty("WindVelocity", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_pPitchRate = type.GetProperty("PitchRate", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_pRollRate = type.GetProperty("RollRate", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_pYawRate = type.GetProperty("YawRate", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_pMainCockpit = type.GetProperty("MainCockpit", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_init = _pHeading != null && _pMainCockpit != null;
		}
	}

	private static float F(PropertyInfo p)
	{
		if (p == null || (Object)(object)_aircraft == (Object)null)
		{
			return 0f;
		}
		try
		{
			return Convert.ToSingle(p.GetValue(_aircraft));
		}
		catch
		{
			return 0f;
		}
	}

	private static Vector3 V(PropertyInfo p)
	{
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		if (p == null || (Object)(object)_aircraft == (Object)null)
		{
			return Vector3.zero;
		}
		try
		{
			return (Vector3)p.GetValue(_aircraft);
		}
		catch
		{
			return Vector3.zero;
		}
	}

	private static Component C(PropertyInfo p)
	{
		if (p == null || (Object)(object)_aircraft == (Object)null)
		{
			return null;
		}
		try
		{
			object value = p.GetValue(_aircraft);
			return (Component)((value is Component) ? value : null);
		}
		catch
		{
			return null;
		}
	}
}
