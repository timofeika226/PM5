using RentalEquipmentSystem.Data;
using RentalEquipmentSystem.Models;

namespace RentalEquipmentSystem.Forms;

/// <summary>
/// Рисунок 9 — форма добавления или редактирования записи (оборудование).
/// </summary>
public class EquipmentEditForm : Form
{
    private readonly EquipmentItem? _existing;
    private TextBox txtName = null!;
    private TextBox txtCategory = null!;
    private TextBox txtRate = null!;
    private TextBox txtQuantity = null!;
    private TextBox txtDescription = null!;
    private CheckBox chkAvailable = null!;

    public EquipmentEditForm(EquipmentItem? existing = null)
    {
        _existing = existing;
        InitializeForm();
    }

    private void InitializeForm()
    {
        Text = _existing == null ? "Добавление оборудования" : "Редактирование оборудования";
        Size = new Size(440, 360);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        Controls.Add(new Label { Text = "Название:", Location = new Point(20, 25), Size = new Size(110, 25) });
        txtName = new TextBox { Location = new Point(140, 25), Size = new Size(260, 25) };

        Controls.Add(new Label { Text = "Категория:", Location = new Point(20, 65), Size = new Size(110, 25) });
        txtCategory = new TextBox { Location = new Point(140, 65), Size = new Size(260, 25) };

        Controls.Add(new Label { Text = "Ставка/день:", Location = new Point(20, 105), Size = new Size(110, 25) });
        txtRate = new TextBox { Location = new Point(140, 105), Size = new Size(260, 25) };

        Controls.Add(new Label { Text = "Количество:", Location = new Point(20, 145), Size = new Size(110, 25) });
        txtQuantity = new TextBox { Location = new Point(140, 145), Size = new Size(260, 25), Text = "1" };

        Controls.Add(new Label { Text = "Описание:", Location = new Point(20, 185), Size = new Size(110, 25) });
        txtDescription = new TextBox { Location = new Point(140, 185), Size = new Size(260, 25) };

        chkAvailable = new CheckBox { Text = "Доступно для аренды", Location = new Point(140, 220), Size = new Size(200, 25), Checked = true };

        var btnSave = new Button { Text = "Сохранить", Location = new Point(140, 260), Size = new Size(100, 35), BackColor = Color.LightGreen };
        btnSave.Click += BtnSave_Click;

        var btnCancel = new Button { Text = "Отмена", Location = new Point(250, 260), Size = new Size(100, 35), DialogResult = DialogResult.Cancel };

        Controls.AddRange([txtName, txtCategory, txtRate, txtQuantity, txtDescription, chkAvailable, btnSave, btnCancel]);

        if (_existing != null)
        {
            txtName.Text = _existing.Name;
            txtCategory.Text = _existing.Category;
            txtRate.Text = _existing.DailyRate.ToString("0.##");
            txtQuantity.Text = _existing.Quantity.ToString();
            txtDescription.Text = _existing.Description;
            chkAvailable.Checked = _existing.IsAvailable;
        }

        AcceptButton = btnSave;
        CancelButton = btnCancel;
    }

    private void BtnSave_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtName.Text) || string.IsNullOrWhiteSpace(txtCategory.Text))
        {
            MessageBox.Show("Заполните название и категорию.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!decimal.TryParse(txtRate.Text, out var rate) || rate <= 0)
        {
            MessageBox.Show("Введите корректную ставку.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!int.TryParse(txtQuantity.Text, out var qty) || qty < 1)
        {
            MessageBox.Show("Введите корректное количество.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_existing == null)
        {
            DatabaseInitializer.AddEquipment(
                txtName.Text.Trim(), txtCategory.Text.Trim(), rate, qty, txtDescription.Text.Trim());
        }
        else
        {
            DatabaseInitializer.UpdateEquipment(
                _existing.Id,
                txtName.Text.Trim(),
                txtCategory.Text.Trim(),
                rate,
                qty,
                txtDescription.Text.Trim(),
                chkAvailable.Checked);
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}
