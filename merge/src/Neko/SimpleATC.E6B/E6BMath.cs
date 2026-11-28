using System;

namespace SimpleATC.E6B;

public static class E6BMath
{
	public readonly struct WindSolution(double wcaDeg, double headingDeg, double groundSpeedKt, double trackDeg)
	{
		public double WcaDeg { get; } = wcaDeg;

		public double HeadingDeg { get; } = headingDeg;

		public double GroundSpeedKt { get; } = groundSpeedKt;

		public double TrackDeg { get; } = trackDeg;
	}

	public readonly struct WindEstimate(double windFromDeg, double windSpeedKt)
	{
		public double WindFromDeg { get; } = windFromDeg;

		public double WindSpeedKt { get; } = windSpeedKt;
	}

	public const double DegToRad = Math.PI / 180.0;

	public const double RadToDeg = 180.0 / Math.PI;

	public static double Normalize360(double deg)
	{
		deg %= 360.0;
		if (deg < 0.0)
		{
			deg += 360.0;
		}
		return deg;
	}

	public static double DeltaDeg(double fromDeg, double toDeg)
	{
		double num;
		for (num = Normalize360(toDeg) - Normalize360(fromDeg); num > 180.0; num -= 360.0)
		{
		}
		for (; num < -180.0; num += 360.0)
		{
		}
		return num;
	}

	public static WindSolution SolveWind(double courseDeg, double tasKt, double windFromDeg, double windSpeedKt)
	{
		double num = Math.Max(1.0, tasKt);
		double num2 = Normalize360(courseDeg);
		double num3 = Normalize360(windFromDeg);
		double num4 = Math.Asin(Math.Clamp(windSpeedKt / num * Math.Sin((num3 - num2) * (Math.PI / 180.0)), -1.0, 1.0)) * (180.0 / Math.PI);
		double num5 = Normalize360(num2 + num4);
		double num6 = (0.0 - windSpeedKt) * Math.Sin(num3 * (Math.PI / 180.0));
		double num7 = (0.0 - windSpeedKt) * Math.Cos(num3 * (Math.PI / 180.0));
		double num8 = num * Math.Sin(num5 * (Math.PI / 180.0));
		double num9 = num * Math.Cos(num5 * (Math.PI / 180.0));
		double num10 = num8 + num6;
		double num11 = num9 + num7;
		double groundSpeedKt = Math.Sqrt(num10 * num10 + num11 * num11);
		double trackDeg = Normalize360(Math.Atan2(num10, num11) * (180.0 / Math.PI));
		return new WindSolution(num4, num5, groundSpeedKt, trackDeg);
	}

	public static WindEstimate EstimateWind(double headingDeg, double tasKt, double trackDeg, double groundSpeedKt)
	{
		double num = Normalize360(headingDeg);
		double num2 = Normalize360(trackDeg);
		double num3 = Math.Max(0.0, tasKt);
		double num4 = num3 * Math.Sin(num * (Math.PI / 180.0));
		double num5 = num3 * Math.Cos(num * (Math.PI / 180.0));
		double num6 = groundSpeedKt * Math.Sin(num2 * (Math.PI / 180.0));
		double num7 = groundSpeedKt * Math.Cos(num2 * (Math.PI / 180.0));
		double num8 = num6 - num4;
		double num9 = num7 - num5;
		double windSpeedKt = Math.Sqrt(num8 * num8 + num9 * num9);
		return new WindEstimate(Normalize360(Math.Atan2(0.0 - num8, 0.0 - num9) * (180.0 / Math.PI)), windSpeedKt);
	}

	public static double DensityAltitude(double pressureAltFt, double tempC)
	{
		double num = 15.0 - 1.98 * (pressureAltFt / 1000.0);
		return pressureAltFt + 120.0 * (tempC - num);
	}

	public static double TasFromIas(double iasKt, double pressureAltFt, double tempC)
	{
		double val = DensityAltitude(pressureAltFt, tempC);
		double num = Math.Pow(1.0 - 6.8755856E-06 * Math.Max(-1000.0, val), 4.2559);
		if (num < 0.05)
		{
			num = 0.05;
		}
		return iasKt / Math.Sqrt(num);
	}

	public static double IasFromTas(double tasKt, double pressureAltFt, double tempC)
	{
		double val = DensityAltitude(pressureAltFt, tempC);
		double num = Math.Pow(1.0 - 6.8755856E-06 * Math.Max(-1000.0, val), 4.2559);
		if (num < 0.05)
		{
			num = 0.05;
		}
		return tasKt * Math.Sqrt(num);
	}

	public static double SpeedOfSoundKt(double tempC)
	{
		return 38.967854 * Math.Sqrt(Math.Max(100.0, tempC + 273.15));
	}

	public static double MachFromTas(double tasKt, double tempC)
	{
		return tasKt / Math.Max(1.0, SpeedOfSoundKt(tempC));
	}

	public static double TimeMinutes(double distanceNm, double speedKt)
	{
		if (speedKt <= 0.01)
		{
			return 0.0;
		}
		return distanceNm / speedKt * 60.0;
	}

	public static double DistanceNm(double timeMinutes, double speedKt)
	{
		return speedKt * (timeMinutes / 60.0);
	}

	public static double SpeedKt(double distanceNm, double timeMinutes)
	{
		if (timeMinutes <= 0.01)
		{
			return 0.0;
		}
		return distanceNm / (timeMinutes / 60.0);
	}

	public static double FuelUsed(double burnPerHour, double timeMinutes)
	{
		return burnPerHour * (timeMinutes / 60.0);
	}
}
