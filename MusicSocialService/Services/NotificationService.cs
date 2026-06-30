using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using Npgsql;
using MusicSocialService.Models;

namespace MusicSocialService.Services
{
    public class NotificationService
    {
        private readonly DatabaseHelper dbHelper;

        public NotificationService()
        {
            dbHelper = new DatabaseHelper();
        }

        // Получить все уведомления пользователя
        public List<Notification> GetUserNotifications(int userId, bool unreadOnly = false)
        {
            var notifications = new List<Notification>();

            try
            {
                string query = @"
                    SELECT notification_id, user_id, notification_type, 
                           content, created_date, is_read 
                    FROM notifications 
                    WHERE user_id = @userId";

                if (unreadOnly)
                {
                    query += " AND is_read = false";
                }

                query += " ORDER BY created_date DESC";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var notification = new Notification
                                {
                                    NotificationId = reader.GetInt32(0),
                                    UserId = reader.GetInt32(1),
                                    NotificationType = reader.GetString(2),
                                    Content = reader.GetString(3),
                                    CreatedDate = reader.GetDateTime(4),
                                    IsRead = reader.GetBoolean(5)
                                };

                                notifications.Add(notification);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки уведомлений: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return notifications;
        }

        // Получить количество непрочитанных уведомлений
        public int GetUnreadCount(int userId)
        {
            try
            {
                string query = "SELECT COUNT(*) FROM notifications WHERE user_id = @userId AND is_read = false";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        return Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка получения количества уведомлений: {ex.Message}");
                return 0;
            }
        }

        // Пометить уведомление как прочитанное
        public bool MarkAsRead(int notificationId)
        {
            try
            {
                string query = "UPDATE notifications SET is_read = true WHERE notification_id = @notificationId";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@notificationId", notificationId);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления уведомления: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // Пометить все уведомления как прочитанные
        public bool MarkAllAsRead(int userId)
        {
            try
            {
                string query = "UPDATE notifications SET is_read = true WHERE user_id = @userId AND is_read = false";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления уведомлений: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // Удалить уведомление
        public bool DeleteNotification(int notificationId)
        {
            try
            {
                string query = "DELETE FROM notifications WHERE notification_id = @notificationId";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@notificationId", notificationId);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления уведомления: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // Удалить все прочитанные уведомления
        public bool DeleteAllRead(int userId)
        {
            try
            {
                string query = "DELETE FROM notifications WHERE user_id = @userId AND is_read = true";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления уведомлений: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // Создать тестовое уведомление (для демонстрации)
        public bool CreateTestNotification(int userId, string type = "system", string content = "Тестовое уведомление")
        {
            try
            {
                string query = @"
                    INSERT INTO notifications (user_id, notification_type, content, created_date, is_read)
                    VALUES (@userId, @type, @content, NOW(), false)";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        cmd.Parameters.AddWithValue("@type", type);
                        cmd.Parameters.AddWithValue("@content", content);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания уведомления: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }
    }
}