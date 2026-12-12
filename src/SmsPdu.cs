using System;
using System.Globalization;
using System.Text;

namespace MbnSmsNext
{
    /// <summary>
    /// Minimal GSM 03.40 / 03.38 PDU decoder. Used for messages the modem keeps in its
    /// storage as raw TPDUs (<c>ISmsBinaryMessage</c>), which WinRT hands over as opaque bytes.
    /// Handles SMS-DELIVER and SMS-SUBMIT, 7-bit / 8-bit / UCS2 payloads and concatenation (UDH).
    /// </summary>
    public static class SmsPdu
    {
        public sealed class Decoded
        {
            public bool Ok;
            public bool Deliver = true;
            public string Error = "";
            public string Smsc = "";
            public string From = "";
            public string To = "";
            public string Body = "";
            public DateTime Time = DateTime.MinValue;
            public int PartRef = -1;
            public int PartTotal = 1;
            public int PartIndex = 0;
        }

        // GSM 03.38 default alphabet, index == septet value.
        private const string Gsm7 =
            "@\u00A3$\u00A5\u00E8\u00E9\u00F9\u00EC\u00F2\u00C7\n\u00D8\u00F8\r\u00C5\u00E5" +
            "\u0394_\u03A6\u0393\u039B\u03A9\u03A0\u03A8\u03A3\u0398\u039E\u001B\u00C6\u00E6\u00DF\u00C9" +
            " !\"#\u00A4%&'()*+,-./" +
            "0123456789:;<=>?" +
            "\u00A1ABCDEFGHIJKLMNO" +
            "PQRSTUVWXYZ\u00C4\u00D6\u00D1\u00DC\u00A7" +
            "\u00BFabcdefghijklmno" +
            "pqrstuvwxyz\u00E4\u00F6\u00F1\u00FC\u00E0";

        // Extension table (after ESC 0x1B).
        private static readonly string Gsm7Ext =
            "\f^{}\\[~]|\u20AC" + new string('\0', 119);

        /// <summary>Decode a hex PDU (SMSC prefix included). Returns Ok=false with a reason otherwise.</summary>
        public static Decoded Decode(string hex)
        {
            Decoded d = new Decoded();
            if (string.IsNullOrEmpty(hex))
            {
                d.Error = "空数据";
                return d;
            }
            byte[] data;
            try { data = HexToBytes(hex); }
            catch (Exception ex) { d.Error = "十六进制无效: " + ex.Message; return d; }

            try
            {
                int p = 0;
                int smscLen = data[p++];
                if (smscLen > 0)
                {
                    if (p + smscLen > data.Length) { d.Error = "SMSC 越界"; return d; }
                    d.Smsc = DecodeSemiOctets(data, p + 1, smscLen - 1);
                    p += smscLen;
                }
                if (p >= data.Length) { d.Error = "缺少 TPDU"; return d; }

                byte first = data[p];
                int mti = first & 0x03;
                if (mti == 0x00) return DecodeDeliver(data, p, d);
                if (mti == 0x01) return DecodeSubmit(data, p, d);
                if (mti == 0x02) { d.Ok = true; d.Deliver = false; d.Body = ""; d.Error = "状态报告"; return d; }
                d.Error = "未知 MTI " + mti;
                return d;
            }
            catch (Exception ex)
            {
                d.Error = ex.Message;
                return d;
            }
        }

        private static Decoded DecodeDeliver(byte[] d, int p, Decoded r)
        {
            int first = d[p];                         // TP first octet (TP-UDHI lives in bit 6)
            p += 1;
            int oaDigits = d[p++];                   // address length in digits (may be odd)
            int toa = d[p++];                        // type of address
            
            int oaOctets = (oaDigits + 1) / 2;
            if (oaDigits > 0)
            {
                r.From = DecodeSemiOctets(d, p, oaOctets);
                if ((toa & 0x70) == 0x10 && r.From.Length > 0) r.From = "+" + r.From;
            }
            p += oaOctets;
            int pid = d[p++];
            int dcs = d[p++];
            r.Time = DecodeTimestamp(d, p);
            p += 7;
            int udl = d[p++];
            ReadBody(d, p, udl, dcs, (first & 0x40) != 0, r);
            r.Ok = true;
            return r;
        }

        private static Decoded DecodeSubmit(byte[] d, int p, Decoded r)
        {
            r.Deliver = false;
            int first = d[p];
            p += 1;
            int mr = d[p++];
            int daDigits = d[p++];
            int toa = d[p++];
            int daOctets = (daDigits + 1) / 2;
            if (daDigits > 0)
            {
                string digits = DecodeSemiOctets(d, p, daOctets);
                r.To = (toa & 0x70) == 0x10 && digits.Length > 0 ? "+" + digits : digits;
            }
            p += daOctets;
            int pid = d[p++];
            int dcs = d[p++];
            int vpf = (first >> 3) & 0x03;
            if (vpf == 1) p += 1;
            else if (vpf == 2) p += 7;
            r.Time = DateTime.Now;
            int udl = d[p++];
            ReadBody(d, p, udl, dcs, (first & 0x40) != 0, r);
            r.Ok = true;
            return r;
        }
                private static void ReadBody(byte[] d, int p, int udl, int dcs, bool udhi, Decoded r)
        {
            if (p >= d.Length) return;
            int remaining = d.Length - p;

            // Firmware quirks seen on Sierra EM7430: DCS=0x19 with no UDH at all, UCS2 payloads
            // flagged as GSM7, and a few extra bytes sitting in front of the user data. Rather
            // than trusting DCS, try every plausible header length and encoding and keep the
            // reading that scores as real text.
            string best = "";
            int bestScore = int.MinValue;
            int bestHeader = 0;

            // When UDHI is set the payload really starts with a UDH: 1 length byte + UDHL bytes.
            // The scoring pass alone used to pick header = 0 and leave the UDH bytes in the text
            // (visible as a 2-4 character garbage prefix such as "Ԁ͸ȁ【河南应急】...").
            int udhBytes = 0;
            if (udhi && p < d.Length)
            {
                int udhl = d[p];
                if (udhl >= 1 && p + 1 + udhl <= d.Length) udhBytes = 1 + udhl;
            }

            for (int header = 0; header <= 16; header++)
            {
                if (header >= remaining) break;
                int start = p + header;
                int len = remaining - header;
                int septets = udl - (int)Math.Ceiling(header * 8.0 / 7.0);
                if (septets < 0) septets = udl;

                for (int enc = 0; enc < 3; enc++)
                {
                    string body;
                    if (enc == 0)
                    {
                        if (septets <= 0) continue;
                        byte[] unpacked = UnpackSeptets(d, start, Math.Min(septets, len * 8 / 7 + 1));
                        body = Decode7Bit(unpacked, 0, septets);
                    }
                    else if (enc == 1)
                    {
                        body = Encoding.GetEncoding(28591).GetString(d, start, len);
                    }
                    else
                    {
                        int even = len;
                        if (even % 2 != 0) even--;
                        if (even < 2) continue;
                        body = Encoding.BigEndianUnicode.GetString(d, start, even);
                    }
                    if (string.IsNullOrEmpty(body)) continue;
                    int score = Score(body, enc, (dcs >> 2) & 0x03) - header;
                    if (udhBytes > 0 && header == udhBytes && score > 0) score += 40;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = body;
                        bestHeader = header;
                    }
                }
            }

            // Last resort: some firmwares flag UDHI but send plain text.
            if (string.IsNullOrEmpty(best) && udhi)
            {
                ReadBody(d, p, udl, dcs, false, r);
                return;
            }
            if (bestHeader > 0) ParseUdh(d, p + 1, Math.Max(0, (int)d[p]), r);
            r.Body = Clean(best);
        }
private static void ParseUdh(byte[] d, int p, int len, Decoded r)
        {
            int i = 0;
            while (i + 1 < len)
            {
                int id = d[p + i];
                int l = d[p + i + 1];
                if (i + 2 + l > len) break;
                if (id == 0x00 && l >= 3)
                {
                    r.PartRef = (d[p + i + 2] << 8) | d[p + i + 3];
                    r.PartTotal = d[p + i + 4];
                    r.PartIndex = d[p + i + 5] - 1;
                }
                else if (id == 0x08 && l >= 4)
                {
                    r.PartRef = ((d[p + i + 2] << 8) | d[p + i + 3]) & 0xFFFF;
                    r.PartTotal = d[p + i + 4];
                    r.PartIndex = d[p + i + 5] - 1;
                }
                i += 2 + l;
            }
        }

        private static byte[] UnpackSeptets(byte[] d, int start, int septetCount)
        {
            int septets = Math.Max(1, septetCount + 1);
            byte[] outBytes = new byte[septets];
            for (int i = 0; i < septets; i++)
            {
                int bit = i * 7;
                int idx = start + (bit >> 3);
                int shift = bit & 7;
                if (idx >= d.Length) { outBytes[i] = 0; continue; }
                int v = d[idx] >> shift;
                if (shift > 1 && idx + 1 < d.Length) v |= d[idx + 1] << (8 - shift);
                outBytes[i] = (byte)(v & 0x7F);
            }
            return outBytes;
        }

        private static string Decode7Bit(byte[] septets, int upTo, int count)
        {
            StringBuilder sb = new StringBuilder(count);
            bool esc = false;
            for (int i = 0; i < count && i + upTo < septets.Length; i++)
            {
                byte c = septets[i + upTo];
                if (esc)
                {
                    esc = false;
                    if (c < Gsm7Ext.Length && Gsm7Ext[c] != '\0') { sb.Append(Gsm7Ext[c]); continue; }
                    sb.Append(' ');
                    continue;
                }
                if (c == 0x1B) { esc = true; continue; }
                sb.Append(c < Gsm7.Length ? Gsm7[c] : '?');
            }
            return sb.ToString();
        }

        private static DateTime DecodeTimestamp(byte[] d, int p)
        {
            int y = SwapBcd(d[p]);
            int mo = SwapBcd(d[p + 1]);
            int dd = SwapBcd(d[p + 2]);
            int hh = SwapBcd(d[p + 3]);
            int mi = SwapBcd(d[p + 4]);
            int ss = SwapBcd(d[p + 5]);
            int tzRaw = d[p + 6];
            int tzQ = SwapBcd((byte)tzRaw) & 0xFF;
            int tzMin = tzQ * 15;
            bool negative = (tzRaw & 0x08) != 0;
            if (negative) tzMin = -tzMin;

            int year = y >= 70 ? 1900 + y : 2000 + y;
            try
            {
                DateTime utc = new DateTime(year, mo, dd, hh, mi, ss, DateTimeKind.Utc);
                return utc.AddMinutes(-tzMin).ToLocalTime();
            }
            catch { return DateTime.Now; }
        }

        private static int SwapBcd(byte b)
        {
            int lo = b & 0x0F;
            int hi = (b >> 4) & 0x0F;
            return lo * 10 + hi;
        }

        private static string DecodeSemiOctets(byte[] d, int start, int len)
        {
            StringBuilder sb = new StringBuilder(len * 2);
            for (int i = 0; i < len; i++)
            {
                int b = d[start + i];
                int lo = b & 0x0F;
                int hi = (b >> 4) & 0x0F;
                if (lo < 10) sb.Append((char)('0' + lo));
                else if (lo == 0x0A) sb.Append('*');
                else if (lo == 0x0B) sb.Append('#');
                else if (lo == 0x0C) sb.Append('a');
                else if (lo == 0x0D) sb.Append('b');
                else if (lo == 0x0E) sb.Append('c');
                if (hi < 10) sb.Append((char)('0' + hi));
                else if (hi == 0x0F) break;
                else if (hi == 0x0A) sb.Append('*');
                else if (hi == 0x0B) sb.Append('#');
            }
            return sb.ToString();
        }

        private static byte[] HexToBytes(string hex)
        {
            StringBuilder clean = new StringBuilder(hex.Length);
            foreach (char c in hex)
            {
                if (Uri.IsHexDigit(c)) clean.Append(c);
            }
            if (clean.Length % 2 != 0) clean.Length--;
            byte[] bytes = new byte[clean.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
            {
                bytes[i] = byte.Parse(clean.ToString(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            }
            return bytes;
        }

        private const string RareChars = "\u0393\u0394\u0398\u039B\u039E\u03A0\u03A3\u03A6\u03A8\u03A9\u00A1\u00A4\u00A7\u00A8\u00AA\u00AB\u00AC\u00AE\u00AF\u00B1\u00B4\u00B5\u00B6\u00B8\u00BA\u00BB\u00BC\u00BD\u00BE\u00BF";

        private static int Score(string s, int enc, int dcsCoding)
        {
            if (s == null) return int.MinValue;
            int score = enc == dcsCoding ? 30 : 0;
            int good = 0, bad = 0;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\uFFFD') { bad += 20; continue; }
                if (char.IsControl(c) && c != '\r' && c != '\n' && c != '\t') { bad += 8; continue; }
                if (c >= '\u4E00' && c <= '\u9FFF') { good += 3; continue; }
                if (c >= '\u3040' && c <= '\u30FF') { good += 3; continue; }
                if (c >= '\uAC00' && c <= '\uD7AF') { good += 3; continue; }
                if (c >= '\u0400' && c <= '\u04FF') { good += 2; continue; }
                if (c >= '\u3000' && c <= '\u303F') { good += 2; continue; }
                if (c >= ' ' && c <= '~') { good += 1; continue; }
                if (c == '\r' || c == '\n' || c == '\t') { good += 1; continue; }
                if (RareChars.IndexOf(c) >= 0) { bad += 6; continue; }
                if (c >= '\u00A0' && c <= '\u00FF') { bad += 3; continue; }
            }
            return score + good - bad;
        }

        private static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new System.Text.StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\u0000' || c == '\u001B' || c == '\u0003') continue;
                if (char.IsControl(c) && c != '\r' && c != '\n' && c != '\t') continue;
                sb.Append(c);
            }
            return sb.ToString().Trim();
        }
        /// <summary>Diagnostics: every candidate decoding with its score.</summary>
        public static string Explain(string hex)
        {
            byte[] data = HexToBytes(hex);
            if (data == null || data.Length < 8) return "too short";
            int p = 0;
            int smscLen = data[p++];
            p += smscLen;
            if (p >= data.Length) return "no pdu";
            int first = data[p];
            bool deliver = (first & 0x03) == 0;
            var sb = new System.Text.StringBuilder();
            sb.Append("hex=").Append(hex).Append(" deliver=").Append(deliver);
            try
            {
                if (deliver) DecodeDeliver(data, p, new Decoded());
                else DecodeSubmit(data, p, new Decoded());
            }
            catch (Exception ex) { sb.Append(" parseErr=").Append(ex.Message); }
            int q = p;
            if (deliver)
            {
                q++;
                int oaDig = data[q++];
                int toa = data[q++];
                q += (oaDig + 1) / 2;
                q++;
                q += 7;
                int udl0 = data[q++];
                int dcs0 = q - 2;
                sb.Append(" oa=").Append(oaDig).Append(" toa=").Append(toa.ToString("X2")).Append(" dcs=").Append(data[dcs0].ToString("X2")).Append(" udl=").Append(udl0);
                sb.Append(" remain=").Append(data.Length - q);
                sb.Append(" body7=").Append(Decode7Bit(data, q, udl0));
                int ucsLen = Math.Min((data.Length - q) / 2, Math.Max(0, udl0 / 2));
                if (ucsLen > 0) sb.Append(" bodyUcs=").Append(System.Text.Encoding.BigEndianUnicode.GetString(data, q, ucsLen * 2));
            }
            sb.Append(" => ").Append(Decode(hex).Body);
            return sb.ToString();
        }    }
}
