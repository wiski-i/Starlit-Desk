using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace SnowDesk
{
    internal static class FactoryArt
    {
        private static readonly Brush Black = Ink(15, 22, 27), Side = Ink(28, 39, 45), Steel = Ink(124, 147, 149);
        private static readonly Brush Roof = Ink(76, 98, 104), DarkSteel = Ink(62, 82, 86), Blade = Ink(186, 204, 193);
        private static readonly Brush Brass = Ink(202, 149, 81), Copper = Ink(131, 78, 54), White = Ink(233, 238, 223);
        private static readonly Brush Green = Ink(150, 226, 178), Idle = Ink(67, 108, 99), Glass = Ink(49, 90, 86);
        private static readonly Brush CargoBlue = Ink(77, 130, 126), Display = Ink(24, 38, 43);
        private static readonly Pen DarkLine = new Pen(Color.FromArgb(19, 28, 34));
        private static readonly Pen Seam = new Pen(Color.FromArgb(116, 153, 156, 150), 0.8f);
        private static readonly Pen Rim = new Pen(Color.FromArgb(193, 186, 206, 192), 0.8f);
        private static readonly Pen CopperShadow = new Pen(Color.FromArgb(73, 48, 38), 8) { LineJoin = LineJoin.Round };
        private static readonly Pen CopperPipe = new Pen(Color.FromArgb(163, 103, 63), 5.5f) { LineJoin = LineJoin.Round };
        private static readonly Pen PipeLight = new Pen(Color.FromArgb(228, 173, 110), 1) { LineJoin = LineJoin.Round };
        private static readonly Pen ReadLine = new Pen(Color.FromArgb(202, 171, 230, 190), 1);
        private static readonly Pen SteelRail = new Pen(Color.FromArgb(32, 43, 48), 2);
        private static readonly Font Stamp = new Font("Segoe UI", 8, FontStyle.Bold, GraphicsUnit.Pixel);
        private static readonly Font Title = new Font("Segoe UI", 10, FontStyle.Bold, GraphicsUnit.Pixel);
        private static readonly Font Value = new Font("Segoe UI", 16, FontStyle.Bold, GraphicsUnit.Pixel);
        private static readonly GraphicsPath FanVane = MakeVane();
        private static readonly string[] Names = { "CPU YÜKÜ", "DİSK OKUMA + YAZMA", "AĞ ALMA + GÖNDERME" };
        private static readonly Point[] Stations = { new Point(84, 80), new Point(211, 109), new Point(342, 84) };

        internal static void Structure(Graphics g)
        {
            Foundation(g);
            PowerHouse(g);
            Conveyor(g);
            RailDepot(g);
        }

        private static void Foundation(Graphics g)
        {
            using (var concrete = new LinearGradientBrush(new Rectangle(0, 151, 420, 25),
                Color.FromArgb(87, 103, 104), Color.FromArgb(43, 55, 58), LinearGradientMode.Vertical))
            {
                Polygon(g, concrete, 13, 151, 399, 151, 418, 159, 418, 175, 2, 175, 2, 160);
            }
            Polygon(g, Roof, 13, 151, 399, 151, 418, 159, 2, 159);
            g.DrawLine(Rim, 4, 160, 416, 160);
            g.DrawLine(DarkLine, 3, 167, 417, 167);
            g.DrawLine(Seam, 4, 168, 416, 168);
            g.FillRectangle(Side, 3, 173, 414, 3);
            for (int x = 16; x < 418; x += 32)
            {
                g.DrawLine(DarkLine, x, 161, x, 167);
                g.FillRectangle(Steel, x + 7, 163, 2, 1);
            }
            for (int x = 7; x < 36; x += 7)
                Polygon(g, Brass, x, 161, x + 3, 161, x + 7, 166, x + 4, 166);

            g.FillRectangle(Side, 140, 111, 12, 45);
            g.FillRectangle(Side, 275, 106, 12, 50);
            g.FillRectangle(Steel, 143, 113, 2, 39);
            g.FillRectangle(Steel, 278, 108, 2, 44);
            var pipe = new[] { new Point(132, 90), new Point(146, 90), new Point(155, 99),
                new Point(271, 99), new Point(280, 90), new Point(297, 90) };
            g.DrawLines(CopperShadow, pipe);
            g.DrawLines(CopperPipe, pipe);
            g.TranslateTransform(0, -1.4f);
            g.DrawLines(PipeLight, pipe);
            g.TranslateTransform(0, 1.4f);
            for (int x = 166; x < 273; x += 29)
            {
                g.FillRectangle(Copper, x, 95, 4, 8);
                g.DrawLine(Seam, x + 1, 95, x + 1, 102);
            }
        }

        private static void PowerHouse(Graphics g)
        {
            g.FillEllipse(Black, 17, 149, 130, 8);
            Housing(g, 32, 66, 19, 87, 8);
            g.FillRectangle(Copper, 34, 70, 4, 30);
            g.DrawLine(Rim, 34, 74, 46, 74);
            g.DrawLine(DarkLine, 34, 83, 49, 83);
            Housing(g, 23, 85, 112, 68, 9);

            g.FillRectangle(Side, 26, 88, 106, 10);
            g.DrawLine(Seam, 27, 98, 131, 98);
            for (int x = 28; x < 135; x += 5) g.DrawLine(DarkLine, x, 82, x + 5, 79);
            g.FillRectangle(Brass, 25, 87, 3, 54);
            g.FillRectangle(Black, 118, 103, 12, 26);
            for (int y = 106; y < 129; y += 4) g.DrawLine(Seam, 120, y, 127, y);
            FanHousing(g, 54, 117);
            FanHousing(g, 96, 117);
            Plate(g, "CPU", 37, 137, 28);
            for (int x = 72; x < 115; x += 6) g.FillRectangle(Side, x, 142, 4, 5);
            g.FillRectangle(Steel, 27, 150, 104, 3);
        }

        private static void FanHousing(Graphics g, int x, int y)
        {
            g.FillEllipse(Black, x - 18, y - 18, 36, 36);
            g.FillEllipse(Steel, x - 16, y - 16, 32, 32);
            g.FillEllipse(DarkSteel, x - 15, y - 15, 30, 30);
            g.FillEllipse(Black, x - 12, y - 12, 24, 24);
            g.DrawArc(Rim, x - 15, y - 15, 30, 30, 184, 115);
        }

        private static void Conveyor(Graphics g)
        {
            g.FillEllipse(Black, 150, 148, 130, 9);
            for (int x = 161; x < 269; x += 30)
            {
                g.FillRectangle(Side, x, 131, 7, 23);
                g.FillRectangle(Steel, x + 1, 136, 1, 15);
                g.FillRectangle(DarkSteel, x - 2, 151, 11, 4);
                g.DrawLine(DarkLine, x + 4, 149, x + 19, 129);
            }

            Housing(g, 151, 126, 121, 14, 7);
            g.FillRectangle(Black, 155, 126, 116, 7);
            g.FillRectangle(DarkSteel, 158, 124, 115, 4);
            g.DrawLine(Rim, 154, 135, 269, 135);
            for (int x = 164; x < 270; x += 11) g.FillRectangle(Steel, x, 137, 2, 1);

            Housing(g, 150, 103, 22, 22, 6);
            Polygon(g, Black, 154, 107, 169, 107, 165, 120, 158, 120);
            g.DrawLine(Rim, 155, 107, 169, 107);
            Housing(g, 261, 110, 16, 28, 5);
            g.FillRectangle(Black, 263, 119, 12, 9);
            g.FillRectangle(Copper, 264, 112, 9, 3);
            Plate(g, UiText.Get("DİSK"), 202, 140, 28);
        }

        private static void RailDepot(Graphics g)
        {
            Housing(g, 287, 84, 108, 66, 9);
            g.FillRectangle(Side, 287, 92, 108, 8);
            g.FillRectangle(Glass, 292, 94, 77, 3);
            for (int x = 300; x < 369; x += 10) g.DrawLine(DarkLine, x, 93, x, 98);
            g.FillRectangle(Black, 290, 102, 82, 41);
            g.DrawLine(Rim, 291, 101, 371, 101);
            g.DrawLine(Seam, 295, 111, 370, 111);
            g.DrawLine(Seam, 295, 127, 370, 127);
            for (int x = 301; x < 372; x += 20) g.DrawLine(Seam, x, 112, x, 141);
            Polygon(g, Side, 372, 102, 389, 102, 389, 142, 378, 146, 372, 141);
            g.DrawLine(Rim, 373, 104, 373, 141);
            Plate(g, UiText.Get("AĞ"), 373, 108, 18);
            g.FillRectangle(Black, 376, 126, 12, 7);
            g.FillRectangle(DarkSteel, 285, 142, 124, 13);
            for (int x = 288; x < 410; x += 8) g.DrawLine(DarkLine, x + 3, 143, x - 1, 153);
            g.DrawLine(SteelRail, 286, 148, 409, 148);
            g.DrawLine(Rim, 287, 144, 408, 144);
            g.DrawLine(Rim, 289, 150, 408, 150);
            g.FillRectangle(Copper, 404, 136, 4, 14);
            g.FillRectangle(Brass, 402, 136, 7, 3);
        }

        private static void Housing(Graphics g, int x, int y, int width, int height, int depth)
        {
            var bounds = new Rectangle(x, y, width, height);
            using (var gradient = new LinearGradientBrush(bounds, Color.FromArgb(83, 107, 111),
                Color.FromArgb(43, 61, 65), LinearGradientMode.Vertical))
                g.FillRectangle(gradient, bounds);
            Polygon(g, Roof, x, y, x + depth, y - 6, x + width + depth, y - 6, x + width, y);
            Polygon(g, Side, x + width, y, x + width + depth, y - 6,
                x + width + depth, y + height - 6, x + width, y + height);
            g.DrawRectangle(DarkLine, bounds);
            g.DrawLine(Rim, x + 1, y, x + width - 1, y);
        }

        private static void Plate(Graphics g, string name, int x, int y, int width)
        {
            g.FillRectangle(Side, x, y, width, 11);
            g.DrawLine(Seam, x, y, x + width, y);
            g.DrawString(name, Stamp, White, x + 2, y);
        }

        internal static void Machines(Graphics g, float spin, float belt, float train, bool cpu, bool disk,
            bool network, bool asleep, int highlight)
        {
            Fan(g, 54, 117, spin);
            Fan(g, 96, 117, -spin);
            g.FillEllipse(cpu ? Green : Idle, 120, 139, 4, 4);
            g.FillEllipse(disk ? Green : Idle, 266, 143, 4, 4);
            g.FillEllipse(network ? Green : Idle, 382, 127, 4, 4);
            g.FillEllipse(asleep ? Brass : Green, 395, 163, 3, 2);

            GraphicsState state = g.Save();
            g.IntersectClip(new RectangleF(172, 104, 89, 29));
            for (float x = 169 + belt % 10; x < 264; x += 10)
                g.DrawLine(Seam, x + 3, 124, x, 131);
            float firstCrate = 94 + belt % 110;
            for (int i = 0; i < 4; i++)
                Crate(g, firstCrate + i * 55, 111, 19, 15, i % 2 == 0 ? Brass : CargoBlue);
            g.Restore(state);

            float travel = (float)(0.5 - 0.5 * Math.Cos(train * Math.PI / 112)) * 43;
            Wagon(g, 293 + travel, CargoBlue);
            Wagon(g, 323 + travel, Brass);

            if (highlight >= 0)
            {
                Point station = Stations[highlight];
                g.DrawLine(ReadLine, station.X - 13, station.Y, station.X + 13, station.Y);
            }
        }

        private static GraphicsPath MakeVane()
        {
            var path = new GraphicsPath();
            path.AddBezier(0, 0, -1, -4, -5, -10, -1, -11);
            path.AddBezier(-1, -11, 3, -12, 5, -8, 2, -3);
            path.CloseFigure();
            return path;
        }

        private static void Fan(Graphics g, int x, int y, float angle)
        {
            GraphicsState state = g.Save();
            g.TranslateTransform(x, y);
            g.RotateTransform(angle);
            for (int i = 0; i < 5; i++)
            {
                g.FillPath(Blade, FanVane);
                g.RotateTransform(72);
            }
            g.FillEllipse(Copper, -3, -3, 6, 6);
            g.FillEllipse(Brass, -2, -2, 4, 4);
            g.Restore(state);
        }

        private static void Crate(Graphics g, float x, float y, int width, int height, Brush paint)
        {
            g.FillRectangle(paint, x, y, width, height);
            g.DrawRectangle(DarkLine, x, y, width, height);
            g.DrawLine(Rim, x + 1, y + 1, x + width - 1, y + 1);
            g.DrawLine(Seam, x + 5, y + 4, x + 5, y + height - 2);
            g.DrawLine(DarkLine, x + width - 4, y + 3, x + width - 4, y + height - 1);
            g.FillRectangle(White, x + 8, y + 5, 4, 2);
        }

        private static void Wagon(Graphics g, float x, Brush paint)
        {
            Crate(g, x + 1, 123, 24, 14, paint);
            g.FillRectangle(Side, x - 1, 137, 29, 6);
            g.DrawLine(Rim, x, 138, x + 26, 138);
            g.FillEllipse(Black, x + 2, 141, 7, 7);
            g.FillEllipse(Black, x + 18, 141, 7, 7);
            g.FillEllipse(Steel, x + 4, 143, 3, 3);
            g.FillEllipse(Steel, x + 20, 143, 3, 3);
        }

        internal static void Readout(Graphics g, int station, string text)
        {
            Point contact = Stations[station];
            int width = Math.Max(148, (int)Math.Ceiling(g.MeasureString(text, Value).Width + 22));
            int x = Math.Max(8, Math.Min(412 - width, contact.X - width / 2));
            var box = new Rectangle(x, 5, width, 48);
            g.DrawLine(ReadLine, contact.X, box.Bottom, contact.X, contact.Y);
            using (GraphicsPath outline = DeskStyle.Rounded(box, 7))
            {
                g.FillPath(Display, outline);
                g.DrawPath(ReadLine, outline);
            }
            g.DrawString(UiText.Get(Names[station]), Title, Steel, x + 10, 10);
            g.DrawString(text, Value, White, x + 8, 25);
        }

        private static void Polygon(Graphics g, Brush brush, params int[] coordinates)
        {
            var points = new Point[coordinates.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new Point(coordinates[i * 2], coordinates[i * 2 + 1]);
            g.FillPolygon(brush, points);
        }

        private static Brush Ink(int r, int g, int b) { return new SolidBrush(Color.FromArgb(r, g, b)); }
}
}

