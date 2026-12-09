using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Module5.Dice
{
    // Нарисованная грань кубика: белый квадрат со скруглёнными углами и точки.
    public class DiceBox : Control
    {
        int value = 1;

        public int Value
        {
            get { return value; }
            set
            {
                this.value = Math.Max(1, Math.Min(6, value));
                Invalidate();
            }
        }

        public DiceBox()
        {
            Size = new Size(90, 90);
            DoubleBuffered = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle rect = new Rectangle(2, 2, Width - 5, Height - 5);
            int radius = 14;

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
                path.AddArc(rect.Right - radius, rect.Y, radius, radius, 270, 90);
                path.AddArc(rect.Right - radius, rect.Bottom - radius, radius, radius, 0, 90);
                path.AddArc(rect.X, rect.Bottom - radius, radius, radius, 90, 90);
                path.CloseFigure();

                using (SolidBrush brush = new SolidBrush(Color.White))
                using (Pen pen = new Pen(Color.FromArgb(70, 70, 70), 2f))
                {
                    g.FillPath(brush, path);
                    g.DrawPath(pen, path);
                }
            }

            int left = rect.Left + 18;
            int right = rect.Right - 18;
            int top = rect.Top + 18;
            int bottom = rect.Bottom - 18;
            int middleX = rect.Left + rect.Width / 2;
            int middleY = rect.Top + rect.Height / 2;

            Point[] points;

            switch (value)
            {
                case 1:
                    points = new Point[] { new Point(middleX, middleY) };
                    break;
                case 2:
                    points = new Point[] { new Point(left, top), new Point(right, bottom) };
                    break;
                case 3:
                    points = new Point[] { new Point(left, top), new Point(middleX, middleY), new Point(right, bottom) };
                    break;
                case 4:
                    points = new Point[] { new Point(left, top), new Point(right, top), new Point(left, bottom), new Point(right, bottom) };
                    break;
                case 5:
                    points = new Point[] { new Point(left, top), new Point(right, top), new Point(middleX, middleY), new Point(left, bottom), new Point(right, bottom) };
                    break;
                default:
                    points = new Point[] { new Point(left, top), new Point(right, top), new Point(left, middleY), new Point(right, middleY), new Point(left, bottom), new Point(right, bottom) };
                    break;
            }

            using (SolidBrush brush = new SolidBrush(Color.FromArgb(30, 30, 30)))
            {
                foreach (Point point in points)
                {
                    g.FillEllipse(brush, point.X - 6, point.Y - 6, 12, 12);
                }
            }
        }
    }
}
