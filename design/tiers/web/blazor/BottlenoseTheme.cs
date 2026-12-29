using MudBlazor;

public static class BottlenoseTheme
{
    private static readonly string[] Sans = ["IBM Plex Sans", "system-ui", "sans-serif"];

    public static readonly MudTheme Theme = new()
    {
        PaletteDark = new PaletteDark
        {
            Black = "#141518",                      // bg-viewport
            White = "#e6e8eb",                      // text
            Primary = "#4c9dff",                    // accent: what you can act on next
            PrimaryContrastText = "#141518",        // on-accent
            Secondary = "#c5cad3",                  // toggle-on: what is already selected
            SecondaryContrastText = "#141518",      // on-toggle
            Tertiary = "#9aa1ac",                   // text-muted
            TertiaryContrastText = "#141518",
            Info = "#9aa1ac",                       // neutral: information is not a status colour
            InfoContrastText = "#141518",
            Success = "#35c9b0", SuccessContrastText = "#141518",
            Warning = "#f5c04a", WarningContrastText = "#141518",
            Error = "#f4706a", ErrorContrastText = "#141518",
            Dark = "#2a2d33",                       // bg-raised
            DarkContrastText = "#e6e8eb",
            TextPrimary = "#e6e8eb",
            TextSecondary = "#9aa1ac",
            TextDisabled = "rgba(230,232,235,0.38)",
            ActionDefault = "#9aa1ac",
            ActionDisabled = "rgba(230,232,235,0.26)",
            ActionDisabledBackground = "rgba(230,232,235,0.12)",
            Background = "#141518",
            BackgroundGray = "#1e2024",
            Surface = "#1e2024",                    // bg-panel
            DrawerBackground = "#1e2024",
            DrawerText = "#9aa1ac",
            DrawerIcon = "#9aa1ac",
            AppbarBackground = "#1e2024",
            AppbarText = "#e6e8eb",
            LinesDefault = "#3a3e46",               // divider
            LinesInputs = "#6b7280",                // border-strong
            TableLines = "#3a3e46",
            TableStriped = "rgba(230,232,235,0.03)",
            TableHover = "rgba(230,232,235,0.06)",
            Divider = "#3a3e46",
            DividerLight = "#2a2d33",
            Skeleton = "#2a2d33",
            OverlayDark = "rgba(10,11,13,0.6)",     // scrim
        },
        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "4px",            // radius-md
            DrawerWidthLeft = "256px",
            AppbarHeight = "56px",
        },
        Typography = new Typography
        {
            Default   = new DefaultTypography   { FontFamily = Sans, FontSize = "1rem",     FontWeight = "400", LineHeight = "1.5",   LetterSpacing = "normal" },
            H1        = new H1Typography        { FontFamily = Sans, FontSize = "2.5rem",   FontWeight = "600", LineHeight = "1.2",   LetterSpacing = "-0.02em" }, // web-display
            H2        = new H2Typography        { FontFamily = Sans, FontSize = "1.5rem",   FontWeight = "600", LineHeight = "1.333", LetterSpacing = "normal" },  // web-title
            H3        = new H3Typography        { FontFamily = Sans, FontSize = "1.125rem", FontWeight = "600", LineHeight = "1.556", LetterSpacing = "normal" },  // web-subtitle
            H4        = new H4Typography        { FontFamily = Sans, FontSize = "1rem",     FontWeight = "600", LineHeight = "1.5",   LetterSpacing = "normal" },
            H5        = new H5Typography        { FontFamily = Sans, FontSize = "1rem",     FontWeight = "600", LineHeight = "1.5",   LetterSpacing = "normal" },
            H6        = new H6Typography        { FontFamily = Sans, FontSize = "1rem",     FontWeight = "600", LineHeight = "1.5",   LetterSpacing = "normal" },
            Subtitle1 = new Subtitle1Typography { FontFamily = Sans, FontSize = "1rem",     FontWeight = "600", LineHeight = "1.5",   LetterSpacing = "normal" },
            Subtitle2 = new Subtitle2Typography { FontFamily = Sans, FontSize = "0.875rem", FontWeight = "600", LineHeight = "1.43",  LetterSpacing = "normal" },
            Body1     = new Body1Typography     { FontFamily = Sans, FontSize = "1rem",     FontWeight = "400", LineHeight = "1.5",   LetterSpacing = "normal" },  // web-body
            Body2     = new Body2Typography     { FontFamily = Sans, FontSize = "0.875rem", FontWeight = "400", LineHeight = "1.43",  LetterSpacing = "normal" },  // web-small
            Button    = new ButtonTypography    { FontFamily = Sans, FontSize = "0.875rem", FontWeight = "600", LineHeight = "1.43",  LetterSpacing = "normal", TextTransform = "none" },
            Caption   = new CaptionTypography   { FontFamily = Sans, FontSize = "0.75rem",  FontWeight = "400", LineHeight = "1.333", LetterSpacing = "normal" },
            Overline  = new OverlineTypography  { FontFamily = Sans, FontSize = "0.6875rem", FontWeight = "600", LineHeight = "1.455", LetterSpacing = "0.06em", TextTransform = "uppercase" }, // panel-title
        },
        Shadows = FlatShadows(),
    };

    // Depth by lightness: nothing casts a shadow except surfaces that float (menus, popovers, dialogs).
    private static Shadows FlatShadows()
    {
        var shadows = new Shadows();
        for (var i = 0; i < shadows.Elevation.Length; i++)
            shadows.Elevation[i] = i >= 8 ? "0 8px 24px rgba(0,0,0,0.5)" : "none";
        return shadows;
    }
}
