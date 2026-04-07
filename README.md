SharpSCADA - Industrial Control Gateway, Lightweight SCADA Software
===================
Introduction
-------------
Technology used:
- Development language: C#
- Runtime environment: .NET Framework
- Database: SQL Server

Features
-------------

* 1. Lightweight Industrial Control Gateway:
Supports several major industrial protocols including Siemens Profinet, AB EtherNetIP, Schneider Modbus, and OPC. Uses an OPC-like interface gateway.

* 2. Data Acquisition, Archiving, Alerting, and Configuration Tool
Supports real-time data acquisition, historical data archiving, variable-triggered alerts, and simple configuration using the TagConfig tool.

* 3. Human-Machine Interface (Design-time and Runtime)

*Design-time:
Uses Microsoft Visual Studio + designer plugin (tested with VS2010-VS2015 Community Edition).
Complex graphical components can be implemented by inheriting the HMIControlBase interface with minimal code.
Supports drag-and-drop, grouping, linking, variable binding, and editing of graphical elements.

*Runtime: Compiled and run as an executable via Microsoft Visual Studio.


Prerequisites
-------------
Windows: Supported operating systems: Windows 7/8/10/Server 2008
.NET Framework 4.0/4.5/4.6
SQL Server Express 2014/2008

Installation
-------------

Download the latest version and extract it:

* 1. Open the project file directly to test the source code:
Run DataExchange.sln under ..\SCADA\Program (supports VS2010-2015)

* 2. Run the executable files for testing:
Server-side test: Run BatchCoreTest.exe under ..\SCADA\Program\BatchCoreTest\bin\Debug
Client-side test: Run CoreTest.exe under ..\SCADA\Program\CoreTest\bin\Debug
Please refer to the tutorials in the Document folder: "Deployment Process" and "Design Process". For issues, refer to the FAQ document.

Quick Start
-------------
* 1. Restore the database
* 2. Modify the configuration file and copy it to the root of the C: drive
* 3. Update the driver path in the database
* 4. Run the DEMO
Refer to the "Deployment Process" document for detailed steps.

Recommended Development Tools
-------------
Visual Studio/Blend: Used as the configuration designer. VS2010 and VS2015 are recommended.

Project Structure
-------------
Currently supported drivers:

* Released:
In-memory database
Modbus TCP/RTU
OPC DA
Siemens S300/200/1200/1500
Panasonic
AB EtherNetIP
Omron UDP
* Upcoming releases:
DDE
Mitsubishi

Directory Structure
-------------
* Database directory [stores data files]:
db2014.bak is the SQL Server 2014 database backup file.
db2008.bak is the SQL Server 2008 database backup file.
test.opf is a Kepserver 4.5 data file (can be restored to a variable table using that software).
Two CSV files contain two sets of variables.

* DataConfig directory [stores configuration files]:
host.cfg is the main configuration file; the first line contains the gateway server name/IP address. For local testing, use the default value "localhost".
client.xml is the client configuration file.
server.xml is the gateway service configuration file.

* dll directory [stores drivers and third-party components]:
OPCDriver is the OPC communication component.
Dynamicdatadisplay: open-source archived data display component, http://dynamicdatadisplay.codeplex.com/
WPFToolkit: open-source WPF extension toolkit, http://wpftoolkit.codeplex.com
libnodave: open-source Siemens driver library (https://github.com/netdata/libnodave)

* TagConfig directory [stores configuration tool]:
Easily configure drivers, groups, variables, alarms, ranges, and more. Supports import and export.

* Program directory [stores source code]:
BatchCoreTest project: gateway server test code (console output).
BatchCoreService project: same as BatchCoreTest but can be compiled as a Windows service.
DataService project: framework and main interface components.
CoreTest project: sample files including a series of UI elements.
HMIControl project: graphical components with toolbar drag-and-drop support.
LinkableControlDesignTime project: Visual Studio designer plugin.
DataHelper project: SQL database helper component; also provides support for variable data archiving.
ClientDriver, ModbusDriver, OPCDriver, FileDriver: various communication components.

* Example directory [stores samples]:
Refer to Document/Deployment Process to restore the database and modify the configuration file.
Start BatchCoreTest.exe (server-side).
Then start CoreTest.exe (client-side).

Roadmap
-------------
* Support .NET Core. (A test version is already available in the CoreApp folder.)
* Implement more communication interfaces: such as Omron, OPC UA, etc.
* Richer graphical components: for industries such as building automation, chemical engineering, etc.
* Feature extensions: such as further data processing, process control, etc.
* Security: Security is the top priority and currently needs significant improvement.

Showcase
-------------
![](https://github.com/GavinYellow/SharpSCADA/raw/master/Showcase/guage.png)
![](https://github.com/GavinYellow/SharpSCADA/raw/master/Showcase/Receiving1.png)
![](https://github.com/GavinYellow/SharpSCADA/raw/master/Showcase/scada1.png)

Personal Homepage
-------------
http://www.cnblogs.com/evilcat/

Tutorial
-------------
https://edu.csdn.net/course/detail/30835

Contact
-------------
hijkl1999@yeah.net
QQ Group: 102486275

Contributors
-------------
[topmail](https://github.com/topmail),  [qwe7922142](https://github.com/qwe7922142),  [tonyshen277](https://github.com/tonyshen277),  [yangjingzhao123](https://github.com/yangjingzhao123), [xiebinghai](https://github.com/xiebinghai)

License
-------------
LGPL
