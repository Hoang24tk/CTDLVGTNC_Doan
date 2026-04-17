using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RobustVRPTW.Models;
using RobustVRPTW.Solvers;
using RobustVRPTW.Utils;

namespace RobustVRPTW.WinForms
{
    public class RobustVRPTWForm : Form
    {
        private Panel mapPanel = null!;
        private Panel controlPanel = null!;
        private ComboBox cboSolver = null!;
        private NumericUpDown numGamma = null!;
        private NumericUpDown numVehicles = null!;
        private NumericUpDown numCustomers = null!;
        private Button btnGenerate = null!;
        private Button btnSolve = null!;
        private TextBox txtResults = null!;
        private CheckBox chkShowTimeWindows = null!;
        
        private Instance? _instance;
        private Solution? _solution;
        private List<ProvinceLocation> _provinces = null!;

        public RobustVRPTWForm()
        {
            InitializeProvinces();
            SetupUI();
        }

        private void InitializeProvinces()
        {
            // 30 tỉnh miền Nam với tọa độ GPS thực
            _provinces = new List<ProvinceLocation>
            {
                // Đông Nam Bộ
                new ProvinceLocation("TP. Hồ Chí Minh", 10.8231, 106.6297),
                new ProvinceLocation("Bình Dương", 11.3254, 106.4770),
                new ProvinceLocation("Đồng Nai", 10.9500, 107.1676),
                new ProvinceLocation("Bà Rịa - Vũng Tàu", 10.5417, 107.2429),
                new ProvinceLocation("Tây Ninh", 11.3351, 106.1098),
                new ProvinceLocation("Bình Phước", 11.7511, 106.7234),
                
                // Đồng bằng sông Cửu Long
                new ProvinceLocation("Long An", 10.6956, 106.2431),
                new ProvinceLocation("Tiền Giang", 10.4493, 106.3420),
                new ProvinceLocation("Bến Tre", 10.2433, 106.3757),
                new ProvinceLocation("Vĩnh Long", 10.2397, 105.9571),
                new ProvinceLocation("Trà Vinh", 9.8127, 106.2992),
                new ProvinceLocation("Đồng Tháp", 10.4938, 105.6881),
                new ProvinceLocation("An Giang", 10.5215, 105.1258),
                new ProvinceLocation("Kiên Giang", 10.0125, 105.0808),
                new ProvinceLocation("Cần Thơ", 10.0452, 105.7469),
                new ProvinceLocation("Hậu Giang", 9.7577, 105.6412),
                new ProvinceLocation("Sóc Trăng", 9.6037, 105.9739),
                new ProvinceLocation("Bạc Liêu", 9.2515, 105.7244),
                new ProvinceLocation("Cà Mau", 9.1526, 105.1960),
                
                // Duyên hải Nam Trung Bộ
                new ProvinceLocation("Bình Thuận", 10.9273, 108.1017),
                new ProvinceLocation("Ninh Thuận", 11.6739, 108.8629),
                new ProvinceLocation("Khánh Hòa", 12.2585, 109.0526),
                new ProvinceLocation("Phú Yên", 13.0881, 109.0929),
                new ProvinceLocation("Bình Định", 13.7830, 109.2196),
                new ProvinceLocation("Quảng Ngãi", 15.1214, 108.8044),
                
                // Tây Nguyên
                new ProvinceLocation("Lâm Đồng", 11.5753, 108.1429),
                new ProvinceLocation("Đắk Lắk", 12.7100, 108.2378),
                new ProvinceLocation("Đắk Nông", 12.2646, 107.6098),
                new ProvinceLocation("Gia Lai", 13.8078, 108.1094),
                new ProvinceLocation("Kon Tum", 14.3497, 108.0005)
            };
        }

        private void SetupUI()
        {
            this.Text = "Robust VRPTW Solver - Miền Nam Việt Nam";
            this.Size = new Size(1600, 900);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.White;

            // Control Panel (Left)
            controlPanel = new Panel
            {
                Dock = DockStyle.Left,
                Width = 350,
                Padding = new Padding(10),
                BackColor = Color.FromArgb(240, 240, 245),
                AutoScroll = true
            };

            int yPos = 10;

            // Title
            var lblTitle = new Label
            {
                Text = "⚙️ ROBUST VRPTW SOLVER",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                Location = new Point(10, yPos),
                Size = new Size(330, 30),
                ForeColor = Color.FromArgb(102, 126, 234)
            };
            controlPanel.Controls.Add(lblTitle);
            yPos += 40;

            // Solver selection
            AddLabel("Thuật toán:", ref yPos);
            cboSolver = new ComboBox
            {
                Location = new Point(10, yPos),
                Size = new Size(330, 30),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10)
            };
            cboSolver.Items.AddRange(new object[] {
                "Path Inequalities (T-PI - Khuyến nghị)",
                "Resource Inequalities (T-RI - Chậm hơn)"
            });
            cboSolver.SelectedIndex = 0;
            controlPanel.Controls.Add(cboSolver);
            yPos += 40;

            // Gamma (uncertainty level)
            AddLabel("Γ (Số delays tối đa):", ref yPos);
            numGamma = new NumericUpDown
            {
                Location = new Point(10, yPos),
                Size = new Size(330, 30),
                Minimum = 0,
                Maximum = 5,
                Value = 1,
                Font = new Font("Segoe UI", 10)
            };
            controlPanel.Controls.Add(numGamma);
            yPos += 40;

            // Number of vehicles
            AddLabel("Số phương tiện:", ref yPos);
            numVehicles = new NumericUpDown
            {
                Location = new Point(10, yPos),
                Size = new Size(330, 30),
                Minimum = 1,
                Maximum = 5,
                Value = 2,
                Font = new Font("Segoe UI", 10)
            };
            controlPanel.Controls.Add(numVehicles);
            yPos += 40;

            // Number of customers
            AddLabel("Số khách hàng:", ref yPos);
            numCustomers = new NumericUpDown
            {
                Location = new Point(10, yPos),
                Size = new Size(330, 30),
                Minimum = 3,
                Maximum = 15,
                Value = 5,
                Font = new Font("Segoe UI", 10)
            };
            controlPanel.Controls.Add(numCustomers);
            yPos += 40;

            // Generate button
            btnGenerate = new Button
            {
                Text = "🎲 TẠO BÀI TOÁN",
                Location = new Point(10, yPos),
                Size = new Size(330, 45),
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                BackColor = Color.FromArgb(76, 175, 80),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnGenerate.FlatAppearance.BorderSize = 0;
            btnGenerate.Click += BtnGenerate_Click;
            controlPanel.Controls.Add(btnGenerate);
            yPos += 55;

            // Solve button
            btnSolve = new Button
            {
                Text = "🚀 GIẢI BÀI TOÁN",
                Location = new Point(10, yPos),
                Size = new Size(330, 45),
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                BackColor = Color.FromArgb(102, 126, 234),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Enabled = false
            };
            btnSolve.FlatAppearance.BorderSize = 0;
            btnSolve.Click += BtnSolve_Click;
            controlPanel.Controls.Add(btnSolve);
            yPos += 60;

            // Show time windows checkbox
            chkShowTimeWindows = new CheckBox
            {
                Text = "Hiển thị Time Windows",
                Location = new Point(10, yPos),
                Size = new Size(330, 25),
                Font = new Font("Segoe UI", 10),
                Checked = true
            };
            chkShowTimeWindows.CheckedChanged += (s, e) => mapPanel.Invalidate();
            controlPanel.Controls.Add(chkShowTimeWindows);
            yPos += 35;

            // Results
            var lblResults = new Label
            {
                Text = "📊 KẾT QUẢ",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                Location = new Point(10, yPos),
                Size = new Size(330, 25),
                ForeColor = Color.FromArgb(102, 126, 234)
            };
            controlPanel.Controls.Add(lblResults);
            yPos += 30;

            txtResults = new TextBox
            {
                Location = new Point(10, yPos),
                Size = new Size(330, 300),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                ReadOnly = true,
                Font = new Font("Consolas", 9),
                BackColor = Color.White,
                Text = "💡 HƯỚNG DẪN:\r\n\r\n" +
                      "1. Nhấn 'TẠO BÀI TOÁN'\r\n" +
                      "2. Nhấn 'GIẢI BÀI TOÁN'\r\n\r\n" +
                      "⚠️ LƯU Ý:\r\n" +
                      "- Khách hàng ≤ 5: ~5-10s\r\n" +
                      "- Khách hàng 6-10: ~10-30s\r\n" +
                      "- Khách hàng > 10: ~30-60s\r\n\r\n" +
                      "Γ càng lớn càng lâu!"
            };
            controlPanel.Controls.Add(txtResults);

            this.Controls.Add(controlPanel);

            // Map Panel (Right)
            var rightPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10),
                BackColor = Color.White
            };

            var lblMap = new Label
            {
                Text = "🗺️ BẢN ĐỒ ROBUST VRPTW - MIỀN NAM VIỆT NAM",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 40,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.FromArgb(102, 126, 234)
            };
            rightPanel.Controls.Add(lblMap);

            mapPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(245, 250, 255),
                BorderStyle = BorderStyle.FixedSingle
            };
            mapPanel.Paint += MapPanel_Paint;
            rightPanel.Controls.Add(mapPanel);

            this.Controls.Add(rightPanel);
        }

        private void AddLabel(string text, ref int yPos)
        {
            var lbl = new Label
            {
                Text = text,
                Location = new Point(10, yPos),
                Size = new Size(330, 20),
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            controlPanel.Controls.Add(lbl);
            yPos += 25;
        }

        private void BtnGenerate_Click(object? sender, EventArgs e)
        {
            try
            {
                txtResults.Clear();
                txtResults.AppendText("🎲 Đang tạo bài toán...\r\n\r\n");
                Application.DoEvents();

                int numCustomers = (int)this.numCustomers.Value;
                int numVehicles = (int)this.numVehicles.Value;
                int gamma = (int)numGamma.Value;

                // Generate instance using provinces - cast to List<object>
                _instance = InstanceGenerator.GenerateVietnamSouthInstance(
                    numCustomers, numVehicles, gamma, _provinces.Cast<object>().ToList());

                txtResults.AppendText($"✓ Đã tạo bài toán:\r\n");
                txtResults.AppendText($"  - Khách hàng: {numCustomers}\r\n");
                txtResults.AppendText($"  - Phương tiện: {numVehicles}\r\n");
                txtResults.AppendText($"  - Γ (delays): {gamma}\r\n");
                txtResults.AppendText($"  - Depot: {_instance.Customers[0].Name}\r\n\r\n");

                btnSolve.Enabled = true;
                _solution = null;
                mapPanel.Invalidate();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tạo bài toán:\n{ex.Message}\n\n{ex.StackTrace}", "Lỗi", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void BtnSolve_Click(object? sender, EventArgs e)
        {
            if (_instance == null) return;

            try
            {
                // Disable buttons
                btnSolve.Enabled = false;
                btnGenerate.Enabled = false;
                
                txtResults.AppendText("🚀 Đang giải bài toán...\r\n");
                txtResults.AppendText("⏳ Vui lòng đợi (có thể mất 10-30 giây)...\r\n\r\n");
                Application.DoEvents();

                var startTime = DateTime.Now;

                // Run solver in background thread
                _solution = await Task.Run(() =>
                {
                    if (cboSolver.SelectedIndex == 0)
                    {
                        // T-PI
                        var solver = new PathInequalitiesSolver(_instance);
                        return solver.Solve();
                    }
                    else
                    {
                        // T-RI
                        var solver = new ResourceInequalitiesSolver(_instance);
                        return solver.Solve();
                    }
                });

                var elapsed = (DateTime.Now - startTime).TotalSeconds;

                // Clear and show results
                txtResults.Clear();
                txtResults.AppendText($"✓ Đã tạo bài toán:\r\n");
                txtResults.AppendText($"  - Khách hàng: {_instance.Customers.Count - 1}\r\n");
                txtResults.AppendText($"  - Phương tiện: {_instance.Vehicles.Count}\r\n");
                txtResults.AppendText($"  - Γ (delays): {_instance.Gamma}\r\n\r\n");

                // Check if solution is valid
                if (_solution == null)
                {
                    txtResults.AppendText($"❌ LỖI: Solver không trả về kết quả\r\n");
                    return;
                }

                if (_solution.IsFeasible && _solution.Routes.Count > 0)
                {
                    txtResults.AppendText($"✅ GIẢI THÀNH CÔNG!\r\n\r\n");
                    txtResults.AppendText($"📊 Kết quả:\r\n");
                    txtResults.AppendText($"  - Chi phí: {_solution.ObjectiveValue:F2}\r\n");
                    txtResults.AppendText($"  - Thời gian: {elapsed:F2}s\r\n");
                    txtResults.AppendText($"  - Số routes: {_solution.Routes.Count}\r\n\r\n");

                    for (int i = 0; i < _solution.Routes.Count; i++)
                    {
                        var route = _solution.Routes[i];
                        txtResults.AppendText($"Route {i + 1} (Vehicle {route.VehicleId}):\r\n");
                        
                        var nodeNames = route.Nodes.Select(n => 
                        {
                            var customer = _instance.Customers.FirstOrDefault(c => c.Id == n);
                            return customer?.Name ?? $"Node{n}";
                        });
                        txtResults.AppendText($"  {string.Join(" → ", nodeNames)}\r\n");
                        
                        if (route.ArrivalTimes.Count > 0)
                        {
                            txtResults.AppendText($"  Times: {string.Join(" → ", route.ArrivalTimes.Select(t => $"{t:F0}"))}\r\n");
                        }
                        txtResults.AppendText("\r\n");
                    }
                }
                else
                {
                    txtResults.AppendText($"❌ KHÔNG TÌM THẤY GIẢI PHÁP\r\n");
                    txtResults.AppendText($"Thời gian thử: {elapsed:F2}s\r\n");
                    if (_solution.Routes.Count == 0)
                    {
                        txtResults.AppendText($"⚠️ Không tạo được route nào. Có thể:\r\n");
                        txtResults.AppendText($"  - Time windows quá chặt\r\n");
                        txtResults.AppendText($"  - Capacity không đủ\r\n");
                        txtResults.AppendText($"  - Γ quá lớn làm bài toán không khả thi\r\n");
                    }
                }

                mapPanel.Invalidate();
            }
            catch (Exception ex)
            {
                txtResults.AppendText($"\r\n❌ LỖI: {ex.Message}\r\n");
                MessageBox.Show($"Lỗi giải bài toán:\n{ex.Message}", 
                    "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                // Re-enable buttons
                btnSolve.Enabled = true;
                btnGenerate.Enabled = true;
            }
        }

        // Helper: chuyển tọa độ GPS → pixel với bounds đã tính sẵn
        private (int x, int y) ToPixel(double lat, double lng,
            double minLat, double maxLat, double minLng, double maxLng,
            int offsetX, int offsetY, int drawW, int drawH)
        {
            double latRange = maxLat - minLat;
            double lngRange = maxLng - minLng;
            double px = lngRange < 1e-9 ? 0.5 : (lng - minLng) / lngRange;
            double py = latRange < 1e-9 ? 0.5 : (maxLat - lat) / latRange;
            return (offsetX + (int)(px * drawW), offsetY + (int)(py * drawH));
        }

        // Tính vùng vẽ có giữ aspect ratio đúng (1 độ lat ≈ 1 độ lng ở VN)
        private (double minLat, double maxLat, double minLng, double maxLng,
                 int offsetX, int offsetY, int drawW, int drawH)
            CalcMapBounds(IEnumerable<(double lat, double lng)> points, int panelW, int panelH)
        {
            double minLat = points.Min(p => p.lat);
            double maxLat = points.Max(p => p.lat);
            double minLng = points.Min(p => p.lng);
            double maxLng = points.Max(p => p.lng);

            // Thêm padding 15%
            double latPad = Math.Max((maxLat - minLat) * 0.18, 0.3);
            double lngPad = Math.Max((maxLng - minLng) * 0.18, 0.3);
            minLat -= latPad; maxLat += latPad;
            minLng -= lngPad; maxLng += lngPad;

            double latRange = maxLat - minLat;
            double lngRange = maxLng - minLng;

            // Vùng vẽ thực tế (trừ margin cố định)
            int margin = 60;
            int availW = panelW - 2 * margin;
            int availH = panelH - 2 * margin;
            if (availW < 10) availW = 10;
            if (availH < 10) availH = 10;

            // Fit giữ tỉ lệ: scale theo chiều nhỏ hơn
            double scaleX = availW / lngRange;
            double scaleY = availH / latRange;
            double scale  = Math.Min(scaleX, scaleY);

            int drawW = (int)(lngRange * scale);
            int drawH = (int)(latRange * scale);

            // Căn giữa trong vùng available
            int offsetX = margin + (availW - drawW) / 2;
            int offsetY = margin + (availH - drawH) / 2;

            return (minLat, maxLat, minLng, maxLng, offsetX, offsetY, drawW, drawH);
        }

        private void MapPanel_Paint(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // Background
            using (var brush = new LinearGradientBrush(
                new Rectangle(0, 0, mapPanel.Width, mapPanel.Height),
                Color.FromArgb(235, 245, 255), Color.FromArgb(210, 235, 255),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(brush, 0, 0, mapPanel.Width, mapPanel.Height);
            }

            if (_instance == null) { DrawProvinceMap(g); return; }

            // Tính bounds căn giữa, giữ aspect ratio
            var pts = _instance.Customers.Select(c => (c.Latitude, c.Longitude));
            var (minLat, maxLat, minLng, maxLng, offX, offY, drawW, drawH) =
                CalcMapBounds(pts, mapPanel.Width, mapPanel.Height);

            var routeColors = new[] {
                Color.FromArgb(220, 50,  50),
                Color.FromArgb(50,  130, 220),
                Color.FromArgb(40,  180, 60),
                Color.FromArgb(230, 130, 30),
                Color.FromArgb(140, 50,  220)
            };

            // ── Vẽ routes ──────────────────────────────────────────────
            if (_solution != null && _solution.Routes.Count > 0)
            {
                for (int r = 0; r < _solution.Routes.Count; r++)
                {
                    var route = _solution.Routes[r];
                    if (route.Nodes == null || route.Nodes.Count < 2) continue;
                    var color = routeColors[r % routeColors.Length];

                    using var pen = new Pen(color, 3) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                    for (int i = 0; i < route.Nodes.Count - 1; i++)
                    {
                        var from = _instance.Customers.FirstOrDefault(c => c.Id == route.Nodes[i]);
                        var to   = _instance.Customers.FirstOrDefault(c => c.Id == route.Nodes[i + 1]);
                        if (from == null || to == null) continue;

                        var (x1, y1) = ToPixel(from.Latitude, from.Longitude, minLat, maxLat, minLng, maxLng, offX, offY, drawW, drawH);
                        var (x2, y2) = ToPixel(to.Latitude,   to.Longitude,   minLat, maxLat, minLng, maxLng, offX, offY, drawW, drawH);

                        using (var outline = new Pen(Color.White, 6)) g.DrawLine(outline, x1, y1, x2, y2);
                        g.DrawLine(pen, x1, y1, x2, y2);
                        DrawArrow(g, x1, y1, x2, y2, color);
                    }
                }
            }

            // ── Vẽ nodes ───────────────────────────────────────────────
            foreach (var customer in _instance.Customers)
            {
                var (x, y) = ToPixel(customer.Latitude, customer.Longitude,
                    minLat, maxLat, minLng, maxLng, offX, offY, drawW, drawH);
                bool isDepot = customer.Id == _instance.DepotId;

                if (isDepot)
                {
                    int sz = 28;
                    Point[] roof = {
                        new Point(x, y - sz/2 - 10),
                        new Point(x - sz/2 - 5, y - sz/2),
                        new Point(x + sz/2 + 5, y - sz/2)
                    };
                    using (var b = new SolidBrush(Color.FromArgb(180, 30, 30))) g.FillPolygon(b, roof);
                    using (var p = new Pen(Color.FromArgb(100, 0, 0), 1.5f))    g.DrawPolygon(p, roof);
                    using (var b = new SolidBrush(Color.FromArgb(220, 70, 70))) g.FillRectangle(b, x - sz/2, y - sz/2, sz, sz);
                    using (var p = new Pen(Color.FromArgb(100, 0, 0), 2))       g.DrawRectangle(p, x - sz/2, y - sz/2, sz, sz);
                    using (var b = new SolidBrush(Color.White))                 g.FillRectangle(b, x - 5, y + 1, 10, sz/2 - 1);

                    using var font = new Font("Segoe UI", 8, FontStyle.Bold);
                    using var br   = new SolidBrush(Color.FromArgb(140, 0, 0));
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Far };
                    g.DrawString("DEPOT\n" + customer.Name, font, br, x, y - sz/2 - 12, sf);
                }
                else
                {
                    int sz = 28;
                    Color nodeColor = Color.FromArgb(70, 130, 180);
                    if (_solution != null)
                        for (int r = 0; r < _solution.Routes.Count; r++)
                            if (_solution.Routes[r].Nodes.Contains(customer.Id))
                            { nodeColor = routeColors[r % routeColors.Length]; break; }

                    // Shadow
                    using (var b = new SolidBrush(Color.FromArgb(40, 0, 0, 0)))
                        g.FillEllipse(b, x - sz/2 + 2, y - sz/2 + 2, sz, sz);
                    using (var b = new SolidBrush(nodeColor))  g.FillEllipse(b, x - sz/2, y - sz/2, sz, sz);
                    using (var p = new Pen(Color.White, 3))    g.DrawEllipse(p, x - sz/2, y - sz/2, sz, sz);

                    using var numFont = new Font("Segoe UI", 10, FontStyle.Bold);
                    using var numBr   = new SolidBrush(Color.White);
                    var sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString(customer.Id.ToString(), numFont, numBr, x, y, sfC);

                    // Tên
                    using var nameFont = new Font("Segoe UI", 8, FontStyle.Bold);
                    using var nameBr   = new SolidBrush(Color.FromArgb(20, 20, 20));
                    // Nền trắng mờ cho tên
                    var nameSize = g.MeasureString(customer.Name, nameFont);
                    using (var bgBr = new SolidBrush(Color.FromArgb(180, 255, 255, 255)))
                        g.FillRectangle(bgBr, x - nameSize.Width/2 - 2, y - sz/2 - nameSize.Height - 6,
                            nameSize.Width + 4, nameSize.Height + 2);
                    var sfN = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Far };
                    g.DrawString(customer.Name, nameFont, nameBr, x, y - sz/2 - 4, sfN);

                    // Time window
                    if (chkShowTimeWindows.Checked)
                    {
                        using var twFont = new Font("Consolas", 7);
                        using var twBr   = new SolidBrush(Color.FromArgb(80, 80, 80));
                        var sfTW = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near };
                        g.DrawString($"[{customer.EarliestTime:F0},{customer.LatestTime:F0}]",
                            twFont, twBr, x, y + sz/2 + 2, sfTW);
                    }
                }
            }

            // ── Legend ─────────────────────────────────────────────────
            DrawLegend(g, routeColors);
        }

        private void DrawArrow(Graphics g, int x1, int y1, int x2, int y2, Color color)
        {
            double angle = Math.Atan2(y2 - y1, x2 - x1);
            int arrowSize = 12;
            double midX = (x1 + x2) / 2.0;
            double midY = (y1 + y2) / 2.0;

            PointF[] pts = {
                new PointF((float)midX, (float)midY),
                new PointF((float)(midX - arrowSize * Math.Cos(angle - Math.PI/6)), (float)(midY - arrowSize * Math.Sin(angle - Math.PI/6))),
                new PointF((float)(midX - arrowSize * Math.Cos(angle + Math.PI/6)), (float)(midY - arrowSize * Math.Sin(angle + Math.PI/6)))
            };
            using (var b = new SolidBrush(color)) g.FillPolygon(b, pts);
            using (var p = new Pen(Color.White, 1)) g.DrawPolygon(p, pts);
        }

        private void DrawProvinceMap(Graphics g)
        {
            var pts = _provinces.Select(p => (p.Latitude, p.Longitude));
            var (minLat, maxLat, minLng, maxLng, offX, offY, drawW, drawH) =
                CalcMapBounds(pts, mapPanel.Width, mapPanel.Height);

            using (var font = new Font("Segoe UI", 14, FontStyle.Bold))
            using (var brush = new SolidBrush(Color.FromArgb(102, 126, 234)))
            {
                var sf = new StringFormat { Alignment = StringAlignment.Center };
                g.DrawString("BẢN ĐỒ 30 TỈNH MIỀN NAM VIỆT NAM", font, brush, mapPanel.Width / 2f, 15, sf);
            }
            using (var font = new Font("Segoe UI", 10))
            using (var brush = new SolidBrush(Color.FromArgb(100, 100, 100)))
            {
                var sf = new StringFormat { Alignment = StringAlignment.Center };
                g.DrawString("Nhấn 'TẠO BÀI TOÁN' để bắt đầu", font, brush, mapPanel.Width / 2f, 38, sf);
            }

            foreach (var province in _provinces)
            {
                var (x, y) = ToPixel(province.Latitude, province.Longitude,
                    minLat, maxLat, minLng, maxLng, offX, offY, drawW, drawH);

                using (var b = new SolidBrush(Color.FromArgb(70, 130, 180)))
                    g.FillEllipse(b, x - 5, y - 5, 10, 10);
                using (var p = new Pen(Color.White, 1.5f))
                    g.DrawEllipse(p, x - 5, y - 5, 10, 10);
                using (var font = new Font("Segoe UI", 7))
                using (var b = new SolidBrush(Color.FromArgb(40, 40, 40)))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Far };
                    g.DrawString(province.Name, font, b, x, y - 7, sf);
                }
            }
        }

        private void DrawLegend(Graphics g, Color[] routeColors)
        {
            int lw = 220;
            int legendX = mapPanel.Width - lw - 15;
            int legendY = 15;

            int baseH = _instance != null ? 160 : 120;
            int routeH = (_solution != null && _solution.Routes.Count > 0) ? 20 + _solution.Routes.Count * 22 : 0;
            int legendH = baseH + routeH;

            using (var b = new SolidBrush(Color.FromArgb(230, 255, 255, 255)))
                g.FillRoundedRectangle(b, legendX, legendY, lw, legendH, 8);
            using (var p = new Pen(Color.FromArgb(102, 126, 234), 1.5f))
                g.DrawRoundedRectangle(p, legendX, legendY, lw, legendH, 8);

            int y = legendY + 10;
            using (var font = new Font("Segoe UI", 9, FontStyle.Bold))
            using (var b = new SolidBrush(Color.FromArgb(102, 126, 234)))
                g.DrawString("📋 CHÚ THÍCH", font, b, legendX + 8, y);
            y += 22;

            using (var font = new Font("Segoe UI", 8))
            using (var b = new SolidBrush(Color.Black))
            {
                // Depot icon
                using (var db = new SolidBrush(Color.FromArgb(210, 70, 70)))
                    g.FillRectangle(db, legendX + 8, y + 1, 14, 14);
                g.DrawString("Depot (kho)", font, b, legendX + 28, y); y += 20;

                // Customer icon
                using (var cb = new SolidBrush(Color.FromArgb(70, 130, 180)))
                    g.FillEllipse(cb, legendX + 8, y + 1, 14, 14);
                g.DrawString("Khách hàng", font, b, legendX + 28, y); y += 20;

                // Arrow
                g.DrawString("→  Tuyến đường", font, b, legendX + 8, y); y += 20;

                if (_instance != null)
                {
                    g.DrawString($"Γ = {_instance.Gamma} delays tối đa", font, b, legendX + 8, y); y += 20;
                }
            }

            if (_solution != null && _solution.Routes.Count > 0)
            {
                y += 4;
                using (var font = new Font("Segoe UI", 8, FontStyle.Bold))
                using (var b = new SolidBrush(Color.FromArgb(80, 80, 80)))
                    g.DrawString("🚚 CÁC TUYẾN:", font, b, legendX + 8, y);
                y += 20;

                using (var font = new Font("Segoe UI", 8))
                using (var b = new SolidBrush(Color.Black))
                {
                    for (int i = 0; i < _solution.Routes.Count; i++)
                    {
                        var route = _solution.Routes[i];
                        var color = routeColors[i % routeColors.Length];
                        using (var p = new Pen(color, 3))
                            g.DrawLine(p, legendX + 8, y + 7, legendX + 28, y + 7);
                        int kh = route.Nodes != null ? route.Nodes.Count - 2 : 0;
                        g.DrawString($"Route {i + 1} - Xe {route.VehicleId} ({kh} KH)", font, b, legendX + 34, y);
                        y += 22;
                    }
                }
            }
        }
    }

    public class ProvinceLocation
    {
        public string Name { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }

        public ProvinceLocation(string name, double lat, double lng)
        {
            Name = name;
            Latitude = lat;
            Longitude = lng;
        }
    }

    public static class GraphicsExtensions
    {
        public static void FillRoundedRectangle(this Graphics g, Brush brush, int x, int y, int width, int height, int radius)
        {
            using (var path = GetRoundedRectPath(x, y, width, height, radius))
            {
                g.FillPath(brush, path);
            }
        }

        public static void DrawRoundedRectangle(this Graphics g, Pen pen, int x, int y, int width, int height, int radius)
        {
            using (var path = GetRoundedRectPath(x, y, width, height, radius))
            {
                g.DrawPath(pen, path);
            }
        }

        private static GraphicsPath GetRoundedRectPath(int x, int y, int width, int height, int radius)
        {
            var path = new GraphicsPath();
            path.AddArc(x, y, radius, radius, 180, 90);
            path.AddArc(x + width - radius, y, radius, radius, 270, 90);
            path.AddArc(x + width - radius, y + height - radius, radius, radius, 0, 90);
            path.AddArc(x, y + height - radius, radius, radius, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
