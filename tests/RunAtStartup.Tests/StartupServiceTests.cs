using System.Runtime.Versioning;

namespace RunAtStartup.Tests;

[SupportedOSPlatform("windows")]
[SupportedOSPlatform("linux")]
[SupportedOSPlatform("macos")]
public sealed class StartupServiceTests
{
	[Test]
	public async Task IsSupportedOnCurrentPlatform()
	{
		await Assert.That(StartupService.IsSupported).IsTrue();
	}

	[Test]
	public async Task RejectsNullNames()
	{
		await Assert.That(static () => new StartupService(null!, "label")).ThrowsExactly<ArgumentNullException>().WithParameterName("name");
		await Assert.That(static () => new StartupService("name", null!)).ThrowsExactly<ArgumentNullException>().WithParameterName("macOSLabel");
	}

	[Test]
	[Arguments("")]
	[Arguments("a/b")]
	[Arguments("a\\b")]
	[Arguments("a\nb")]
	[Arguments("a\0b")]
	[Arguments("\u007f")]
	public async Task RejectsInvalidName(string value)
	{
		await Assert.That(() => new StartupService(value, "label")).ThrowsExactly<ArgumentException>().WithParameterName("name");
		await Assert.That(() => new StartupService("name", value)).ThrowsExactly<ArgumentException>().WithParameterName("macOSLabel");
	}

	[Test]
	public async Task RejectsNameStartingWithDot()
	{
		await Assert.That(static () => new StartupService(".app", "label")).ThrowsExactly<ArgumentException>().WithParameterName("name");
		await Assert.That(new StartupService("name", ".app").MacOSLabel).IsEqualTo(".app");
	}

	[Test]
	public async Task RejectsInvalidCommand()
	{
		// 这里的实例指向当前用户真实的登记位置，只调用只读的 Check，校验失效时也不会写入；
		// Set 的校验在登记位置隔离的 StartupFileTests 和 WindowsRegistryTests 里测
		StartupService service = new("name", "label");
		await Assert.That(() => service.Check(null!)).ThrowsExactly<ArgumentNullException>().WithParameterName("executablePath");
		await Assert.That(() => service.Check("")).ThrowsExactly<ArgumentException>().WithParameterName("executablePath");
		await Assert.That(() => service.Check("/a\0b")).ThrowsExactly<ArgumentException>().WithParameterName("executablePath");
		await Assert.That(() => service.Check("/app", "a", null!)).ThrowsExactly<ArgumentNullException>().WithParameterName("arguments");
		await Assert.That(() => service.Check("/app", "a\0b")).ThrowsExactly<ArgumentException>().WithParameterName("arguments");
	}
}
