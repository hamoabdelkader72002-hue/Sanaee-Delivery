using MudBlazor;

namespace SanaeeAdmin.Theme;

/// <summary>
/// هوية بصرية واحدة لكل التطبيق: تيل النيل + ذهب فرعوني على خلفية رملية دافئة.
/// تعديل الألوان من هنا فقط.
/// </summary>
public static class AdminTheme
{
    public static readonly MudTheme Theme = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#0F6E63",
            PrimaryContrastText = "#FFFFFF",
            Secondary = "#C9A227",
            SecondaryContrastText = "#1A1A1A",
            Tertiary = "#1E5FA8",
            Info = "#2563EB",
            Success = "#16A34A",
            Warning = "#D97706",
            Error = "#DC2626",

            Background = "#F6F3EC",
            Surface = "#FFFFFF",

            AppbarBackground = "#0F6E63",
            AppbarText = "#FFFFFF",

            DrawerBackground = "#FFFFFF",
            DrawerText = "#2B2B2B",

            TextPrimary = "#211E19",
            TextSecondary = "#6B6355",
            ActionDefault = "#6B6355",
            Divider = "#E4DED1",
            LinesDefault = "#E7E1D5",
            TableLines = "#E7E1D5",
            TableStriped = "rgba(0,0,0,0.018)",
            TableHover = "rgba(15,110,99,0.06)",
        },
        PaletteDark = new PaletteDark
        {
            Primary = "#35BDBD",
            Secondary = "#E3C766",
            Background = "#14181B",
            Surface = "#1B2124",
            AppbarBackground = "#0F3B37",
            DrawerBackground = "#1B2124",
            TextPrimary = "#E8E6E1",
            TextSecondary = "#A8A29A",
            Divider = "#2A3236",
            LinesDefault = "#2A3236",
            TableLines = "#2A3236",
            TableStriped = "rgba(255,255,255,0.03)",
            TableHover = "rgba(53,189,189,0.12)",
        },
        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "12px",
        },
    };
}
