using System;
using System.Data;
using System.IO;
using System.Windows.Forms;
using System.Xml;
using GenealogyApp.API;

namespace GenealogyApp
{
    public partial class MainForm
    {
        private IGenealogyApi api;

        private ComboBox comboBoxTrees;
        private DataGridView dataGridPersons;

        // Klasa Prompt wbudowana w MainForm
        private static class Prompt
        {
            public static string ShowDialog(string text, string caption)
            {
                Form prompt = new Form()
                {
                    Width = 400,
                    Height = 150,
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    Text = caption,
                    StartPosition = FormStartPosition.CenterScreen
                };

                Label label = new Label() { Left = 20, Top = 20, Text = text, AutoSize = true };
                TextBox textBox = new TextBox() { Left = 20, Top = 50, Width = 340 };
                Button confirmation = new Button() { Text = "OK", Left = 280, Width = 80, Top = 80, DialogResult = DialogResult.OK };

                prompt.Controls.Add(label);
                prompt.Controls.Add(textBox);
                prompt.Controls.Add(confirmation);
                prompt.AcceptButton = confirmation;

                return prompt.ShowDialog() == DialogResult.OK ? textBox.Text : "";
            }
        }

        private void InitializeTreesTab()
        {
            api = new GenealogyApi(connectionString);

            // Etykieta
            Label labelHeader = new Label
            {
                Text = "Zarządzanie drzewami i osobami",
                Location = new System.Drawing.Point(20, 20),
                AutoSize = true
            };
            panel_trees.Controls.Add(labelHeader);

            // ComboBox z drzewami
            comboBoxTrees = new ComboBox
            {
                Location = new System.Drawing.Point(20, 60),
                Width = 400,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            comboBoxTrees.SelectedIndexChanged += (s, e) => LoadPersons();
            panel_trees.Controls.Add(comboBoxTrees);

            // Przycisk - Utwórz drzewo
            Button buttonCreate = new Button
            {
                Text = "Utwórz drzewo",
                Location = new System.Drawing.Point(440, 60),
                Width = 120
            };
            buttonCreate.Click += (s, e) => CreateTree();
            panel_trees.Controls.Add(buttonCreate);

            // Przycisk - Importuj
            Button buttonImport = new Button
            {
                Text = "Importuj XML",
                Location = new System.Drawing.Point(570, 60),
                Width = 120
            };
            buttonImport.Click += (s, e) => ImportTree();
            panel_trees.Controls.Add(buttonImport);

            // Przycisk - Eksportuj
            Button buttonExport = new Button
            {
                Text = "Eksportuj XML",
                Location = new System.Drawing.Point(700, 60),
                Width = 120
            };
            buttonExport.Click += (s, e) => ExportTree();
            panel_trees.Controls.Add(buttonExport);

            // Przycisk - Pokaż XML
            Button buttonViewXml = new Button
            {
                Text = "Pokaż XML drzewa",
                Location = new System.Drawing.Point(830, 60),
                Width = 120
            };
            buttonViewXml.Click += (s, e) => ViewTreeXml();
            panel_trees.Controls.Add(buttonViewXml);

            // DataGrid - osoby
            dataGridPersons = new DataGridView
            {
                Location = new System.Drawing.Point(20, 100),
                Size = new System.Drawing.Size(920, 350),
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };
            panel_trees.Controls.Add(dataGridPersons);

            LoadTrees();
        }

        private class TreeItem
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public override string ToString() => $"{Id}: {Name}";
        }
        private void ViewTreeXml()
        {
            if (comboBoxTrees.SelectedItem is TreeItem selectedTree)
            {
                DataTable data = api.GetFamilyTreeById(selectedTree.Id);
                if (data.Rows.Count > 0)
                {
                    try
                    {
                        // Wczytaj XML do XmlDocument
                        XmlDocument doc = new XmlDocument();
                        doc.LoadXml(data.Rows[0]["StrukturaXML"].ToString());

                        // Ustawienia formatowania XML
                        XmlWriterSettings settings = new XmlWriterSettings
                        {
                            Indent = true,
                            IndentChars = "    ",
                            NewLineChars = "\r\n",
                            NewLineHandling = NewLineHandling.Replace
                        };

                        // Zapisz sformatowany XML do ciągu
                        string formattedXml;
                        using (StringWriter stringWriter = new StringWriter())
                        using (XmlWriter writer = XmlWriter.Create(stringWriter, settings))
                        {
                            doc.Save(writer);
                            formattedXml = stringWriter.ToString();
                        }

                        // Utwórz nowe okno
                        Form xmlForm = new Form
                        {
                            Text = $"Drzewo {selectedTree.Name} - Struktura XML",
                            Width = 600,
                            Height = 400, // Ustalona wysokość
                            FormBorderStyle = FormBorderStyle.FixedSingle,
                            StartPosition = FormStartPosition.CenterScreen,
                            MaximizeBox = false,
                            MinimizeBox = false
                        };

                        // Utwórz TextBox z paskiem przewijania
                        TextBox textBoxXml = new TextBox
                        {
                            Multiline = true,
                            ScrollBars = ScrollBars.Vertical, // Włącz pionowy pasek przewijania
                            ReadOnly = true,
                            Font = new System.Drawing.Font("Consolas", 10), // Czcionka monospacowa dla lepszej czytelności
                            Text = formattedXml,
                            Dock = DockStyle.Fill // Wypełnij całe okno
                        };

                        // Przycisk Zamknij
                        Button closeButton = new Button
                        {
                            Text = "Zamknij",
                            Width = 80,
                            Height = 30,
                            DialogResult = DialogResult.OK,
                            Anchor = AnchorStyles.Bottom | AnchorStyles.Right
                        };
                        closeButton.Location = new System.Drawing.Point(xmlForm.ClientSize.Width - closeButton.Width - 10, xmlForm.ClientSize.Height - closeButton.Height - 10);
                        closeButton.Click += (s, e) => xmlForm.Close();

                        // Dodaj kontrolki do okna
                        xmlForm.Controls.Add(textBoxXml);
                        xmlForm.Controls.Add(closeButton);

                        // Ustaw przycisk Zamknij jako domyślny
                        xmlForm.AcceptButton = closeButton;

                        // Wyświetl okno
                        xmlForm.ShowDialog();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Błąd formatowania XML: " + ex.Message);
                    }
                }
                else
                {
                    MessageBox.Show("Nie znaleziono danych drzewa.");
                }
            }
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

        private void LoadPersons()
        {
            if (comboBoxTrees.SelectedItem is TreeItem selectedTree)
            {
                DataTable persons = api.GetAllPersons(selectedTree.Id);
                dataGridPersons.DataSource = persons;
            }
        }

        private void CreateTree()
        {
            string name = Prompt.ShowDialog("Podaj nazwę nowego drzewa:", "Tworzenie drzewa");
            if (!string.IsNullOrWhiteSpace(name))
            {
                api.CreateFamilyTree(name);
                LoadTrees();
            }
        }

        private void ImportTree()
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Filter = "Pliki XML (*.xml)|*.xml"
            };

            if (dialog.ShowDialog() == DialogResult.OK)
            {
                string xml = File.ReadAllText(dialog.FileName);
                string name = Prompt.ShowDialog("Podaj nazwę drzewa:", "Import XML");

                try
                {
                    api.ImportTreeFromXml(name, xml);
                    LoadTrees();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Błąd importu: " + ex.Message);
                }
            }
        }

        private void ExportTree()
        {
            if (comboBoxTrees.SelectedItem is TreeItem selectedTree)
            {
                string xml = api.ExportTreeToXml(selectedTree.Id);
                SaveFileDialog dialog = new SaveFileDialog
                {
                    Filter = "Pliki XML (*.xml)|*.xml"
                };

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        // Wczytaj XML do XmlDocument
                        XmlDocument doc = new XmlDocument();
                        doc.LoadXml(xml);

                        // Ustawienia formatowania XML
                        XmlWriterSettings settings = new XmlWriterSettings
                        {
                            Indent = true, // Włącz wcięcia
                            IndentChars = "    ", // Użyj 4 spacji jako wcięcia
                            NewLineChars = "\r\n", // Użyj standardowego znaku nowej linii
                            NewLineHandling = NewLineHandling.Replace
                        };

                        // Zapisz sformatowany XML do pliku
                        using (XmlWriter writer = XmlWriter.Create(dialog.FileName, settings))
                        {
                            doc.Save(writer);
                        }

                        MessageBox.Show("Eksport zakończony.");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Błąd eksportu: " + ex.Message);
                    }
                }
            }
        }
    }
}