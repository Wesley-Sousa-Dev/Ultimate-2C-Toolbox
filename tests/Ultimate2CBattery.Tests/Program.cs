using Ultimate2CBattery;

// Usage: dotnet run --project tests/Ultimate2CBattery.Tests [-- <Steam logs folder>]
// With a real Steam logs folder, it also replays those logs and checks that no menu ends up stuck open.
Loc.Use(portuguese: false);
NotificationTests.Run();
BatteryReadingTests.Run();
MappingTests.Run();
SteamMenuTests.Run();
InstallationTests.Run();
ThemeTests.Run();
AnimationTests.Run();
await FirmwareTests.Run();
await PatchToolSourceTests.Run();
LocalizationTests.Run();
if (args.Length > 0) SteamMenuTests.Replay(args[0]);
return Check.Summary();
