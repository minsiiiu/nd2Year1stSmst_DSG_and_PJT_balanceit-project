using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Diagnostics;          // Debug.WriteLine 사용
using FireSharp.Config;
using FireSharp.Interfaces;
using FireSharp.Response;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Configuration;
using LiveCharts;
using LiveCharts.Wpf;

namespace FoodIT_Project
{
    public partial class MainWindow : Window
    {
        // ── 1. Firebase “사용자 전용” 클라이언트 설정 ────────────────────────
        // 하드코딩 대신 App.config(appSettings)에서 읽어옴 (시크릿 값 노출 방지)
        private IFirebaseClient userClient;
        private readonly string userAuthParam = "?auth=" + ConfigurationManager.AppSettings["FirebaseUserAuthSecret"];
        private readonly string userBasePath = ConfigurationManager.AppSettings["FirebaseUserDbUrl"];

        // ── 2. Firebase “음식 전용” 클라이언트 설정 ────────────────────────
        private IFirebaseClient foodClient;
        private readonly string foodAuthParam = "?auth=" + ConfigurationManager.AppSettings["FirebaseFoodAuthSecret"];
        private readonly string foodBasePath = ConfigurationManager.AppSettings["FirebaseFoodDbUrl"];

        // ── 3. 로그인한 사용자 정보 ─────────────────────────────────────────
        private string userId;
        private int DailyCal = 0;
        private string Goal = "";

        // ── 4. 이번 세션 누적 섭취량 ────────────────────────────────────────
        private double totalCalories = 0;
        private double totalCarb = 0;
        private double totalProtein = 0;
        private double totalFat = 0;

        private List<string> eatenFoods = new List<string>();
        public MainWindow(string userId)
        {
            InitializeComponent();
            this.userId = userId;

            // 5-1. 사용자 전용 FirebaseClient 초기화
            IFirebaseConfig userConfig = new FirebaseConfig
            {
                AuthSecret = ConfigurationManager.AppSettings["FirebaseUserAuthSecret"],
                BasePath = userBasePath
            };
            userClient = new FireSharp.FirebaseClient(userConfig);

            // 5-2. 음식 전용 FirebaseClient 초기화 (새 토큰 적용)
            IFirebaseConfig foodConfig = new FirebaseConfig
            {
                AuthSecret = ConfigurationManager.AppSettings["FirebaseFoodAuthSecret"],
                BasePath = foodBasePath
            };
            foodClient = new FireSharp.FirebaseClient(foodConfig);

            // 5-3. 사용자 정보 비동기 로드 (users/{userId}.json 방식)
            _ = LoadUserInfoAsync(this.userId);

            // ── placeholder 초기 설정 (XAML에서 이미 텍스트와 색 지정) ─────────────
            txtInputFood.Foreground = System.Windows.Media.Brushes.Gray;
            txtCount.Foreground = System.Windows.Media.Brushes.Gray;
        }

        // ── 6. 사용자 정보 비동기 로드 ─────────────────────────────────────────
        private async System.Threading.Tasks.Task LoadUserInfoAsync(string userId)
        {
            try
            {
                Debug.WriteLine($"[LoadUserInfoAsync] 호출된 userId: {userId}");

                FirebaseResponse response = await userClient.GetAsync($"users/{userId}.json{userAuthParam}");
                Debug.WriteLine($"[LoadUserInfoAsync] Firebase 응답 Body: {response.Body}");

                if (response.Body == "null")
                {
                    MessageBox.Show(
                        "사용자 정보를 불러올 수 없습니다.\nDB에 해당 사용자가 없습니다.",
                        "오류", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                User userData = JsonConvert.DeserializeObject<User>(response.Body);
                DailyCal = (int)userData.DailyCal;
                Goal = userData.Goal;
                Debug.WriteLine($"[LoadUserInfoAsync] DailyCal: {DailyCal}, Goal: {Goal}");

                // 초기 누적량을 0으로 설정
                totalCalories = 0;
                totalCarb = 0;
                totalProtein = 0;
                totalFat = 0;

                // 6-1. 지난 일주일치 차트 로드
                await LoadWeeklyChartAsync();

                // 6-2. 오늘 날짜분 섭취량을 DB에서 불러와 바로 UI에 표시
                await LoadTodayNutritionAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"사용자 정보 로드 중 오류: {ex.Message}",
                    "예외", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── 6-1. 일주일치 섭취량 차트 로드 ───────────────────────────────────
        private async System.Threading.Tasks.Task LoadWeeklyChartAsync()
        {
            try
            {
                // 날짜별 영양 기록 전체 가져오기
                FirebaseResponse recordResponse = await userClient.GetAsync($"users/{userId}/NutritionRecords.json{userAuthParam}");
                if (recordResponse.Body == "null")
                {
                    // 기록이 없으면 빈 차트
                    myChart.Series = new SeriesCollection
                    {
                        new ColumnSeries { Title = "칼로리", Values = new ChartValues<double> { } }
                    };
                    myChart.AxisX.Clear();
                    myChart.AxisX.Add(new Axis { Labels = new string[0] });
                    return;
                }

                var allRecords = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, object>>>(recordResponse.Body);
                // 키: 날짜(yyyy-MM-dd), 값: { "Calories": double, "Carb": double, "Protein": double, "Fat": double }

                // 오늘 기준으로 지난 7일 날짜 문자열 생성 (오늘이 맨 앞)
                var last7Days = Enumerable.Range(0, 7)
                    .Select(offset => DateTime.Now.AddDays(-offset).ToString("yyyy-MM-dd"))
                    .ToList();

                var values = new ChartValues<double>();
                var labels = new List<string>();

                foreach (var day in last7Days)
                {
                    // 라벨은 "MM-dd"
                    labels.Add(day.Substring(5));
                    if (allRecords.TryGetValue(day, out var dayData) && dayData.ContainsKey("Calories"))
                    {
                        double cal = Convert.ToDouble(dayData["Calories"]);
                        values.Add(cal);
                    }
                    else
                    {
                        values.Add(0);
                    }
                }

                // 차트에 값 할당
                myChart.Series = new SeriesCollection
                {
                    new ColumnSeries
                    {
                        Title = "칼로리",
                        Values = values
                    }
                };

                myChart.AxisX.Clear();
                myChart.AxisX.Add(new Axis
                {
                    Title = "날짜",
                    Labels = labels
                });

                myChart.AxisY.Clear();
                myChart.AxisY.Add(new Axis
                {
                    Title = "칼로리 (kcal)"
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"차트 로드 중 오류: {ex.Message}", "예외", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── 6-2. 오늘 날짜 NutritionRecords 로드 & UI 업데이트 ───────────────────
        private async System.Threading.Tasks.Task LoadTodayNutritionAsync()
        {
            try
            {
                string todayKey = DateTime.Now.ToString("yyyy-MM-dd");
                FirebaseResponse todayResponse = await userClient.GetAsync($"users/{userId}/NutritionRecords/{todayKey}.json{userAuthParam}");

                if (todayResponse.Body == "null")
                {
                    // 오늘 기록이 없으면, UI는 그대로(0%)로 두고 리턴
                    tbResult2.Text = $"0.0%";
                    tbTan.Text = "0.0%";
                    tbProtein.Text = "0.0%";
                    tbG.Text = "0.0%";
                    return;
                }

                // 오늘 기록이 있으면 JSON → Dictionary로 변환
                var todayData = JsonConvert.DeserializeObject<Dictionary<string, object>>(todayResponse.Body);

                // 해당 키가 존재하면 값 추출
                double calories = todayData.ContainsKey("Calories") ? Convert.ToDouble(todayData["Calories"]) : 0;
                double carbs = todayData.ContainsKey("Carb") ? Convert.ToDouble(todayData["Carb"]) : 0;
                double protein = todayData.ContainsKey("Protein") ? Convert.ToDouble(todayData["Protein"]) : 0;
                double fat = todayData.ContainsKey("Fat") ? Convert.ToDouble(todayData["Fat"]) : 0;

                // total 변수에 미리 채워 두면, 이후 누적 계산할 때 동일한 기준이 됨
                totalCalories = calories;
                totalCarb = carbs;
                totalProtein = protein;
                totalFat = fat;

                // 6-2-1. 칼로리 퍼센트 계산 & UI
                double percentCalories = (DailyCal > 0) ? (calories / DailyCal) * 100 : 0;
                tbResult2.Text = $"{percentCalories:F1}%";

                // 6-2-2. 탄·단·지 비율 기준(Goal)에 따른 퍼센트
                double goalCarbRatio = 0, goalProteinRatio = 0, goalFatRatio = 0;
                switch (Goal)
                {
                    case "다이어트":
                        goalCarbRatio = 0.40;
                        goalProteinRatio = 0.40;
                        goalFatRatio = 0.20;
                        break;
                    case "유지":
                        goalCarbRatio = 0.50;
                        goalProteinRatio = 0.30;
                        goalFatRatio = 0.20;
                        break;
                    case "벌크업":
                        goalCarbRatio = 0.55;
                        goalProteinRatio = 0.275;
                        goalFatRatio = 0.175;
                        break;
                    default:
                        goalCarbRatio = 0.50;
                        goalProteinRatio = 0.30;
                        goalFatRatio = 0.20;
                        break;
                }

                // 칼로리 기준으로 환산할 때(각 영양소가 얼마만큼의 칼로리 비중을 차지하는지에 따라 달라질 수도 있지만,
                // 기존 로직처럼 “DailyCal * goalRatio”로 분모를 정하고 직접 무게 단위로 계산)
                tbTan.Text = goalCarbRatio > 0 ? $"{(carbs / (DailyCal * goalCarbRatio) * 100):F1}%" : "0.0%";
                tbProtein.Text = goalProteinRatio > 0 ? $"{(protein / (DailyCal * goalProteinRatio) * 100):F1}%" : "0.0%";
                tbG.Text = goalFatRatio > 0 ? $"{(fat / (DailyCal * goalFatRatio) * 100):F1}%" : "0.0%";

                // 6-2-3. 도넛형 그래프 즉시 업데이트 (이미 추가해 두셨다면)
                // CalorieGauge.Value = percentCalories;
                // CalorieGauge.Sections[0].ToValue = percentCalories;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"오늘 영양 기록 로드 중 오류: {ex.Message}", "예외", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── 7. “결과 확인” 버튼 클릭 이벤트 ───────────────────────────────────
        private async void btnResult_Click(object sender, RoutedEventArgs e)
        {
            // ── 7-1. placeholder 구분 후 입력값 가져오기 ────────────────────────
            string rawFoodInput = txtInputFood.Text;
            string foodName = (rawFoodInput == "음식을 입력하세요....") ? "" : rawFoodInput.Trim();

            string rawCountInput = txtCount.Text;
            string countText = (rawCountInput == "수량") ? "" : rawCountInput.Trim();

            if (string.IsNullOrEmpty(foodName))
            {
                MessageBox.Show("음식명을 입력하세요.", "입력 오류", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(countText, out int count) || count <= 0)
            {
                MessageBox.Show("올바른 수량을 입력하세요.", "입력 오류", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // 7-2. foods.json에서 음식 목록 가져오기
                FirebaseResponse foodsResponse = await foodClient.GetAsync($"foods.json{foodAuthParam}");
                if (foodsResponse.Body == "null")
                {
                    MessageBox.Show("음식 정보를 불러올 수 없습니다.", "오류", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 7-3. JSON → List<dynamic>로 변환
                var foodsList = JsonConvert.DeserializeObject<List<dynamic>>(foodsResponse.Body);

                // 7-4. 입력한 foodName을 토큰화
                var tokens = foodName
                    .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(t => t.Trim())
                    .ToArray();

                // 7-5. 부분 일치 검사
                var foodItem = foodsList?.FirstOrDefault(f =>
                {
                    var dbName = ((string)f.name)
                        .Replace("_", "")
                        .Replace(" ", "")
                        .ToLowerInvariant();
                    return tokens.All(tok =>
                    {
                        var normalizedTok = tok
                            .Replace("_", "")
                            .Replace(" ", "")
                            .ToLowerInvariant();
                        return dbName.Contains(normalizedTok);
                    });
                });

                if (foodItem == null)
                {
                    MessageBox.Show("입력하신 음식 정보를 찾을 수 없습니다.", "검색 실패", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 7-6. 영양소 문자열 → double 변환 (1인분당) 후 count 곱하기
                double cal, carb, pro, fat;
                double calories = double.TryParse((string)foodItem.calories, out cal) ? cal * count : 0;
                double carbs = double.TryParse((string)foodItem.carbohydrates, out carb) ? carb * count : 0;
                double protein = double.TryParse((string)foodItem.protein, out pro) ? pro * count : 0;
                double fatVal = double.TryParse((string)foodItem.fat, out fat) ? fat * count : 0;

                // 7-7. 이번 세션 누적 섭취량 합산
                totalCalories += calories;
                totalCarb += carbs;
                totalProtein += protein;
                totalFat += fatVal;

                // 7-8. tbResult1에 해당 음식 1회분 영양 정보 표시
                tbResult1.Text = $"칼로리: {calories:F1} kcal\n" +
                                 $"탄수화물: {carbs:F1} g\n" +
                                 $"단백질: {protein:F1} g\n" +
                                 $"지방: {fatVal:F1} g";

                eatenFoods.Add($"{foodName} × {count}회");
                await SaveFoodToFirebaseAsync(userId, DateTime.Now.ToString("yyyy-MM-dd"), $"{foodName} × {count}회");


                // 7-9. 하루 권장 칼로리 대비 누적 칼로리 퍼센트
                double percentCalories = (DailyCal > 0) ? (totalCalories / DailyCal) * 100 : 0;
                tbResult2.Text = $"{percentCalories:F1}%\n(하루 칼로리 섭취량)";

                // ── 도넛형 그래프 업데이트 (이미 추가해 두셨다면) ────────────────
                // CalorieGauge.Value = percentCalories;
                // CalorieGauge.Sections[0].ToValue = percentCalories;

                // 7-10. Goal(다이어트/유지/벌크업)에 따른 비율 설정
                double goalCarbRatio = 0, goalProteinRatio = 0, goalFatRatio = 0;
                switch (Goal)
                {
                    case "다이어트":
                        goalCarbRatio = 0.40;
                        goalProteinRatio = 0.40;
                        goalFatRatio = 0.20;
                        break;
                    case "유지":
                        goalCarbRatio = 0.50;
                        goalProteinRatio = 0.30;
                        goalFatRatio = 0.20;
                        break;
                    case "벌크업":
                        goalCarbRatio = 0.55;
                        goalProteinRatio = 0.275;
                        goalFatRatio = 0.175;
                        break;
                    default:
                        goalCarbRatio = 0.50;
                        goalProteinRatio = 0.30;
                        goalFatRatio = 0.20;
                        break;
                }

                // 7-11. 탄·단·지 비율 대비 현재 섭취 퍼센트 계산 및 UI 표시
                tbTan.Text = goalCarbRatio > 0 ? $"{(totalCarb / (DailyCal * goalCarbRatio) * 100):F1}%" : "0.0%";
                tbProtein.Text = goalProteinRatio > 0 ? $"{(totalProtein / (DailyCal * goalProteinRatio) * 100):F1}%" : "0.0%";
                tbG.Text = goalFatRatio > 0 ? $"{(totalFat / (DailyCal * goalFatRatio) * 100):F1}%" : "0.0%";

                // 7-12. 오늘 날짜 키 생성 후 사용자 DB에 저장 (칼로리 + Carb + Protein + Fat)
                string todayKey = DateTime.Now.ToString("yyyy-MM-dd");
                await SaveDailyNutritionAsync(userId, todayKey, totalCalories, totalCarb, totalProtein, totalFat);

                // 7-13. 저장 완료 후 차트 업데이트
                await LoadWeeklyChartAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"데이터 처리 중 오류가 발생했습니다: {ex.Message}", "예외", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        public class FoodEntry
        {
            public string FoodName { get; set; }
            public int Count { get; set; }
            public double Calories { get; set; }
            public double Carbohydrates { get; set; }
            public double Protein { get; set; }
            public double Fat { get; set; }
            public string Timestamp { get; set; } // 섭취 시간 기록
        }

        private async System.Threading.Tasks.Task SaveFoodToFirebaseAsync(string userId, string dateKey, string foodText)
        {
            // 변경: url에서 ".json" 확장자 제거
            // Firebase Realtime Database의 BasePath는 '/'로 끝나야 합니다.
            // userBasePath 변수에 이미 '/'가 포함되어 있다고 가정합니다.
            string url = $"{userBasePath}users/{userId}/NutritionRecords/{dateKey}/Foods{userAuthParam}"; // <-- .json 제거!
                                                                                                          // 만약 userAuthParam이 "?auth=..." 형태라면, 이는 BasePath에 붙는 것이 아니라
                                                                                                          // Put/Post/Push 요청의 URL 쿼리 파라미터로 붙어야 합니다.
                                                                                                          // FireSharp 라이브러리의 FirebaseClient는 AuthSecret과 BasePath를 별도로 설정하므로
                                                                                                          // url 문자열에 직접 {userAuthParam}을 포함하는 것은 올바르지 않을 수 있습니다.
                                                                                                          // FireSharp 라이브러리가 URL을 구성하는 방식에 따라 다릅니다.

            // FireSharp 사용 방식에 맞게 URL을 구성하는 것이 중요합니다.
            // FireSharp의 PushAsync는 보통 경로를 "nodes/subnode" 형태로 받습니다.
            // 따라서 BasePath가 이미 설정되어 있으니, 상대 경로만 넘겨주는 것이 일반적입니다.

            // 변경된 코드 (FireSharp 라이브러리 사용법에 맞춰):
            var client = new FireSharp.FirebaseClient(new FireSharp.Config.FirebaseConfig
            {
                AuthSecret = userAuthParam.Replace("?auth=", ""), // "?auth=" 부분을 제거한 실제 인증 Secret
                BasePath = userBasePath // "https://your-project-id.firebaseio.com/" 형태
            });

            // PushAsync의 첫 번째 인자는 BasePath 이후의 상대 경로여야 합니다.
            string relativePath = $"users/{userId}/NutritionRecords/{dateKey}/Foods";
            // userAuthParam은 이미 config에 설정되어 있으므로 url에 포함할 필요가 없습니다.
            // 만약 {userAuthParam}이 Firebase 인증 토큰이라면, FireSharp.Config에 설정해야 합니다.

            try
            {
                // foodText가 단순 문자열이라면, 해당 문자열이 값으로 저장됩니다.
                // 만약 foodText 안에 특수 문자가 있어서 또 문제가 된다면, foodText도 정제하거나
                // JSON 객체로 저장하는 것을 고려해야 합니다.
                // 예를 들어: await client.PushAsync(relativePath, new { foodRecord = foodText });
                await client.PushAsync(relativePath, foodText);
                Console.WriteLine($"Firebase에 데이터 저장 성공: {relativePath}");
            }
            catch (Exception ex)
            {
                // 오류 상세 정보 로깅
                Console.WriteLine($"Firebase 저장 오류: {ex.Message}");
                // 여기서 다시 예외를 던지거나, 사용자에게 알리는 메시지 박스를 띄울 수 있습니다.
                throw; // 상위 호출자로 예외 전달
            }
        }
        // ── 8. 오늘 섭취량 저장 메서드 ─────────────────────────────────────────
        private async System.Threading.Tasks.Task SaveDailyNutritionAsync(
            string userId,
            string dateKey,
            double calories,
            double carb,
            double protein,
            double fat)
        {
            try
            {
                // NutritionRecords/{dateKey} 경로에 네 필드를 한꺼번에 저장
                string url = $"{userBasePath}users/{userId}/NutritionRecords/{dateKey}.json{userAuthParam}";
                var data = new Dictionary<string, object>
                {
                    { "Calories", calories },
                    { "Carb",      carb     },
                    { "Protein",   protein  },
                    { "Fat",       fat      }
                };
                string json = JsonConvert.SerializeObject(data);

                using (var http = new System.Net.Http.HttpClient())
                {
                    var content = new System.Net.Http.StringContent(json, System.Text.Encoding.UTF8, "application/json");
                    var response = await http.PutAsync(url, content);
                    if (!response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("영양 데이터 저장에 실패했습니다.", "저장 오류", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"영양 데이터 저장 중 오류: {ex.Message}", "예외", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── 9. “음식을 입력하세요...” TextBox GotFocus: placeholder 삭제 ────────────
        private void txtInputFood_GotFocus(object sender, RoutedEventArgs e)
        {
            if (txtInputFood.Text == "음식을 입력하세요....")
            {
                txtInputFood.Text = "";
                txtInputFood.Foreground = System.Windows.Media.Brushes.Black;
            }
        }

        // ── 10. “음식을 입력하세요...” TextBox LostFocus: placeholder 복원 ─────────
        private void txtInputFood_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtInputFood.Text))
            {
                txtInputFood.Text = "음식을 입력하세요....";
                txtInputFood.Foreground = System.Windows.Media.Brushes.Gray;
            }
        }

        // ── 11. “수량” TextBox GotFocus: placeholder 삭제 ────────────────────────
        private void txtCount_GotFocus(object sender, RoutedEventArgs e)
        {
            if (txtCount.Text == "수량")
            {
                txtCount.Text = "";
                txtCount.Foreground = System.Windows.Media.Brushes.Black;
            }
        }

        // ── 12. “수량” TextBox LostFocus: placeholder 복원 ──────────────────────
        private void txtCount_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtCount.Text))
            {
                txtCount.Text = "수량";
                txtCount.Foreground = System.Windows.Media.Brushes.Gray;
            }
        }

        // ── 13. 자세히 보기 버튼 (추후 구현) ─────────────────────────────────
        private void btnSeeMore_Click(object sender, RoutedEventArgs e)
        {
            SeeMore seeMoreWindow = new SeeMore(userId, totalCalories, DailyCal,eatenFoods);
            seeMoreWindow.ShowDialog();
        }

        // ── 14. 텍스트블록 클릭 이벤트 (추후 구현) ───────────────────────────
        private void TextBlock_Click(object sender, MouseButtonEventArgs e)
        {
            // 텍스트블록 클릭 시 기능 구현 예정
        }
    }
}
