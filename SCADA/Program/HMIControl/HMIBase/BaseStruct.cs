using System;
using System.Collections.Generic;
using System.Windows;

namespace HMIControl
{
    public struct ConnectInfo
    {
        public Rect DesignerRect;

        public Point Position;

        public ConnectOrientation Orient;

        public static readonly ConnectInfo Empty;

        static ConnectInfo()
        {
            Empty = new ConnectInfo();
        }

        public static bool operator ==(ConnectInfo info1, ConnectInfo info2)
        {
            return ((info1.DesignerRect == info2.DesignerRect) &&
                    (info1.Position == info2.Position) &&
                    (info1.Orient == info2.Orient));
        }

        public static bool operator !=(ConnectInfo info1, ConnectInfo info2)
        {
            return !(info1 == info2);
        }

        public static bool Equals(ConnectInfo info1, ConnectInfo info2)
        {
            return info1 == info2;
        }

        public override bool Equals(object obj)
        {
            if ((obj == null) || !(obj is ConnectInfo)) return false;
            return Equals(this, (ConnectInfo)obj);
        }

        public override int GetHashCode()
        {
            return this.DesignerRect.GetHashCode() ^ this.Position.GetHashCode() ^ this.Orient.GetHashCode();
        }
    }

    public enum ConnectOrientation
    {
        None,
        Left,
        Top,
        Right,
        Bottom
    }

    public interface ITagLink
    {
        string Node { get; }
    }

    public interface ITagReader : ITagLink
    {
        string TagReadText { get; set; }
        string[] GetActions();
        Action SetTagReader(string key, Delegate tagChanged);
        IList<ITagLink> Children { get; }
    }

    public interface ITagWindow : ITagLink
    {
        bool IsModel { get; set; }
        bool IsUnique { get; set; }
        string TagWindowText { get; set; }
    }

    public interface ITagWriter : ITagLink
    {
        bool IsPulse { get; set; }
        string TagWriteText { get; set; }
        bool SetTagWriter(IEnumerable<Delegate> tagWriter);
    }    

    public class TagActions
    {
        public const string RUN = "Running";
        public const string ALARM = "Alarm";
        public const string SP = "Theoretical value";
        public const string PV = "Actual value";
        public const string BYPASS = "Bypass";
        public const string RAWNAME = "Material name";
        public const string CAPTION = "Title";
        public const string TEXT = "Text";
        public const string ON = "Open";
        public const string OFF = "Close";
        public const string ONOFF = "Open/Close";
        public const string START = "Start";
        public const string STOP = "Stop";
        public const string DEVICENAME = "DeviceName";
        public const string ONALARM = "Cannot open to position";
        public const string OFFALARM = "Cannot close to position";
        public const string LEFTALARM = "Cannot reach left position";
        public const string RIGHTALARM = "Cannot reach right position";
        public const string WARN = "Reminder";
        public const string PRESS = "Press button";
        public const string HIGHLEVEL = "High level";
        public const string LOWLEVEL = "Low level";
        public const string SPEED = "Speed";
        public const string AMPS = "Current";
        public const string LEFT = "Left";
        public const string RIGHT = "Right";
        public const string MID = "Mid";
        public const string STATE = "StatusChange";
        public const string STATE1 = "Status1";
        public const string STATE2 = "Status2";
        public const string STATE3 = "Status3";
        public const string STATE4 = "Status4";
        public const string STATE5 = "Status5";
        public const string STATE6 = "Status6";
        public const string STATE7 = "Status7";
        public const string STATE8 = "Status8";
        public const string VISIBLE = "Visible";
        public const string ENABLE = "Enable";
        public const string DISABLE = "Failure";
    }

}
