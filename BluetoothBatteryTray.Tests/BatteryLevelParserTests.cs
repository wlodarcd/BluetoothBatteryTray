using BluetoothBatteryTray;

namespace BluetoothBatteryTray.Tests;

[TestClass]
public sealed class BatteryLevelParserTests
{
    [TestMethod]
    [DataRow((byte)0, 0)]
    [DataRow((byte)47, 47)]
    [DataRow((byte)100, 100)]
    public void TryParseAcceptsBatteryPercentages(byte value, int expected)
    {
        var parsed = BatteryLevelParser.TryParse([value], out var percentage);

        Assert.IsTrue(parsed);
        Assert.AreEqual(expected, percentage);
    }

    [TestMethod]
    public void TryParseRejectsInvalidCharacteristicValues()
    {
        Assert.IsFalse(BatteryLevelParser.TryParse([], out _));
        Assert.IsFalse(BatteryLevelParser.TryParse([50, 51], out _));
        Assert.IsFalse(BatteryLevelParser.TryParse([101], out _));
    }
}
