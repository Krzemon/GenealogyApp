using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace GenealogyApp
{
    public partial class MainForm
    {
        private void InitializeStartTab()
        {
            panel_start.AutoScroll = true;

            Dictionary<string, string> startInfo = new Dictionary<string, string>
            {
                { "Nazwa", "Aplikacja przetwarzająca dane hierarchiczne w oparciu o typ danych xml" },
                { "Autor", "Przemysław Ryś" }            };

            int yOffset = 20;

            foreach (var kvp in startInfo)
            {
                // Szersze etykiety dla "Nazwa" i "Autor"
                int keyMaxWidth = kvp.Key is "Nazwa" or "Autor" ? panel_start.ClientSize.Width - 20 : panel_start.ClientSize.Width - 40;
                int valueMaxWidth = kvp.Key is "Nazwa" or "Autor" ? panel_start.ClientSize.Width - 40 : panel_start.ClientSize.Width - 60;

                Label labelKey = new Label
                {
                    Location = new Point(20, yOffset),
                    AutoSize = true,
                    Font = new Font("Segoe UI", 12, FontStyle.Bold),
                    Text = $"{kvp.Key}:",
                    MaximumSize = new Size(keyMaxWidth, 0)
                };
                panel_start.Controls.Add(labelKey);

                Label labelValue = new Label
                {
                    Location = new Point(40, yOffset + labelKey.Height + 5),
                    AutoSize = true,
                    Font = new Font("Segoe UI", 10, FontStyle.Regular),
                    Text = kvp.Value,
                    MaximumSize = new Size(valueMaxWidth, 0)
                };
                panel_start.Controls.Add(labelValue);

                labelKey.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                labelValue.Anchor = AnchorStyles.Top | AnchorStyles.Left;

                yOffset += labelKey.Height + labelValue.Height + 15;
            }

            panel_start.Resize += (s, e) => UpdateLabelsLayout();
            UpdateLabelsLayout();
        }

        private void UpdateLabelsLayout()
        {
            int currentY = 20;

            var labels = new List<Label>();
            foreach (Control ctrl in panel_start.Controls)
            {
                if (ctrl is Label lbl)
                    labels.Add(lbl);
            }

            for (int i = 0; i < labels.Count; i += 2)
            {
                if (i + 1 >= labels.Count) break;

                Label labelKey = labels[i];
                Label labelValue = labels[i + 1];

                // Dynamiczne dopasowanie MaximumSize dla Nazwa i Autor
                int keyMaxWidth = labelKey.Text.StartsWith("Nazwa:") || labelKey.Text.StartsWith("Autor:")
                    ? panel_start.ClientSize.Width - 20
                    : panel_start.ClientSize.Width - 40;
                int valueMaxWidth = labelKey.Text.StartsWith("Nazwa:") || labelKey.Text.StartsWith("Autor:")
                    ? panel_start.ClientSize.Width - 40
                    : panel_start.ClientSize.Width - 60;

                labelKey.MaximumSize = new Size(keyMaxWidth, 0);
                labelValue.MaximumSize = new Size(valueMaxWidth, 0);

                labelKey.Height = TextRenderer.MeasureText(labelKey.Text, labelKey.Font, new Size(keyMaxWidth, 0), TextFormatFlags.WordBreak).Height;
                labelValue.Height = TextRenderer.MeasureText(labelValue.Text, labelValue.Font, new Size(valueMaxWidth, 0), TextFormatFlags.WordBreak).Height;

                labelKey.Location = new Point(20, currentY);
                labelValue.Location = new Point(40, currentY + labelKey.Height + 5);

                currentY += labelKey.Height + labelValue.Height + 15;
            }

            panel_start.AutoScrollMinSize = new Size(0, currentY);
        }
    }
}