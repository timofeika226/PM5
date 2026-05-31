using RentalEquipmentSystem.Data;
using RentalEquipmentSystem.Models;

namespace RentalEquipmentSystem.Forms;

public class MainForm : Form
{
    private readonly UserSession _session;
    private DataGridView dgvEquipment = null!;
    private DataGridView dgvRentals = null!;
    private Label lblWelcome = null!;
    private TabControl tabControl = null!;
    private MenuStrip menuStrip = null!;
    private ToolStripMenuItem mnuEquipmentAdd = null!;
    private ToolStripMenuItem mnuEquipmentDelete = null!;
    private ToolStripMenuItem mnuRentalsAll = null!;
    private ToolStripMenuItem mnuRentalsComplete = null!;

    public MainForm(UserSession session)
    {
        _session = session;
        SetupMenu();
        InitializeComponent();
        SetupForm();
        ApplyRolePermissions();
        LoadData();
    }

    private void InitializeComponent()
    {
        Text = "Система аренды оборудования";
        Size = new Size(900, 620);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MainMenuStrip = menuStrip;
    }

    private void SetupMenu()
    {
        menuStrip = new MenuStrip();

        var mnuFile = new ToolStripMenuItem("Файл");
        mnuFile.DropDownItems.Add("Выход", null, (_, _) => Close());

        var mnuEquipment = new ToolStripMenuItem("Оборудование");
        mnuEquipment.DropDownItems.Add("Каталог (CRUD)", null, (_, _) =>
        {
            using var form = new EquipmentListForm(_session);
            form.ShowDialog();
            LoadEquipment();
        });
        mnuEquipment.DropDownItems.Add("Каталог", null, (_, _) => tabControl.SelectedIndex = 0);
        mnuEquipmentAdd = new ToolStripMenuItem("Добавить", null, (_, _) => BtnAddEquipment_Click(null, EventArgs.Empty));
        mnuEquipmentDelete = new ToolStripMenuItem("Удалить", null, BtnDeleteEquipment_Click);
        mnuEquipment.DropDownItems.AddRange([mnuEquipmentAdd, mnuEquipmentDelete]);

        var mnuRentals = new ToolStripMenuItem("Аренды");
        mnuRentals.DropDownItems.Add("Оформить аренду", null, (_, _) => BtnRent_Click(null, EventArgs.Empty));
        mnuRentals.DropDownItems.Add("Мои аренды", null, (_, _) => ShowMyRentals());
        mnuRentalsAll = new ToolStripMenuItem("Все аренды", null, (_, _) => ShowAllRentals());
        mnuRentalsComplete = new ToolStripMenuItem("Завершить аренду", null, (_, _) => BtnCompleteRental_Click(null, EventArgs.Empty));
        mnuRentals.DropDownItems.AddRange([mnuRentalsAll, mnuRentalsComplete]);

        var mnuHelp = new ToolStripMenuItem("Справка");
        mnuHelp.DropDownItems.Add("О программе", null, (_, _) =>
            MessageBox.Show(
                $"Система аренды оборудования\nПользователь: {_session.FullName}\nРоль: {_session.RoleName}",
                "О программе",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information));

        menuStrip.Items.AddRange([mnuFile, mnuEquipment, mnuRentals, mnuHelp]);
    }

    /// <summary>4.1 — проверка ролей: видимость пунктов меню.</summary>
    private void ApplyRolePermissions()
    {
        // admin и operator — управление оборудованием
        mnuEquipmentAdd.Visible = _session.CanManageEquipment;
        // только admin — удаление
        mnuEquipmentDelete.Visible = _session.IsAdmin;
        // admin и operator — все аренды и завершение
        mnuRentalsAll.Visible = _session.CanManageEquipment;
        mnuRentalsComplete.Visible = _session.CanManageEquipment;
    }

    private void SetupForm()
    {
        Controls.Add(menuStrip);

        lblWelcome = new Label
        {
            Location = new Point(20, 35),
            Size = new Size(600, 25),
            Text = $"Добро пожаловать, {_session.FullName} (роль: {_session.RoleName})",
            Font = new Font(Font.FontFamily, 11, FontStyle.Bold)
        };

        var btnLogout = new Button
        {
            Text = "Выход",
            Location = new Point(780, 30),
            Size = new Size(80, 30)
        };
        btnLogout.Click += (_, _) => Close();

        tabControl = new TabControl
        {
            Location = new Point(20, 70),
            Size = new Size(840, 490)
        };

        var tabEquipment = new TabPage("Оборудование");
        dgvEquipment = CreateGrid();
        dgvEquipment.Location = new Point(10, 10);
        dgvEquipment.Size = new Size(800, 380);

        var btnRent = new Button
        {
            Text = "Оформить аренду",
            Location = new Point(10, 400),
            Size = new Size(150, 35),
            BackColor = Color.LightGreen
        };
        btnRent.Click += BtnRent_Click;

        tabEquipment.Controls.AddRange([dgvEquipment, btnRent]);

        if (_session.CanManageEquipment)
        {
            var btnAddEquipment = new Button
            {
                Text = "Добавить оборудование",
                Location = new Point(170, 400),
                Size = new Size(180, 35)
            };
            btnAddEquipment.Click += BtnAddEquipment_Click;
            tabEquipment.Controls.Add(btnAddEquipment);
        }

        if (_session.IsAdmin)
        {
            var btnDeleteEquipment = new Button
            {
                Text = "Удалить оборудование",
                Location = new Point(360, 400),
                Size = new Size(180, 35),
                BackColor = Color.MistyRose
            };
            btnDeleteEquipment.Click += BtnDeleteEquipment_Click;
            tabEquipment.Controls.Add(btnDeleteEquipment);
        }

        var tabRentals = new TabPage("Аренды");
        dgvRentals = CreateGrid();
        dgvRentals.Location = new Point(10, 10);
        dgvRentals.Size = new Size(800, 420);
        tabRentals.Controls.Add(dgvRentals);

        if (_session.CanManageEquipment)
        {
            var btnComplete = new Button
            {
                Text = "Завершить аренду",
                Location = new Point(10, 440),
                Size = new Size(150, 35)
            };
            btnComplete.Click += BtnCompleteRental_Click;
            tabRentals.Controls.Add(btnComplete);
        }

        tabControl.TabPages.Add(tabEquipment);
        tabControl.TabPages.Add(tabRentals);

        Controls.AddRange([lblWelcome, btnLogout, tabControl]);
    }

    private static DataGridView CreateGrid()
    {
        return new DataGridView
        {
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false
        };
    }

    private void ShowMyRentals()
    {
        tabControl.SelectedIndex = 1;
        LoadRentals(_session.Id);
    }

    private void ShowAllRentals()
    {
        tabControl.SelectedIndex = 1;
        LoadRentals(null);
    }

    private void LoadData()
    {
        LoadEquipment();
        LoadRentals(_session.CanManageEquipment ? null : _session.Id);
    }

    /// <summary>READ — загрузка списка оборудования на главной вкладке.</summary>
    private void LoadEquipment(string? searchQuery = null)
    {
        var equipment = DatabaseInitializer.LoadEquipment(searchQuery);
        dgvEquipment.DataSource = equipment.Select(e => new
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

    private void LoadRentals(int? userId)
    {
        var rentals = userId.HasValue
            ? DatabaseInitializer.GetRentals(userId)
            : DatabaseInitializer.GetRentals();

        dgvRentals.DataSource = rentals.Select(r => new
        {
            r.Id,
            Клиент = r.UserName,
            Оборудование = r.EquipmentName,
            Начало = r.StartDate.ToShortDateString(),
            Конец = r.EndDate.ToShortDateString(),
            Сумма = r.TotalCost,
            r.Status
        }).ToList();
    }

    private void BtnRent_Click(object? sender, EventArgs e)
    {
        tabControl.SelectedIndex = 0;

        if (dgvEquipment.CurrentRow == null)
        {
            MessageBox.Show("Выберите оборудование из списка.", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var id = (int)dgvEquipment.CurrentRow.Cells["Id"].Value!;
        var name = dgvEquipment.CurrentRow.Cells["Name"].Value?.ToString() ?? "";
        var rate = Convert.ToDecimal(dgvEquipment.CurrentRow.Cells["Ставка_руб_день"].Value);

        using var rentForm = new RentForm(name, rate);
        if (rentForm.ShowDialog() != DialogResult.OK)
            return;

        if (DatabaseInitializer.CreateRental(_session.Id, id, rentForm.StartDate, rentForm.EndDate))
        {
            MessageBox.Show("Аренда успешно оформлена!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadData();
        }
        else
        {
            MessageBox.Show("Не удалось оформить аренду. Проверьте доступность оборудования.", "Ошибка",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnAddEquipment_Click(object? sender, EventArgs e)
    {
        if (!_session.CanManageEquipment)
            return;

        using var addForm = new EquipmentEditForm();
        if (addForm.ShowDialog() == DialogResult.OK)
            LoadData();
    }

    private void BtnDeleteEquipment_Click(object? sender, EventArgs e)
    {
        if (!_session.IsAdmin)
            return;

        tabControl.SelectedIndex = 0;

        if (dgvEquipment.CurrentRow == null)
        {
            MessageBox.Show("Выберите оборудование для удаления.", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var id = (int)dgvEquipment.CurrentRow.Cells["Id"].Value!;
        var name = dgvEquipment.CurrentRow.Cells["Name"].Value?.ToString() ?? "";

        if (MessageBox.Show($"Удалить «{name}»?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        DatabaseInitializer.DeleteEquipment(id);
        LoadData();
    }

    private void BtnCompleteRental_Click(object? sender, EventArgs e)
    {
        if (!_session.CanManageEquipment)
            return;

        tabControl.SelectedIndex = 1;

        if (dgvRentals.CurrentRow == null)
        {
            MessageBox.Show("Выберите аренду из списка.", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var status = dgvRentals.CurrentRow.Cells["Status"].Value?.ToString();
        if (status == "completed")
        {
            MessageBox.Show("Эта аренда уже завершена.", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var id = (int)dgvRentals.CurrentRow.Cells["Id"].Value!;
        DatabaseInitializer.CompleteRental(id);
        LoadData();
    }
}

internal class RentForm : Form
{
    private DateTimePicker dtpStart = null!;
    private DateTimePicker dtpEnd = null!;
    private Label lblCost = null!;

    public DateTime StartDate => dtpStart.Value.Date;
    public DateTime EndDate => dtpEnd.Value.Date;

    public RentForm(string equipmentName, decimal dailyRate)
    {
        Text = $"Аренда: {equipmentName}";
        Size = new Size(380, 250);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        var lblStart = new Label { Text = "Дата начала:", Location = new Point(20, 30), Size = new Size(100, 25) };
        dtpStart = new DateTimePicker { Location = new Point(130, 30), Size = new Size(200, 25), Format = DateTimePickerFormat.Short };
        dtpStart.ValueChanged += (_, _) => UpdateCost(dailyRate);

        var lblEnd = new Label { Text = "Дата окончания:", Location = new Point(20, 70), Size = new Size(100, 25) };
        dtpEnd = new DateTimePicker { Location = new Point(130, 70), Size = new Size(200, 25), Format = DateTimePickerFormat.Short };
        dtpEnd.ValueChanged += (_, _) => UpdateCost(dailyRate);

        lblCost = new Label { Location = new Point(20, 110), Size = new Size(320, 25), Font = new Font(Font.FontFamily, 10, FontStyle.Bold) };

        var btnOk = new Button { Text = "Оформить", Location = new Point(130, 160), Size = new Size(90, 35), DialogResult = DialogResult.OK };
        var btnCancel = new Button { Text = "Отмена", Location = new Point(230, 160), Size = new Size(90, 35), DialogResult = DialogResult.Cancel };

        Controls.AddRange([lblStart, dtpStart, lblEnd, dtpEnd, lblCost, btnOk, btnCancel]);
        AcceptButton = btnOk;
        CancelButton = btnCancel;

        UpdateCost(dailyRate);
    }

    private void UpdateCost(decimal dailyRate)
    {
        var days = Math.Max(1, (dtpEnd.Value.Date - dtpStart.Value.Date).Days + 1);
        lblCost.Text = $"Стоимость: {dailyRate * days:N2} руб. ({days} дн.)";
    }
}

internal class AddEquipmentForm : Form
{
    private TextBox txtName = null!;
    private TextBox txtCategory = null!;
    private TextBox txtRate = null!;
    private TextBox txtQuantity = null!;
    private TextBox txtDescription = null!;

    public AddEquipmentForm()
    {
        Text = "Добавить оборудование";
        Size = new Size(420, 320);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        Controls.Add(new Label { Text = "Название:", Location = new Point(20, 25), Size = new Size(100, 25) });
        txtName = new TextBox { Location = new Point(130, 25), Size = new Size(250, 25) };

        Controls.Add(new Label { Text = "Категория:", Location = new Point(20, 65), Size = new Size(100, 25) });
        txtCategory = new TextBox { Location = new Point(130, 65), Size = new Size(250, 25) };

        Controls.Add(new Label { Text = "Ставка/день:", Location = new Point(20, 105), Size = new Size(100, 25) });
        txtRate = new TextBox { Location = new Point(130, 105), Size = new Size(250, 25) };

        Controls.Add(new Label { Text = "Количество:", Location = new Point(20, 145), Size = new Size(100, 25) });
        txtQuantity = new TextBox { Location = new Point(130, 145), Size = new Size(250, 25), Text = "1" };

        Controls.Add(new Label { Text = "Описание:", Location = new Point(20, 185), Size = new Size(100, 25) });
        txtDescription = new TextBox { Location = new Point(130, 185), Size = new Size(250, 25) };

        var btnSave = new Button { Text = "Сохранить", Location = new Point(130, 230), Size = new Size(100, 35), BackColor = Color.LightGreen };
        btnSave.Click += BtnSave_Click;

        var btnCancel = new Button { Text = "Отмена", Location = new Point(240, 230), Size = new Size(100, 35), DialogResult = DialogResult.Cancel };

        Controls.AddRange([txtName, txtCategory, txtRate, txtQuantity, txtDescription, btnSave, btnCancel]);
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

        DatabaseInitializer.AddEquipment(txtName.Text.Trim(), txtCategory.Text.Trim(), rate, qty, txtDescription.Text.Trim());
        DialogResult = DialogResult.OK;
        Close();
    }
}
