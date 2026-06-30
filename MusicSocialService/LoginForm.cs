using MusicSocialService.Models;
using Npgsql;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace MusicSocialService
{
    public partial class LoginForm : Form
    {
        private TextBox txtUsername;
        private TextBox txtPassword;
        private Button btnLogin;
        private Label lblStatus;
        private LinkLabel lnkRegister;
        private Label lblUsername;
        private Label lblPassword;
        private Button btnTestConnection;

        private DatabaseHelper dbHelper;

        public LoginForm()
        {
            InitializeComponents();
            dbHelper = new DatabaseHelper();
        }

        private void InitializeComponents()
        {
            // Настройка формы
            this.Text = "Вход в Music Social Service";
            this.Size = new System.Drawing.Size(400, 400);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            // Метка для имени пользователя
            lblUsername = new Label();
            lblUsername.Location = new System.Drawing.Point(50, 50);
            lblUsername.Size = new System.Drawing.Size(150, 20);
            lblUsername.Text = "Имя пользователя:";

            // Текстовое поле для имени пользователя
            txtUsername = new TextBox();
            txtUsername.Location = new System.Drawing.Point(200, 50);
            txtUsername.Size = new System.Drawing.Size(150, 20);
            txtUsername.TabIndex = 0;

            // Метка для пароля
            lblPassword = new Label();
            lblPassword.Location = new System.Drawing.Point(50, 80);
            lblPassword.Size = new System.Drawing.Size(150, 20);
            lblPassword.Text = "Пароль:";

            // Текстовое поле для пароля
            txtPassword = new TextBox();
            txtPassword.Location = new System.Drawing.Point(200, 80);
            txtPassword.Size = new System.Drawing.Size(150, 20);
            txtPassword.TabIndex = 1;
            txtPassword.PasswordChar = '*';


            // Кнопка входа
            btnLogin = new Button();
            btnLogin.Location = new System.Drawing.Point(200, 120);
            btnLogin.Size = new System.Drawing.Size(150, 30);
            btnLogin.TabIndex = 3;
            btnLogin.Text = "Войти";
            btnLogin.Click += btnLogin_Click;

            // Метка для статуса
            lblStatus = new Label();
            lblStatus.Location = new System.Drawing.Point(50, 160);
            lblStatus.Size = new System.Drawing.Size(300, 60);
            lblStatus.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;

            // Ссылка на регистрацию
            lnkRegister = new LinkLabel();
            lnkRegister.Location = new System.Drawing.Point(50, 230);
            lnkRegister.Size = new System.Drawing.Size(300, 20);
            lnkRegister.TabIndex = 4;
            lnkRegister.TabStop = true;
            lnkRegister.Text = "Зарегистрироваться";
            lnkRegister.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            lnkRegister.LinkClicked += lnkRegister_LinkClicked;

            // Добавляем элементы на форму
            this.Controls.Add(lblUsername);
            this.Controls.Add(txtUsername);
            this.Controls.Add(lblPassword);
            this.Controls.Add(txtPassword);
            this.Controls.Add(btnLogin);
            this.Controls.Add(lblStatus);
            this.Controls.Add(lnkRegister);
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                ShowError("Введите имя пользователя и пароль");
                return;
            }

            try
            {
                string query = @"
            SELECT user_id, username, email, avatar_url, biography, 
                   registration_date, last_login_date, access_level 
            FROM users 
            WHERE username = @username AND password_hash = @password";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@username", username);
                        cmd.Parameters.AddWithValue("@password", password);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                // Создаем объект пользователя
                                var user = new User
                                {
                                    UserId = reader.GetInt32(0),
                                    Username = reader.GetString(1),
                                    Email = reader.GetString(2),
                                    AvatarUrl = reader.IsDBNull(3) ? null : reader.GetString(3),
                                    Biography = reader.IsDBNull(4) ? null : reader.GetString(4),
                                    RegistrationDate = reader.GetDateTime(5),
                                    LastLoginDate = reader.IsDBNull(6) ? (DateTime?)null : reader.GetDateTime(6),
                                    AccessLevel = reader.GetString(7)
                                };

                                UpdateLastLogin(user.UserId);
                                Session.CurrentUser = user;

                                // Успешный вход
                                this.DialogResult = DialogResult.OK;
                                this.Close();
                            }
                            else
                            {
                                ShowError("Неверное имя пользователя или пароль");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка: {ex.Message}");
            }
        }

        private void UpdateLastLogin(int userId)
        {
            try
            {
                string query = "UPDATE users SET last_login_date = NOW() WHERE user_id = @userId";
                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка обновления last_login_date: {ex.Message}");
            }
        }

        private void ShowError(string message)
        {
            lblStatus.Text = message;
            lblStatus.ForeColor = System.Drawing.Color.Red;
        }

        private void ShowSuccess(string message)
        {
            lblStatus.Text = message;
            lblStatus.ForeColor = System.Drawing.Color.Green;
        }

        private void lnkRegister_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            // Создаем форму регистрации
            var registerForm = new Form
            {
                Text = "Регистрация в Music Social Service",
                Size = new Size(400, 450),
                StartPosition = FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            // Основная панель
            var mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20)
            };

            int yPos = 20;

            // Заголовок
            var titleLabel = new Label
            {
                Text = "Создание нового аккаунта",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                Location = new Point(10, yPos),
                AutoSize = true
            };
            mainPanel.Controls.Add(titleLabel);

            yPos += 40;

            // Имя пользователя
            var lblUsername = new Label
            {
                Text = "Имя пользователя:",
                Location = new Point(10, yPos),
                AutoSize = true
            };
            mainPanel.Controls.Add(lblUsername);

            var txtUsername = new TextBox
            {
                Location = new Point(150, yPos - 3),
                Size = new Size(200, 25),
                MaxLength = 50
            };
            mainPanel.Controls.Add(txtUsername);

            yPos += 35;

            // Email
            var lblEmail = new Label
            {
                Text = "Email адрес:",
                Location = new Point(10, yPos),
                AutoSize = true
            };
            mainPanel.Controls.Add(lblEmail);

            var txtEmail = new TextBox
            {
                Location = new Point(150, yPos - 3),
                Size = new Size(200, 25),
                MaxLength = 100
            };
            mainPanel.Controls.Add(txtEmail);

            yPos += 35;

            // Пароль
            var lblPassword = new Label
            {
                Text = "Пароль:",
                Location = new Point(10, yPos),
                AutoSize = true
            };
            mainPanel.Controls.Add(lblPassword);

            var txtPassword = new TextBox
            {
                Location = new Point(150, yPos - 3),
                Size = new Size(200, 25),
                PasswordChar = '*',
                MaxLength = 100
            };
            mainPanel.Controls.Add(txtPassword);

            yPos += 35;

            // Подтверждение пароля
            var lblConfirm = new Label
            {
                Text = "Подтвердите пароль:",
                Location = new Point(10, yPos),
                AutoSize = true
            };
            mainPanel.Controls.Add(lblConfirm);

            var txtConfirm = new TextBox
            {
                Location = new Point(150, yPos - 3),
                Size = new Size(200, 25),
                PasswordChar = '*',
                MaxLength = 100
            };
            mainPanel.Controls.Add(txtConfirm);

            yPos += 45;

            // Статус
            var lblStatus = new Label
            {
                Location = new Point(10, yPos),
                Size = new Size(350, 40),
                ForeColor = Color.Red,
                TextAlign = ContentAlignment.MiddleCenter
            };
            mainPanel.Controls.Add(lblStatus);

            yPos += 50;

            // Кнопки
            var btnRegister = new Button
            {
                Text = "Зарегистрироваться",
                Location = new Point(80, yPos),
                Size = new Size(140, 35),
                BackColor = Color.LightGreen,
                Font = new Font("Segoe UI", 10)
            };
            mainPanel.Controls.Add(btnRegister);

            var btnCancel = new Button
            {
                Text = "Отмена",
                Location = new Point(230, yPos),
                Size = new Size(100, 35)
            };
            btnCancel.Click += (s, ev) => registerForm.Close(); // Исправлено: ev вместо e
            mainPanel.Controls.Add(btnCancel);

            // Обработка регистрации
            btnRegister.Click += (s, ev) => // Исправлено: ev вместо e
            {
                string username = txtUsername.Text.Trim();
                string email = txtEmail.Text.Trim();
                string password = txtPassword.Text;
                string confirm = txtConfirm.Text;

                // Валидация
                if (string.IsNullOrEmpty(username) || username.Length < 3)
                {
                    lblStatus.Text = "Имя пользователя должно быть не менее 3 символов";
                    return;
                }

                if (string.IsNullOrEmpty(email) || !email.Contains("@") || !email.Contains("."))
                {
                    lblStatus.Text = "Введите корректный email адрес";
                    return;
                }

                if (string.IsNullOrEmpty(password) || password.Length < 6)
                {
                    lblStatus.Text = "Пароль должен быть не менее 6 символов";
                    return;
                }

                if (password != confirm)
                {
                    lblStatus.Text = "Пароли не совпадают";
                    return;
                }

                try
                {
                    // Проверяем, не существует ли уже такой пользователь
                    using (var conn = dbHelper.CreateConnection())
                    {
                        conn.Open();

                        // Проверка username
                        string checkUserQuery = "SELECT COUNT(*) FROM users WHERE username = @username";
                        using (var cmd = new NpgsqlCommand(checkUserQuery, (NpgsqlConnection)conn))
                        {
                            cmd.Parameters.AddWithValue("@username", username);
                            int userCount = Convert.ToInt32(cmd.ExecuteScalar());

                            if (userCount > 0)
                            {
                                lblStatus.Text = "Пользователь с таким именем уже существует";
                                return;
                            }
                        }

                        // Проверка email
                        string checkEmailQuery = "SELECT COUNT(*) FROM users WHERE email = @email";
                        using (var cmd = new NpgsqlCommand(checkEmailQuery, (NpgsqlConnection)conn))
                        {
                            cmd.Parameters.AddWithValue("@email", email);
                            int emailCount = Convert.ToInt32(cmd.ExecuteScalar());

                            if (emailCount > 0)
                            {
                                lblStatus.Text = "Пользователь с таким email уже существует";
                                return;
                            }
                        }

                        // Создаем нового пользователя
                        string insertQuery = @"
                    INSERT INTO users (username, email, password_hash, 
                                      registration_date, last_login_date, access_level)
                    VALUES (@username, @email, @password, NOW(), NOW(), 'user')
                    RETURNING user_id";

                        using (var cmd = new NpgsqlCommand(insertQuery, (NpgsqlConnection)conn))
                        {
                            cmd.Parameters.AddWithValue("@username", username);
                            cmd.Parameters.AddWithValue("@email", email);
                            cmd.Parameters.AddWithValue("@password", password);

                            int newUserId = Convert.ToInt32(cmd.ExecuteScalar());

                            // Создаем приветственное уведомление
                            string notificationQuery = @"
                        INSERT INTO notifications (user_id, notification_type, 
                                                  content, created_date, is_read)
                        VALUES (@userId, 'welcome', 
                                'Добро пожаловать в Music Social Service! 🎵', 
                                NOW(), false)";

                            using (var notifCmd = new NpgsqlCommand(notificationQuery, (NpgsqlConnection)conn))
                            {
                                notifCmd.Parameters.AddWithValue("@userId", newUserId);
                                notifCmd.ExecuteNonQuery();
                            }

                            MessageBox.Show("Регистрация успешно завершена!\nТеперь вы можете войти в систему.",
                                "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);

                            registerForm.DialogResult = DialogResult.OK;
                            registerForm.Close();
                        }
                    }
                }
                catch (Exception ex)
                {
                    lblStatus.Text = $"Ошибка регистрации: {ex.Message}";
                }
            };

            registerForm.Controls.Add(mainPanel);
            registerForm.ShowDialog();
        }
    }
}