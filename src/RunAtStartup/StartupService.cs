using Microsoft.Win32;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;

namespace RunAtStartup;

/// <summary>
/// Registers an unpackaged executable to start when the current user logs in.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><description>Windows: a value named <see cref="Name"/> under <c>HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run</c>.</description></item>
/// <item><description>Linux: <c>$XDG_CONFIG_HOME/autostart/{Name}.desktop</c>, or <c>~/.config/autostart</c> when <c>XDG_CONFIG_HOME</c> is unset or not an absolute path.</description></item>
/// <item><description>macOS: <c>~/Library/LaunchAgents/{MacOSLabel}.plist</c>. The file is only written; <c>launchctl</c> is not invoked, so it takes effect at the next login.</description></item>
/// </list>
/// Failures to read or write the registration are not handled; exceptions such as <see cref="IOException"/>,
/// <see cref="UnauthorizedAccessException"/> and, on Windows, <see cref="System.Security.SecurityException"/> propagate to the caller.
/// </remarks>
[SupportedOSPlatform("windows")]
[SupportedOSPlatform("linux")]
[SupportedOSPlatform("macos")]
public sealed class StartupService
{
	private const string WindowsRunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

	private readonly string? _directory;

	/// <summary>
	/// Initializes a new instance of the <see cref="StartupService"/> class.
	/// </summary>
	/// <param name="name">The Windows Run value name, which is also the Linux <c>.desktop</c> file name and its <c>Name</c> field.</param>
	/// <param name="macOSLabel">The macOS LaunchAgent <c>Label</c>, which is also the <c>.plist</c> file name.</param>
	/// <exception cref="ArgumentNullException"><paramref name="name"/> or <paramref name="macOSLabel"/> is <see langword="null"/>.</exception>
	/// <exception cref="ArgumentException"><paramref name="name"/> or <paramref name="macOSLabel"/> is empty, or contains a control character, <c>/</c> or <c>\</c>; or <paramref name="name"/> starts with <c>.</c>.</exception>
	public StartupService(string name, string macOSLabel)
	{
		ValidateFileName(name);

		// systemd-xdg-autostart-generator 跳过以 . 开头的文件，这样的登记不会启动。
		// Name 也是 Linux 文件名，和 / 与 \ 一样在所有平台上拒绝，跨平台程序在任一平台上都能及早发现
		if (name.StartsWith('.'))
		{
			throw new ArgumentException("The name cannot start with '.'.", nameof(name));
		}

		ValidateFileName(macOSLabel);
		Name = name;
		MacOSLabel = macOSLabel;
	}

	// 测试用：Linux 和 macOS 上把登记文件放到指定目录，避免改动当前用户的真实登记
	internal StartupService(string name, string macOSLabel, string directory) : this(name, macOSLabel)
	{
		_directory = directory;
	}

	/// <summary>
	/// Gets the Windows Run value name, which is also the Linux <c>.desktop</c> file name and its <c>Name</c> field.
	/// </summary>
	public string Name { get; }

	/// <summary>
	/// Gets the macOS LaunchAgent <c>Label</c>, which is also the <c>.plist</c> file name.
	/// </summary>
	public string MacOSLabel { get; }

	/// <summary>
	/// Gets a value indicating whether the current platform is supported.
	/// </summary>
	[SupportedOSPlatformGuard("windows")]
	[SupportedOSPlatformGuard("linux")]
	[SupportedOSPlatformGuard("macos")]
	public static bool IsSupported => OperatingSystem.IsWindows() || OperatingSystem.IsLinux() || OperatingSystem.IsMacOS();

	/// <summary>
	/// Determines whether a registration with this name exists, regardless of what it starts.
	/// </summary>
	/// <returns><see langword="true"/> if a registration exists; otherwise, <see langword="false"/>.</returns>
	/// <exception cref="PlatformNotSupportedException">The current platform is not supported.</exception>
	public bool Exists()
	{
		if (OperatingSystem.IsWindows())
		{
			using RegistryKey? key = Registry.CurrentUser.OpenSubKey(WindowsRunKey);
			return key?.GetValue(Name) is not null;
		}

		return File.Exists(GetFilePath());
	}

	/// <summary>
	/// Determines whether a registration exists and is exactly what <see cref="Set"/> would write for the same executable and arguments.
	/// </summary>
	/// <param name="executablePath">The full path of the executable.</param>
	/// <param name="arguments">The arguments passed to the executable.</param>
	/// <returns><see langword="true"/> if the registration matches; otherwise, <see langword="false"/>.</returns>
	/// <remarks>
	/// The Windows command line is compared case-insensitively; the Linux and macOS files are compared ordinally.
	/// A registration that cannot be found when it is read, such as a dangling symbolic link, does not match.
	/// </remarks>
	/// <exception cref="ArgumentNullException"><paramref name="executablePath"/> or one of <paramref name="arguments"/> is <see langword="null"/>.</exception>
	/// <exception cref="ArgumentException"><paramref name="executablePath"/> is empty, contains <c>\0</c>, or contains <c>"</c> on Windows; or one of <paramref name="arguments"/> contains <c>\0</c>.</exception>
	/// <exception cref="PlatformNotSupportedException">The current platform is not supported.</exception>
	public bool Check(string executablePath, params ReadOnlySpan<string> arguments)
	{
		ValidateCommand(executablePath, arguments);

		if (OperatingSystem.IsWindows())
		{
			string expected = WindowsCommandLine.Create(executablePath, arguments);
			using RegistryKey? key = Registry.CurrentUser.OpenSubKey(WindowsRunKey);
			// Windows 路径不区分大小写，同一个程序的登记可能和传入的路径只差大小写
			return key?.GetValue(Name) is string command && command.Equals(expected, StringComparison.OrdinalIgnoreCase);
		}

		string path = GetFilePath();

		// File.Exists 对失效的符号链接也返回 true，判断之后文件也可能被删除，打开时仍会找不到文件
		try
		{
			return File.Exists(path) && File.ReadAllText(path).Equals(CreateFile(executablePath, arguments), StringComparison.Ordinal);
		}
		catch (IOException exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
		{
			return false;
		}
	}

	/// <summary>
	/// Creates or replaces the registration so that the executable starts with the arguments when the current user logs in.
	/// </summary>
	/// <param name="executablePath">The full path of the executable.</param>
	/// <param name="arguments">The arguments passed to the executable.</param>
	/// <exception cref="ArgumentNullException"><paramref name="executablePath"/> or one of <paramref name="arguments"/> is <see langword="null"/>.</exception>
	/// <exception cref="ArgumentException"><paramref name="executablePath"/> is empty, contains <c>\0</c>, or contains <c>"</c> on Windows; or one of <paramref name="arguments"/> contains <c>\0</c>.</exception>
	/// <exception cref="System.Text.EncoderFallbackException">On Linux and macOS, <paramref name="executablePath"/>, one of <paramref name="arguments"/>, or the name written to the file (<see cref="Name"/> on Linux, <see cref="MacOSLabel"/> on macOS) contains an unpaired surrogate, which cannot be encoded as UTF-8.</exception>
	/// <exception cref="PlatformNotSupportedException">The current platform is not supported.</exception>
	public void Set(string executablePath, params ReadOnlySpan<string> arguments)
	{
		ValidateCommand(executablePath, arguments);

		if (OperatingSystem.IsWindows())
		{
			string command = WindowsCommandLine.Create(executablePath, arguments);
			using RegistryKey key = Registry.CurrentUser.CreateSubKey(WindowsRunKey);
			key.SetValue(Name, command);
			return;
		}

		(string directory, string fileName) = GetFileLocation();
		Directory.CreateDirectory(directory);

		// 先写同目录的临时文件再改名替换：写入失败时原有登记保持不变；登记是符号链接时只替换链接本身，不改写链接目标。
		// 临时文件名以 . 开头且没有 .desktop/.plist 后缀，不会被当成登记；
		// 不含登记文件名，否则登记文件名接近 NAME_MAX（255 字节）时临时文件名会超长
		string temp = Path.Combine(directory, $".{Guid.NewGuid():N}.tmp");

		try
		{
			File.WriteAllText(temp, CreateFile(executablePath, arguments));
			File.Move(temp, Path.Combine(directory, fileName), overwrite: true);
		}
		finally
		{
			File.Delete(temp);
		}
	}

	/// <summary>
	/// Removes the registration. Does nothing if there is none.
	/// </summary>
	/// <exception cref="PlatformNotSupportedException">The current platform is not supported.</exception>
	public void Delete()
	{
		if (OperatingSystem.IsWindows())
		{
			using RegistryKey? key = Registry.CurrentUser.OpenSubKey(WindowsRunKey, writable: true);
			key?.DeleteValue(Name, throwOnMissingValue: false);
			return;
		}

		string path = GetFilePath();

		// Unix 上目录不存在时 File.Delete 会抛 DirectoryNotFoundException
		if (File.Exists(path))
		{
			File.Delete(path);
		}
	}

	private (string Directory, string FileName) GetFileLocation()
	{
		if (OperatingSystem.IsMacOS())
		{
			string directory = _directory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "LaunchAgents");
			return (directory, $"{MacOSLabel}.plist");
		}

		if (OperatingSystem.IsLinux())
		{
			// Unix 上 ApplicationData 即 $XDG_CONFIG_HOME，未设置或不是绝对路径时为 ~/.config；
			// 该目录不存在时默认选项会返回空字符串，拼出相对当前目录的路径，所以要 DoNotVerify
			string directory = _directory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify), "autostart");
			return (directory, $"{Name}.desktop");
		}

		throw new PlatformNotSupportedException();
	}

	private string GetFilePath()
	{
		(string directory, string fileName) = GetFileLocation();
		return Path.Combine(directory, fileName);
	}

	private string CreateFile(string executablePath, ReadOnlySpan<string> arguments)
	{
		return OperatingSystem.IsMacOS() ? LaunchAgent.Create(MacOSLabel, executablePath, arguments) : DesktopEntry.Create(Name, executablePath, arguments);
	}

	private static void ValidateFileName(string value, [CallerArgumentExpression(nameof(value))] string? paramName = null)
	{
		ArgumentException.ThrowIfNullOrEmpty(value, paramName);

		foreach (char c in value)
		{
			if (char.IsControl(c) || c is '/' or '\\')
			{
				throw new ArgumentException("The value cannot contain control characters, '/' or '\\'.", paramName);
			}
		}
	}

	private static void ValidateCommand(string executablePath, ReadOnlySpan<string> arguments)
	{
		ArgumentException.ThrowIfNullOrEmpty(executablePath);

		// 命令行和进程参数最终都是以 NUL 结尾的字符串，NUL 之后的内容会被截掉
		if (executablePath.Contains('\0'))
		{
			throw new ArgumentException("The value cannot contain '\\0'.", nameof(executablePath));
		}

		foreach (string argument in arguments)
		{
			ArgumentNullException.ThrowIfNull(argument, nameof(arguments));

			if (argument.Contains('\0'))
			{
				throw new ArgumentException("An argument cannot contain '\\0'.", nameof(arguments));
			}
		}
	}
}
