using MySql.Data.MySqlClient;
using StatisticsLOL.Models;
using StatisticsLOL.Repositories;
using StatisticsLOL.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace StatisticsLOL
{
    public partial class Form1 : Form
    {
        private readonly RiotApiService _apiService = new RiotApiService();
        private readonly DatabaseRepository _dbRepository = new DatabaseRepository();

        public Form1()
        {
            InitializeComponent();

            // Подписка на события UI
            this.listBoxMatches.SelectedIndexChanged += ListBoxMatches_SelectedIndexChanged;

            // Подписка на пересчет KDA
            this.label8.TextChanged += Labels_TextChanged;
            this.label9.TextChanged += Labels_TextChanged;
            this.label10.TextChanged += Labels_TextChanged;
            this.label21.TextChanged += Labels_TextChanged;
            this.label22.TextChanged += Labels_TextChanged;
            this.label23.TextChanged += Labels_TextChanged;
            this.label27.TextChanged += Labels_TextChanged;
            this.label28.TextChanged += Labels_TextChanged;
            this.label29.TextChanged += Labels_TextChanged;
            this.label47.TextChanged += Labels_TextChanged;
            this.label48.TextChanged += Labels_TextChanged;
            this.label49.TextChanged += Labels_TextChanged;

            UpdateLabel38();
        }

        private async void btnSearch_Click(object sender, EventArgs e)
        {
            // --- Скрываем детальную информацию при новом поиске ---
            // Проверяем, существуют ли лейблы (на случай, если вы забыли их создать в дизайнере)
            if (label57 != null) label57.Visible = false;
            if (label58 != null) label58.Visible = false;
            // -------------------------------------------------------

            string name = txtNickname.Text.Trim();
            string tag = txtTagline.Text.Trim();

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(tag))
            {
                MessageBox.Show("Введите имя и тег.");
                return;
            }

            btnSearch.Enabled = false;
            listBoxMatches.Items.Clear();
            listBoxMatches.Items.Add("1. Проверка API ключа и поиска игрока...");

            try
            {
                // --- ЭТАП 1: API ---
                string puuid = await _apiService.GetPlayerPuuidAsync(name, tag);

                if (string.IsNullOrEmpty(puuid))
                {
                    MessageBox.Show("ОШИБКА: Игрок не найден в API.\n\nВозможные причины:\n1. Неверный никнейм.\n2. Истек API ключ.", "Этап 1: API");
                    btnSearch.Enabled = true;
                    return;
                }
                listBoxMatches.Items.Add($"   -> PUUID получен: {puuid.Substring(0, 15)}...");

                // --- ЭТАП 2: Скачивание матчей ---
                listBoxMatches.Items.Add("2. Загрузка списка матчей с сервера...");
                var matchIds = await _apiService.GetMatchIdsAsync(puuid, 10);
                listBoxMatches.Items.Add($"   -> Найдено ID матчей: {matchIds.Count}");

                if (matchIds.Count == 0)
                {
                    MessageBox.Show("API не вернул матчей.", "Этап 2: API");
                }

                // --- ЭТАП 3: Сохранение в БД ---
                listBoxMatches.Items.Add("3. Сохранение данных в базу...");
                int savedCount = 0;
                foreach (var matchId in matchIds)
                {
                    var matchInfo = await _apiService.GetMatchDetailsAsync(matchId, puuid);
                    if (matchInfo != null)
                    {
                        try
                        {
                            _dbRepository.SaveMatch(matchInfo);
                            savedCount++;
                        }
                        catch (Exception dbEx)
                        {
                            MessageBox.Show($"ОШИБКА ЗАПИСИ В БД:\n{dbEx.Message}", "Этап 3: БД");
                            return;
                        }
                    }
                }
                listBoxMatches.Items.Add($"   -> Успешно сохранено: {savedCount} матчей");

                // --- ЭТАП 4: Диагностика ---
                listBoxMatches.Items.Add("4. Проверка записи в базе данных...");
                int dbCount = CheckDatabaseCount(puuid);
                listBoxMatches.Items.Add($"   -> Реально записей в таблице 'games': {dbCount}");

                if (dbCount == 0 && savedCount > 0)
                {
                    MessageBox.Show("Данные не сохранились! Проверьте типы колонок в БД (INT vs VARCHAR).", "Диагностика");
                }

                // --- ЭТАП 5: Вывод на экран ---
                listBoxMatches.Items.Add("5. Обновление интерфейса...");
                RefreshStatsFromDB(puuid);
                RefreshMatchList(puuid);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Критическая ошибка: {ex.Message}");
            }
            finally
            {
                btnSearch.Enabled = true;
            }
        }

        private int CheckDatabaseCount(string puuid)
        {
            try
            {
                using (var conn = DB.GetConnection())
                {
                    conn.Open();
                    string query = "SELECT COUNT(*) FROM games WHERE player_id = @pid";
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@pid", puuid);
                        return Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
            catch
            {
                return -1;
            }
        }

        private void RefreshStatsFromDB(string puuid)
        {
            var stats = _dbRepository.GetPlayerFullStats(puuid);

            // --- Сброс значений ---
            // ALL
            label3.Text = "0"; label4.Text = "0%"; label12.Text = "00:00";
            label10.Text = "0"; label9.Text = "0"; label8.Text = "0";
            label3.Visible = true; label4.Visible = true; label12.Visible = true;
            label10.Visible = true; label9.Visible = true; label8.Visible = true;

            // Ranked
            label14.Text = "0"; label13.Text = "0%"; label33.Text = "00:00";
            label23.Text = "0"; label22.Text = "0"; label21.Text = "0";
            label14.Visible = true; label13.Visible = true; label33.Visible = true;
            label23.Visible = true; label22.Visible = true; label21.Visible = true;

            // Normal
            label18.Text = "0"; label17.Text = "0%"; label35.Text = "00:00";
            label29.Text = "0"; label28.Text = "0"; label27.Text = "0";
            label18.Visible = true; label17.Visible = true; label35.Visible = true;
            label29.Visible = true; label28.Visible = true; label27.Visible = true;

            // ARAM
            label54.Text = "0"; label53.Text = "0%"; label39.Text = "00:00";
            label49.Text = "0"; label48.Text = "0"; label47.Text = "0";
            label54.Visible = true; label53.Visible = true; label39.Visible = true;
            label49.Visible = true; label48.Visible = true; label47.Visible = true;

            // --- Подсчет суммы для ALL ---
            int totalGames = 0, totalWins = 0, totalK = 0, totalD = 0, totalA = 0;
            double totalTime = 0;

            foreach (var entry in stats)
            {
                string type = entry.Key;
                var data = entry.Value;

                totalGames += data.Games;
                totalWins += data.Wins;
                totalK += data.Kills;
                totalD += data.Deaths;
                totalA += data.Assists;
                totalTime += data.AvgTime * data.Games;

                string winrate = data.Games > 0 ? ((double)data.Wins / data.Games * 100).ToString("0.##") + "%" : "0%";
                string avgTimeStr = TimeSpan.FromSeconds(data.AvgTime).ToString(@"mm\:ss");

                if (type == "Ranked")
                {
                    label14.Text = data.Games.ToString();
                    label13.Text = winrate;
                    label33.Text = avgTimeStr;
                    label23.Text = data.Kills.ToString();
                    label22.Text = data.Deaths.ToString();
                    label21.Text = data.Assists.ToString();
                }
                else if (type == "Normal")
                {
                    label18.Text = data.Games.ToString();
                    label17.Text = winrate;
                    label35.Text = avgTimeStr;
                    label29.Text = data.Kills.ToString();
                    label28.Text = data.Deaths.ToString();
                    label27.Text = data.Assists.ToString();
                }
                else if (type == "ARAM")
                {
                    label54.Text = data.Games.ToString();
                    label53.Text = winrate;
                    label39.Text = avgTimeStr;
                    label49.Text = data.Kills.ToString();
                    label48.Text = data.Deaths.ToString();
                    label47.Text = data.Assists.ToString();
                }
            }

            if (totalGames > 0)
            {
                string totalWr = ((double)totalWins / totalGames * 100).ToString("0.##") + "%";
                string totalAvgTimeStr = TimeSpan.FromSeconds(totalTime / totalGames).ToString(@"mm\:ss");

                label3.Text = totalGames.ToString();
                label4.Text = totalWr;
                label12.Text = totalAvgTimeStr;
                label10.Text = totalK.ToString();
                label9.Text = totalD.ToString();
                label8.Text = totalA.ToString();
            }

            UpdateLabel38();
        }

        private void RefreshMatchList(string puuid)
        {
            var matches = _dbRepository.GetRecentMatches(puuid, 10);
            listBoxMatches.Items.Clear();
            foreach (var m in matches)
            {
                listBoxMatches.Items.Add(new MatchItem { MatchId = m.MatchId, DisplayText = m.DisplayText });
            }
            if (matches.Count == 0) listBoxMatches.Items.Add("Нет сохраненных матчей");
        }

        private void ListBoxMatches_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listBoxMatches.SelectedItem is MatchItem selected)
            {
                var details = _dbRepository.GetMatchDetails(selected.MatchId);

                if (details != null)
                {
                    // 1. Заполняем основные данные
                    SetLabelTextByName("label10", details.Kills.ToString());
                    SetLabelTextByName("label9", details.Deaths.ToString());
                    SetLabelTextByName("label8", details.Assists.ToString());

                    string time = TimeSpan.FromSeconds(details.GameDurationSec).ToString(@"mm\:ss");
                    SetLabelTextByName("label12", time);
                    SetLabelTextByName("label4", details.IsVictory ? "Победа" : "Поражение");
                    SetLabelTextByName("label3", details.GameType);

                    // 2. Label 57 (Имя чемпиона)
                    if (label57 != null)
                    {
                        label57.Text = string.IsNullOrEmpty(details.ChampionName) ? "N/A" : details.ChampionName;
                        label57.Visible = true;
                    }

                    // 3. Label 58 (Подпись "Персонаж")
                    // Мы НЕ меняем Text, только делаем видимым
                    if (label58 != null) label58.Visible = true;
                }
            }
        }
        

        private void UpdateLabel38()
        {
            ComputeAndSetLabelByName("label38", this.label10.Text, this.label8.Text, this.label9.Text);
            ComputeAndSetLabelByName("label41", this.label23.Text, this.label21.Text, this.label22.Text);
            ComputeAndSetLabelByName("label43", this.label29.Text, this.label27.Text, this.label28.Text);
            ComputeAndSetLabelByName("label45", this.label49.Text, this.label47.Text, this.label48.Text);
        }

        private void Labels_TextChanged(object sender, EventArgs e) => UpdateLabel38();

        private void SetLabelTextByName(string name, string text)
        {
            if (string.IsNullOrEmpty(name)) return;
            try
            {
                var ctrl = this.Controls.Find(name, true);
                if (ctrl.Length > 0 && ctrl[0] is Label lbl) { lbl.Text = text; lbl.Visible = true; return; }
                var field = this.GetType().GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                if (field?.GetValue(this) is Label l) { l.Text = text; l.Visible = true; }
            }
            catch { }
        }

        private void ComputeAndSetLabelByName(string targetName, string a, string b, string c)
        {
            if (string.IsNullOrEmpty(targetName)) return;
            Label target = null;
            try
            {
                var ctrl = this.Controls.Find(targetName, true);
                if (ctrl.Length > 0 && ctrl[0] is Label lbl) target = lbl;
            }
            catch { }

            if (target == null) return;

            double v1 = ParseNumber(a);
            double v2 = ParseNumber(b);
            double v3 = ParseNumber(c);

            if (double.IsNaN(v1) || double.IsNaN(v2) || double.IsNaN(v3))
            {
                target.Text = "-";
                return;
            }

            if (v3 == 0)
            {
                target.Text = "Perfect";
                target.Visible = true;
            }
            else
            {
                target.Text = ((v1 + v2) / v3).ToString("0.##", CultureInfo.InvariantCulture);
                target.Visible = true;
            }
        }

        private double ParseNumber(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return double.NaN;
            var m = Regex.Match(s, "-?\\d+(\\.\\d+)?");
            if (!m.Success) return double.NaN;
            if (double.TryParse(m.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out double val)) return val;
            if (double.TryParse(m.Value, out val)) return val;
            return double.NaN;
        }
    }

    public class MatchItem
    {
        public string MatchId { get; set; }
        public string DisplayText { get; set; }
        public override string ToString() => DisplayText;
    }
}