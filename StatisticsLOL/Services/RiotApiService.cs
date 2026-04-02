using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using StatisticsLOL.Models;

namespace StatisticsLOL.Services
{
    internal class RiotApiService
    {
        private const string ApiKey = "RGAPI-f957be4f-07db-43af-a4f2-fe181efae340"; 
        private static readonly HttpClient client = new HttpClient();

        // Получение PUUID игрока
        public async Task<string> GetPlayerPuuidAsync(string name, string tag)
        {
            string url = $"https://europe.api.riotgames.com/riot/account/v1/accounts/by-riot-id/{name}/{tag}?api_key={ApiKey}";

            try
            {
                var response = await client.GetAsync(url);
                if (!response.IsSuccessStatusCode) return null;

                var body = await response.Content.ReadAsStringAsync();
                var data = JObject.Parse(body);
                return data["puuid"]?.ToString();
            }
            catch
            {
                return null;
            }
        }

        // Получение списка ID матчей
        public async Task<List<string>> GetMatchIdsAsync(string puuid, int count)
        {
            string url = $"https://europe.api.riotgames.com/lol/match/v5/matches/by-puuid/{puuid}/ids?start=0&count={count}&api_key={ApiKey}";
            var list = new List<string>();

            try
            {
                var response = await client.GetAsync(url);
                if (!response.IsSuccessStatusCode) return list;

                var body = await response.Content.ReadAsStringAsync();
                var matches = JArray.Parse(body);
                foreach (var item in matches) list.Add(item.ToString());
                return list;
            }
            catch
            {
                return list;
            }
        }

        // Получение детальной информации о матче
        public async Task<MatchInfo> GetMatchDetailsAsync(string matchId, string puuid)
        {
            string url = $"https://europe.api.riotgames.com/lol/match/v5/matches/{matchId}?api_key={ApiKey}";

            try
            {
                var response = await client.GetAsync(url);
                if (!response.IsSuccessStatusCode) return null;

                var body = await response.Content.ReadAsStringAsync();
                var data = JObject.Parse(body);

                var info = new MatchInfo { MatchId = matchId, PlayerPuuid = puuid };

                // Длительность
                info.GameDurationSec = (long)data["info"]["gameDuration"];

                // Тип игры (QueueId)
                int queueId = (int)data["info"]["queueId"];
                if (queueId == 420 || queueId == 440) info.GameType = "Ranked";
                else if (queueId == 450) info.GameType = "ARAM";
                else info.GameType = "Normal";

                // Поиск статистики игрока
                foreach (JObject p in data["info"]["participants"])
                {
                    if (p["puuid"]?.ToString() == puuid)
                    {
                        info.Kills = (int)p["kills"];
                        info.Deaths = (int)p["deaths"];
                        info.Assists = (int)p["assists"];
                        info.IsVictory = (bool)p["win"];
                        info.ChampionName = p["championName"]?.ToString();
                        return info;
                    }
                }
                return null;
            }
            catch
            {
                return null;
            }
        }
    }
}