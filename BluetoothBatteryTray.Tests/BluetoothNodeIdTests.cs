using BluetoothBatteryTray;

namespace BluetoothBatteryTray.Tests;

[TestClass]
public sealed class BluetoothNodeIdTests
{
    [TestMethod]
    [DataRow(@"BTHENUM\Dev_40589956976A\7&10c9280&0&BluetoothDevice_40589956976A", "40589956976A")]
    [DataRow(@"BTHENUM\{0000111E-0000-1000-8000-00805F9B34FB}_VID&000107E3_PID&2002\7&10C9280&0&40589956976A_C00000000", "40589956976A")]
    [DataRow(@"BTHLE\Dev_d308527ccdf1\7&17c1dbe8&0&d308527ccdf1", "D308527CCDF1")]
    public void ExtractsAddressFromDeviceAndServiceNodes(string nodeId, string expected)
    {
        Assert.AreEqual(expected, BluetoothNodeId.TryGetAddress(nodeId));
    }

    [TestMethod]
    [DataRow(@"PCI\VEN_8086&DEV_7A0D&SUBSYS_8CA4103C&REV_11\3&11583659&0&F8")]
    [DataRow(@"USB\VID_8087&PID_0036\5&9CFC798&0&14")]
    public void IgnoresNonBluetoothNodes(string nodeId)
    {
        Assert.IsNull(BluetoothNodeId.TryGetAddress(nodeId));
    }
}
