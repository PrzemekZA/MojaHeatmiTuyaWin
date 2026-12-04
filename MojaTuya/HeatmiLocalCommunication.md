# Heatmi Local Communication Protocol

## Developer Reference and Implementation Guide

**Protocol version:** Tuya 3.3  
**Transport:** TCP/IP  
**Default TCP port:** 6668  
**Application protocol:** Heatmi-compatible heat pump binary protocol  
**Documentation status:** Experimental / Reverse-engineered

---

## 1. Introduction

This document describes the local communication protocol used by a Heatmi-compatible heat pump connected to the Tuya platform.

The purpose of this document is to provide sufficient technical information for developers to implement their own communication clients, independently of the programming language, operating system, or existing Tuya libraries.

The protocol described here has been reverse-engineered during the development of MojaTuya and tested with a Rotenso heat pump.

The communication mechanism consists of several independent layers:

1. TCP/IP transport.
2. Tuya 3.3 packet framing.
3. AES encryption and decryption.
4. JSON-based Data Point (DPS) messages.
5. Base64-encoded Heatmi binary messages.
6. Heatmi parameter definitions, configuration values, and diagnostic data.

The heat pump can be monitored and queried directly over the local network without using the Tuya Cloud API during normal operation.

This is not an official manufacturer protocol specification. Some fields and commands remain unidentified.

### 1.1. Tested functionality

| Function | Status |
|---|---|
| Local TCP connection | Confirmed |
| Tuya 3.3 encryption and decryption | Confirmed |
| Heartbeat messages | Confirmed |
| Automatic reception of DPS messages | Confirmed |
| Configuration group discovery | Confirmed |
| Enumeration dictionary retrieval | Confirmed |
| Configuration parameter name retrieval | Confirmed |
| Configuration parameter value retrieval | Confirmed |
| Configuration values-only retrieval | Confirmed |
| System status retrieval | Confirmed |
| Module status retrieval | Confirmed |
| Selected configuration write operations | Partially investigated |
| Energy statistics retrieval | Not implemented |
| Current error retrieval | Not fully investigated |
| Historical error retrieval | Not fully investigated |

---

## 2. Terminology and Data Representation

Unless otherwise specified, the following conventions are used throughout this document.

| Type | Description |
|---|---|
| U8 | Unsigned 8-bit integer |
| U16 | Unsigned 16-bit integer |
| S16 | Signed 16-bit integer |
| U32 | Unsigned 32-bit integer |
| BE | Big-endian byte order |
| DPS | Tuya Data Point |
| RAW | Binary data transported as Base64 |
| TX | Data transmitted to the device |
| RX | Data received from the device |
| Transaction ID | Heatmi application-level request identifier |
| Sequence number | Tuya transport-level packet identifier |

All binary offsets are zero-based.

Hexadecimal numbers are represented using the `0x` prefix or hexadecimal byte sequences.

DPS identifiers are expressed as decimal numbers unless explicitly stated otherwise.

For example, DPS 140 is equivalent to hexadecimal `0x8C`.

### 2.1. Big-endian integer decoding

```text
U16_BE(data, offset):
    return (data[offset] << 8)
         | data[offset + 1]

U32_BE(data, offset):
    return (data[offset] << 24)
         | (data[offset + 1] << 16)
         | (data[offset + 2] << 8)
         | data[offset + 3]
```

Signed 16-bit values use two's complement representation.

```text
S16_BE(data, offset):
    value = U16_BE(data, offset)

    if value >= 32768:
        value = value - 65536

    return value
```

### 2.2. Text encoding

Two different text encodings are used:

- UTF-8 for Tuya JSON messages.
- UTF-16BE for Heatmi parameter names, group names, and enumeration labels.

UTF-16BE string lengths in the documented Heatmi records represent the number of bytes, not the number of characters.

---

## 3. Communication Architecture

The following diagram illustrates the relationship between the communication layers.

```text
+--------------------------------------+
| Application                          |
| Monitoring / Configuration / UI      |
+--------------------------------------+
| Heatmi binary protocol               |
| Parameters / Definitions / Status    |
+--------------------------------------+
| Base64 encoding                      |
+--------------------------------------+
| Tuya JSON / DPS                      |
+--------------------------------------+
| AES-128-ECB encryption               |
+--------------------------------------+
| Tuya 3.3 packet framing / CRC32      |
+--------------------------------------+
| TCP/IP - Port 6668                   |
+--------------------------------------+
```

When transmitting a Heatmi command, the application constructs a binary message, encodes it using Base64, places it inside a Tuya JSON message, encrypts the JSON, and wraps the encrypted payload in a Tuya 3.3 packet.

When receiving data, these operations are performed in reverse order.

---

## 4. Device Discovery

Tuya devices periodically broadcast discovery messages on the local network.

Commonly used UDP discovery ports are:

| Port | Purpose |
|---:|---|
| 6666 | Tuya device discovery |
| 6667 | Tuya device discovery |

The tested heat pump broadcasts encrypted discovery messages on UDP port 6667.

After decoding the discovery message, a JSON object similar to the following is obtained:

```json
{
  "ip": "DEVICE_IP",
  "gwId": "DEVICE_ID",
  "active": 2,
  "ablilty": 0,
  "encrypt": true,
  "productKey": "p7yl8alakseirps3",
  "version": "3.3"
}
```

### 4.1. Discovery fields

| Field | Description |
|---|---|
| ip | Current device IP address |
| gwId | Unique Tuya Device ID |
| active | Device activation-related field |
| ablilty | Device capability-related field |
| encrypt | Encryption indicator |
| productKey | Tuya product identifier |
| version | Tuya local protocol version |

The spelling `ablilty` is intentional and corresponds to the observed device message.

The tested heat pump reports the following Product Key:

```text
p7yl8alakseirps3
```

This identifier may be useful for recognizing compatible devices. However, it should not be treated as a universal identifier for every Heatmi-compatible heat pump.

### 4.2. Discovery encryption

Discovery encryption is independent of the device-specific LocalKey.

Tuya devices may use different UDP packet formats, including packets with the following prefixes:

```text
00 00 55 AA
00 00 66 99
```

The tested heat pump advertises protocol version 3.3 but has been observed transmitting discovery packets using the `0x00006699` framing format.

Therefore, the UDP discovery packet format must not be used by itself to determine the TCP communication protocol version.

Developers may use an existing Tuya discovery implementation or implement discovery separately.

UDP discovery is optional if the device IP address, Device ID, protocol version, and LocalKey are already known.

---

## 5. Connection Requirements

The following information is required to communicate with the heat pump:

```text
Device IP address
Device ID
LocalKey
Tuya protocol version
```

The LocalKey must contain exactly 16 bytes when encoded as UTF-8.

The LocalKey is used directly as the AES-128 encryption key. It must not be hashed, interpreted as hexadecimal, or Base64-decoded unless the original key was explicitly provided in such a representation.

Instructions for obtaining the LocalKey are available in the main project README.

### 5.1. Establishing a TCP connection

Open a TCP connection to:

```text
DEVICE_IP:6668
```

Recommended initial connection timeout:

```text
3000-5000 ms
```

The tested device does not require an additional session key negotiation procedure for Tuya protocol 3.3.

Unlike Tuya protocol 3.5, the device-specific LocalKey is used directly throughout the connection.

After establishing the TCP connection:

1. Initialize the outgoing packet sequence number.
2. Start the continuous packet reception loop.
3. Start the heartbeat loop.
4. Process automatically received DPS messages.
5. Send application-level requests when additional information is required.

The initial outgoing sequence number used by MojaTuya is `1`.

### 5.2. ARP resolution issue

Some devices may be discoverable through UDP broadcasts but remain inaccessible through TCP because their MAC addresses cannot be resolved automatically through ARP.

If this occurs, a static ARP entry may be required.

See the troubleshooting section in the main project README.

---

## 6. Tuya 3.3 Packet Format

Tuya 3.3 TCP packets use a binary header, a variable-length payload, a CRC32 checksum, and a fixed suffix.

### 6.1. Packet structure

| Offset | Length | Type | Description |
|---:|---:|---|---|
| 0 | 4 | U32 BE | Prefix: `0x000055AA` |
| 4 | 4 | U32 BE | Sequence number |
| 8 | 4 | U32 BE | Command identifier |
| 12 | 4 | U32 BE | Remaining packet length |
| 16 | Variable | Bytes | Payload |
| 16 + N | 4 | U32 BE | CRC32 |
| 20 + N | 4 | U32 BE | Suffix: `0x0000AA55` |

Where `N` is the payload length.

The fixed header length is 16 bytes.

The fixed footer length is 8 bytes.

The length field includes the payload and footer:

```text
LengthField = PayloadLength + 8
```

The complete packet size is:

```text
PacketLength = 16 + LengthField
             = PayloadLength + 24
```

### 6.2. Packet layout

```text
00 00 55 AA
SS SS SS SS
CC CC CC CC
LL LL LL LL
[PAYLOAD]
RR RR RR RR
00 00 AA 55
```

Where:

```text
SS = Sequence number
CC = Command identifier
LL = Payload length + 8
RR = CRC32 checksum
```

### 6.3. CRC32 calculation

The standard IEEE CRC32 algorithm is used.

```text
Polynomial:           0x04C11DB7
Reflected polynomial: 0xEDB88320
Initial value:        0xFFFFFFFF
Final XOR:            0xFFFFFFFF
Reflect input:        true
Reflect output:       true
```

The checksum is calculated over the complete 16-byte header and the payload.

The CRC32 field and suffix are excluded from the checksum calculation.

```text
CRC32 = CRC32_IEEE(Header + Payload)
```

The resulting checksum is written as an unsigned 32-bit big-endian integer.

A standard CRC32 implementation should produce:

```text
Input:  "123456789"
CRC32:  0xCBF43926
```

### 6.4. Packet construction pseudocode

```text
function build_packet(sequence, command, payload):

    header =
        U32_BE(0x000055AA) +
        U32_BE(sequence) +
        U32_BE(command) +
        U32_BE(length(payload) + 8)

    checksum = CRC32(header + payload)

    return header +
           payload +
           U32_BE(checksum) +
           U32_BE(0x0000AA55)
```

### 6.5. TCP stream reception

TCP is a stream-oriented protocol.

A single socket read does not necessarily return one complete Tuya packet.

A read operation may return:

- A partial packet header.
- A partial payload.
- One complete packet.
- Multiple packets combined together.

The receiver must first read exactly 16 bytes, decode the length field, and then read exactly the specified number of remaining bytes.

```text
function receive_packet(socket):

    header = read_exactly(socket, 16)

    verify_prefix(header)

    remaining_length = U32_BE(header, 12)

    validate_length(remaining_length)

    body = read_exactly(socket, remaining_length)

    verify_suffix(body)

    verify_crc32(header, body)

    return decoded_packet
```

A reasonable maximum packet size should be enforced to prevent excessive memory allocation caused by invalid length fields.

MojaTuya uses a defensive upper limit of approximately 1 MiB for the remaining packet length.

---

## 7. Tuya Command Identifiers

The following Tuya transport commands are relevant to the tested heat pump.

| Command | Direction | Description |
|---|---|---|
| `0x07` | TX | Control / Write DPS |
| `0x07` | RX | Control acknowledgement |
| `0x08` | RX | DPS status report |
| `0x09` | TX/RX | Heartbeat |
| `0x0A` | TX/RX | Standard DPS query |

The Tuya command identifier must not be confused with the Heatmi command identifier contained inside a Base64-encoded DPS value.

For example, Heatmi opcode `0x08` used for a system status request is transported inside Tuya command `0x07`.

---

## 8. Encryption

The tested heat pump uses:

```text
Algorithm: AES-128
Mode:      ECB
Padding:   PKCS#7
Key:       Device LocalKey
IV:        Not used
```

### 8.1. PKCS#7 padding

AES operates on 16-byte blocks.

The plaintext must be padded before encryption.

```text
padding_length = 16 - (plaintext_length MOD 16)
```

Append `padding_length` bytes, each containing the value `padding_length`.

For example:

```text
Original length: 13 bytes
Padding:         03 03 03
```

If the plaintext length is already a multiple of 16 bytes, append a complete 16-byte padding block:

```text
10 10 10 10 10 10 10 10
10 10 10 10 10 10 10 10
```

After decryption, validate and remove the padding.

### 8.2. Encryption procedure

```text
JSON object
    |
    v
UTF-8 encoding
    |
    v
PKCS#7 padding
    |
    v
AES-128-ECB encryption
    |
    v
Encrypted binary payload
```

The encrypted result is inserted directly into the Tuya packet payload.

Do not Base64-encode the AES ciphertext.

Base64 encoding is used for Heatmi binary DPS values inside the JSON, not for the outer Tuya TCP ciphertext.

### 8.3. Tuya 3.3 version header

Certain commands require a 15-byte version header before the encrypted JSON.

The header used for outgoing control messages is:

```text
33 2E 33 00 00 00 00 00
00 00 00 00 00 00 00
```

The first three bytes represent the ASCII string:

```text
3.3
```

The remaining 12 bytes are zero in the tested outgoing implementation.

The version header is not encrypted.

For a control command:

```text
Payload = VersionHeader + AES_Encrypted_JSON
```

The standard DPS query command `0x0A` was successfully tested without this version header.

---

## 9. Receiving and Decoding Tuya Messages

The received Tuya packet payload generally begins with a four-byte return code.

### 9.1. Incoming payload structure

```text
[RETURN CODE - 4 bytes]
[OPTIONAL VERSION HEADER - 15 bytes]
[ENCRYPTED OR PLAINTEXT DATA]
```

The return code is an unsigned 32-bit big-endian integer.

```text
00 00 00 00 = Success
```

Non-zero return codes should be treated as device errors.

### 9.2. Decoding algorithm

```text
function decode_response(packet):

    payload = packet.payload

    if packet.command == 0x09:
        process_heartbeat()
        return

    if length(payload) < 4:
        report_invalid_payload()
        return

    return_code = U32_BE(payload, 0)

    if return_code != 0:
        report_device_error(return_code)
        return

    offset = 4

    if payload contains a valid "3.3" header at offset:
        offset = offset + 15

    data = payload[offset:]

    if length(data) == 0:
        return

    if data is valid plaintext JSON:
        json = parse_json(data)
    else:
        plaintext = AES_ECB_DECRYPT(LocalKey, data)
        plaintext = remove_PKCS7_padding(plaintext)
        json = parse_json(UTF8_DECODE(plaintext))

    process_dps(json)
```

An empty response after removing the return code is valid for certain acknowledgement messages.

A successful acknowledgement does not mean that all requested Heatmi data has already been received.

The requested data may arrive in separate DPS status reports several seconds later.

### 9.3. DPS JSON structure

A typical decoded message contains a `dps` object:

```json
{
  "dps": {
    "106": "BASE64_ENCODED_BINARY_DATA",
    "108": "BASE64_ENCODED_BINARY_DATA",
    "110": "BASE64_ENCODED_BINARY_DATA"
  }
}
```

A single JSON message may contain one or multiple DPS values.

DPS identifiers are represented as JSON property names.

Each DPS value must be processed independently.

---

## 10. Heartbeat and Connection Maintenance

The TCP connection should remain open while monitoring the heat pump.

A heartbeat is transmitted periodically using Tuya command:

```text
0x09
```

The outgoing heartbeat payload is empty.

```text
Command:        0x09
Payload length: 0
Length field:   8
Packet length:  24
```

The tested heartbeat interval is:

```text
10 seconds
```

Heartbeat messages do not contain JSON or encrypted application data.

The heartbeat loop should operate independently of application-level requests.

### 10.1. Recommended communication architecture

```text
TCP connection
    |
    +-- Continuous receive loop
    |       |
    |       +-- Heartbeat responses
    |       +-- Control acknowledgements
    |       +-- Cyclic DPS reports
    |       +-- Heatmi response pages
    |
    +-- Heartbeat loop
    |
    +-- Serialized outgoing command queue
```

Only one task or thread should read from the TCP socket.

Multiple independent socket readers may consume packets intended for different requests and corrupt the application-level response handling.

All outgoing packets should be serialized using a mutex, semaphore, or dedicated transmission queue.

---

## 11. Standard Tuya DPS Query

A standard DPS query can be transmitted using command `0x0A`.

The JSON request is:

```json
{
  "gwId": "DEVICE_ID",
  "devId": "DEVICE_ID",
  "uid": "DEVICE_ID",
  "t": "UNIX_TIMESTAMP"
}
```

The timestamp is represented as a decimal string containing Unix time in seconds.

Encode the JSON as UTF-8, encrypt it using AES-128-ECB with PKCS#7 padding, and transmit it without the 15-byte version header.

```text
Tuya command = 0x0A
Payload = AES_ENCRYPT(JSON)
```

### 11.1. Important limitation

The standard Tuya DPS query does not return all available Heatmi parameters.

During testing, the device returned only a limited standard DPS response, including DPS 1.

The detailed heat pump information is transported through proprietary RAW DPS messages and must be obtained using:

- Automatically transmitted DPS reports.
- Heatmi-specific configuration requests.
- Heatmi-specific diagnostic requests.

Repeated standard DPS queries are therefore not sufficient to retrieve the complete heat pump status.

---

## 12. Heatmi DPS Reference

The tested device exposes 44 DPS definitions.

DPS 1-4 are standard Tuya-style values.

DPS 101-140 are predominantly proprietary binary values.

### 12.1. Standard DPS

| DPS | Code | Type |
|---:|---|---|
| 1 | switch | Boolean |
| 2 | temp_set | Integer |
| 3 | temp_current | Integer |
| 4 | mode | Enumeration |

These values should not be considered authoritative representations of the complete heat pump state.

During testing, some standard values did not correspond to the actual operating parameters.

### 12.2. Proprietary DPS

| DPS | Code | Purpose |
|---:|---|---|
| 101 | version_info | Firmware/version information |
| 102 | system_info | System information |
| 103 | system_sync | System synchronization information |
| 104 | general_set_info | General configuration information |
| 105 | general_set_cmd | General configuration command |
| 106 | zone1_func_info | Heating zone 1 information |
| 107 | zone1_func_cmd | Heating zone 1 command |
| 108 | zone2_func_info | Heating zone 2 information |
| 109 | zone2_func_cmd | Heating zone 2 command |
| 110 | dhw_func_info | Domestic hot water information |
| 111 | dhw_func_cmd | Domestic hot water command |
| 112 | sys_stat_title_1 | System status-related data |
| 113 | bak_113 | Reserved/unknown |
| 114 | sys_stat_data | System status-related data |
| 115 | mod_stat_title_1 | Module status-related data |
| 116 | mod_stat_title_2 | Module status-related data |
| 117 | mod_stat_data_00 | Module status request confirmed |
| 118 | mod_stat_data_01 | Response page buffer |
| 119 | mod_stat_data_02 | Response page buffer |
| 120 | mod_stat_data_03 | Response page buffer |
| 121 | mod_stat_data_04 | Response page buffer |
| 122 | mod_stat_data_05 | Response page buffer |
| 123 | mod_stat_data_06 | Response page buffer |
| 124 | mod_stat_data_07 | Module data/reserved buffer |
| 125 | mod_stat_data_08 | Module data/reserved buffer |
| 126 | mod_stat_data_09 | Module data/reserved buffer |
| 127 | mod_stat_data_10 | Module data/reserved buffer |
| 128 | mod_stat_data_11 | Module data/reserved buffer |
| 129 | mod_stat_data_12 | Module data/reserved buffer |
| 130 | mod_stat_data_13 | Module data/reserved buffer |
| 131 | mod_stat_data_14 | Module data/reserved buffer |
| 132 | mod_stat_data_15 | Module data/reserved buffer |
| 133 | err_cur_title | Current error-related data |
| 134 | err_his_title | Historical error-related data |
| 135 | err_his_time | Historical error time-related data |
| 136 | ele_sta_cmd | Energy statistics command |
| 137 | sys_sta_cmd | System status command |
| 138 | bak_138 | Reserved/unknown |
| 139 | err_his_cmd | Error history command |
| 140 | param_cmd | Configuration parameter command |

The descriptions of uninvestigated DPS identifiers are based on their Tuya schema names and must not be considered confirmed binary protocol definitions.

---

## 13. Automatically Transmitted DPS Messages

The heat pump automatically reports several DPS values after a local TCP connection has been established.

These reports do not require individual DPS query commands.

### 13.1. Frequently reported DPS

| DPS | Description | Observed behavior |
|---:|---|---|
| 106 | Heating zone 1 information | Frequently repeated |
| 108 | Heating zone 2 information | Frequently repeated |
| 110 | Domestic hot water information | Frequently repeated |
| 102 | System information | Less frequently repeated |
| 104 | General configuration | Less frequently repeated |
| 116 | Module-related data | Repeated in captured reports |
| 134 | Historical error-related data | Occasionally repeated |

In one captured cloud reporting interval of approximately 251 seconds, the following report counts were observed:

| DPS | Reports | Approximate average interval |
|---:|---:|---|
| 106 | 67 | 3.7 seconds |
| 108 | 67 | 3.7 seconds |
| 110 | 67 | 3.7 seconds |
| 102 | 5 | 50 seconds |
| 104 | 5 | 50 seconds |
| 116 | 25 | 10 seconds |
| 134 | 4 | 63 seconds |

These figures describe one observed reporting interval. They are not guaranteed local TCP transmission intervals.

Reporting frequency may depend on firmware, operating conditions, cloud reporting behavior, and the current device state.

A local client should process incoming reports continuously instead of assuming fixed transmission intervals.

### 13.2. RAW DPS payload size

The proprietary DPS messages observed during testing contain 244 bytes after Base64 decoding.

```text
Binary payload length = 244 bytes
Base64 encoded length = 328 characters
```

Unused bytes are commonly filled with zeros.

The actual received length should always be validated before reading binary offsets.

---

## 14. Decoding Heating Zone and DHW Information

DPS 106, 108, and 110 use similar binary layouts.

The following offsets have been identified during testing.

| Offset | Decimal offset | Length | Interpretation |
|---|---:|---:|---|
| `0x05` | 5 | 1 | Function enabled |
| `0x0E` | 14 | 2 | Target temperature |
| `0x10` | 16 | 2 | Additional temperature/limit |
| `0x12` | 18 | 2 | Additional temperature/limit |
| `0x1C` | 28 | 2 | Current measured temperature |
| `0x51` | 81 | 1 | Possible operating-state indicator |

### 14.1. DPS 110 — Domestic hot water

The following interpretations have been confirmed or investigated:

| Offset | Format | Description | Status |
|---|---|---|---|
| `0x05` | U8 | DHW enabled | Confirmed |
| `0x0E` | U16 BE | Target DHW temperature, °C | Confirmed |
| `0x10` | U16 BE | Maximum target temperature | Confirmed |
| `0x12` | U16 BE | Minimum target temperature | Confirmed |
| `0x1C` | S16 BE / 10 | Current DHW temperature, °C | Confirmed |
| `0x51` | U8 | Possible heating activity indicator | Unconfirmed |

Example:

```text
Offset 0x0E: 00 32
```

```text
Target temperature = 0x0032
                   = 50 °C
```

Example:

```text
Offset 0x1C: 01 CA
```

```text
Current temperature = 458 / 10
                    = 45.8 °C
```

### 14.2. DPS 106 — Heating zone 1

The same offsets can be used as an initial decoding model.

However, the exact meaning of every temperature field has not been confirmed.

In particular, the measured temperature at offset `0x1C` must not automatically be interpreted as room temperature.

### 14.3. DPS 108 — Heating zone 2

The binary structure appears similar to DPS 106.

Heating zone 2 was disabled on the tested installation, so its complete behavior has not been verified.

---

## 15. Sending Heatmi Commands

Heatmi-specific commands are transmitted by writing a Base64-encoded binary value to an appropriate Tuya DPS.

The outer Tuya command is:

```text
0x07
```

### 15.1. JSON control message

```json
{
  "devId": "DEVICE_ID",
  "uid": "DEVICE_ID",
  "t": "UNIX_TIMESTAMP",
  "dps": {
    "140": "BASE64_ENCODED_COMMAND"
  }
}
```

The DPS identifier depends on the requested operation.

### 15.2. Complete transmission procedure

```text
function send_heatmi_command(dps_id, binary_command):

    encoded = BASE64_ENCODE(binary_command)

    json = {
        "devId": device_id,
        "uid": device_id,
        "t": unix_timestamp_as_string,
        "dps": {
            string(dps_id): encoded
        }
    }

    plaintext = UTF8_ENCODE(SERIALIZE_JSON(json))

    encrypted = AES_128_ECB_ENCRYPT(
        local_key,
        PKCS7_PAD(plaintext)
    )

    payload = VERSION_HEADER_3_3 + encrypted

    packet = BUILD_TUYA_PACKET(
        next_sequence_number(),
        0x07,
        payload
    )

    send_all(socket, packet)
```

The receive loop must already be running before the command is transmitted.

---

## 16. Heatmi Transaction Identifiers

Most investigated Heatmi requests begin with a four-byte transaction identifier.

```text
TT RR RR RR
```

Where:

```text
TT = Transaction family
RR = Random transaction bytes
```

The following transaction families have been observed:

| First byte | Purpose |
|---|---|
| `0x01` | Configuration and parameter operations |
| `0x02` | Diagnostic and status operations |

The remaining three bytes can be randomly generated.

Example configuration transaction:

```text
01 A1 B2 C3
```

Example diagnostic transaction:

```text
02 A1 B2 C3
```

The same four-byte identifier is returned in the associated Heatmi response pages.

This identifier is independent of the outer Tuya packet sequence number.

For multi-command operations that belong to the same transaction, reuse the same transaction identifier.

For a new independent request, generate a new identifier.

Avoid collisions with currently active transactions.

---

## 17. Heatmi Response Pagination

Detailed configuration and diagnostic information is returned as multiple binary pages.

### 17.1. Response header

The common response header is:

| Offset | Length | Description |
|---:|---:|---|
| 0 | 4 | Transaction ID |
| 4 | 1 | Total number of pages |
| 5 | 1 | Page index |
| 6 | 1 | Response type |
| 7 | Variable | Response-specific header and records |

Page indexes are zero-based.

For example:

```text
01 A1 B2 C3 03 01 04 ...
```

This represents:

```text
Transaction ID: 0x01A1B2C3
Total pages:    3
Page index:     1
Response type:  0x04
```

This is the second page of a three-page response.

### 17.2. Response types

| Type | Description |
|---|---|
| `0x01` | Configuration group names |
| `0x02` | Configuration group flags |
| `0x03` | Enumeration dictionaries |
| `0x04` | Configuration parameter names |
| `0x05` | Configuration parameter values |
| `0x06` | Module status parameter names |
| `0x07` | Module status parameter values |
| `0x0B` | System status parameter definitions |
| `0x0C` | System status parameter values |
| `0x0D` | System status enumeration dictionary |
| `0x0E` | Module-related response, meaning unknown |

### 17.3. Response DPS identifiers

During testing, paginated responses were received primarily through DPS:

```text
118
119
120
121
122
123
```

These DPS identifiers behave as rotating response buffers.

A particular DPS identifier must not be permanently associated with a specific Heatmi response type.

For example, DPS 118 may contain configuration definitions during one transaction and diagnostic values during another transaction.

Always inspect the binary response header.

### 17.4. Response collector

A response collector should organize pages using:

```text
Transaction ID
    |
    +-- Response type
            |
            +-- Page index
```

Recommended data structure:

```text
transactions[transaction_id][response_type][page_index]
```

A response type is complete only when:

```text
Number of unique pages == TotalPages
```

and all page indexes from zero to `TotalPages - 1` are present.

All pages belonging to the same response type must report the same total page count.

### 17.5. Response collector pseudocode

```text
function process_response(dps_id, data):

    if length(data) < 9:
        return

    transaction_id = U32_BE(data, 0)
    total_pages = data[4]
    page_index = data[5]
    response_type = data[6]

    if total_pages == 0:
        return

    if page_index >= total_pages:
        return

    if transaction_id is not expected:
        optionally_log_unknown_transaction()
        return

    store_page(
        transaction_id,
        response_type,
        page_index,
        total_pages,
        data
    )

    if all_pages_received(transaction_id, response_type):
        notify_response_complete()
```

Duplicate pages must not increase the number of received pages.

Pages should be sorted by page index before decoding.

---

## 18. Reading Configuration Definitions

Before decoding configuration parameters, the client should retrieve:

- Configuration group names.
- Configuration group flags.
- Enumeration dictionaries.

These definitions describe the configuration structure of the connected heat pump.

### 18.1. Request sequence

Two commands are transmitted to DPS 140.

Both commands contain exactly 244 bytes and use the same transaction identifier.

First command:

```text
01 A1 B2 C3 01 00 00 00
[236 zero bytes]
```

Second command:

```text
01 A1 B2 C3 02 00 00 00
[236 zero bytes]
```

A delay of approximately 1000 ms between the commands was successfully tested.

### 18.2. Command construction

```text
transaction_id = generate_transaction_id(0x01)

command = zero_filled_byte_array(244)

write_U32_BE(command, 0, transaction_id)

command[4] = 0x01

send_heatmi_command(140, command)

wait(1000 ms)

command[4] = 0x02

send_heatmi_command(140, command)
```

Wait for all pages of response types:

```text
0x01
0x02
0x03
```

Recommended initial timeout:

```text
30000 ms
```

### 18.3. Observed response sizes

The tested device returned:

| Response type | Pages | Records |
|---|---:|---:|
| `0x01` | 3 | 15 group names |
| `0x02` | 1 | 15 group flag records |
| `0x03` | 18 | 207 enumeration items |

The enumeration items belong to 45 separate dictionaries.

These counts are specific to the tested firmware and should not be hardcoded as universal limits.

---

## 19. Configuration Group Names — Response 0x01

### 19.1. Header

| Offset | Length | Description |
|---:|---:|---|
| 0 | 4 | Transaction ID |
| 4 | 1 | Total pages |
| 5 | 1 | Page index |
| 6 | 1 | Response type `0x01` |
| 7 | 1 | Total configuration group count |
| 8 | Variable | Group records |

### 19.2. Group record

| Relative offset | Length | Description |
|---:|---:|---|
| 0 | 2 | Group identifier, U16 BE |
| 2 | 2 | Name length in bytes, U16 BE |
| 4 | Variable | UTF-16BE group name |

The next record begins at:

```text
NextOffset = CurrentOffset + 4 + NameLength
```

Records must not be decoded beyond the page boundary.

A zero or `0xFFFF` identifier can be treated as the end of valid records in the observed padded pages.

### 19.3. Observed configuration groups

The tested device contains the following groups. English names are descriptive translations of the Polish labels returned by the device.

| Index | Display number | Group ID | Description |
|---:|---:|---|---|
| 0 | 1 | `0x018C` | Parameters |
| 1 | 2 | `0x018D` | System parameters |
| 2 | 3 | `0x018E` | Compressor settings |
| 3 | 4 | `0x018F` | Fan settings |
| 4 | 5 | `0x0190` | EEV settings |
| 5 | 6 | `0x0191` | EEVm settings |
| 6 | 7 | `0x0192` | Additional EEV settings |
| 7 | 8 | `0x0193` | Defrost settings |
| 8 | 9 | `0x0194` | Antifreeze and related settings |
| 9 | 10 | `0x0195` | Protection settings |
| 10 | 11 | `0x0196` | Inputs and sensors |
| 11 | 12 | `0x0197` | Testing |
| 12 | 13 | `0x0198` | Energy control |
| 13 | 14 | `0x0199` | Engineering settings |
| 14 | 15 | `0x019A` | Operating frequency |

The group index is determined by the order of decoded group records.

Do not assume that the group identifier is interchangeable with the zero-based group index.

---

## 20. Configuration Group Flags — Response 0x02

The header layout is identical to response `0x01`.

Records begin at offset 8.

Each record contains four bytes:

| Relative offset | Length | Description |
|---:|---:|---|
| 0 | 2 | Group identifier, U16 BE |
| 2 | 2 | Group flags, U16 BE |

Example:

```text
01 92 10 12
```

```text
Group ID: 0x0192
Flags:    0x1012
```

The flags appear to describe group properties, visibility, or access restrictions.

Their complete meaning has not been established.

The raw flag value should be preserved.

---

## 21. Enumeration Dictionaries — Response 0x03

Enumeration dictionaries are used to convert numeric parameter values into human-readable labels.

Examples include:

```text
OFF / ON
Cooling / Heating / Auto
Standard / Turbo / Eco / Auto
Heating curve selection
```

### 21.1. Header

| Offset | Length | Description |
|---:|---:|---|
| 0 | 4 | Transaction ID |
| 4 | 1 | Total pages |
| 5 | 1 | Page index |
| 6 | 1 | Response type `0x03` |
| 7 | 2 | Total enumeration item count, U16 BE |
| 9 | Variable | Enumeration records |

### 21.2. Enumeration record

| Relative offset | Length | Description |
|---:|---:|---|
| 0 | 2 | Enumeration item identifier, U16 BE |
| 2 | 1 | Name length in bytes |
| 3 | 1 | Dictionary identifier |
| 4 | Variable | UTF-16BE enumeration label |

### 21.3. Enumeration indexing

Each dictionary contains an ordered list of enumeration items.

The numeric parameter value generally represents the zero-based index of an item within its dictionary.

The enumeration item identifier is a separate value and must not be confused with the zero-based index.

Example:

```text
Dictionary 0x01:

Index 0 = OFF
Index 1 = ON
```

The actual labels depend on the language configured in the device.

### 21.4. Decoding pseudocode

```text
dictionaries = empty_map()

for page in pages_sorted_by_index:

    offset = 9

    while offset + 4 <= length(page):

        item_id = U16_BE(page, offset)

        if item_id == 0 or item_id == 0xFFFF:
            break

        name_length = page[offset + 2]
        dictionary_id = page[offset + 3]

        validate_string_length(name_length)

        name = UTF16_BE_DECODE(
            page[offset + 4 : offset + 4 + name_length]
        )

        items = dictionaries[dictionary_id]

        items.append({
            id: item_id,
            index: length(items),
            name: name
        })

        offset = offset + 4 + name_length
```

The original record order must be preserved.

Sorting enumeration items alphabetically would destroy the numeric value-to-label mapping.

---

## 22. Reading Configuration Parameter Groups

Configuration parameters are requested individually by group.

Two read modes have been confirmed:

1. Read parameter names and current values.
2. Read current values only.

Both operations use DPS 140.

### 22.1. Request structure

The request contains 244 bytes.

| Offset | Length | Value |
|---:|---:|---|
| 0 | 4 | Configuration transaction ID |
| 4 | 1 | `0x03` |
| 5 | 1 | Read mode |
| 6 | 1 | `0x00` |
| 7 | 1 | Zero-based group index |
| 8 | 236 | Zero padding |

### 22.2. Read modes

| Mode | Description | Expected response types |
|---|---|---|
| `0x00` | Names and values | `0x04`, `0x05` |
| `0x04` | Values only | `0x05` |

### 22.3. Example — Read group 1

Group 1 has zero-based index 0.

```text
01 A1 B2 C3 03 00 00 00
[236 zero bytes]
```

### 22.4. Example — Read group 2

Group 2 has zero-based index 1.

```text
01 A1 B2 C3 03 00 00 01
[236 zero bytes]
```

### 22.5. Example — Read group 2 values only

```text
01 A1 B2 C3 03 04 00 01
[236 zero bytes]
```

### 22.6. Request pseudocode

```text
function request_parameter_group(group_index, values_only):

    transaction_id = generate_transaction_id(0x01)

    command = zero_filled_byte_array(244)

    write_U32_BE(command, 0, transaction_id)

    command[4] = 0x03

    if values_only:
        command[5] = 0x04
    else:
        command[5] = 0x00

    command[7] = group_index

    send_heatmi_command(140, command)

    return transaction_id
```

A timeout of approximately 20 seconds is a reasonable starting point for individual configuration group requests.

---

## 23. Configuration Parameter Names — Response 0x04

### 23.1. Header

| Offset | Length | Description |
|---:|---:|---|
| 0 | 4 | Transaction ID |
| 4 | 1 | Total pages |
| 5 | 1 | Page index |
| 6 | 1 | Response type `0x04` |
| 7 | 1 | Zero-based group index |
| 8 | 1 | Total parameter count in group |
| 9 | Variable | Parameter name records |

### 23.2. Parameter name record

| Relative offset | Length | Description |
|---:|---:|---|
| 0 | 2 | Parameter identifier, U16 BE |
| 2 | 2 | Name length in bytes, U16 BE |
| 4 | Variable | UTF-16BE parameter name |

The record format is similar to the configuration group name format.

### 23.3. Parameter index

The zero-based parameter index is determined by the order of the parameter name records across all pages.

The following values should be stored for every parameter:

```text
Group index
Parameter index
Parameter identifier
Parameter name
```

Parameter identifiers and parameter indexes are not interchangeable.

This distinction is particularly important for future configuration write operations.

---

## 24. Configuration Parameter Values — Response 0x05

### 24.1. Header

| Offset | Length | Description |
|---:|---:|---|
| 0 | 4 | Transaction ID |
| 4 | 1 | Total pages |
| 5 | 1 | Page index |
| 6 | 1 | Response type `0x05` |
| 7 | 1 | Zero-based group index |
| 8 | 1 | Total parameter count |
| 9 | Variable | Parameter value records |

### 24.2. Parameter value record

Every parameter value record contains exactly 10 bytes.

| Relative offset | Length | Description |
|---:|---:|---|
| 0 | 2 | Parameter identifier |
| 2 | 2 | Format and flags |
| 4 | 2 | Current raw value |
| 6 | 2 | Maximum raw value |
| 8 | 2 | Minimum raw value |

All fields use big-endian byte order.

Note that the maximum value is transmitted before the minimum value.

### 24.3. Maximum records per page

```text
Page size:         244 bytes
Header size:         9 bytes
Record size:        10 bytes

Maximum records = floor((244 - 9) / 10)
                = 23
```

A group containing 45 parameters therefore requires at least two value pages.

During testing, group 1 returned:

```text
Page 0: 23 records
Page 1: 22 records
```

### 24.4. Matching names and values

Parameter names and values must be associated using the parameter identifier.

Do not rely solely on record position.

```text
parameters_by_id = decode_parameter_names()

for value_record in decoded_value_records:

    parameter = parameters_by_id[value_record.id]

    parameter.format = value_record.format
    parameter.raw_value = value_record.value
    parameter.raw_max = value_record.maximum
    parameter.raw_min = value_record.minimum
```

The number of decoded unique parameter identifiers should match the total parameter count reported in the response header.

Unknown identifiers, duplicate identifiers, and missing records should be treated as dictionary inconsistencies or protocol errors.

---

## 25. Configuration Parameter Format and Flags

The two-byte format field contains a data type and a set of flags.

```text
Format = 0xHHLL
```

Where:

```text
HH = Flags
LL = Data type
```

Extraction:

```text
data_type = format AND 0x00FF
flags = format AND 0xFF00
```

### 25.1. Identified data types

| Type | Interpretation |
|---|---|
| `0x01` | Temperature |
| `0x0D` | Hours |
| `0x0E` | Minutes/time duration |
| `0x0F` | Signed numeric value, exact unit depends on parameter |
| `0x20` and above | Enumeration dictionary reference |

Other numeric data types exist and have not yet been completely identified.

### 25.2. Observed flag interpretations

| Flag | Possible interpretation | Confidence |
|---|---|---|
| `0x0100` | One decimal place | High |
| `0x0200` | Unknown | Unknown |
| `0x0400` | Hidden parameter | Experimental |
| `0x0800` | Read-only parameter | Experimental |
| `0x1000` | Possible access-related property | Unconfirmed |
| `0x2000` | Possible access-related property | Unconfirmed |

These flags may have different meanings depending on the parameter type or firmware.

In particular, the absence of the suspected read-only flag must not be treated as authorization to modify a parameter.

### 25.3. Numeric scaling

For investigated temperature parameters:

```text
precision = 1 if (flags AND 0x0100) != 0
            else 0

scale = 10 ^ precision

value = signed_raw_value / scale
```

The same scaling is applied to minimum and maximum values.

This scaling rule has been verified for selected temperature parameters. It should not be applied blindly to every unknown data type.

### 25.4. Example — Temperature parameter

```text
01 DC 11 01 00 3C 00 C8 FF 38
```

Decoded:

```text
Parameter ID: 0x01DC
Format:       0x1101
Flags:        0x1100
Data type:    0x01
Raw value:    0x003C = 60
Raw maximum:  0x00C8 = 200
Raw minimum:  0xFF38 = -200
```

With one decimal place:

```text
Current value: 6.0 °C
Maximum value: 20.0 °C
Minimum value: -20.0 °C
```

### 25.5. Enumeration decoding

For enumeration data types:

```text
dictionary_id = data_type - 0x20
```

The current raw value is used as the zero-based index within the selected dictionary.

Example:

```text
Format:     0x0043
Data type:  0x43
Dictionary: 0x43 - 0x20 = 0x23
```

A raw value of `4` selects enumeration item index 4 in dictionary `0x23`.

This format was observed for the heating curve selection parameter.

### 25.6. Heating curve enumeration example

Dictionary `0x23` contains 18 items on the tested device.

| Index | Label |
|---:|---|
| 0 | OFF |
| 1 | Curve #1.L |
| 2 | Curve #2.L |
| 3 | Curve #3.L |
| 4 | Curve #4.L |
| 5 | Curve #5.L |
| 6 | Curve #6.L |
| 7 | Curve #7.L |
| 8 | Curve #8.L |
| 9 | Curve #1.H |
| 10 | Curve #2.H |
| 11 | Curve #3.H |
| 12 | Curve #4.H |
| 13 | Curve #5.H |
| 14 | Curve #6.H |
| 15 | Curve #7.H |
| 16 | Curve #8.H |
| 17 | Curve #9 |

The labels above are English representations of the device-provided labels.

Always prefer the enumeration dictionary returned by the actual device.

---

## 26. Reading All Configuration Groups

The tested heat pump contains 15 configuration groups with a total of 625 parameter records.

| Group | Parameters |
|---:|---:|
| 1 | 45 |
| 2 | 43 |
| 3 | 48 |
| 4 | 47 |
| 5 | 32 |
| 6 | 48 |
| 7 | 39 |
| 8 | 40 |
| 9 | 14 |
| 10 | 44 |
| 11 | 35 |
| 12 | 48 |
| 13 | 48 |
| 14 | 48 |
| 15 | 46 |
| Total | 625 |

The number of parameters may differ between firmware versions and device models.

### 26.1. Sequential reading

Configuration groups should be requested sequentially.

Do not transmit all group requests simultaneously.

```text
configuration = load_or_request_definitions()

for group in configuration.groups:

    transaction = request_parameter_group(
        group.index,
        values_only = dictionary_has_group(group.index)
    )

    wait_for_required_response_types(transaction)

    decode_and_store_parameters(transaction)

    remove_transaction(transaction)

    wait(1000 ms)
```

### 26.2. Inter-request delay

During testing, a sequence of configuration requests without a sufficient delay caused one group request to be acknowledged but no corresponding response pages were received.

Adding a delay of approximately one second between completed group requests allowed the complete sequence to finish successfully.

A full read of all 15 groups took approximately 105 seconds in one successful test, excluding the initial definition retrieval.

### 26.3. Retry strategy

A recommended retry strategy is:

```text
Maximum attempts: 3
Retry delay:      1-2 seconds
Transaction ID:   New ID for each attempt
```

This is a recommended implementation strategy, not a confirmed requirement of the device protocol.

---

## 27. Reading System Status

System status contains general temperatures and operating-state information.

The request is transmitted to DPS 137.

### 27.1. Request format

| Offset | Length | Value |
|---:|---:|---|
| 0 | 4 | Diagnostic transaction ID |
| 4 | 1 | `0x08` |
| 5 | 239 | Zero padding |

Example:

```text
02 A1 B2 C3 08 00 00 00
[236 zero bytes]
```

Total command length:

```text
244 bytes
```

### 27.2. Request pseudocode

```text
function request_system_status():

    transaction_id = generate_transaction_id(0x02)

    command = zero_filled_byte_array(244)

    write_U32_BE(command, 0, transaction_id)

    command[4] = 0x08

    send_heatmi_command(137, command)

    return transaction_id
```

### 27.3. Expected response types

```text
0x0D - Enumeration dictionary
0x0B - Parameter definitions
0x0C - Current parameter values
```

The tested device returned:

| Response type | Pages |
|---|---:|
| `0x0D` | 1 |
| `0x0B` | 2 |
| `0x0C` | 1 |

A complete system status request generally took approximately 4-5 seconds during local testing.

Recommended initial timeout:

```text
15000 ms
```

Response ordering should not be assumed. The client must collect pages using the transaction identifier and response type.

---

## 28. System Status Enumeration Dictionary — Response 0x0D

Records begin at offset 9.

Each record contains:

| Relative offset | Length | Description |
|---:|---:|---|
| 0 | 2 | Enumeration identifier |
| 2 | 2 | Name length in bytes |
| 4 | Variable | UTF-16BE label |

Example identifiers observed:

| Identifier | Meaning |
|---|---|
| `0x0174` | ON |
| `0x0175` | OFF |

Unlike configuration enumeration dictionaries, system status enumeration values are resolved directly using their 16-bit identifiers.

They are not interpreted as zero-based indexes.

---

## 29. System Status Definitions — Response 0x0B

Records begin at offset 9.

### 29.1. Record structure

| Relative offset | Length | Description |
|---:|---:|---|
| 0 | 2 | Format |
| 2 | 2 | Raw value |
| 4 | 2 | Name length in bytes |
| 6 | Variable | UTF-16BE parameter name |

The next record begins at:

```text
NextOffset = CurrentOffset + 6 + NameLength
```

A format value of `0xFFFF` marks the end of valid records in observed pages.

Zero-filled padding must also be handled.

### 29.2. Parameter identification

These records do not contain a separate parameter identifier.

Parameters must be identified by their position in the ordered definition list.

The following information should be stored:

```text
Parameter index
Parameter name
Parameter format
```

The original order must be preserved across all definition pages.

---

## 30. System Status Values — Response 0x0C

Records begin at offset 9.

Every value record contains four bytes.

| Relative offset | Length | Description |
|---:|---:|---|
| 0 | 2 | Format |
| 2 | 2 | Current raw value |

Values are associated with definitions by their ordered position.

The format of each value record should match the format of the corresponding definition record.

### 30.1. Identified formats

| Format | Interpretation |
|---|---|
| `0x0101` | Signed temperature divided by 10 |
| `0xFFFE` | Enumeration identifier |
| `0xFFFF` | End of records |

### 30.2. Temperature example

```text
01 01 00 D7
```

```text
Format: 0x0101
Raw:    0x00D7 = 215
Value:  21.5 °C
```

Negative temperature example:

```text
01 01 FF ED
```

```text
Raw signed value: -19
Temperature:      -1.9 °C
```

### 30.3. Enumeration example

```text
FF FE 01 74
```

```text
Format:     0xFFFE
Identifier: 0x0174
Label:      ON
```

### 30.4. Complete observed value sequence

The following system status record sequence was captured:

```text
01 01 00 D7
01 01 00 0C
01 01 01 CA
01 01 01 01
FF FE 01 74
FF FE 01 75
FF FE 01 74
FF FF
```

Decoded using the corresponding definitions:

| Parameter | Value |
|---|---|
| TR | 21.5 °C |
| TA | 1.2 °C |
| T5 / DHW | 45.8 °C |
| TWout2_ac | 25.7 °C |
| S3V1 | ON |
| S3V2 | OFF |
| S3V3 | ON |

The exact physical meaning of every sensor abbreviation should be confirmed against the device documentation.

### 30.5. Header fields at offsets 7-8

The tested system status responses contain the following bytes at offsets 7 and 8:

```text
08 07
```

The second byte corresponds to the observed seven system status parameters.

The complete meaning of the first byte has not been established.

---

## 31. Reading Module Status

Module status provides detailed diagnostic information about the heat pump components.

This includes compressor, inverter, fan, expansion valve, refrigerant pressure, and water circulation data.

### 31.1. Request format

The tested module status request is transmitted to DPS 117.

| Offset | Length | Value |
|---:|---:|---|
| 0 | 4 | Diagnostic transaction ID |
| 4 | 1 | `0x05` |
| 5 | 239 | Zero padding |

Example:

```text
02 A1 B2 C3 05 00 00 00
[236 zero bytes]
```

Total command length:

```text
244 bytes
```

### 31.2. Request pseudocode

```text
function request_module_status():

    transaction_id = generate_transaction_id(0x02)

    command = zero_filled_byte_array(244)

    write_U32_BE(command, 0, transaction_id)

    command[4] = 0x05

    send_heatmi_command(117, command)

    return transaction_id
```

### 31.3. Expected response types

```text
0x06 - Module parameter names
0x07 - Module parameter values
```

An additional response type `0x0E` has also been observed.

Its purpose remains unidentified and it is not required by the current module status decoder.

### 31.4. Observed response sizes

| Response type | Pages | Records |
|---|---:|---:|
| `0x06` | 8 | 47 parameter names |
| `0x07` | 1 | 28 parameter values |
| `0x0E` | 1 | Unknown |

A complete module status request generally took approximately 8-9 seconds during testing.

Recommended initial timeout:

```text
30000 ms
```

The number of returned parameter definitions may exceed the number of available live values.

This is normal and must not be treated as a missing-page error.

---

## 32. Module Status Parameter Names — Response 0x06

### 32.1. Header

| Offset | Length | Description |
|---:|---:|---|
| 0 | 4 | Transaction ID |
| 4 | 1 | Total pages |
| 5 | 1 | Page index |
| 6 | 1 | Response type `0x06` |
| 7 | 2 | Additional header/count field |
| 9 | Variable | Parameter name records |

The observed header field at offsets 7-8 contains `0x001C`, corresponding to 28 live values, even though 47 parameter names are transmitted.

It must not be used as the number of parameter name records.

### 32.2. Parameter name record

| Relative offset | Length | Description |
|---:|---:|---|
| 0 | 2 | Parameter identifier |
| 2 | 2 | Name length in bytes |
| 4 | Variable | UTF-16BE parameter name |

The tested module parameter identifiers range from:

```text
0x0145 to 0x0173
```

The names should be stored in a dictionary indexed by the 16-bit parameter identifier.

---

## 33. Module Status Parameter Values — Response 0x07

### 33.1. Header

The header layout is identical to response `0x06`, except that the response type is `0x07`.

Records begin at offset 9.

### 33.2. Parameter value record

Every record contains exactly eight bytes.

| Relative offset | Length | Description |
|---:|---:|---|
| 0 | 2 | Parameter identifier |
| 2 | 2 | Flags |
| 4 | 1 | Decimal precision |
| 5 | 1 | Unit code |
| 6 | 2 | Raw value |

### 33.3. Maximum records per page

```text
Page size:    244 bytes
Header size:    9 bytes
Record size:    8 bytes

Maximum records = floor((244 - 9) / 8)
                = 29
```

The tested device returned 28 live values in one page.

### 33.4. Decimal precision

The decimal precision field explicitly specifies the number of decimal places.

```text
value = raw_value / (10 ^ precision)
```

Examples:

| Precision | Raw value | Decoded value |
|---:|---:|---:|
| 0 | 180 | 180 |
| 1 | 601 | 60.1 |
| 2 | 235 | 2.35 |

Temperature values must be interpreted as signed 16-bit integers.

For other identified units, unsigned interpretation has been used successfully.

Unknown units may require additional investigation before choosing signed or unsigned interpretation.

### 33.5. Unit codes

The following unit mappings have been identified.

| Unit code | Unit |
|---|---|
| `0x00` | No identified unit |
| `0x01` | °C |
| `0x03` | A |
| `0x05` | bar |
| `0x06` | % |
| `0x08` | rps |
| `0x09` | rpm |
| `0x10` | Steps |
| `0x11` | V |
| `0x16` | l/h |

Unknown unit codes should be displayed as raw hexadecimal values instead of assigning speculative units.

### 33.6. Flags

The following flag values have been observed:

```text
0x0000
0x00FF
```

Their exact meaning has not been established.

The raw flags should be preserved for future analysis.

---

## 34. Module Status Decoding Examples

### 34.1. Electronic expansion valve position

```text
01 46 00 00 00 10 00 B4
```

```text
Parameter ID: 0x0146
Flags:        0x0000
Precision:    0
Unit:         0x10 = Steps
Raw value:    0x00B4 = 180
Result:       180 steps
```

### 34.2. Negative temperature

```text
01 48 00 00 01 01 FF ED
```

```text
Parameter ID: 0x0148
Precision:    1
Unit:         0x01 = °C
Signed raw:   -19
Result:       -1.9 °C
```

### 34.3. Compressor frequency

```text
01 59 00 00 01 08 02 59
```

```text
Parameter ID: 0x0159
Precision:    1
Unit:         0x08 = rps
Raw value:    601
Result:       60.1 rps
```

### 34.4. Refrigerant pressure

```text
01 50 00 00 01 05 01 57
```

```text
Parameter ID: 0x0150
Precision:    1
Unit:         0x05 = bar
Raw value:    343
Result:       34.3 bar
```

### 34.5. Water flow rate

```text
01 6D 00 FF 00 16 03 18
```

```text
Parameter ID: 0x016D
Flags:        0x00FF
Precision:    0
Unit:         0x16 = l/h
Raw value:    792
Result:       792 l/h
```

---

## 35. Observed Module Status Parameters

The following table contains all 28 live module parameter records from one captured diagnostic response.

Names have been translated or expanded where their meaning is sufficiently clear.

| ID | Name | Example value |
|---|---|---|
| `0x0146` | EEVm.CUR — Expansion valve position | 180 steps |
| `0x0148` | TF — Coil temperature | -1.9 °C |
| `0x0149` | TD — Discharge temperature | 98.4 °C |
| `0x014A` | TS — Suction temperature | -2.5 °C |
| `0x014E` | TCS | 55.2 °C |
| `0x0150` | PRSd — Pressure | 34.3 bar |
| `0x0151` | WSSW.EEVm | -0.8 °C |
| `0x0152` | SHPV.EEVm | -0.6 °C |
| `0x0157` | TAFD | 3.6 °C |
| `0x0158` | COMPf.SET — Target compressor frequency | 60.1 rps |
| `0x0159` | COMPf.CUR — Current compressor frequency | 60.1 rps |
| `0x015A` | INVT.Vout — Inverter output voltage | 203.3 V |
| `0x015B` | INVT.I — Inverter output current | 6.7 A |
| `0x015C` | Inverter-related temperature | 17.9 °C |
| `0x015D` | INVT.INFO — Inverter information code | 0 |
| `0x015E` | INVT.I — Inverter input current | 10.7 A |
| `0x015F` | Inverter output power | 2.35, unit unconfirmed |
| `0x0160` | FAN1.SET — Target fan speed | 724 rpm |
| `0x0161` | FAN1.CUR — Current fan speed | 725 rpm |
| `0x0168` | TWW1 — Water temperature | 50.7 °C |
| `0x0169` | TWwy1 — Water outlet temperature | 56.0 °C |
| `0x016A` | TWwy2 — Water outlet temperature | 55.8 °C |
| `0x016B` | TA — Outdoor temperature | 1.0 °C |
| `0x016C` | PUMPf.SET | 4500 rpm |
| `0x016D` | PUMPf.CUR — Water flow rate | 792 l/h |
| `0x016E` | PWM.OUT | 5.0% |
| `0x016F` | PWM.IN | 12.6% |
| `0x0170` | PUMPf.ERR — Water pump error code | 0 |

These values represent a single captured operating state and must not be interpreted as normal operating limits or manufacturer specifications.

The exact unit of parameter `0x015F` remains unconfirmed. Although the name indicates inverter output power, the device reports unit code `0x00`.

---

## 36. Caching Parameter Definitions

Parameter names and enumeration labels do not normally need to be downloaded every time the application starts.

A persistent dictionary significantly reduces configuration reading time.

MojaTuya stores its dictionary in:

```text
%LOCALAPPDATA%\MojaTuya\HeatmiDictionary.json
```

Other implementations may use JSON, SQLite, or another persistent storage format.

### 36.1. Recommended cached information

| Information | Response type | Cache |
|---|---|---|
| Configuration group names | `0x01` | Yes |
| Configuration group flags | `0x02` | Optional, refresh when needed |
| Enumeration dictionaries | `0x03` | Yes |
| Configuration parameter names | `0x04` | Yes |
| Configuration parameter values | `0x05` | No |
| Module parameter names | `0x06` | Yes |
| Module parameter values | `0x07` | No |
| System status definitions | `0x0B` | Yes |
| System status values | `0x0C` | No |
| System status enumeration labels | `0x0D` | Yes |

Live values, minimum and maximum values, and potentially dynamic flags should be retrieved from the device rather than treated as permanent definitions.

### 36.2. Recommended dictionary structure

```json
{
  "SchemaVersion": 1,
  "DeviceId": "DEVICE_ID",
  "ModelId": "MODEL_ID",
  "FirmwareVersion": "FIRMWARE_VERSION",
  "Language": "DEVICE_LANGUAGE",
  "GroupNames": {},
  "EnumDictionaries": {},
  "ParameterGroups": {},
  "SystemStatusNames": [],
  "SystemStatusEnums": {},
  "ModuleStatusNames": {},
  "CompletedSections": []
}
```

This is a conceptual storage format, not a mandatory protocol requirement.

### 36.3. Dictionary validation

When reading configuration values only:

1. Verify the group index.
2. Verify the parameter count.
3. Verify that every returned parameter identifier exists in the dictionary.
4. Verify that no parameter identifier is duplicated.
5. Verify that all expected parameters were received.

If validation fails, discard the cached definitions for that group and request names and values again.

### 36.4. System and module status caching limitation

The currently identified system and module status requests cause the device to transmit both definitions and values.

A client can reuse cached definitions and decode only the value pages, but this does not prevent the device from transmitting the definition pages.

Separate values-only commands for system status and module status have not yet been identified.

This is different from configuration parameter groups, where the values-only request mode `0x04` has been confirmed.

---

## 37. Recommended Complete Client Implementation

A complete monitoring client can be implemented using the following sequence.

```text
START
  |
  +-- Load device settings
  |
  +-- Load cached dictionaries
  |
  +-- Connect TCP port 6668
  |
  +-- Start receive loop
  |
  +-- Start heartbeat loop
  |
  +-- Process automatic DPS reports
  |
  +-- Request configuration definitions if missing
  |
  +-- Request configuration groups when needed
  |
  +-- Request system status when needed
  |
  +-- Request module status when needed
  |
  +-- Continue monitoring
  |
  +-- Stop heartbeat
  |
  +-- Close TCP connection
  |
  +-- Stop receive loop
  |
 END
```

### 37.1. Main receive loop

```text
function receive_loop():

    while connection_is_active:

        packet = receive_tuya_packet()

        if packet.command == 0x09:
            process_heartbeat_response()
            continue

        json = decode_tuya_response(packet)

        if json is empty:
            continue

        if json does not contain "dps":
            continue

        for each dps_id, dps_value in json["dps"]:

            if dps_value is a standard scalar:
                process_standard_dps(dps_id, dps_value)
                continue

            if dps_id is a known RAW DPS:

                binary = BASE64_DECODE(dps_value)

                update_raw_dps_monitor(dps_id, binary)

                if dps_id in [106, 108, 110]:
                    decode_zone_information(dps_id, binary)

                if dps_id in [118, 119, 120, 121, 122, 123]:
                    process_response_page(dps_id, binary)
```

### 37.2. Request lifecycle

```text
function execute_request(request, expected_types, timeout):

    transaction_id = generate_transaction_id()

    register_pending_transaction(transaction_id)

    try:

        send_request(request, transaction_id)

        wait_until_all_expected_types_are_complete(
            transaction_id,
            expected_types,
            timeout
        )

        return decode_transaction(transaction_id)

    finally:

        remove_pending_transaction(transaction_id)
```

Registering the pending transaction before sending the command prevents a race condition in which an immediate response arrives before the application starts waiting for it.

### 37.3. Recommended timeouts

| Operation | Suggested timeout |
|---|---:|
| TCP connection | 3-5 seconds |
| TCP write | 5 seconds |
| Continuous packet reception | 30 seconds |
| Configuration definitions | 30 seconds |
| Individual configuration group | 20 seconds |
| System status | 15 seconds |
| Module status | 30 seconds |
| Heartbeat interval | 10 seconds |
| Delay between configuration groups | 1 second |

These values are based on successful testing and implementation choices. They are not manufacturer-defined protocol limits.

---

## 38. Error Handling and Reliability

A production implementation should handle:

- TCP connection failures.
- Socket disconnection.
- Partial TCP reads.
- Invalid packet prefixes and suffixes.
- Invalid packet lengths.
- CRC32 mismatches.
- Invalid AES padding.
- Invalid UTF-8 or JSON.
- Invalid Base64 values.
- Unexpected transaction identifiers.
- Missing response pages.
- Duplicate response pages.
- Inconsistent page counts.
- Invalid UTF-16BE string lengths.
- Unknown parameter identifiers.
- Unknown data types and unit codes.
- Outdated cached dictionaries.
- Request timeouts.

### 38.1. Reconnection

If the TCP connection is lost:

1. Stop the heartbeat loop.
2. Cancel pending transactions.
3. Close the socket.
4. Stop the existing receive loop.
5. Clear incomplete response pages.
6. Reconnect after a suitable delay.
7. Restart the receive and heartbeat loops.

Do not reuse incomplete transactions from the previous connection.

### 38.2. Request acknowledgement

A successful Tuya `0x07` acknowledgement indicates that the control message was accepted at the Tuya transport level.

It does not guarantee that:

- The requested Heatmi operation completed.
- The response pages will arrive.
- A configuration parameter was changed.
- The device accepted every field of the binary command.

Application-level success must be determined using the expected response pages or by independently reading the resulting device state.

### 38.3. Unknown fields

Unknown fields should be retained in their original binary form.

A decoder should preferably expose:

```text
DPS identifier
Transaction identifier
Response type
Page index
Parameter identifier
Raw value
Raw flags
Raw format
Raw unit code
Decoded value
Reception timestamp
```

This allows additional protocol research without losing information.

---

## 39. Command Reference Summary

All Heatmi commands listed below are constructed as 244-byte binary arrays, with unused bytes filled with zeros.

`RR RR RR` represents three transaction-specific bytes.

| Operation | DPS | Initial command bytes | Expected responses |
|---|---:|---|---|
| Configuration definitions, step 1 | 140 | `01 RR RR RR 01 00 00 00` | Combined definition transaction |
| Configuration definitions, step 2 | 140 | `01 RR RR RR 02 00 00 00` | `01`, `02`, `03` |
| Parameter names and values | 140 | `01 RR RR RR 03 00 00 GG` | `04`, `05` |
| Parameter values only | 140 | `01 RR RR RR 03 04 00 GG` | `05` |
| System status | 137 | `02 RR RR RR 08 00 00 00` | `0B`, `0C`, `0D` |
| Module status | 117 | `02 RR RR RR 05 00 00 00` | `06`, `07`, optional `0E` |

`GG` represents the zero-based configuration group index.

The two configuration definition commands must use the same transaction identifier.

All commands are transported through Tuya command `0x07`.

---

## 40. Response Format Reference Summary

| Type | Record start offset | Record size | Identification method |
|---|---:|---|---|
| `0x01` | 8 | 4 + name length | Group ID |
| `0x02` | 8 | 4 bytes | Group ID |
| `0x03` | 9 | 4 + name length | Dictionary ID and item order |
| `0x04` | 9 | 4 + name length | Parameter ID |
| `0x05` | 9 | 10 bytes | Parameter ID |
| `0x06` | 9 | 4 + name length | Parameter ID |
| `0x07` | 9 | 8 bytes | Parameter ID |
| `0x0B` | 9 | 6 + name length | Ordered parameter index |
| `0x0C` | 9 | 4 bytes | Ordered parameter index |
| `0x0D` | 9 | 4 + name length | Enumeration ID |
| `0x0E` | Unknown | Unknown | Unknown |

---

## 41. Security Considerations

Tuya protocol 3.3 uses AES-128-ECB encryption and CRC32 packet integrity checking.

CRC32 is not a cryptographic message authentication mechanism.

The protocol should not be exposed directly to the public Internet.

Recommended security practices:

- Keep the LocalKey private.
- Do not publish real Device IDs or LocalKeys in source code.
- Do not expose TCP port 6668 through Internet port forwarding.
- Restrict access to trusted local network clients.
- Avoid logging credentials.
- Protect stored device settings.
- Validate all incoming binary lengths and offsets.
- Treat undocumented configuration commands with caution.

A successful TCP connection alone does not prove that the LocalKey is correct.

Successful decryption and validation of an encrypted device response provide a stronger indication that the correct LocalKey is being used.

---

## 42. Configuration Write Operations

The Heatmi protocol also supports configuration changes.

Selected configuration write operations have been observed during reverse engineering, including heating curve selection and domestic hot water control.

However, the complete write protocol, parameter access restrictions, validation rules, and possible side effects have not been fully established.

This document intentionally focuses on monitoring and read operations.

Developers should not assume that every parameter returned by a configuration read operation can safely be modified.

Parameters related to compressor operation, refrigerant pressure, defrosting, protection thresholds, and expansion valve control may affect equipment safety and reliability.

---

## 43. Remaining Research

The following protocol areas require additional investigation:

- Complete DPS 101 firmware information structure.
- Complete DPS 102 system information structure.
- Manufacturer and hardware model identification.
- Complete DPS 104 general configuration structure.
- Complete heating zone binary layouts.
- Complete domestic hot water binary layout.
- Exact meanings of configuration group flags.
- Exact meanings of configuration parameter flags.
- Additional configuration data types.
- Additional module status unit codes.
- Module status flags.
- Response type `0x0E`.
- System status values-only request.
- Module status values-only request.
- Energy statistics retrieval using DPS 136.
- Current error retrieval.
- Historical error retrieval using DPS 139.
- Configuration write acknowledgements.
- Compatibility with other Heatmi-based devices.
- Firmware-dependent protocol differences.

Contributions containing anonymized packet captures, decoded DPS messages, and verified parameter definitions are welcome.

---

## 44. Reference Implementation

The MojaTuya project contains a C# reference implementation of the protocol described in this document.

Relevant implementation components include:

| Component | Responsibility |
|---|---|
| TuyaDevice33 | TCP communication, heartbeat, encryption and requests |
| TuyaPacket33 | Tuya packet construction and parsing |
| TuyaCrypto | AES encryption and CRC32 |
| TuyaHeatPump | Basic heat pump DPS decoding |
| HeatPumpResponseCollector | Transaction and response page collection |
| HeatPumpConfigurationDecoder | Configuration group and parameter decoding |
| HeatPumpSystemStatusDecoder | System status decoding |
| HeatPumpModuleStatusDecoder | Module status decoding |
| HeatmiDictionary | Persistent parameter definitions |
| HeatmiDictionaryStorage | Dictionary serialization and storage |

The protocol itself is independent of C#, Windows Forms, and the .NET Framework.

Any programming language capable of TCP socket communication, AES-128-ECB encryption, CRC32 calculation, JSON processing, Base64 encoding, and big-endian binary decoding can implement a compatible client.

---

## 45. Disclaimer

This document describes an unofficial, reverse-engineered communication protocol.

It is based on observed device behavior and experimental testing with a specific heat pump and firmware configuration.

Compatibility with other devices is not guaranteed.

Unconfirmed field interpretations may change as additional information becomes available.

Neither this document nor the MojaTuya project is affiliated with Tuya, Rotenso, or the original heat pump manufacturer.

Use the information provided here responsibly and at your own risk.