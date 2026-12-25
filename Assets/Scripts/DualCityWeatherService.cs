using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace DualCity
{
    [Serializable]
    public struct CityWeather
    {
        public string cityCode;
        public float temperatureC;
        public int weatherCode;
        public bool isDay;
        public bool valid;

        public bool IsRaining => weatherCode >= 51 && weatherCode <= 99;
        public bool IsCloudy => weatherCode >= 2 && weatherCode <= 48;

        public string SummaryTag
        {
            get
            {
                if (!valid) return "--";
                string icon = IsRaining ? "Rain" : (IsCloudy ? "Cloud" : (isDay ? "Sun" : "Moon"));
                return $"{Mathf.RoundToInt(temperatureC)}C {icon}";
            }
        }
    }

    public class DualCityWeatherService : MonoBehaviour
    {
        private const string HangzhouUrl =
            "https://api.open-meteo.com/v1/forecast?latitude=30.2741&longitude=120.1551&current=temperature_2m,weather_code,is_day&timezone=Asia%2FShanghai";

        private const string SingaporeUrl =
            "https://api.open-meteo.com/v1/forecast?latitude=1.3521&longitude=103.8198&current=temperature_2m,weather_code,is_day&timezone=Asia%2FSingapore";

        [Serializable]
        private class OpenMeteoResponse
        {
            public OpenMeteoCurrent current;
        }

        [Serializable]
        private class OpenMeteoCurrent
        {
            public float temperature_2m;
            public int weather_code;
            public int is_day;
        }

        public event Action<CityWeather, CityWeather> OnWeatherUpdated;

        public CityWeather Hangzhou { get; private set; }
        public CityWeather Singapore { get; private set; }

        private void Start()
        {
            StartCoroutine(FetchLoop());
        }

        private IEnumerator FetchLoop()
        {
            while (true)
            {
                yield return FetchCity("HZ", HangzhouUrl, w => Hangzhou = w);
                yield return FetchCity("SG", SingaporeUrl, w => Singapore = w);
                OnWeatherUpdated?.Invoke(Hangzhou, Singapore);
                yield return new WaitForSeconds(600f); // Refresh every 10 minutes
            }
        }

        private IEnumerator FetchCity(string code, string url, Action<CityWeather> assign)
        {
            using (var req = UnityWebRequest.Get(url))
            {
                req.timeout = 8;
                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                {
                    try
                    {
                        var parsed = JsonUtility.FromJson<OpenMeteoResponse>(req.downloadHandler.text);
                        if (parsed != null && parsed.current != null)
                        {
                            assign(new CityWeather
                            {
                                cityCode = code,
                                temperatureC = parsed.current.temperature_2m,
                                weatherCode = parsed.current.weather_code,
                                isDay = parsed.current.is_day == 1,
                                valid = true
                            });
                            yield break;
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[DualCityWeather] Parse failed for {code}: {ex.Message}");
                    }
                }
            }
        }
    }
}
