using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Text;


namespace StatisticsLOL.Migration
{
    internal class DatabaseInitializer
    {
        private const string MasterConnectionString = "server=localhost;port=3306;username=root;password=password;";

        // Строка подключения к вашей БД (для создания таблиц)
        private const string DbConnectionString = "server=localhost;port=3306;username=root;password=password;database=statisticslol;";

        public static void Initialize()
        {
            try
            {
                // 1. Проверяем и создаем саму Базу Данных
                CreateDatabaseIfNotExists();

                // 2. Проверяем и создаем таблицы
                CreateTablesIfNotExist();
            }
            catch (Exception ex)
            {
                // Если ошибка — выводим сообщение и закрываем приложение
                MessageBox.Show($"Ошибка инициализации базы данных:\n{ex.Message}\n\nПроверьте строку подключения и пароль.", "Ошибка БД", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Environment.Exit(1);
            }
        }

        private static void CreateDatabaseIfNotExists()
        {
            using (var conn = new MySqlConnection(MasterConnectionString))
            {
                conn.Open();
                string sql = "CREATE DATABASE IF NOT EXISTS statisticslol CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;";
                using (var cmd = new MySqlCommand(sql, conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static void CreateTablesIfNotExist()
        {
            using (var conn = new MySqlConnection(DbConnectionString))
            {
                conn.Open();

                // Таблица игроков
                string createPlayers = @"
                    CREATE TABLE IF NOT EXISTS players (
                        puu_id VARCHAR(100) NOT NULL PRIMARY KEY,
                        game_name VARCHAR(50),
                        tagline VARCHAR(50),
                        region VARCHAR(50)
                    );";

                // Таблица матчей (включая champion_name)
                string createGames = @"
                    CREATE TABLE IF NOT EXISTS games (
                        match_id VARCHAR(50) NOT NULL PRIMARY KEY,
                        game_duration INT,
                        player_id VARCHAR(100),
                        game_type VARCHAR(50),
                        is_victory TINYINT(1),
                        champion_name VARCHAR(50)
                    );";

                // Таблица статистики
                string createStats = @"
                    CREATE TABLE IF NOT EXISTS player_match_stats (
                        match_id VARCHAR(50) NOT NULL,
                        player_id VARCHAR(100) NOT NULL,
                        kills INT DEFAULT 0,
                        assists INT DEFAULT 0,
                        deaths INT DEFAULT 0,
                        game_type VARCHAR(50),
                        PRIMARY KEY (match_id, player_id)
                    );";

                using (var cmd = new MySqlCommand(createPlayers, conn)) cmd.ExecuteNonQuery();
                using (var cmd = new MySqlCommand(createGames, conn)) cmd.ExecuteNonQuery();
                using (var cmd = new MySqlCommand(createStats, conn)) cmd.ExecuteNonQuery();
            }
        }
    }
}

