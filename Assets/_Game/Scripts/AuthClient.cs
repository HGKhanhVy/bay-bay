using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace BayBay
{
    [Serializable]
    public class AuthUser
    {
        public string id;
        public string displayName;
        public string email;
        public string createdAt;
    }

    [Serializable]
    class AuthResponse
    {
        public string token;
        public long expiresAt;
        public AuthUser user;
        public string error;
    }

    [Serializable]
    class MeResponse
    {
        public AuthUser user;
        public string error;
    }

    [Serializable]
    class RegisterPayload
    {
        public string displayName;
        public string email;
        public string password;
    }

    [Serializable]
    class LoginPayload
    {
        public string email;
        public string password;
    }

    /// Kết nối tới Go Auth server (server/). Lưu token khi bật "Ghi nhớ đăng nhập".
    public static class AuthClient
    {
        public const string DefaultServerUrl = "http://127.0.0.1:8080";
        const string UrlKey = "auth_server_url";
        const string TokenKey = "auth_token";
        const string RememberKey = "auth_remember";

        public static string ServerUrl
        {
            get => PlayerPrefs.GetString(UrlKey, DefaultServerUrl).TrimEnd('/');
            set => PlayerPrefs.SetString(UrlKey, (value ?? DefaultServerUrl).Trim().TrimEnd('/'));
        }

        public static bool Remember
        {
            get => PlayerPrefs.GetInt(RememberKey, 1) != 0;
            set => PlayerPrefs.SetInt(RememberKey, value ? 1 : 0);
        }

        public static string Token { get; private set; } = "";
        public static AuthUser CurrentUser { get; private set; }
        public static bool LoggedIn => CurrentUser != null && !string.IsNullOrEmpty(Token);
        public static bool PracticeMode { get; set; }

        public static string SavedToken => PlayerPrefs.GetString(TokenKey, "");

        public static void LoadSavedToken()
        {
            if (string.IsNullOrEmpty(Token) && Remember)
                Token = SavedToken;
        }

        static void SaveSession(AuthResponse resp)
        {
            Token = resp.token;
            CurrentUser = resp.user;
            PracticeMode = false;
            if (Remember) PlayerPrefs.SetString(TokenKey, resp.token);
            else PlayerPrefs.DeleteKey(TokenKey);
            PlayerPrefs.Save();
            if (resp.user != null && !string.IsNullOrEmpty(resp.user.displayName))
                NetGame.PlayerName = resp.user.displayName;
        }

        public static void ClearSession()
        {
            Token = "";
            CurrentUser = null;
            PlayerPrefs.DeleteKey(TokenKey);
            PlayerPrefs.Save();
        }

        public static IEnumerator Register(string displayName, string email, string password, Action<bool, string> done)
        {
            var body = JsonUtility.ToJson(new RegisterPayload { displayName = displayName, email = email, password = password });
            yield return Send("POST", "/api/auth/register", body, null, (ok, text, err) =>
            {
                if (!ok) { done?.Invoke(false, err); return; }
                var resp = JsonUtility.FromJson<AuthResponse>(text);
                if (resp == null || string.IsNullOrEmpty(resp.token))
                {
                    done?.Invoke(false, resp?.error ?? "Phản hồi không hợp lệ từ server.");
                    return;
                }
                SaveSession(resp);
                done?.Invoke(true, "Đăng ký thành công!");
            });
        }

        public static IEnumerator Login(string emailOrName, string password, Action<bool, string> done)
        {
            var body = JsonUtility.ToJson(new LoginPayload { email = emailOrName, password = password });
            yield return Send("POST", "/api/auth/login", body, null, (ok, text, err) =>
            {
                if (!ok) { done?.Invoke(false, err); return; }
                var resp = JsonUtility.FromJson<AuthResponse>(text);
                if (resp == null || string.IsNullOrEmpty(resp.token))
                {
                    done?.Invoke(false, resp?.error ?? "Phản hồi không hợp lệ từ server.");
                    return;
                }
                SaveSession(resp);
                done?.Invoke(true, "Đăng nhập thành công!");
            });
        }

        public static IEnumerator CheckSession(Action<bool> done)
        {
            LoadSavedToken();
            if (string.IsNullOrEmpty(Token)) { done?.Invoke(false); yield break; }
            yield return Send("GET", "/api/auth/me", null, Token, (ok, text, _) =>
            {
                if (!ok) { ClearSession(); done?.Invoke(false); return; }
                var resp = JsonUtility.FromJson<MeResponse>(text);
                if (resp?.user == null) { ClearSession(); done?.Invoke(false); return; }
                CurrentUser = resp.user;
                PracticeMode = false;
                if (!string.IsNullOrEmpty(resp.user.displayName)) NetGame.PlayerName = resp.user.displayName;
                done?.Invoke(true);
            });
        }

        public static IEnumerator Logout(Action done)
        {
            string tok = Token;
            ClearSession();
            if (!string.IsNullOrEmpty(tok))
                yield return Send("POST", "/api/auth/logout", "{}", tok, (_, __, ___) => { });
            done?.Invoke();
        }

        static IEnumerator Send(string method, string path, string jsonBody, string bearer, Action<bool, string, string> cb)
        {
            using var req = new UnityWebRequest(ServerUrl + path, method);
            if (!string.IsNullOrEmpty(jsonBody))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
                req.SetRequestHeader("Content-Type", "application/json");
            }
            if (!string.IsNullOrEmpty(bearer))
                req.SetRequestHeader("Authorization", "Bearer " + bearer);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.timeout = 8;
            yield return req.SendWebRequest();

            string body = req.downloadHandler?.text ?? "";
            if (req.result == UnityWebRequest.Result.Success)
            {
                cb?.Invoke(true, body, "");
                yield break;
            }
            string msg = TryParseError(body);
            if (string.IsNullOrEmpty(msg))
                msg = req.responseCode == 0 ? "Không kết nối được server (chạy server Go hoặc chọn Chế độ Luyện tập)." : $"Lỗi kết nối ({req.responseCode}).";
            cb?.Invoke(false, body, msg);
        }

        static string TryParseError(string json)
        {
            if (string.IsNullOrEmpty(json)) return "";
            try { return JsonUtility.FromJson<AuthResponse>(json)?.error ?? ""; }
            catch { return ""; }
        }
    }
}
