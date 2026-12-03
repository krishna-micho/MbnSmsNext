using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Xml;

namespace MbnSmsNext
{
    public static class Ui
    {
        private static readonly Assembly Asm = Assembly.GetExecutingAssembly();

        public static void Init()
        {
            ResourceDictionary styles = LoadDict("ui/Styles.xaml");
            Application.Current.Resources.MergedDictionaries.Add(styles);

            Application.Current.Resources["BoolToVis"] = new BoolToVis();
            Application.Current.Resources["NotEmptyToVis"] = new NotEmptyToVis();
            Application.Current.Resources["CountToVis"] = new CountToVis();
            Application.Current.Resources["InverseBool"] = new InverseBool();
        }

        public static ResourceDictionary LoadDict(string name)
        {
            return Load<ResourceDictionary>(name);
        }

        public static T Load<T>(string name) where T : class
        {
            Stream s = Asm.GetManifestResourceStream(name);
            if (s == null)
                throw new InvalidOperationException("缺少界面资源: " + name);
            try
            {
                using (s)
                using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                {
                    XmlReaderSettings xs = new XmlReaderSettings();
                    xs.DtdProcessing = DtdProcessing.Prohibit;
                    xs.XmlResolver = null;
                    using (XmlReader xr = XmlReader.Create(sr, xs))
                    {
                        return (T)XamlReader.Load(xr);
                    }
                }
            }
            catch (XamlParseException ex)
            {
                Log.Error("界面资源解析失败: " + name + " @line " + ex.LineNumber + " pos " + ex.LinePosition + " :: " + ex.Message, ex);
                throw new InvalidOperationException("界面资源解析失败: " + name + " (行 " + ex.LineNumber + "): " + ex.Message, ex);
            }
        }

        public static T Name<T>(FrameworkElement root, string name) where T : class
        {
            object o = root.FindName(name);
            if (o == null) throw new InvalidOperationException("界面元素不存在: " + name);
            return (T)o;
        }

        public static Brush Brush(string hex)
        {
            SolidColorBrush b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }

        /// <summary>Follows theme changes: binds a brush resource instead of freezing the current brush.</summary>
        public static void Foreground(DependencyObject target, string key)
        {
            SetRef(target, "ForegroundBrushSlot", key, true);
        }

        public static void Background(DependencyObject target, string key)
        {
            SetRef(target, "BackgroundBrushSlot", key, false);
        }

        public static void BorderBrush(DependencyObject target, string key)
        {
            SetRef(target, "BorderBrushBrushSlot", key, false);
        }

        private static void SetRef(DependencyObject target, string slot, string key, bool isForeground)
        {
            if (target == null) return;
            System.Windows.Controls.TextBlock tb = target as System.Windows.Controls.TextBlock;
            if (tb != null)
            {
                tb.SetResourceReference(isForeground ? System.Windows.Controls.TextBlock.ForegroundProperty : System.Windows.Controls.TextBlock.BackgroundProperty, key);
                return;
            }
            System.Windows.Controls.Control c = target as System.Windows.Controls.Control;
            if (c != null)
            {
                DependencyProperty dp = isForeground ? System.Windows.Controls.Control.ForegroundProperty
                    : (slot.StartsWith("Border") ? System.Windows.Controls.Control.BorderBrushProperty : System.Windows.Controls.Control.BackgroundProperty);
                c.SetResourceReference(dp, key);
                return;
            }
            System.Windows.Controls.Panel panel = target as System.Windows.Controls.Panel;
            if (panel != null)
            {
                panel.SetResourceReference(System.Windows.Controls.Panel.BackgroundProperty, key);
                return;
            }
            System.Windows.Controls.Border border = target as System.Windows.Controls.Border;
            if (border != null)
            {
                border.SetResourceReference(slot.StartsWith("Border") ? System.Windows.Controls.Border.BorderBrushProperty : System.Windows.Controls.Border.BackgroundProperty, key);
                return;
            }
            System.Windows.Shapes.Shape shape = target as System.Windows.Shapes.Shape;
            if (shape != null)
            {
                shape.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, key);
            }
        }
        public static Brush Res(string key)
        {
            object o = Application.Current.TryFindResource(key);
            return o as Brush;
        }

        public static T Ancestor<T>(DependencyObject d) where T : DependencyObject
        {
            while (d != null)
            {
                T t = d as T;
                if (t != null) return t;
                d = VisualTreeHelper.GetParent(d);
            }
            return null;
        }

        public static void SetText(FrameworkElement root, string name, string text)
        {
            TextBlock tb = root.FindName(name) as TextBlock;
            if (tb != null) tb.Text = text;
        }

        public static void Show(FrameworkElement root, string name, bool visible)
        {
            FrameworkElement e = root.FindName(name) as FrameworkElement;
            if (e != null) e.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        }

        public static string Trim(string s, int max)
        {
            if (s == null) return "";
            s = s.Trim();
            return s.Length <= max ? s : s.Substring(0, max - 1) + "…";
        }
    }
}
