using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using StatisticsLOL.Models;

namespace StatisticsLOL.Repositories
{
    internal class DatabaseRepository
    {
        // Сохранение или обновление игрока
        public void SavePlayer(string puuid, string name, string tag)
        {
            using (var conn = DB.GetConnection())
            {
                conn.Open();
                string query = @"INSERT INTO players (puu_id, game_name, tagline, region) 
                                 VALUES (@puu, @name, @tag, 'EUW')
                                 ON DUPLICATE KEY UPDATE game_name = @name, tagline = @tag";
                using (var cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@puu", puuid);
                    cmd.Parameters.AddWithValue("@name", name);
                    cmd.Parameters.AddWithValue("@tag", tag);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // Сохранение матча и статистики
        public void SaveMatch(MatchInfo match)
        {
            using (var conn = DB.GetConnection())
            {
                conn.Open();
                // 1. Проверяем, есть ли запись в таблице games
                string checkGame = @"SELECT COUNT(*) FROM games WHERE match_id = @mid";
                bool gameExists = false;
                using (var cmd = new MySqlCommand(checkGame, conn))
                {
                    cmd.Parameters.AddWithValue("@mid", match.MatchId);
                    gameExists = Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                }

                // Если записи ещё нет — вставляем
                if (!gameExists)
                {
                    string gameQuery = @"INSERT INTO games (match_id, player_id, game_duration, game_type, is_victory, champion_name) 
                             VALUES (@mid, @pid, @dur, @type, @win, @champ)
                             ON DUPLICATE KEY UPDATE is_victory = @win, champion_name = @champ"; // И здесь обновление
                    using (var cmd = new MySqlCommand(gameQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@mid", match.MatchId);
                        cmd.Parameters.AddWithValue("@pid", match.PlayerPuuid);
                        cmd.Parameters.AddWithValue("@dur", match.GameDurationSec);
                        cmd.Parameters.AddWithValue("@type", match.GameType);
                        cmd.Parameters.AddWithValue("@win", match.IsVictory);
                        cmd.Parameters.AddWithValue("@champ", match.ChampionName ?? ""); // <--- ДОБАВЛЕНО
                        cmd.ExecuteNonQuery();
                    }
                }

                // 2. Проверяем, есть ли статистика игрока для этого матча
                string checkStats = @"SELECT COUNT(*) FROM player_match_stats WHERE match_id = @mid AND player_id = @pid";
                bool statsExists = false;
                using (var cmd = new MySqlCommand(checkStats, conn))
                {
                    cmd.Parameters.AddWithValue("@mid", match.MatchId);
                    cmd.Parameters.AddWithValue("@pid", match.PlayerPuuid);
                    statsExists = Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                }

                if (!statsExists)
                {
                    string statsQuery = @"INSERT INTO player_match_stats (player_id, match_id, kills, deaths, assists, game_type) 
                                          VALUES (@pid, @mid, @k, @d, @a, @type)";
                    using (var cmd = new MySqlCommand(statsQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@pid", match.PlayerPuuid);
                        cmd.Parameters.AddWithValue("@mid", match.MatchId);
                        cmd.Parameters.AddWithValue("@k", match.Kills);
                        cmd.Parameters.AddWithValue("@d", match.Deaths);
                        cmd.Parameters.AddWithValue("@a", match.Assists);
                        cmd.Parameters.AddWithValue("@type", match.GameType);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        // Получение детальной статистики для групп (ALL, Ranked, Normal, ARAM)
        public Dictionary<string, (int Games, int Wins, double AvgTime, int Kills, int Deaths, int Assists)> GetPlayerFullStats(string puuid)
        {
            var result = new Dictionary<string, (int, int, double, int, int, int)>();

            using (var conn = DB.GetConnection())
            {
                conn.Open();
                // Запрос группирует данные по game_type
                string query = @"
                    SELECT 
                        g.game_type,
                        COUNT(*) as Games, 
                        SUM(g.is_victory) as Wins, 
                        AVG(g.game_duration) as AvgTime,
                        SUM(s.kills) as Kills,
                        SUM(s.deaths) as Deaths,
                        SUM(s.assists) as Assists
                    FROM games g
                    JOIN player_match_stats s ON g.match_id = s.match_id
                    WHERE g.player_id = @pid
                    GROUP BY g.game_type";

                using (var cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@pid", puuid);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string type = reader["game_type"].ToString();
                            int games = Convert.ToInt32(reader["Games"]);
                            int wins = Convert.ToInt32(reader["Wins"]);
                            double avgTime = Convert.ToDouble(reader["AvgTime"]);
                            int kills = Convert.ToInt32(reader["Kills"]);
                            int deaths = Convert.ToInt32(reader["Deaths"]);
                            int assists = Convert.ToInt32(reader["Assists"]);

                            result.Add(type, (games, wins, avgTime, kills, deaths, assists));
                        }
                    }
                }
            }
            return result;
        }

        // Получение последних матчей для списка
        public List<(string MatchId, string DisplayText)> GetRecentMatches(string puuid, int count = 20)
        {
            var list = new List<(string, string)>();
            using (var conn = DB.GetConnection())
            {
                conn.Open();
                string query = @"SELECT match_id, game_duration, game_type, is_victory 
                                 FROM games WHERE player_id = @pid ORDER BY match_id DESC LIMIT @cnt";
                using (var cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@pid", puuid);
                    cmd.Parameters.AddWithValue("@cnt", count);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string mid = reader["match_id"].ToString();
                            string type = reader["game_type"].ToString();
                            bool win = Convert.ToBoolean(reader["is_victory"]);
                            long dur = Convert.ToInt64(reader["game_duration"]);

                            TimeSpan t = TimeSpan.FromSeconds(dur);
                            string timeStr = t.TotalMinutes >= 1 ? t.ToString(@"mm\:ss") : $"{dur}s";

                            string display = $"{type} | {(win ? "Победа" : "Поражение")} | {timeStr}";
                            list.Add((mid, display));
                        }
                    }
                }
            }
            return list;
        }

        // Получение данных конкретного матча для детального просмотра
        public MatchInfo GetMatchDetails(string matchId)
        {
            using (var conn = DB.GetConnection())
            {
                conn.Open();
                // Добавили g.champion_name в SELECT
                string query = @"SELECT g.game_duration, g.game_type, g.is_victory, g.champion_name, s.kills, s.deaths, s.assists 
                         FROM games g 
                         JOIN player_match_stats s ON g.match_id = s.match_id 
                         WHERE g.match_id = @mid";
                using (var cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@mid", matchId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new MatchInfo
                            {
                                MatchId = matchId,
                                GameType = reader["game_type"].ToString(),
                                GameDurationSec = Convert.ToInt64(reader["game_duration"]),
                                IsVictory = Convert.ToBoolean(reader["is_victory"]),
                                ChampionName = reader["champion_name"]?.ToString() ?? "Unknown", // <--- ДОБАВЛЕНО
                                Kills = Convert.ToInt32(reader["kills"]),
                                Deaths = Convert.ToInt32(reader["deaths"]),
                                Assists = Convert.ToInt32(reader["assists"])
                            };
                        }
                    }
                }
            }
            return null;
        }
    }
}