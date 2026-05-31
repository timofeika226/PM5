using RentalEquipmentSystem.Data;
using RentalEquipmentSystem.Models;

namespace RentalEquipmentSystem.Forms;

/// <summary>
/// Рисунок 8 — форма списка основной сущности (оборудование) с CRUD и поиском.
/// </summary>
public class EquipmentListForm : Form
{
    private readonly UserSession _session;
    private DataGridView dgvEquipment = null!;
    private TextBox txtSearch = null!;
    private Button btnAdd = null!;
    private Button btnUpdate = null!;
    private Button btnDelete = null!;

    public EquipmentListForm(UserSession session)
    {
        _session = session;
        InitializeForm();
        LoadEquipment();
    }

    private void InitializeForm()
    {
        Text = "Справочник оборудования";
        Size = new Size(860, 520);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        var lblSearch = new Label { Text = "Поиск:", Location = new Point(15, 18), Size = new Size(50, 25) };
        txtSearch = new TextBox { Location = new Point(70, 15), Size = new Size(280, 25) };

        var btnSearch = new Button { Text = "Найти", Location = new Point(360, 13), Size = new Size(80, 30) };
        btnSearch.Click += btnSearch_Click;

        var btnReset = new Button { Text = "Сброс", Location = new Point(450, 13), Size = new Size(80, 30) };
        btnReset.Click += (_, _) => { txtSearch.Clear(); LoadEquipment(); };

        dgvEquipment = new DataGridView
        {
            Location = new Point(15, 55),
            Size = new Size(810, 360),
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false
        };

        btnAdd = new Button { Text = "Добавить", Location = new Point(15, 430), Size = new Size(110, 35), BackColor = Color.LightGreen };
        btnAdd.Click += btnAdd_Click;

        btnUpdate = new Button { Text = "Изменить", Location = new Point(135, 430), Size = new Size(110, 35) };
        btnUpdate.Click += btnUpdate_Click;

        btnDelete = new Button { Text = "Удалить", Location = new Point(255, 430), Size = new Size(110, 35), BackColor = Color.MistyRose };
        btnDelete.Click += btnDelete_Click;

        var btnClose = new Button { Text = "Закрыть", Location = new Point(715, 430), Size = new Size(110, 35), DialogResult = DialogResult.OK };

        Controls.AddRange([lblSearch, txtSearch, btnSearch, btnReset, dgvEquipment, btnAdd, btnUpdate, btnDelete, btnClose]);

        if (!_session.CanManageEquipment)
        {
            btnAdd.Visible = false;
            btnUpdate.Visible = false;
            btnDelete.Visible = false;
        }
        else if (!_session.IsAdmin)
        {
            btnDelete.Text = "Деактивировать";
        }

        AcceptButton = btnSearch;
    }

    /// <summary>READ — загрузка списка оборудования.</summary>
    private void LoadEquipment(string? searchQuery = null)
    {
        var items = DatabaseInitializer.LoadEquipment(searchQuery);
        dgvEquipment.DataSource = items.Select(e => new
        {
            e.Id,
            e.Name,
            e.Category,
            Ставка_руб_день = e.DailyRate,
            e.Quantity,
            e.Description,
            Доступно = e.IsAvailable ? "Да" : "Нет"
        }).ToList();
    }

    /// <summary>SEARCH — поиск по названию, категории и описанию.</summary>
    private void btnSearch_Click(object? sender, EventArgs e)
    {
        LoadEquipment(txtSearch.Text.Trim());
    }

    /// <summary>CREATE — добавление новой записи.</summary>
    private void btnAdd_Click(object? sender, EventArgs e)
    {
        using var form = new EquipmentEditForm();
        if (form.ShowDialog() == DialogResult.OK)
            LoadEquipment(txtSearch.Text.Trim());
    }

    /// <summary>UPDATE — изменение выбранной записи.</summary>
    private void btnUpdate_Click(object? sender, EventArgs e)
    {
        var item = GetSelectedItem();
        if (item == null)
            return;

        using var form = new EquipmentEditForm(item);
        if (form.ShowDialog() == DialogResult.OK)
            LoadEquipment(txtSearch.Text.Trim());
    }

    /// <summary>DELETE — удаление (admin) или деактивация (operator).</summary>
    private void btnDelete_Click(object? sender, EventArgs e)
    {
        var item = GetSelectedItem();
        if (item == null)
            return;

        if (_session.IsAdmin)
        {
            if (MessageBox.Show($"Удалить «{item.Name}» из базы?", "Подтверждение",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            DatabaseInitializer.DeleteEquipment(item.Id);
        }
        else
        {
            if (MessageBox.Show($"Деактивировать «{item.Name}»?", "Подтверждение",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            DatabaseInitializer.DeactivateEquipment(item.Id);
        }

        LoadEquipment(txtSearch.Text.Trim());
    }

    private EquipmentItem? GetSelectedItem()
    {
        if (dgvEquipment.CurrentRow == null)
        {
            MessageBox.Show("Выберите запись в таблице.", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return null;
        }

        var id = (int)dgvEquipment.CurrentRow.Cells["Id"].Value!;
        return DatabaseInitializer.GetEquipmentById(id);
    }
}
