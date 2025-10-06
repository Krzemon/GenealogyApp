using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using GenealogyApp.API;

public class PersonForm : Form
{
    public IGenealogyApi Api { get; set; }
    private readonly int treeId;
    private readonly int? personId;

    private TextBox textBoxFirstName;
    private TextBox textBoxLastName;
    private TextBox textBoxGender;
    private TextBox textBoxFatherId;
    private TextBox textBoxMotherId;
    private DateTimePicker dateTimePickerBirth;
    private DateTimePicker dateTimePickerDeath;
    private Button buttonSave;
    private Button buttonCancel;

    public PersonForm(int treeId, int? personId = null)
    {
        this.treeId = treeId;
        this.personId = personId;

        InitializeFormControls();
        // Nie ładujemy danych tutaj - Api może nie być jeszcze ustawione
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);

        if (personId.HasValue)
        {
            if (Api == null)
            {
                MessageBox.Show("Api musi być ustawione przed użyciem PersonForm.", "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close();
                return;
            }

            LoadPersonData();
        }
    }

    private void InitializeFormControls()
    {
        this.Text = personId.HasValue ? "Edytuj osobę" : "Dodaj osobę";
        this.Size = new Size(400, 400);
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.StartPosition = FormStartPosition.CenterParent;

        Label labelFirstName = new Label() { Text = "Imię:", Left = 20, Top = 20, Width = 100 };
        textBoxFirstName = new TextBox() { Left = 130, Top = 18, Width = 200 };

        Label labelLastName = new Label() { Text = "Nazwisko:", Left = 20, Top = 60, Width = 100 };
        textBoxLastName = new TextBox() { Left = 130, Top = 58, Width = 200 };

        Label labelGender = new Label() { Text = "Płeć (M/K):", Left = 20, Top = 100, Width = 100 };
        textBoxGender = new TextBox() { Left = 130, Top = 98, Width = 50, MaxLength = 1 };

        Label labelFatherId = new Label() { Text = "ID Ojca:", Left = 20, Top = 140, Width = 100 };
        textBoxFatherId = new TextBox() { Left = 130, Top = 138, Width = 100 };

        Label labelMotherId = new Label() { Text = "ID Matki:", Left = 20, Top = 180, Width = 100 };
        textBoxMotherId = new TextBox() { Left = 130, Top = 178, Width = 100 };

        Label labelBirth = new Label() { Text = "Data urodzenia:", Left = 20, Top = 220, Width = 100 };
        dateTimePickerBirth = new DateTimePicker() { Left = 130, Top = 218, Width = 200, Format = DateTimePickerFormat.Short };

        Label labelDeath = new Label() { Text = "Data śmierci:", Left = 20, Top = 260, Width = 100 };
        dateTimePickerDeath = new DateTimePicker() { Left = 130, Top = 258, Width = 200, Format = DateTimePickerFormat.Short };
        dateTimePickerDeath.ShowCheckBox = true;

        buttonSave = new Button() { Text = "Zapisz", Left = 130, Width = 80, Top = 310, DialogResult = DialogResult.OK };
        buttonCancel = new Button() { Text = "Anuluj", Left = 250, Width = 80, Top = 310, DialogResult = DialogResult.Cancel };

        buttonSave.Click += buttonSave_Click;
        buttonCancel.Click += buttonCancel_Click;

        Controls.Add(labelFirstName);
        Controls.Add(textBoxFirstName);
        Controls.Add(labelLastName);
        Controls.Add(textBoxLastName);
        Controls.Add(labelGender);
        Controls.Add(textBoxGender);
        Controls.Add(labelFatherId);
        Controls.Add(textBoxFatherId);
        Controls.Add(labelMotherId);
        Controls.Add(textBoxMotherId);
        Controls.Add(labelBirth);
        Controls.Add(dateTimePickerBirth);
        Controls.Add(labelDeath);
        Controls.Add(dateTimePickerDeath);
        Controls.Add(buttonSave);
        Controls.Add(buttonCancel);
    }

    private void LoadPersonData()
    {
        DataTable data = Api.GetPersonById(treeId, personId.Value);
        if (data.Rows.Count == 0) return;

        DataRow row = data.Rows[0];

        textBoxFirstName.Text = row["Imie"].ToString();
        textBoxLastName.Text = row["Nazwisko"].ToString();
        textBoxGender.Text = row["Plec"].ToString();

        textBoxFatherId.Text = row["Ojciec_id"].ToString();
        textBoxMotherId.Text = row["Matka_id"].ToString();

        if (DateTime.TryParse(row["Urodziny"].ToString(), out DateTime dt))
            dateTimePickerBirth.Value = dt;

        if (DateTime.TryParse(row["Smierc"].ToString(), out dt))
        {
            dateTimePickerDeath.Value = dt;
            dateTimePickerDeath.Checked = true;
        }
        else
        {
            dateTimePickerDeath.Checked = false;
        }
    }

    private void buttonSave_Click(object sender, EventArgs e)
    {
        if (Api == null)
        {
            MessageBox.Show("Api musi być ustawione przed zapisem danych.", "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        if (string.IsNullOrWhiteSpace(textBoxFirstName.Text))
        {
            MessageBox.Show("Imię jest wymagane.", "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(textBoxLastName.Text))
        {
            MessageBox.Show("Nazwisko jest wymagane.", "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string imie = textBoxFirstName.Text.Trim();
        string nazwisko = textBoxLastName.Text.Trim();
        string plec = textBoxGender.Text.Trim();

        string ojciecIdStr = null;
        if (int.TryParse(textBoxFatherId.Text.Trim(), out int ojc))
            ojciecIdStr = ojc.ToString();

        string matkaIdStr = null;
        if (int.TryParse(textBoxMotherId.Text.Trim(), out int mat))
            matkaIdStr = mat.ToString();

        string dataUrodzeniaStr = dateTimePickerBirth.Checked ? dateTimePickerBirth.Value.ToString("yyyy-MM-dd") : null;
        string dataSmierciStr = dateTimePickerDeath.Checked ? dateTimePickerDeath.Value.ToString("yyyy-MM-dd") : null;

        bool success;

        if (personId.HasValue)
        {
            // Zaktualizuj istniejącą osobę
            success = Api.UpdatePerson(treeId, personId.Value, imie, nazwisko, plec, ojciecIdStr, matkaIdStr, dataUrodzeniaStr, dataSmierciStr);
        }
        else
        {
            // Dodaj nową osobe
            int newId = GetNewPersonId();
            success = Api.AddPerson(treeId, newId, imie, nazwisko, plec, ojciecIdStr, matkaIdStr, dataUrodzeniaStr, dataSmierciStr);
        }

        if (success)
        {
            DialogResult = DialogResult.OK;
            Close();
        }
        else
        {
            MessageBox.Show("Operacja nie powiodła się.", "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void buttonCancel_Click(object sender, EventArgs e)
    {
        DialogResult = DialogResult.Cancel;
        Close();
    }

    private int GetNewPersonId()
    {
        if (Api == null)
            throw new InvalidOperationException("Api must be set before using PersonForm.");

        List<int> existingIds = Api.GetPersonIds(treeId);
        if (existingIds == null || existingIds.Count == 0)
            return 1; // drzewo puste, zaczynamy od 1

        int maxId = existingIds.Max();
        return maxId + 1;
    }

}
