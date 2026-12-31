using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace TimerOff2
{
    // Палитра (современная тёмная тема)
    internal static class Pal
    {
        public static readonly Color Bg          = Color.FromArgb(0x0F, 0x12, 0x18);
        public static readonly Color Card        = Color.FromArgb(0x17, 0x1C, 0x26);
        public static readonly Color CardBorder  = Color.FromArgb(0x26, 0x2E, 0x3D);
        public static readonly Color Field       = Color.FromArgb(0x10, 0x14, 0x1C);
        public static readonly Color Text        = Color.FromArgb(0xEE, 0xF2, 0xF8);
        public static readonly Color TextDim     = Color.FromArgb(0x8A, 0x93, 0xA6);
        public static readonly Color TextFaint   = Color.FromArgb(0x5D, 0x66, 0x78);
        public static readonly Color Accent      = Color.FromArgb(0x4C, 0x7D, 0xFF);
        public static readonly Color AccentHover = Color.FromArgb(0x63, 0x8D, 0xFF);
        public static readonly Color Red         = Color.FromArgb(0xE5, 0x48, 0x4D);
        public static readonly Color RedHover    = Color.FromArgb(0xF0, 0x5A, 0x5F);
        public static readonly Color Green       = Color.FromArgb(0x30, 0xA4, 0x6C);
        public static readonly Color GreenHover  = Color.FromArgb(0x3A, 0xB8, 0x7A);
        public static readonly Color Orange      = Color.FromArgb(0xFF, 0xA2, 0x4D);
        public static readonly Color OrangeHover = Color.FromArgb(0xFF, 0xB2, 0x66);
        public static readonly Color Chip        = Color.FromArgb(0x1E, 0x25, 0x32);
        public static readonly Color ChipHover   = Color.FromArgb(0x28, 0x31, 0x42);
        public static readonly Color ChipText    = Color.FromArgb(0xC7, 0xD0, 0xE0);
        public static readonly Color RingTrack   = Color.FromArgb(0x23, 0x2B, 0x3A);
        public static readonly Color DisabledBg  = Color.FromArgb(0x1A, 0x1F, 0x29);
        public static readonly Color DisabledText= Color.FromArgb(0x56, 0x5F, 0x70);

        public static Color Darken(Color c, float f)
        {
            return Color.FromArgb(c.A, (int)(c.R * f), (int)(c.G * f), (int)(c.B * f));
        }
    }

    // Масштабирование под DPI + шрифты в пикселях
    internal static class Ui
    {
        public static float S96 = 1.0f;
        private static bool _scaled;

        [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr hdc);
        [DllImport("gdi32.dll")]  private static extern int GetDeviceCaps(IntPtr hdc, int index);

        public static void InitScale()
        {
            if (_scaled) return;
            _scaled = true;
            float dpi = 96f;
            try
            {
                IntPtr hdc = GetDC(IntPtr.Zero);
                if (hdc != IntPtr.Zero)
                {
                    int v = GetDeviceCaps(hdc, 90); // LOGPIXELSY
                    ReleaseDC(IntPtr.Zero, hdc);
                    if (v > 0) dpi = v;
                }
            }
            catch { }
            if (dpi < 90f) dpi = 90f;
            if (dpi > 300f) dpi = 300f;
            S96 = dpi / 96f;
        }

        public static int S(int v)
        {
            InitScale();
            return (int)Math.Round(v * S96);
        }

        public static Font F(string family, float px, FontStyle style)
        {
            InitScale();
            return new Font(family, px * S96, style, GraphicsUnit.Pixel);
        }

        public static readonly string UI    = "Segoe UI";
        public static readonly string UIBold= "Segoe UI Semibold";
    }

    internal static class RoundedShape
    {
        public static GraphicsPath Path(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = radius * 2;
            if (d <= 1 || r.Width <= 1 || r.Height <= 1)
            {
                p.AddRectangle(r);
                return p;
            }
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    // Скруглённая карточка
    internal class CardPanel : Panel
    {
        public int Radius = 14;
        public Color BorderColor = Color.Empty;
        public bool ClipCorners = false;

        public CardPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (ClipCorners) ApplyRegion();
        }

        public void ApplyRegion()
        {
            if (!ClipCorners || Width <= 0 || Height <= 0) return;
            GraphicsPath p = RoundedShape.Path(new Rectangle(0, 0, Width, Height), Radius);
            Region r = new Region(p);
            p.Dispose();
            Region = r;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentBg = (Parent != null) ? Parent.BackColor : Pal.Bg;
            using (SolidBrush b = new SolidBrush(parentBg))
                g.FillRectangle(b, ClientRectangle);

            Rectangle r = new Rectangle(0, 0, Width, Height);
            if (BorderColor != Color.Empty) r = Rectangle.Inflate(r, -1, -1);
            using (GraphicsPath p = RoundedShape.Path(r, Radius))
            {
                using (SolidBrush b = new SolidBrush(BackColor))
                    g.FillPath(b, p);
                if (BorderColor != Color.Empty)
                {
                    using (Pen pen = new Pen(BorderColor, 1f))
                        g.DrawPath(pen, p);
                }
            }
        }
    }

    // Логотип: скруглённый квадрат с символом питания
    internal class LogoPanel : CardPanel
    {
        public Color GlyphColor = Pal.Accent;

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float penW = (float)(Width * 0.085);
            using (Pen pen = new Pen(GlyphColor, penW))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                float pad = Width * 0.24f;
                RectangleF ar = new RectangleF(pad, pad, Width - 2 * pad, Height - 2 * pad);
                g.DrawArc(pen, ar, 300f, 300f);
                float cx = Width / 2f;
                g.DrawLine(pen, cx, Height * 0.20f, cx, Height * 0.52f);
            }
        }
    }

    // Кнопка с собственной отрисовкой
    internal class RoundButton : Button
    {
        public int Radius = 12;
        public Color BaseColor = Pal.Chip;
        public Color HoverColor = Pal.ChipHover;
        public Color NormalTextColor = Pal.Text;
        public bool GlyphPower = false;

        private bool _hover;
        private bool _press;

        public RoundButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Color.Transparent;
            ForeColor = Pal.Text;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true;  Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _press = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _press = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _press = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color bg, tc;
            if (!Enabled)
            {
                bg = Pal.DisabledBg;
                tc = Pal.DisabledText;
            }
            else
            {
                tc = NormalTextColor;
                if (_press) bg = Pal.Darken(BaseColor, 0.82f);
                else if (_hover) bg = HoverColor;
                else bg = BaseColor;
            }

            Rectangle r = new Rectangle(0, 0, Width, Height);
            using (GraphicsPath p = RoundedShape.Path(r, Radius))
            {
                using (SolidBrush b = new SolidBrush(bg))
                    g.FillPath(b, p);
                if (Enabled && Focused)
                {
                    using (Pen pen = new Pen(Pal.AccentHover, 1.6f))
                        g.DrawPath(pen, p);
                }
            }

            if (string.IsNullOrEmpty(Text)) return;

            Size ts = TextRenderer.MeasureText(g, Text, Font);
            int glyphW = 0;
            int gs = (int)(Height * 0.34);
            if (GlyphPower) glyphW = gs + Ui.S(10);

            int totalW = ts.Width + glyphW;
            int x = (Width - totalW) / 2;
            int y = (Height - ts.Height) / 2;

            if (GlyphPower)
            {
                Rectangle box = new Rectangle(x, (Height - gs) / 2, gs, gs);
                DrawPowerGlyph(g, box, tc, (float)(gs * 0.10));
                x += glyphW;
            }

            Rectangle tr = new Rectangle(x, y, ts.Width, ts.Height);
            TextRenderer.DrawText(g, Text, Font, tr, tc,
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding |
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine);
        }

        public static void DrawPowerGlyph(Graphics g, Rectangle box, Color color, float penW)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen pen = new Pen(color, penW))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                float pad = box.Width * 0.14f;
                RectangleF ar = new RectangleF(box.X + pad, box.Y + pad,
                                              box.Width - 2 * pad, box.Height - 2 * pad);
                g.DrawArc(pen, ar, 300f, 300f);
                float cx = box.X + box.Width / 2f;
                g.DrawLine(pen, cx, box.Y + box.Height * 0.10f, cx, box.Y + box.Height * 0.48f);
            }
        }
    }

    // Большой дисплей: кольцо прогресса + цифры + подпись
    internal class TimerDisplay : Control
    {
        public string MainText = "00:00:00";
        public string Caption = "";
        public double Progress = -1;      // -1 = не запущено; 0..1 = доля остатка
        public Color RingColor = Pal.Accent;
        public Color DigitsColor = Pal.Text;

        private Font _digitsFont;
        private Font _captionFont;

        public TimerDisplay()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Pal.Bg;
            RebuildFonts();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            RebuildFonts();
        }

        private int RingDiameter()
        {
            return Math.Min(Width - Ui.S(56), Height - Ui.S(58));
        }

        private void RebuildFonts()
        {
            int d = RingDiameter();
            if (d <= 10) return;
            float px = d * 0.19f;
            if (_digitsFont != null) _digitsFont.Dispose();
            _digitsFont = new Font(Ui.UIBold, px, FontStyle.Regular, GraphicsUnit.Pixel);
            // подбираем размер, чтобы текст гарантированно помещался внутрь кольца
            int inner = d - Ui.S(9) * 2 - Ui.S(10);
            using (Graphics g = CreateGraphics())
            {
                int guard = 0;
                while (guard < 40)
                {
                    guard++;
                    Size sz = TextRenderer.MeasureText(g, "00:00:00", _digitsFont);
                    if (sz.Width <= inner) break;
                    px *= 0.94f;
                    _digitsFont.Dispose();
                    _digitsFont = new Font(Ui.UIBold, px, FontStyle.Regular, GraphicsUnit.Pixel);
                }
            }
            if (_captionFont != null) _captionFont.Dispose();
            _captionFont = Ui.F(Ui.UI, 12.5f, FontStyle.Regular);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // фон и карточка
            using (SolidBrush b = new SolidBrush(Pal.Bg))
                g.FillRectangle(b, ClientRectangle);
            Rectangle card = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = RoundedShape.Path(card, Ui.S(16)))
            {
                using (SolidBrush bb = new SolidBrush(Pal.Card))
                    g.FillPath(bb, p);
                using (Pen pen = new Pen(Pal.CardBorder, 1f))
                    g.DrawPath(pen, p);
            }

            int d = RingDiameter();
            if (d <= 10) return;

            int topPad = Ui.S(14);
            int ringX = (Width - d) / 2;
            int ringY = topPad;
            Rectangle ringRect = new Rectangle(ringX, ringY, d, d);
            int thick = Ui.S(9);

            // дорожка кольца
            using (Pen track = new Pen(Pal.RingTrack, thick))
                g.DrawEllipse(track, ringRect);

            // дуга прогресса
            if (Progress >= 0)
            {
                double frac = Progress;
                if (frac < 0) frac = 0;
                if (frac > 1) frac = 1;
                float sweep = (float)(360.0 * frac);
                if (sweep > 1f)
                {
                    using (Pen arc = new Pen(RingColor, thick))
                    {
                        arc.StartCap = LineCap.Round;
                        arc.EndCap = LineCap.Round;
                        g.DrawArc(arc, ringRect, -90f, sweep);
                    }
                }
            }

            // цифры
            if (_digitsFont != null)
            {
                Size ds = TextRenderer.MeasureText(g, MainText, _digitsFont);
                Rectangle dr = new Rectangle(ringX, ringY + (d - ds.Height) / 2, d, ds.Height);
                TextRenderer.DrawText(g, MainText, _digitsFont, dr, DigitsColor,
                    TextFormatFlags.NoPrefix | TextFormatFlags.HorizontalCenter |
                    TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }

            // подпись
            if (!string.IsNullOrEmpty(Caption) && _captionFont != null)
            {
                Rectangle cr = new Rectangle(Ui.S(12), ringY + d + Ui.S(10), Width - Ui.S(24), Ui.S(24));
                TextRenderer.DrawText(g, Caption, _captionFont, cr, Pal.TextDim,
                    TextFormatFlags.NoPrefix | TextFormatFlags.HorizontalCenter |
                    TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
        }
    }

    public class MainForm : Form
    {
        private enum State { Idle, Running }

        // элементы управления
        private TimerDisplay _display;
        private RoundButton _offButton, _cancelButton, _segTimeButton, _segTimerButton;
        private TextBox _timeText;
        private RoundButton _timeMinus, _timePlus;
        private Label _timeHint;
        private RoundButton _durMinus, _durPlus;
        private Label _durText, _durHint;
        private FlowLayoutPanel _chips;
        private Label _statusLabel;
        private CardPanel _segCard, _inputCard;
        private Timer _tick;

        // состояние
        private State _state = State.Idle;
        private bool _timerMode = true;          // true = обратный отсчёт, false = точное время
        private int _durationMin = 1;            // длительность отсчёта (мин); по умолчанию 00:01:00
        private int _stepMinutes = 1;            // шаг кнопок +/− (мин), задаётся выбранным чипом
        private DateTime _deadline;
        private double _totalSeconds;
        private int _timeHours = -1, _timeMinutes = -1; // последний валидный ввод
        private readonly RoundButton[] _chipsArray = new RoundButton[9];

        private const int MIN_DURATION = 1;
        private const int MAX_DURATION = 48 * 60; // 48 часов

        private static readonly int[] PRESETS = new int[] { 1, 5, 10, 15, 30, 60, 120, 240, 480 };
        private static readonly string[] PRESET_LABELS = new string[]
            { "1м", "5м", "10м", "15м", "30м", "1ч", "2ч", "4ч", "8ч" };

        public MainForm()
        {
            Ui.InitScale();
            Text = "TimerOff 2";
            BackColor = Pal.Bg;
            ForeColor = Pal.Text;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(Ui.S(480), Ui.S(700));
            KeyPreview = true;
            DoubleBuffered = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { }

            BuildHeader();
            BuildDisplay();
            BuildSegments();
            BuildInputs();
            BuildButtons();
            BuildFooter();

            // карточки должны лежать ПОД своими содержимым
            _segCard.SendToBack();
            _inputCard.SendToBack();

            // значения по умолчанию: 1 минута, предлагаемое время = сейчас + 1 минута
            DateTime proposed = DateTime.Now.AddMinutes(1);
            _timeHours = proposed.Hour;
            _timeMinutes = proposed.Minute;
            UpdateTimeText();
            UpdateDurationUi();
            ApplyModeUi();
            SetStateUi(State.Idle, "Готово. Нажмите красную кнопку OFF, чтобы запустить отсчёт.");

            _tick = new Timer();
            _tick.Interval = 250;
            _tick.Tick += OnTick;
            _tick.Start();
        }

        // ---------- построение интерфейса ----------

        private void BuildHeader()
        {
            LogoPanel logo = new LogoPanel();
            logo.Bounds = new Rectangle(Ui.S(24), Ui.S(18), Ui.S(44), Ui.S(44));
            logo.BackColor = Color.FromArgb(0x1B, 0x22, 0x30);
            logo.Radius = Ui.S(12);
            Controls.Add(logo);

            Label title = new Label();
            title.AutoSize = true;
            title.Location = new Point(Ui.S(80), Ui.S(16));
            title.ForeColor = Pal.Text;
            title.BackColor = Pal.Bg;
            title.Font = Ui.F(Ui.UIBold, 19f, FontStyle.Regular);
            title.Text = "TimerOff 2";
            Controls.Add(title);

            Label subtitle = new Label();
            subtitle.AutoSize = true;
            subtitle.Location = new Point(Ui.S(81), Ui.S(42));
            subtitle.ForeColor = Pal.TextDim;
            subtitle.BackColor = Pal.Bg;
            subtitle.Font = Ui.F(Ui.UI, 12f, FontStyle.Regular);
            subtitle.Text = "таймер выключения компьютера";
            Controls.Add(subtitle);
        }

        private void BuildDisplay()
        {
            _display = new TimerDisplay();
            _display.Bounds = new Rectangle(Ui.S(24), Ui.S(72), Ui.S(432), Ui.S(244));
            Controls.Add(_display);
        }

        private void BuildSegments()
        {
            CardPanel segCard = new CardPanel();
            _segCard = segCard;
            segCard.Bounds = new Rectangle(Ui.S(24), Ui.S(326), Ui.S(432), Ui.S(44));
            segCard.BackColor = Pal.Card;
            segCard.BorderColor = Pal.CardBorder;
            segCard.Radius = Ui.S(12);
            Controls.Add(segCard);

            _segTimeButton = new RoundButton();
            _segTimeButton.Text = "Точное время";
            _segTimeButton.Bounds = new Rectangle(Ui.S(27), Ui.S(329), Ui.S(210), Ui.S(38));
            _segTimeButton.Radius = Ui.S(10);
            _segTimeButton.Font = Ui.F(Ui.UIBold, 13f, FontStyle.Regular);
            _segTimeButton.Click += delegate { SetMode(false); };
            Controls.Add(_segTimeButton);

            _segTimerButton = new RoundButton();
            _segTimerButton.Text = "Обратный отсчёт";
            _segTimerButton.Bounds = new Rectangle(Ui.S(243), Ui.S(329), Ui.S(210), Ui.S(38));
            _segTimerButton.Radius = Ui.S(10);
            _segTimerButton.Font = Ui.F(Ui.UIBold, 13f, FontStyle.Regular);
            _segTimerButton.Click += delegate { SetMode(true); };
            Controls.Add(_segTimerButton);
        }

        private void BuildInputs()
        {
            CardPanel inputCard = new CardPanel();
            _inputCard = inputCard;
            inputCard.Bounds = new Rectangle(Ui.S(24), Ui.S(380), Ui.S(432), Ui.S(150));
            inputCard.BackColor = Pal.Card;
            inputCard.BorderColor = Pal.CardBorder;
            inputCard.Radius = Ui.S(14);
            Controls.Add(inputCard);

            // --- точное время ---
            FieldBox tbBox = new FieldBox();
            tbBox.Bounds = new Rectangle(Ui.S(192), Ui.S(410), Ui.S(96), Ui.S(40));
            tbBox.BackColor = Pal.Field;
            tbBox.BorderColor = Pal.CardBorder;
            tbBox.Radius = Ui.S(9);
            tbBox.ClipCorners = true;
            Controls.Add(tbBox);
            _timeBoxRef = tbBox;

            _timeText = new TextBox();
            _timeText.BorderStyle = BorderStyle.None;
            _timeText.BackColor = Pal.Field;
            _timeText.ForeColor = Pal.Text;
            _timeText.Font = Ui.F(Ui.UI, 20f, FontStyle.Regular);
            _timeText.TextAlign = HorizontalAlignment.Center;
            _timeText.MaxLength = 5;
            _timeText.Dock = DockStyle.Fill;
            tbBox.Controls.Add(_timeText);
            _timeText.KeyDown += OnTimeKeyDown;
            _timeText.Leave += delegate { CommitTimeText(); };

            _timeMinus = MakeStepButton("−", new Rectangle(Ui.S(144), Ui.S(410), Ui.S(40), Ui.S(40)), delegate { StepTime(-1); });
            _timePlus  = MakeStepButton("+", new Rectangle(Ui.S(296), Ui.S(410), Ui.S(40), Ui.S(40)), delegate { StepTime(1); });

            _timeHint = new Label();
            _timeHint.Bounds = new Rectangle(Ui.S(24), Ui.S(482), Ui.S(432), Ui.S(24));
            _timeHint.BackColor = Pal.Card;
            _timeHint.ForeColor = Pal.TextDim;
            _timeHint.Font = Ui.F(Ui.UI, 12.5f, FontStyle.Regular);
            _timeHint.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(_timeHint);

            // --- обратный отсчёт ---
            _durMinus = MakeStepButton("−", new Rectangle(Ui.S(120), Ui.S(392), Ui.S(40), Ui.S(40)), delegate { StepDuration(-1); });
            _durPlus  = MakeStepButton("+", new Rectangle(Ui.S(320), Ui.S(392), Ui.S(40), Ui.S(40)), delegate { StepDuration(1); });

            _durText = new Label();
            _durText.Bounds = new Rectangle(Ui.S(168), Ui.S(392), Ui.S(144), Ui.S(40));
            _durText.BackColor = Pal.Card;
            _durText.ForeColor = Pal.Text;
            _durText.Font = Ui.F(Ui.UIBold, 24f, FontStyle.Regular);
            _durText.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(_durText);

            _durHint = new Label();
            _durHint.Bounds = new Rectangle(Ui.S(24), Ui.S(482), Ui.S(432), Ui.S(24));
            _durHint.BackColor = Pal.Card;
            _durHint.ForeColor = Pal.TextDim;
            _durHint.Font = Ui.F(Ui.UI, 12.5f, FontStyle.Regular);
            _durHint.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(_durHint);

            _chips = new FlowLayoutPanel();
            _chips.Bounds = new Rectangle(Ui.S(30), Ui.S(440), Ui.S(420), Ui.S(36));
            _chips.BackColor = Pal.Card;
            _chips.FlowDirection = FlowDirection.LeftToRight;
            _chips.WrapContents = false;
            _chips.Margin = new Padding(0);
            Controls.Add(_chips);

            for (int i = 0; i < PRESETS.Length; i++)
            {
                RoundButton chip = new RoundButton();
                chip.Text = PRESET_LABELS[i];
                chip.Size = new Size(Ui.S(42), Ui.S(28));
                chip.Margin = new Padding(Ui.S(2), Ui.S(3), Ui.S(2), Ui.S(2));
                chip.Radius = Ui.S(8);
                chip.Font = Ui.F(Ui.UIBold, 12f, FontStyle.Regular);
                chip.BaseColor = Pal.Chip;
                chip.HoverColor = Pal.ChipHover;
                chip.NormalTextColor = Pal.ChipText;
                int preset = PRESETS[i];
                // чип выбирает ТОЛЬКО шаг для +/− и подсвечивается; значение таймера не меняет
                chip.Click += delegate { _stepMinutes = preset; UpdateDurationUi(); };
                _chipsArray[i] = chip;
                _chips.Controls.Add(chip);
            }
        }

        private RoundButton MakeStepButton(string text, Rectangle bounds, EventHandler onClick)
        {
            RoundButton b = new RoundButton();
            b.Text = text;
            b.Bounds = bounds;
            b.Radius = Ui.S(12);
            b.Font = Ui.F(Ui.UIBold, 17f, FontStyle.Regular);
            b.BaseColor = Pal.Chip;
            b.HoverColor = Pal.ChipHover;
            b.NormalTextColor = Pal.ChipText;
            b.Click += onClick;
            Controls.Add(b);
            return b;
        }

        private void BuildButtons()
        {
            _offButton = new RoundButton();
            _offButton.Text = "OFF";
            _offButton.Bounds = new Rectangle(Ui.S(24), Ui.S(542), Ui.S(210), Ui.S(64));
            _offButton.Radius = Ui.S(14);
            _offButton.Font = Ui.F(Ui.UIBold, 19f, FontStyle.Regular);
            _offButton.BaseColor = Pal.Orange;
            _offButton.HoverColor = Pal.OrangeHover;
            _offButton.NormalTextColor = Color.White;
            _offButton.GlyphPower = true;
            _offButton.Click += delegate { StartCountdown(); };
            Controls.Add(_offButton);

            _cancelButton = new RoundButton();
            _cancelButton.Text = "CANCEL";
            _cancelButton.Bounds = new Rectangle(Ui.S(246), Ui.S(542), Ui.S(210), Ui.S(64));
            _cancelButton.Radius = Ui.S(14);
            _cancelButton.Font = Ui.F(Ui.UIBold, 15f, FontStyle.Regular);
            _cancelButton.BaseColor = Pal.Red;
            _cancelButton.HoverColor = Pal.RedHover;
            _cancelButton.NormalTextColor = Color.White;
            _cancelButton.Click += delegate { CancelShutdown(); };
            Controls.Add(_cancelButton);
        }

        private void BuildFooter()
        {
            _statusLabel = new Label();
            _statusLabel.Bounds = new Rectangle(Ui.S(24), Ui.S(616), Ui.S(432), Ui.S(22));
            _statusLabel.BackColor = Pal.Bg;
            _statusLabel.ForeColor = Pal.TextDim;
            _statusLabel.Font = Ui.F(Ui.UI, 12.5f, FontStyle.Regular);
            _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(_statusLabel);

            Label footnote = new Label();
            footnote.Bounds = new Rectangle(Ui.S(24), Ui.S(644), Ui.S(432), Ui.S(40));
            footnote.BackColor = Pal.Bg;
            footnote.ForeColor = Pal.TextFaint;
            footnote.Font = Ui.F(Ui.UI, 11f, FontStyle.Regular);
            footnote.TextAlign = ContentAlignment.TopCenter;
            footnote.Text = "Принудительное выключение Windows (shutdown /s /f): сработает,\r\n" +
                            "даже если закрыть это окно. Отмена — только кнопка CANCEL.";
            Controls.Add(footnote);
        }

        // FieldBox — отдельный класс не нужен, используем CardPanel с Region
        private class FieldBox : CardPanel { }

        // ---------- режимы и ввод ----------

        private void SetMode(bool timerMode)
        {
            if (_state == State.Running) return;
            _timerMode = timerMode;
            ApplyModeUi();
        }

        private void ApplyModeUi()
        {
            // сегменты
            if (_timerMode)
            {
                _segTimerButton.BaseColor = Pal.Accent;
                _segTimerButton.HoverColor = Pal.AccentHover;
                _segTimerButton.NormalTextColor = Color.White;
                _segTimeButton.BaseColor = Pal.Card;
                _segTimeButton.HoverColor = Color.FromArgb(0x1E, 0x25, 0x32);
                _segTimeButton.NormalTextColor = Pal.TextDim;
            }
            else
            {
                _segTimeButton.BaseColor = Pal.Accent;
                _segTimeButton.HoverColor = Pal.AccentHover;
                _segTimeButton.NormalTextColor = Color.White;
                _segTimerButton.BaseColor = Pal.Card;
                _segTimerButton.HoverColor = Color.FromArgb(0x1E, 0x25, 0x32);
                _segTimerButton.NormalTextColor = Pal.TextDim;
            }
            _segTimerButton.Invalidate();
            _segTimeButton.Invalidate();

            // видимость полей ввода
            bool showTime = !_timerMode;
            _timeText.Visible = showTime;
            _timeMinus.Visible = showTime;
            _timePlus.Visible = showTime;
            _timeHint.Visible = showTime;
            _durMinus.Visible = !showTime;
            _durPlus.Visible = !showTime;
            _durText.Visible = !showTime;
            _durHint.Visible = !showTime;
            _chips.Visible = !showTime;

            // поле с точным временем — это CardPanel, его скрываем через Parent Controls
            // (см. поле _timeBox ниже)
            if (_timeBox != null) _timeBox.Visible = showTime;

            UpdateDurationUi();
            UpdateTimeHint();
            OnTick(null, null);
        }

        private Control _timeBoxRef;
        private CardPanel _timeBox
        {
            get { return _timeBoxRef as CardPanel; }
        }

        private void StepTime(int deltaMinutes)
        {
            CommitTimeText();
            int total = _timeHours * 60 + _timeMinutes + deltaMinutes;
            total %= (24 * 60);
            if (total < 0) total += 24 * 60;
            _timeHours = total / 60;
            _timeMinutes = total % 60;
            UpdateTimeText();
            UpdateTimeHint();
            OnTick(null, null);
        }

        private void OnTimeKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Up) { StepTime(1); e.Handled = true; }
            else if (e.KeyCode == Keys.Down) { StepTime(-1); e.Handled = true; }
        }

        private void CommitTimeText()
        {
            int h, m;
            if (TryParseTime(_timeText.Text, out h, out m))
            {
                _timeHours = h;
                _timeMinutes = m;
            }
            UpdateTimeText();
            UpdateTimeHint();
            OnTick(null, null);
        }

        private static bool TryParseTime(string s, out int h, out int m)
        {
            h = -1; m = -1;
            if (string.IsNullOrEmpty(s)) return false;
            string[] parts = s.Split(':');
            if (parts.Length != 2) return false;
            int hh, mm;
            if (!int.TryParse(parts[0], out hh)) return false;
            if (!int.TryParse(parts[1], out mm)) return false;
            if (hh < 0 || hh > 23 || mm < 0 || mm > 59) return false;
            h = hh; m = mm;
            return true;
        }

        private void UpdateTimeText()
        {
            if (_timeHours < 0) { _timeHours = 0; _timeMinutes = 0; }
            _timeText.Text = _timeHours.ToString("00") + ":" + _timeMinutes.ToString("00");
        }

        private DateTime ResolveTimeTarget()
        {
            int h = _timeHours, m = _timeMinutes;
            if (h < 0) h = 0;
            if (m < 0) m = 0;
            DateTime t = DateTime.Today.AddHours(h).AddMinutes(m);
            if (t <= DateTime.Now) t = t.AddDays(1);
            return t;
        }

        private void UpdateTimeHint()
        {
            if (_timeHint == null) return;
            DateTime t = ResolveTimeTarget();
            string day = (t.Date == DateTime.Today) ? "сегодня" : "завтра";
            _timeHint.Text = "выключение " + day + " в " + t.ToString("HH:mm");
        }

        private void StepDuration(int direction)
        {
            SetDuration(_durationMin + direction * _stepMinutes);
        }

        private void SetDuration(int minutes)
        {
            if (minutes < MIN_DURATION) minutes = MIN_DURATION;
            if (minutes > MAX_DURATION) minutes = MAX_DURATION;
            _durationMin = minutes;
            UpdateDurationUi();
            OnTick(null, null);
        }

        private void UpdateDurationUi()
        {
            if (_durText == null) return;
            _durText.Text = FormatHms(TimeSpan.FromMinutes(_durationMin));
            _durHint.Text = HumanDuration(_durationMin) + " после нажатия OFF";
            for (int i = 0; i < _chipsArray.Length; i++)
            {
                RoundButton chip = _chipsArray[i];
                if (chip == null) continue;
                if (PRESETS[i] == _stepMinutes)
                {
                    chip.BaseColor = Pal.Accent;
                    chip.HoverColor = Pal.AccentHover;
                    chip.NormalTextColor = Color.White;
                }
                else
                {
                    chip.BaseColor = Pal.Chip;
                    chip.HoverColor = Pal.ChipHover;
                    chip.NormalTextColor = Pal.ChipText;
                }
                chip.Invalidate();
            }
        }

        // ---------- запуск / отмена ----------

        private void StartCountdown()
        {
            if (_state == State.Running) return;

            DateTime target;
            if (_timerMode)
            {
                target = DateTime.Now.AddMinutes(_durationMin);
            }
            else
            {
                CommitTimeText();
                target = ResolveTimeTarget();
            }

            double secs = (target - DateTime.Now).TotalSeconds;
            if (secs < 1) secs = 1;
            int t = (int)Math.Ceiling(secs);

            string err;
            int code = RunShutdown("/s /f /t " + t, out err);
            if (code != 0)
            {
                string msg;
                if (code == 1190) msg = "Системе уже запланировано выключение.";
                else if (code == 1116) msg = "Не удалось выполнить выключение по расписанию.";
                else if (!string.IsNullOrEmpty(err)) msg = err;
                else msg = "Неизвестная ошибка (код " + code + ").";
                _statusLabel.ForeColor = Pal.Red;
                _statusLabel.Text = "Ошибка: " + msg;
                MessageBox.Show(this, "Не удалось запланировать выключение:\n" + msg,
                    "TimerOff 2", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            _deadline = DateTime.Now.AddSeconds(t);
            _totalSeconds = t;
            _state = State.Running;
            SetStateUi(State.Running, "Отсчёт идёт — выключение в " + _deadline.ToString("HH:mm:ss"));
            _statusLabel.ForeColor = Pal.Accent;
            SetInputsEnabled(false);
        }

        private void CancelShutdown()
        {
            if (_state != State.Running) return;
            string err;
            RunShutdown("/a", out err); // ошибка here не важна: главное — сбросить состояние
            _state = State.Idle;
            SetStateUi(State.Idle, "Отменено. Компьютер не будет выключен.");
            _statusLabel.ForeColor = Pal.Green;
            SetInputsEnabled(true);
            OnTick(null, null);
        }

        private void SetInputsEnabled(bool enabled)
        {
            _segTimeButton.Enabled = enabled;
            _segTimerButton.Enabled = enabled;
            _timeText.Enabled = enabled;
            _timeMinus.Enabled = enabled;
            _timePlus.Enabled = enabled;
            _durMinus.Enabled = enabled;
            _durPlus.Enabled = enabled;
            for (int i = 0; i < _chipsArray.Length; i++)
                if (_chipsArray[i] != null) _chipsArray[i].Enabled = enabled;

            // inputs enabled == idle: OFF активен только в покое, CANCEL — только во время отсчёта
            _offButton.Enabled = enabled;
            _cancelButton.Enabled = !enabled;
        }

        private void SetStateUi(State st, string status)
        {
            _offButton.Enabled = (st == State.Idle);
            _cancelButton.Enabled = (st == State.Running);
            if (_statusLabel != null)
            {
                _statusLabel.Text = status;
                if (st == State.Idle && _statusLabel.ForeColor != Pal.Green && _statusLabel.ForeColor != Pal.Red)
                    _statusLabel.ForeColor = Pal.TextDim;
            }
        }

        // ---------- тик ----------

        private void OnTick(object sender, EventArgs e)
        {
            if (_display == null) return;

            if (_state == State.Running)
            {
                TimeSpan rem = _deadline - DateTime.Now;
                if (rem.TotalSeconds <= 0)
                {
                    _display.MainText = "00:00:00";
                    _display.Progress = 0;
                    _display.RingColor = Pal.Red;
                    _display.Caption = "выключение...";
                    _display.Invalidate();
                    return;
                }
                _display.MainText = FormatHms(rem);
                _display.Progress = rem.TotalSeconds / _totalSeconds;
                _display.RingColor = (rem.TotalSeconds <= 10) ? Pal.Red : Pal.Accent;
                _display.Caption = "до выключения";
                _display.Invalidate();
            }
            else
            {
                if (_timerMode)
                {
                    _display.MainText = FormatHms(TimeSpan.FromMinutes(_durationMin));
                    _display.Caption = "нажмите OFF для запуска";
                }
                else
                {
                    DateTime t = ResolveTimeTarget();
                    TimeSpan rem = t - DateTime.Now;
                    _display.MainText = FormatHms(rem);
                    _display.Caption = "до выключения в " + t.ToString("HH:mm");
                    UpdateTimeHint();
                }
                _display.Progress = -1;
                _display.RingColor = Pal.Accent;
                _display.Invalidate();
            }
        }

        // ---------- закрытие ----------

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_state == State.Running)
            {
                DialogResult r = MessageBox.Show(this,
                    "Запланировано выключение компьютера.\n\n" +
                    "«Да» — отменить выключение и закрыть приложение.\n" +
                    "«Нет» — закрыть приложение (выключение произойдёт).\n" +
                    "«Отмена» — остаться в приложении.",
                    "TimerOff 2", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button3);
                if (r == DialogResult.Yes)
                {
                    string err;
                    RunShutdown("/a", out err);
                }
                else if (r == DialogResult.Cancel)
                {
                    e.Cancel = true;
                    return;
                }
            }
            base.OnFormClosing(e);
        }

        // ---------- клавиатура ----------

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                if (ActiveControl == _timeText) { base.OnKeyDown(e); return; }
                if (_state == State.Idle) StartCountdown();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                if (_state == State.Running) CancelShutdown();
                e.Handled = true;
            }
            else
            {
                base.OnKeyDown(e);
            }
        }

        // ---------- утилиты ----------

        private static int RunShutdown(string args, out string error)
        {
            error = "";
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "shutdown.exe";
                psi.Arguments = args;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardError = true;
                psi.RedirectStandardOutput = true;
                using (Process p = Process.Start(psi))
                {
                    string se = p.StandardError.ReadToEnd();
                    string so = p.StandardOutput.ReadToEnd();
                    if (!p.WaitForExit(5000)) { try { p.Kill(); } catch { } error = "shutdown.exe не ответил"; return -1; }
                    string msg = se + so;
                    error = msg.Trim();
                    return p.ExitCode;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return -1;
            }
        }

        private static string FormatHms(TimeSpan ts)
        {
            if (ts < TimeSpan.Zero) ts = TimeSpan.Zero;
            int total = (int)Math.Ceiling(ts.TotalSeconds);
            int h = total / 3600;
            int m = (total % 3600) / 60;
            int s = total % 60;
            return h.ToString("00") + ":" + m.ToString("00") + ":" + s.ToString("00");
        }

        private static string Plural(int n, string one, string few, string many)
        {
            int c = n % 100;
            if (c >= 11 && c <= 14) return many;
            int d = n % 10;
            if (d == 1) return one;
            if (d >= 2 && d <= 4) return few;
            return many;
        }

        private static string HumanDuration(int minutes)
        {
            if (minutes < 60)
                return "через " + minutes + " " + Plural(minutes, "минуту", "минуты", "минут");
            int h = minutes / 60;
            int m = minutes % 60;
            string s = "через " + h + " " + Plural(h, "час", "часа", "часов");
            if (m > 0) s += " " + m + " " + Plural(m, "минуту", "минуты", "минут");
            return s;
        }

        // ---------- тёмная рамка заголовка (Win10/11) ----------

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyDarkTitle();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ApplyDarkTitle();
            try { BeginInvoke(new MethodInvoker(ApplyDarkTitle)); } catch { }
        }

        private void ApplyDarkTitle()
        {
            try
            {
                if (!IsHandleCreated) return;
                int useDark = 1;
                int attr = 20; // DWMWA_USE_IMMERSIVE_DARK_MODE (Win11 / Win10 20H1+)
                int res = DwmSetWindowAttribute(Handle, attr, ref useDark, 4);
                if (res != 0)
                {
                    attr = 19; // старый номер атрибута (ранние сборки Win10)
                    DwmSetWindowAttribute(Handle, attr, ref useDark, 4);
                }
            }
            catch { }
        }
    }

    internal static class Program
    {
        private const string MutexName = "TimerOff2_SingleInstance_Mutex";

        [DllImport("user32.dll")] private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);

        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (System.Threading.Mutex mutex = new System.Threading.Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    IntPtr h = FindWindow(null, "TimerOff 2");
                    if (h != IntPtr.Zero)
                    {
                        ShowWindow(h, 9); // SW_RESTORE
                        SetForegroundWindow(h);
                    }
                    else
                    {
                        MessageBox.Show("TimerOff 2 уже запущен.", "TimerOff 2",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }
    }
}