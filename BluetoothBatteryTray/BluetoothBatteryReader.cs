using System.Runtime.InteropServices;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Enumeration;
using Windows.Devices.Enumeration.Pnp;
using Windows.Storage.Streams;

namespace BluetoothBatteryTray;

public sealed class BluetoothBatteryReader
{
    // DEVPKEY_Bluetooth_Battery: the battery percentage Windows tracks per device node.
    private const string PnpBatteryProperty = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";
    private const string IsConnectedProperty = "System.Devices.Aep.IsConnected";
    private const string DeviceAddressProperty = "System.Devices.Aep.DeviceAddress";

    public async Task<IReadOnlyList<BatteryReading>> ReadPairedDevicesAsync()
    {
        var lowEnergy = await ReadLowEnergyDevicesAsync();
        var classic = await ReadClassicDevicesAsync();

        // Dual-mode devices can appear in both scans; keep the most informative reading.
        return lowEnergy.Concat(classic)
            .GroupBy(reading => reading.DeviceName)
            .Select(group => group
                .OrderByDescending(reading => reading.Percentage is not null)
                .ThenByDescending(reading => reading.IsConnected)
                .First())
            .Select(reading => reading.Kind == DeviceKind.Other
                ? reading with { Kind = DeviceKindResolver.FromName(reading.DeviceName) }
                : reading)
            .ToList();
    }

    /// <summary>
    /// Bluetooth Classic devices (most headphones and headsets). Windows exposes their
    /// battery level, when the device reports one, on the PnP device node.
    /// </summary>
    private static async Task<List<BatteryReading>> ReadClassicDevicesAsync()
    {
        var pairedDevices = await DeviceInformation.FindAllAsync(
            BluetoothDevice.GetDeviceSelectorFromPairingState(true),
            [IsConnectedProperty, DeviceAddressProperty]);
        var readings = new List<BatteryReading>(pairedDevices.Count);
        Dictionary<string, int>? batteryByAddress = null;

        foreach (var pairedDevice in pairedDevices)
        {
            var name = string.IsNullOrWhiteSpace(pairedDevice.Name)
                ? "Bluetooth device"
                : pairedDevice.Name;
            var isConnected = pairedDevice.Properties.TryGetValue(IsConnectedProperty, out var connected)
                && connected is true;

            if (!isConnected)
            {
                readings.Add(new BatteryReading(name, false, null, "Disconnected"));
                continue;
            }

            batteryByAddress ??= await ReadPnpBatteryLevelsAsync();
            var address = pairedDevice.Properties.TryGetValue(DeviceAddressProperty, out var value)
                ? NormalizeAddress(value?.ToString())
                : null;

            var kind = await ReadClassicKindAsync(pairedDevice.Id);
            readings.Add(address is not null && batteryByAddress.TryGetValue(address, out var percentage)
                ? new BatteryReading(name, true, percentage, "Available", kind)
                : new BatteryReading(name, true, null, "Battery level not reported", kind));
        }

        return readings;
    }

    private static async Task<DeviceKind> ReadClassicKindAsync(string deviceId)
    {
        try
        {
            using var device = await BluetoothDevice.FromIdAsync(deviceId);
            return device is null
                ? DeviceKind.Other
                : DeviceKindResolver.FromClassOfDevice(device.ClassOfDevice.RawValue);
        }
        catch (Exception exception) when (
            exception is COMException or UnauthorizedAccessException or InvalidOperationException)
        {
            return DeviceKind.Other;
        }
    }

    /// <summary>Battery percentages of Bluetooth device nodes, keyed by 12-digit address.</summary>
    private static async Task<Dictionary<string, int>> ReadPnpBatteryLevelsAsync()
    {
        var levels = new Dictionary<string, int>();
        var nodes = await PnpObject.FindAllAsync(PnpObjectType.Device, [PnpBatteryProperty]);

        foreach (var node in nodes)
        {
            if (!node.Properties.TryGetValue(PnpBatteryProperty, out var value)
                || value is not byte level
                || level > 100
                || BluetoothNodeId.TryGetAddress(node.Id) is not { } address)
            {
                continue;
            }

            levels[address] = level;
        }

        return levels;
    }

    private static string? NormalizeAddress(string? address)
    {
        var digits = address?.Replace(":", "", StringComparison.Ordinal).ToUpperInvariant();
        return digits is { Length: 12 } ? digits : null;
    }

    private static async Task<List<BatteryReading>> ReadLowEnergyDevicesAsync()
    {
        var pairedDevices = await DeviceInformation.FindAllAsync(
            BluetoothLEDevice.GetDeviceSelectorFromPairingState(true));
        var readings = new List<BatteryReading>(pairedDevices.Count);

        foreach (var pairedDevice in pairedDevices)
        {
            var name = string.IsNullOrWhiteSpace(pairedDevice.Name)
                ? "Bluetooth device"
                : pairedDevice.Name;
            var isConnected = false;

            try
            {
                using var device = await BluetoothLEDevice.FromIdAsync(pairedDevice.Id);
                if (device is null)
                {
                    readings.Add(new BatteryReading(name, false, null, "Unavailable"));
                    continue;
                }

                if (device.ConnectionStatus != BluetoothConnectionStatus.Connected)
                {
                    readings.Add(new BatteryReading(name, false, null, "Disconnected"));
                    continue;
                }

                isConnected = true;
                var kind = DeviceKindResolver.FromLowEnergyAppearance(device.Appearance.RawValue);
                readings.Add(await ReadDeviceBatteryAsync(device, name) with { Kind = kind });
            }
            catch (Exception exception) when (
                exception is COMException or UnauthorizedAccessException or InvalidOperationException)
            {
                readings.Add(new BatteryReading(
                    name,
                    isConnected,
                    null,
                    $"Unavailable: {exception.Message}"));
            }
        }

        return readings;
    }

    private static async Task<BatteryReading> ReadDeviceBatteryAsync(
        BluetoothLEDevice device,
        string name)
    {
        var services = await device.GetGattServicesForUuidAsync(
            GattServiceUuids.Battery,
            BluetoothCacheMode.Uncached);

        if (services.Status != GattCommunicationStatus.Success)
        {
            return new BatteryReading(name, true, null, $"Battery service: {services.Status}");
        }

        var batteryService = services.Services.FirstOrDefault();
        if (batteryService is null)
        {
            return new BatteryReading(name, true, null, "Battery service not exposed");
        }

        using (batteryService)
        {
            var characteristics = await batteryService.GetCharacteristicsForUuidAsync(
                GattCharacteristicUuids.BatteryLevel,
                BluetoothCacheMode.Uncached);

            if (characteristics.Status != GattCommunicationStatus.Success)
            {
                return new BatteryReading(
                    name,
                    true,
                    null,
                    $"Battery level characteristic: {characteristics.Status}");
            }

            var batteryLevel = characteristics.Characteristics.FirstOrDefault();
            if (batteryLevel is null)
            {
                return new BatteryReading(name, true, null, "Battery level characteristic not exposed");
            }

            var result = await batteryLevel.ReadValueAsync(BluetoothCacheMode.Uncached);
            if (result.Status != GattCommunicationStatus.Success)
            {
                return new BatteryReading(name, true, null, $"Battery read: {result.Status}");
            }

            if (result.Value.Length != 1)
            {
                return new BatteryReading(name, true, null, "Invalid battery value");
            }

            using var reader = DataReader.FromBuffer(result.Value);
            var value = new byte[1];
            reader.ReadBytes(value);

            return BatteryLevelParser.TryParse(value, out var percentage)
                ? new BatteryReading(name, true, percentage, "Available")
                : new BatteryReading(name, true, null, "Invalid battery value");
        }
    }
}
