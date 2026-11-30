using System.Text;

namespace RunAtStartup;

internal static class WindowsCommandLine
{
	public static string Create(string executablePath, ReadOnlySpan<string> arguments)
	{
		// Windows 文件名不能含引号，所以路径直接加引号即可，不需要转义
		if (executablePath.Contains('"'))
		{
			throw new ArgumentException("A Windows executable path cannot contain '\"'.", nameof(executablePath));
		}

		StringBuilder builder = new();
		builder.Append('"').Append(executablePath).Append('"');

		foreach (string argument in arguments)
		{
			builder.Append(' ');
			AppendArgument(builder, argument);
		}

		return builder.ToString();
	}

	// 与 runtime 的 PasteArguments 相同，按 CommandLineToArgvW 的规则还原
	private static void AppendArgument(StringBuilder builder, string argument)
	{
		if (argument.Length is not 0 && !ContainsWhitespaceOrQuote(argument))
		{
			builder.Append(argument);
			return;
		}

		builder.Append('"');

		int index = 0;

		while (index < argument.Length)
		{
			char c = argument[index++];

			if (c is '\\')
			{
				int backslashCount = 1;

				while (index < argument.Length && argument[index] is '\\')
				{
					++index;
					++backslashCount;
				}

				// 反斜杠只有紧接引号时才是转义符，包括结尾那个闭合引号
				if (index == argument.Length)
				{
					builder.Append('\\', backslashCount * 2);
				}
				else if (argument[index] is '"')
				{
					builder.Append('\\', backslashCount * 2 + 1).Append('"');
					++index;
				}
				else
				{
					builder.Append('\\', backslashCount);
				}

				continue;
			}

			if (c is '"')
			{
				builder.Append('\\');
			}

			builder.Append(c);
		}

		builder.Append('"');
	}

	private static bool ContainsWhitespaceOrQuote(string argument)
	{
		foreach (char c in argument)
		{
			if (char.IsWhiteSpace(c) || c is '"')
			{
				return true;
			}
		}

		return false;
	}
}
