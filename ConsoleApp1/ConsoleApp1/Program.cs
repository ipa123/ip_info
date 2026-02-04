using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using Newtonsoft.Json;

class IpData
{
    public string ip;
    public string country;
    public string city;
}
class Program
{
    static void Main(string[] args)
    {
        // 1) читаем IP из файла в память
        string filePath = args.Length > 0
            ? args[0]
            : Path.Combine(AppContext.BaseDirectory, "ips.txt");

        if (!File.Exists(filePath))
        {
            Console.WriteLine("Файл не найден: " + filePath);
            Console.WriteLine("Положи ips.txt сюда: " + AppContext.BaseDirectory);
            return;
        }

        string[] lines = File.ReadAllLines(filePath);
        var ips = new List<string>();

        for (int i = 0; i < lines.Length; i++)
        {
            string ip = lines[i].Trim();
            if (ip != "")
                ips.Add(ip);
        }

        Console.WriteLine("IP в файле: " + ips.Count);

        var client = new HttpClient();
        var dataList = new List<IpData>();

        //для каждого IP ходим в https://ipinfo.io/<ip>/json и получаем IpData
        for (int i = 0; i < ips.Count; i++)
        {
            IpData data = GetIpData(client, ips[i]);
            if (data != null)
                dataList.Add(data);
        }

        if (dataList.Count == 0)
        {
            Console.WriteLine("Не удалось получить данные (проверь интернет / доступ к ipinfo).");
            return;
        }

        //считаем страны и количество IP на каждую страну
        var countryCount = new Dictionary<string, int>();

        for (int i = 0; i < dataList.Count; i++)
        {
            string c = dataList[i].country;
            if (string.IsNullOrWhiteSpace(c)) c = "??";
            c = c.ToUpper();

            if (countryCount.ContainsKey(c))
                countryCount[c]++;
            else
                countryCount[c] = 1;
        }

        Console.WriteLine("\nСтраны (код - количество):");
        foreach (var pair in countryCount)
            Console.WriteLine(pair.Key + " - " + pair.Value);

        //находим страну с максимумом и выводим города
        string topCountry = null;
        int max = -1;

        foreach (var pair in countryCount)
        {
            if (pair.Value > max)
            {
                max = pair.Value;
                topCountry = pair.Key;
            }
        }

        var cities = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < dataList.Count; i++)
        {
            string c = dataList[i].country;
            if (string.IsNullOrWhiteSpace(c)) c = "??";
            c = c.ToUpper();

            if (c != topCountry) continue;

            string city = dataList[i].city;
            if (string.IsNullOrWhiteSpace(city)) city = "(unknown)";

            cities.Add(city.Trim());
        }

        Console.WriteLine("\nСтрана с максимумом IP: " + topCountry);
        Console.WriteLine(topCountry + ": " + string.Join(", ", cities));
    }

    static IpData GetIpData(HttpClient client, string ip)
    {
        try
        {
            string url = "https://ipinfo.io/" + ip + "/json";
            string json = client.GetStringAsync(url).Result;

            IpData data = JsonConvert.DeserializeObject<IpData>(json);
            return data;
        }
        catch
        {
            Console.WriteLine("Ошибка запроса для IP: " + ip);
            return null;
        }
    }
}
