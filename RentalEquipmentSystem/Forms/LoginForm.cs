using RentalEquipmentSystem.Models;
using RentalEquipmentSystem.Security;
using RentalEquipmentSystem.Services;

namespace RentalEquipmentSystem.Forms;

public class LoginForm : Form
{
    private TextBox txtLogin = null!;
    private TextBox txtPassword = null!;
    private TextBox txtCaptcha = null!;
    private Label lblError = null!;
    private Label lblCaptchaCode = null!;
    private Label lblLockout = null!;
    private Panel pnlCaptcha = null!;
    private Button btnLogin = null!;
    private Button btnRegister = null!;
    private Label lblHint = null!;
    private CheckBox chkShowPassword = null!;
    private string _currentCaptcha = string.Empty;

    public LoginForm()
    {
        InitializeComponent();
        SetupForm();
    }

    private void InitializeComponent()
    {
        Text = "Система аренды оборудования — Вход";
        Size = new Size(420, 320);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
    }

    private void SetupForm()
    {
        var lblTitle = new Label
        {
            Text = "Вход в систему",
            Location = new Point(30, 20),
            Size = new Size(350, 30),
            Font = new Font(Font.FontFamily, 14, FontStyle.Bold)
        };

        var lblLogin = new Label { Text = "Логин:", Location = new Point(30, 70), Size = new Size(80, 25) };
        txtLogin = new TextBox { Location = new Point(120, 70), Size = new Size(250, 25) };

        var lblPassword = new Label { Text = "Пароль:", Location = new Point(30, 110), Size = new Size(80, 25) };
        txtPassword = new TextBox { Location = new Point(120, 110), Size = new Size(250, 25), UseSystemPasswordChar = true };

        chkShowPassword = new CheckBox { Text = "Показать пароль", Location = new Point(120, 145), Size = new Size(130, 25) };
        chkShowPassword.CheckedChanged += (_, _) =>
            txtPassword.UseSystemPasswordChar = !chkShowPassword.Checked;

        pnlCaptcha = new Panel
        {
            Location = new Point(30, 175),
            Size = new Size(340, 55),
            Visible = false,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.FromArgb(245, 245, 245)
        };

        var lblCaptchaTitle = new Label { Text = "CAPTCHA:", Location = new Point(8, 8), Size = new Size(70, 20) };
        lblCaptchaCode = new Label
        {
            Location = new Point(80, 5),
            Size = new Size(90, 30),
            Font = new Font("Consolas", 14, FontStyle.Bold),
            ForeColor = Color.DarkBlue,
            BackColor = Color.White,
            TextAlign = ContentAlignment.MiddleCenter,
            BorderStyle = BorderStyle.FixedSingle
        };

        txtCaptcha = new TextBox { Location = new Point(180, 8), Size = new Size(80, 25) };

        var btnRefreshCaptcha = new Button
        {
            Text = "↻",
            Location = new Point(270, 6),
            Size = new Size(30, 28),
            Font = new Font(Font.FontFamily, 10, FontStyle.Bold)
        };
        btnRefreshCaptcha.Click += (_, _) => GenerateCaptcha();

        pnlCaptcha.Controls.AddRange([lblCaptchaTitle, lblCaptchaCode, txtCaptcha, btnRefreshCaptcha]);

        btnLogin = new Button
        {
            Text = "Войти",
            Location = new Point(120, 180),
            Size = new Size(100, 35),
            BackColor = Color.LightBlue
        };
        btnLogin.Click += BtnLogin_Click;

        var btnRegister = new Button
        {
            Text = "Регистрация",
            Location = new Point(230, 180),
            Size = new Size(140, 35)
        };
        btnRegister.Click += BtnRegister_Click;
        this.btnRegister = btnRegister;

        lblLockout = new Label
        {
            Location = new Point(30, 225),
            Size = new Size(350, 45),
            ForeColor = Color.DarkRed,
            Font = new Font(Font.FontFamily, 9, FontStyle.Bold),
            Text = "",
            Visible = false
        };

        lblError = new Label
        {
            Location = new Point(30, 275),
            Size = new Size(350, 40),
            ForeColor = Color.Red,
            Text = ""
        };

        lblHint = new Label
        {
            Text = "Админ: admin / Admin123",
            Location = new Point(30, 315),
            Size = new Size(350, 20),
            ForeColor = Color.Gray,
            Font = new Font(Font.FontFamily, 8)
        };

        Controls.AddRange([
            lblTitle, lblLogin, txtLogin, lblPassword, txtPassword,
            chkShowPassword, pnlCaptcha, btnLogin, btnRegister, lblLockout, lblError, lblHint
        ]);

        AcceptButton = btnLogin;
    }

    private void BtnLogin_Click(object? sender, EventArgs e)
    {
        lblError.Text = "";
        lblLockout.Visible = false;

        if (string.IsNullOrWhiteSpace(txtLogin.Text) || string.IsNullOrWhiteSpace(txtPassword.Text))
        {
            ShowError("Введите логин и пароль!");
            return;
        }

        var result = AuthService.TryLogin(
            txtLogin.Text,
            txtPassword.Text,
            txtCaptcha.Text,
            _currentCaptcha);

        switch (result.Status)
        {
            case LoginStatus.Success:
                Hide();
                using (var mainForm = new MainForm(result.Session!))
                    mainForm.ShowDialog();
                txtPassword.Clear();
                txtCaptcha.Clear();
                lblError.Text = "";
                pnlCaptcha.Visible = false;
                ClientSize = new Size(420, 320);
                Show();
                return;

            case LoginStatus.Locked:
                ShowLockout(result.RemainingLockMinutes);
                btnLogin.Enabled = false;
                pnlCaptcha.Visible = false;
                return;

            case LoginStatus.CaptchaInvalid:
                ShowError("Неверный код CAPTCHA!");
                UpdateCaptchaVisibility(true);
                GenerateCaptcha();
                return;

            case LoginStatus.InvalidCredentials:
                ShowError($"Неверный логин или пароль! (попытка {result.FailedAttempts})");
                UpdateCaptchaVisibility(result.CaptchaRequired);
                if (result.CaptchaRequired)
                    GenerateCaptcha();
                return;
        }
    }

    private void UpdateCaptchaVisibility(bool show)
    {
        pnlCaptcha.Visible = show;
        btnLogin.Location = show ? new Point(120, 240) : new Point(120, 180);
        btnRegister.Location = show ? new Point(230, 240) : new Point(230, 180);
        lblLockout.Location = show ? new Point(30, 285) : new Point(30, 225);
        lblError.Location = show ? new Point(30, 335) : new Point(30, 275);
        lblHint.Location = show ? new Point(30, 375) : new Point(30, 315);
        ClientSize = show ? new Size(420, 400) : new Size(420, 320);
    }

    private void GenerateCaptcha()
    {
        _currentCaptcha = CaptchaGenerator.GenerateCode();
        lblCaptchaCode.Text = _currentCaptcha;
        txtCaptcha.Clear();
    }

    private void ShowLockout(int remainingMinutes)
    {
        lblLockout.Text =
            $"Доступ заблокирован после {LoginSecurityService.LockAfterFailures} неудачных попыток.\n" +
            $"Повторите вход через {remainingMinutes} мин.";
        lblLockout.Visible = true;
        lblError.Text = "";

        MessageBox.Show(
            lblLockout.Text,
            "Блокировка входа",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);
    }

    private void BtnRegister_Click(object? sender, EventArgs e)
    {
        using var registerForm = new RegisterForm();
        registerForm.ShowDialog(this);
    }

    private void ShowError(string message)
    {
        lblError.Text = message;
    }
}
