# Industrial Protocol Analysis — SharpSCADA

This document analyses every industrial communication protocol that SharpSCADA currently supports.  
Each section describes the standard itself, how SharpSCADA implements it, the supported memory areas / function codes, addressing conventions, and known limitations.

---

## Table of Contents

1. [Modbus TCP](#1-modbus-tcp)
2. [Modbus RTU](#2-modbus-rtu)
3. [Siemens S7 Ethernet (S7 300 / 400 / 200 / 1200 / 1500)](#3-siemens-s7-ethernet)
4. [Allen-Bradley EtherNet/IP (ControlLogix / CompactLogix)](#4-allen-bradley-ethernetip)
5. [Omron FINS over UDP (CS / CJ series)](#5-omron-fins-over-udp)
6. [Panasonic FP Serial](#6-panasonic-fp-serial)
7. [OPC DA (OLE for Process Control – Data Access)](#7-opc-da)
8. [DDE (Dynamic Data Exchange)](#8-dde)
9. [SharpSCADA Client / Gateway Driver (internal TCP)](#9-sharpsscada-clientgateway-driver)
10. [Summary Comparison Table](#10-summary-comparison-table)

---

## 1. Modbus TCP

### Standard overview
Modbus TCP encapsulates the classic Modbus PDU inside a TCP/IP packet.  
The frame structure is:

```
┌──────────────────────────────────────────────┐
│  MBAP Header (7 bytes)                        │
│   Transaction ID (2) | Protocol ID (2=0x0000) │
│   Length (2)         | Unit ID / Slave ID (1) │
├──────────────────────────────────────────────┤
│  PDU (up to 249 bytes)                        │
│   Function Code (1) | Data (≤ 248 bytes)      │
└──────────────────────────────────────────────┘
```

ADU = MBAP (7 B) + PDU ≤ 256 bytes → PDU ≤ 249 bytes.

### SharpSCADA implementation
- **Driver class:** `ModbusTCPReader` (`ModbusDriver/ModbusTCPDriver.cs`)  
- **Transport:** TCP, default port **502**  
- **PDU size configured:** 249 bytes (`0xF9`)

### Supported function codes

| Code | Hex  | Name                         | Direction |
|------|------|------------------------------|-----------|
| 01   | 0x01 | Read Coils                   | Read      |
| 02   | 0x02 | Read Discrete Inputs         | Read      |
| 03   | 0x03 | Read Holding Registers       | Read      |
| 04   | 0x04 | Read Input Registers         | Read      |
| 05   | 0x05 | Write Single Coil            | Write     |
| 06   | 0x06 | Write Single Register        | Write     |
| 15   | 0x0F | Write Multiple Coils         | Write     |
| 16   | 0x10 | Write Multiple Registers     | Write     |
| 23   | 0x17 | Read/Write Multiple Registers | Read+Write |

### Address notation

| Prefix | Area                  | Example    |
|--------|-----------------------|------------|
| `0`    | Coil (bit)            | `0101`     |
| `1`    | Discrete Input (bit)  | `10001`    |
| `3`    | Input Register (word) | `30001`    |
| `4`    | Holding Register      | `40001`    |
| `4x.n` | Holding Register bit  | `40001.3`  |

A slave ID can be prefixed with a colon: `1:40001` targets slave 1, register 40001.

### Byte order
Holding and Input registers use **big-endian** (network byte order).

### Limitations
- Multi-slave access per driver instance is supported through address prefixing but each `ModbusTCPReader` instance opens one TCP connection.
- No support for Modbus TCP server (listener) mode within SharpSCADA itself.

---

## 2. Modbus RTU

### Standard overview
Modbus RTU is a compact binary framing protocol designed for serial lines (RS-232, RS-485).  
Frame structure:

```
┌──────────────────────────────────────────────────┐
│  Slave Address (1 byte)                           │
│  Function Code (1 byte)                           │
│  Data (variable)                                  │
│  CRC-16 (2 bytes, little-endian)                  │
└──────────────────────────────────────────────────┘
```

### SharpSCADA implementation
- **Driver class:** `ModbusRTUReader` (`ModbusDriver/ModbusRTUDriver.cs`)  
- **Transport:** Serial port (COM port)

### Configurable serial parameters

| Parameter   | Default | Values                        |
|-------------|---------|-------------------------------|
| Baud rate   | 9600    | 1200 – 115200                 |
| Data bits   | 8       | 7, 8                          |
| Stop bits   | 1       | 1, 1.5, 2                     |
| Parity      | None    | None, Even, Odd, Mark, Space  |
| Timeout     | 3000 ms | configurable                  |

### Supported function codes
Same function codes as Modbus TCP (FC 01–06, 15, 16) plus CRC-16 error checking on every frame.

### Address notation
Identical to Modbus TCP (see §1) but without the slave-ID colon prefix (the slave address is specified at driver configuration level).

### Limitations
- One COM port per driver instance.
- No Modbus ASCII variant support.

---

## 3. Siemens S7 Ethernet

### Standard overview
Siemens S7 Communication (S7Comm / S7Comm-Plus) is a proprietary protocol developed by Siemens for their SIMATIC S7 programmable controllers.  It runs over Industrial Ethernet using the ISO-on-TCP transport (RFC 1006), port **102**.

Supported PLC families:
- **S7-200** (via PG/PC interface)
- **S7-300 / S7-400** (full S7Comm)
- **S7-1200 / S7-1500** (S7Comm over ISO-TCP)

### SharpSCADA implementation
- **Driver class:** `SiemensTCPReader` (`SiemensPLCDriver/SiemensPLCDriver.cs`)  
- **Underlying library:** `libnodave` (open-source Siemens communication library originally by Thomas Hergenhahn; see `dll/` folder in this repository)  
- **Transport:** TCP port 102 (ISO-on-TCP / RFC 1006)  
- **PDU size:** 220 bytes (adjustable; maximum 240 bytes for S7-300/400)

### Supported memory areas

| Area code | libnodave constant | Description                |
|-----------|--------------------|----------------------------|
| DB        | `daveDB`           | Data blocks (DBx,Dy)       |
| M         | `daveFlags`        | Bit memory (Merker)        |
| I         | `daveInputs`       | Process image inputs       |
| Q         | `daveOutputs`      | Process image outputs      |

### Address notation

| Example          | Meaning                                                          |
|------------------|------------------------------------------------------------------|
| `DB10,D20`       | Data block 10, double word (32-bit) at byte offset 20           |
| `DB10,W10`       | Data block 10, word (16-bit) at byte offset 10                  |
| `DB10,D4.2`      | Data block 10, byte offset 4, bit 2 (the `,D` prefix is the libnodave DB address format; when combined with a `.bit` suffix it denotes bit access within that byte) |
| `M10.3`          | Bit memory byte 10, bit 3                                        |
| `I0.0`           | Input byte 0, bit 0                                              |
| `Q4.5`           | Output byte 4, bit 5                                             |

### Supported data types
BOOL, BYTE, WORD, SHORT, DWORD, INT (32-bit), FLOAT.

### Connection parameters
`Rack` and `Slot` are configurable (required by libnodave to identify the CPU module in the backplane).

### Limitations
- Relies on the native `libnodave` DLL; the driver must run on Windows.
- S7-1200/1500 requires Siemens "PUT/GET" communication to be enabled in the PLC settings (TIA Portal).
- No support for optimised data block access (partial DB read) available in S7-1500 S7Comm-Plus.

---

## 4. Allen-Bradley EtherNet/IP

### Standard overview
EtherNet/IP (Ethernet Industrial Protocol) is an application-level protocol managed by ODVA.  It wraps the Common Industrial Protocol (CIP) over standard TCP/UDP Ethernet.  Port **44818** is used for explicit messaging (read/write); port **2222** for implicit (I/O) messaging.

### SharpSCADA implementation
- **Driver class:** `ABEtherNetReader` (`ABPLCReader/ABPLCDriver.cs`)  
- **Underlying library:** `Tuxeip` (open-source EtherNet/IP library, unmanaged C, called via P/Invoke)  
- **Transport:** TCP port 44818  
- **PDU size:** 492 bytes  
- **Supported PLCs:** ControlLogix, CompactLogix (Logix family, `Plc_Type.LGX`)

### Connection parameters

| Parameter | Description                        |
|-----------|------------------------------------|
| IP        | PLC IP address                     |
| Rack      | Backplane rack number (default 1)  |
| Slot      | CPU slot number (default 0)        |

Connection sequence:
1. `OpenSession` — open TCP session
2. `RegisterSession` — register EtherNet/IP session
3. `ConnectPLCOverCNET` — establish CIP connection

### Address notation

| Format        | Example     | Meaning                           |
|---------------|-------------|-----------------------------------|
| `N<file>[<e>]`   | `N7[0]`     | Integer file 7, element 0         |
| `F<file>[<e>]`   | `F8[2]`     | Float file 8, element 2           |
| `N<f>[<e>].<b>` | `N7[0].3`   | Bit 3 of integer file 7, element 0 |

`N` area maps to `ABAREA.N`; `F` area maps to `ABAREA.F`.

### Supported data types
BOOL (bit within integer), INT (16-bit), DINT (32-bit), REAL (32-bit float).

### Limitations
- Only the Logix PLC type is configured; MicroLogix / SLC 500 are not tested.
- The `Tuxeip` library is unmanaged code — requires x86 or x64 native DLL to match the process architecture.
- Implicit (cyclic) I/O connections are not implemented; only explicit (read/write on demand) messaging is used.

---

## 5. Omron FINS over UDP

### Standard overview
FINS (Factory Interface Network Service) is Omron's proprietary command/response protocol for communication between PLCs, host computers, and other network devices.  SharpSCADA uses FINS over UDP (FINS/UDP), which uses port **9600** by default.

### SharpSCADA implementation
- **Driver class:** `OmronCsCjUDPReader` (`OmronPlcDriver/OmronUdpReader.cs`)  
- **Transport:** UDP, default port **9600**  
- **Supported PLC families:** CS series, CJ series

### Supported memory areas

| Address prefix | FINS memory code | Description                    |
|----------------|-----------------|--------------------------------|
| (numeric)      | `fctCIO`        | CIO (Core I/O) area            |
| `D`            | `fctDM`         | DM (Data Memory) area          |
| `H`            | `fctHR`         | HR (Holding Relay) area        |
| `A`            | `fctA`          | AR (Auxiliary Relay) area      |

### Address notation

| Example  | Meaning                              |
|----------|--------------------------------------|
| `100`    | CIO word 100                         |
| `100.5`  | CIO word 100, bit 5                  |
| `D200`   | DM word 200                          |
| `D200.3` | DM word 200, bit 3                   |
| `H10`    | HR word 10                           |
| `A5`     | AR word 5                            |

### Connection parameters

| Parameter   | Description                      |
|-------------|----------------------------------|
| IP          | PLC IP address                   |
| Port        | UDP port (default 9600)          |
| PlcNodeId   | PLC node number on FINS network  |
| PcNodeId    | PC node number on FINS network   |
| PDU         | Configurable packet size limit   |

The PDU size is configurable (unlike other drivers) to allow tuning for network load vs. polling speed.

### Byte order
Network byte order (big-endian) for all data.

### Limitations
- UDP is connectionless; the driver does not retry lost packets automatically.
- FINS over TCP variant is not implemented.
- Only CS/CJ memory areas are mapped; CX series specific areas are not covered.

---

## 6. Panasonic FP Serial

### Standard overview
Panasonic FP PLCs communicate via a proprietary ASCII-based serial protocol over RS-232 or RS-485.  SharpSCADA implements the Panasonic computer link protocol for the FP series.

### SharpSCADA implementation
- **Driver class:** `PanasonicSerialReader` (`PanasonicDriver/PanasonicSerialReader.cs`)  
- **Transport:** Serial port (COM port)  
- **PDU size:** 256 bytes per frame

### Configurable serial parameters
Configured via the `spare1` parameter in the format `{COMx,BaudRate,Parity,DataBits,StopBits}`, e.g. `{COM3,9600,Odd,8,One}`.

| Parameter   | Default |
|-------------|---------|
| Baud rate   | 9600    |
| Data bits   | 8       |
| Stop bits   | One     |
| Parity      | Odd     |

### Supported data operations
Read and write of multiple registers (up to 60 registers per request as indicated by the `Limit` property).

### Limitations
- Serial interface only; no Ethernet variant for Panasonic MEWTOCOL-COM.
- Read limit of 60 registers per single request.

---

## 7. OPC DA

### Standard overview
OPC DA (OLE for Process Control – Data Access) is a COM/DCOM-based standard for real-time data exchange between OPC servers and clients on Windows.  OPC DA versions 1.0, 2.0 (most common), and 3.0 are defined by the OPC Foundation.

### SharpSCADA implementation
- **Driver class:** `OPCReader` with group class `OPCGroup` (`OPCDriver/OPCDriver.cs`)  
- **Underlying library:** Custom COM interop via `OPC.Data.Interface` (wrapping `IOPCServer`, `IOPCGroup`, `IOPCDataCallback`)  
- **Transport:** COM/DCOM (local or remote via DCOM)

### Key interfaces used

| OPC Interface        | Purpose                                    |
|----------------------|--------------------------------------------|
| `IOPCServer`         | Connect to OPC server, enumerate groups    |
| `IOPCItemMgt`        | Add / remove items in a group              |
| `IOPCSyncIO`         | Synchronous read / write                   |
| `IOPCAsyncIO2`       | Asynchronous (callback-based) read         |
| `IOPCDataCallback`   | Receive data change notifications          |

### Subscription model
OPC groups map to `IGroup` in SharpSCADA.  Each group has:
- **Update rate** — how often the OPC server polls the device.
- **Dead band** — minimum change threshold for a data-change notification.
- **Active flag** — whether the group is subscribed for callbacks.

### Limitations
- OPC DA requires Windows and the OPC Core Components (DCOM).
- Remote OPC servers require DCOM firewall and DCOM security configuration.
- OPC DA is being superseded by OPC UA; UA is listed in the SharpSCADA roadmap but not yet implemented.
- The `IsActive` property cannot be set reliably for OPC groups due to a COM interop issue noted in the source code.

---

## 8. DDE

### Standard overview
DDE (Dynamic Data Exchange) is a legacy Windows inter-process communication mechanism.  It was widely used in older SCADA systems to exchange data with applications like Excel or HMI packages that expose a DDE server interface.

### SharpSCADA implementation
- **Driver class:** `DDEReader` (`DDEDriver/DDEDriver.cs`)  
- **Transport:** Windows DDE (DDEML API)  
- **Status:** Listed in the README as a future release item; the driver skeleton is present but may be incomplete.

### Key parameters

| Parameter   | Description                          |
|-------------|--------------------------------------|
| LinkName    | DDE service name of the target app   |
| ServerName  | DDE server/topic string              |

### Limitations
- Windows-only; relies on `DDEML.dll` native API.
- DDE is a deprecated technology; no security, no authentication, and prone to race conditions.
- Intended for integration with legacy HMI/SCADA software that still exposes DDE interfaces (e.g., older Wonderware or KEPServerEX versions).

---

## 9. SharpSCADA Client / Gateway Driver

### Overview
SharpSCADA includes a lightweight proprietary TCP-based gateway driver that allows a SharpSCADA client application to connect to a running SharpSCADA gateway server (BatchCoreTest / BatchCoreService) and read/write tag values without knowing the underlying field-bus protocol.  This provides a unified, OPC-like abstraction over all the protocols above.

### Implementation
- **Driver class:** `ClientReader` (`ClientDriver/ClientDriver.cs`)  
- **Transport:** Two TCP sockets — one for sending commands, one for receiving data.

### Role in the architecture

```
  Field Device  ←─── field protocol (Modbus/S7/EIP/…) ───→  SharpSCADA Gateway
                                                                      │
                                                             TCP (Client Driver)
                                                                      │
                                                          SharpSCADA Client App
```

The gateway decouples the client application from the specifics of each field-bus protocol.

### Limitations
- Proprietary framing; not interoperable with third-party systems.
- TLV (Type-Length-Value) byte-order conversion between client and server requires careful testing in mixed endian environments (noted in source).

---

## 10. Summary Comparison Table

| Protocol           | Transport    | Standard          | Target Devices                          | Port / COM   | Read/Write | Status     |
|--------------------|--------------|-------------------|-----------------------------------------|--------------|------------|------------|
| Modbus TCP         | TCP/IP       | IEC 61158 / open  | Any Modbus-TCP slave                    | TCP 502      | R/W        | ✅ Released |
| Modbus RTU         | Serial       | IEC 61158 / open  | Any Modbus-RTU slave                    | COM port     | R/W        | ✅ Released |
| Siemens S7         | TCP/IP       | Proprietary       | S7-200/300/400/1200/1500                | TCP 102      | R/W        | ✅ Released |
| AB EtherNet/IP     | TCP/IP       | ODVA / CIP        | ControlLogix, CompactLogix              | TCP 44818    | R/W        | ✅ Released |
| Omron FINS/UDP     | UDP/IP       | Proprietary       | CS/CJ series                            | UDP 9600     | R/W        | ✅ Released |
| Panasonic FP Serial| Serial       | Proprietary       | Panasonic FP series                     | COM port     | R/W        | ✅ Released |
| OPC DA             | COM/DCOM     | OPC Foundation    | Any OPC DA 2.0/3.0 server               | DCOM         | R/W        | ✅ Released |
| DDE                | Windows IPC  | Legacy Windows    | DDE-capable apps (Excel, legacy HMI)    | –            | R          | 🔜 Planned  |
| Mitsubishi         | TBD          | Proprietary       | Mitsubishi MELSEC series                | TBD          | R/W        | 🔜 Planned  |
| OPC UA             | TCP/IP       | OPC Foundation    | Any OPC UA server                       | TCP 4840     | R/W        | 🔜 Planned  |
| SharpSCADA Client  | TCP/IP       | Proprietary       | SharpSCADA gateway server               | Configurable | R/W        | ✅ Released |

---

*Generated from source-code analysis of the SharpSCADA repository.*  
*For deployment details see `Document/部署流程.doc`; for tag configuration see `Document/设计流程.doc`.*
