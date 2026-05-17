using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;


/*
 Сервис для работы с Google Cloud Console
Строится по следующему принципу:
Отправляем запрос на google cloud console, для этого надо авторизовать свое приложение в качестве dekstop app
После этого Google выдает нам специальный код авторизации на фиктивный сервер 8080. Этот код мы обмениваем на JWT-токен, который состоит header, payload, sugnature. 
В качестве облегчения signature не проверялась
 */
namespace SimpleIDE.Services
{
    public class GoogleAuthService
    {
        private const string ClientId = ""; 
        private const string ClientSecret = ""; 
        private const string RedirectUri = "http://localhost:8080/";

        private HttpListener? _httpListener;
        private TaskCompletionSource<AuthorizationCodeResponseUrl?>? _taskCompletionSource;

        public async Task<UserCredential?> AuthenticateAsync()
        {
            _taskCompletionSource = new TaskCompletionSource<AuthorizationCodeResponseUrl?>();

            StartHttpListener();

            var authUrl = CreateAuthorizationUrl();

            Process.Start(new ProcessStartInfo(authUrl) { UseShellExecute = true });

            var callback = await _taskCompletionSource.Task;
            StopHttpListener();

            if (callback == null || string.IsNullOrEmpty(callback.Code))
                return null;

            return await ExchangeCodeForTokensAsync(callback.Code);
        }

        private void StartHttpListener()
        {
            _httpListener = new HttpListener();
            _httpListener.Prefixes.Add(RedirectUri);
            _httpListener.Start();

            _ = Task.Run(async () =>
            {
                while (_httpListener != null && _httpListener.IsListening)
                {
                    try
                    {
                        var context = await _httpListener.GetContextAsync();
                        await ProcessCallbackAsync(context);
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"HTTP Listener error: {ex.Message}");
                    }
                }
            });
        }

        private void StopHttpListener()
        {
            _httpListener?.Stop();
            _httpListener?.Close();
            _httpListener = null;
        }

        private async Task ProcessCallbackAsync(HttpListenerContext context)
        {
            var response = context.Request.QueryString;
            var authorizationResponse = new AuthorizationCodeResponseUrl
            {
                Code = response["code"],
                Error = response["error"]
            };

            // Отправляем HTML ответ с правильной кодировкой UTF-8
            string responseString = @"
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset=""UTF-8"">
                <title>Успешный вход</title>
                <style>
                    body { font-family: Arial, sans-serif; text-align: center; padding: 50px; }
                    h1 { color: #4CAF50; }
                </style>
            </head>
            <body>
                <h1>✅ Успешный вход!</h1>
                <p>Вы можете закрыть это окно и вернуться в приложение.</p>
                <script>setTimeout(function() { window.close(); }, 3000);</script>
            </body>
            </html>";

            var buffer = Encoding.UTF8.GetBytes(responseString);
            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.ContentLength64 = buffer.Length;
            await context.Response.OutputStream.WriteAsync(buffer);
            context.Response.OutputStream.Close();

            _taskCompletionSource?.SetResult(authorizationResponse);
        }

        private string CreateAuthorizationUrl()
        {
            var flow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
            {
                ClientSecrets = new ClientSecrets
                {
                    ClientId = ClientId,
                    ClientSecret = ClientSecret
                },
                Scopes = new[] { "openid", "email", "profile" }
            });

            var authUrl = flow.CreateAuthorizationCodeRequest(RedirectUri).Build().AbsoluteUri;
            return authUrl;
        }

        private async Task<UserCredential?> ExchangeCodeForTokensAsync(string code)
        {
            var flow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
            {
                ClientSecrets = new ClientSecrets
                {
                    ClientId = ClientId,
                    ClientSecret = ClientSecret
                },
                Scopes = new[] { "openid", "email", "profile" }
            });

            var tokenResponse = await flow.ExchangeCodeForTokenAsync(
                "user", code, RedirectUri, CancellationToken.None);

            var credential = new UserCredential(flow, "user", tokenResponse);
            return credential;
        }

        public async Task<UserInfo?> GetUserInfoAsync(UserCredential credential)
        {
            try
            {
                using var httpClient = new HttpClient();
                httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {credential.Token.AccessToken}");

                // Запрашиваем информацию о пользователе
                var response = await httpClient.GetAsync("https://www.googleapis.com/oauth2/v2/userinfo");
                var json = await response.Content.ReadAsStringAsync();

                Debug.WriteLine($"Google response: {json}");

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(json);
                    var root = doc.RootElement;

                    var name = root.TryGetProperty("name", out var nameElem) ? nameElem.GetString() : null;
                    var givenName = root.TryGetProperty("given_name", out var givenElem) ? givenElem.GetString() : null;
                    var familyName = root.TryGetProperty("family_name", out var familyElem) ? familyElem.GetString() : null;
                    var email = root.TryGetProperty("email", out var emailElem) ? emailElem.GetString() : null;
                    var id = root.TryGetProperty("id", out var idElem) ? idElem.GetString() : null;

                    string login = null;
                    string displayName = null;

                    if (!string.IsNullOrEmpty(name))
                    {
                        login = name.Replace(" ", "_").ToLower();
                        displayName = name;
                    }
                    else if (!string.IsNullOrEmpty(givenName))
                    {
                        login = givenName.ToLower();
                        displayName = givenName;
                        if (!string.IsNullOrEmpty(familyName))
                        {
                            login = $"{givenName}_{familyName}".ToLower();
                            displayName = $"{givenName} {familyName}";
                        }
                    }
                    else if (!string.IsNullOrEmpty(email))
                    {
                        login = email.Split('@')[0];
                        displayName = email.Split('@')[0];
                    }
                    else if (!string.IsNullOrEmpty(id))
                    {
                        login = $"user_{id.Substring(0, Math.Min(8, id.Length))}";
                        displayName = login;
                    }

                    var userInfo = new UserInfo
                    {
                        Id = id,
                        Email = email,
                        Name = name ?? givenName ?? email?.Split('@')[0] ?? id,
                        Login = login,
                        DisplayName = displayName
                    };

                    return userInfo;
                }

                return null;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetUserInfo error: {ex.Message}");
                return null;
            }
        }
    }

    public class AuthorizationCodeResponseUrl
    {
        public string? Code { get; set; }
        public string? Error { get; set; }
    }

    public class UserInfo
    {
        public string? Id { get; set; }
        public string? Email { get; set; }
        public string? Name { get; set; }
        public string? Login { get; set; }
        public string? DisplayName { get; set; }
    }
}