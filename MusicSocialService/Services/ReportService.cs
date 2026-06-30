using MusicSocialService.Models;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MusicSocialService.Services
{
    public class ReportService
    {
        private readonly DatabaseHelper dbHelper;

        public ReportService()
        {
            dbHelper = new DatabaseHelper();
        }

        // Получить все жалобы
        public List<Report> GetAllReports(string status = "", string violationType = "", int limit = 100)
        {
            var reports = new List<Report>();

            try
            {
                string query = @"
                    SELECT 
                        r.report_id,
                        r.reporting_user_id,
                        r.reported_user_id,
                        r.reported_artist_id,
                        r.violation_type,
                        r.description,
                        r.submission_date,
                        r.status,
                        ru.username as reporting_username,
                        ru2.username as reported_username,
                        a.artist_name as reported_artist_name
                    FROM reports r
                    LEFT JOIN users ru ON r.reporting_user_id = ru.user_id
                    LEFT JOIN users ru2 ON r.reported_user_id = ru2.user_id
                    LEFT JOIN artists a ON r.reported_artist_id = a.artist_id
                    WHERE 1=1";

                var parameters = new List<NpgsqlParameter>();

                if (!string.IsNullOrEmpty(status))
                {
                    query += " AND r.status = @status";
                    parameters.Add(new NpgsqlParameter("@status", status));
                }

                if (!string.IsNullOrEmpty(violationType))
                {
                    query += " AND r.violation_type = @violationType";
                    parameters.Add(new NpgsqlParameter("@violationType", violationType));
                }

                query += " ORDER BY r.submission_date DESC LIMIT @limit";
                parameters.Add(new NpgsqlParameter("@limit", limit));

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddRange(parameters.ToArray());

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var report = new Report
                                {
                                    ReportId = reader.GetInt32(0),
                                    ReportingUserId = reader.IsDBNull(1) ? (int?)null : reader.GetInt32(1),
                                    ReportedUserId = reader.IsDBNull(2) ? (int?)null : reader.GetInt32(2),
                                    ReportedArtistId = reader.IsDBNull(3) ? (int?)null : reader.GetInt32(3),
                                    ViolationType = reader.GetString(4),
                                    Description = reader.IsDBNull(5) ? null : reader.GetString(5),
                                    SubmissionDate = reader.GetDateTime(6),
                                    Status = reader.GetString(7)
                                };

                                // Загружаем связанные данные если они есть
                                if (!reader.IsDBNull(1))
                                {
                                    report.ReportingUser = new User
                                    {
                                        UserId = reader.GetInt32(1),
                                        Username = reader.GetString(8)
                                    };
                                }

                                if (!reader.IsDBNull(2))
                                {
                                    report.ReportedUser = new User
                                    {
                                        UserId = reader.GetInt32(2),
                                        Username = reader.GetString(9)
                                    };
                                }

                                if (!reader.IsDBNull(3))
                                {
                                    report.ReportedArtist = new Artist
                                    {
                                        ArtistId = reader.GetInt32(3),
                                        ArtistName = reader.GetString(10)
                                    };
                                }

                                reports.Add(report);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки жалоб: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return reports;
        }

        // Получить жалобу по ID
        public Report GetReportById(int reportId)
        {
            try
            {
                string query = @"
                    SELECT 
                        r.report_id,
                        r.reporting_user_id,
                        r.reported_user_id,
                        r.reported_artist_id,
                        r.violation_type,
                        r.description,
                        r.submission_date,
                        r.status,
                        ru.username as reporting_username,
                        ru.email as reporting_email,
                        ru2.username as reported_username,
                        ru2.email as reported_email,
                        a.artist_name as reported_artist_name
                    FROM reports r
                    LEFT JOIN users ru ON r.reporting_user_id = ru.user_id
                    LEFT JOIN users ru2 ON r.reported_user_id = ru2.user_id
                    LEFT JOIN artists a ON r.reported_artist_id = a.artist_id
                    WHERE r.report_id = @reportId";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@reportId", reportId);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                var report = new Report
                                {
                                    ReportId = reader.GetInt32(0),
                                    ReportingUserId = reader.IsDBNull(1) ? (int?)null : reader.GetInt32(1),
                                    ReportedUserId = reader.IsDBNull(2) ? (int?)null : reader.GetInt32(2),
                                    ReportedArtistId = reader.IsDBNull(3) ? (int?)null : reader.GetInt32(3),
                                    ViolationType = reader.GetString(4),
                                    Description = reader.IsDBNull(5) ? null : reader.GetString(5),
                                    SubmissionDate = reader.GetDateTime(6),
                                    Status = reader.GetString(7)
                                };

                                // Загружаем связанные данные
                                if (!reader.IsDBNull(1))
                                {
                                    report.ReportingUser = new User
                                    {
                                        UserId = reader.GetInt32(1),
                                        Username = reader.GetString(8),
                                        Email = reader.GetString(9)
                                    };
                                }

                                if (!reader.IsDBNull(2))
                                {
                                    report.ReportedUser = new User
                                    {
                                        UserId = reader.GetInt32(2),
                                        Username = reader.GetString(10),
                                        Email = reader.GetString(11)
                                    };
                                }

                                if (!reader.IsDBNull(3))
                                {
                                    report.ReportedArtist = new Artist
                                    {
                                        ArtistId = reader.GetInt32(3),
                                        ArtistName = reader.GetString(12)
                                    };
                                }

                                return report;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки жалобы: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return null;
        }

        // Обновить статус жалобы
        public bool UpdateReportStatus(int reportId, string status, string resolutionNotes = "")
        {
            try
            {
                string query = @"
                    UPDATE reports 
                    SET status = @status,
                        submission_date = CASE WHEN @status IN ('resolved', 'rejected') THEN NOW() ELSE NULL END
                    WHERE report_id = @reportId";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@status", status);
                        cmd.Parameters.AddWithValue("@resolutionNotes", string.IsNullOrEmpty(resolutionNotes) ?
                            (object)DBNull.Value : resolutionNotes);
                        cmd.Parameters.AddWithValue("@reportId", reportId);

                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления статуса жалобы: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // Удалить жалобу
        public bool DeleteReport(int reportId)
        {
            try
            {
                string query = "DELETE FROM reports WHERE report_id = @reportId";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@reportId", reportId);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления жалобы: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // Получить статистику по жалобам
        public Dictionary<string, int> GetReportStats()
        {
            var stats = new Dictionary<string, int>();

            try
            {
                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();

                    // Общее количество жалоб
                    string totalQuery = "SELECT COUNT(*) FROM reports";
                    using (var cmd = new NpgsqlCommand(totalQuery, (NpgsqlConnection)conn))
                    {
                        stats["Total"] = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    // Количество новых жалоб
                    string newQuery = "SELECT COUNT(*) FROM reports WHERE status = 'new'";
                    using (var cmd = new NpgsqlCommand(newQuery, (NpgsqlConnection)conn))
                    {
                        stats["New"] = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    // Количество в обработке
                    string inProgressQuery = "SELECT COUNT(*) FROM reports WHERE status = 'in_progress'";
                    using (var cmd = new NpgsqlCommand(inProgressQuery, (NpgsqlConnection)conn))
                    {
                        stats["InProgress"] = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    // Количество решенных
                    string resolvedQuery = "SELECT COUNT(*) FROM reports WHERE status = 'resolved'";
                    using (var cmd = new NpgsqlCommand(resolvedQuery, (NpgsqlConnection)conn))
                    {
                        stats["Resolved"] = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    // Количество отклоненных
                    string rejectedQuery = "SELECT COUNT(*) FROM reports WHERE status = 'rejected'";
                    using (var cmd = new NpgsqlCommand(rejectedQuery, (NpgsqlConnection)conn))
                    {
                        stats["Rejected"] = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка получения статистики жалоб: {ex.Message}");
            }

            return stats;
        }

        // Создать новую жалобу
        public bool CreateReport(int? reportingUserId, int? reportedUserId, int? reportedArtistId,
            string violationType, string description)
        {
            try
            {
                string query = @"
                    INSERT INTO reports (
                        reporting_user_id, reported_user_id, reported_artist_id,
                        violation_type, description, submission_date, status
                    ) VALUES (
                        @reportingUserId, @reportedUserId, @reportedArtistId,
                        @violationType, @description, NOW(), 'new'
                    )";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@reportingUserId", reportingUserId ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@reportedUserId", reportedUserId ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@reportedArtistId", reportedArtistId ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@violationType", violationType);
                        cmd.Parameters.AddWithValue("@description", description);

                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания жалобы: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // Блокировать пользователя (для админов/модераторов)
        public bool BlockUser(int userId, string reason, int moderatorId)
        {
            try
            {
                string query = @"
                    UPDATE users 
                    SET access_level = 'blocked', 
                        blocked_date = NOW(),
                        blocked_by = @moderatorId,
                        block_reason = @reason
                    WHERE user_id = @userId";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        cmd.Parameters.AddWithValue("@reason", reason);
                        cmd.Parameters.AddWithValue("@moderatorId", moderatorId);

                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка блокировки пользователя: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void ShowCreateReportDialog()
        {
            if (!Session.IsLoggedIn || Session.CurrentUser == null)
            {
                MessageBox.Show("Необходимо войти в систему для создания жалобы",
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var dialog = new Form
            {
                Text = "Создание жалобы",
                Size = new Size(600, 600),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(20)
            };

            int yPos = 20;

            // Заголовок
            var titleLabel = new Label
            {
                Text = "Отправить жалобу",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                Location = new Point(10, yPos),
                AutoSize = true
            };
            mainPanel.Controls.Add(titleLabel);

            yPos += 40;

            // Тип жалобы
            var lblType = new Label
            {
                Text = "Тип нарушения:",
                Location = new Point(10, yPos),
                AutoSize = true,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            mainPanel.Controls.Add(lblType);

            var cmbViolationType = new ComboBox
            {
                Location = new Point(150, yPos - 3),
                Size = new Size(250, 25),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbViolationType.Items.AddRange(new object[]
            {
        "spam",
        "inappropriate_content",
        "harassment",
        "fake_profile",
        "copyright",
        "other"
            });
            cmbViolationType.SelectedIndex = 0;
            mainPanel.Controls.Add(cmbViolationType);

            yPos += 35;

            // Отображение типа нарушения
            var lblTypeDisplay = new Label
            {
                Location = new Point(410, yPos - 30),
                AutoSize = true,
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.DarkGray
            };
            mainPanel.Controls.Add(lblTypeDisplay);

            // Обработчик изменения типа - исправленный без switch выражения
            cmbViolationType.SelectedIndexChanged += (s, e) =>
            {
                string type = cmbViolationType.SelectedItem.ToString();
                string display;

                // Используем обычный оператор switch
                switch (type)
                {
                    case "spam":
                        display = "Спам";
                        break;
                    case "inappropriate_content":
                        display = "Неуместный контент";
                        break;
                    case "harassment":
                        display = "Преследование";
                        break;
                    case "fake_profile":
                        display = "Фейковый профиль";
                        break;
                    case "copyright":
                        display = "Нарушение авторских прав";
                        break;
                    default:
                        display = "Другое";
                        break;
                }

                lblTypeDisplay.Text = display;
            };

            // Устанавливаем начальное значение
            string initialType = cmbViolationType.SelectedItem.ToString();
            string initialDisplay;

            switch (initialType)
            {
                case "spam":
                    initialDisplay = "Спам";
                    break;
                case "inappropriate_content":
                    initialDisplay = "Неуместный контент";
                    break;
                case "harassment":
                    initialDisplay = "Преследование";
                    break;
                case "fake_profile":
                    initialDisplay = "Фейковый профиль";
                    break;
                case "copyright":
                    initialDisplay = "Нарушение авторских прав";
                    break;
                default:
                    initialDisplay = "Другое";
                    break;
            }

            lblTypeDisplay.Text = initialDisplay;

            yPos += 40;

            // Секция выбора цели жалобы
            var lblTarget = new Label
            {
                Text = "На кого/что жалуетесь:",
                Location = new Point(10, yPos),
                AutoSize = true,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            mainPanel.Controls.Add(lblTarget);

            yPos += 30;

            // Радиокнопки выбора типа цели
            var rbUser = new RadioButton
            {
                Text = "На пользователя",
                Location = new Point(30, yPos),
                AutoSize = true,
                Checked = true
            };
            mainPanel.Controls.Add(rbUser);

            var rbArtist = new RadioButton
            {
                Text = "На исполнителя",
                Location = new Point(180, yPos),
                AutoSize = true
            };
            mainPanel.Controls.Add(rbArtist);

            yPos += 30;

            // Панель поиска пользователей
            var userSearchPanel = new Panel
            {
                Location = new Point(30, yPos),
                Size = new Size(500, 150),
                BorderStyle = BorderStyle.FixedSingle,
                Visible = true
            };

            var lblSearchUser = new Label
            {
                Text = "Поиск пользователя:",
                Location = new Point(10, 10),
                AutoSize = true
            };
            userSearchPanel.Controls.Add(lblSearchUser);

            var txtSearchUser = new TextBox
            {
                Location = new Point(10, 35),
                Size = new Size(300, 25)
            };
            userSearchPanel.Controls.Add(txtSearchUser);

            var btnSearchUser = new Button
            {
                Text = "Найти",
                Location = new Point(320, 33),
                Size = new Size(80, 25)
            };
            userSearchPanel.Controls.Add(btnSearchUser);

            var userResultsPanel = new Panel
            {
                Location = new Point(10, 70),
                Size = new Size(470, 70),
                BorderStyle = BorderStyle.FixedSingle,
                AutoScroll = true
            };
            userSearchPanel.Controls.Add(userResultsPanel);

            mainPanel.Controls.Add(userSearchPanel);

            // Панель поиска исполнителей
            var artistSearchPanel = new Panel
            {
                Location = new Point(30, yPos),
                Size = new Size(500, 150),
                BorderStyle = BorderStyle.FixedSingle,
                Visible = false
            };

            var lblSearchArtist = new Label
            {
                Text = "Поиск исполнителя:",
                Location = new Point(10, 10),
                AutoSize = true
            };
            artistSearchPanel.Controls.Add(lblSearchArtist);

            var txtSearchArtist = new TextBox
            {
                Location = new Point(10, 35),
                Size = new Size(300, 25)
            };
            artistSearchPanel.Controls.Add(txtSearchArtist);

            var btnSearchArtist = new Button
            {
                Text = "Найти",
                Location = new Point(320, 33),
                Size = new Size(80, 25)
            };
            artistSearchPanel.Controls.Add(btnSearchArtist);

            var artistResultsPanel = new Panel
            {
                Location = new Point(10, 70),
                Size = new Size(470, 70),
                BorderStyle = BorderStyle.FixedSingle,
                AutoScroll = true
            };
            artistSearchPanel.Controls.Add(artistResultsPanel);

            mainPanel.Controls.Add(artistSearchPanel);

            // Переключение между панелями
            rbUser.CheckedChanged += (s, e) =>
            {
                if (rbUser.Checked)
                {
                    userSearchPanel.Visible = true;
                    artistSearchPanel.Visible = false;
                }
            };

            rbArtist.CheckedChanged += (s, e) =>
            {
                if (rbArtist.Checked)
                {
                    userSearchPanel.Visible = false;
                    artistSearchPanel.Visible = true;
                }
            };

            yPos += 160;

            // Выбранный ID цели
            int? selectedUserId = null;
            int? selectedArtistId = null;
            string selectedTargetName = "";

            var lblSelectedTarget = new Label
            {
                Location = new Point(10, yPos),
                Size = new Size(550, 40),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.DarkGreen,
                TextAlign = ContentAlignment.MiddleLeft
            };
            mainPanel.Controls.Add(lblSelectedTarget);

            yPos += 50;

            // Описание
            var lblDescription = new Label
            {
                Text = "Подробное описание нарушения:",
                Location = new Point(10, yPos),
                AutoSize = true,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            mainPanel.Controls.Add(lblDescription);

            yPos += 25;

            var txtDescription = new TextBox
            {
                Location = new Point(10, yPos),
                Size = new Size(550, 120),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                MaxLength = 1000
            };
            mainPanel.Controls.Add(txtDescription);

            yPos += 130;

            // Статус
            var lblStatus = new Label
            {
                Location = new Point(10, yPos),
                Size = new Size(550, 40),
                ForeColor = Color.Red,
                TextAlign = ContentAlignment.MiddleCenter
            };
            mainPanel.Controls.Add(lblStatus);

            yPos += 50;

            // Кнопки
            var btnSubmit = new Button
            {
                Text = "Отправить жалобу",
                Location = new Point(180, yPos),
                Size = new Size(140, 35),
                BackColor = Color.LightCoral,
                Font = new Font("Segoe UI", 10)
            };
            mainPanel.Controls.Add(btnSubmit);

            var btnCancel = new Button
            {
                Text = "Отмена",
                Location = new Point(340, yPos),
                Size = new Size(100, 35)
            };
            btnCancel.Click += (s, e) => dialog.Close();
            mainPanel.Controls.Add(btnCancel);

            // Создаем экземпляры сервисов
            var userServiceInstance = new UserService();
            var artistServiceInstance = new ArtistService();
            var reportServiceInstance = new ReportService();

            // Обработка поиска пользователей
            btnSearchUser.Click += (s, e) =>
            {
                string searchTerm = txtSearchUser.Text.Trim();
                if (string.IsNullOrEmpty(searchTerm))
                {
                    MessageBox.Show("Введите поисковый запрос", "Информация",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                userResultsPanel.Controls.Clear();

                var users = userServiceInstance.SearchUsers(searchTerm, Session.CurrentUser.UserId);

                if (users.Count == 0)
                {
                    var emptyLabel = new Label
                    {
                        Text = $"Пользователи по запросу '{searchTerm}' не найдены",
                        Font = new Font("Segoe UI", 9, FontStyle.Italic),
                        ForeColor = Color.Gray,
                        Location = new Point(10, 10),
                        AutoSize = true
                    };
                    userResultsPanel.Controls.Add(emptyLabel);
                }
                else
                {
                    int userYPos = 10;
                    foreach (var user in users.Take(5))
                    {
                        var userPanel = new Panel
                        {
                            BorderStyle = BorderStyle.FixedSingle,
                            Size = new Size(440, 50),
                            Location = new Point(10, userYPos),
                            BackColor = Color.WhiteSmoke,
                            Tag = user.UserId
                        };

                        var userNameLabel = new Label
                        {
                            Text = user.Username,
                            Font = new Font("Segoe UI", 9, FontStyle.Bold),
                            Location = new Point(10, 15),
                            AutoSize = true
                        };
                        userPanel.Controls.Add(userNameLabel);

                        var userEmailLabel = new Label
                        {
                            Text = user.Email,
                            Font = new Font("Segoe UI", 8),
                            Location = new Point(150, 15),
                            AutoSize = true
                        };
                        userPanel.Controls.Add(userEmailLabel);

                        var userRoleLabel = new Label
                        {
                            Text = user.RoleDisplay,
                            Font = new Font("Segoe UI", 8),
                            ForeColor = Color.DarkBlue,
                            Location = new Point(300, 15),
                            AutoSize = true
                        };
                        userPanel.Controls.Add(userRoleLabel);

                        var btnSelectUser = new Button
                        {
                            Text = "Выбрать",
                            Size = new Size(60, 25),
                            Location = new Point(370, 12),
                            Tag = Tuple.Create(user.UserId, user.Username)
                        };
                        btnSelectUser.Click += (s2, e2) =>
                        {
                            var tag = (Tuple<int, string>)btnSelectUser.Tag;
                            selectedUserId = tag.Item1;
                            selectedArtistId = null;
                            selectedTargetName = tag.Item2;
                            lblSelectedTarget.Text = $"Выбрано: Пользователь '{selectedTargetName}'";
                        };
                        userPanel.Controls.Add(btnSelectUser);

                        userResultsPanel.Controls.Add(userPanel);
                        userYPos += 55;
                    }
                }
            };

            // Обработка поиска исполнителей
            btnSearchArtist.Click += (s, e) =>
            {
                string searchTerm = txtSearchArtist.Text.Trim();
                if (string.IsNullOrEmpty(searchTerm))
                {
                    MessageBox.Show("Введите поисковый запрос", "Информация",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                artistResultsPanel.Controls.Clear();

                var artists = artistServiceInstance.SearchArtists(searchTerm, 5);

                if (artists.Count == 0)
                {
                    var emptyLabel = new Label
                    {
                        Text = $"Исполнители по запросу '{searchTerm}' не найдены",
                        Font = new Font("Segoe UI", 9, FontStyle.Italic),
                        ForeColor = Color.Gray,
                        Location = new Point(10, 10),
                        AutoSize = true
                    };
                    artistResultsPanel.Controls.Add(emptyLabel);
                }
                else
                {
                    int artistYPos = 10;
                    foreach (var artist in artists)
                    {
                        var artistPanel = new Panel
                        {
                            BorderStyle = BorderStyle.FixedSingle,
                            Size = new Size(440, 50),
                            Location = new Point(10, artistYPos),
                            BackColor = Color.Lavender,
                            Tag = artist.ArtistId
                        };

                        var artistNameLabel = new Label
                        {
                            Text = artist.ArtistName,
                            Font = new Font("Segoe UI", 9, FontStyle.Bold),
                            Location = new Point(10, 15),
                            AutoSize = true
                        };
                        artistPanel.Controls.Add(artistNameLabel);

                        var artistGenreLabel = new Label
                        {
                            Text = artist.Genre ?? "Жанр не указан",
                            Font = new Font("Segoe UI", 8),
                            Location = new Point(200, 15),
                            AutoSize = true
                        };
                        artistPanel.Controls.Add(artistGenreLabel);

                        var btnSelectArtist = new Button
                        {
                            Text = "Выбрать",
                            Size = new Size(60, 25),
                            Location = new Point(370, 12),
                            Tag = Tuple.Create(artist.ArtistId, artist.ArtistName)
                        };
                        btnSelectArtist.Click += (s2, e2) =>
                        {
                            var tag = (Tuple<int, string>)btnSelectArtist.Tag;
                            selectedArtistId = tag.Item1;
                            selectedUserId = null;
                            selectedTargetName = tag.Item2;
                            lblSelectedTarget.Text = $"Выбрано: Исполнитель '{selectedTargetName}'";
                        };
                        artistPanel.Controls.Add(btnSelectArtist);

                        artistResultsPanel.Controls.Add(artistPanel);
                        artistYPos += 55;
                    }
                }
            };

            // Обработка отправки жалобы
            btnSubmit.Click += (s, e) =>
            {
                if (!selectedUserId.HasValue && !selectedArtistId.HasValue)
                {
                    lblStatus.Text = "Выберите пользователя или исполнителя для жалобы";
                    return;
                }

                if (string.IsNullOrEmpty(txtDescription.Text.Trim()))
                {
                    lblStatus.Text = "Введите описание нарушения";
                    return;
                }

                string violationType = cmbViolationType.SelectedItem.ToString();
                string description = txtDescription.Text.Trim();

                try
                {
                    bool success = reportServiceInstance.CreateReport(
                        Session.CurrentUser.UserId,
                        selectedUserId,
                        selectedArtistId,
                        violationType,
                        description
                    );

                    if (success)
                    {
                        MessageBox.Show("Жалоба успешно отправлена!\nОна будет рассмотрена модератором в ближайшее время.",
                            "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        dialog.DialogResult = DialogResult.OK;
                        dialog.Close();
                    }
                    else
                    {
                        lblStatus.Text = "Не удалось отправить жалобу";
                    }
                }
                catch (Exception ex)
                {
                    lblStatus.Text = $"Ошибка: {ex.Message}";
                }
            };

            dialog.Controls.Add(mainPanel);
            dialog.ShowDialog();
        }

    }
}