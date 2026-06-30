using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using Npgsql;
using MusicSocialService.Models;

namespace MusicSocialService.Services
{
    public class ArtistService
    {
        private readonly DatabaseHelper dbHelper;

        public ArtistService()
        {
            dbHelper = new DatabaseHelper();
        }
        public List<Artist> GetAllArtists(string searchTerm = "", string genre = "", int limit = 100)
        {
            var artists = new List<Artist>();

            try
            {
                string query = @"
                    SELECT artist_id, artist_name, genre, artist_biography, artist_avatar_url 
                    FROM artists 
                    WHERE 1=1";

                var parameters = new List<NpgsqlParameter>();

                if (!string.IsNullOrEmpty(searchTerm))
                {
                    query += " AND (artist_name ILIKE @searchTerm OR artist_biography ILIKE @searchTerm)";
                    parameters.Add(new NpgsqlParameter("@searchTerm", $"%{searchTerm}%"));
                }

                if (!string.IsNullOrEmpty(genre))
                {
                    query += " AND genre ILIKE @genre";
                    parameters.Add(new NpgsqlParameter("@genre", $"%{genre}%"));
                }

                query += " ORDER BY artist_name LIMIT @limit";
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
                                var artist = new Artist
                                {
                                    ArtistId = reader.GetInt32(0),
                                    ArtistName = reader.GetString(1),
                                    Genre = reader.IsDBNull(2) ? null : reader.GetString(2),
                                    ArtistBiography = reader.IsDBNull(3) ? null : reader.GetString(3),
                                    ArtistAvatarUrl = reader.IsDBNull(4) ? null : reader.GetString(4)
                                };

                                artists.Add(artist);
                            }
                        }
                    }
                }
                foreach (var artist in artists)
                {
                    artist.FavoritesCount = GetFavoritesCount(artist.ArtistId);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки исполнителей: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return artists;
        }
        public int GetFavoritesCount(int artistId)
        {
            try
            {
                string query = "SELECT COUNT(*) FROM favorite_artists WHERE artist_id = @artistId";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@artistId", artistId);
                        return Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
            catch
            {
                return 0;
            }
        }
        public List<Artist> GetUserFavorites(int userId, string searchTerm = "")
        {
            var artists = new List<Artist>();

            try
            {
                string query = @"
                    SELECT a.artist_id, a.artist_name, a.genre, a.artist_biography, a.artist_avatar_url,
                           fa.added_date
                    FROM artists a
                    INNER JOIN favorite_artists fa ON a.artist_id = fa.artist_id
                    WHERE fa.user_id = @userId";

                if (!string.IsNullOrEmpty(searchTerm))
                {
                    query += " AND (a.artist_name ILIKE @searchTerm OR a.genre ILIKE @searchTerm)";
                }

                query += " ORDER BY fa.added_date DESC";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        if (!string.IsNullOrEmpty(searchTerm))
                        {
                            cmd.Parameters.AddWithValue("@searchTerm", $"%{searchTerm}%");
                        }

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var artist = new Artist
                                {
                                    ArtistId = reader.GetInt32(0),
                                    ArtistName = reader.GetString(1),
                                    Genre = reader.IsDBNull(2) ? null : reader.GetString(2),
                                    ArtistBiography = reader.IsDBNull(3) ? null : reader.GetString(3),
                                    ArtistAvatarUrl = reader.IsDBNull(4) ? null : reader.GetString(4),
                                    FavoritesCount = GetFavoritesCount(reader.GetInt32(0))
                                };

                                artists.Add(artist);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки избранных: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return artists;
        }

        // Добавить исполнителя в избранное
        public bool AddToFavorites(int userId, int artistId)
        {
            try
            {
                // Проверяем, не добавлен ли уже
                string checkQuery = "SELECT COUNT(*) FROM favorite_artists WHERE user_id = @userId AND artist_id = @artistId";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();

                    using (var checkCmd = new NpgsqlCommand(checkQuery, (NpgsqlConnection)conn))
                    {
                        checkCmd.Parameters.AddWithValue("@userId", userId);
                        checkCmd.Parameters.AddWithValue("@artistId", artistId);

                        int count = Convert.ToInt32(checkCmd.ExecuteScalar());
                        if (count > 0)
                        {
                            MessageBox.Show("Этот исполнитель уже в избранном", "Информация",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return false;
                        }
                    }

                    // Добавляем в избранное
                    string insertQuery = "INSERT INTO favorite_artists (user_id, artist_id, added_date) VALUES (@userId, @artistId, NOW())";

                    using (var insertCmd = new NpgsqlCommand(insertQuery, (NpgsqlConnection)conn))
                    {
                        insertCmd.Parameters.AddWithValue("@userId", userId);
                        insertCmd.Parameters.AddWithValue("@artistId", artistId);

                        return insertCmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка добавления в избранное: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // Удалить исполнителя из избранного
        public bool RemoveFromFavorites(int userId, int artistId)
        {
            try
            {
                string query = "DELETE FROM favorite_artists WHERE user_id = @userId AND artist_id = @artistId";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        cmd.Parameters.AddWithValue("@artistId", artistId);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления из избранного: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // Получить топ исполнителей
        public List<Artist> GetTopArtists(int limit = 10)
        {
            var artists = new List<Artist>();

            try
            {
                string query = @"
                    SELECT a.artist_id, a.artist_name, a.genre, a.artist_biography, a.artist_avatar_url,
                           COUNT(fa.user_id) as favorites_count
                    FROM artists a
                    LEFT JOIN favorite_artists fa ON a.artist_id = fa.artist_id
                    GROUP BY a.artist_id, a.artist_name, a.genre, a.artist_biography, a.artist_avatar_url
                    ORDER BY favorites_count DESC, a.artist_name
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
                                var artist = new Artist
                                {
                                    ArtistId = reader.GetInt32(0),
                                    ArtistName = reader.GetString(1),
                                    Genre = reader.IsDBNull(2) ? null : reader.GetString(2),
                                    ArtistBiography = reader.IsDBNull(3) ? null : reader.GetString(3),
                                    ArtistAvatarUrl = reader.IsDBNull(4) ? null : reader.GetString(4),
                                    FavoritesCount = reader.GetInt32(5)
                                };

                                artists.Add(artist);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки топ исполнителей: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return artists;
        }

        // Получить все жанры
        public List<string> GetAllGenres()
        {
            var genres = new List<string>();

            try
            {
                string query = "SELECT DISTINCT genre FROM artists WHERE genre IS NOT NULL ORDER BY genre";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                genres.Add(reader.GetString(0));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки жанров: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return genres;
        }

        // Получить статистику по жанрам
        public Dictionary<string, int> GetGenreStats()
        {
            var stats = new Dictionary<string, int>();

            try
            {
                string query = @"
                    SELECT genre, COUNT(*) as artist_count
                    FROM artists 
                    WHERE genre IS NOT NULL
                    GROUP BY genre
                    ORDER BY artist_count DESC";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                stats.Add(reader.GetString(0), reader.GetInt32(1));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки статистики жанров: {ex.Message}");
            }

            return stats;
        }

        // Найти исполнителей по имени
        public List<Artist> SearchArtists(string searchTerm, int limit = 50)
        {
            return GetAllArtists(searchTerm, "", limit);
        }

        // Получить исполнителя по ID
        public Artist GetArtistById(int artistId)
        {
            try
            {
                string query = @"
                    SELECT artist_id, artist_name, genre, artist_biography, artist_avatar_url 
                    FROM artists 
                    WHERE artist_id = @artistId";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@artistId", artistId);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                var artist = new Artist
                                {
                                    ArtistId = reader.GetInt32(0),
                                    ArtistName = reader.GetString(1),
                                    Genre = reader.IsDBNull(2) ? null : reader.GetString(2),
                                    ArtistBiography = reader.IsDBNull(3) ? null : reader.GetString(3),
                                    ArtistAvatarUrl = reader.IsDBNull(4) ? null : reader.GetString(4)
                                };

                                artist.FavoritesCount = GetFavoritesCount(artistId);
                                return artist;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки исполнителя: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return null;
        }

        // Проверить, добавлен ли исполнитель в избранное
        public bool IsArtistInFavorites(int userId, int artistId)
        {
            try
            {
                string query = "SELECT COUNT(*) FROM favorite_artists WHERE user_id = @userId AND artist_id = @artistId";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        cmd.Parameters.AddWithValue("@artistId", artistId);
                        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                    }
                }
            }
            catch
            {
                return false;
            }
        }
    }
}