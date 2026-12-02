using SimpleIDE.Services;
using System.Windows;
using System.Windows.Input;

namespace SimpleIDE.ViewModels
{
    public class LoginViewModel : ViewModelBase
    {
        private readonly AuthService _authService;
        private readonly GoogleAuthService _googleAuthService;

        private string _username = "";
        private string _password = "";
        private string _message = "";
        private bool _isLoginMode = true;
        private bool _isLoading = false;
        private int _passwordStrength = 0;
        private string _passwordStrengthText = "";
        private string _passwordRequirements = "";

        public LoginViewModel()
        {
            _authService = App.AuthService;
            _googleAuthService = new GoogleAuthService();

            LoginCommand = new RelayCommand(async _ => await ExecuteLogin(), _ => !IsLoading);
            ToggleModeCommand = new RelayCommand(_ => ExecuteToggleMode());
            GoogleLoginCommand = new RelayCommand(async _ => await ExecuteGoogleLogin(), _ => !IsLoading);
        }

        public string Username
        {
            get => _username;
            set => SetProperty(ref _username, value);
        }

        public string Password
        {
            get => _password;
            set
            {
                SetProperty(ref _password, value);
                if (!IsLoginMode)
                {
                    UpdatePasswordStrength(value);
                }
            }
        }

        public string Message
        {
            get => _message;
            set => SetProperty(ref _message, value);
        }

        public bool IsLoginMode
        {
            get => _isLoginMode;
            set => SetProperty(ref _isLoginMode, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public int PasswordStrength
        {
            get => _passwordStrength;
            set => SetProperty(ref _passwordStrength, value);
        }

        public string PasswordStrengthText
        {
            get => _passwordStrengthText;
            set => SetProperty(ref _passwordStrengthText, value);
        }

        public string PasswordRequirements
        {
            get => _passwordRequirements;
            set => SetProperty(ref _passwordRequirements, value);
        }

        public ICommand LoginCommand { get; }
        public ICommand ToggleModeCommand { get; }
        public ICommand GoogleLoginCommand { get; }

        private async Task ExecuteLogin()
        {
            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
            {
                Message = "Заполните все поля";
                return;
            }

            IsLoading = true;
            Message = "";

            try
            {
                if (IsLoginMode)
                {
                    var success = await _authService.LoginAsync(Username, Password);
                    if (!success)
                    {
                        Message = "Неверное имя пользователя или пароль";
                        return;
                    }
                }
                else
                {
                    var validation = AuthService.ValidatePassword(Password);
                    if (!validation.IsValid)
                    {
                        Message = validation.Message;
                        return;
                    }

                    var result = await _authService.RegisterAsync(Username, Password);
                    if (!result.Success)
                    {
                        Message = result.Message;
                        return;
                    }
                    await _authService.LoginAsync(Username, Password);
                }

                OpenMainWindow();
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void ExecuteToggleMode()
        {
            IsLoginMode = !IsLoginMode;
            Password = "";
            Message = "";

            if (IsLoginMode)
            {
                PasswordStrength = 0;
                PasswordStrengthText = "";
                PasswordRequirements = "";
            }
        }

        private async Task ExecuteGoogleLogin()
        {
            IsLoading = true;
            Message = "Подключение к Google...";

            try
            {
                var credential = await _googleAuthService.AuthenticateAsync();

                if (credential == null)
                {
                    Message = "Авторизация через Google отменена или не удалась";
                    return;
                }

                Message = "Получение информации о пользователе...";
                var userInfo = await _googleAuthService.GetUserInfoAsync(credential);

                if (userInfo == null)
                {
                    Message = "Не удалось получить информацию от Google";
                    return;
                }

                var login = userInfo.Login ?? userInfo.Name ?? userInfo.Email?.Split('@')[0] ?? userInfo.Id;
                var displayName = userInfo.DisplayName ?? userInfo.Name ?? login;

                if (string.IsNullOrEmpty(login))
                {
                    Message = "Не удалось определить идентификатор пользователя";
                    return;
                }

                var result = await _authService.LoginWithGoogleAsync(login, displayName);

                if (!result.Success)
                {
                    Message = result.Message;
                    return;
                }

                OpenMainWindow();
            }
            catch (Exception ex)
            {
                Message = $"Ошибка: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void UpdatePasswordStrength(string password)
        {
            if (string.IsNullOrEmpty(password))
            {
                PasswordStrength = 0;
                PasswordStrengthText = "";
                PasswordRequirements = "";
                return;
            }

            int score = 0;

            if (password.Length >= 6) score += 20;
            if (password.Length >= 8) score += 10;
            if (password.Length >= 12) score += 10;
            if (password.Any(char.IsDigit)) score += 20;
            if (password.Any(char.IsUpper)) score += 15;
            if (password.Any(char.IsLower)) score += 15;

            PasswordStrength = Math.Min(100, score);

            if (PasswordStrength < 40)
                PasswordStrengthText = "Слабый";
            else if (PasswordStrength < 70)
                PasswordStrengthText = "Средний";
            else
                PasswordStrengthText = "Сильный";

            var hasDigit = password.Any(char.IsDigit);
            var hasUpper = password.Any(char.IsUpper);
            var hasLower = password.Any(char.IsLower);
            var hasMinLength = password.Length >= 6;

            var requirements = new List<string>();
            if (hasMinLength) requirements.Add("✅ 6+ символов");
            else requirements.Add("❌ 6+ символов");
            if (hasDigit) requirements.Add("✅ цифры");
            else requirements.Add("❌ цифры");
            if (hasUpper) requirements.Add("✅ заглавные");
            else requirements.Add("❌ заглавные");
            if (hasLower) requirements.Add("✅ строчные");
            else requirements.Add("❌ строчные");

            PasswordRequirements = string.Join(" • ", requirements);
        }

        private void OpenMainWindow()
        {
            var mainWindow = new Views.MainWindow();
            mainWindow.Show();
            Application.Current.Windows.OfType<Views.LoginWindow>().FirstOrDefault()?.Close();
        }
    }
}