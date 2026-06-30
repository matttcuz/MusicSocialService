using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using Npgsql;
using MusicSocialService.Models;

namespace MusicSocialService.Services
{
    public class UserService
    {
        private readonly DatabaseHelper dbHelper;

        public UserService()
        {
            dbHelper = new DatabaseHelper();
        }

        // Получить профиль пользователя по ID
        public User GetUserById(int userId)
        {
            try
            {
                string query = @"
                    SELECT user_id, username, email, avatar_url, biography, 
                           registration_date, last_login_date, access_level 
                    FROM users 
                    WHERE user_id = @userId";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new User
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
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки профиля: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return null;
        }

        // Обновить профиль пользователя
        public bool UpdateUserProfile(int userId, string username, string email, string biography, string avatarUrl)
        {
            try
            {
                // Проверяем уникальность username и email (кроме текущего пользователя)
                string checkQuery = @"
                    SELECT COUNT(*) FROM users 
                    WHERE (username = @username OR email = @email) 
                    AND user_id != @userId";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();

                    using (var checkCmd = new NpgsqlCommand(checkQuery, (NpgsqlConnection)conn))
                    {
                        checkCmd.Parameters.AddWithValue("@username", username);
                        checkCmd.Parameters.AddWithValue("@email", email);
                        checkCmd.Parameters.AddWithValue("@userId", userId);

                        int count = Convert.ToInt32(checkCmd.ExecuteScalar());
                        if (count > 0)
                        {
                            MessageBox.Show("Пользователь с таким именем или email уже существует", "Ошибка",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return false;
                        }
                    }

                    // Обновляем профиль
                    string updateQuery = @"
                        UPDATE users 
                        SET username = @username, 
                            email = @email, 
                            biography = @biography,
                            avatar_url = @avatarUrl
                        WHERE user_id = @userId";

                    using (var updateCmd = new NpgsqlCommand(updateQuery, (NpgsqlConnection)conn))
                    {
                        updateCmd.Parameters.AddWithValue("@username", username);
                        updateCmd.Parameters.AddWithValue("@email", email);
                        updateCmd.Parameters.AddWithValue("@biography", string.IsNullOrEmpty(biography) ?
                            (object)DBNull.Value : biography);
                        updateCmd.Parameters.AddWithValue("@avatarUrl", string.IsNullOrEmpty(avatarUrl) ?
                            (object)DBNull.Value : avatarUrl);
                        updateCmd.Parameters.AddWithValue("@userId", userId);

                        int rowsAffected = updateCmd.ExecuteNonQuery();

                        if (rowsAffected > 0)
                        {
                            // Обновляем данные в сессии
                            if (Session.CurrentUser != null && Session.CurrentUser.UserId == userId)
                            {
                                Session.CurrentUser.Username = username;
                                Session.CurrentUser.Email = email;
                                Session.CurrentUser.Biography = biography;
                                Session.CurrentUser.AvatarUrl = avatarUrl;
                            }

                            return true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления профиля: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return false;
        }

        // Изменить пароль
        public bool ChangePassword(int userId, string currentPassword, string newPassword)
        {
            try
            {
                // Проверяем текущий пароль
                string checkQuery = "SELECT COUNT(*) FROM users WHERE user_id = @userId AND password_hash = @currentPassword";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();

                    using (var checkCmd = new NpgsqlCommand(checkQuery, (NpgsqlConnection)conn))
                    {
                        checkCmd.Parameters.AddWithValue("@userId", userId);
                        checkCmd.Parameters.AddWithValue("@currentPassword", currentPassword);

                        int count = Convert.ToInt32(checkCmd.ExecuteScalar());
                        if (count == 0)
                        {
                            MessageBox.Show("Текущий пароль неверен", "Ошибка",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return false;
                        }
                    }

                    // Обновляем пароль
                    string updateQuery = "UPDATE users SET password_hash = @newPassword WHERE user_id = @userId";

                    using (var updateCmd = new NpgsqlCommand(updateQuery, (NpgsqlConnection)conn))
                    {
                        updateCmd.Parameters.AddWithValue("@newPassword", newPassword);
                        updateCmd.Parameters.AddWithValue("@userId", userId);

                        return updateCmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка изменения пароля: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // Получить статистику пользователя
        public Dictionary<string, int> GetUserStats(int userId)
        {
            var stats = new Dictionary<string, int>();

            try
            {
                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();

                    // Количество избранных исполнителей
                    string favoritesQuery = "SELECT COUNT(*) FROM favorite_artists WHERE user_id = @userId";
                    using (var cmd = new NpgsqlCommand(favoritesQuery, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        stats["FavoritesCount"] = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    // Количество друзей (принятые заявки)
                    string friendsQuery = @"
                        SELECT COUNT(*) FROM friendships 
                        WHERE (initiator_user_id = @userId OR target_user_id = @userId) 
                        AND status = 'accepted'";
                    using (var cmd = new NpgsqlCommand(friendsQuery, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        stats["FriendsCount"] = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    // Количество входящих заявок в друзья
                    string pendingQuery = @"
                        SELECT COUNT(*) FROM friendships 
                        WHERE target_user_id = @userId AND status = 'pending'";
                    using (var cmd = new NpgsqlCommand(pendingQuery, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        stats["PendingRequests"] = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    // Количество жалоб
                    string reportsQuery = "SELECT COUNT(*) FROM reports WHERE reporting_user_id = @userId";
                    using (var cmd = new NpgsqlCommand(reportsQuery, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        stats["ReportsCount"] = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка получения статистики: {ex.Message}");
            }

            return stats;
        }

        // Поиск пользователей
        public List<User> SearchUsers(string searchTerm, int currentUserId)
        {
            var users = new List<User>();

            try
            {
                string query = @"
                    SELECT user_id, username, email, avatar_url, biography, 
                           registration_date, last_login_date, access_level 
                    FROM users 
                    WHERE (username ILIKE @searchTerm OR email ILIKE @searchTerm) 
                    AND user_id != @currentUserId
                    ORDER BY username
                    LIMIT 50";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@searchTerm", $"%{searchTerm}%");
                        cmd.Parameters.AddWithValue("@currentUserId", currentUserId);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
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

                                users.Add(user);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка поиска пользователей: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return users;
        }

        // Получить топ пользователей по количеству друзей
        public List<User> GetTopUsers(int limit = 10)
        {
            var users = new List<User>();

            try
            {
                string query = @"
                    SELECT u.user_id, u.username, u.email, u.avatar_url, u.biography,
                           u.registration_date, u.last_login_date, u.access_level,
                           COUNT(f.friendship_id) as friends_count
                    FROM users u
                    LEFT JOIN friendships f ON (u.user_id = f.initiator_user_id OR u.user_id = f.target_user_id)
                        AND f.status = 'accepted'
                    WHERE u.access_level = 'user'
                    GROUP BY u.user_id, u.username, u.email, u.avatar_url, u.biography,
                             u.registration_date, u.last_login_date, u.access_level
                    ORDER BY friends_count DESC, u.username
                    LIMIT @limit";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@limit", limit);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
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

                                users.Add(user);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка получения топ пользователей: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return users;
        }
    }
}