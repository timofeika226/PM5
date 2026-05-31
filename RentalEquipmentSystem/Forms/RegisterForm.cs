using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using RentalEquipmentSystem.Data;
using RentalEquipmentSystem.Security;

namespace RentalEquipmentSystem.Forms;

/// <summary>
/// Рисунок 3 — Форма регистрации пользователя.
/// Алгоритм: проверка полей → сохранение в БД SQLite с хэшированием пароля.
/// </summary>
public class RegisterForm : Form
{
    private readonly string _connectionString = DatabaseInitializer.ConnectionString;
    private TextBox txtFullName = null!;
    private TextBox txtLogin = null!;
    private TextBox txtPassword = null!;
    private TextBox txtConfirmPassword = null!;
    private Button btnRegister = null!;
    private Button btnCancel = null!;
    private Label lblError = null!;
    private CheckBox chkShowPassword = null!;

    public RegisterForm()
    {
        InitializeComponent();
        SetupForm();
    }

    private void InitializeComponent()
    {
        Text = "Регистрация нового пользователя";
        Size = new Size(450, 400);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
    }

    private void SetupForm()
    {
        var lblFullName = new Label { Text = "ФИО:", Location = new Point(30, 30), Size = new Size(100, 25) };
        txtFullName = new TextBox { Location = new Point(140, 30), Size = new Size(250, 25) };

        var lblLogin = new Label { Text = "Логин:", Location = new Point(30, 70), Size = new Size(100, 25) };
        txtLogin = new TextBox { Location = new Point(140, 70), Size = new Size(250, 25) };

        var lblPassword = new Label { Text = "Пароль:", Location = new Point(30, 110), Size = new Size(100, 25) };
        txtPassword = new TextBox { Location = new Point(140, 110), Size = new Size(250, 25), UseSystemPasswordChar = true };

        var lblConfirm = new Label { Text = "Подтверждение:", Location = new Point(30, 150), Size = new Size(100, 25) };
        txtConfirmPassword = new TextBox { Location = new Point(140, 150), Size = new Size(250, 25), UseSystemPasswordChar = true };

        chkShowPassword = new CheckBox { Text = "Показать пароль", Location = new Point(140, 185), Size = new Size(120, 25) };
        chkShowPassword.CheckedChanged += ChkShowPassword_CheckedChanged;

        btnRegister = new Button { Text = "Зарегистрироваться", Location = new Point(140, 230), Size = new Size(150, 35), BackColor = Color.LightGreen };
        btnRegister.Click += BtnRegister_Click;

        btnCancel = new Button { Text = "Отмена", Location = new Point(300, 230), Size = new Size(90, 35) };
        btnCancel.Click += (_, _) => Close();

        lblError = new Label { Location = new Point(30, 280), Size = new Size(380, 50), ForeColor = Color.Red, Text = "" };

        Controls.AddRange([
            lblFullName, txtFullName, lblLogin, txtLogin,
            lblPassword, txtPassword, lblConfirm, txtConfirmPassword, chkShowPassword,
            btnRegister, btnCancel, lblError
        ]);
    }

    private void ChkShowPassword_CheckedChanged(object? sender, EventArgs e)
    {
        txtPassword.UseSystemPasswordChar = !chkShowPassword.Checked;
        txtConfirmPassword.UseSystemPasswordChar = !chkShowPassword.Checked;
    }

    /// <summary>Алгоритм регистрации — обработчик кнопки «Зарегистрироваться».</summary>
    private void BtnRegister_Click(object? sender, EventArgs e)
    {
        // (i) Проверка пустых полей
        if (string.IsNullOrWhiteSpace(txtFullName.Text) ||
            string.IsNullOrWhiteSpace(txtLogin.Text) ||
            string.IsNullOrWhiteSpace(txtPassword.Text) ||
            string.IsNullOrWhiteSpace(txtConfirmPassword.Text))
        {
            ShowError("Все поля обязательны для заполнения!");
            return;
        }

        // (ii) Минимальная длина пароля (не менее 6 символов)
        if (txtPassword.Text.Length < 6)
        {
            ShowError("Пароль должен содержать минимум 6 символов!");
            return;
        }

        // (iii) Совпадение пароля и подтверждения
        if (txtPassword.Text != txtConfirmPassword.Text)
        {
            ShowError("Пароли не совпадают!");
            return;
        }

        // (iv) Уникальность логина в базе данных
        if (IsLoginExists(txtLogin.Text.Trim()))
        {
            ShowError("Пользователь с таким логином уже существует!");
            return;
        }

        if (!IsValidFullName(txtFullName.Text))
        {
            ShowError("ФИО должно содержать только буквы, пробелы и дефисы!");
            return;
        }

        if (!IsPasswordStrong(txtPassword.Text))
        {
            ShowError("Пароль должен содержать хотя бы одну цифру и одну заглавную букву!");
            return;
        }

        // Сохранение пользователя в БД
        if (RegisterUser())
        {
            MessageBox.Show(
                "Регистрация успешно завершена!\nТеперь вы можете войти в систему.",
                "Успех",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    /// <summary>(iv) Проверка уникальности логина — запрос к таблице Users.</summary>
    private bool IsLoginExists(string login)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = new SqliteCommand("SELECT COUNT(*) FROM Users WHERE Login = @login", connection);
        command.Parameters.AddWithValue("@login", login);
        return Convert.ToInt32(command.ExecuteScalar()) > 0;
    }

    private static bool IsValidFullName(string fullName)
    {
        return Regex.IsMatch(fullName, @"^[a-zA-Zа-яА-Я\s\-]+$");
    }

    private static bool IsPasswordStrong(string password)
    {
        bool hasDigit = Regex.IsMatch(password, @"\d");
        bool hasUpper = Regex.IsMatch(password, @"[A-ZА-Я]");
        return hasDigit && hasUpper;
    }

    /// <summary>Запись нового пользователя: хэш пароля + INSERT в SQLite.</summary>
    private bool RegisterUser()
    {
        try
        {
            PasswordHasher.CreatePasswordHash(txtPassword.Text, out var passwordHash, out var passwordSalt);

            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            using var command = new SqliteCommand("""
                INSERT INTO Users (Login, FullName, PasswordHash, PasswordSalt, RoleId, IsActive, CreatedAt)
                VALUES (@login, @fullname, @hash, @salt, @roleId, 1, @createdAt)
                """, connection);

            command.Parameters.AddWithValue("@login", txtLogin.Text.Trim());
            command.Parameters.AddWithValue("@fullname", txtFullName.Text.Trim());
            command.Parameters.AddWithValue("@hash", passwordHash);
            command.Parameters.AddWithValue("@salt", passwordSalt);
            command.Parameters.AddWithValue("@roleId", 3);
            command.Parameters.AddWithValue("@createdAt", DateTime.Now.ToString("O"));
            command.ExecuteNonQuery();

            return true;
        }
        catch (Exception ex)
        {
            ShowError($"Ошибка при регистрации: {ex.Message}");
            return false;
        }
    }

    private void ShowError(string message)
    {
        lblError.Text = message;
        lblError.Visible = true;

        var timer = new System.Windows.Forms.Timer { Interval = 5000 };
        timer.Tick += (_, _) =>
        {
            lblError.Visible = false;
            timer.Stop();
            timer.Dispose();
        };
        timer.Start();
    }
}
