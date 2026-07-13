using System.Net.Http;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Configuration;
using Newtonsoft.Json;

namespace FoodIT_Project
{
    public class FirebaseAuthService
    {
        // 하드코딩 대신 App.config(appSettings)에서 읽어옴 (시크릿 값 노출 방지)
        private readonly string baseUrl = ConfigurationManager.AppSettings["FirebaseUserDbUrl"];
        private readonly string authParam = "?auth=" + ConfigurationManager.AppSettings["FirebaseUserAuthSecret"];

        private HttpClient client = new HttpClient();

        // 로그인 ID를 키로 직접 조회하는 방식으로 변경
        public async Task<User> FindUserByIdAsync(string inputId)
        {
            var url = $"{baseUrl}users/{inputId}.json{authParam}";
            var response = await client.GetAsync(url);

            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrEmpty(json) || json == "null")
                return null;

            // users/{inputId}.json 경로에서 바로 User 객체 파싱
            var user = JsonConvert.DeserializeObject<User>(json);
            return user;
        }
    }
}
