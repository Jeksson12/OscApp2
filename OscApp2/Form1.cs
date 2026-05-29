using ScottPlot;
using ScottPlot.WinForms;
using System;
using System.IO;
using System.Windows.Forms;

namespace OscApp2
{
    public partial class Form1 : Form
    {
        private FormsPlot scottPlot;
        private double[] timeData;
        private double[] voltageA;
        private double[] voltageB;
        private double[] voltageC;

        public Form1()
        {
            InitializeComponent();

            this.Text = "Анализатор осциллограмм COMTRADE";
            this.Size = new System.Drawing.Size(1000, 700);
            this.StartPosition = FormStartPosition.CenterScreen;

            CreateMenuAndToolbar();
            CreateTabControl();
            CreateStatusStrip();
        }

        private void CreateMenuAndToolbar()
        {
            // MenuStrip
            MenuStrip menuStrip = new MenuStrip();

            ToolStripMenuItem fileMenu = new ToolStripMenuItem("Файл");
            ToolStripMenuItem openItem = new ToolStripMenuItem("Открыть осциллограмму...");
            openItem.Click += OpenFile_Click;
            openItem.ShortcutKeys = Keys.Control | Keys.O;
            fileMenu.DropDownItems.Add(openItem);
            fileMenu.DropDownItems.Add(new ToolStripSeparator());

            ToolStripMenuItem exitItem = new ToolStripMenuItem("Выход");
            exitItem.Click += (s, e) => Application.Exit();
            fileMenu.DropDownItems.Add(exitItem);

            menuStrip.Items.Add(fileMenu);

            ToolStripMenuItem helpMenu = new ToolStripMenuItem("Справка");
            ToolStripMenuItem aboutItem = new ToolStripMenuItem("О программе");
            aboutItem.Click += (s, e) => MessageBox.Show("Анализатор осциллограмм COMTRADE\nВерсия 1.0", "О программе");
            helpMenu.DropDownItems.Add(aboutItem);
            menuStrip.Items.Add(helpMenu);

            // ToolStrip
            ToolStrip toolStrip = new ToolStrip();
            ToolStripButton openButton = new ToolStripButton();
            openButton.Text = "📂 Открыть";
            openButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            openButton.Click += OpenFile_Click;
            toolStrip.Items.Add(openButton);

            toolStrip.Items.Add(new ToolStripSeparator());

            ToolStripButton exitButton = new ToolStripButton();
            exitButton.Text = "❌ Выход";
            exitButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            exitButton.Click += (s, e) => Application.Exit();
            toolStrip.Items.Add(exitButton);

            this.Controls.Add(menuStrip);
            this.Controls.Add(toolStrip);

            menuStrip.Dock = DockStyle.Top;
            toolStrip.Dock = DockStyle.Top;
        }

        private void CreateTabControl()
        {
            TabControl tabControl = new TabControl();
            tabControl.Dock = DockStyle.Fill;

            TabPage page1 = new TabPage();
            page1.Text = "Осциллограммы напряжений";

            scottPlot = new FormsPlot();
            scottPlot.Dock = DockStyle.Fill;

            page1.Controls.Add(scottPlot);
            tabControl.TabPages.Add(page1);

            this.Controls.Add(tabControl);
        }

        private void CreateStatusStrip()
        {
            StatusStrip statusStrip = new StatusStrip();
            ToolStripStatusLabel statusLabel = new ToolStripStatusLabel();
            statusLabel.Text = "Готов";
            statusStrip.Items.Add(statusLabel);
            this.Controls.Add(statusStrip);
            statusStrip.Dock = DockStyle.Bottom;
        }

        private void OpenFile_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "COMTRADE files (*.cfg)|*.cfg";
                ofd.Title = "Выберите файл осциллограммы";

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        string cfgFile = ofd.FileName;
                        string datFile = Path.ChangeExtension(cfgFile, ".dat");

                        if (!File.Exists(datFile))
                        {
                            MessageBox.Show($"Файл {datFile} не найден!");
                            return;
                        }

                        LoadData(cfgFile, datFile);
                        PlotData();

                        StatusStrip ss = this.Controls.Find("statusStrip", true)[0] as StatusStrip;
                        if (ss != null)
                        {
                            var label = ss.Items[0] as ToolStripStatusLabel;
                            if (label != null) label.Text = $"Загружено: {Path.GetFileName(cfgFile)}";
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка: {ex.Message}");
                    }
                }
            }
        }

        private void LoadData(string cfgFile, string datFile)
        {
            string[] datLines = File.ReadAllLines(datFile);
            int N = datLines.Length;

            timeData = new double[N];
            voltageA = new double[N];
            voltageB = new double[N];
            voltageC = new double[N];

            double scale = 13.55;

            for (int i = 0; i < N; i++)
            {
                string[] parts = datLines[i].Split(',');
                if (parts.Length >= 5)
                {
                    if (double.TryParse(parts[1], out double us))
                        timeData[i] = us / 1000000.0;

                    if (double.TryParse(parts[2], out double a))
                        voltageA[i] = a * scale;
                    if (double.TryParse(parts[3], out double b))
                        voltageB[i] = b * scale;
                    if (double.TryParse(parts[4], out double c))
                        voltageC[i] = c * scale;
                }
            }
        }

        private void PlotData()
        {
            scottPlot.Plot.Clear();

            double dt = timeData.Length > 1 ? timeData[1] - timeData[0] : 0.0001;
            double sampleRate = 1.0 / dt;

            var sigA = scottPlot.Plot.Add.Signal(voltageA, sampleRate);
            sigA.LegendText = "Фаза A (Ua)";
            sigA.Color = new ScottPlot.Color(255, 0, 0); // Красный
            sigA.LineWidth = 1;

            var sigB = scottPlot.Plot.Add.Signal(voltageB, sampleRate);
            sigB.LegendText = "Фаза B (Ub)";
            sigB.Color = new ScottPlot.Color(0, 255, 0); // Зеленый
            sigB.LineWidth = 1;

            var sigC = scottPlot.Plot.Add.Signal(voltageC, sampleRate);
            sigC.LegendText = "Фаза C (Uc)";
            sigC.Color = new ScottPlot.Color(0, 0, 255); // Синий
            sigC.LineWidth = 1;

            scottPlot.Plot.Title("Осциллограммы фазных напряжений");
            scottPlot.Plot.XLabel("Время (с)");
            scottPlot.Plot.YLabel("Напряжение (В)");
            scottPlot.Plot.ShowLegend(Edge.Top);
            scottPlot.Plot.Axes.AutoScale();

            scottPlot.Refresh();
        }
    }
}
