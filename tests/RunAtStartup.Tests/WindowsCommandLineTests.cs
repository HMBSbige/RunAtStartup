using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using TUnit.Assertions.Enums;
using TUnit.Core.Enums;

namespace RunAtStartup.Tests;

public sealed partial class WindowsCommandLineTests
{
	[Test]
	[Arguments(BilibiliLiveRecordDownLoaderOutput.MinimizedArgument, BilibiliLiveRecordDownLoaderOutput.WindowsCommand)]
	[Arguments(BilibiliLiveRecordDownLoaderOutput.LegacySilentArgument, BilibiliLiveRecordDownLoaderOutput.LegacyWindowsCommand)]
	public async Task MatchesBilibiliLiveRecordDownLoader(string argument, string expected)
	{
		await Assert.That(WindowsCommandLine.Create(BilibiliLiveRecordDownLoaderOutput.WindowsPath, [argument])).IsEqualTo(expected);
	}

	[Test]
	public async Task QuotesPathWithoutArguments()
	{
		await Assert.That(WindowsCommandLine.Create(@"C:\app.exe", [])).IsEqualTo(@"""C:\app.exe""");
	}

	[Test]
	public async Task SeparatesArgumentsWithSpace()
	{
		await Assert.That(WindowsCommandLine.Create(@"C:\app.exe", ["-a", "b c", "d"])).IsEqualTo(@"""C:\app.exe"" -a ""b c"" d");
	}

	// 期望值用逐字字符串，反斜杠按字面计数
	[Test]
	[Arguments("", @"""""")]
	[Arguments("a b", @"""a b""")]
	[Arguments("a\tb", "\"a\tb\"")]
	[Arguments(@"a""b", @"""a\""b""")]
	[Arguments(@"C:\dir\", @"C:\dir\")]
	[Arguments(@"a\\b", @"a\\b")]
	[Arguments(@"C:\my dir\", @"""C:\my dir\\""")]
	[Arguments(@"a\""b", @"""a\\\""b""")]
	[Arguments(@"a\\""b", @"""a\\\\\""b""")]
	[Arguments(@"a\b c", @"""a\b c""")]
	[Arguments("$HOME`x`100%&<|^", "$HOME`x`100%&<|^")]
	public async Task EscapesArgument(string argument, string expected)
	{
		await Assert.That(WindowsCommandLine.Create(@"C:\app.exe", [argument])).IsEqualTo($@"""C:\app.exe"" {expected}");
	}

	[Test]
	[RunOn(OS.Windows)]
	[SupportedOSPlatform("windows")]
	public async Task RoundTripsThroughCommandLineToArgvW()
	{
		string[] arguments = ["--minimized", "", "a b", @"a""b", @"a\""b", @"C:\my dir\", @"C:\dir\", @"a\\""b", @"""", @"\", "$HOME %PATH% & < > | ^", "a\tb", @"a\b c", @"a\\b"];
		const string path = @"C:\Program Files\My App\app.exe";
		string[] actual = CommandLineToArgv(WindowsCommandLine.Create(path, arguments));
		await Assert.That(actual).IsEquivalentTo([path, .. arguments], CollectionOrdering.Matching);
	}

	[SupportedOSPlatform("windows")]
	private static string[] CommandLineToArgv(string commandLine)
	{
		nint argv = CommandLineToArgvW(commandLine, out int count);

		if (argv is 0)
		{
			throw new Win32Exception();
		}

		try
		{
			string[] result = new string[count];

			for (int i = 0; i < count; ++i)
			{
				result[i] = Marshal.PtrToStringUni(Marshal.ReadIntPtr(argv, i * nint.Size)) ?? string.Empty;
			}

			return result;
		}
		finally
		{
			LocalFree(argv);
		}
	}

	[LibraryImport("shell32.dll", EntryPoint = "CommandLineToArgvW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
	private static partial nint CommandLineToArgvW(string commandLine, out int count);

	[LibraryImport("kernel32.dll")]
	private static partial nint LocalFree(nint memory);
}
