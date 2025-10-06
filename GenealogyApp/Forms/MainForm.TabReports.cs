using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using GenealogyApp.API;

namespace GenealogyApp
{
    public partial class MainForm
    {
        private ComboBox comboBoxReportsTree;
        private ComboBox comboBoxPersonId;
        private Button buttonAddPerson;
        private Button buttonEditPerson;
        private Button buttonDeletePerson;
        private Button buttonShowParents;
        private Button buttonShowChildren;
        private Button buttonShowSiblings;
        private Label labelResultsHeader;
        private DataGridView dataGridResults;
        private Panel panelVisual;

        private class PersonItem
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public override string ToString() => Name;
        }

        private void InitializeReportsTab()
        {
            // Inicjalizacja API (analogicznie do MainForm.Trees.cs)
            if (api == null)
                api = new GenealogyApi(connectionString);

            Label labelTree = new Label
            {
                Text = "Wybierz drzewo:",
                Location = new Point(20, 20),
                AutoSize = true
            };
            panel_reports.Controls.Add(labelTree);

            comboBoxReportsTree = new ComboBox
            {
                Location = new Point(20, 45),
                Width = 300,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            comboBoxReportsTree.SelectedIndexChanged += (s, e) => LoadPersonIds();
            panel_reports.Controls.Add(comboBoxReportsTree);

            Label labelPerson = new Label
            {
                Text = "Wybierz osobę:",
                Location = new Point(20, 80),
                AutoSize = true
            };
            panel_reports.Controls.Add(labelPerson);

            comboBoxPersonId = new ComboBox
            {
                Location = new Point(20, 105),
                Width = 300, // Szerszy, aby pomieścić imię i nazwisko
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            comboBoxPersonId.SelectedIndexChanged += (s, e) => UpdatePersonInfo();
            panel_reports.Controls.Add(comboBoxPersonId);

            Button buttonAddPerson = new Button
            {
                Text = "Dodaj osobę",
                Location = new Point(340, 45),
                Width = 120
            };
            buttonAddPerson.Click += (s, e) => AddPerson();
            panel_reports.Controls.Add(buttonAddPerson);

            Button buttonEditPerson = new Button
            {
                Text = "Edytuj osobę",
                Location = new Point(470, 45),
                Width = 120
            };
            buttonEditPerson.Click += (s, e) => EditPerson();
            panel_reports.Controls.Add(buttonEditPerson);

            Button buttonDeletePerson = new Button
            {
                Text = "Usuń osobę",
                Location = new Point(600, 45),
                Width = 120
            };
            buttonDeletePerson.Click += (s, e) => DeletePerson();
            panel_reports.Controls.Add(buttonDeletePerson);



            buttonShowParents = new Button
            {
                Text = "Pokaż rodziców",
                Location = new Point(340, 105),
                Width = 120
            };
            buttonShowParents.Click += (s, e) => ShowParents();
            panel_reports.Controls.Add(buttonShowParents);

            buttonShowChildren = new Button
            {
                Text = "Pokaż dzieci",
                Location = new Point(470, 105),
                Width = 120
            };
            buttonShowChildren.Click += (s, e) => ShowChildren();
            panel_reports.Controls.Add(buttonShowChildren);

            buttonShowSiblings = new Button
            {
                Text = "Pokaż rodzeństwo",
                Location = new Point(600, 105),
                Width = 140
            };
            buttonShowSiblings.Click += (s, e) => ShowSiblings();
            panel_reports.Controls.Add(buttonShowSiblings);

            labelResultsHeader = new Label
            {
                Location = new Point(20, 150),
                Size = new Size(1000, 20),
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            panel_reports.Controls.Add(labelResultsHeader);

            dataGridResults = new DataGridView
            {
                Location = new Point(20, 180),
                Size = new Size(1000, 200), // Szersza tabela
                ReadOnly = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };
            panel_reports.Controls.Add(dataGridResults);

            panelVisual = new Panel
            {
                Location = new Point(20, 390),
                Size = new Size(1000, 200), // Dopasowana szerokość do tabeli
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.White
            };
            panel_reports.Controls.Add(panelVisual);

            LoadTreesForReports();
        }

        private void LoadTreesForReports()
        {
            comboBoxReportsTree.Items.Clear();
            DataTable trees = api.GetAllFamilyTrees();
            foreach (DataRow row in trees.Rows)
            {
                comboBoxReportsTree.Items.Add(new TreeItem
                {
                    Id = Convert.ToInt32(row["DrzewoID"]),
                    Name = row["Nazwa"].ToString()
                });
            }
            if (comboBoxReportsTree.Items.Count > 0)
                comboBoxReportsTree.SelectedIndex = 0;
        }

        private void AddPerson()
        {
            if (comboBoxReportsTree.SelectedItem is not TreeItem tree)
            {
                MessageBox.Show("Wybierz drzewo, do którego chcesz dodać osobę.", "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var form = new PersonForm(tree.Id); // formularz dodawania
            form.Api = api; // ważne!
            //form.ShowDialog();

            if (form.ShowDialog() == DialogResult.OK)
            {
                LoadPersonIds(); // odświeżenie listy osób
            }
        }

        private void EditPerson()
        {
            if (comboBoxReportsTree.SelectedItem is not TreeItem tree)
            {
                MessageBox.Show("Wybierz drzewo, w którym chcesz edytować osobę.", "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (comboBoxPersonId.SelectedItem is not PersonItem person)
            {
                MessageBox.Show("Wybierz osobę do edycji.", "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var form = new PersonForm(tree.Id, person.Id); // konstruktor przyjmujący ID drzewa i osoby
            form.Api = api; // ustawiamy Api tak jak w AddPerson
            //form.ShowDialog();

            if (form.ShowDialog() == DialogResult.OK)
            {
                LoadPersonIds(); // odświeżenie listy osób po edycji
            }
        }

        private void DeletePerson()
        {
            if (comboBoxReportsTree.SelectedItem is not TreeItem tree || comboBoxPersonId.SelectedItem is not PersonItem person)
            {
                MessageBox.Show("Wybierz osobę do usunięcia.", "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var result = MessageBox.Show($"Czy na pewno chcesz usunąć osobę: {person.Name}?", "Potwierdzenie", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (result == DialogResult.Yes)
            {
                if (api.DeletePerson(tree.Id, person.Id))
                {
                    MessageBox.Show("Osoba została usunięta.");
                    LoadPersonIds();
                }
                else
                {
                    MessageBox.Show("Nie udało się usunąć osoby.", "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void LoadPersonIds()
        {
            comboBoxPersonId.Items.Clear();
            labelResultsHeader.Text = "";
            dataGridResults.DataSource = null;
            panelVisual.Controls.Clear();

            if (comboBoxReportsTree.SelectedItem is TreeItem tree)
            {
                DataTable persons = api.GetAllPersons(tree.Id);
                foreach (DataRow row in persons.Rows)
                {
                    comboBoxPersonId.Items.Add(new PersonItem
                    {
                        Id = Convert.ToInt32(row["ID"]),
                        Name = $"{row["Imie"]} {row["Nazwisko"]} (ID: {row["ID"]})"
                    });
                }
                if (comboBoxPersonId.Items.Count > 0)
                    comboBoxPersonId.SelectedIndex = 0;
            }
        }

        private void UpdatePersonInfo()
        {
            panelVisual.Controls.Clear();
            dataGridResults.DataSource = null;

            if (comboBoxReportsTree.SelectedItem is not TreeItem tree || comboBoxPersonId.SelectedItem is not PersonItem person)
            {
                labelResultsHeader.Text = "";
                return;
            }

            DataTable personData = api.GetPersonById(tree.Id, person.Id);
            if (personData.Rows.Count == 0)
            {
                labelResultsHeader.Text = $"Osoba {person.Name} nie istnieje.";
                return;
            }

            string personName = $"{personData.Rows[0]["Imie"]} {personData.Rows[0]["Nazwisko"]}";
            string personAge = CalculateAge(personData.Rows[0]);
            string status = IsAlive(personData.Rows[0]) ? "żyje" : "nie żyje";
            labelResultsHeader.Text = $"Informacje o osobie {personName} (ID: {person.Id}), wiek: {personAge}, status: {status}";
        }

        private bool IsAlive(DataRow person)
        {
            string deathDateStr = person["Smierc"].ToString();
            return string.IsNullOrEmpty(deathDateStr) || deathDateStr.Trim().ToLower() == "null";
        }

        private void ShowParents()
        {
            panelVisual.Controls.Clear();
            dataGridResults.DataSource = null;

            if (comboBoxReportsTree.SelectedItem is not TreeItem tree || comboBoxPersonId.SelectedItem is not PersonItem person)
            {
                MessageBox.Show("Wybierz drzewo i osobę.", "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataTable personData = api.GetPersonById(tree.Id, person.Id);
            if (personData.Rows.Count == 0)
            {
                labelResultsHeader.Text = $"Osoba {person.Name} nie istnieje.";
                return;
            }

            string personName = $"{personData.Rows[0]["Imie"]} {personData.Rows[0]["Nazwisko"]}";
            string personAge = CalculateAge(personData.Rows[0]);
            string status = IsAlive(personData.Rows[0]) ? "żyje" : "nie żyje";

            DataTable parents = api.GetParents(tree.Id, person.Id);
            if (parents.Rows.Count == 0)
            {
                labelResultsHeader.Text = $"Brak rodziców dla osoby {personName} (ID: {person.Id}), wiek: {personAge}, status: {status}.";
                return;
            }

            DataTable parentsWithAgeAndChildren = AddAgeAndChildrenCount(parents, tree.Id);
            labelResultsHeader.Text = $"Rodzice osoby {personName} (ID: {person.Id}), wiek: {personAge}, status: {status}:";
            dataGridResults.DataSource = parentsWithAgeAndChildren;

            int x = 20;
            foreach (DataRow row in parents.Rows)
            {
                string name = $"{row["Imie"]} {row["Nazwisko"]}";
                string plec = row["Plec"].ToString();
                DrawStickman(x, 10, name, plec.StartsWith("K"), panelVisual);
                x += 120;
            }
        }

        private void ShowChildren()
        {
            panelVisual.Controls.Clear();
            dataGridResults.DataSource = null;

            if (comboBoxReportsTree.SelectedItem is not TreeItem tree || comboBoxPersonId.SelectedItem is not PersonItem person)
            {
                MessageBox.Show("Wybierz drzewo i osobę.", "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataTable personData = api.GetPersonById(tree.Id, person.Id);
            if (personData.Rows.Count == 0)
            {
                labelResultsHeader.Text = $"Osoba {person.Name} nie istnieje.";
                return;
            }

            string personName = $"{personData.Rows[0]["Imie"]} {personData.Rows[0]["Nazwisko"]}";
            string personAge = CalculateAge(personData.Rows[0]);
            string status = IsAlive(personData.Rows[0]) ? "żyje" : "nie żyje";

            DataTable children = api.GetChildren(tree.Id, person.Id);
            if (children.Rows.Count == 0)
            {
                labelResultsHeader.Text = $"Brak dzieci dla osoby {personName} (ID: {person.Id}), wiek: {personAge}, status: {status}.";
                return;
            }

            DataTable childrenWithAgeAndChildren = AddAgeAndChildrenCount(children, tree.Id);
            labelResultsHeader.Text = $"Dzieci osoby {personName} (ID: {person.Id}), wiek: {personAge}, status: {status}:";
            dataGridResults.DataSource = childrenWithAgeAndChildren;

            int x = 20;
            foreach (DataRow row in children.Rows)
            {
                string name = $"{row["Imie"]} {row["Nazwisko"]}";
                string plec = row["Plec"].ToString();
                DrawStickman(x, 10, name, plec.StartsWith("K"), panelVisual);
                x += 120;
            }
        }

        private void ShowSiblings()
        {
            panelVisual.Controls.Clear();
            dataGridResults.DataSource = null;

            if (comboBoxReportsTree.SelectedItem is not TreeItem tree || comboBoxPersonId.SelectedItem is not PersonItem person)
            {
                MessageBox.Show("Wybierz drzewo i osobę.", "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataTable personData = api.GetPersonById(tree.Id, person.Id);
            if (personData.Rows.Count == 0)
            {
                labelResultsHeader.Text = $"Osoba {person.Name} nie istnieje.";
                return;
            }

            string personName = $"{personData.Rows[0]["Imie"]} {personData.Rows[0]["Nazwisko"]}";
            string personAge = CalculateAge(personData.Rows[0]);
            string status = IsAlive(personData.Rows[0]) ? "żyje" : "nie żyje";
            string fatherId = personData.Rows[0]["Ojciec_id"].ToString();
            string motherId = personData.Rows[0]["Matka_id"].ToString();

            bool hasFather = !string.IsNullOrEmpty(fatherId) && fatherId.Trim().ToLower() != "null";
            bool hasMother = !string.IsNullOrEmpty(motherId) && motherId.Trim().ToLower() != "null";

            if (!hasFather && !hasMother)
            {
                labelResultsHeader.Text = $"Brak rodzeństwa dla osoby {personName} (ID: {person.Id}), wiek: {personAge}, status: {status}, ponieważ nie ma przypisanych rodziców.";
                return;
            }

            DataTable allPersons = api.GetAllPersons(tree.Id);
            string filter = "";
            if (hasFather && hasMother)
                filter = $"(Ojciec_id = '{fatherId}' AND Matka_id = '{motherId}')";
            else if (hasFather)
                filter = $"Ojciec_id = '{fatherId}'";
            else if (hasMother)
                filter = $"Matka_id = '{motherId}'";

            filter += $" AND ID <> {person.Id}";
            DataRow[] siblings = allPersons.Select(filter);

            DataTable siblingsTable = allPersons.Clone();
            foreach (var row in siblings)
                siblingsTable.ImportRow(row);

            if (siblingsTable.Rows.Count == 0)
            {
                labelResultsHeader.Text = $"Brak rodzeństwa dla osoby {personName} (ID: {person.Id}), wiek: {personAge}, status: {status}.";
                return;
            }

            DataTable siblingsWithAgeAndChildren = AddAgeAndChildrenCount(siblingsTable, tree.Id);
            labelResultsHeader.Text = $"Rodzeństwo osoby {personName} (ID: {person.Id}), wiek: {personAge}, status: {status}:";
            dataGridResults.DataSource = siblingsWithAgeAndChildren;

            int x = 20;
            foreach (DataRow row in siblingsTable.Rows)
            {
                string name = $"{row["Imie"]} {row["Nazwisko"]}";
                string plec = row["Plec"].ToString();
                DrawStickman(x, 10, name, plec.StartsWith("K"), panelVisual);
                x += 120;
            }
        }

        private DataTable AddAgeAndChildrenCount(DataTable inputTable, int treeId)
        {
            DataTable resultTable = inputTable.Clone();
            resultTable.Columns.Add("Wiek", typeof(string));
            resultTable.Columns.Add("Liczba dzieci", typeof(int));

            foreach (DataRow row in inputTable.Rows)
            {
                DataRow newRow = resultTable.NewRow();
                foreach (DataColumn col in inputTable.Columns)
                {
                    newRow[col.ColumnName] = row[col.ColumnName];
                }

                newRow["Wiek"] = CalculateAge(row);
                int personId = Convert.ToInt32(row["ID"]);
                DataTable children = api.GetChildren(treeId, personId);
                newRow["Liczba dzieci"] = children.Rows.Count;

                resultTable.Rows.Add(newRow);
            }

            resultTable.Columns["Wiek"].SetOrdinal(resultTable.Columns.Count - 1);
            resultTable.Columns["Liczba dzieci"].SetOrdinal(resultTable.Columns.Count - 2);

            return resultTable;
        }

        private string CalculateAge(DataRow person)
        {
            string birthDateStr = person["Urodziny"].ToString();
            if (string.IsNullOrEmpty(birthDateStr))
                return "brak danych";

            if (!DateTime.TryParse(birthDateStr, out DateTime birthDate))
                return "błędna data urodzenia";

            DateTime currentDate = DateTime.Now;
            string deathDateStr = person["Smierc"].ToString();

            DateTime endDate;
            if (string.IsNullOrEmpty(deathDateStr) || deathDateStr.Trim().ToLower() == "null")
            {
                endDate = currentDate;
            }
            else
            {
                if (!DateTime.TryParse(deathDateStr, out endDate))
                    return "błędna data śmierci";
            }

            int age = endDate.Year - birthDate.Year;
            if (endDate < birthDate.AddYears(age))
                age--;
            return age.ToString();
        }

        private void DrawStickman(int x, int y, string label, bool isFemale, Panel panel)
        {
            Panel stickman = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(80, 120)
            };

            stickman.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                Pen pen = new Pen(isFemale ? Color.Pink : Color.Blue, 2);

                // Głowa
                g.DrawEllipse(pen, 30, 10, 20, 20);

                // Włosy dla kobiet (dłuższe)
                if (isFemale)
                {
                    g.DrawArc(pen, 28, 8, 24, 14, 0, 180);
                    g.DrawLine(pen, 28, 15, 28, 40);
                    g.DrawLine(pen, 52, 15, 52, 40);
                }

                // Tułów
                g.DrawLine(pen, 40, 30, 40, 70);

                // Ręce
                g.DrawLine(pen, 20, 40, 60, 40);

                // Nogi
                g.DrawLine(pen, 40, 70, 30, 90);
                g.DrawLine(pen, 40, 70, 50, 90);
            };

            Label lbl = new Label
            {
                Text = label,
                Location = new Point(x, y + 120),
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleCenter
            };

            panel.Controls.Add(stickman);
            panel.Controls.Add(lbl);
        }
    }
}