using BluetoothBatteryTray;

namespace BluetoothBatteryTray.Tests;

[TestClass]
public sealed class DeviceKindResolverTests
{
    [TestMethod]
    [DataRow(0x240404u, DeviceKind.Headphones)] // Audio/Video, wearable headset
    [DataRow(0x002540u, DeviceKind.Keyboard)] // Peripheral, keyboard
    [DataRow(0x002580u, DeviceKind.Mouse)] // Peripheral, pointing device
    [DataRow(0x00025Cu, DeviceKind.Other)] // Phone
    public void ClassOfDeviceMapsToKind(uint raw, DeviceKind expected)
    {
        Assert.AreEqual(expected, DeviceKindResolver.FromClassOfDevice(raw));
    }

    [TestMethod]
    [DataRow((ushort)0x03C1, DeviceKind.Keyboard)]
    [DataRow((ushort)0x03C2, DeviceKind.Mouse)]
    [DataRow((ushort)0x0040, DeviceKind.Other)]
    public void LowEnergyAppearanceMapsToKind(ushort raw, DeviceKind expected)
    {
        Assert.AreEqual(expected, DeviceKindResolver.FromLowEnergyAppearance(raw));
    }

    [TestMethod]
    [DataRow("MX Master 3S B", DeviceKind.Mouse)]
    [DataRow("Keychron K2", DeviceKind.Keyboard)]
    [DataRow("WH-1000XM3", DeviceKind.Headphones)]
    [DataRow("G435 Bluetooth Gaming Headset", DeviceKind.Headphones)]
    [DataRow("Krux Neo3.0", DeviceKind.Other)]
    public void NameFallbackMapsToKind(string name, DeviceKind expected)
    {
        Assert.AreEqual(expected, DeviceKindResolver.FromName(name));
    }
}
