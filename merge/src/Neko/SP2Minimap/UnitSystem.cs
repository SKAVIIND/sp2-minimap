using System;

namespace SP2Minimap;

public static class UnitSystem
{
	private const float FT_PER_M = 3.28084f;

	private const float M_PER_NM = 1852f;

	private const float M_PER_MI = 1609.34f;

	private const float MPH_PER_MPS = 2.23694f;

	private const float KTS_PER_MPS = 1.94384f;

	public static UnitKind Kind
	{
		get
		{
			string text = (Plugin.CfgUnitSystem.Value ?? "Metric").Trim();
			if (text.Equals("Imperial", StringComparison.OrdinalIgnoreCase))
			{
				return UnitKind.Imperial;
			}
			if (text.Equals("Nautical", StringComparison.OrdinalIgnoreCase))
			{
				return UnitKind.Nautical;
			}
			return UnitKind.Metric;
		}
	}

	public static string HeightUnitLabel
	{
		get
		{
			if (Kind != UnitKind.Metric)
			{
				return "ft";
			}
			return "m";
		}
	}

	public static string SpeedUnitLabel => Kind switch
	{
		UnitKind.Imperial => "mph", 
		UnitKind.Nautical => "kts", 
		_ => "km/h", 
	};

	public static float MetersToDisplay(float m)
	{
		if (Kind != UnitKind.Metric)
		{
			return m * 3.28084f;
		}
		return m;
	}

	public static float DisplayToMeters(float v)
	{
		if (Kind != UnitKind.Metric)
		{
			return v / 3.28084f;
		}
		return v;
	}

	public static float MpsToDisplay(float mps)
	{
		return Kind switch
		{
			UnitKind.Imperial => mps * 2.23694f, 
			UnitKind.Nautical => mps * 1.94384f, 
			_ => mps * 3.6f, 
		};
	}

	public static float DisplayToMps(float v)
	{
		return Kind switch
		{
			UnitKind.Imperial => v / 2.23694f, 
			UnitKind.Nautical => v / 1.94384f, 
			_ => v / 3.6f, 
		};
	}

	public static string VerticalSpeedUnitLabel => (Kind == UnitKind.Metric) ? "m/s" : "fpm";

	public static float FpmToDisplay(float fpm)
	{
		if (Kind == UnitKind.Metric)
		{
			return fpm * 0.00508f;
		}
		return fpm;
	}

	public static float DisplayToFpm(float v)
	{
		if (Kind == UnitKind.Metric)
		{
			return v / 0.00508f;
		}
		return v;
	}

	public static string FormatDistance(float m)
	{
		switch (Kind)
		{
		case UnitKind.Imperial:
			if (m >= 1609.34f)
			{
				return (m / 1609.34f).ToString("F1") + " mi";
			}
			return (m * 3.28084f).ToString("F0") + " ft";
		case UnitKind.Nautical:
			if (m >= 1852f)
			{
				return (m / 1852f).ToString("F2") + " nm";
			}
			return (m * 3.28084f).ToString("F0") + " ft";
		default:
			if (m >= 1000f)
			{
				return (m / 1000f).ToString("F1") + " km";
			}
			return m.ToString("F0") + " m";
		}
	}

	public static string FormatSpeed(float mps)
	{
		return MpsToDisplay(mps).ToString("F0") + " " + SpeedUnitLabel;
	}
}
