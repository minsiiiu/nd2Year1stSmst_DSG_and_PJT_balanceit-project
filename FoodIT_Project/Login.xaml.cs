using System.Windows;
using System.Windows.Controls;

namespace FoodIT_Project
{
    public partial class Login : Window
    {
        private FirebaseAuthService firebaseService = new FirebaseAuthService();

        public Login()
        {
            InitializeComponent();

            // 초기 상태: ID TextBox가 placeholder 텍스트이므로 회색으로 표시
            txtId.Foreground = System.Windows.Media.Brushes.Gray;

            // PasswordBox가 비어 있으므로 placeholder 보이도록
            pwPlaceholder.Visibility = Visibility.Visible;
        }

        private async void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            // ID placeholder 상태인 경우 빈 문자열로 처리
            string inputId = txtId.Text == "아이디를 입력해주세요" ? "" : txtId.Text;
            string inputPw = txtPw.Password.Trim();

            var user = await firebaseService.FindUserByIdAsync(inputId);

            if (user != null && user.Pw == inputPw)
            {
                MainWindow main = new MainWindow(user.Id);
                main.Show();
                this.Close();
            }
            else
            {
                MessageBox.Show("아이디 또는 비밀번호가 올바르지 않습니다.", "로그인 실패", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            Register register = new Register();
            register.Show();
            this.Close();
        }

        // ── ID TextBox GotFocus: placeholder 텍스트가 남아 있으면 지우고, 글자색 검정으로 변경 ──
        private void txtId_GotFocus(object sender, RoutedEventArgs e)
        {
            if (txtId.Text == "아이디를 입력해주세요")
            {
                txtId.Text = "";
                txtId.Foreground = System.Windows.Media.Brushes.Black;
            }
        }

        // ── ID TextBox LostFocus: 내용이 비어 있으면 placeholder 복원 ──
        private void txtId_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtId.Text))
            {
                txtId.Text = "아이디를 입력해주세요";
                txtId.Foreground = System.Windows.Media.Brushes.Gray;
            }
        }

        // ── PasswordBox GotFocus: placeholder TextBlock 숨기기 ──
        private void txtPw_GotFocus(object sender, RoutedEventArgs e)
        {
            pwPlaceholder.Visibility = Visibility.Collapsed;
        }

        // ── PasswordBox에 입력이 생기거나 지워질 때: 비어 있으면 placeholder 보이기, 아니면 숨기기 ──
        private void txtPw_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(txtPw.Password))
                pwPlaceholder.Visibility = Visibility.Visible;
            else
                pwPlaceholder.Visibility = Visibility.Collapsed;
        }
    }
}
