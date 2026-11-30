using System.Runtime.Versioning;
using System.Text;
using TUnit.Assertions.Enums;
using TUnit.Core.Enums;

namespace RunAtStartup.Tests;

[RunOn(OS.Linux | OS.MacOs)]
[SupportedOSPlatform("linux")]
[SupportedOSPlatform("macos")]
public sealed class StartupFileTests : IDisposable
{
	private const string ExecutablePath = "/opt/My App/app";

	private readonly string _root = Path.Combine(Path.GetTempPath(), $"RunAtStartup.Tests.{Guid.NewGuid():N}");

	private readonly StartupService _service;

	public StartupFileTests()
	{
		// 目录先不创建，以覆盖 Set 创建目录、目录不存在时 Delete 无操作的情况
		_service = new StartupService("My App", "com.example.my-app", StartupDirectory);
	}

	private string StartupDirectory => Path.Combine(_root, "startup");

	private string FilePath => Path.Combine(StartupDirectory, OperatingSystem.IsMacOS() ? "com.example.my-app.plist" : "My App.desktop");

	public void Dispose()
	{
		if (Directory.Exists(_root))
		{
			Directory.Delete(_root, recursive: true);
		}
	}

	[Test]
	public async Task SetsChecksAndDeletes()
	{
		await Assert.That(_service.Exists()).IsFalse();
		await Assert.That(_service.Check(ExecutablePath, "--minimized")).IsFalse();
		await Assert.That(_service.Delete).ThrowsNothing();

		_service.Set(ExecutablePath, "--minimized", "a b");

		await Assert.That(File.Exists(FilePath)).IsTrue();
		await Assert.That(_service.Exists()).IsTrue();
		await Assert.That(_service.Check(ExecutablePath, "--minimized", "a b")).IsTrue();
		await Assert.That(_service.Check(ExecutablePath.ToUpperInvariant(), "--minimized", "a b")).IsFalse();
		await Assert.That(_service.Check(ExecutablePath, "--minimized")).IsFalse();

		_service.Set(ExecutablePath);

		await Assert.That(_service.Check(ExecutablePath)).IsTrue();

		_service.Delete();

		await Assert.That(File.Exists(FilePath)).IsFalse();
		await Assert.That(_service.Exists()).IsFalse();
		await Assert.That(_service.Check(ExecutablePath)).IsFalse();
		await Assert.That(_service.Delete).ThrowsNothing();
	}

	[Test]
	public async Task MatchesBilibiliLiveRecordDownLoader()
	{
		StartupService service = new(BilibiliLiveRecordDownLoaderOutput.Name, BilibiliLiveRecordDownLoaderOutput.MacOSLabel, StartupDirectory);
		(string fileName, string content, string executablePath) = OperatingSystem.IsMacOS()
			? ($"{BilibiliLiveRecordDownLoaderOutput.MacOSLabel}.plist", BilibiliLiveRecordDownLoaderOutput.LaunchAgent, BilibiliLiveRecordDownLoaderOutput.MacOSPath)
			: ($"{BilibiliLiveRecordDownLoaderOutput.Name}.desktop", BilibiliLiveRecordDownLoaderOutput.DesktopEntry, BilibiliLiveRecordDownLoaderOutput.LinuxPath);

		service.Set(executablePath, BilibiliLiveRecordDownLoaderOutput.MinimizedArgument);

		// 按字节比较才能发现 BOM、编码或行尾的差异
		await Assert.That(await File.ReadAllBytesAsync(Path.Combine(StartupDirectory, fileName))).IsEquivalentTo(Encoding.UTF8.GetBytes(content), CollectionOrdering.Matching);
		await Assert.That(service.Check(executablePath, BilibiliLiveRecordDownLoaderOutput.MinimizedArgument)).IsTrue();
		await Assert.That(service.Check(executablePath, BilibiliLiveRecordDownLoaderOutput.LegacySilentArgument)).IsFalse();
	}

	[Test]
	public async Task ExistsRegardlessOfContent()
	{
		Directory.CreateDirectory(StartupDirectory);
		await File.WriteAllTextAsync(FilePath, "unrelated");

		await Assert.That(_service.Exists()).IsTrue();
		await Assert.That(_service.Check(ExecutablePath)).IsFalse();
	}

	[Test]
	public async Task IgnoresDirectoryAtRegistrationPath()
	{
		Directory.CreateDirectory(FilePath);

		await Assert.That(_service.Exists()).IsFalse();
		await Assert.That(_service.Check(ExecutablePath)).IsFalse();
	}

	[Test]
	public async Task KeepsRegistrationWhenSetFails()
	{
		_service.Set(ExecutablePath);

		// 孤立的代理项无法编码成 UTF-8，写文件时才会失败
		await Assert.That(() => _service.Set(ExecutablePath, "\uD800")).ThrowsExactly<EncoderFallbackException>();
		await Assert.That(_service.Check(ExecutablePath)).IsTrue();
		await Assert.That(Directory.GetFiles(StartupDirectory)).IsEquivalentTo([FilePath]);
	}

	[Test]
	public async Task RejectsInvalidCommand()
	{
		await Assert.That(() => _service.Set(null!)).ThrowsExactly<ArgumentNullException>().WithParameterName("executablePath");
		await Assert.That(() => _service.Set("")).ThrowsExactly<ArgumentException>().WithParameterName("executablePath");
		await Assert.That(() => _service.Set("/a\0b")).ThrowsExactly<ArgumentException>().WithParameterName("executablePath");
		await Assert.That(() => _service.Set(ExecutablePath, "a", null!)).ThrowsExactly<ArgumentNullException>().WithParameterName("arguments");
		await Assert.That(() => _service.Set(ExecutablePath, "a\0b")).ThrowsExactly<ArgumentException>().WithParameterName("arguments");
		await Assert.That(Directory.Exists(StartupDirectory)).IsFalse();
	}

	[Test]
	public async Task SetsNameNearFileNameLimit()
	{
		// 登记文件名不超过 NAME_MAX（255 字节）时，写入用的临时文件名也不能超出
		string name = new('a', 210);
		StartupService service = new(name, name, StartupDirectory);

		service.Set(ExecutablePath);

		await Assert.That(service.Check(ExecutablePath)).IsTrue();
	}

	[Test]
	public async Task ReplacesSymbolicLink()
	{
		// 指向不存在文件的链接：File.Exists 对它返回 true，按路径打开却找不到文件
		string target = Path.Combine(_root, "target");
		Directory.CreateDirectory(StartupDirectory);
		File.CreateSymbolicLink(FilePath, target);

		await Assert.That(_service.Exists()).IsTrue();
		await Assert.That(_service.Check(ExecutablePath)).IsFalse();

		_service.Set(ExecutablePath);

		await Assert.That(File.Exists(target)).IsFalse();
		await Assert.That(_service.Check(ExecutablePath)).IsTrue();
	}
}
