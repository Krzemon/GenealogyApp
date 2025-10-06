using System.ComponentModel;
using System.Windows.Forms;

namespace GenealogyApp
{
    partial class MainForm
    {
        private IContainer components = null;

        private Panel panel_main;
        private Panel panel_sidebar;
        private Panel panel_content;

        private Button button_reports;
        private Button button_trees;
        private Button button_start;
        //private Button button_visual;

        private Panel panel_reports;
        private Panel panel_trees;
        private Panel panel_start;
        //private Panel panel_visual;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new Container();
            this.panel_main = new Panel();
            this.panel_sidebar = new Panel();
            this.panel_content = new Panel();

            this.panel_main.Dock = DockStyle.Fill;

            this.panel_sidebar.Dock = DockStyle.Left;
            this.panel_sidebar.Width = 150;
            this.panel_sidebar.BackColor = System.Drawing.Color.LightGray;

            this.panel_content.Dock = DockStyle.Fill;

            this.button_reports = new Button();
            this.button_trees = new Button();
            this.button_start = new Button();
            //this.button_visual = new Button();

            this.panel_reports = new Panel();
            this.panel_trees = new Panel();
            this.panel_start = new Panel();
            //this.panel_visual = new Panel();

            this.button_reports.Text = "Raport osoby";
            this.button_reports.Dock = DockStyle.Top;
            this.button_reports.Height = 40;
            this.button_reports.Click += (s, e) => ShowPanel(this.panel_reports);
            this.panel_sidebar.Controls.Add(this.button_reports);

            this.panel_reports.Dock = DockStyle.Fill;
            this.panel_reports.Visible = false;
            this.panel_content.Controls.Add(this.panel_reports);

            this.button_trees.Text = "Drzewa rodzinne";
            this.button_trees.Dock = DockStyle.Top;
            this.button_trees.Height = 40;
            this.button_trees.Click += (s, e) => ShowPanel(this.panel_trees);
            this.panel_sidebar.Controls.Add(this.button_trees);

            this.panel_trees.Dock = DockStyle.Fill;
            this.panel_trees.Visible = false;
            this.panel_content.Controls.Add(this.panel_trees);

            //this.button_visual.Text = "Wizualizacja";
            //this.button_visual.Dock = DockStyle.Top;
            //this.button_visual.Height = 40;
            //this.button_visual.Click += (s, e) => ShowPanel(this.panel_visual);
            //this.panel_sidebar.Controls.Add(this.button_visual);

            //this.panel_visual.Dock = DockStyle.Fill;
            //this.panel_visual.Visible = false;
            //this.panel_content.Controls.Add(this.panel_visual);

            this.button_start.Text = "Info";
            this.button_start.Dock = DockStyle.Top;
            this.button_start.Height = 40;
            this.button_start.Click += (s, e) => ShowPanel(this.panel_start);
            this.panel_sidebar.Controls.Add(this.button_start);

            this.panel_start.Dock = DockStyle.Fill;
            this.panel_start.Visible = false;
            this.panel_content.Controls.Add(this.panel_start);


            this.panel_main.Controls.Add(this.panel_content);
            this.panel_main.Controls.Add(this.panel_sidebar);

            this.Controls.Add(this.panel_main);
            this.Text = "Aplikacja Genealogiczna";
            this.ClientSize = new System.Drawing.Size(1200, 700);
        }
    }
}