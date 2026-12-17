using BluetoothBatteryTray;

namespace BluetoothBatteryTray.Tests;

[TestClass]
public sealed class BatteryAlertTrackerTests
{
    [TestMethod]
    public void NoAlertAboveHighestThreshold()
    {
        var tracker = new BatteryAlertTracker();

        Assert.IsNull(tracker.Evaluate("mouse", 80));
    }

    [TestMethod]
    public void AlertsOncePerThresholdWhileDischarging()
    {
        var tracker = new BatteryAlertTracker();

        Assert.IsNull(tracker.Evaluate("mouse", 60));
        Assert.AreEqual(50, tracker.Evaluate("mouse", 50));
        Assert.IsNull(tracker.Evaluate("mouse", 49));
        Assert.AreEqual(20, tracker.Evaluate("mouse", 19));
        Assert.IsNull(tracker.Evaluate("mouse", 19));
        Assert.AreEqual(5, tracker.Evaluate("mouse", 4));
    }

    [TestMethod]
    public void FirstReadingReportsOnlyLowestCrossedThreshold()
    {
        var tracker = new BatteryAlertTracker();

        Assert.AreEqual(20, tracker.Evaluate("mouse", 15));
    }

    [TestMethod]
    public void ChargingRearmsThresholds()
    {
        var tracker = new BatteryAlertTracker();
        tracker.Evaluate("mouse", 4);

        Assert.IsNull(tracker.Evaluate("mouse", 15));
        Assert.AreEqual(5, tracker.Evaluate("mouse", 5));

        Assert.IsNull(tracker.Evaluate("mouse", 90));
        Assert.AreEqual(50, tracker.Evaluate("mouse", 40));
    }

    [TestMethod]
    public void DevicesAreTrackedIndependently()
    {
        var tracker = new BatteryAlertTracker();

        Assert.AreEqual(20, tracker.Evaluate("mouse", 18));
        Assert.AreEqual(20, tracker.Evaluate("headset", 18));
    }
}
