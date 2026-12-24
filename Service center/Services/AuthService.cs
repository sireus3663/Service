using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Service_center.Client.Models;

namespace Service_center.Client.Services;

public class AuthService
{
    private readonly ApiClient _api;
    private readonly SessionContext _session;

    public AuthService(ApiClient api, SessionContext session)
    {
        _api = api;
        _session = session;
    }

    public async Task<AuthResponse?> Register(string login, string email, string password, string fullName, string phone = "")
    {
        var body = new
        {
            Login = login,
            Email = email,
            Password = password,
            FullName = fullName,
            Phone = phone
        };
        var result = await _api.PostAsync<AuthResponse>("auth/register", body);
        if (result != null)
            await SaveAuthAsync(result);
        return result;
    }

    public async Task<AuthResponse?> Login(string login, string password)
    {
        var body = new
        {
            Login = login,
            Password = password
        };
        var result = await _api.PostAsync<AuthResponse>("auth/login", body);
        if (result != null)
            await SaveAuthAsync(result);
        return result;
    }

    public async Task Logout()
    {
        try
        {
            try
            {
                await _api.PostAsync<Dictionary<string, string>>("auth/logout");
            }
            catch (Exception)
            {
            }
            _api.Token = null;
            _session.Clear();
        }
        finally
        {
            SessionStore.Clear();
        }
    }

    public async Task TerminateAllSessions(string password)
    {
        var body = new
        {
            Password = password
        };
        await _api.PostAsync<Dictionary<string, string>>("auth/terminate-all-sessions", body);
        _api.Token = null;
        _session.Clear();
        SessionStore.Clear();
    }

    public async Task TryRestoreSessionAsync()
    {
        var token = SessionStore.LoadToken();
        if (string.IsNullOrEmpty(token))
            return;

        _api.Token = token;
        try
        {
            var me = await _api.GetAsync<User>("auth/me");
            if (me != null)
            {
                _session.SetSession(me, token);
                return;
            }
        }
        catch (Exception)
        {
        }

        _api.Token = null;
        _session.Clear();
        SessionStore.Clear();
    }

    public async Task<string> ChangePassword(string oldPassword, string newPassword)
    {
        var body = new
        {
            OldPassword = oldPassword,
            NewPassword = newPassword
        };
        var result = await _api.PostAsync<TokenResponse>("auth/change-password", body);
        if (result == null || string.IsNullOrEmpty(result.Token))
            throw new Exception("Сервер не вернул новый токен");

        _api.Token = result.Token;
        _session.SetToken(result.Token);
        SessionStore.SaveToken(result.Token);
        return result.Token;
    }

    public async Task<string> ChangeName(string fullName)
    {
        var body = new
        {
            FullName = fullName
        };
        var result = await _api.PostAsync<ChangeNameResponse>("auth/change-name", body);
        if (result == null || string.IsNullOrWhiteSpace(result.FullName))
            throw new Exception("Сервер не вернул новое имя");

        if (_session.CurrentUser != null)
        {
            _session.CurrentUser.FullName = result.FullName;
            _session.NotifyUserChanged();
        }
        return result.FullName;
    }

    public async Task<List<User>> GetUsers()
    {
        var users = await _api.GetAsync<List<User>>("auth/users");
        return users ?? new List<User>();
    }

    private async Task SaveAuthAsync(AuthResponse result)
    {
        var user = new User
        {
            Id = result.UserId,
            Login = result.Login,
            Email = result.Email,
            FullName = result.FullName,
            Role = result.Role
        };
        _api.Token = result.Token;
        _session.SetSession(user, result.Token);
        SessionStore.SaveToken(result.Token);
        try
        {
            var me = await _api.GetAsync<User>("auth/me");
            if (me != null)
                _session.SetSession(me, result.Token);
        }
        catch (Exception)
        {
        }
    }
}