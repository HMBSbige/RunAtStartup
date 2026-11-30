namespace RunAtStartup.Tests;

public sealed class DesktopEntryTests
{
	[Test]
	public async Task MatchesBilibiliLiveRecordDownLoader()
	{
		string actual = DesktopEntry.Create(BilibiliLiveRecordDownLoaderOutput.Name, BilibiliLiveRecordDownLoaderOutput.LinuxPath, [BilibiliLiveRecordDownLoaderOutput.MinimizedArgument]);
		await Assert.That(actual).IsEqualTo(BilibiliLiveRecordDownLoaderOutput.DesktopEntry);
	}

	// 期望值用逐字字符串，反斜杠按文件中的字面计数：引号内一层转义，string 类型再加倍一层
	[Test]
	public async Task QuotesPath()
	{
		await Assert.That(GetExec(DesktopEntry.Create("App", @"/opt/my app/100%/$x/a\b", []))).IsEqualTo(@"""/opt/my app/100%%/\\$x/a\\\\b""");
	}

	[Test]
	[Arguments("--minimized", "--minimized")]
	[Arguments("-silent", "-silent")]
	[Arguments("a=b", "a=b")]
	[Arguments("", @"""""")]
	[Arguments("a b", @"""a b""")]
	[Arguments(@"a""b", @"""a\\""b""")]
	[Arguments("a'b", @"""a'b""")]
	[Arguments(@"a\b", @"""a\\\\b""")]
	[Arguments("$HOME", @"""\\$HOME""")]
	[Arguments("`x`", @"""\\`x\\`""")]
	[Arguments("100%", "100%%")]
	[Arguments("%f", "%%f")]
	[Arguments("50% off", @"""50%% off""")]
	[Arguments("a&b", @"""a&b""")]
	[Arguments("a<b", @"""a<b""")]
	[Arguments("a>b", @"""a>b""")]
	[Arguments("~/x", @"""~/x""")]
	[Arguments("a|b", @"""a|b""")]
	[Arguments("a;b", @"""a;b""")]
	[Arguments("*", @"""*""")]
	[Arguments("?", @"""?""")]
	[Arguments("#", @"""#""")]
	[Arguments("(a)", @"""(a)""")]
	[Arguments("a\tb", @"""a\tb""")]
	[Arguments("a\nb", @"""a\nb""")]
	[Arguments("a\rb", @"""a\rb""")]
	public async Task EscapesArgument(string argument, string expected)
	{
		await Assert.That(GetExec(DesktopEntry.Create("App", "/app", [argument]))).IsEqualTo($@"""/app"" {expected}");
	}

	[Test]
	[Arguments(" App", @"\sApp")]
	[Arguments("100% App", "100% App")]
	public async Task EscapesName(string name, string expected)
	{
		string entry = DesktopEntry.Create(name, "/app", []);
		await Assert.That(entry.Split('\n')).Contains($"Name={expected}");
	}

	private static string GetExec(string entry)
	{
		const string prefix = "Exec=";
		return entry.Split('\n').Single(static line => line.StartsWith(prefix, StringComparison.Ordinal)).Substring(prefix.Length);
	}
}
