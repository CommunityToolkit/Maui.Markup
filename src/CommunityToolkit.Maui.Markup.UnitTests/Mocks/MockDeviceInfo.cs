using System.Runtime.CompilerServices;

namespace CommunityToolkit.Maui.Markup.UnitTests.Mocks;

sealed class MockDeviceInfo(DevicePlatform platform, DeviceIdiom idiom) : IDeviceInfo
{
	public DevicePlatform Platform { get; } = platform;
	public DeviceIdiom Idiom { get; } = idiom;

	public string Model => "";
	public string Manufacturer => "";
	public string Name => "";
	public string VersionString => "1.0";
	public Version Version { get; } = new(1, 0);
	public DeviceType DeviceType => DeviceType.Unknown;

	// MAUI keeps this method internal for its own tests
	[UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "SetCurrent")]
	public static extern void SetCurrent([UnsafeAccessorType("Microsoft.Maui.Devices.DeviceInfo, Microsoft.Maui.Essentials")] object? deviceInfoType, IDeviceInfo? deviceInfo);
}
