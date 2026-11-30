# RunAtStartup

[![CI](https://github.com/HMBSbige/RunAtStartup/actions/workflows/CI.yml/badge.svg)](https://github.com/HMBSbige/RunAtStartup/actions/workflows/CI.yml)
[![NuGet](https://img.shields.io/nuget/v/RunAtStartup.svg)](https://www.nuget.org/packages/RunAtStartup/)

Register an unpackaged executable to start when the current user logs in, on Windows, Linux and macOS.

## Usage

```csharp
using RunAtStartup;

if (StartupService.IsSupported && Environment.ProcessPath is { } executablePath)
{
	// name: Windows Run value name, Linux .desktop file name and Name field
	// macOSLabel: LaunchAgent Label and .plist file name
	StartupService service = new("MyApp", "com.example.myapp");

	// Show the state of a "run at login" toggle
	bool enabled = service.Check(executablePath, "--minimized");

	// Turn it on or off
	service.Set(executablePath, "--minimized");
	service.Delete();

	// Point a registration left by an older install location at this executable
	if (service.Exists() && !service.Check(executablePath, "--minimized"))
	{
		service.Set(executablePath, "--minimized");
	}
}
```

- `Exists()` returns whether a registration with this name exists, whatever it starts.
- `Check(path, args)` returns whether the registration exists and is exactly what `Set(path, args)` would write. Together with `Exists()`, it detects a registration left behind by an older install location.
- `Set(path, args)` creates or replaces the registration.
- `Delete()` removes the registration and does nothing if there is none.

`name` and `macOSLabel` cannot be empty or contain control characters, `/` or `\`. `name` also cannot start with `.`, because the systemd XDG autostart generator skips hidden files on Linux.

The executable path and arguments are always passed explicitly; the library never reads `Environment.ProcessPath`.

Read and write failures are not caught: `IOException`, `UnauthorizedAccessException` and, on Windows, `SecurityException` propagate to the caller. On other platforms every instance method throws `PlatformNotSupportedException`.

## Platforms

| Platform | Registration | Command line |
| --- | --- | --- |
| Windows | `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`, value `name` | The path is always quoted; an argument is quoted and escaped by the `CommandLineToArgvW` rules only when it is empty or contains whitespace or `"`. `Check` compares case-insensitively. |
| Linux | `$XDG_CONFIG_HOME/autostart/{name}.desktop` (`~/.config/autostart` when unset or not absolute) | `Exec` is escaped by the [Desktop Entry Specification](https://specifications.freedesktop.org/desktop-entry-spec/latest/). `Check` compares the whole file ordinally. |
| macOS | `~/Library/LaunchAgents/{macOSLabel}.plist` | `ProgramArguments` holds the path and each argument; `RunAtLoad` is `true`. `Check` compares the whole file ordinally. |

On macOS the file is only written; `launchctl` is not called, so the change takes effect at the next login.

## Not supported

- Registering for all users (`HKEY_LOCAL_MACHINE`, `/etc/xdg/autostart`, `/Library/LaunchAgents`).
- Packaged apps: MSIX `StartupTask`, the Flatpak background portal and macOS `SMAppService`.
- Platforms other than Windows, Linux and macOS.

## Requirements

.NET 10 or later.
