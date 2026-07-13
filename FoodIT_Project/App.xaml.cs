using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace FoodIT_Project
{
    /// <summary>
    /// App.xaml에 대한 상호 작용 논리
    /// </summary>
    // App.xaml.cs
    public partial class App : Application
    {
        private void Application_Startup(object sender, StartupEventArgs e)
        {
            // 처음에 로그인 창을 띄운다
            Login login = new Login();
            login.Show();
        }
    }

}
