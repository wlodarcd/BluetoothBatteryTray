using System.Text.RegularExpressions;

namespace BluetoothBatteryTray;

public static partial class BluetoothNodeId
{
    // Device nodes look like  BTHENUM\Dev_<ADDR>\...  while service nodes (for example the
    // Hands-Free profile, where headsets often keep their battery level) end in
    // ...&<ADDR>_C00000000. Both carry the 12-digit Bluetooth address.
    [GeneratedRegex(@"(?:\\Dev_|&)(?<address>[0-9A-Fa-f]{12})(?:_|\\|$)", RegexOptions.IgnoreCase)]
    private static partial Regex AddressPattern();

    public static string? TryGetAddress(string nodeId)
    {
        if (!nodeId.StartsWith("BTH", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var match = AddressPattern().Match(nodeId);
        return match.Success ? match.Groups["address"].Value.ToUpperInvariant() : null;
    }
}
