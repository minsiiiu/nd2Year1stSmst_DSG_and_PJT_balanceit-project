using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Configuration;

namespace FoodIT_Project
{
    public partial class Register : Window
    {
        // 하드코딩 대신 App.config(appSettings)에서 읽어옴 (시크릿 값 노출 방지)
        private readonly string baseUrl = ConfigurationManager.AppSettings["FirebaseUserDbUrl"];
        private readonly string authParam = "?auth=" + ConfigurationManager.AppSettings["FirebaseUserAuthSecret"];

        public Register()
        {
            InitializeComponent();
        }

        private async void Register_Click(object sender, RoutedEventArgs e)
        {
            // 1️⃣ 입력값 수집
            string id = txtId.Text.Trim();
            string pw = txtPw.Password.Trim();
            string name = txtName.Text.Trim();
            string ageText = txtAge.Text.Trim();
            string gender = (cmbGender.SelectedItem as ComboBoxItem)?.Content.ToString();
            string heightText = txtHeight.Text.Trim();
            string weightText = txtWeight.Text.Trim();
            string goal = (cmbGoal.SelectedItem as ComboBoxItem)?.Content.ToString();
            string activity = (cmbActivity.SelectedItem as ComboBoxItem)?.Content.ToString();

            // 2️⃣ 유효성 검사
            if (string.IsNullOrWhiteSpace(id) ||
                string.IsNullOrWhiteSpace(pw) ||
                string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(ageText) ||
                string.IsNullOrWhiteSpace(heightText) ||
                string.IsNullOrWhiteSpace(weightText) ||
                string.IsNullOrEmpty(gender) || gender.Contains("선택") ||
                string.IsNullOrEmpty(goal) || goal.Contains("선택") ||
                string.IsNullOrEmpty(activity) || activity.Contains("선택"))
            {
                MessageBox.Show("모든 정보를 올바르게 입력해주세요.", "입력 오류", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 나이(int), 키(double), 체중(double) 변환
            if (!int.TryParse(ageText, out int age) ||
                !double.TryParse(heightText, out double height) ||
                !double.TryParse(weightText, out double weight))
            {
                MessageBox.Show("나이, 키, 체중은 숫자로 입력해주세요.", "입력 오류", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 3️⃣ ID 중복 검사
            if (await IsDuplicateIdAsync(id))
            {
                MessageBox.Show("이미 사용 중인 ID입니다. 다른 ID를 입력해주세요.", "중복 ID", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 4️⃣ BMR 계산
            int bmr = CalculateBMR(gender, weight, height, age);

            // 5️⃣ TDEE 및 목표 칼로리 계산
            double activityFactor = GetActivityFactor(activity);
            int dailyCal = AdjustCalories(goal, bmr * activityFactor);

            // 6️⃣ 사용자 객체 생성
            User newUser = new User
            {
                Id = id,
                Pw = pw,
                Name = name,
                Age = age,
                Gender = gender,
                Height = height,
                Weight = weight,
                Goal = goal,
                Activity = activity,
                Bmr = bmr,
                DailyCal = dailyCal
            };

            // 7️⃣ Firebase에 저장 (ID를 Key로 사용)
            try
            {
                // “users/{id}.json” 경로로 저장
                string url = $"{baseUrl}users/{id}.json{authParam}";
                string json = JsonConvert.SerializeObject(newUser);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                using (HttpClient client = new HttpClient())
                {
                    var response = await client.PutAsync(url, content);
                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("회원가입이 완료되었습니다!", "성공", MessageBoxButton.OK, MessageBoxImage.Information);
                        // 가입 후 로그인 화면으로 이동
                        Login login = new Login();
                        login.Show();
                        this.Close();
                    }
                    else
                    {
                        MessageBox.Show("회원가입에 실패했습니다.", "오류", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("오류 발생: " + ex.Message, "예외", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ✅ 중복 ID 검사 (users.json 전체를 가져와서 User.Id 필드 비교)
        private async Task<bool> IsDuplicateIdAsync(string id)
        {
            try
            {
                string url = baseUrl + "users.json" + authParam;
                using (HttpClient client = new HttpClient())
                {
                    var response = await client.GetAsync(url);
                    if (response.IsSuccessStatusCode)
                    {
                        string json = await response.Content.ReadAsStringAsync();
                        if (json != "null")
                        {
                            var users = JsonConvert.DeserializeObject<Dictionary<string, User>>(json);
                            foreach (var user in users.Values)
                            {
                                if (user.Id == id)
                                    return true;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("ID 확인 중 오류 발생: " + ex.Message, "오류", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            return false;
        }

        // ✅ BMR 계산
        private int CalculateBMR(string gender, double weight, double height, int age)
        {
            if (gender == "남성")
                return (int)(10 * weight + 6.25 * height - 5 * age + 5);
            else
                return (int)(10 * weight + 6.25 * height - 5 * age - 161);
        }

        // ✅ 활동 계수 계산
        private double GetActivityFactor(string activity)
        {
            if (activity == "거의 없음") return 1.2;
            else if (activity == "가벼운 활동") return 1.375;
            else if (activity == "보통") return 1.55;
            else if (activity == "격렬") return 1.725;
            else if (activity == "매우 격렬") return 1.9;
            else return 1.2;
        }

        // ✅ 목표에 따른 DailyCal 조정
        private int AdjustCalories(string goal, double tdee)
        {
            if (goal == "다이어트") return (int)(tdee - 400);
            else if (goal == "벌크업") return (int)(tdee + 400);
            else return (int)tdee;
        }
    }
}
