using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using Npgsql;
using MusicSocialService.Models;

namespace MusicSocialService.Services
{
    public class FriendshipService
    {
        private readonly DatabaseHelper dbHelper;

        public FriendshipService()
        {
            dbHelper = new DatabaseHelper();
        }

        // Получить всех друзей пользователя (принятые заявки)
        public List<User> GetUserFriends(int userId)
        {
            var friends = new List<User>();

            try
            {
                string query = @"
                    SELECT u.user_id, u.username, u.email, u.avatar_url, u.biography,
                           u.registration_date, u.last_login_date, u.access_level,
                           f.created_date as friendship_date
                    FROM users u
                    INNER JOIN friendships f ON (
                        (f.initiator_user_id = @userId AND f.target_user_id = u.user_id) OR
                        (f.target_user_id = @userId AND f.initiator_user_id = u.user_id)
                    )
                    WHERE f.status = 'accepted'
                    ORDER BY f.updated_date DESC";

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
                                var friend = new User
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

                                friends.Add(friend);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки друзей: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return friends;
        }

        // Получить входящие заявки в друзья
        public List<Friendship> GetPendingRequests(int userId)
        {
            var requests = new List<Friendship>();

            try
            {
                string query = @"
                    SELECT f.friendship_id, f.initiator_user_id, f.target_user_id,
                           f.status, f.created_date, f.updated_date,
                           u.username as initiator_username
                    FROM friendships f
                    INNER JOIN users u ON f.initiator_user_id = u.user_id
                    WHERE f.target_user_id = @userId AND f.status = 'pending'
                    ORDER BY f.created_date DESC";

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
                                var request = new Friendship
                                {
                                    FriendshipId = reader.GetInt32(0),
                                    InitiatorUserId = reader.GetInt32(1),
                                    TargetUserId = reader.GetInt32(2),
                                    Status = reader.GetString(3),
                                    CreatedDate = reader.GetDateTime(4),
                                    UpdatedDate = reader.GetDateTime(5)
                                };

                                request.InitiatorUser = new User
                                {
                                    UserId = reader.GetInt32(1),
                                    Username = reader.GetString(6)
                                };

                                requests.Add(request);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заявок: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return requests;
        }

        // Получить исходящие заявки в друзья
        public List<Friendship> GetSentRequests(int userId)
        {
            var requests = new List<Friendship>();

            try
            {
                string query = @"
                    SELECT f.friendship_id, f.initiator_user_id, f.target_user_id,
                           f.status, f.created_date, f.updated_date,
                           u.username as target_username
                    FROM friendships f
                    INNER JOIN users u ON f.target_user_id = u.user_id
                    WHERE f.initiator_user_id = @userId AND f.status = 'pending'
                    ORDER BY f.created_date DESC";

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
                                var request = new Friendship
                                {
                                    FriendshipId = reader.GetInt32(0),
                                    InitiatorUserId = reader.GetInt32(1),
                                    TargetUserId = reader.GetInt32(2),
                                    Status = reader.GetString(3),
                                    CreatedDate = reader.GetDateTime(4),
                                    UpdatedDate = reader.GetDateTime(5)
                                };

                                request.TargetUser = new User
                                {
                                    UserId = reader.GetInt32(2),
                                    Username = reader.GetString(6)
                                };

                                requests.Add(request);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки отправленных заявок: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return requests;
        }

        // Отправить заявку в друзья
        public bool SendFriendRequest(int initiatorId, int targetId)
        {
            try
            {
                // Проверяем, не отправили ли уже заявку
                string checkQuery = @"
                    SELECT COUNT(*) FROM friendships 
                    WHERE (initiator_user_id = @initiatorId AND target_user_id = @targetId)
                       OR (initiator_user_id = @targetId AND target_user_id = @initiatorId)";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();

                    using (var checkCmd = new NpgsqlCommand(checkQuery, (NpgsqlConnection)conn))
                    {
                        checkCmd.Parameters.AddWithValue("@initiatorId", initiatorId);
                        checkCmd.Parameters.AddWithValue("@targetId", targetId);

                        int count = Convert.ToInt32(checkCmd.ExecuteScalar());
                        if (count > 0)
                        {
                            MessageBox.Show("Заявка в друзья уже отправлена или вы уже друзья", "Информация",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return false;
                        }
                    }

                    // Отправляем заявку
                    string insertQuery = @"
                        INSERT INTO friendships (initiator_user_id, target_user_id, status, created_date, updated_date)
                        VALUES (@initiatorId, @targetId, 'pending', NOW(), NOW())";

                    using (var insertCmd = new NpgsqlCommand(insertQuery, (NpgsqlConnection)conn))
                    {
                        insertCmd.Parameters.AddWithValue("@initiatorId", initiatorId);
                        insertCmd.Parameters.AddWithValue("@targetId", targetId);

                        bool success = insertCmd.ExecuteNonQuery() > 0;

                        if (success)
                        {
                            // Триггер в БД автоматически создаст уведомление
                            MessageBox.Show("Заявка в друзья отправлена!", "Успех",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }

                        return success;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка отправки заявки: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // Принять заявку в друзья
        public bool AcceptFriendRequest(int friendshipId)
        {
            try
            {
                string query = @"
                    UPDATE friendships 
                    SET status = 'accepted', updated_date = NOW()
                    WHERE friendship_id = @friendshipId AND status = 'pending'";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@friendshipId", friendshipId);
                        bool success = cmd.ExecuteNonQuery() > 0;

                        if (success)
                        {
                            // Триггер в БД автоматически создаст уведомление
                            MessageBox.Show("Заявка в друзья принята!", "Успех",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }

                        return success;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка принятия заявки: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // Отклонить заявку в друзья
        public bool DeclineFriendRequest(int friendshipId)
        {
            try
            {
                string query = @"
                    UPDATE friendships 
                    SET status = 'declined', updated_date = NOW()
                    WHERE friendship_id = @friendshipId AND status = 'pending'";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@friendshipId", friendshipId);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка отклонения заявки: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // Удалить друга
        public bool RemoveFriend(int userId, int friendId)
        {
            try
            {
                string query = @"
                    DELETE FROM friendships 
                    WHERE ((initiator_user_id = @userId AND target_user_id = @friendId)
                        OR (initiator_user_id = @friendId AND target_user_id = @userId))
                    AND status = 'accepted'";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        cmd.Parameters.AddWithValue("@friendId", friendId);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления друга: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // Проверить статус дружбы между пользователями
        public string GetFriendshipStatus(int userId1, int userId2)
        {
            if (userId1 == userId2) return "self";

            try
            {
                string query = @"
                    SELECT status 
                    FROM friendships 
                    WHERE (initiator_user_id = @userId1 AND target_user_id = @userId2)
                       OR (initiator_user_id = @userId2 AND target_user_id = @userId1)";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@userId1", userId1);
                        cmd.Parameters.AddWithValue("@userId2", userId2);

                        var result = cmd.ExecuteScalar();
                        return result?.ToString() ?? "none";
                    }
                }
            }
            catch
            {
                return "none";
            }
        }

        // Получить общих друзей
        public List<User> GetCommonFriends(int userId1, int userId2)
        {
            var commonFriends = new List<User>();

            try
            {
                // Сложный запрос для поиска общих друзей
                string query = @"
                    WITH user1_friends AS (
                        SELECT 
                            CASE 
                                WHEN initiator_user_id = @userId1 THEN target_user_id
                                ELSE initiator_user_id
                            END as friend_id
                        FROM friendships 
                        WHERE (initiator_user_id = @userId1 OR target_user_id = @userId1)
                          AND status = 'accepted'
                    ),
                    user2_friends AS (
                        SELECT 
                            CASE 
                                WHEN initiator_user_id = @userId2 THEN target_user_id
                                ELSE initiator_user_id
                            END as friend_id
                        FROM friendships 
                        WHERE (initiator_user_id = @userId2 OR target_user_id = @userId2)
                          AND status = 'accepted'
                    )
                    SELECT u.user_id, u.username, u.email, u.avatar_url
                    FROM users u
                    INNER JOIN user1_friends f1 ON u.user_id = f1.friend_id
                    INNER JOIN user2_friends f2 ON u.user_id = f2.friend_id
                    ORDER BY u.username";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@userId1", userId1);
                        cmd.Parameters.AddWithValue("@userId2", userId2);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var friend = new User
                                {
                                    UserId = reader.GetInt32(0),
                                    Username = reader.GetString(1),
                                    Email = reader.GetString(2),
                                    AvatarUrl = reader.IsDBNull(3) ? null : reader.GetString(3)
                                };

                                commonFriends.Add(friend);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка поиска общих друзей: {ex.Message}");
            }

            return commonFriends;
        }

        // Поиск пользователей для добавления в друзья
        public List<User> FindPotentialFriends(int userId, string searchTerm = "", int limit = 50)
        {
            var users = new List<User>();

            try
            {
                // Ищем пользователей, которые еще не друзья
                string query = @"
                    SELECT u.user_id, u.username, u.email, u.avatar_url, u.biography,
                           u.registration_date, u.access_level,
                           COUNT(DISTINCT fa1.artist_id) as common_artists_count
                    FROM users u
                    LEFT JOIN favorite_artists fa1 ON u.user_id = fa1.user_id
                    LEFT JOIN favorite_artists fa2 ON fa1.artist_id = fa2.artist_id AND fa2.user_id = @userId
                    WHERE u.user_id != @userId
                      AND u.access_level = 'user'
                      AND NOT EXISTS (
                          SELECT 1 FROM friendships f
                          WHERE (f.initiator_user_id = @userId AND f.target_user_id = u.user_id)
                             OR (f.initiator_user_id = u.user_id AND f.target_user_id = @userId)
                      )";

                if (!string.IsNullOrEmpty(searchTerm))
                {
                    query += " AND (u.username ILIKE @searchTerm OR u.email ILIKE @searchTerm)";
                }

                query += @"
                    GROUP BY u.user_id, u.username, u.email, u.avatar_url, u.biography,
                             u.registration_date, u.access_level
                    ORDER BY common_artists_count DESC, u.username
                    LIMIT @limit";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        cmd.Parameters.AddWithValue("@limit", limit);

                        if (!string.IsNullOrEmpty(searchTerm))
                        {
                            cmd.Parameters.AddWithValue("@searchTerm", $"%{searchTerm}%");
                        }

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
                                    AccessLevel = reader.GetString(6)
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

        // Получить рекомендации друзей на основе общих интересов
        public List<User> GetFriendRecommendations(int userId, int limit = 10)
        {
            var recommendations = new List<User>();

            try
            {
                // Используем запрос из вашей БД (запрос 9)
                string query = @"
                    WITH user_common_artists AS (
                        SELECT
                            u1.user_id AS base_user_id,
                            u2.user_id AS recommended_user_id,
                            COUNT(DISTINCT fa1.artist_id) AS common_artists,
                            (COUNT(DISTINCT fa1.artist_id) * 100.0 /
                            GREATEST((SELECT COUNT(*) FROM favorite_artists WHERE user_id = u1.user_id), 1)) AS match_percentage
                        FROM users u1
                        JOIN favorite_artists fa1 ON u1.user_id = fa1.user_id
                        JOIN favorite_artists fa2 ON fa1.artist_id = fa2.artist_id
                        JOIN users u2 ON fa2.user_id = u2.user_id
                        WHERE u1.user_id != u2.user_id
                        AND u1.user_id = @userId
                        AND NOT EXISTS (
                            SELECT 1 FROM friendships f
                            WHERE (f.initiator_user_id = u1.user_id AND f.target_user_id = u2.user_id)
                            OR (f.initiator_user_id = u2.user_id AND f.target_user_id = u1.user_id)
                        )
                        GROUP BY u1.user_id, u2.user_id
                        HAVING COUNT(DISTINCT fa1.artist_id) >= 2
                    )
                    SELECT
                        u.user_id,
                        u.username,
                        u.email,
                        u.avatar_url,
                        u.biography,
                        uca.common_artists,
                        uca.match_percentage
                    FROM user_common_artists uca
                    JOIN users u ON uca.recommended_user_id = u.user_id
                    ORDER BY uca.match_percentage DESC
                    LIMIT @limit";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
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
                                    Biography = reader.IsDBNull(4) ? null : reader.GetString(4)
                                };

                                recommendations.Add(user);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка получения рекомендаций: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return recommendations;
        }
    }
}