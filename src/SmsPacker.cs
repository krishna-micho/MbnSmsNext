using System;
using System.Collections.Generic;
using System.Text;

namespace MbnSmsNext
{
    /// <summary>
    /// Splits a message body the way a GSM modem will: 7-bit alphabet gets 160 characters in a
    /// single SMS and 153 per part when concatenated, everything else falls back to UCS-2 with
    /// 70 / 67 characters. Counting before sending keeps the UI honest about how many parts go out.
    /// </summary>
    public static class SmsPacker
    {
        public const int GsmSingle = 160;
        public const int GsmPart = 153;
        public const int UcsSingle = 70;
        public const int UcsPart = 67;

        // GSM 03.38 basic alphabet plus the characters the extension table can encode.
        private const string GsmBasic =
            "@\u00A3$\u00A5\u00E8\u00E9\u00F9\u00EC\u00F2\u00C7\n\u00D8\u00F8\r\u00C5\u00E5" +
            "\u0394_\u03A6\u0393\u039B\u03A9\u03A0\u03A8\u03A3\u0398\u039E\u00C6\u00E6\u00DF\u00C9" +
            " !\"#\u00A4%&'()*+,-./0123456789:;<=>?" +
            "\u00A1ABCDEFGHIJKLMNOPQRSTUVWXYZ\u00C4\u00D6\u00D1\u00DC\u00A7" +
            "\u00BFabcdefghijklmnopqrstuvwxyz\u00E4\u00F6\u00F1\u00FC\u00E0";
        private const string GsmExt = "\f^{}\\[~]|\u20AC";

        /// <summary>True when every character can travel in the 7-bit alphabet.</summary>
        public static bool IsGsm7(string body)
        {
            if (string.IsNullOrEmpty(body)) return true;
            for (int i = 0; i < body.Length; i++)
            {
                char c = body[i];
                if (GsmBasic.IndexOf(c) >= 0) continue;
                if (GsmExt.IndexOf(c) >= 0) continue;
                return false;
            }
            return true;
        }

        /// <summary>Number of SMS parts the body will occupy.</summary>
        public static int Parts(string body)
        {
            if (string.IsNullOrEmpty(body)) return 1;
            int len = body.Length;
            int parts = IsGsm7(body) ? (len <= GsmSingle ? 1 : (len + GsmPart - 1) / GsmPart)
                                     : (len <= UcsSingle ? 1 : (len + UcsPart - 1) / UcsPart);
            return parts < 1 ? 1 : parts;
        }

        /// <summary>Splits the body into parts that each fit one SMS payload.</summary>
        public static string[] Split(string body)
        {
            if (string.IsNullOrEmpty(body)) return new string[] { "" };
            int size = IsGsm7(body) ? (body.Length <= GsmSingle ? GsmSingle : GsmPart)
                                    : (body.Length <= UcsSingle ? UcsSingle : UcsPart);
            if (body.Length <= size) return new string[] { body };

            List<string> parts = new List<string>();
            int index = 0;
            while (index < body.Length)
            {
                int take = Math.Min(size, body.Length - index);
                // never cut a surrogate pair in half
                if (index + take < body.Length && char.IsHighSurrogate(body[index + take - 1])) take--;
                if (take <= 0) take = size;
                parts.Add(body.Substring(index, take));
                index += take;
            }
            return parts.ToArray();
        }

        /// <summary>Remaining characters until the next part boundary (used by the counter).</summary>
        public static int LeftInPart(string body)
        {
            if (string.IsNullOrEmpty(body)) return IsGsm7("") ? GsmSingle : UcsSingle;
            int parts = Parts(body);
            int size = parts > 1 ? (IsGsm7(body) ? GsmPart : UcsPart) : (IsGsm7(body) ? GsmSingle : UcsSingle);
            int used = body.Length - (parts - 1) * size;
            return size - used;
        }
    }
}
