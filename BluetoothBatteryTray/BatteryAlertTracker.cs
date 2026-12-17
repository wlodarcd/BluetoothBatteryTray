namespace BluetoothBatteryTray;

/// <summary>
/// Decides when a device's battery has newly crossed a warning threshold, so each
/// threshold notifies once per discharge instead of on every refresh.
/// </summary>
public sealed class BatteryAlertTracker
{
    public static readonly IReadOnlyList<int> Thresholds = [50, 20, 5];

    private readonly Dictionary<string, int> _lastThreshold = [];

    /// <summary>
    /// Returns the threshold to announce, or null if nothing new crossed.
    /// If several thresholds were skipped at once (for example first seen at 15%),
    /// only the lowest crossed one is returned.
    /// </summary>
    public int? Evaluate(string deviceKey, int percentage)
    {
        int? current = null;
        foreach (var threshold in Thresholds)
        {
            if (percentage <= threshold && (current is null || threshold < current))
            {
                current = threshold;
            }
        }

        if (current is null)
        {
            // Back above every threshold (charged): re-arm all of them.
            _lastThreshold.Remove(deviceKey);
            return null;
        }

        var last = _lastThreshold.GetValueOrDefault(deviceKey, int.MaxValue);
        _lastThreshold[deviceKey] = current.Value;

        // Rising (for example 5% -> 15% while charging) re-arms without notifying.
        return current < last ? current : null;
    }
}
