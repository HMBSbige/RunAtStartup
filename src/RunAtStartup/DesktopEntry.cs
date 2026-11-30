using System.Buffers;
using System.Text;

namespace RunAtStartup;

// https://specifications.freedesktop.org/desktop-entry-spec/latest/
internal static class DesktopEntry
{
	// 规范的保留字符之外再加 \r：systemd-xdg-autostart-generator 拆分 Exec 时也把它当作空白
	private static readonly SearchValues<char> ReservedChars = SearchValues.Create(" \t\n\r\"'\\><~|&;$*?#()`");

	public static string Create(string name, string executablePath, ReadOnlySpan<string> arguments)
	{
		// 显式写 \n：raw string 的换行取决于源码检出时的行尾设置，而内容必须与已有登记逐字节一致
		return $"[Desktop Entry]\nType=Application\nName={EscapeString(name)}\nExec={EscapeString(CreateExec(executablePath, arguments))}\nX-GNOME-Autostart-enabled=true\n";
	}

	private static string CreateExec(string executablePath, ReadOnlySpan<string> arguments)
	{
		StringBuilder builder = new();

		// 路径总是加引号，与不含保留字符时也加引号的旧登记保持一致
		AppendQuoted(builder, executablePath);

		foreach (string argument in arguments)
		{
			builder.Append(' ');

			if (argument.Length is 0 || argument.AsSpan().ContainsAny(ReservedChars))
			{
				AppendQuoted(builder, argument);
			}
			else
			{
				// % 开头的是 %f、%u 这类字段代码，字面的 % 要写成 %%
				builder.Append(argument.Replace("%", "%%", StringComparison.Ordinal));
			}
		}

		return builder.ToString();
	}

	private static void AppendQuoted(StringBuilder builder, string value)
	{
		builder.Append('"');

		foreach (char c in value)
		{
			if (c is '"' or '`' or '$' or '\\')
			{
				builder.Append('\\');
			}
			else if (c is '%')
			{
				builder.Append('%');
			}

			builder.Append(c);
		}

		builder.Append('"');
	}

	// Exec 的引号规则作用于解析后的字符串值，所以加引号转义之后还要整体再做一次 string 类型的转义
	private static string EscapeString(string value)
	{
		// 反斜杠最先替换，否则后面几步写入的反斜杠会被再次加倍
		string escaped = value
			.Replace(@"\", @"\\", StringComparison.Ordinal)
			.Replace("\n", @"\n", StringComparison.Ordinal)
			.Replace("\t", @"\t", StringComparison.Ordinal)
			.Replace("\r", @"\r", StringComparison.Ordinal);

		// 等号两侧的空白会被忽略，开头的空格必须转义才能保留
		return escaped.StartsWith(' ') ? string.Concat(@"\s", escaped.AsSpan(1)) : escaped;
	}
}
