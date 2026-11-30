namespace RunAtStartup.Tests;

// BilibiliLiveRecordDownLoader 自行写入的登记内容，新包必须生成逐字节相同的内容才能识别这些已有登记
internal static class BilibiliLiveRecordDownLoaderOutput
{
	public const string Name = "BilibiliLiveRecordDownLoader";

	public const string MacOSLabel = "io.github.hmbsbige.bilibililiverecorddownloader";

	public const string WindowsPath = @"C:\Program Files\BilibiliLiveRecordDownLoader\BilibiliLiveRecordDownLoader.exe";

	public const string LinuxPath = "/opt/BilibiliLiveRecordDownLoader/BilibiliLiveRecordDownLoader";

	public const string MacOSPath = "/Applications/BilibiliLiveRecordDownLoader.app/Contents/MacOS/BilibiliLiveRecordDownLoader";

	public const string MinimizedArgument = "--minimized";

	public const string LegacySilentArgument = "-silent";

	public const string WindowsCommand = "\"C:\\Program Files\\BilibiliLiveRecordDownLoader\\BilibiliLiveRecordDownLoader.exe\" --minimized";

	public const string LegacyWindowsCommand = "\"C:\\Program Files\\BilibiliLiveRecordDownLoader\\BilibiliLiveRecordDownLoader.exe\" -silent";

	public const string DesktopEntry =
		"[Desktop Entry]\n" +
		"Type=Application\n" +
		"Name=BilibiliLiveRecordDownLoader\n" +
		"Exec=\"/opt/BilibiliLiveRecordDownLoader/BilibiliLiveRecordDownLoader\" --minimized\n" +
		"X-GNOME-Autostart-enabled=true\n";

	public const string LaunchAgent =
		"<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" +
		"<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n" +
		"<plist version=\"1.0\">\n" +
		"<dict>\n" +
		"\t<key>Label</key>\n" +
		"\t<string>io.github.hmbsbige.bilibililiverecorddownloader</string>\n" +
		"\t<key>ProgramArguments</key>\n" +
		"\t<array>\n" +
		"\t\t<string>/Applications/BilibiliLiveRecordDownLoader.app/Contents/MacOS/BilibiliLiveRecordDownLoader</string>\n" +
		"\t\t<string>--minimized</string>\n" +
		"\t</array>\n" +
		"\t<key>RunAtLoad</key>\n" +
		"\t<true/>\n" +
		"</dict>\n" +
		"</plist>\n";
}
