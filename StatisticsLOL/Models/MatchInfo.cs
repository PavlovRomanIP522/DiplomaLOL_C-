namespace StatisticsLOL.Models
{
    // Класс для хранения данных о матче
    public class MatchInfo
    {
        public string MatchId { get; set; }
        public string PlayerPuuid { get; set; }
        public long GameDurationSec { get; set; }
        public string GameType { get; set; } // Ranked, Normal, ARAM
        public bool IsVictory { get; set; }

        // Статистика игрока
        public int Kills { get; set; }
        public int Deaths { get; set; }
        public int Assists { get; set; }
        public string ChampionName { get; set; }
    }
}