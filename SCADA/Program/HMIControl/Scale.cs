using System;
using System.ComponentModel;
using System.Windows;

namespace HMIControl
{

    public class Scale : HMIControlBase
    {
        static Scale()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Scale), new FrameworkPropertyMetadata(typeof(Scale)));
        }

        public static readonly DependencyProperty DeviceConnectedProperty =
           DependencyProperty.Register("DeviceConnected", typeof(bool), typeof(Scale),
           new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));
        public static readonly DependencyProperty ValueProperty =
           DependencyProperty.Register("Value", typeof(float), typeof(Scale));
        public static readonly DependencyProperty TargetProperty =
            DependencyProperty.Register("Target", typeof(float), typeof(Scale));
        public static readonly DependencyProperty StatusProperty =
           DependencyProperty.Register("Status", typeof(short), typeof(Scale));

        #region HMI Properties
        [Category("HMI")]
        public bool DeviceConnected
        {
            set
            {
                SetValue(DeviceConnectedProperty, value);
            }
            get
            {
                return (bool)GetValue(DeviceConnectedProperty);
            }
        }

        [Category("HMI")]
        public float Value
        {
            set
            {
                SetValue(ValueProperty, value);
            }
            get
            {
                return (float)GetValue(ValueProperty);
            }
        }

        [Category("HMI")]
        public float Target
        {
            set
            {
                SetValue(TargetProperty, value);
            }
            get
            {
                return (float)GetValue(TargetProperty);
            }
        }

        [Category("HMI")]
        public short Status
        {
            set
            {
                SetValue(StatusProperty, value);
            }
            get
            {
                return (Int16)GetValue(StatusProperty);
            }
        }

        #endregion

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            Gate gate = Template.FindName("gate", this) as Gate;
            children = new ITagLink[] { gate };
        }

        public override LinkPosition[] GetLinkPositions()
        {
            return new LinkPosition[2]
                {  
                    new  LinkPosition(new Point(0.5,0),ConnectOrientation.Top),
                    new  LinkPosition(new Point(0.5,1),ConnectOrientation.Bottom),
                };
        }

        public override string[] GetActions()
        {
            return new string[] { "Status", "Instrument connection", TagActions.VISIBLE, TagActions.CAPTION, TagActions.DEVICENAME, TagActions.PV, "Target value", "Weight deviation", "Tare out of tolerance" };
        }

        public override Action SetTagReader(string key, Delegate tagChanged)
        {
            switch (key)
            {
                case "Status":
                    var _funcStatus = tagChanged as Func<int>;
                    if (_funcStatus != null)
                    {
                        return delegate { Status = (short)_funcStatus(); };
                    }
                    else return null;
                case "Instrument connection":
                    var _funcConnected = tagChanged as Func<bool>;
                    if (_funcConnected != null)
                    {
                        return delegate { DeviceConnected = _funcConnected(); };
                    }
                    else return null;
                case TagActions.PV:
                    var _funcPV = tagChanged as Func<float>;
                    if (_funcPV != null)
                    {
                        return delegate { Value = _funcPV(); };
                    }
                    else return null;
                case "Target value":
                    var _funcTarget = tagChanged as Func<float>;
                    if (_funcTarget != null)
                    {
                        return delegate { Target = _funcTarget(); };
                    }
                    else return null;
                case "Weight deviation":
                    var _funcWeighOverDiff = tagChanged as Func<bool>;
                    if (_funcWeighOverDiff != null)
                    {
                        return delegate
                        {
                            VisualStateManager.GoToState(this, (bool)_funcWeighOverDiff() ? "WeighOverYes" : "WeighOverNo", true);
                        };
                    }
                    else return null;
                case "Tare out of tolerance":
                    var _funcInitWeighOverDiff = tagChanged as Func<bool>;
                    if (_funcInitWeighOverDiff != null)
                    {
                        return delegate
                        {
                            VisualStateManager.GoToState(this, (bool)_funcInitWeighOverDiff() ? "InitWeighOverYes" : "InitWeighOverNo", true);
                        };
                    }
                    else return null;
            }
            return base.SetTagReader(key, tagChanged);
        }
    }
    public class Check : Scale
    {
        static Check()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Check), new FrameworkPropertyMetadata(typeof(Check)));
        }
    }
}
