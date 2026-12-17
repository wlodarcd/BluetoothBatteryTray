namespace BluetoothBatteryTray;

public enum DeviceKind
{
    Other,
    Headphones,
    Mouse,
    Keyboard,
}

public static class DeviceKindResolver
{
    private static readonly (string Needle, DeviceKind Kind)[] NameHints =
    [
        ("mouse", DeviceKind.Mouse),
        ("mx master", DeviceKind.Mouse),
        ("mx anywhere", DeviceKind.Mouse),
        ("trackball", DeviceKind.Mouse),
        ("keyboard", DeviceKind.Keyboard),
        ("keychron", DeviceKind.Keyboard),
        ("mx keys", DeviceKind.Keyboard),
        ("headphone", DeviceKind.Headphones),
        ("headset", DeviceKind.Headphones),
        ("earbuds", DeviceKind.Headphones),
        ("buds", DeviceKind.Headphones),
        ("airpods", DeviceKind.Headphones),
        ("soundcore", DeviceKind.Headphones),
        ("wh-1000", DeviceKind.Headphones),
        ("wf-1000", DeviceKind.Headphones),
    ];

    /// <summary>Bluetooth Classic class-of-device value (major class in bits 8-12).</summary>
    public static DeviceKind FromClassOfDevice(uint rawValue)
    {
        var majorClass = (rawValue >> 8) & 0x1F;
        return majorClass switch
        {
            4 => DeviceKind.Headphones, // Audio/Video
            5 => ((rawValue >> 6) & 0x3) switch // Peripheral: keyboard / pointing device bits
            {
                1 or 3 => DeviceKind.Keyboard,
                2 => DeviceKind.Mouse,
                _ => DeviceKind.Other,
            },
            _ => DeviceKind.Other,
        };
    }

    /// <summary>GAP appearance value: category in the upper 10 bits, subcategory in the lower 6.</summary>
    public static DeviceKind FromLowEnergyAppearance(ushort rawValue)
    {
        var category = rawValue >> 6;
        var subcategory = rawValue & 0x3F;
        return category == 15 // Human interface device
            ? subcategory switch
            {
                1 => DeviceKind.Keyboard,
                2 => DeviceKind.Mouse,
                _ => DeviceKind.Other,
            }
            : DeviceKind.Other;
    }

    public static DeviceKind FromName(string deviceName)
    {
        foreach (var (needle, kind) in NameHints)
        {
            if (deviceName.Contains(needle, StringComparison.OrdinalIgnoreCase))
            {
                return kind;
            }
        }

        return DeviceKind.Other;
    }
}
