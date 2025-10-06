using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using GenealogyApp.API;

namespace GenealogyApp
{
    public class TreeVisualization
    {
        private readonly IGenealogyApi api;
        private ComboBox comboBoxTrees;
        private const int NODE_WIDTH = 120;
        private const int NODE_HEIGHT = 60;
        private const int VERTICAL_SPACING = 100;
        private const int HORIZONTAL_SPACING = 150;

        public TreeVisualization(IGenealogyApi api)
        {
            this.api = api;
        }

        public void Initialize(Panel panel)
        {
            panel.AutoScroll = true;

            comboBoxTrees = new ComboBox
            {
                Location = new Point(20, 20),
                Width = 400,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            comboBoxTrees.SelectedIndexChanged += (s, e) => panel.Invalidate();
            panel.Controls.Add(comboBoxTrees);

            LoadTrees();

            panel.Paint += (s, e) => DrawTree(panel, e.Graphics);
        }

        private void LoadTrees()
        {
            comboBoxTrees.Items.Clear();
            DataTable trees = api.GetAllFamilyTrees();
            foreach (DataRow row in trees.Rows)
            {
                comboBoxTrees.Items.Add(new TreeItem
                {
                    Id = Convert.ToInt32(row["DrzewoID"]),
                    Name = row["Nazwa"].ToString()
                });
            }
            if (comboBoxTrees.Items.Count > 0)
                comboBoxTrees.SelectedIndex = 0;
        }

        private void DrawTree(Panel panel, Graphics g)
        {
            if (!(comboBoxTrees.SelectedItem is TreeItem selectedTree)) return;

            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            DataTable persons = api.GetAllPersons(selectedTree.Id);
            if (persons.Rows.Count == 0) return;

            var nodePositions = new Dictionary<int, Point>();
            var personLevels = new Dictionary<int, int>();

            AssignLevels(persons, personLevels, selectedTree.Id);
            CalculateNodePositions(persons, personLevels, nodePositions, panel);
            DrawConnections(g, persons, nodePositions, selectedTree.Id);
            DrawNodes(g, persons, nodePositions);

            panel.AutoScrollMinSize = new Size(
                nodePositions.Values.Any() ? nodePositions.Values.Max(p => p.X) + NODE_WIDTH + HORIZONTAL_SPACING : panel.Width,
                (personLevels.Values.Any() ? personLevels.Values.Max() + 1 : 1) * VERTICAL_SPACING + 100
            );
        }

        private void AssignLevels(DataTable persons, Dictionary<int, int> personLevels, int treeId)
        {
            foreach (DataRow person in persons.Rows)
            {
                int personId = Convert.ToInt32(person["ID"]);
                if (!personLevels.ContainsKey(personId))
                {
                    AssignLevelRecursive(personId, persons, personLevels, 0, treeId);
                }
            }
        }

        private void AssignLevelRecursive(int personId, DataTable persons, Dictionary<int, int> personLevels, int level, int treeId)
        {
            if (personLevels.ContainsKey(personId)) return;

            personLevels[personId] = level;

            DataTable children = api.GetChildren(treeId, personId);
            foreach (DataRow child in children.Rows)
            {
                int childId = Convert.ToInt32(child["ID"]);
                AssignLevelRecursive(childId, persons, personLevels, level + 1, treeId);
            }
        }

        private void CalculateNodePositions(DataTable persons, Dictionary<int, int> personLevels, Dictionary<int, Point> nodePositions, Panel panel)
        {
            var levels = personLevels.GroupBy(kvp => kvp.Value)
                                    .OrderBy(g => g.Key)
                                    .ToDictionary(g => g.Key, g => g.Select(kvp => kvp.Key).ToList());

            int maxWidth = 0;
            foreach (var level in levels)
            {
                int levelY = level.Key * VERTICAL_SPACING + 70; // +70 dla ComboBox
                int levelWidth = level.Value.Count * HORIZONTAL_SPACING;
                if (levelWidth > maxWidth) maxWidth = levelWidth;

                int startX = (panel.ClientSize.Width - (level.Value.Count * HORIZONTAL_SPACING)) / 2;
                for (int i = 0; i < level.Value.Count; i++)
                {
                    int personId = level.Value[i];
                    int x = startX + i * HORIZONTAL_SPACING;
                    nodePositions[personId] = new Point(x, levelY);
                }
            }
        }

        private void DrawConnections(Graphics g, DataTable persons, Dictionary<int, Point> nodePositions, int treeId)
        {
            using (Pen pen = new Pen(Color.Black, 2))
            {
                foreach (DataRow person in persons.Rows)
                {
                    int personId = Convert.ToInt32(person["ID"]);
                    if (!nodePositions.ContainsKey(personId)) continue;

                    DataTable parents = api.GetParents(treeId, personId);
                    foreach (DataRow parent in parents.Rows)
                    {
                        int parentId = Convert.ToInt32(parent["ID"]);
                        if (nodePositions.ContainsKey(parentId))
                        {
                            Point childPos = nodePositions[personId];
                            Point parentPos = nodePositions[parentId];

                            g.DrawLine(pen,
                                parentPos.X + NODE_WIDTH / 2, parentPos.Y + NODE_HEIGHT,
                                childPos.X + NODE_WIDTH / 2, childPos.Y);
                        }
                    }
                }
            }
        }

        private void DrawNodes(Graphics g, DataTable persons, Dictionary<int, Point> nodePositions)
        {
            using (Brush maleBrush = new SolidBrush(Color.LightBlue))
            using (Brush femaleBrush = new SolidBrush(Color.LightPink))
            using (Brush textBrush = new SolidBrush(Color.Black))
            using (Pen borderPen = new Pen(Color.Black, 2))
            using (Font font = new Font("Arial", 10))
            {
                foreach (DataRow person in persons.Rows)
                {
                    int personId = Convert.ToInt32(person["ID"]);
                    if (!nodePositions.ContainsKey(personId)) continue;

                    string name = $"{person["Imie"]} {person["Nazwisko"]}";
                    string birthDeath = person["Urodziny"] != DBNull.Value ? person["Urodziny"].ToString() : "";
                    if (person["Smierc"] != DBNull.Value && person["Smierc"].ToString() != "null")
                        birthDeath += $" - {person["Smierc"]}";

                    string gender = person["Plec"].ToString();
                    Point pos = nodePositions[personId];

                    Brush fillBrush = gender == "Mezczyzna" ? maleBrush : femaleBrush;

                    g.FillRectangle(fillBrush, pos.X, pos.Y, NODE_WIDTH, NODE_HEIGHT);
                    g.DrawRectangle(borderPen, pos.X, pos.Y, NODE_WIDTH, NODE_HEIGHT);

                    g.DrawString(name, font, textBrush, pos.X + 5, pos.Y + 10);
                    if (!string.IsNullOrEmpty(birthDeath))
                        g.DrawString(birthDeath, font, textBrush, pos.X + 5, pos.Y + 30);
                }
            }
        }

        private class TreeItem
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public override string ToString() => $"{Id}: {Name}";
        }
    }
}