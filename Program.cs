using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace IpAnalyzer
{
    public class IpData
    {
        [JsonProperty("ip")]
        public string Ip { get; set; }
        
        [JsonProperty("city")]
        public string City { get; set; }
        
        [JsonProperty("region")]
        public string Region { get; set; }
        
        [JsonProperty("country")]
        public string Country { get; set; }
        
        [JsonProperty("loc")]
        public string Location { get; set; }
        
        [JsonProperty("org")]
        public string Organization { get; set; }
        
        [JsonProperty("timezone")]
        public string Timezone { get; set; }
    }

    class Program
    {
        private static readonly HttpClient httpClient = new HttpClient();

        static async Task Main(string[] args)
        {
            try
            {
                // 1. Загружаем IP адреса из файла
                Console.WriteLine("Загрузка IP адресов из файла");
                string[] ipAddresses = LoadIpAddresses("IPs.txt");
                Console.WriteLine($"Загружено {ipAddresses.Length} адресов\n");

                // 2. Получаем данные для каждого IP
                Console.WriteLine("Получение данных из API...");
                List<IpData> ipDataList = new List<IpData>();
                
                foreach (var ip in ipAddresses)
                {
                    var data = await GetIpData(ip);
                    if (data != null)
                    {
                        ipDataList.Add(data);
                        Console.WriteLine($"Обработан IP: {ip} ({data.Country})");
                    }
                    
                    // Небольшая задержка, чтобы не перегружать API
                    await Task.Delay(500);
                }

                Console.WriteLine();

                // 3. Определяем количество IP адресов по странам
                var countriesCount = ipDataList
                    .GroupBy(ip => ip.Country)
                    .Select(g => new { Country = g.Key, Count = g.Count() })
                    .OrderByDescending(x => x.Count)
                    .ToList();

                Console.WriteLine("IP адреса по странам:");
                Console.WriteLine("=====================");
                foreach (var countryGroup in countriesCount)
                {
                    Console.WriteLine($"{countryGroup.Country} - {countryGroup.Count}");
                }

                Console.WriteLine();

                // 4. Находим страну с наибольшим количеством IP и выводим города
                var topCountry = countriesCount.First();
                Console.WriteLine($"Страна с наибольшим количеством IP адресов: {topCountry.Country}");
                Console.WriteLine("Города:");
                Console.WriteLine("========");

                var citiesInTopCountry = ipDataList
                    .Where(ip => ip.Country == topCountry.Country)
                    .Select(ip => ip.City)
                    .Where(city => !string.IsNullOrEmpty(city))
                    .Distinct()
                    .ToList();

                Console.WriteLine($"{topCountry.Country}: {string.Join(", ", citiesInTopCountry)}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }
        }

        // Функция для загрузки IP адресов из файла
        private static string[] LoadIpAddresses(string filePath)
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"Файл {filePath} не найден");
            }

            return File.ReadAllLines(filePath)
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Select(line => line.Trim())
                .ToArray();
        }

        // Функция для получения данных об IP адресе из API
        private static async Task<IpData> GetIpData(string ip)
        {
            try
            {
                string url = $"https://ipinfo.io/{ip}/json";
                HttpResponseMessage response = await httpClient.GetAsync(url);
                
                if (response.IsSuccessStatusCode)
                {
                    string jsonContent = await response.Content.ReadAsStringAsync();
                    IpData ipData = JsonConvert.DeserializeObject<IpData>(jsonContent);
                    return ipData;
                }
                else
                {
                    Console.WriteLine($"Ошибка при получении данных для IP {ip}: {response.StatusCode}");
                    return null;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при обработке IP {ip}: {ex.Message}");
                return null;
            }
        }
    }
}
