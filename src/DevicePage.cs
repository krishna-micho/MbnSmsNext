using System;
using System.Windows;
using System.Windows.Controls;

namespace MbnSmsNext
{
    public sealed class DevicePage : IShellPage
    {
        private readonly Shell _shell;
        private readonly UserControl _root;
        private readonly TextBlock _title, _subtitle, _deviceName, _deviceSub, _signalText, _signalGlyph;
        private readonly TextBlock _infoTitle, _demoText, _ussdTitle, _ussdHint, _ussdResult;
        private readonly TextBlock _valManufacturer, _valModel, _valOperator, _valNumber, _valRegistration, _valNetwork, _valImei, _valImsi;
        private readonly Border _demoBanner, _ussdResultBox, _hero;
        private readonly TextBlock _refreshText, _ussdSendText, _heroGlyph;
        private readonly Button _refreshBtn, _ussdBtn;
        private readonly TextBox _ussdInput;
        private readonly TextBlock _smsDeviceTitle, _smsDeviceHint;
        private readonly TextBlock _lblManufacturer, _lblModel, _lblOperator, _lblNumber, _lblRegistration, _lblNetwork, _lblImei, _lblImsi;
        private readonly Border _smsDeviceCard;
        private readonly ComboBox _smsDeviceBox;
        private bool _fillingDevices;

        public DevicePage(Shell shell)
        {
            _shell = shell;
            _root = Ui.Load<UserControl>("ui/Device.xaml");
            _title = Ui.Name<TextBlock>(_root, "Title");
            _subtitle = Ui.Name<TextBlock>(_root, "Subtitle");
            _deviceName = Ui.Name<TextBlock>(_root, "DeviceName");
            _deviceSub = Ui.Name<TextBlock>(_root, "DeviceSub");
            _signalText = Ui.Name<TextBlock>(_root, "SignalText");
            _signalGlyph = Ui.Name<TextBlock>(_root, "SignalGlyph");
            _infoTitle = Ui.Name<TextBlock>(_root, "InfoTitle");
            _demoText = Ui.Name<TextBlock>(_root, "DemoText");
            _ussdTitle = Ui.Name<TextBlock>(_root, "UssdTitle");
            _ussdHint = Ui.Name<TextBlock>(_root, "UssdHint");
            _ussdResult = Ui.Name<TextBlock>(_root, "UssdResult");
            _valManufacturer = Ui.Name<TextBlock>(_root, "ValManufacturer");
            _valModel = Ui.Name<TextBlock>(_root, "ValModel");
            _valOperator = Ui.Name<TextBlock>(_root, "ValOperator");
            _valNumber = Ui.Name<TextBlock>(_root, "ValNumber");
            _valRegistration = Ui.Name<TextBlock>(_root, "ValRegistration");
            _valNetwork = Ui.Name<TextBlock>(_root, "ValNetwork");
            _valImei = Ui.Name<TextBlock>(_root, "ValImei");
            _valImsi = Ui.Name<TextBlock>(_root, "ValImsi");
            _demoBanner = Ui.Name<Border>(_root, "DemoBanner");
            _ussdResultBox = Ui.Name<Border>(_root, "UssdResultBox");
            _hero = Ui.Name<Border>(_root, "Hero");
            _heroGlyph = Ui.Name<TextBlock>(_root, "HeroGlyph");
            _refreshText = Ui.Name<TextBlock>(_root, "RefreshText");
            _ussdSendText = Ui.Name<TextBlock>(_root, "UssdSendText");
            _refreshBtn = Ui.Name<Button>(_root, "RefreshBtn");
            _ussdBtn = Ui.Name<Button>(_root, "UssdBtn");
            _ussdInput = Ui.Name<TextBox>(_root, "UssdInput");
            _smsDeviceTitle = Ui.Name<TextBlock>(_root, "SmsDeviceTitle");
            _smsDeviceHint = Ui.Name<TextBlock>(_root, "SmsDeviceHint");
            _lblManufacturer = Ui.Name<TextBlock>(_root, "LblManufacturer");
            _lblModel = Ui.Name<TextBlock>(_root, "LblModel");
            _lblOperator = Ui.Name<TextBlock>(_root, "LblOperator");
            _lblNumber = Ui.Name<TextBlock>(_root, "LblNumber");
            _lblRegistration = Ui.Name<TextBlock>(_root, "LblRegistration");
            _lblNetwork = Ui.Name<TextBlock>(_root, "LblNetwork");
            _lblImei = Ui.Name<TextBlock>(_root, "LblImei");
            _lblImsi = Ui.Name<TextBlock>(_root, "LblImsi");
            _smsDeviceCard = Ui.Name<Border>(_root, "SmsDeviceCard");
            _smsDeviceBox = Ui.Name<ComboBox>(_root, "SmsDeviceBox");
            _smsDeviceBox.SelectionChanged += delegate
            {
                if (_fillingDevices) return;
                SmsDeviceChoice choice = _smsDeviceBox.SelectedItem as SmsDeviceChoice;
                if (choice == null) return;
                Transport.Current.SelectSmsDevice(choice.Id);
                _shell.Toast(Loc.T("Device.SmsDevice"), choice.Label, DialogKind.Success);
            };

            _refreshBtn.Click += delegate { Refresh(); _shell.Toast(Loc.T("Device.Title"), Loc.T("Device.Refreshed"), DialogKind.Info); };
            _ussdBtn.Click += delegate { SendUssd(); };
            _ussdInput.KeyDown += delegate(object s, System.Windows.Input.KeyEventArgs e)
            {
                if (e.Key == System.Windows.Input.Key.Enter) { SendUssd(); e.Handled = true; }
            };

            ApplyTexts();
            Refresh();
        }

        private void FillDevices()
        {
            _fillingDevices = true;
            try
            {
                _smsDeviceBox.Items.Clear();
                System.Collections.Generic.List<SmsDeviceChoice> list = Transport.Current.SmsDevices;
                _smsDeviceCard.Visibility = list.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
                for (int i = 0; i < list.Count; i++) _smsDeviceBox.Items.Add(list[i]);
                string current = Transport.Current.SmsDeviceId;
                int index = 0;
                for (int i = 0; i < list.Count; i++)
                {
                    if (!string.IsNullOrEmpty(current) && list[i].Id == current) index = i;
                }
                if (list.Count > 0) _smsDeviceBox.SelectedIndex = index;
            }
            finally
            {
                _fillingDevices = false;
            }
        }

        public FrameworkElement View { get { return _root; } }
        public void OnShown() { Refresh(); }
        public void RefreshLanguage() { ApplyTexts(); Refresh(); }

        private void ApplyTexts()
        {
            _title.Text = Loc.T("Device.Title");
            _subtitle.Text = Loc.T("Device.Subtitle");
            _refreshText.Text = Loc.T("Device.Refresh");
            _infoTitle.Text = Loc.T("Device.Info");
            _demoText.Text = Loc.T("Device.DemoNotice");
            _ussdTitle.Text = Loc.T("Device.UssdTitle");
            _ussdHint.Text = Loc.T("Device.UssdHint");
            _ussdSendText.Text = Loc.T("Device.UssdSend");
            _smsDeviceTitle.Text = Loc.T("Device.SmsDevice");
            _smsDeviceHint.Text = Loc.T("Device.SmsDeviceHint");
            _lblManufacturer.Text = Loc.T("Device.Manufacturer");
            _lblModel.Text = Loc.T("Device.Model");
            _lblOperator.Text = Loc.T("Device.Operator");
            _lblNumber.Text = Loc.T("Device.Number");
            _lblRegistration.Text = Loc.T("Device.Registration");
            _lblNetwork.Text = Loc.T("Device.Network");
            _lblImei.Text = Loc.T("Device.Imei");
            _lblImsi.Text = Loc.T("Device.Imsi");
            _refreshBtn.ToolTip = Loc.T("Device.Refresh");
            Refresh();
        }

        public void Refresh()
        {
            Transport.Current.Refresh();
            FillDevices();
            DeviceInfo d = Transport.Current.Device;
            if (d == null)
            {
                _deviceName.Text = Loc.T("Device.NoDevice");
                _deviceSub.Text = Loc.T("Device.NoDeviceHint");
                _signalText.Text = Loc.T("Signal.None");
                _signalGlyph.Text = "\uE9F3";
                Ui.Foreground(_signalGlyph, "TextTertiaryBrush");
                _valManufacturer.Text = "—";
                _valModel.Text = "—";
                _valOperator.Text = "—";
                _valNumber.Text = "—";
                _valRegistration.Text = "—";
                _valNetwork.Text = "—";
                _valImei.Text = "—";
                _valImsi.Text = "—";
                return;
            }

            string manufacturer = string.IsNullOrEmpty(d.Manufacturer) ? Loc.T("Device.Unknown") : d.Manufacturer;
            _deviceName.Text = string.IsNullOrEmpty(d.Name) ? manufacturer : d.Name;
            string state = d.Demo ? Loc.T("Device.DemoMode")
                : d.Connected ? (string.IsNullOrEmpty(d.OperatorName) ? Loc.T("Device.Ready") : d.OperatorName)
                : Loc.T("Device.NoDevice");
            _deviceSub.Text = manufacturer + " · " + state;
            _heroGlyph.Text = d.Connected || d.Demo ? "\uE8EA" : "\uE9F3";

            int sig = d.Signal;
            _signalGlyph.Text = sig <= 0 ? "\uE9F3" : sig <= 1 ? "\uE874" : sig <= 3 ? "\uE874" : "\uE874";
            Ui.Foreground(_signalGlyph, sig <= 0 ? "TextTertiaryBrush" : sig <= 1 ? "WarningBrush" : "SuccessBrush");
            _signalText.Text = Loc.F(sig <= 0 ? "Signal.None" : sig <= 1 ? "Signal.Weak" : sig <= 3 ? "Signal.Ok" : "Signal.Good");

            _valManufacturer.Text = manufacturer;
            _valModel.Text = Nz(d.Model, d.Name);
            _valOperator.Text = Nz(d.OperatorName, Loc.T("Device.None"));
            _valNumber.Text = Nz(d.Number, Loc.T("Device.None"));
            _valRegistration.Text = RegText(d);
            _valNetwork.Text = Nz(d.NetworkType, Loc.T("Device.None"));
            _valImei.Text = Nz(d.Imei, Loc.T("Device.None"));
            _valImsi.Text = Nz(d.Imsi, Loc.T("Device.None"));

            _demoBanner.Visibility = (d.Demo ? Visibility.Visible : Visibility.Collapsed);
        }

        private string RegText(DeviceInfo d)
        {
            string r = d.Registration;
            if (string.IsNullOrEmpty(r)) return Loc.T("Device.None");
            if (r == "Home") return Loc.T("Device.Registration.Home") + (d.Roaming ? " · " + Loc.T("Device.Registration.Roaming") : "");
            if (r == "Roaming") return Loc.T("Device.Registration.Roaming");
            if (r == "Searching") return Loc.T("Device.Registration.Searching");
            if (r == "Denied") return Loc.T("Device.Registration.Denied");
            if (r == "None") return Loc.T("Device.Registration.None");
            return r;
        }

        private static string Nz(string v, string fallback)
        {
            return string.IsNullOrEmpty(v) ? fallback : v;
        }

        private void SendUssd()
        {
            string code = (_ussdInput.Text ?? "").Trim();
            if (code.Length == 0) return;
            _ussdResultBox.Visibility = Visibility.Visible;
            _ussdResult.Text = Loc.T("Device.UssdPending");
            string reply = DemoUssd(code);
            _ussdResult.Text = code + "\n" + reply;
            Log.Info("USSD " + code);
        }

        private string DemoUssd(string code)
        {
            if (code.IndexOf("*100", StringComparison.Ordinal) >= 0)
                return Loc.F("Device.UssdSample.Balance", "12.50", "8.2 GB");
            if (code.IndexOf("*101", StringComparison.Ordinal) >= 0)
                return Loc.F("Device.UssdSample.Data", "21.6 GB", "8.2 GB");
            if (code.IndexOf("*#06", StringComparison.Ordinal) >= 0)
            {
                DeviceInfo d = Transport.Current.Device;
                return d == null ? "IMEI: —" : "IMEI: " + Nz(d.Imei, "—");
            }
            return Loc.F("Device.UssdSample.Generic", code);
        }
    }
}
