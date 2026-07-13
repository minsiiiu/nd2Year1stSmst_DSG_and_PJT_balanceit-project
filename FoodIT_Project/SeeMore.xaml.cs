using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Configuration;

namespace FoodIT_Project
{
    public partial class SeeMore : Window
    {
        private string userId;
        private double totalCalories;
        private int dailyCal;
        private List<string> eatenFoods;
        public SeeMore(string userId, double totalCalories, int dailyCal, List<string> eatenFoods)
        {
            InitializeComponent();
            this.userId = userId;
            this.totalCalories = totalCalories;
            this.dailyCal = dailyCal;
            this.eatenFoods = eatenFoods;

            LoadInfo();
        }

        private async void LoadInfo()
        {
            double 부족한칼로리 = dailyCal - totalCalories;
            if (부족한칼로리 < 0) 부족한칼로리 = 0;

            // 위쪽 칸: 총 섭취한 칼로리 + 음식 리스트
            StringBuilder sbTop = new StringBuilder();
            sbTop.AppendLine($"총 섭취한 칼로리: {totalCalories:F1} kcal");
            sbTop.AppendLine();
            sbTop.AppendLine("먹은 음식 리스트:");

            if (eatenFoods.Count == 0)
            {
                sbTop.AppendLine("- (아직 없음)");
            }
            else
            {
                foreach (var food in eatenFoods)
                {
                    sbTop.AppendLine($"- {food}");
                }
            }
            txtTop.Text = sbTop.ToString();

            // 아래쪽 칸: 부족한 칼로리만
            txtBottom.Text = $"부족한 칼로리: {부족한칼로리:F1} kcal";
            await LoadFoodListFromFirebase();
        }
        private async System.Threading.Tasks.Task LoadFoodListFromFirebase()
        {
            string todayKey = DateTime.Now.ToString("yyyy-MM-dd");
            // 하드코딩 대신 App.config(appSettings)에서 읽어옴 (시크릿 값 노출 방지)
            var client = new FireSharp.FirebaseClient(new FireSharp.Config.FirebaseConfig
            {
                AuthSecret = ConfigurationManager.AppSettings["FirebaseUserAuthSecret"],
                BasePath = ConfigurationManager.AppSettings["FirebaseUserDbUrl"]
            });

            // 참고: 원본 코드는 AuthSecret과 별개로 쿼리스트링에 다른 auth 값을 또 붙이고 있었음(중복/버그로 보임).
            // 동작을 그대로 보존하기 위해 별도 키(FirebaseSeeMoreAuthSecret)로 분리해둠 — 실제로 필요한지 한 번 검토해봐.
            string path = $"users/{userId}/NutritionRecords/{todayKey}/Foods.json?auth={ConfigurationManager.AppSettings["FirebaseSeeMoreAuthSecret"]}";
            FireSharp.Response.FirebaseResponse response = await client.GetAsync(path);
            if (response.Body != "null")
            {
                var dict = JsonConvert.DeserializeObject<Dictionary<string, string>>(response.Body);
                eatenFoods = dict.Values.ToList(); // 🔥 저장된 리스트로 대체
            }
        }
        private void btnMainWindow_Click(object sender, RoutedEventArgs e)
        {

        }
    }
}
