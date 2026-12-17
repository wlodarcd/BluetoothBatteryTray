namespace BluetoothBatteryTray;

public sealed record BatteryReading(
    string DeviceName,
    bool IsConnected,
    int? Percentage,
    string Status,
    DeviceKind Kind = DeviceKind.Other);

public static class BatteryLevelParser
{
    public static bool TryParse(ReadOnlySpan<byte> value, out int percentage)
    {
        if (value.Length != 1 || value[0] > 100)
        {
            percentage = 0;
            return false;
        }

        percentage = value[0];
        return true;
    }
}
