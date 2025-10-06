using System;
using System.Data.SqlClient;
using System.Data;
using System.Windows.Forms;
using System.Configuration;
using GenealogyApp.API;

namespace GenealogyApp
{
    public partial class MainForm : Form
    {
        private string connectionString;
        //private TreeVisualization treeVisualization;
        public MainForm()
        {
            connectionString = ConfigurationManager.ConnectionStrings["DB_XML"].ConnectionString;
            if (api == null)
                api = new GenealogyApi(connectionString);
            //treeVisualization = new TreeVisualization(api);
            InitializeComponent(); // MainForm.Designer.cs
            InitializeStartTab();
            panel_start.Visible = true;
            InitializeTreesTab();
            InitializeReportsTab();
            //treeVisualization.Initialize(panel_visual);

        }

        private void ShowPanel(Panel selected)
        {
            panel_start.Visible = false;
            panel_trees.Visible = false;
            panel_reports.Visible = false;
            //panel_visual.Visible = false;

            selected.Visible = true;
            //if (selected == panel_visual)
            //{
            //    panel_visual.Invalidate();
            //}
        }
    }
}