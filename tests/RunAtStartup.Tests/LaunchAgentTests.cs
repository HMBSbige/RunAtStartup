namespace RunAtStartup.Tests;

public sealed class LaunchAgentTests
{
	private const string Header =
		"<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" +
		"<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n" +
		"<plist version=\"1.0\">\n" +
		"<dict>\n" +
		"\t<key>Label</key>\n";

	private const string Footer =
		"\t</array>\n" +
		"\t<key>RunAtLoad</key>\n" +
		"\t<true/>\n" +
		"</dict>\n" +
		"</plist>\n";

	[Test]
	public async Task MatchesBilibiliLiveRecordDownLoader()
	{
		string actual = LaunchAgent.Create(BilibiliLiveRecordDownLoaderOutput.MacOSLabel, BilibiliLiveRecordDownLoaderOutput.MacOSPath, [BilibiliLiveRecordDownLoaderOutput.MinimizedArgument]);
		await Assert.That(actual).IsEqualTo(BilibiliLiveRecordDownLoaderOutput.LaunchAgent);
	}

	[Test]
	public async Task CreatesAgentWithoutArguments()
	{
		const string expected = Header +
			"\t<string>com.example.app</string>\n" +
			"\t<key>ProgramArguments</key>\n" +
			"\t<array>\n" +
			"\t\t<string>/Applications/My App.app/Contents/MacOS/My App</string>\n" +
			Footer;

		await Assert.That(LaunchAgent.Create("com.example.app", "/Applications/My App.app/Contents/MacOS/My App", [])).IsEqualTo(expected);
	}

	[Test]
	public async Task EscapesXml()
	{
		const string expected = Header +
			"\t<string>a&amp;b</string>\n" +
			"\t<key>ProgramArguments</key>\n" +
			"\t<array>\n" +
			"\t\t<string>/opt/&lt;x&gt;/&quot;q&quot;/it&apos;s</string>\n" +
			"\t\t<string></string>\n" +
			"\t\t<string>a b</string>\n" +
			"\t\t<string>$HOME `x` 100% \\</string>\n" +
			Footer;

		await Assert.That(LaunchAgent.Create("a&b", "/opt/<x>/\"q\"/it's", ["", "a b", @"$HOME `x` 100% \"])).IsEqualTo(expected);
	}
}
