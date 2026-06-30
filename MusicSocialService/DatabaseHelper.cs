using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Npgsql;
using System.Configuration;
using System.Data;

namespace MusicSocialService
{
    public class DatabaseHelper
    {
        private readonly string _connectionString;

        public DatabaseHelper()
        {   
            // Укажите ваши реальные данные подключения
            _connectionString = "Host=localhost;Port=5432;Username=postgres;Password=0000;Database=music_service";
            // Замените '123' на ваш реальный пароль PostgreSQL
        }

        public bool TestConnection()
        {
            try
            {
                using (var conn = CreateConnection())
                {
                    conn.Open();
                    return true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка подключения: {ex.Message}");
                return false;
            }
        }

        public IDbConnection CreateConnection()
        {
            return new NpgsqlConnection(_connectionString);
        }

        // Метод для выполнения запроса и возврата DataTable
        public DataTable ExecuteQuery(string query, params NpgsqlParameter[] parameters)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                {
                    if (parameters != null)
                    {
                        cmd.Parameters.AddRange(parameters);
                    }

                    var dataTable = new DataTable();
                    using (var adapter = new NpgsqlDataAdapter(cmd))
                    {
                        adapter.Fill(dataTable);
                    }

                    return dataTable;
                }
            }
        }

        // Метод для выполнения команды (INSERT, UPDATE, DELETE)
        public int ExecuteNonQuery(string command, params NpgsqlParameter[] parameters)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand(command, (NpgsqlConnection)conn))
                {
                    if (parameters != null)
                    {
                        cmd.Parameters.AddRange(parameters);
                    }

                    return cmd.ExecuteNonQuery();
                }
            }
        }

        // Метод для получения одного значения
        public object ExecuteScalar(string query, params NpgsqlParameter[] parameters)
        {
            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var cmd = new NpgsqlCommand(query, (NpgsqlConnection)conn))
                {
                    if (parameters != null)
                    {
                        cmd.Parameters.AddRange(parameters);
                    }

                    return cmd.ExecuteScalar();
                }
            }
        }
    }
}
