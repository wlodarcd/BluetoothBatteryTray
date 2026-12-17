# Bluetooth Battery Tray

A Windows 11 notification-area utility that lists paired Bluetooth LE and Bluetooth Classic devices (mice, keyboards, headphones) and shows battery levels from the standard LE Battery Service or from the level Windows itself tracks for the device.

The app refreshes every 30 seconds and also provides **Refresh now** in the tray menu. Devices that are disconnected or do not expose the standard Battery Service are shown without a percentage. Vendor-specific battery protocols are not supported, so some connected devices (for example certain headsets) are listed with a gray `?` icon because neither the device nor Windows exposes a level.

## Build and run

Build and test the solution with the .NET 10 SDK on Windows:

```powershell
dotnet restore BluetoothBatteryTray.sln
dotnet test BluetoothBatteryTray.sln -p:EnableSourceControlManagerQueries=false -p:EnableSourceLink=false
```

Run the resulting executable from `BluetoothBatteryTray\bin\Debug\net10.0-windows10.0.19041.0\`. The app starts in the notification area; left-click or right-click its icon to view the device list and commands.

Each connected device gets its own tray icon: a glyph for the device type (headphones, mouse, keyboard, or a Bluetooth symbol for anything else) with a battery bar underneath, green above 50%, amber 21–50%, red 20% or below. The bar stays empty when no level is known, and the exact percentage is shown in the tooltip and menu. Glyph color follows the light or dark taskbar theme. Windows 11 may place new icons in the overflow (^) area; drag them onto the taskbar, or enable them under Settings > Personalization > Taskbar > Other system tray icons.

A Windows notification is shown when a device's battery drops to 50%, 20% and 5%. Each threshold fires once per discharge and re-arms after the battery rises back above it. Notifications respect Focus assist / Do not disturb.

Battery availability depends on the peripheral and its firmware. Verify support with the specific mouse, keyboard, or headset in use. Automatic startup is not configured.
