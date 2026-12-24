using System;
using Service_center.Client.Models;

namespace Service_center.Client.Services;

public class SessionContext
{
    public User? CurrentUser { get; private set; }
    public string? Token { get; private set; }
    public bool IsAuthenticated => Token != null && CurrentUser != null;
    public bool IsAdmin => CurrentUser != null && CurrentUser.Role == "admin";

    public event Action? UserChanged;

    public void SetSession(User user, string token)
    {
        CurrentUser = user;
        Token = token;
    }

    public void SetToken(string token)
    {
        Token = token;
    }

    public void NotifyUserChanged()
    {
        UserChanged?.Invoke();
    }

    public void Clear()
    {
        CurrentUser = null;
        Token = null;
    }
}
