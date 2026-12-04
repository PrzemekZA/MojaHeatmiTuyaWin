# MojaHeatmiTuya

MojaHeatmiTuya is a Windows desktop application designed for local communication, monitoring, diagnostics, and configuration of Tuya-compatible devices.

The main purpose of this project is to provide direct access to device data over the local network without relying on the Tuya Cloud API during normal operation.

The application is written in C# using Windows Forms and .NET Framework 4.8.

## Features

- Automatic discovery of Tuya devices on the local network using UDP broadcasts.
- Support for Tuya protocol versions 3.3 and 3.5.
- Local TCP communication with Tuya devices.
- Tuya 3.5 session key negotiation.
- Automatic decoding and monitoring of Data Points (DPS).
- Raw binary data monitoring with hexadecimal representation.
- DPS change detection and data history.
- Energy meter monitoring.
- Heat pump monitoring and diagnostics.
- Reading heat pump configuration parameters.
- Reading heat pump system and module status.
- Automatic decoding of parameter names, values, units, and enumeration dictionaries.
- Local caching of parameter definitions and labels.
- Automatic storage and retrieval of device LocalKeys.

## Currently Supported Devices

| Device | Tuya protocol | Status |
|---|---|---|
| SPM02_WiFi_V2 energy meter | 3.5 | Supported |
| Rotenso heat pump with Heatmi-compatible controller | 3.3 | Experimental support |

Other devices using the same communication protocols may be compatible, but their DPS definitions and data structures may differ.

## Requirements

- Windows operating system.
- .NET Framework 4.8.
- Visual Studio with the .NET desktop development workload, if building from source.
- Newtonsoft.Json.
- Bouncy Castle cryptography library.
- A compatible Tuya device connected to the local network.
- Network access to the device.
- Device ID.
- Device LocalKey.

The computer and the Tuya device must be able to communicate directly over the local network.

The application uses the following network ports:

| Port | Protocol | Purpose |
|---|---|---|
| 6666 | UDP | Device discovery |
| 6667 | UDP | Device discovery |
| 6668 | TCP | Local device communication |

Make sure that your firewall and network configuration allow the required communication.

## Getting Started

1. Clone or download this repository.
2. Open the solution in Visual Studio.
3. Restore the required NuGet packages.
4. Build and run the application.
5. Click the **Start Discovery** button.
6. Select a detected device from the device list.
7. Enter the device LocalKey.
8. Click the appropriate connection button for your device.

The IP address and Device ID are automatically populated when a discovered device is selected.

After successful communication, the LocalKey is saved locally and can be automatically restored the next time the device is selected.

## Obtaining the Tuya LocalKey

The LocalKey is a device-specific encryption key required for local communication with Tuya devices.

It is not the same as your Wi-Fi password, Tuya account password, Access ID, or Access Secret.

The LocalKey is not included in standard UDP discovery broadcasts and must be obtained separately.

### Using the Tuya IoT Development Platform

1. Open the Tuya IoT Development Platform:

   https://iot.tuya.com/

2. Create an account or sign in to your existing account.
3. Navigate to **Cloud → Development**.
4. Create a new Cloud Project.
5. Select the appropriate data center for your Tuya Smart or Smart Life account.
6. Enable the required device management and IoT API services.
7. Open the **Devices** section of your Cloud Project.
8. Select **Link Tuya App Account**.
9. Scan the displayed QR code using the Tuya Smart or Smart Life mobile application.
10. Confirm the account authorization.
11. Locate your device in the device list and copy its Device ID.
12. Open the **API Explorer**.
13. Find the **Get Device Details** or **Query Device Details** API.
14. Execute the request using your Device ID.
15. Locate the `local_key` field in the JSON response.

An example response may contain the following fields:

```json
{
  "result": {
    "id": "YOUR_DEVICE_ID",
    "local_key": "YOUR_LOCAL_KEY",
    "product_id": "YOUR_PRODUCT_ID",
    "name": "Your Device"
  },
  "success": true
}
```

Copy the value of `local_key` into the LocalKey field in MojaTuya.

The exact API names and navigation paths may vary depending on the current Tuya IoT Platform interface and the API services enabled for your project.

An active Tuya IoT API subscription or trial may be required to retrieve the LocalKey.

### Alternative Method

The LocalKey can also be retrieved using TinyTuya:

https://github.com/jasonacox/tinytuya

Install TinyTuya using Python:

```bash
pip install tinytuya
```

Run the configuration wizard:

```bash
python -m tinytuya wizard
```

Follow the instructions and provide the requested Tuya Cloud Project credentials.

TinyTuya can retrieve device information, including Device IDs and LocalKeys, and save it to a local `devices.json` file.

### Important LocalKey Information

- Each device has its own LocalKey.
- The LocalKey is normally 16 bytes long.
- Resetting or re-pairing a device may change its LocalKey.
- LocalKeys should never be published or committed to a public GitHub repository.
- Once the LocalKey has been obtained, normal local communication does not require access to the Tuya Cloud API.

## Local Configuration and Data Storage

MojaTuya stores its configuration and cached dictionaries outside the application directory.

All configuration files are stored in:

```text
%LOCALAPPDATA%\MojaTuya\
```

The full path is typically:

```text
C:\Users\<Username>\AppData\Local\MojaTuya\
```

The directory and configuration files are created automatically when required.

### TuyaDevices.json

```text
%LOCALAPPDATA%\MojaTuya\TuyaDevices.json
```

This file stores device-specific connection settings, including:

- Device ID.
- LocalKey.
- Last successful connection date and time.

Device settings are associated with the Device ID rather than the IP address. This allows previously saved LocalKeys to be reused even if the device receives a different IP address.

**Security warning:** LocalKeys are currently stored as plain text. Do not share this file or include it in a public repository.

### HeatmiDictionary.json

```text
%LOCALAPPDATA%\MojaTuya\HeatmiDictionary.json
```

This file stores cached heat pump parameter definitions and text labels, including:

- Configuration group names.
- Parameter names and identifiers.
- Enumeration dictionaries.
- System status definitions.
- System status enumeration labels.
- Module status parameter names.
- Dictionary metadata and completion markers.

The dictionary is populated automatically when the corresponding definitions are successfully retrieved from the heat pump.

Cached definitions are reused during subsequent application sessions to reduce unnecessary data transfers whenever supported by the device protocol.

For configuration parameter groups, the application can request current values without downloading parameter names again when the required definitions are already available.

Live parameter values are retrieved directly from the heat pump and are not stored as static dictionary definitions.

### Backup Files

The application may create backup files when updating its configuration:

```text
TuyaDevices.json.bak
HeatmiDictionary.json.bak
```

These files contain previous versions of the corresponding JSON files.

Deleting `HeatmiDictionary.json` while the application is closed will cause the application to create a new dictionary and retrieve the required definitions again.

Deleting `TuyaDevices.json` will remove the saved device connection settings, and LocalKeys will need to be entered again.

## Heat Pump Diagnostics

The heat pump module provides access to detailed device information, including:

- System temperatures.
- Domestic hot water temperature.
- Heating zone configuration.
- Compressor operating parameters.
- Compressor frequency.
- Fan speed.
- Electronic expansion valve position.
- Refrigerant pressure.
- Water pump operating parameters.
- Water flow rate.
- Inverter operating parameters.
- Configuration parameter groups.
- Minimum and maximum parameter values.
- Enumeration values.
- Raw parameter data.

The application supports reading individual configuration groups as well as reading all available configuration groups sequentially.

## DPS Monitor

The DPS Monitor provides access to raw data received from the device.

Its main features include:

- DPS identifiers.
- Raw hexadecimal data.
- Byte-level change highlighting.
- Packet counters.
- Reception timestamps.
- Historical DPS values.
- Copying raw data for further analysis.

This functionality is particularly useful for reverse engineering undocumented device protocols and identifying unknown parameters.

## Privacy and Local Communication

MojaTuya is designed to communicate directly with devices over the local network.

The application does not require a continuous connection to the Tuya Cloud API for normal local monitoring and diagnostics.

Cloud access may still be required during initial device setup or LocalKey retrieval.

The application itself does not prevent connected Tuya devices from communicating with their cloud services.

## Project Status

This project is currently under active development.

Some device-specific communication protocols and binary data structures have been reverse-engineered and are not officially documented.

Certain parameter definitions, units, flags, and device behaviors may still require further investigation.

Planned improvements include:

- Support for additional Tuya devices.
- Automatic device type identification.
- Extended heat pump diagnostics.
- Heat pump energy statistics.
- Current and historical error codes.
- Configuration parameter editing.
- Improved connection management and automatic reconnection.
- Further optimization of local communication.

## Known Issues – ARP Resolution

During testing with a Rotenso heat pump using Tuya protocol 3.3, an ARP resolution issue was discovered.

The device was detected through UDP discovery and worked correctly with the Tuya mobile application. However, direct local TCP connections failed because Windows could not automatically resolve the device's MAC address.

### Workaround

Open PowerShell as Administrator and identify your network interface:

```powershell
Get-NetAdapter
```

Manually add a static ARP entry:

```powershell
New-NetNeighbor -InterfaceIndex <INDEX> -IPAddress "<DEVICE_IP>" -LinkLayerAddress "<DEVICE_MAC>" -PolicyStore ActiveStore
```

Replace the placeholders with your network interface index, device IP address, and MAC address. The MAC address can usually be found in your router's connected devices list.

Verify TCP connectivity:

```powershell
Test-NetConnection -ComputerName "<DEVICE_IP>" -Port 6668
```

If `TcpTestSucceeded` returns `True`, local communication should be possible.

The static ARP entry may need to be recreated after restarting Windows. Configuring a DHCP reservation for the device is also recommended.

The exact root cause of this issue has not yet been confirmed, but the workaround has been successfully tested.


## Disclaimer

MojaTuya is an independent, unofficial project and is not affiliated with Tuya, Rotenso, or any device manufacturer.

The software is provided for monitoring, diagnostics, development, and research purposes.

Some device parameters may affect the operation, safety, and reliability of connected equipment. Do not modify undocumented or unknown configuration parameters unless you fully understand their purpose.

Use this software at your own risk.
