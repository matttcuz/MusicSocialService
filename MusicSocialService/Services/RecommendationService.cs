using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using Npgsql;
using MusicSocialService.Models;

namespace MusicSocialService.Services
{
    public class RecommendationService
    {
        private readonly DatabaseHelper dbHelper;
        private readonly ArtistService artistService;
        private readonly FriendshipService friendshipService;

        public RecommendationService()
        {
            dbHelper = new DatabaseHelper();
            artistService = new ArtistService();
            friendshipService = new FriendshipService();
        }

        // Рекомендации исполнителей на основе избранного пользователя
        public List<Artist> GetArtistRecommendations(int userId, int limit = 20)
        {
            var recommendations = new List<Artist>();

            try
            {
                // Находим исполнителей, которых лайкают пользователи с похожими вкусами
                string query = @"
                    WITH user_favorites AS (
                        SELECT artist_id FROM favorite_artists WHERE user_id = @userId
                    ),
                    similar_users AS (
                        SELECT DISTINCT fa.user_id,
                               COUNT(DISTINCT fa.artist_id) as common_artists
                        FROM favorite_artists fa
                        JOIN user_favorites uf ON fa.artist_id = uf.artist_id
                        WHERE fa.user_id != @userId
                        GROUP BY fa.user_id
                        HAVING COUNT(DISTINCT fa.artist_id) >= 2
                        ORDER BY common_artists DESC
                        LIMIT 50
                    ),
                    recommended_artists AS (
                        SELECT 
                            a.artist_id,
                            a.artist_name,
                            a.genre,
                            a.artist_biography,
                            a.artist_avatar_url,
                            COUNT(DISTINCT su.user_id) as recommendation_score
                        FROM artists a
                        JOIN favorite_artists fa ON a.artist_id = fa.artist_id
                        JOIN similar_users su ON fa.user_id = su.user_id
                        WHERE a.artist_id NOT IN (SELECT artist_id FROM user_favorites)
                        GROUP BY a.artist_id, a.artist_name, a.genre, a.artist_biography, a.artist_avatar_url
                        ORDER BY recommendation_score DESC, a.artist_name
                        LIMIT @limit
                    )
                    SELECT 
                        ra.artist_id,
                        ra.artist_name,
                        ra.genre,
                        ra.artist_biography,
                        ra.artist_avatar_url,
                        ra.recommendation_score,
                        (SELECT COUNT(*) FROM favorite_artists WHERE artist_id = ra.artist_id) as total_favorites
                    FROM recommended_artists ra";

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
                                var artist = new Artist
                                {
                                    ArtistId = reader.GetInt32(0),
                                    ArtistName = reader.GetString(1),
                                    Genre = reader.IsDBNull(2) ? null : reader.GetString(2),
                                    ArtistBiography = reader.IsDBNull(3) ? null : reader.GetString(3),
                                    ArtistAvatarUrl = reader.IsDBNull(4) ? null : reader.GetString(4),
                                    FavoritesCount = reader.GetInt32(6)
                                };

                                recommendations.Add(artist);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка получения рекомендаций исполнителей: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return recommendations;
        }

        // Рекомендации исполнителей на основе жанров
        public List<Artist> GetGenreBasedRecommendations(int userId, int limit = 10)
        {
            var recommendations = new List<Artist>();

            try
            {
                // Находим любимые жанры пользователя
                string query = @"
                    WITH user_top_genres AS (
                        SELECT a.genre, COUNT(*) as genre_count
                        FROM favorite_artists fa
                        JOIN artists a ON fa.artist_id = a.artist_id
                        WHERE fa.user_id = @userId AND a.genre IS NOT NULL
                        GROUP BY a.genre
                        ORDER BY genre_count DESC
                        LIMIT 3
                    ),
                    recommended_artists AS (
                        SELECT 
                            a.artist_id,
                            a.artist_name,
                            a.genre,
                            a.artist_biography,
                            a.artist_avatar_url,
                            utg.genre_count as genre_score
                        FROM artists a
                        JOIN user_top_genres utg ON a.genre = utg.genre
                        WHERE a.artist_id NOT IN (
                            SELECT artist_id FROM favorite_artists WHERE user_id = @userId
                        )
                        ORDER BY utg.genre_count DESC, a.artist_name
                        LIMIT @limit
                    )
                    SELECT 
                        ra.artist_id,
                        ra.artist_name,
                        ra.genre,
                        ra.artist_biography,
                        ra.artist_avatar_url,
                        ra.genre_score,
                        (SELECT COUNT(*) FROM favorite_artists WHERE artist_id = ra.artist_id) as total_favorites
                    FROM recommended_artists ra";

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
                                var artist = new Artist
                                {
                                    ArtistId = reader.GetInt32(0),
                                    ArtistName = reader.GetString(1),
                                    Genre = reader.IsDBNull(2) ? null : reader.GetString(2),
                                    ArtistBiography = reader.IsDBNull(3) ? null : reader.GetString(3),
                                    ArtistAvatarUrl = reader.IsDBNull(4) ? null : reader.GetString(4),
                                    FavoritesCount = reader.GetInt32(6)
                                };

                                recommendations.Add(artist);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка получения рекомендаций по жанрам: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return recommendations;
        }

        // Рекомендации исполнителей на основе популярности среди друзей
        public List<Artist> GetFriendsFavoriteRecommendations(int userId, int limit = 15)
        {
            var recommendations = new List<Artist>();

            try
            {
                string query = @"
                    WITH user_friends AS (
                        SELECT 
                            CASE 
                                WHEN initiator_user_id = @userId THEN target_user_id
                                ELSE initiator_user_id
                            END as friend_id
                        FROM friendships 
                        WHERE (initiator_user_id = @userId OR target_user_id = @userId)
                          AND status = 'accepted'
                    ),
                    friends_favorites AS (
                        SELECT 
                            fa.artist_id,
                            COUNT(DISTINCT ff.friend_id) as friend_count
                        FROM favorite_artists fa
                        JOIN user_friends ff ON fa.user_id = ff.friend_id
                        WHERE fa.artist_id NOT IN (
                            SELECT artist_id FROM favorite_artists WHERE user_id = @userId
                        )
                        GROUP BY fa.artist_id
                        HAVING COUNT(DISTINCT ff.friend_id) >= 1
                    )
                    SELECT 
                        a.artist_id,
                        a.artist_name,
                        a.genre,
                        a.artist_biography,
                        a.artist_avatar_url,
                        ff.friend_count,
                        (SELECT COUNT(*) FROM favorite_artists WHERE artist_id = a.artist_id) as total_favorites
                    FROM artists a
                    JOIN friends_favorites ff ON a.artist_id = ff.artist_id
                    ORDER BY ff.friend_count DESC, total_favorites DESC, a.artist_name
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
                                var artist = new Artist
                                {
                                    ArtistId = reader.GetInt32(0),
                                    ArtistName = reader.GetString(1),
                                    Genre = reader.IsDBNull(2) ? null : reader.GetString(2),
                                    ArtistBiography = reader.IsDBNull(3) ? null : reader.GetString(3),
                                    ArtistAvatarUrl = reader.IsDBNull(4) ? null : reader.GetString(4),
                                    FavoritesCount = reader.GetInt32(6)
                                };

                                recommendations.Add(artist);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка получения рекомендаций друзей: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return recommendations;
        }

        // Похожие исполнители на основе жанра
        public List<Artist> GetSimilarArtists(int artistId, int limit = 10)
        {
            var similarArtists = new List<Artist>();

            try
            {
                string query = @"
                    WITH target_artist AS (
                        SELECT genre FROM artists WHERE artist_id = @artistId
                    )
                    SELECT 
                        a.artist_id,
                        a.artist_name,
                        a.genre,
                        a.artist_biography,
                        a.artist_avatar_url,
                        (SELECT COUNT(*) FROM favorite_artists WHERE artist_id = a.artist_id) as total_favorites
                    FROM artists a
                    JOIN target_artist ta ON a.genre = ta.genre
                    WHERE a.artist_id != @artistId
                    ORDER BY total_favorites DESC, a.artist_name
                    LIMIT @limit";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@artistId", artistId);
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

                                similarArtists.Add(artist);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка поиска похожих исполнителей: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return similarArtists;
        }

        // Популярные исполнители среди новых пользователей
        public List<Artist> GetTrendingArtists(int days = 30, int limit = 10)
        {
            var trendingArtists = new List<Artist>();

            try
            {
                // Вычисляем пороговую дату вручную
                DateTime thresholdDate = DateTime.Now.AddDays(-days);

                string query = @"
            SELECT 
                a.artist_id,
                a.artist_name,
                a.genre,
                a.artist_biography,
                a.artist_avatar_url,
                COUNT(fa.artist_id) as recent_favorites,
                (SELECT COUNT(*) FROM favorite_artists WHERE artist_id = a.artist_id) as total_favorites
            FROM artists a
            JOIN favorite_artists fa ON a.artist_id = fa.artist_id
            WHERE fa.added_date >= @thresholdDate
            GROUP BY a.artist_id, a.artist_name, a.genre, a.artist_biography, a.artist_avatar_url
            ORDER BY recent_favorites DESC, total_favorites DESC
            LIMIT @limit";

                using (var conn = dbHelper.CreateConnection())
                {
                    conn.Open();
                    using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                    {
                        cmd.Parameters.AddWithValue("@thresholdDate", thresholdDate);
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
                                    FavoritesCount = reader.GetInt32(6)
                                };

                                trendingArtists.Add(artist);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка получения трендовых исполнителей: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return trendingArtists;
        }


        // Рекомендации для нового пользователя (основанные на общей популярности)
        public List<Artist> GetPopularArtistsForNewUser(int limit = 20)
        {
            var popularArtists = new List<Artist>();

            try
            {
                string query = @"
                    SELECT 
                        a.artist_id,
                        a.artist_name,
                        a.genre,
                        a.artist_biography,
                        a.artist_avatar_url,
                        COUNT(fa.user_id) as total_favorites
                    FROM artists a
                    LEFT JOIN favorite_artists fa ON a.artist_id = fa.artist_id
                    GROUP BY a.artist_id, a.artist_name, a.genre, a.artist_biography, a.artist_avatar_url
                    ORDER BY total_favorites DESC, a.artist_name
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

                                popularArtists.Add(artist);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка получения популярных исполнителей: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return popularArtists;
        }

        // Получить все рекомендации в одном методе
        public Dictionary<string, List<Artist>> GetAllRecommendations(int userId)
        {
            var recommendations = new Dictionary<string, List<Artist>>();

            if (userId <= 0) return recommendations;

            // Проверяем, есть ли у пользователя избранные исполнители
            bool hasFavorites = artistService.GetUserFavorites(userId, "").Count > 0;

            if (hasFavorites)
            {
                recommendations["На основе ваших вкусов"] = GetArtistRecommendations(userId, 10);
                recommendations["Похожие по жанрам"] = GetGenreBasedRecommendations(userId, 10);
                recommendations["Популярные у друзей"] = GetFriendsFavoriteRecommendations(userId, 10);
            }
            else
            {
                recommendations["Популярные исполнители"] = GetPopularArtistsForNewUser(20);
            }

            recommendations["Сейчас популярно"] = GetTrendingArtists(30, 10);

            return recommendations;
        }
    }
}