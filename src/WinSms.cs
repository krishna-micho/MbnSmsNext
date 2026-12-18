using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using System.Windows;

#if WINRT_SMS
using Windows.Devices.Enumeration;
using Windows.Devices.Sms;
#endif

namespace MbnSmsNext
{
    /// <summary>One selectable SMS endpoint (a modem / SIM) with a display label for the picker.</summary>
    public sealed class SmsDeviceChoice
    {
        public string Id;
        public string Number;
        public string Label;

        public override string ToString() { return Label == null ? "" : Label; }
    }

    /// <summary>Arguments for a message that just landed on the modem.</summary>
    public sealed class IncomingSms : EventArgs
    {
        public string From = "";
        public string To = "";
        public string Body = "";
        public DateTime Time = DateTime.Now;
        public int PartRef = -1;
        public int PartTotal = 1;
        public int PartIndex = 0;

        /// <summary>Stable id inside the modem message store (WinRT ISmsMessage.Id); 0 when unknown.</summary>
        public uint ModuleId;

        /// <summary>False when the modem gave no timestamp (we substituted "now"), so time must not key dedupe.</summary>
        public bool TimeKnown = true;
    }

#if WINRT_SMS
    /// <summary>
    /// Turns a stored <see cref="ISmsMessage"/> into our plain model. WinRT surfaces three shapes:
    /// the legacy <c>SmsTextMessage</c> class, the newer <c>SmsTextMessage2</c> (what most MBN
    /// modems return today) and a raw <c>ISmsBinaryMessage</c> holding an undecoded TPDU.
    /// </summary>
    internal static class SmsMessageReader
    {
        public static IncomingSms Convert(ISmsMessage raw)
        {
            if (raw == null) return null;
            IncomingSms item = new IncomingSms();
            try
            {
                SmsTextMessage legacy = raw as SmsTextMessage;
                if (legacy != null)
                {
                    item.From = Nz(legacy.From);
                    item.To = Nz(legacy.To);
                    item.Body = Nz(legacy.Body);
                    item.Time = legacy.Timestamp.LocalDateTime;
                    return item;
                }

                ISmsTextMessage text = raw as ISmsTextMessage;
                if (text != null && !(raw is ISmsBinaryMessage))
                {
                    item.From = Nz(text.From);
                    item.To = SafeTo(text);
                    item.Body = Nz(text.Body);
                    item.Time = text.Timestamp.LocalDateTime;
                    return item;
                }

                // SmsTextMessage2 is not an ISmsTextMessage, so it needs its own branch.
                item.ModuleId = SafeId(raw);
                string typeName = raw.GetType().FullName;
                if (typeName != null && typeName.IndexOf("SmsTextMessage2", StringComparison.Ordinal) >= 0)
                {
                    object from = Prop(raw, "From");
                    object to = Prop(raw, "To");
                    object body = Prop(raw, "Body");
                    object ts = Prop(raw, "Timestamp");
                    item.From = Nz(from as string);
                    item.To = Nz(to as string);
                    item.Body = Nz(body as string);
                    item.TimeKnown = ts != null;
                    item.Time = ToLocal(ts);
                    return item;
                }

                ISmsBinaryMessage bin = raw as ISmsBinaryMessage;
                if (bin != null)
                {
                    byte[] data = BinaryData(bin);
                    if (data != null && data.Length > 0)
                    {
                        SmsPdu.Decoded pdu = SmsPdu.Decode(BitConverter.ToString(data).Replace("-", ""));
                        if (pdu.Ok && !string.IsNullOrEmpty(pdu.Body))
                        {
                            item.From = Nz(pdu.From);
                            item.To = Nz(pdu.To);
                            item.Body = pdu.Body;
                            item.TimeKnown = pdu.Time != DateTime.MinValue;
                            item.Time = pdu.Time == DateTime.MinValue ? DateTime.Now : pdu.Time;
                            item.PartRef = pdu.PartRef;
                            item.PartTotal = pdu.PartTotal < 1 ? 1 : pdu.PartTotal;
                            item.PartIndex = pdu.PartIndex;
                            return item;
                        }
                        Log.Warn("PDU 解码失败(" + typeName + ", " + data.Length + " 字节): " + pdu.Error + " hex=" + BitConverter.ToString(data).Replace("-", ""));
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warn("解析存储短信失败(" + (raw == null ? "null" : raw.GetType().FullName) + "): " + ex.GetType().Name + " " + ex.Message);
            }
            return null;
        }

        /// <summary>One-line description used by the --smsdump diagnostic switch.</summary>
        public static string Describe(ISmsMessage raw)
        {
            if (raw == null) return "<null>";
            StringBuilder sb = new StringBuilder();
            sb.Append(raw.GetType().Name);
            try
            {
                object fmt = Prop(raw, "Format");
                if (fmt != null) sb.Append(" format=").Append(fmt);
                object mt = Prop(raw, "MessageType");
                if (mt != null) sb.Append(" type=").Append(mt);
                object st = Prop(raw, "Status");
                if (st != null) sb.Append(" status=").Append(st);
                object from = Prop(raw, "From");
                object to = Prop(raw, "To");
                object body = Prop(raw, "Body");
                object ts = Prop(raw, "Timestamp");
                if (from != null) sb.Append(" from=").Append(Log.Num(from.ToString()));
                if (to != null) sb.Append(" to=").Append(Log.Num(to.ToString()));
                if (ts != null) sb.Append(" ts=").Append(ts);
                if (body != null) sb.Append(" bodyLen=").Append((body.ToString() ?? "").Length);

                ISmsBinaryMessage bin = raw as ISmsBinaryMessage;
                if (bin != null)
                {
                    byte[] data = BinaryData(bin);
                    sb.Append(" bytes=").Append(data == null ? 0 : data.Length);
                    if (data != null && data.Length > 0)
                    {
                        sb.Append(" hex=").Append(BitConverter.ToString(data, 0, Math.Min(data.Length, 48)).Replace("-", ""));
                        SmsPdu.Decoded pdu = SmsPdu.Decode(BitConverter.ToString(data).Replace("-", ""));
                        sb.Append(" pduOk=").Append(pdu.Ok)
                          .Append(" err=").Append(pdu.Error)
                          .Append(" pduFrom=").Append(Log.Num(pdu.From))
                          .Append(" pduBody=").Append(Log.Body(pdu.Body));
                    }
                }
            }
            catch (Exception ex) { sb.Append(" <").Append(ex.GetType().Name).Append('>'); }
            return sb.ToString();
        }

        private static object Prop(object o, string name)
        {
            try
            {
                System.Reflection.PropertyInfo pi = o.GetType().GetProperty(name);
                return pi == null ? null : pi.GetValue(o, null);
            }
            catch { return null; }
        }

        private static DateTime ToLocal(object value)
        {
            if (value == null) return DateTime.Now;
            if (value is DateTimeOffset) return ((DateTimeOffset)value).LocalDateTime;
            if (value is DateTime) return (DateTime)value;
            return DateTime.Now;
        }

        private static byte[] BinaryData(ISmsBinaryMessage bin)
        {
            try
            {
                System.Reflection.MethodInfo mi = bin.GetType().GetMethod("GetData", Type.EmptyTypes);
                if (mi == null) return null;
                object r = mi.Invoke(bin, null);
                if (r is byte[]) return (byte[])r;
                if (r == null) return null;
                // IBuffer fallback
                System.Reflection.PropertyInfo len = r.GetType().GetProperty("Length");
                System.Reflection.MethodInfo toArray = typeof(System.Runtime.InteropServices.WindowsRuntime.WindowsRuntimeBufferExtensions).GetMethod("ToArray");
                if (len != null && toArray != null)
                {
                    return (byte[])toArray.MakeGenericMethod(typeof(byte)).Invoke(null, new object[] { r });
                }
            }
            catch (Exception ex) { Log.Warn("读取二进制短信失败: " + ex.Message); }
            return null;
        }

        private static uint SafeId(object raw)
        {
            try
            {
                System.Reflection.PropertyInfo pi = raw.GetType().GetProperty("Id");
                if (pi == null) return 0;
                object v = pi.GetValue(raw, null);
                if (v == null) return 0;
                return System.Convert.ToUInt32(v);
            }
            catch { return 0; }
        }

        private static string Nz(string s) { return s == null ? "" : s; }

        private static string SafeTo(ISmsTextMessage text)
        {
            try { return text.To == null ? "" : text.To; }
            catch { return ""; }
        }
    }
#endif

#if WINRT_SMS
    /// <summary>
    /// Real transport built on Windows.Devices.Sms: SmsDevice2 for sending, SmsDevice for the
    /// inbound event. Both work from an unpackaged desktop app on Windows 10/11 with an MBN modem.
    /// </summary>
    public sealed class WinSmsProvider : ITransportProvider
    {
        public event EventHandler<IncomingSms> Arrived;

        private readonly List<SmsDevice> _listeners = new List<SmsDevice>();
        private SmsDevice2 _sender;
        private string _number = "";
        private string _operator = "";
        private string _registration = "";
        private string _imei = "";
        private string _imsi = "";
        private string _model = "";
        private string _maker = "";
        private int _signal;
        private bool _ready;

        public bool Ready { get { return _ready; } }

        private readonly System.Collections.Generic.Dictionary<string, PendingParts> _partial = new System.Collections.Generic.Dictionary<string, PendingParts>();
        private readonly List<SmsDeviceChoice> _choices = new List<SmsDeviceChoice>();
        private string _selectedId = "";

        /// <summary>Every SMS device this machine exposes, for the picker in the device page.</summary>
        public List<SmsDeviceChoice> Devices { get { return _choices; } }

        public string SelectedId { get { return _selectedId; } }

        /// <summary>Re-attaches the listeners to one device; an empty id means "all of them".</summary>
        public bool Select(string id)
        {
            _selectedId = id == null ? "" : id;
            for (int i = 0; i < _listeners.Count; i++)
            {
                try { _listeners[i].SmsMessageReceived -= OnSmsReceived; } catch { }
            }
            _listeners.Clear();
            _ready = false;
            for (int i = 0; i < _choices.Count; i++)
            {
                SmsDeviceChoice choice = _choices[i];
                if (_selectedId.Length > 0 && choice.Id != _selectedId) continue;
                try
                {
                    SmsDevice dev = SmsDevice.FromIdAsync(choice.Id).AsTask().Result;
                    if (dev == null) continue;
                    dev.SmsMessageReceived += OnSmsReceived;
                    _listeners.Add(dev);
                    if (!string.IsNullOrEmpty(dev.AccountPhoneNumber)) _number = dev.AccountPhoneNumber;
                    if (dev.DeviceStatus == SmsDeviceStatus.Ready) _ready = true;
                }
                catch (Exception ex)
                {
                    Log.Warn("切换短信设备失败 " + choice.Id + ": " + ex.Message);
                }
            }
            Log.Info("短信设备已切换: " + (_selectedId.Length == 0 ? "全部" : Log.Num(_selectedId)) + " 监听=" + _listeners.Count);
            return _listeners.Count > 0;
        }

        /// <summary>Creates a provider when the machine exposes a usable SMS device.</summary>
        public static WinSmsProvider TryStart()
        {
            WinSmsProvider p = new WinSmsProvider();
            try
            {
                if (p.Open()) return p;
            }
            catch (Exception ex)
            {
                Log.Warn("WinRT 短信不可用: " + ex.Message);
            }
            p.Close();
            return null;
        }

        private bool Open()
        {
            string selector = SmsDevice.GetDeviceSelector();
            _choices.Clear();
            IReadOnlyList<DeviceInformation> all = DeviceInformation.FindAllAsync(selector).AsTask().Result;
            Log.Info("枚举短信设备: " + all.Count);
            for (int i = 0; i < all.Count; i++)
            {
                DeviceInformation di = all[i];
                try
                {
                    SmsDevice dev = SmsDevice.FromIdAsync(di.Id).AsTask().Result;
                    if (dev == null) continue;
                    SmsDeviceChoice choice = new SmsDeviceChoice();
                    choice.Id = di.Id;
                    choice.Number = dev.AccountPhoneNumber == null ? "" : dev.AccountPhoneNumber;
                    string name = di.Name == null ? "" : di.Name;
                    if (name.StartsWith("Windows.", StringComparison.Ordinal) || name.Length == 0)
                        name = Loc.T("Device.SmsDevice") + " " + (i + 1);
                    choice.Label = string.IsNullOrEmpty(choice.Number) ? name : choice.Number + " · " + name;
                    Log.Info("短信设备[" + i + "] " + Log.Num(choice.Number));
                    _choices.Add(choice);
                    dev.SmsMessageReceived += OnSmsReceived;
                    _listeners.Add(dev);
                    if (string.IsNullOrEmpty(_model)) _model = Property(di, "System.Devices.ModelName");
                    if (string.IsNullOrEmpty(_number) && !string.IsNullOrEmpty(dev.AccountPhoneNumber))
                        _number = dev.AccountPhoneNumber;
                    if (dev.DeviceStatus == SmsDeviceStatus.Ready) _ready = true;
                }
                catch (Exception ex)
                {
                    Log.Warn("打开短信设备失败 " + di.Id + ": " + ex.Message);
                }
            }

            try
            {
                _sender = SmsDevice2.GetDefault();
                if (_sender != null)
                {
                    if (!string.IsNullOrEmpty(_sender.AccountPhoneNumber)) _number = _sender.AccountPhoneNumber;
                    _ready = true;
                }
            }
            catch (Exception ex)
            {
                Log.Warn("SmsDevice2 不可用: " + ex.Message);
            }

            ReadMbn();
            Log.Info("WinRT 短信通道已就绪: 设备=" + _listeners.Count + " 号码=" + Log.Num(_number));
            return _listeners.Count > 0 || _sender != null;
        }

        /// <summary>Diagnostic: print what Windows actually returns for stored messages.</summary>
        public string DumpStore(int max)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < _listeners.Count; i++)
            {
                SmsDevice dev = _listeners[i];
                if (dev == null) continue;
                try
                {
                    SmsDeviceMessageStore store = dev.MessageStore;
                    if (store == null) { sb.AppendLine("store=null"); continue; }
                    IReadOnlyList<ISmsMessage> msgs = store.GetMessagesAsync(SmsMessageFilter.All).AsTask().Result;
                    sb.AppendLine("count=" + (msgs == null ? 0 : msgs.Count));
                    if (msgs == null) continue;
                    for (int k = 0; k < msgs.Count && k < max; k++)
                    {
                        sb.AppendLine("[" + k + "] " + SmsMessageReader.Describe(msgs[k]));
                    }
                    break;
                }
                catch (Exception ex) { sb.AppendLine("read failed: " + ex.Message); }
            }
            Log.Info("SMSDUMP\n" + sb.ToString());
            return sb.ToString();
        }
        /// <summary>Reads operator / registration / signal / ids from the MBN interface (best effort).</summary>
        private void ReadMbn()
        {
            try
            {
                string text = Run("netsh", "mbn show interfaces");
                if (text.Length == 0) return;
                string[] lines = text.Replace("\r", "").Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    string v = Value(line);
                    if (Match(line, "Provider Name", "提供商名称", "提供程序名称")) _operator = v;
                    else if (Match(line, "Registration Mode", "注册模式")) _registration = TranslateRegistration(v);
                    else if (Match(line, "Signal", "信号")) _signal = ParseSignal(v);            else if (Match(line, "Device Id", "设备 ID")) _imei = v;
            else if (Match(line, "Manufacturer", "制造商")) _maker = v;
            else if (Match(line, "Model", "型号")) _model = v;
else if (Match(line, "Roaming", "漫游"))
                    {
                                                bool notRoaming = v.IndexOf("Not", StringComparison.OrdinalIgnoreCase) >= 0
                            || v.IndexOf("\u975E", StringComparison.Ordinal) >= 0
                            || v.IndexOf("\u5426", StringComparison.Ordinal) >= 0
                            || v.StartsWith("\u4E0D", StringComparison.Ordinal);
                        _registration = notRoaming ? "Home" : "Roaming";

                    }
                    else if (Match(line, "Subscriber Id", "订户 ID")) _imsi = v;
                }
                Log.Info("MBN parsed: op=" + _operator + " reg=" + _registration + " sig=" + _signal + " imei=" + Log.Num(_imei));
            }
            catch (Exception ex)
            {
                Log.Warn("读取 MBN 状态失败: " + ex.Message);
            }
        }

        private static bool Match(string line, params string[] labels)
        {
            for (int i = 0; i < labels.Length; i++)
            {
                if (line.StartsWith(labels[i], StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private static string TranslateRegistration(string raw)
        {
            if (raw.IndexOf("Home", StringComparison.OrdinalIgnoreCase) >= 0) return "Home";
            if (raw.IndexOf("Roaming", StringComparison.OrdinalIgnoreCase) >= 0) return "Roaming";
            if (raw.IndexOf("Searching", StringComparison.OrdinalIgnoreCase) >= 0) return "Searching";
            if (raw.IndexOf("Denied", StringComparison.OrdinalIgnoreCase) >= 0) return "Denied";
            if (raw.Length > 0) return "Home";
            return "";
        }

        private static string Property(DeviceInformation di, string key)
        {
            try
            {
                if (di.Properties != null && di.Properties.ContainsKey(key))
                {
                    object v = di.Properties[key];
                    return v == null ? "" : v.ToString();
                }
            }
            catch { }
            return "";
        }

        private static string Value(string line)
        {
            int i = line.IndexOf(':');
            return i < 0 ? "" : line.Substring(i + 1).Trim();
        }

        private static int ParseSignal(string raw)
        {
            int pct = raw.IndexOf('%');
            int n;
            if (pct > 0 && int.TryParse(raw.Substring(0, pct).Trim(), out n))
            {
                if (n >= 65) return 4;
                if (n >= 45) return 3;
                if (n >= 25) return 2;
                if (n > 0) return 1;
                return 0;
            }
            return 3;
        }

        private static string Run(string exe, string args)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(exe, args);
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.CreateNoWindow = true;
                try { psi.StandardOutputEncoding = Encoding.GetEncoding(936); } catch { psi.StandardOutputEncoding = Encoding.UTF8; }
                using (Process p = Process.Start(psi))
                {
                    string o = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(3000);
                    return o ?? "";
                }
            }
            catch
            {
                return "";
            }
        }

        private string JoinPart(string peer, string refId, int index, int count, string body)
        {
            string key = peer + "|" + refId + "|" + count;
            PendingParts pending;
            if (!_partial.TryGetValue(key, out pending))
            {
                pending = new PendingParts();
                pending.Parts = new System.Collections.Generic.List<string>();
                pending.Expected = count;
                _partial[key] = pending;
            }
            if (index >= 0 && index < pending.Expected && pending.Parts.Count == index)
            {
                pending.Parts.Add(body);
            }
            else if (index >= 0 && index < pending.Expected && pending.Parts.Count < index)
            {
                while (pending.Parts.Count < index) pending.Parts.Add("");
                pending.Parts.Add(body);
            }
            else
            {
                pending.Parts.Add(body);
            }
            if (pending.Parts.Count < pending.Expected) return null;
            _partial.Remove(key);
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < pending.Parts.Count; i++) sb.Append(pending.Parts[i]);
            return sb.ToString();
        }
        private static int RefInt(object target, string name)
        {
            try
            {
                if (target == null) return 0;
                System.Reflection.PropertyInfo pi = target.GetType().GetProperty(name);
                if (pi == null) return 0;
                object v = pi.GetValue(target, null);
                return v == null ? 0 : System.Convert.ToInt32(v);
            }
            catch { return 0; }
        }

        private static string RefString(object target, string name)
        {
            try
            {
                if (target == null) return "";
                System.Reflection.PropertyInfo pi = target.GetType().GetProperty(name);
                if (pi == null) return "";
                object v = pi.GetValue(target, null);
                return v == null ? "" : v.ToString();
            }
            catch { return ""; }
        }
        private sealed class PendingParts
        {
            public System.Collections.Generic.List<string> Parts;
            public int Expected;
        }
        private void OnSmsReceived(SmsDevice sender, SmsMessageReceivedEventArgs e)
        {
            string from = "";
            string body = "";
            try
            {
                ISmsTextMessage text = e.TextMessage;
                if (text != null)
                {
                    from = text.From;
                    body = text.Body;
                }
            }
            catch (Exception ex)
            {
                Log.Warn("解析收到的短信失败: " + ex.Message);
            }
            if (body == null) body = "";
            Log.Info("收到短信 " + Log.Num(from) + " :: " + Log.Body(body));

            string peer = from == null ? "" : from;
            int partCount = RefInt(e.TextMessage, "PartCount");
            int partIndex = RefInt(e.TextMessage, "PartIndex");
            string refId = RefString(e.TextMessage, "PartReferenceId");
            if (partCount > 1)
            {
                Log.Info("分段短信 " + (partIndex + 1) + "/" + partCount + " ref=" + refId + " :: " + Log.Body(body));
                string merged = JoinPart(peer, refId, partIndex, partCount, body);
                if (merged == null) return;
                body = merged;
            }

            IncomingSms info = new IncomingSms();
            info.From = peer;
            info.Body = body;
            info.Time = DateTime.Now;
            EventHandler<IncomingSms> h = Arrived;
            if (h != null) h(this, info);
        }

        public bool TryGetDevice(out DeviceInfo info)
        {
            info = null;
            if (!_ready) return false;
            DeviceInfo d = new DeviceInfo();
            d.Name = string.IsNullOrEmpty(_number) ? "Mobile Broadband" : _number;
            d.Manufacturer = string.IsNullOrEmpty(_maker) ? "Microsoft" : _maker;
            d.Model = string.IsNullOrEmpty(_model) ? "Mobile Broadband" : _model;
            d.OperatorName = _operator;
            d.Number = _number;
            d.Registration = _registration;
            d.NetworkType = _ready ? "LTE" : "";
            d.Signal = _signal;
            d.Imei = _imei;
            d.Imsi = _imsi;
            d.Available = _ready;
            d.Connected = true;
            d.Demo = false;
            info = d;
            return true;
        }

        /// <summary>
        /// Pulls messages the modem already stored. The WinRT store rejects reads on some
        /// firmware builds, so every failure is swallowed and reported in the log.
        /// </summary>
        public List<IncomingSms> ReadHistory(int max)
        {
            List<IncomingSms> list = new List<IncomingSms>();
            for (int i = 0; i < _listeners.Count; i++)
            {
                SmsDevice dev = _listeners[i];
                if (dev == null) continue;
                try
                {
                    SmsDeviceMessageStore store = dev.MessageStore;
                    if (store == null) continue;
                    IReadOnlyList<ISmsMessage> msgs = store.GetMessagesAsync(SmsMessageFilter.All).AsTask().Result;
                    if (msgs == null) continue;
                    for (int k = 0; k < msgs.Count; k++)
                    {
                        IncomingSms item = Convert(msgs[k]);
                        if (item != null) list.Add(item);
                    }
                    Log.Info("读取模组短信存储: " + msgs.Count + " 条");
                    break;
                }
                catch (Exception ex)
                {
                    Log.Warn("读取模组短信存储失败: " + Inner(ex));
                }
            }
            return list;
        }

        private static IncomingSms Convert(ISmsMessage raw)
        {
            return SmsMessageReader.Convert(raw);
        }

        private static string SafeTo(ISmsTextMessage text)
        {
            try { return text.To == null ? "" : text.To; }
            catch { return ""; }
        }

        private static string Inner(Exception ex)
        {
            Exception e = ex;
            while (e.InnerException != null) e = e.InnerException;
            return e.GetType().Name + " 0x" + e.HResult.ToString("X8") + " " + e.Message;
        }

        /// <summary>
        /// Sends through SmsDevice2. The whole body goes out in one PDU (the modem handles the
        /// concatenation itself); when the modem refuses the payload it is retried part by part.
        /// Every transition lands on the message object so the bubble shows the real state.
        /// </summary>
        public bool TrySend(string number, string body, SmsMessage message)
        {
            if (Store.Normalize(number).Length < 5)
            {
                if (message != null) { message.Status = "failed"; message.LastError = Loc.T("Msg.Error.BadNumber"); }
                Log.Warn("号码不合法，未发送: " + number);
                return false;
            }
            SmsDevice2 sender = _sender;
            if (sender == null)
            {
                if (message != null) ApplyStatus(message, "failed", Loc.T("Msg.Error.NoDevice"));
                return false;
            }

            if (message != null)
            {
                message.MarkSending();
                Store.Current.UpdateMessage(message);
            }

            ThreadPool.QueueUserWorkItem(delegate(object state)
            {
                string error = null;
                bool ok = false;
                try
                {
                    ok = SendOne(sender, number, body, out error);
                    if (!ok && SmsPacker.Parts(body) > 1)
                    {
                        Log.Info("整条发送失败，改为分段发送: " + Log.Num(number));
                        ok = SendParts(sender, number, body, out error);
                    }
                }
                catch (Exception ex)
                {
                    error = Describe(ex);
                }
                Log.Info("发送短信 " + Log.Num(number) + " 成功=" + ok + (string.IsNullOrEmpty(error) ? "" : " 错误=" + error));
                if (message != null) ApplyStatus(message, ok ? "sent" : "failed", ok ? "" : (error ?? Loc.T("Msg.Status.failed")));
            });
            return true;
        }

        private static bool SendOne(SmsDevice2 sender, string number, string body, out string error)
        {
            error = null;
            try
            {
                SmsTextMessage2 msg = new SmsTextMessage2();
                msg.To = number;
                msg.Body = body;
                Task<SmsSendMessageResult> task = sender.SendMessageAndGetResultAsync(msg).AsTask();
                if (!task.Wait(SendTimeoutMs))
                {
                    error = Loc.T("Msg.Error.Timeout");
                    return false;
                }
                SmsSendMessageResult result = task.Result;
                if (result != null && result.IsSuccessful) return true;
                error = Describe(result);
                return false;
            }
            catch (Exception ex)
            {
                error = Describe(ex);
                return false;
            }
        }

        private bool SendParts(SmsDevice2 sender, string number, string body, out string error)
        {
            error = null;
            string[] parts = SmsPacker.Split(body);
            for (int i = 0; i < parts.Length; i++)
            {
                string partError;
                if (!SendOne(sender, number, parts[i], out partError))
                {
                    error = "[" + (i + 1) + "/" + parts.Length + "] " + partError;
                    return false;
                }
                Log.Info("分段 " + (i + 1) + "/" + parts.Length + " 已发出: " + Log.Num(number));
            }
            return true;
        }

        private const int SendTimeoutMs = 45000;

        private static string Describe(SmsSendMessageResult result)
        {
            if (result == null) return Loc.T("Msg.Status.failed");
            try
            {
                System.Reflection.PropertyInfo code = result.GetType().GetProperty("SmsModemErrorCode");
                if (code != null) return "SmsModemErrorCode=" + code.GetValue(result, null);
            }
            catch { }
            return Loc.T("Msg.Status.failed");
        }

        private static string Describe(Exception ex)
        {
            Exception e = ex;
            while (e.InnerException != null) e = e.InnerException;
            return e.GetType().Name + " 0x" + e.HResult.ToString("X8") + " " + e.Message;
        }

        private static void ApplyStatus(SmsMessage message, string status, string error)
        {
            DispatcherSafe(delegate
            {
                message.Status = status;
                message.LastError = error;
                Store.Current.UpdateMessage(message);
            });
        }
        private static void Finish(SmsMessage message, bool ok)
        {
            if (message == null) return;
            Action apply = delegate
            {
                message.Status = ok ? "sent" : "failed";
            };
            DispatcherSafe(apply);
        }

        private static void DispatcherSafe(Action action)
        {
            try
            {
                Application app = Application.Current;
                if (app == null || app.Dispatcher == null) { action(); return; }
                app.Dispatcher.BeginInvoke(action);
            }
            catch
            {
                try { action(); } catch { }
            }
        }

        public bool TryMarkRead(Thread t)
        {
            // The WinRT store on this platform refuses reads, so read state stays local.
            return false;
        }

        public void Close()
        {
            for (int i = 0; i < _listeners.Count; i++)
            {
                try { _listeners[i].SmsMessageReceived -= OnSmsReceived; } catch { }
            }
            _listeners.Clear();
            _sender = null;
            _ready = false;
        }
    }
#else
    /// <summary>Placeholder used when the WinRT SMS metadata was not available at build time.</summary>
    public sealed class WinSmsProvider : ITransportProvider
    {
        public event EventHandler<IncomingSms> Arrived;

        public static WinSmsProvider TryStart()
        {
            return null;
        }

        public bool TryGetDevice(out DeviceInfo info)
        {
            info = null;
            return false;
        }

        /// <summary>
        /// Pulls messages the modem already stored. The WinRT store rejects reads on some
        /// firmware builds, so every failure is swallowed and reported in the log.
        /// </summary>
        public List<IncomingSms> ReadHistory(int max)
        {
            List<IncomingSms> list = new List<IncomingSms>();
            for (int i = 0; i < _listeners.Count; i++)
            {
                SmsDevice dev = _listeners[i];
                if (dev == null) continue;
                try
                {
                    SmsDeviceMessageStore store = dev.MessageStore;
                    if (store == null) continue;
                    IReadOnlyList<ISmsMessage> msgs = store.GetMessagesAsync(SmsMessageFilter.All).AsTask().Result;
                    if (msgs == null) continue;
                    for (int k = 0; k < msgs.Count; k++)
                    {
                        IncomingSms item = Convert(msgs[k]);
                        if (item != null) list.Add(item);
                    }
                    Log.Info("读取模组短信存储: " + msgs.Count + " 条");
                    break;
                }
                catch (Exception ex)
                {
                    Log.Warn("读取模组短信存储失败: " + Inner(ex));
                }
            }
            return list;
        }

        private static IncomingSms Convert(ISmsMessage raw)
        {
            return SmsMessageReader.Convert(raw);
        }

        private static string SafeTo(ISmsTextMessage text)
        {
            try { return text.To == null ? "" : text.To; }
            catch { return ""; }
        }

        private static string Inner(Exception ex)
        {
            Exception e = ex;
            while (e.InnerException != null) e = e.InnerException;
            return e.GetType().Name + " 0x" + e.HResult.ToString("X8") + " " + e.Message;
        }

        public bool TrySend(string number, string body, SmsMessage message)
        {
            return false;
        }

        public bool TryMarkRead(Thread t)
        {
            return false;
        }

        public void Close()
        {
        }
    }
#endif
}
