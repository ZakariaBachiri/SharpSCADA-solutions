using DataService;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.IO.Ports;
using System.Text;

namespace PanasonicPLCriver
{
    [Description("Panasonic protocol serial communication")]
    public class PanasonicSerialReader : IPLCDriver, IMultiReadWrite
    {
        private SerialPort _serialPort;
        List<IGroup> _grps = new List<IGroup>();
        public IEnumerable<IGroup> Groups
        {
            get { return _grps; }
        }
        IDataServer _server;
        public IDataServer Parent
        {
            get { return _server; }
        }
        #region Methods not used in this program
        short _id;
        public short ID
        {
            get
            {
                return _id;
            }
        }
        public string GetAddress(DeviceAddress address)
        {
            return string.Empty;
        }
        #endregion
        public PanasonicSerialReader(IDataServer server, short id, string name)
        {
            _server = server;
            _id = id;
            _name = name;
            //spare1 = {COM3,9600,Odd,8,One}
        }

        public bool IsClosed
        {
            get
            {
                return _serialPort.IsOpen == false;
            }
        }

        public int Limit
        {
            get { return 60; }//Should be upper limit of maximum read count
        }

        string _name;
        public string Name
        {
            get
            {
                return _name;
            }
        }

        public int PDU
        {
            get
            {
                return 256;//everyByte count
            }
        }
        string _com;
        public string ServerName
        {
            get { return _com; }
            set { _com = value; }
        }

        private int _timeOut;
        private byte _devId;

        public int TimeOut
        {
            get { return _timeOut; }
            set { _timeOut = value; }
        }

        public event IOErrorEventHandler OnError;

        public IGroup AddGroup(string name, short id, int updateRate, float deadBand = 0, bool active = false)
        {
            ShortGroup grp = new ShortGroup(id, name, updateRate, active, this);
            _grps.Add(grp);
            return grp;
        }

        public bool Connect()
        {
            try
            {
                if (_serialPort == null)
                    _serialPort = new SerialPort(_com, 57600, Parity.Odd, 8, StopBits.One);
                _serialPort.Open();
                _serialPort.NewLine = "\r";
                _serialPort.ReadTimeout = 10000;
                return true;
            }
            catch (IOException error)
            {
                if (OnError != null)
                {
                    OnError(this, new IOErrorEventArgs(error.Message));
                }
                return false;
            }
        }

        public void Dispose()
        {
            foreach (IGroup grp in _grps)
            {
                grp.Dispose();
            }
            _grps.Clear();
            _serialPort.Close();
        }
        private bool isBool(string area)
        {
            if (area == "X" || area == "Y" || area == "R" || area == "T" || area == "C")
                return true;
            else
                return false;
        }
        private bool isBool(int area)
        {
            if (area == Panasonic.Xarea || area == Panasonic.Yarea || area == Panasonic.Rarea || area == Panasonic.Tarea || area == Panasonic.Carea)
                return true;
            else
                return false;
        }
        public DeviceAddress GetDeviceAddress(string address)
        {
            DeviceAddress dv = DeviceAddress.Empty;
            if (string.IsNullOrEmpty(address))
                return dv;
            string area = address.Substring(0, 1);
            if (!isBool(area))//If input is not single contact register address
            {
                int st;
                int.TryParse(address.Substring(2), out st);
                dv.Start = st;
                switch (address.Substring(0, 2))
                {
                    case "DT":
                        dv.Area = Panasonic.DTarea;
                        break;
                    case "SV":
                        dv.Area = Panasonic.SVarea;
                        break;
                    case "EV":
                        dv.Area = Panasonic.EVarea;
                        break;
                    case "IX":
                        dv.Area = Panasonic.IXarea;
                        break;
                    case "IY":
                        dv.Area = Panasonic.IYarea;
                        break;
                    case "WX":
                        dv.Area = Panasonic.WXarea;
                        break;
                    case "WY":
                        dv.Area = Panasonic.WYarea;
                        break;
                    case "WR":
                        dv.Area = Panasonic.WRarea;
                        break;
                }
            }
            else//Input is Boolean. If R10.4, in PLC it is R104. R10.A, in PLC it is...
            {
                int index = address.IndexOf('.');
                if (index > 0)// index = 3 
                {
                    string start = address.Substring(1, index - 1);
                    string bit = address.Substring(index + 1);
                    dv.Start = int.Parse(start);//10
                    dv.Bit = byte.Parse(bit, NumberStyles.HexNumber);//4
                }
                else //index = -1, user entered R104, considered as R104.0
                    dv.Start = int.Parse(address.Substring(1));
                switch (address.Substring(0, 1))
                {
                    case "X":
                        dv.Area = Panasonic.Xarea;
                        break;
                    case "Y":
                        dv.Area = Panasonic.Yarea;
                        break;
                    case "R":
                        dv.Area = Panasonic.Rarea;
                        break;
                    case "T":
                        dv.Area = Panasonic.Tarea;
                        break;
                    case "C":
                        dv.Area = Panasonic.Carea;
                        break;
                }
            }
            return dv;
        }
        #region Implements four commands, rest not implemented
        /// <summary>
        /// PressWord singleBitReadContactStatus From0-999
        /// If reading R100.4 and R101.5, create RCCCmd(100, 2, Panasonic.Rarea, out respBeginStr)
        /// ThenFromRead from16Get required bits from bit count
        /// </summary>
        /// <returns></returns>
        private string CreateRCCCmd(int start, ushort size, int areaType, out string respBeginStr)
        {
            string area = string.Empty;
            switch (areaType)
            {
                case Panasonic.Xarea:
                    area = "X";
                    break;
                case Panasonic.Yarea:
                    area = "Y";
                    break;
                case Panasonic.Rarea:
                    area = "R";
                    break;
                case Panasonic.Carea:
                    area = "C";
                    break;
            }
            respBeginStr = "<" + IntTo2Hex(_devId) + "$" + "RC" + area;
            string readCmd = "<" + IntTo2Hex(_devId) + "#" + Panasonic.RCCCmd + area + IntTo4Bcd(start) + IntTo4Bcd(start + size - 1);
            readCmd = readCmd + Utility.XorCheck(readCmd) + "\r";
            return readCmd;
        }
        /// <summary>
        /// Create write single contact state command
        /// </summary>
        /// <param name="start">StartAddress</param>
        /// <param name="bit">Bit index</param>
        /// <param name="areaType">ContactType:X,Y,R,C</param>
        /// <param name="value">Value to write</param>
        /// <param name="respBeginStr">Response start frame</param>
        private string CreateWCSCmd(int start, int bit, int areaType, bool value, out string respBeginStr)
        {
            string area = string.Empty;
            switch (areaType)
            {
                case Panasonic.Xarea:
                    area = "X";
                    break;
                case Panasonic.Yarea:
                    area = "Y";
                    break;
                case Panasonic.Rarea:
                    area = "R";
                    break;
                case Panasonic.Carea:
                    area = "C";
                    break;
            }
            string bcdStart = IntTo3Bcd(start);
            string hexBit = bit.ToString("X");
            string strData = area + bcdStart + hexBit + (value ? "1" : "0");
            respBeginStr = "<" + IntTo2Hex(_devId) + "$" + "WC";
            string readCmd = "<" + IntTo2Hex(_devId) + "#" + Panasonic.WCSCmd + strData;
            readCmd = readCmd + Utility.XorCheck(readCmd) + "\r";
            return readCmd;
        }
        /// <summary>
        /// Read multiple registers, only supports DT register
        /// </summary>
        /// <param name="start">StartAddress</param>
        /// <param name="size">Registercount</param>
        /// <param name="respBeginStr">Response start frame</param>
        /// <returns></returns>
        private string CreateRDCmd(int start, ushort size, out string respBeginStr)
        {
            respBeginStr = "<" + IntTo2Hex(_devId) + "$" + "RD";
            string readCmd = "<" + IntTo2Hex(_devId) + "#" + Panasonic.RDCmd + "D" + IntTo5Bcd(start) + IntTo5Bcd(start + size - 1);
            readCmd = readCmd + Utility.XorCheck(readCmd) + "\r";
            return readCmd;
        }
        /// <summary>
        /// Write continuous block of register area
        /// </summary>
        /// <param name="start">StartAddress</param>
        /// <param name="size">Registercount(Minimum is1)</param>
        /// <param name="values">Value to write</param>
        /// <param name="respBeginStr">Response start frame</param>
        /// <returns></returns>
        public string CreateWDCmd(int start, short[] values, out string respBeginStr)
        {
            string dataStr = string.Empty;
            int size = values.Length;
            for (int i = 0; i < size; i++)
            {
                UInt16 value = Utility.ReverseInt16(values[i]);
                dataStr = dataStr + IntTo4Hex(value);
            }
            respBeginStr = "<" + IntTo2Hex(_devId) + "$" + Panasonic.WDCmd;
            string readCmd = "<" + IntTo2Hex(_devId) + "#" + Panasonic.WDCmd + "D" + IntTo5Bcd(start) + IntTo5Bcd(start + size - 1) + dataStr;
            readCmd = readCmd + Utility.XorCheck(readCmd) + "\r";
            return readCmd;
        }
        #endregion
        /// <summary>
        /// Read multiple words Panasonic can only read16Bit read, not supported32bit, float and string
        /// If reading data register value, read 4 chars (16 bits)
        /// Read data such as3124H   Then real value should be2431H   Maximum value isFFFFH
        /// </summary>
        /// <param name="startAddress">Start address</param>
        /// <param name="size">count</param>
        /// <returns></returns>
        public byte[] ReadBytes(DeviceAddress startAddress, ushort size)
        {
            string respBeginStr;
            string cmd;
            try
            {
                if (!isBool(startAddress.Area))//Register read case 
                {
                    cmd = CreateRDCmd(startAddress.Start, size, out respBeginStr);
                }
                else //Contact read case
                {
                    cmd = CreateRCCCmd(startAddress.Start, size, startAddress.Area, out respBeginStr);
                }
                return WriteSyncData(respBeginStr, cmd);
            }
            catch (Exception e)
            {
                if (OnError != null)
                    OnError(this, new IOErrorEventArgs(e.Message));
                return null;
            }
        }
        private static readonly object syncLock = new Object();
        private byte[] WriteSyncData(string respBeginStr, string cmd)
        {
            byte[] writeData = Encoding.Default.GetBytes(cmd);
            string recv = string.Empty;
            lock (syncLock)//Add lock here to prevent reading before write is complete, the other one goes to write 
                           //But this causes deadlock. For example when reading in a loop, trigger write, must wait for read to complete before writing
            {
                _serialPort.Write(writeData, 0, writeData.Length);
                try
                {
                    recv = _serialPort.ReadLine().Trim();
                }
                catch (Exception)
                {
                    if (OnError != null)
                        OnError(this, new IOErrorEventArgs("ReadTimeout"));
                    return null;
                }
            }
            if (recv.Substring(3, 1) == "!")//Return value isErrorCode
            {
                string err = recv.Substring(4, 2);
                if (OnError != null)
                    OnError(this, new IOErrorEventArgs(daveStrerror(err)));
                return null;
            }
            string needXorStr = recv.Substring(0, recv.Length - 2);//Needs toxorChecksumString
            string recvCheck = recv.Substring(recv.Length - 2, 2);//Received XOR string
            string checkStr = Utility.XorCheck(needXorStr);
            if (checkStr != recvCheck)
            {
                if (OnError != null)
                    OnError(this, new IOErrorEventArgs("Checksum failed"));
                return null;
            }
            else
            {
                if (recv.Substring(4, 1) == "W")//If it isWriteCommand
                {
                    return new byte[0];
                }
                string dataStr = Utility.Pinchstring(recv, respBeginStr, checkStr);
                return Utility.HexToBytes(dataStr);
            }
        }
        string daveStrerror(string code)
        {
            switch (code)
            {
                case "20": return "Undefined";
                case "21": return "Remote unit cannot be identified correctly, or data error occurred.";
                case "22": return "Receive buffer for remote unit is full.";
                case "23": return "Remote unit number(01 To16)SettingsAndLocal unit duplicate.";
                case "24": return "Attempted to send data not conforming to transfer format, or a frame data overflow or data error.";
                case "25": return "Hardware stop operation.";
                case "26": return "Remote unit number settings exceeded range 01 to 63.";
                case "27": return "Receiver data frame overflow. Tried to send different frame lengths between different modules.";
                case "28": return "Remote unit does not exist. (Timeout)";
                case "29": return "Attempted to send or receive while in closed buffer area.";
                case "30": return "Continuously in transmission forbidden status.";
                case "40": return "In command data in Transmission errorError.";
                case "41": return "Sent command information does not conform to transfer format.";
                case "42": return "Sent an unsupported command to an unsupported destination station";
                case "43": return "While transfer request is pending,Sent other commands.";
                case "50": return "Set a link number that does not actually exist.";
                case "51": return "When issuing commands to other units,Transmission buffer for local unit is full..";
                case "52": return "Cannot transmit to other units";
                case "53": return "When command is received, currently processing another command.";
                case "60": return "Command contains unusable code, or code does not have area specification parameter (X, Y, D, etc.).";
                case "61": return "Contact number, area number, data code format (BCD, hex, etc.) overflow, underflow and area specification error.";
                case "62": return "Too many records in unrecorded status";
                case "63": return "When a command is issued, cannot process in run mode";
                case "65": return "Execute write operation to program area or system registers while in storage protection status.";
                case "66": return "Address (program address, absolute address, etc.) data encoding format (BCD, hex, etc.), overflow, underflow or specified range error";
                case "67": return "Data to read does not exist. (Read not found, write to comment register data.)";
                default: return "no message defined!";
            }
        }
        public ItemData<bool> ReadBit(DeviceAddress address)
        {
            throw new NotImplementedException();
        }
        public ItemData<byte> ReadByte(DeviceAddress address)
        {
            throw new NotImplementedException();
        }
        public ItemData<float> ReadFloat(DeviceAddress address)
        {
            throw new NotImplementedException();
        }
        public ItemData<short> ReadInt16(DeviceAddress address)
        {
            throw new NotImplementedException();
        }
        public ItemData<ushort> ReadUInt16(DeviceAddress address)
        {
            throw new NotImplementedException();
        }
        /// <summary>
        /// Read one 32-bit value. If value is 6300, treat as 0063H. High/low bits need to be reversed (16-bit record)
        /// </summary>
        /// <param name="address"></param>
        public ItemData<int> ReadInt32(DeviceAddress address)
        {
            throw new NotImplementedException();
        }
        public ItemData<uint> ReadUInt32(DeviceAddress address)
        {
            throw new NotImplementedException();
        }

        public ItemData<Storage>[] ReadMultiple(DeviceAddress[] addrsArr)
        {
            throw new NotImplementedException();
        }

        public ItemData<string> ReadString(DeviceAddress address, ushort size)
        {
            throw new NotImplementedException();
        }

        public ItemData<object> ReadValue(DeviceAddress address)
        {
            throw new NotImplementedException();
        }

        public bool RemoveGroup(IGroup group)
        {
            throw new NotImplementedException();
        }

        public int WriteBit(DeviceAddress address, bool bit)
        {
            string respBeginStr = string.Empty;
            string cmd = CreateWCSCmd(address.Start, address.Bit, address.Area, bit, out respBeginStr);
            WriteSyncData(respBeginStr, cmd);
            return 0;
        }

        public int WriteBits(DeviceAddress address, byte bits)
        {
            throw new NotImplementedException();
        }

        public int WriteBytes(DeviceAddress address, byte[] bit)
        {
            throw new NotImplementedException();
        }

        public int WriteFloat(DeviceAddress address, float value)
        {
            throw new NotImplementedException();
        }

        public int WriteInt16(DeviceAddress address, short value)
        {
            string respBeginStr = string.Empty;
            string cmd = CreateWDCmd(address.Start, new short[1] { value }, out respBeginStr);
            WriteSyncData(respBeginStr, cmd);
            return 0;
        }

        public int WriteUInt16(DeviceAddress address, ushort value)
        {
            return WriteInt16(address, (short)value);
        }

        public int WriteUInt32(DeviceAddress address, uint value)
        {
            throw new NotImplementedException();
        }

        public int WriteInt32(DeviceAddress address, int value)
        {
            throw new NotImplementedException();
        }

        public int WriteMultiple(DeviceAddress[] addrArr, object[] buffer)
        {
            throw new NotImplementedException();
        }

        public int WriteString(DeviceAddress address, string str)
        {
            throw new NotImplementedException();
        }

        public int WriteValue(DeviceAddress address, object value)
        {
            throw new NotImplementedException();
        }

        #region Inner class utility methods 
        /// <summary>
        /// Convert byte type to 2-digit hex string
        /// </summary>
        private static string IntTo2Hex(int num)
        {
            return num.ToString("X2").PadLeft(2, '0');//15 -> 0F
        }
        /// <summary>
        /// Convert byte type to 4-digit hex string
        /// </summary>
        private static string IntTo4Hex(int num)
        {
            return num.ToString("X2").PadLeft(4, '0');//15 -> 000F
        }
        /// <summary>
        /// Convert int type to 3-digit BCD string
        /// </summary>
        private string IntTo3Bcd(int num)
        {
            return num.ToString().PadLeft(3, '0');  //9->009
        }
        /// <summary>
        /// Convert int type to 4-digit BCD string
        /// </summary>
        private string IntTo4Bcd(int num)
        {
            return num.ToString().PadLeft(4, '0');  //9->0009
        }
        /// <summary>
        /// Convert int type to 5-digit BCD string
        /// </summary>
        private string IntTo5Bcd(int num)
        {
            return num.ToString().PadLeft(5, '0');  //9->00009
        }
        #endregion
    }

    public struct Panasonic
    {
        //Using Panasonic protocol Supports serial and Ethernet.
        /// <summary>
        ///1. Read single contact status 
        /// </summary>
        public const string RCSCmd = "RCS";
        /// <summary>
        /// 2. Write single contact state
        /// </summary>
        public const string WCSCmd = "WCS";
        /// <summary>
        ///3. Read multiple contact status
        /// </summary>
        public const string RCPCmd = "RCP";
        /// <summary>
        /// 4. Write multiple contact states
        /// </summary>
        public const string WCPCmd = "WCP";
        /// <summary>
        /// 5. PressWord singleBitReadContactStatus
        /// </summary>
        public const string RCCCmd = "RCC";
        /// <summary>
        /// 6. PressWord singleBitWriteContactStatus
        /// </summary>
        public const string WCCCmd = "WCC";
        /// <summary>
        /// 7.Read dataRegisterValue Index not supported
        /// </summary>
        public const string RDCmd = "RD";
        /// <summary>
        /// 8. Write data register value
        /// </summary>
        public const string WDCmd = "WD";

        public const byte Xarea = 0;//External input
        public const byte Yarea = 1;//External output
        public const byte Rarea = 2;//Internal relay
        public const byte Tarea = 3;//Timer
        public const byte Carea = 4;//Counter, not supported
        public const byte Larea = 5;//Link relay Not supported

        public const byte DTarea = 6;//DataRegister DT
        public const byte LDarea = 7;//Link register LD, not supported
        public const byte FLarea = 8;//FileRegister FL Not supported
        public const byte SVarea = 9;//Target value SV 
        public const byte EVarea = 10;//Processed value EV
        public const byte IXarea = 11;//IndexRegister IX
        public const byte IYarea = 12;//IndexRegister IY
        public const byte WXarea = 13;//Word singleBitExternal input WX
        public const byte WYarea = 14;//Word singleBitExternal output WY
        public const byte WRarea = 15;//Word singleBitInternal relay WR
        public const byte WLarea = 16;//Word singleBitLink relay WL Not supported

    }
}
