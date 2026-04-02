using MySql.Data.MySqlClient;
using System;

namespace StatisticsLOL
{
    internal class DB
    {
        // Строка подключения. Убедитесь, что пароль верный.
        private const string ConnectionString = "server=localhost;port=3306;username=root;password=password;database=test_connection_to_lol";

        // Статический метод возвращает новое подключение
        public static MySqlConnection GetConnection()
        {
            return new MySqlConnection(ConnectionString);
        }
    }
}