using System.Security;
using System.Text;

namespace RunAtStartup;

internal static class LaunchAgent
{
	// 显式写 \n：raw string 的换行取决于源码检出时的行尾设置，而内容必须与已有登记逐字节一致
	private const string Header =
		"<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" +
		"<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n" +
		"<plist version=\"1.0\">\n" +
		"<dict>\n" +
		"\t<key>Label</key>\n";

	private const string ArgumentsStart =
		"\t<key>ProgramArguments</key>\n" +
		"\t<array>\n";

	private const string Footer =
		"\t</array>\n" +
		"\t<key>RunAtLoad</key>\n" +
		"\t<true/>\n" +
		"</dict>\n" +
		"</plist>\n";

	public static string Create(string label, string executablePath, ReadOnlySpan<string> arguments)
	{
		StringBuilder builder = new(Header);
		AppendString(builder, "\t", label);
		builder.Append(ArgumentsStart);
		AppendString(builder, "\t\t", executablePath);

		foreach (string argument in arguments)
		{
			AppendString(builder, "\t\t", argument);
		}

		return builder.Append(Footer).ToString();
	}

	private static void AppendString(StringBuilder builder, string indent, string value)
	{
		builder.Append(indent).Append("<string>").Append(SecurityElement.Escape(value)).Append("</string>\n");
	}
}
