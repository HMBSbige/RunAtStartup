using Microsoft.Win32;
using System.Runtime.Versioning;
using TUnit.Core.Enums;

namespace RunAtStartup.Tests;

[RunOn(OS.Windows)]
[SupportedOSPlatform("windows")]
public sealed class WindowsRegistryTests : IDisposable
{
	private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

	private const string ExecutablePath = @"C:\Program Files\My App\app.exe";

	private readonly StartupService _service = new($"RunAtStartup.Tests.{Guid.NewGuid():N}", "label");

	public void Dispose()
	{
		using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
		key?.DeleteValue(_service.Name, throwOnMissingValue: false);
	}

	[Test]
	public async Task SetsChecksAndDeletes()
	{
		await Assert.That(_service.Exists()).IsFalse();
		await Assert.That(_service.Check(ExecutablePath, "--minimized")).IsFalse();

		_service.Set(ExecutablePath, "--minimized", "a b");

		await Assert.That(ReadValue()).IsEqualTo("\"C:\\Program Files\\My App\\app.exe\" --minimized \"a b\"");
		await Assert.That(_service.Exists()).IsTrue();
		await Assert.That(_service.Check(ExecutablePath, "--minimized", "a b")).IsTrue();
		await Assert.That(_service.Check(ExecutablePath.ToUpperInvariant(), "--minimized", "a b")).IsTrue();
		await Assert.That(_service.Check(ExecutablePath, "--minimized")).IsFalse();
		await Assert.That(_service.Check(@"C:\Other\app.exe", "--minimized", "a b")).IsFalse();

		_service.Set(ExecutablePath);

		await Assert.That(ReadValue()).IsEqualTo("\"C:\\Program Files\\My App\\app.exe\"");
		await Assert.That(_service.Check(ExecutablePath)).IsTrue();

		_service.Delete();

		await Assert.That(ReadValue()).IsNull();
		await Assert.That(_service.Exists()).IsFalse();
		await Assert.That(_service.Check(ExecutablePath)).IsFalse();
		await Assert.That(_service.Delete).ThrowsNothing();
	}

	[Test]
	[Arguments(BilibiliLiveRecordDownLoaderOutput.WindowsCommand, BilibiliLiveRecordDownLoaderOutput.MinimizedArgument, BilibiliLiveRecordDownLoaderOutput.LegacySilentArgument)]
	[Arguments(BilibiliLiveRecordDownLoaderOutput.LegacyWindowsCommand, BilibiliLiveRecordDownLoaderOutput.LegacySilentArgument, BilibiliLiveRecordDownLoaderOutput.MinimizedArgument)]
	public async Task RecognizesBilibiliLiveRecordDownLoaderRegistration(string command, string argument, string otherArgument)
	{
		WriteValue(command);

		await Assert.That(_service.Exists()).IsTrue();
		await Assert.That(_service.Check(BilibiliLiveRecordDownLoaderOutput.WindowsPath, argument)).IsTrue();
		await Assert.That(_service.Check(BilibiliLiveRecordDownLoaderOutput.WindowsPath, otherArgument)).IsFalse();
	}

	[Test]
	public async Task RejectsQuoteInPath()
	{
		await Assert.That(() => _service.Set(@"C:\a""b.exe")).ThrowsExactly<ArgumentException>().WithParameterName("executablePath");
		await Assert.That(() => _service.Check(@"C:\a""b.exe")).ThrowsExactly<ArgumentException>().WithParameterName("executablePath");
	}

	[Test]
	public async Task RejectsInvalidCommand()
	{
		await Assert.That(() => _service.Set(null!)).ThrowsExactly<ArgumentNullException>().WithParameterName("executablePath");
		await Assert.That(() => _service.Set("")).ThrowsExactly<ArgumentException>().WithParameterName("executablePath");
		await Assert.That(() => _service.Set("C:\\a\0b.exe")).ThrowsExactly<ArgumentException>().WithParameterName("executablePath");
		await Assert.That(() => _service.Set(ExecutablePath, "a", null!)).ThrowsExactly<ArgumentNullException>().WithParameterName("arguments");
		await Assert.That(() => _service.Set(ExecutablePath, "a\0b")).ThrowsExactly<ArgumentException>().WithParameterName("arguments");
		await Assert.That(_service.Exists()).IsFalse();
	}

	[Test]
	public async Task ExistsRegardlessOfValue()
	{
		WriteValue("unrelated.exe");

		await Assert.That(_service.Exists()).IsTrue();
		await Assert.That(_service.Check(ExecutablePath)).IsFalse();
	}

	private string? ReadValue()
	{
		using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKey);
		return key?.GetValue(_service.Name) as string;
	}

	private void WriteValue(string value)
	{
		using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey);
		key.SetValue(_service.Name, value);
	}
}
