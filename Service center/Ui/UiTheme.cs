using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Service_center.Client.Ui;

public static class UiTheme
{
    public static readonly Color Background = Color.FromArgb(244, 246, 251);
    public static readonly Color Text = Color.FromArgb(17, 24, 39);
    public static readonly Color Muted = Color.FromArgb(107, 114, 128);
    public static readonly Color Muted2 = Color.FromArgb(156, 163, 175);
    public static readonly Color Border = Color.FromArgb(229, 233, 242);
    public static readonly Color Primary = Color.FromArgb(37, 99, 235);
    public static readonly Color PrimaryDark = Color.FromArgb(29, 78, 216);
    public static readonly Color PrimarySoft = Color.FromArgb(234, 241, 255);
    public static readonly Color Success = Color.FromArgb(18, 183, 106);
    public static readonly Color SuccessSoft = Color.FromArgb(232, 248, 240);
    public static readonly Color Danger = Color.FromArgb(239, 68, 68);
    public static readonly Color Violet = Color.FromArgb(124, 58, 237);
    public static readonly Color VioletSoft = Color.FromArgb(241, 235, 255);
    public static readonly Color Amber = Color.FromArgb(217, 119, 6);
    public static readonly Color AmberSoft = Color.FromArgb(255, 244, 224);
    public static readonly Color InputBack = Color.FromArgb(249, 250, 252);

    public static GraphicsPath RoundRect(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        if (radius <= 0 || bounds.Width <= 0 || bounds.Height <= 0)
        {
            path.AddRectangle(bounds);
            return path;
        }
        int d = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        var arc = new Rectangle(bounds.Location, new Size(d, d));
        path.AddArc(arc, 180, 90);
        arc.X = bounds.Right - d;
        path.AddArc(arc, 270, 90);
        arc.Y = bounds.Bottom - d;
        path.AddArc(arc, 0, 90);
        arc.X = bounds.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static Font Regular(float size)
    {
        return new Font("Segoe UI", size, FontStyle.Regular);
    }

    public static Font Bold(float size)
    {
        return new Font("Segoe UI", size, FontStyle.Bold);
    }

    public static Color RoleColor(string? role)
    {
        if (role == "admin")
            return Violet;
        if (role == "master")
            return Color.FromArgb(217, 119, 6);
        return Primary;
    }

    public static Color RoleSoft(string? role)
    {
        if (role == "admin")
            return VioletSoft;
        if (role == "master")
            return Color.FromArgb(255, 244, 224);
        return PrimarySoft;
    }

    public static string RoleTitle(string? role)
    {
        if (role == "admin")
            return "Администратор";
        if (role == "master")
            return "Мастер";
        return "Клиент";
    }

    public static string Initials(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return "?";
        var parts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 2)
            return (parts[0].Substring(0, 1) + parts[1].Substring(0, 1)).ToUpper();
        return parts[0].Length >= 2 ? parts[0].Substring(0, 2).ToUpper() : parts[0].ToUpper();
    }
}