using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MbnSmsNext
{
    public enum JsonKind { Null, Bool, Number, String, Array, Object }

    /// <summary>Minimal dependency-free JSON document model.</summary>
    public class Json
    {
        public JsonKind Kind = JsonKind.Null;
        public bool BoolValue;
        public double NumberValue;
        public string StringValue = "";
        public List<Json> Items;
        public List<KeyValuePair<string, Json>> Props;

        public Json() { }

        public static Json Null() { return new Json(); }
        public static Json Bool(bool v) { Json j = new Json(); j.Kind = JsonKind.Bool; j.BoolValue = v; return j; }
        public static Json Num(double v) { Json j = new Json(); j.Kind = JsonKind.Number; j.NumberValue = v; return j; }
        public static Json Str(string v) { Json j = new Json(); j.Kind = JsonKind.String; j.StringValue = v == null ? "" : v; return j; }

        public static Json NewObject()
        {
            Json j = new Json();
            j.Kind = JsonKind.Object;
            j.Props = new List<KeyValuePair<string, Json>>();
            return j;
        }

        public static Json NewArray()
        {
            Json j = new Json();
            j.Kind = JsonKind.Array;
            j.Items = new List<Json>();
            return j;
        }

        public Json Add(string key, Json value)
        {
            if (Kind != JsonKind.Object) { Kind = JsonKind.Object; Props = new List<KeyValuePair<string, Json>>(); }
            for (int i = 0; i < Props.Count; i++)
            {
                if (Props[i].Key == key) { Props[i] = new KeyValuePair<string, Json>(key, value); return this; }
            }
            Props.Add(new KeyValuePair<string, Json>(key, value));
            return this;
        }

        public Json Add(string key, string value) { return Add(key, Str(value)); }
        public Json Add(string key, bool value) { return Add(key, Bool(value)); }
        public Json Add(string key, double value) { return Add(key, Num(value)); }
        public Json Add(string key, int value) { return Add(key, Num(value)); }

        public Json Push(Json value)
        {
            if (Kind != JsonKind.Array) { Kind = JsonKind.Array; Items = new List<Json>(); }
            Items.Add(value);
            return this;
        }

        public bool Has(string key)
        {
            if (Kind != JsonKind.Object) return false;
            for (int i = 0; i < Props.Count; i++) if (Props[i].Key == key) return true;
            return false;
        }

        public Json Get(string key)
        {
            if (Kind != JsonKind.Object) return null;
            for (int i = 0; i < Props.Count; i++) if (Props[i].Key == key) return Props[i].Value;
            return null;
        }

        public string GetString(string key, string fallback)
        {
            Json j = Get(key);
            if (j == null) return fallback;
            if (j.Kind == JsonKind.String) return j.StringValue;
            if (j.Kind == JsonKind.Number) return j.NumberValue.ToString(CultureInfo.InvariantCulture);
            if (j.Kind == JsonKind.Bool) return j.BoolValue ? "true" : "false";
            return fallback;
        }

        public int GetInt(string key, int fallback)
        {
            Json j = Get(key);
            if (j == null) return fallback;
            if (j.Kind == JsonKind.Number) return (int)Math.Round(j.NumberValue);
            int n;
            if (j.Kind == JsonKind.String && int.TryParse(j.StringValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return n;
            return fallback;
        }

        public bool GetBool(string key, bool fallback)
        {
            Json j = Get(key);
            if (j == null) return fallback;
            if (j.Kind == JsonKind.Bool) return j.BoolValue;
            string s = j.Kind == JsonKind.String ? j.StringValue : "";
            if (string.Equals(s, "true", StringComparison.OrdinalIgnoreCase)) return true;
            if (string.Equals(s, "false", StringComparison.OrdinalIgnoreCase)) return false;
            return fallback;
        }

        public Json GetArray(string key)
        {
            Json j = Get(key);
            return j != null && j.Kind == JsonKind.Array ? j : null;
        }

        public Json GetObject(string key)
        {
            Json j = Get(key);
            return j != null && j.Kind == JsonKind.Object ? j : null;
        }

        // ---------------------------------------------------------------- parse

        public static Json Parse(string text)
        {
            int i = 0;
            Json v = ParseValue(text, ref i);
            SkipWs(text, ref i);
            return v;
        }

        private static void SkipWs(string s, ref int i)
        {
            while (i < s.Length)
            {
                char c = s[i];
                if (c == ' ' || c == '\t' || c == '\r' || c == '\n' || c == '\uFEFF') i++;
                else break;
            }
        }

        private static Json ParseValue(string s, ref int i)
        {
            SkipWs(s, ref i);
            if (i >= s.Length) throw new FormatException("JSON 意外结束");
            char c = s[i];
            if (c == '{') return ParseObject(s, ref i);
            if (c == '[') return ParseArray(s, ref i);
            if (c == '"') return Str(ParseString(s, ref i));
            if (c == 't') { Expect(s, ref i, "true"); return Bool(true); }
            if (c == 'f') { Expect(s, ref i, "false"); return Bool(false); }
            if (c == 'n') { Expect(s, ref i, "null"); return Null(); }
            return Num(ParseNumber(s, ref i));
        }

        private static void Expect(string s, ref int i, string lit)
        {
            if (i + lit.Length > s.Length || string.CompareOrdinal(s, i, lit, 0, lit.Length) != 0)
                throw new FormatException("JSON 字面量无效，位置 " + i);
            i += lit.Length;
        }

        private static Json ParseObject(string s, ref int i)
        {
            Json o = NewObject();
            i++; // {
            while (true)
            {
                SkipWs(s, ref i);
                if (i >= s.Length) throw new FormatException("JSON 对象未闭合");
                if (s[i] == '}') { i++; break; }
                if (s[i] == ',') { i++; continue; }
                string key = ParseString(s, ref i);
                SkipWs(s, ref i);
                if (i >= s.Length || s[i] != ':') throw new FormatException("JSON 缺少冒号，位置 " + i);
                i++;
                o.Add(key, ParseValue(s, ref i));
            }
            return o;
        }

        private static Json ParseArray(string s, ref int i)
        {
            Json a = NewArray();
            i++; // [
            while (true)
            {
                SkipWs(s, ref i);
                if (i >= s.Length) throw new FormatException("JSON 数组未闭合");
                if (s[i] == ']') { i++; break; }
                if (s[i] == ',') { i++; continue; }
                a.Push(ParseValue(s, ref i));
            }
            return a;
        }

        private static string ParseString(string s, ref int i)
        {
            if (i >= s.Length || s[i] != '"') throw new FormatException("JSON 字符串无效，位置 " + i);
            i++;
            StringBuilder sb = new StringBuilder();
            while (true)
            {
                if (i >= s.Length) throw new FormatException("JSON 字符串未闭合");
                char c = s[i++];
                if (c == '"') break;
                if (c == '\\')
                {
                    if (i >= s.Length) throw new FormatException("JSON 转义无效");
                    char e = s[i++];
                    switch (e)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case '/': sb.Append('/'); break;
                        case '\\': sb.Append('\\'); break;
                        case '"': sb.Append('"'); break;
                        case 'u':
                            if (i + 4 > s.Length) throw new FormatException("JSON unicode 转义无效");
                            sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16));
                            i += 4;
                            break;
                        default: throw new FormatException("JSON 未知转义 \\" + e);
                    }
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        private static double ParseNumber(string s, ref int i)
        {
            int start = i;
            while (i < s.Length)
            {
                char c = s[i];
                if ((c >= '0' && c <= '9') || c == '-' || c == '+' || c == '.' || c == 'e' || c == 'E') i++;
                else break;
            }
            if (start == i) throw new FormatException("JSON 数字无效，位置 " + start);
            return double.Parse(s.Substring(start, i - start), CultureInfo.InvariantCulture);
        }

        // ---------------------------------------------------------------- write

        public override string ToString() { return ToJson(true); }

        public string ToJson(bool pretty)
        {
            StringBuilder sb = new StringBuilder();
            Write(sb, pretty, 0);
            return sb.ToString();
        }

        private void Write(StringBuilder sb, bool pretty, int depth)
        {
            switch (Kind)
            {
                case JsonKind.Null: sb.Append("null"); return;
                case JsonKind.Bool: sb.Append(BoolValue ? "true" : "false"); return;
                case JsonKind.Number:
                    sb.Append(NumberValue.ToString("0.############", CultureInfo.InvariantCulture));
                    return;
                case JsonKind.String: WriteString(sb, StringValue); return;
                case JsonKind.Array:
                    if (Items == null || Items.Count == 0) { sb.Append("[]"); return; }
                    sb.Append('[');
                    for (int i = 0; i < Items.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        if (pretty) { sb.Append('\n'); Indent(sb, depth + 1); }
                        Items[i].Write(sb, pretty, depth + 1);
                    }
                    if (pretty) { sb.Append('\n'); Indent(sb, depth); }
                    sb.Append(']');
                    return;
                case JsonKind.Object:
                    if (Props == null || Props.Count == 0) { sb.Append("{}"); return; }
                    sb.Append('{');
                    for (int i = 0; i < Props.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        if (pretty) { sb.Append('\n'); Indent(sb, depth + 1); }
                        WriteString(sb, Props[i].Key);
                        sb.Append(':');
                        if (pretty) sb.Append(' ');
                        Props[i].Value.Write(sb, pretty, depth + 1);
                    }
                    if (pretty) { sb.Append('\n'); Indent(sb, depth); }
                    sb.Append('}');
                    return;
            }
        }

        private static void Indent(StringBuilder sb, int depth) { sb.Append(' ', depth * 2); }

        private static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
