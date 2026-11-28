using System;
using System.Globalization;

namespace SimpleATC.Sp2Bridge;

internal static class FlatJson
{
	public static string String(string json, string key)
	{
		int num = Find(json, key);
		if (num < 0)
		{
			return string.Empty;
		}
		num = json.IndexOf(':', num) + 1;
		if (num <= 0)
		{
			return string.Empty;
		}
		for (; num < json.Length && char.IsWhiteSpace(json[num]); num++)
		{
		}
		if (num >= json.Length)
		{
			return string.Empty;
		}
		if (json[num] == '"')
		{
			int num2 = json.IndexOf('"', num + 1);
			if (num2 >= 0)
			{
				return json.Substring(num + 1, num2 - num - 1);
			}
			return string.Empty;
		}
		int i;
		for (i = num; i < json.Length && json[i] != ',' && json[i] != '}'; i++)
		{
		}
		return json.Substring(num, i - num).Trim();
	}

	public static double Number(string json, string key, double fallback)
	{
		if (!double.TryParse(String(json, key), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return fallback;
		}
		return result;
	}

	public static bool Bool(string json, string key, bool fallback)
	{
		string text = String(json, key);
		if (text.Equals("true", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (text.Equals("false", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		return fallback;
	}

	private static int Find(string json, string key)
	{
		return json.IndexOf("\"" + key + "\"", StringComparison.Ordinal);
	}
}
