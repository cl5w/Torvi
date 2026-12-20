using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;

namespace Torvi
{
    static class Theme
    {

        public static Brush WindowBg, PanelBg, FooterBg, Card, Border, Frame, Text, Sub,
            Accent, AccentFg, SwitchOff, Green, Hover, CaptionHover, Hairline;
        public static readonly Brush CloseHover = Hex("#C42B1C");
        public static bool Dark { get; private set; }

        static Theme() { Load(); }

        public static bool SystemIsDark()
        {
            string force = Environment.GetEnvironmentVariable("TORVI_THEME");
            if (force == "dark") return true;
            if (force == "light") return false;
            try
            {
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object v = k == null ? null : k.GetValue("AppsUseLightTheme");
                    return v is int && (int)v == 0;
                }
            }
            catch { return false; }
        }

        public static void Load()
        {
            Dark = SystemIsDark();
            if (Dark)
            {
                WindowBg = Hex("#202020"); PanelBg = Hex("#2C2C2C"); FooterBg = Hex("#242424");
                Card = Hex("#2B2B2B"); Border = Hex("#1D1D1D"); Frame = Hex("#454545");
                Text = Hex("#FFFFFF"); Sub = Hex("#C5C5C5");
                Accent = Hex("#4CC2FF"); AccentFg = Hex("#000000"); SwitchOff = Hex("#6E6E6E");
                Green = Hex("#6CCB5F"); Hover = Hex("#323232"); CaptionHover = Hex("#2D2D2D"); Hairline = Hex("#303030");
            }
            else
            {
                WindowBg = Hex("#F3F3F3"); PanelBg = Hex("#F9F9F9"); FooterBg = Hex("#EEEEEE");
                Card = Hex("#FFFFFF"); Border = Hex("#E5E5E5"); Frame = Hex("#D0D0D0");
                Text = Hex("#1B1B1B"); Sub = Hex("#5F5F5F");
                Accent = Hex("#005FB8"); AccentFg = Hex("#FFFFFF"); SwitchOff = Hex("#8A8A8A");
                Green = Hex("#0F7B0F"); Hover = Hex("#F0F0F0"); CaptionHover = Hex("#E9E9E9"); Hairline = Hex("#E3E3E3");
            }
        }
        public static readonly FontFamily Font = new FontFamily("Segoe UI Variable Text, Segoe UI");
        public static readonly FontFamily Display = new FontFamily("Segoe UI Variable Display, Segoe UI");
        public static readonly FontFamily Icons = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");

        public static SolidColorBrush Hex(string s)
        {
            SolidColorBrush b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));
            b.Freeze();
            return b;
        }
    }

    static class UI
    {
        public static TextBlock T(string text, double size, Brush fg, FontWeight w)
        {
            TextBlock t = new TextBlock();
            t.Text = text; t.FontSize = size; t.Foreground = fg; t.FontWeight = w;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            return t;
        }

        public static TextBlock Glyph(string code, double size, Brush fg)
        {
            TextBlock t = new TextBlock();
            t.Text = code; t.FontFamily = Theme.Icons; t.FontSize = size; t.Foreground = fg;
            t.VerticalAlignment = VerticalAlignment.Center; t.HorizontalAlignment = HorizontalAlignment.Center;
            return t;
        }

        public static Image Logo(BitmapSource src, double size)
        {
            Image i = new Image(); i.Source = src; i.Width = size; i.Height = size;
            RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality);
            return i;
        }

        public static BitmapSource LoadPng(byte[] png)
        {
            if (png == null) return null;
            BitmapImage bi = new BitmapImage();
            bi.BeginInit(); bi.StreamSource = new MemoryStream(png); bi.CacheOption = BitmapCacheOption.OnLoad; bi.EndInit();
            bi.Freeze(); return bi;
        }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);

        public static void Chrome(Window w, double caption)
        {
            w.WindowStyle = WindowStyle.None;
            w.ResizeMode = ResizeMode.CanMinimize;
            w.UseLayoutRounding = true;
            w.FontFamily = Theme.Font;
            w.Foreground = Theme.Text;
            TextOptions.SetTextFormattingMode(w, TextFormattingMode.Display);
            WindowChrome c = new WindowChrome();
            c.CaptionHeight = caption; c.ResizeBorderThickness = new Thickness(0);
            c.GlassFrameThickness = new Thickness(0); c.CornerRadius = new CornerRadius(0);
            WindowChrome.SetWindowChrome(w, c);
            w.SourceInitialized += (s, e) =>
            {
                int round = 2;
                try { DwmSetWindowAttribute(new WindowInteropHelper(w).Handle, 33, ref round, 4); } catch { }
            };
        }

        public static UIElement CaptionButtons(Window w)
        {
            StackPanel p = new StackPanel();
            p.Orientation = Orientation.Horizontal; p.HorizontalAlignment = HorizontalAlignment.Right; p.VerticalAlignment = VerticalAlignment.Top;
            string[] g = { "", "" };
            for (int i = 0; i < 2; i++)
            {
                bool close = i == 1;
                Border b = new Border(); b.Width = 46; b.Height = 32; b.Background = Brushes.Transparent;
                TextBlock t = Glyph(g[i], 10, Theme.Text); b.Child = t;
                b.MouseEnter += (s, e) => { b.Background = close ? Theme.CloseHover : Theme.CaptionHover; if (close) t.Foreground = Brushes.White; };
                b.MouseLeave += (s, e) => { b.Background = Brushes.Transparent; t.Foreground = Theme.Text; };
                b.MouseLeftButtonUp += (s, e) => { if (close) w.Close(); else w.WindowState = WindowState.Minimized; };
                WindowChrome.SetIsHitTestVisibleInChrome(b, true);
                p.Children.Add(b);
            }
            return p;
        }

        public static string FormatBytes(long b)
        {
            string[] u = { "B", "KB", "MB", "GB", "TB" };
            double v = b; int i = 0;
            while (v >= 1024 && i < u.Length - 1) { v /= 1024; i++; }
            return (i == 0 ? v.ToString("0") : v.ToString("0.0")) + " " + u[i];
        }
    }

    class Switch : Border
    {
        readonly TranslateTransform knobMove = new TranslateTransform();
        readonly System.Windows.Shapes.Ellipse knob;
        bool on;
        public event Action<bool> Toggled;

        public Switch()
        {
            Width = 40; Height = 20; CornerRadius = new CornerRadius(10);
            Cursor = Cursors.Hand; VerticalAlignment = VerticalAlignment.Center;
            knob = new System.Windows.Shapes.Ellipse();
            knob.Width = 12; knob.Height = 12; knob.Fill = Brushes.White;
            knob.HorizontalAlignment = HorizontalAlignment.Left; knob.VerticalAlignment = VerticalAlignment.Center;
            knob.RenderTransform = knobMove;
            Child = knob;
            Apply(false);
            MouseLeftButtonUp += (s, e) => { IsOn = !IsOn; if (Toggled != null) Toggled(IsOn); };
        }

        public bool IsOn
        {
            get { return on; }
            set { if (on != value) { on = value; Apply(true); } }
        }

        void Apply(bool animate)
        {
            Background = on ? Theme.Accent : Theme.SwitchOff;
            knob.Fill = on ? Theme.AccentFg : Brushes.White;
            double x = on ? 24 : 4;
            if (animate)
                knobMove.BeginAnimation(TranslateTransform.XProperty,
                    new DoubleAnimation(x, TimeSpan.FromMilliseconds(140)) { EasingFunction = new QuadraticEase() });
            else
                knobMove.X = x;
        }
    }

    class Ring : FrameworkElement
    {
        public static readonly DependencyProperty LevelProperty = DependencyProperty.Register("Level", typeof(double), typeof(Ring),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
        public double Level { get { return (double)GetValue(LevelProperty); } set { SetValue(LevelProperty, value); } }
        public static readonly DependencyProperty PulseProperty = DependencyProperty.Register("Pulse", typeof(double), typeof(Ring),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
        public double Pulse { get { return (double)GetValue(PulseProperty); } set { SetValue(PulseProperty, value); } }
        bool pulsing;

        public void SetPulsing(bool v)
        {
            if (v == pulsing) return;
            pulsing = v;
            if (v)
            {
                DoubleAnimationUsingKeyFrames a = new DoubleAnimationUsingKeyFrames();
                a.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                a.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1700)), new CubicEase { EasingMode = EasingMode.EaseOut }));
                a.KeyFrames.Add(new DiscreteDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2800))));
                a.RepeatBehavior = RepeatBehavior.Forever;
                Timeline.SetDesiredFrameRate(a, 30);
                BeginAnimation(PulseProperty, a);
            }
            else { BeginAnimation(PulseProperty, null); Pulse = 0; }
        }

        readonly ScaleTransform press = new ScaleTransform(1, 1);
        readonly Color offColor, hoverColor, onColor;
        bool hover, down;
        public event Action Clicked;

        public Ring()
        {
            offColor = C(Theme.Dark ? "#4A4A4A" : "#C2C2C2");
            hoverColor = C(Theme.Dark ? "#5C5C5C" : "#ABABAB");
            onColor = ((SolidColorBrush)Theme.Accent).Color;
            RenderTransform = press; RenderTransformOrigin = new Point(0.5, 0.5);
            Cursor = Cursors.Hand;
            MouseEnter += (s, e) => { hover = true; InvalidateVisual(); };
            MouseLeave += (s, e) => { hover = false; InvalidateVisual(); };
            MouseLeftButtonDown += (s, e) => { down = true; CaptureMouse(); Press(0.94, 90); e.Handled = true; };
            MouseLeftButtonUp += (s, e) =>
            {
                if (!down) return;
                down = false; ReleaseMouseCapture(); Press(1, 160);
                if (Inside(e.GetPosition(this)) && Clicked != null) Clicked();
            };
        }

        static Color C(string s) { return (Color)ColorConverter.ConvertFromString(s); }

        void Press(double to, int ms)
        {
            DoubleAnimation a = new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
            press.BeginAnimation(ScaleTransform.ScaleXProperty, a);
            press.BeginAnimation(ScaleTransform.ScaleYProperty, a);
        }

        bool Inside(Point p)
        {
            double s = Math.Min(ActualWidth, ActualHeight);
            double x = p.X - ActualWidth / 2, y = p.Y - ActualHeight / 2;
            return Math.Sqrt(x * x + y * y) <= s * 0.3;
        }

        protected override HitTestResult HitTestCore(PointHitTestParameters p)
        {
            return Inside(p.HitPoint) ? new PointHitTestResult(this, p.HitPoint) : null;
        }

        public void SetOn(bool on, bool animate)
        {
            double to = on ? 1 : 0;
            if (animate)
                BeginAnimation(LevelProperty, new DoubleAnimation(to, TimeSpan.FromMilliseconds(420)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            else { BeginAnimation(LevelProperty, null); Level = to; }
        }

        static Color Mix(Color a, Color b, double t)
        {
            return Color.FromArgb(255, (byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
        }

        static Point At(double x, double y, double r, double deg)
        {
            double a = deg * Math.PI / 180;
            return new Point(x + r * Math.Cos(a), y + r * Math.Sin(a));
        }

        static Geometry Half(double x, double y, double r, double start)
        {
            StreamGeometry g = new StreamGeometry();
            using (StreamGeometryContext c = g.Open())
            {
                c.BeginFigure(At(x, y, r, start), false, false);
                c.ArcTo(At(x, y, r, start + 90), new Size(r, r), 0, false, SweepDirection.Clockwise, true, false);
                c.ArcTo(At(x, y, r, start + 180), new Size(r, r), 0, false, SweepDirection.Clockwise, true, false);
            }
            g.Freeze();
            return g;
        }

        protected override void OnRender(DrawingContext dc)
        {
            double s = Math.Min(ActualWidth, ActualHeight);
            if (s <= 0) return;
            double cx = ActualWidth / 2, cy = ActualHeight / 2, lv = Level;
            if (lv > 0.001)
            {
                RadialGradientBrush glow = new RadialGradientBrush();
                glow.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(0x14 * lv), onColor.R, onColor.G, onColor.B), 0));
                glow.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(0x55 * lv), onColor.R, onColor.G, onColor.B), 0.38));
                glow.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(0x18 * lv), onColor.R, onColor.G, onColor.B), 0.62));
                glow.GradientStops.Add(new GradientStop(Color.FromArgb(0, onColor.R, onColor.G, onColor.B), 1));
                dc.DrawEllipse(glow, null, new Point(cx, cy), s * 0.5, s * 0.5);
            }
            double r = s * 0.19, k = 1 - 0.8 * lv, dx = r * 0.095 * k, dy = r * 0.19 * k;
            Color col = Mix(hover ? hoverColor : offColor, onColor, lv);
            Pen pen = new Pen(new SolidColorBrush(col), r * 0.40);
            pen.StartLineCap = PenLineCap.Flat; pen.EndLineCap = PenLineCap.Flat;
            dc.DrawGeometry(null, pen, Half(cx - dx, cy - dy, r, 125));
            dc.DrawGeometry(null, pen, Half(cx + dx, cy + dy, r, -55));
            double pu = Pulse;
            if (pulsing && lv < 0.01 && pu > 0 && pu < 1)
            {
                Color pc = hover ? hoverColor : offColor;
                Pen pp = new Pen(new SolidColorBrush(Color.FromArgb((byte)(200 * (1 - pu)), pc.R, pc.G, pc.B)), 2);
                double pr = r * 1.2 + pu * s * 0.13;
                dc.DrawEllipse(null, pp, new Point(cx, cy), pr, pr);
            }
        }
    }

    class SettingsWindow : Window
    {
        readonly Ring ring;
        readonly TextBlock status, stats;
        readonly Border gear, back;
        readonly UIElement mainPage, setPage;
        readonly Switch swAuto;
        readonly TextBlock update;
        bool on, shown, inSettings, updating;

        public SettingsWindow(BitmapSource logo)
        {
            Title = "Torvi"; Width = 320; SizeToContent = SizeToContent.Height;
            UI.Chrome(this, 32);
            Background = Theme.WindowBg;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            if (logo != null) Icon = logo;

            Grid root = new Grid();

            StackPanel p = new StackPanel(); p.Margin = new Thickness(0, 22, 0, 18);
            ring = new Ring(); ring.Width = 250; ring.Height = 250; ring.HorizontalAlignment = HorizontalAlignment.Center; ring.Margin = new Thickness(0, 0, 0, -36);
            ring.Clicked += () => Program.SetEnabled(!on);
            p.Children.Add(ring);
            status = UI.T("", 22, Theme.Text, FontWeights.SemiBold); status.FontFamily = Theme.Display;
            status.HorizontalAlignment = HorizontalAlignment.Center;
            p.Children.Add(status);
            stats = UI.T("", 12.5, Theme.Sub, FontWeights.Normal);
            stats.HorizontalAlignment = HorizontalAlignment.Center; stats.Margin = new Thickness(0, 4, 0, 0);
            p.Children.Add(stats);
            update = UI.T("", 12.5, Theme.Accent, FontWeights.Normal);
            update.HorizontalAlignment = HorizontalAlignment.Center; update.Margin = new Thickness(0, 14, 0, 0);
            update.Visibility = Visibility.Hidden; update.Cursor = Cursors.Hand;
            update.MouseEnter += (o, e) => { if (!updating) update.TextDecorations = TextDecorations.Underline; };
            update.MouseLeave += (o, e) => update.TextDecorations = null;
            update.MouseLeftButtonUp += (o, e) =>
            {
                if (updating) return;
                updating = true; update.TextDecorations = null; update.Cursor = null;
                update.Text = L.Updating; update.Foreground = Theme.Sub;
                Program.RunUpdate();
            };
            p.Children.Add(update);
            mainPage = p;

            StackPanel s = new StackPanel(); s.Margin = new Thickness(14, 44, 14, 14); s.Visibility = Visibility.Hidden;
            swAuto = new Switch();
            swAuto.Toggled += v => Program.SetAutostart(v);
            s.Children.Add(Card(L.Autostart, L.AutostartSub, swAuto));
            Switch swUpd = new Switch(); swUpd.IsOn = Program.UpdateCheck;
            swUpd.Toggled += v => { Program.UpdateCheck = v; if (v) Updater.Check(); };
            s.Children.Add(Card(L.UpdTitle, L.UpdSub, swUpd));
            s.Children.Add(Card(L.CheckTitle, L.CheckSub, Button(L.CheckNow, () => Program.CheckConflicts(true))));
            s.Children.Add(Card(L.QuitTitle, L.QuitSub, Button(L.Exit, Program.ExitNow)));
            setPage = s;

            root.Children.Add(p);
            root.Children.Add(s);
            root.Children.Add(UI.CaptionButtons(this));

            gear = CaptionIcon("\uE713");
            gear.MouseLeftButtonUp += (o, e) => ShowSettingsPage(true);
            root.Children.Add(gear);

            back = CaptionIcon("\uE72B");
            back.Visibility = Visibility.Hidden;
            back.MouseLeftButtonUp += (o, e) => ShowSettingsPage(false);
            root.Children.Add(back);
            TextBlock title = UI.T(L.NavSettings, 12, Theme.Text, FontWeights.Normal);
            title.HorizontalAlignment = HorizontalAlignment.Left; title.VerticalAlignment = VerticalAlignment.Top;
            title.Margin = new Thickness(50, 8, 0, 0); title.IsHitTestVisible = false;
            title.SetBinding(VisibilityProperty, new System.Windows.Data.Binding("Visibility") { Source = back });
            root.Children.Add(title);

            Content = root;

            KeyDown += (o, e) => { if (e.Key == Key.Escape && inSettings) ShowSettingsPage(false); };
            IsVisibleChanged += (o, e) => { if (!IsVisible) ShowSettingsPage(false); UpdatePulse(); };

            DispatcherTimer t = new DispatcherTimer(); t.Interval = TimeSpan.FromSeconds(1);
            t.Tick += (o, e) => RefreshStats(); t.Start();
            RefreshStats();
        }

        static Border CaptionIcon(string glyph)
        {
            Border b = new Border(); b.Width = 46; b.Height = 32; b.Background = Brushes.Transparent;
            b.HorizontalAlignment = HorizontalAlignment.Left; b.VerticalAlignment = VerticalAlignment.Top;
            b.Child = UI.Glyph(glyph, 13, Theme.Text);
            b.MouseEnter += (o, e) => b.Background = Theme.CaptionHover;
            b.MouseLeave += (o, e) => b.Background = Brushes.Transparent;
            WindowChrome.SetIsHitTestVisibleInChrome(b, true);
            return b;
        }

        void ShowSettingsPage(bool v)
        {
            if (inSettings == v) return;
            inSettings = v;
            mainPage.Visibility = v ? Visibility.Hidden : Visibility.Visible;
            setPage.Visibility = v ? Visibility.Visible : Visibility.Hidden;
            gear.Visibility = v ? Visibility.Hidden : Visibility.Visible;
            back.Visibility = v ? Visibility.Visible : Visibility.Hidden;
            gear.Background = Brushes.Transparent; back.Background = Brushes.Transparent;
            UIElement shownPage = v ? setPage : mainPage;
            shownPage.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140)));
            UpdatePulse();
        }

        static UIElement Card(string title, string sub, UIElement right)
        {
            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel st = new StackPanel(); st.VerticalAlignment = VerticalAlignment.Center; st.Margin = new Thickness(0, 0, 12, 0);
            st.Children.Add(UI.T(title, 13, Theme.Text, FontWeights.Normal));
            TextBlock sb = UI.T(sub, 11.5, Theme.Sub, FontWeights.Normal);
            sb.TextTrimming = TextTrimming.None; sb.TextWrapping = TextWrapping.Wrap; sb.Margin = new Thickness(0, 2, 0, 0);
            st.Children.Add(sb);
            g.Children.Add(st);
            FrameworkElement r = (FrameworkElement)right; r.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(r, 1); g.Children.Add(r);
            Border b = new Border();
            b.Background = Theme.Card; b.BorderBrush = Theme.Border; b.BorderThickness = new Thickness(1);
            b.CornerRadius = new CornerRadius(6); b.Padding = new Thickness(14, 11, 14, 11); b.Margin = new Thickness(0, 0, 0, 4);
            b.Child = g;
            return b;
        }

        static UIElement Button(string text, Action click)
        {
            Border b = new Border();
            b.Background = Theme.Card; b.BorderBrush = Theme.Frame; b.BorderThickness = new Thickness(1);
            b.CornerRadius = new CornerRadius(4); b.Padding = new Thickness(11, 4, 11, 5); b.Cursor = Cursors.Hand;
            b.Child = UI.T(text, 12.5, Theme.Text, FontWeights.Normal);
            b.MouseEnter += (o, e) => b.Background = Theme.Hover;
            b.MouseLeave += (o, e) => b.Background = Theme.Card;
            b.MouseLeftButtonUp += (o, e) => click();
            return b;
        }

        void UpdatePulse() { ring.SetPulsing(IsVisible && !on && !inSettings); }

        public void SetEnabled(bool value)
        {
            on = value;
            ring.SetOn(on, shown && IsVisible);
            shown = true;
            status.Text = on ? L.RingOn : L.RingOff;
            ring.ToolTip = on ? L.Disable : L.Enable;
            UpdatePulse();
            RefreshStats();
        }

        public void SetAutostart(bool v) { swAuto.IsOn = v; }

        public void ShowUpdate()
        {
            updating = false; update.Cursor = Cursors.Hand; update.Foreground = Theme.Accent;
            update.Text = string.Format(L.UpdateAvail, Updater.LatestVersion);
            update.Visibility = Visibility.Visible;
        }

        public void UpdateFailed() { ShowUpdate(); }

        void RefreshStats()
        {
            stats.Text = on ? string.Format(L.StatsLine, Engine.ActiveConnections, UI.FormatBytes(Engine.BytesTotal)) : "";
            stats.Visibility = on ? Visibility.Visible : Visibility.Hidden;
        }
    }

    class TrayMenu : Window
    {
        readonly StackPanel list = new StackPanel();
        bool closing;

        void SafeClose() { if (closing) return; closing = true; Close(); }

        public TrayMenu()
        {
            UI.Chrome(this, 0);
            ShowInTaskbar = false; Topmost = true;
            SizeToContent = SizeToContent.WidthAndHeight;
            Background = Theme.Dark ? Theme.Hex("#2C2C2C") : Theme.Hex("#F9F9F9");
            list.Margin = new Thickness(3);
            list.MinWidth = 150;
            Border frame = new Border(); frame.BorderBrush = Theme.Frame; frame.BorderThickness = new Thickness(1); frame.Child = list;
            Content = frame;
            Closing += (s, e) => closing = true;
            Deactivated += (s, e) => SafeClose();
            KeyDown += (s, e) => { if (e.Key == Key.Escape) SafeClose(); };
        }

        public void Add(string glyph, string text, bool bold, Action click)
        {
            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(22) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            TextBlock ic = UI.Glyph(glyph, 12, Theme.Text); ic.HorizontalAlignment = HorizontalAlignment.Left;
            g.Children.Add(ic);
            TextBlock t = UI.T(text, 12, Theme.Text, bold ? FontWeights.SemiBold : FontWeights.Normal);
            t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new Thickness(0, 0, 10, 1);
            Grid.SetColumn(t, 1); g.Children.Add(t);
            Border b = new Border(); b.Height = 26; b.CornerRadius = new CornerRadius(4); b.Padding = new Thickness(8, 0, 8, 0);
            b.Background = Brushes.Transparent; b.Child = g;
            b.MouseEnter += (s, e) => b.Background = Theme.Hover;
            b.MouseLeave += (s, e) => b.Background = Brushes.Transparent;
            b.MouseLeftButtonUp += (s, e) => { SafeClose(); Dispatcher.BeginInvoke(click); };
            list.Children.Add(b);
        }

        public void AddSeparator()
        {
            Border sep = new Border(); sep.Height = 1; sep.Margin = new Thickness(4, 3, 4, 3); sep.Background = Theme.Frame;
            list.Children.Add(sep);
        }

        public void ShowAtCursor()
        {
            double scale;
            using (System.Drawing.Graphics gr = System.Drawing.Graphics.FromHwnd(IntPtr.Zero)) scale = gr.DpiX / 96.0;
            System.Drawing.Point cur = System.Windows.Forms.Cursor.Position;
            double cx = cur.X / scale, cy = cur.Y / scale;
            Opacity = 0; Left = -10000; Top = -10000;
            Show(); UpdateLayout();
            Rect wa = SystemParameters.WorkArea;
            double x = cx - ActualWidth, y = cy - ActualHeight;
            if (x < wa.Left) x = cx;
            if (y < wa.Top) y = cy;
            if (x + ActualWidth > wa.Right) x = wa.Right - ActualWidth;
            if (y + ActualHeight > wa.Bottom) y = wa.Bottom - ActualHeight;
            Left = x; Top = y; Opacity = 1;
            Activate();
        }
    }
}
