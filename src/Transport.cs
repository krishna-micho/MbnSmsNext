using System;
using System.Collections.Generic;
using System.Windows.Threading;

namespace MbnSmsNext
{
    /// <summary>
    /// Device / SMS transport. The demo provider simulates a modem so the UI can be
    /// exercised without hardware; a real provider is plugged in through <see cref="Provider"/>.
    /// </summary>
    public sealed class Transport
    {
        public static Transport Current { get; private set; }

        static Transport()
        {
            Current = new Transport();
        }

        public event EventHandler<DeviceInfo> DeviceChanged;
        public event EventHandler<IncomingSms> Incoming;

        private readonly DeviceInfo _device = new DeviceInfo();
        private DispatcherTimer _poll;

        public DeviceInfo Device { get { return _device; } }
        public ITransportProvider Provider { get; set; }

        private Transport()
        {
            _device.Manufacturer = "Microsoft";
            _device.Name = "Mobile Broadband";
            _device.OperatorName = "";
            _device.NetworkType = "";
            _device.Demo = true;
        }

        private WinSmsProvider _win;

        /// <summary>Modems/SIMs offered by the real transport, for the device page picker.</summary>
        public List<SmsDeviceChoice> SmsDevices
        {
            get { return _win == null ? new List<SmsDeviceChoice>() : _win.Devices; }
        }

        public string SmsDeviceId { get { return _win == null ? "" : _win.SelectedId; } }

        public bool SelectSmsDevice(string id)
        {
            if (_win == null) return false;
            bool ok = _win.Select(id);
            Store.Current.Settings.SmsDeviceId = id == null ? "" : id;
            Store.Current.SaveNow();
            if (ok) { Refresh(); }
            return ok;
        }

        public bool UsingRealModem { get { return _win != null; } }

        public void Start()
        {
            if (Provider == null)
            {
                _win = WinSmsProvider.TryStart();
                if (_win != null)
                {
                    _win.Arrived += OnWinArrived;
                    Provider = _win;
                string savedId = Store.Current.Settings.SmsDeviceId;
                if (!string.IsNullOrEmpty(savedId)) _win.Select(savedId);
                    Store.Current.Settings.DemoMode = false;
                }
            }
            Refresh();
            _poll = new DispatcherTimer { Interval = TimeSpan.FromSeconds(20) };
            _poll.Tick += delegate { Refresh(); };
            _poll.Start();
        }

        /// <summary>Messages already sitting in the modem store (best effort, may be empty).</summary>
        public System.Collections.Generic.List<IncomingSms> ReadHistory(int max)
        {
            WinSmsProvider w = _win;
            if (w == null) return new System.Collections.Generic.List<IncomingSms>();
            return w.ReadHistory(max);
        }

        public void Refresh()
        {
            ITransportProvider p = Provider;
            DeviceInfo info;
            if (p != null && p.TryGetDevice(out info) && info != null)
            {
                Copy(info);
            }
            else
            {
                bool demo = Store.Current.Settings.DemoMode;
                _device.Demo = true;
                _device.Connected = false;
                _device.Name = demo ? Loc.T("Device.DemoName") : Loc.T("Device.Unknown");
                _device.Manufacturer = demo ? "MbnSms Next" : "";
                _device.OperatorName = demo ? Loc.T("Device.DemoOperator") : "";
                _device.NetworkType = demo ? "LTE" : "";
                _device.Signal = demo ? 4 : 0;
                _device.Registration = demo ? "Home" : "";
                _device.Number = demo ? "10086" : "";
                _device.Imei = demo ? "860000000000001" : "";
                _device.Imsi = demo ? "460001234567890" : "";
                _device.Model = demo ? "Mobile Broadband" : "";
            }
            EventHandler<DeviceInfo> h = DeviceChanged;
            if (h != null) h(this, _device);
        }

        private void Copy(DeviceInfo src)
        {
            _device.Name = src.Name;
            _device.Manufacturer = src.Manufacturer;
            _device.OperatorName = src.OperatorName;
            _device.Number = src.Number;
            _device.Registration = src.Registration;
            _device.NetworkType = src.NetworkType;
            _device.Imei = src.Imei;
            _device.Imsi = src.Imsi;
            _device.Signal = src.Signal;
            _device.Available = src.Available;
            _device.Roaming = src.Roaming;
            _device.ProviderId = src.ProviderId;
            _device.Demo = false;
            _device.Connected = true;
        }

        /// <summary>Queues an outgoing message. The UI has already added it to the store.</summary>
        public void Send(string number, string body, SmsMessage message)
        {
            ITransportProvider p = Provider;
            if (p == null || !p.TrySend(number, body, message))
            {
                // demo provider: delivery receipts are simulated by the message view
                Log.Info("发送短信(演示): " + Log.Num(number) + " :: " + Log.Body(body));
            }
        }

        private void OnWinArrived(object sender, IncomingSms e)
        {
            EventHandler<IncomingSms> h = Incoming;
            if (h != null) h(this, e);
        }

        public void MarkRead(Thread t)
        {
            ITransportProvider p = Provider;
            if (p != null) p.TryMarkRead(t);
        }
    }

    public interface ITransportProvider
    {
        bool TryGetDevice(out DeviceInfo info);
        bool TrySend(string number, string body, SmsMessage message);
        bool TryMarkRead(Thread t);
    }
}
