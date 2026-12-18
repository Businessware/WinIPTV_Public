// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using MudBlazor;
using MudBlazor.Utilities;

namespace WinIPTV.Themes
{
    public static class AppThemes
    {
        public static string AppIconColorLight => "#FFAB66";
        public static string AppIconColorDark => "#EC812A";

        public static MudColor ToMudColor(this string colorString)
        {
            if (MudColor.TryParse(colorString, out MudColor? color))
            {
                return color!;
            }
            throw new InvalidOperationException(
                $"Operator {nameof(MudColor)}(): Invalid {nameof(colorString)}.");
        }

        public static MudColor ToMudColor(this MudBlazor.Color color, MudTheme theme, bool isDarkMode)
        {
            Palette palette = isDarkMode ? theme.PaletteDark : theme.PaletteLight;

            return color switch
            {
                MudBlazor.Color.Primary => palette.Primary,
                MudBlazor.Color.Secondary => palette.Secondary,
                MudBlazor.Color.Tertiary => palette.Tertiary,
                MudBlazor.Color.Info => palette.Info,
                MudBlazor.Color.Success => palette.Success,
                MudBlazor.Color.Warning => palette.Warning,
                MudBlazor.Color.Error => palette.Error,
                MudBlazor.Color.Dark => palette.Dark,
                MudBlazor.Color.Surface => palette.Surface,
                MudBlazor.Color.Inherit => palette.Primary,
                MudBlazor.Color.Default => palette.Surface,
                MudBlazor.Color.Transparent => new MudColor(0, 0, 0, 0),
                _ => new MudColor("#FFFFFF")
            };
        }

        public static readonly MudTheme DefaultTheme = new()
        {
            PaletteLight = new PaletteLight()
            {
                Black = "rgba(89,74,226,1)",
                White = "rgba(255,255,255,1)",
                Primary = "rgba(89,74,226,1)",
                PrimaryContrastText = "rgba(255,255,255,1)",
                Secondary = "rgba(255,64,129,1)",
                SecondaryContrastText = "rgba(255,255,255,1)",
                Tertiary = "rgba(30,200,165,1)",
                TertiaryContrastText = "rgba(255,255,255,1)",
                Info = "rgba(33,150,243,1)",
                InfoContrastText = "rgba(255,255,255,1)",
                Success = "rgba(0,200,83,1)",
                SuccessContrastText = "rgba(255,255,255,1)",
                Warning = "rgba(255,152,0,1)",
                WarningContrastText = "rgba(255,255,255,1)",
                Error = "rgba(244,67,54,1)",
                ErrorContrastText = "rgba(255,255,255,1)",
                Dark = "rgba(66,66,66,1)",
                DarkContrastText = "rgba(255,255,255,1)",
                TextPrimary = "rgba(66,66,66,1)",
                TextSecondary = "rgba(0,0,0,0.5372549019607843)",
                TextDisabled = "rgba(0,0,0,0.3764705882352941)",
                ActionDefault = "rgba(0,0,0,0.5372549019607843)",
                ActionDisabled = "rgba(0,0,0,0.25882352941176473)",
                ActionDisabledBackground = "rgba(0,0,0,0.11764705882352941)",
                Background = "rgba(255,255,255,1)",
                BackgroundGray = "rgba(245,245,245,1)",
                Surface = "rgba(255,255,255,1)",
                DrawerBackground = "rgba(255,255,255,1)",
                DrawerText = "rgba(66,66,66,1)",
                DrawerIcon = "rgba(97,97,97,1)",
                AppbarBackground = "rgba(89,74,226,1)",
                AppbarText = "rgba(255,255,255,1)",
                LinesDefault = "rgba(0,0,0,0.11764705882352941)",
                LinesInputs = "rgba(189,189,189,1)",
                TableLines = "rgba(224,224,224,1)",
                TableStriped = "rgba(0,0,0,0.0196078431372549)",
                TableHover = "rgba(0,0,0,0.0392156862745098)",
                Divider = "rgba(224,224,224,1)",
                DividerLight = "rgba(0,0,0,0.8)",
                PrimaryDarken = "rgb(62,44,221)",
                PrimaryLighten = "rgb(118,106,231)",
                SecondaryDarken = "rgb(255,31,105)",
                SecondaryLighten = "rgb(255,102,153)",
                TertiaryDarken = "rgb(25,169,140)",
                TertiaryLighten = "rgb(42,223,187)",
                InfoDarken = "rgb(12,128,223)",
                InfoLighten = "rgb(71,167,245)",
                SuccessDarken = "rgb(0,163,68)",
                SuccessLighten = "rgb(0,235,98)",
                WarningDarken = "rgb(214,129,0)",
                WarningLighten = "rgb(255,167,36)",
                ErrorDarken = "rgb(242,28,13)",
                ErrorLighten = "rgb(246,96,85)",
                DarkDarken = "rgb(46,46,46)",
                DarkLighten = "rgb(87,87,87)",
                HoverOpacity = 0.06,
                RippleOpacity = 0.1,
                RippleOpacitySecondary = 0.2,
                GrayDefault = "#9E9E9E",
                GrayLight = "#BDBDBD",
                GrayLighter = "#E0E0E0",
                GrayDark = "#757575",
                GrayDarker = "#616161",
                OverlayDark = "rgba(33,33,33,0.4980392156862745)",
                OverlayLight = "rgba(255,255,255,0.4980392156862745)",
            },
            PaletteDark = new PaletteDark()
            {
                Black = "rgba(39,39,47,1)",
                Primary = "rgba(119,107,231,1)",
                Info = "rgba(50,153,255,1)",
                Success = "rgba(11,186,131,1)",
                Warning = "rgba(255,168,0,1)",
                Error = "rgba(246,78,98,1)",
                Dark = "rgba(39,39,47,1)",
                TextPrimary = "rgba(255,255,255,0.6980392156862745)",
                TextSecondary = "rgba(255,255,255,0.4980392156862745)",
                TextDisabled = "rgba(255,255,255,0.2)",
                ActionDefault = "rgba(173,173,177,1)",
                ActionDisabled = "rgba(255,255,255,0.25882352941176473)",
                ActionDisabledBackground = "rgba(255,255,255,0.11764705882352941)",
                Background = "rgba(50,51,61,1)",
                BackgroundGray = "rgba(39,39,47,1)",
                Surface = "rgba(55,55,64,1)",
                DrawerBackground = "rgba(39,39,47,1)",
                DrawerText = "rgba(255,255,255,0.4980392156862745)",
                DrawerIcon = "rgba(255,255,255,0.4980392156862745)",
                AppbarBackground = "rgba(39,39,47,1)",
                AppbarText = "rgba(255,255,255,0.6980392156862745)",
                LinesDefault = "rgba(255,255,255,0.11764705882352941)",
                LinesInputs = "rgba(255,255,255,0.2980392156862745)",
                TableLines = "rgba(255,255,255,0.11764705882352941)",
                TableStriped = "rgba(255,255,255,0.2)",
                Divider = "rgba(255,255,255,0.11764705882352941)",
                DividerLight = "rgba(255,255,255,0.058823529411764705)",
                PrimaryDarken = "rgb(90,75,226)",
                PrimaryLighten = "rgb(151,141,236)",
                InfoDarken = "rgb(10,133,255)",
                InfoLighten = "rgb(92,173,255)",
                SuccessDarken = "rgb(9,154,108)",
                SuccessLighten = "rgb(13,222,156)",
                WarningDarken = "rgb(214,143,0)",
                WarningLighten = "rgb(255,182,36)",
                ErrorDarken = "rgb(244,47,70)",
                ErrorLighten = "rgb(248,119,134)",
                DarkDarken = "rgb(23,23,28)",
                DarkLighten = "rgb(56,56,67)",
            },
            LayoutProperties = new LayoutProperties()
            {
                DefaultBorderRadius = "4px",
                DrawerMiniWidthLeft = "56px",
                DrawerMiniWidthRight = "56px",
                DrawerWidthLeft = "240px",
                DrawerWidthRight = "240px",
                AppbarHeight = "64px",
            },
            Typography = new Typography()
            {
                Default = new DefaultTypography
                {
                    FontFamily = ["Roboto", "Helvetica", "Arial", "sans-serif"],
                    FontWeight = "400",
                    FontSize = ".875rem",
                    LineHeight = "1.43",
                    LetterSpacing = ".01071em",
                    TextTransform = "none",
                },
                H1 = new H1Typography
                {
                    FontWeight = "300",
                    FontSize = "6rem",
                    LineHeight = "1.167",
                    LetterSpacing = "-.01562em",
                    TextTransform = "none",
                },
                H2 = new H2Typography
                {
                    FontWeight = "300",
                    FontSize = "3.75rem",
                    LineHeight = "1.2",
                    LetterSpacing = "-.00833em",
                    TextTransform = "none",
                },
                H3 = new H3Typography
                {
                    FontWeight = "400",
                    FontSize = "3rem",
                    LineHeight = "1.167",
                    LetterSpacing = "0",
                    TextTransform = "none",
                },
                H4 = new H4Typography
                {
                    FontWeight = "400",
                    FontSize = "2.125rem",
                    LineHeight = "1.235",
                    LetterSpacing = ".00735em",
                    TextTransform = "none",
                },
                H5 = new H5Typography
                {
                    FontWeight = "400",
                    FontSize = "1.5rem",
                    LineHeight = "1.334",
                    LetterSpacing = "0",
                    TextTransform = "none",
                },
                H6 = new H6Typography
                {
                    FontWeight = "500",
                    FontSize = "1.25rem",
                    LineHeight = "1.6",
                    LetterSpacing = ".0075em",
                    TextTransform = "none",
                },
                Subtitle1 = new Subtitle1Typography
                {
                    FontWeight = "400",
                    FontSize = "1rem",
                    LineHeight = "1.75",
                    LetterSpacing = ".00938em",
                    TextTransform = "none",
                },
                Subtitle2 = new Subtitle2Typography
                {
                    FontWeight = "500",
                    FontSize = ".875rem",
                    LineHeight = "1.57",
                    LetterSpacing = ".00714em",
                    TextTransform = "none",
                },
                Body1 = new Body1Typography
                {
                    FontWeight = "400",
                    FontSize = "1rem",
                    LineHeight = "1.5",
                    LetterSpacing = ".00938em",
                    TextTransform = "none",
                },
                Body2 = new Body2Typography
                {
                    FontWeight = "400",
                    FontSize = ".875rem",
                    LineHeight = "1.43",
                    LetterSpacing = ".01071em",
                    TextTransform = "none",
                },
                Button = new ButtonTypography
                {
                    FontWeight = "500",
                    FontSize = ".875rem",
                    LineHeight = "1.75",
                    LetterSpacing = ".02857em",
                    TextTransform = "uppercase",
                },
                Caption = new CaptionTypography
                {
                    FontWeight = "400",
                    FontSize = ".75rem",
                    LineHeight = "1.66",
                    LetterSpacing = ".03333em",
                    TextTransform = "none",
                },
                Overline = new OverlineTypography
                {
                    FontWeight = "400",
                    FontSize = ".75rem",
                    LineHeight = "2.66",
                    LetterSpacing = ".08333em",
                    TextTransform = "none",
                },
            },
            ZIndex = new ZIndex()
            {
                Drawer = 1100,
                Popover = 1200,
                AppBar = 1300,
                Dialog = 1400,
                Snackbar = 1500,
                Tooltip = 1600,
            },
        };

        /// <summary>
        /// Purple Rain: purple-on-cool-neutrals (light) and deep violet/charcoal (dark).
        /// Based on DefaultTheme; changes colors only.
        /// </summary>
        public static MudTheme PurpleRainTheme() => CreateFromDefault(
            light: p =>
            {
                // Core
                p.Black = "rgba(26,22,34,1)";
                p.White = "rgba(255,255,255,1)";

                // Purples (nuanced, readable)
                p.Primary = "rgba(107,52,219,1)";               // royal violet
                p.PrimaryContrastText = "rgba(255,255,255,1)";

                //p.Secondary = "rgba(147,77,255,1)";             // electric lavender
                p.Secondary = "rgba(107,52,219,1)";               // royal violet
                p.SecondaryContrastText = "rgba(255,255,255,1)";

                //p.Tertiary = "rgba(79,37,162,1)";               // deep amethyst
                p.Tertiary = "rgba(107,52,219,1)";               // royal violet
                p.TertiaryContrastText = "rgba(255,255,255,1)";

                // Semantic (cohesive)
                //p.Info = "rgba(123,84,255,1)";                  // periwinkle-violet
                p.InfoContrastText = "rgba(255,255,255,1)";
                //p.Success = "rgba(22,163,74,1)";
                p.SuccessContrastText = "rgba(255,255,255,1)";
                //p.Warning = "rgba(245,158,11,1)";
                p.WarningContrastText = "rgba(255,255,255,1)";
                //p.Error = "rgba(220,38,38,1)";
                p.ErrorContrastText = "rgba(255,255,255,1)";

                // Text & actions
                p.TextPrimary = "rgba(26,22,34,1)";
                p.TextSecondary = "rgba(26,22,34,0.62)";
                p.TextDisabled = "rgba(26,22,34,0.38)";
                p.ActionDefault = "rgba(26,22,34,0.60)";
                p.ActionDisabled = "rgba(26,22,34,0.26)";
                p.ActionDisabledBackground = "rgba(26,22,34,0.12)";

                // Surfaces (cool lavender-tinted neutrals)
                p.Background = "rgba(252,250,255,1)";           // lavender mist
                p.BackgroundGray = "rgba(245,242,252,1)";       // cool tint
                //p.Surface = "rgba(255,255,255,1)";
                p.Surface = "rgba(245,242,252,1)";

                // Navigation chrome
                //p.DrawerBackground = "rgba(255,255,255,1)";
                p.DrawerBackground = "rgba(245,242,252,1)";
                p.DrawerText = "rgba(26,22,34,1)";
                p.DrawerIcon = "rgba(82,74,100,1)";

                p.AppbarBackground = "rgba(107,52,219,1)";
                p.AppbarText = "rgba(255,255,255,1)";

                // Lines / dividers / tables (subtle purple tint)
                p.LinesDefault = "rgba(26,22,34,0.10)";
                p.LinesInputs = "rgba(186,173,219,1)";
                p.Divider = "rgba(228,222,242,1)";
                p.DividerLight = "rgba(26,22,34,0.80)";
                p.TableLines = "rgba(228,222,242,1)";
                p.TableStriped = "rgba(107,52,219,0.03)";
                p.TableHover = "rgba(107,52,219,0.06)";

                // Lighten/Darken ramps
                p.PrimaryDarken = "rgb(86,38,187)";
                p.PrimaryLighten = "rgb(138,90,237)";
                p.SecondaryDarken = "rgb(126,60,230)";
                p.SecondaryLighten = "rgb(170,120,255)";
                p.TertiaryDarken = "rgb(63,28,132)";
                p.TertiaryLighten = "rgb(110,70,190)";

                p.InfoDarken = "rgb(98,62,226)";
                p.InfoLighten = "rgb(160,140,255)";
                p.ErrorDarken = "rgb(185,28,28)";
                p.ErrorLighten = "rgb(248,113,113)";

                // Keep Default's dark lane & overlays intact-ish
                p.Dark = "rgba(66,66,66,1)";
                p.DarkContrastText = "rgba(255,255,255,1)";
                p.DarkDarken = "rgb(46,46,46)";
                p.DarkLighten = "rgb(87,87,87)";

                p.GrayDefault = "#9E9E9E";
                p.GrayLight = "#BDBDBD";
                p.GrayLighter = "#E0E0E0";
                p.GrayDark = "#757575";
                p.GrayDarker = "#616161";

                p.OverlayDark = "rgba(33,33,33,0.50)";
                p.OverlayLight = "rgba(255,255,255,0.50)";
            },
            dark: p =>
            {
                // Base: deep violet charcoal
                p.Black = "rgba(16,12,22,1)";
                p.Dark = "rgba(16,12,22,1)";

                // Consistent: Primary/Secondary/Tertiary are purple nuances
                //p.Primary = "rgba(186,140,255,1)";              // luminous lavender
                p.Primary = "rgba(142,84,255,1)";              // vivid amethyst (tertiary)
                //p.Secondary = "rgba(216,180,254,1)";            // soft lilac (secondary)
                p.Secondary = "rgba(142,84,255,1)";              // vivid amethyst (tertiary)
                p.Tertiary = "rgba(142,84,255,1)";              // vivid amethyst (tertiary)

                // Semantic aligned
                //p.Info = "rgba(216,180,254,1)";                 // align with Secondary
                //p.Success = "rgba(34,197,94,1)";
                //p.Warning = "rgba(245,158,11,1)";
                //p.Error = "rgba(255,92,114,1)";                 // keep default-ish error for clarity

                // Text/actions
                p.TextPrimary = "rgba(255,255,255,0.82)";
                p.TextSecondary = "rgba(255,255,255,0.58)";
                p.TextDisabled = "rgba(255,255,255,0.24)";
                p.ActionDefault = "rgba(255,255,255,0.72)";
                p.ActionDisabled = "rgba(255,255,255,0.26)";
                p.ActionDisabledBackground = "rgba(255,255,255,0.12)";

                // Backgrounds/surfaces (violet-tinted)
                p.Background = "rgba(20,16,28,1)";
                p.BackgroundGray = "rgba(16,12,22,1)";
                p.Surface = "rgba(30,24,42,1)";
                p.DrawerBackground = "rgba(16,12,22,1)";
                p.DrawerText = "rgba(255,255,255,0.62)";
                p.DrawerIcon = "rgba(255,255,255,0.62)";

                p.AppbarBackground = "rgba(16,12,22,1)";
                p.AppbarText = "rgba(255,255,255,0.85)";

                // Lines / dividers
                p.LinesDefault = "rgba(255,255,255,0.10)";
                p.LinesInputs = "rgba(255,255,255,0.26)";
                p.Divider = "rgba(255,255,255,0.10)";
                p.DividerLight = "rgba(255,255,255,0.05)";
                p.TableLines = "rgba(255,255,255,0.10)";
                p.TableStriped = "rgba(255,255,255,0.06)";

                // Ramps for purple accents
                p.PrimaryDarken = "rgb(162,108,255)";
                p.PrimaryLighten = "rgb(214,178,255)";

                // PaletteDark has no Secondary*/Tertiary* ramps; reuse lanes:
                // Info = “secondary lane”, Error = “tertiary lane” ramps (keeps theme tooling consistent).
                p.InfoDarken = "rgb(191,132,255)";
                p.InfoLighten = "rgb(233,213,255)";

                p.ErrorDarken = "rgb(142,84,255)";
                p.ErrorLighten = "rgb(216,180,254)";

                // Keep remaining ramps sane
                p.SuccessDarken = "rgb(22,163,74)";
                p.SuccessLighten = "rgb(74,222,128)";
                p.WarningDarken = "rgb(217,119,6)";
                p.WarningLighten = "rgb(252,211,77)";

                p.DarkDarken = "rgb(8,6,12)";
                p.DarkLighten = "rgb(44,36,62)";
            });

        /// <summary>
        /// Red velvet: red-on-warm-neutrals (light) and deep burgundy/charcoal (dark).
        /// Based on DefaultTheme; changes colors only.
        /// </summary>
        public static MudTheme RedVelvetTheme() => CreateFromDefault(
            light: p =>
            {
                p.Black = "rgba(34,24,24,1)";
                p.White = "rgba(255,255,255,1)";

                p.Primary = "rgba(170,28,50,1)";
                p.PrimaryContrastText = "rgba(255,255,255,1)";
                //p.Secondary = "rgba(205,47,78,1)";
                p.Secondary = "rgba(170,28,50,1)";
                p.SecondaryContrastText = "rgba(255,255,255,1)";
                //p.Tertiary = "rgba(124,24,40,1)";
                p.Tertiary = "rgba(170,28,50,1)";
                p.TertiaryContrastText = "rgba(255,255,255,1)";

                //p.Info = "rgba(156,44,62,1)";
                p.InfoContrastText = "rgba(255,255,255,1)";
                //p.Success = "rgba(22,163,74,1)";
                p.SuccessContrastText = "rgba(255,255,255,1)";
                //p.Warning = "rgba(245,158,11,1)";
                p.WarningContrastText = "rgba(255,255,255,1)";
                //p.Error = "rgba(185,28,28,1)";
                p.ErrorContrastText = "rgba(255,255,255,1)";

                p.TextPrimary = "rgba(34,24,24,1)";
                p.TextSecondary = "rgba(34,24,24,0.62)";
                p.TextDisabled = "rgba(34,24,24,0.38)";
                p.ActionDefault = "rgba(34,24,24,0.60)";
                p.ActionDisabled = "rgba(34,24,24,0.26)";
                p.ActionDisabledBackground = "rgba(34,24,24,0.12)";

                p.Background = "rgba(255,248,249,1)";
                p.BackgroundGray = "rgba(252,239,242,1)";
                //p.Surface = "rgba(255,255,255,1)";
                p.Surface = "rgba(252,239,242,1)";

                //p.DrawerBackground = "rgba(255,255,255,1)";
                p.DrawerBackground = "rgba(252,239,242,1)";
                p.DrawerText = "rgba(34,24,24,1)";
                p.DrawerIcon = "rgba(90,58,62,1)";

                p.AppbarBackground = "rgba(170,28,50,1)";
                p.AppbarText = "rgba(255,255,255,1)";

                p.LinesDefault = "rgba(34,24,24,0.10)";
                p.LinesInputs = "rgba(196,157,165,1)";
                p.Divider = "rgba(233,210,215,1)";
                p.DividerLight = "rgba(34,24,24,0.80)";
                p.TableLines = "rgba(233,210,215,1)";
                p.TableStriped = "rgba(170,28,50,0.03)";
                p.TableHover = "rgba(170,28,50,0.06)";

                p.PrimaryDarken = "rgb(139,18,38)";
                p.PrimaryLighten = "rgb(214,64,88)";
                p.SecondaryDarken = "rgb(175,36,62)";
                p.SecondaryLighten = "rgb(232,90,112)";
                p.TertiaryDarken = "rgb(95,16,29)";
                p.TertiaryLighten = "rgb(163,42,62)";

                p.InfoDarken = "rgb(128,32,48)";
                p.InfoLighten = "rgb(196,78,96)";
                p.ErrorDarken = "rgb(153,27,27)";
                p.ErrorLighten = "rgb(248,113,113)";

                p.Dark = "rgba(66,66,66,1)";
                p.DarkContrastText = "rgba(255,255,255,1)";
                p.DarkDarken = "rgb(46,46,46)";
                p.DarkLighten = "rgb(87,87,87)";

                p.GrayDefault = "#9E9E9E";
                p.GrayLight = "#BDBDBD";
                p.GrayLighter = "#E0E0E0";
                p.GrayDark = "#757575";
                p.GrayDarker = "#616161";

                p.OverlayDark = "rgba(33,33,33,0.50)";
                p.OverlayLight = "rgba(255,255,255,0.50)";
            },
            dark: p =>
            {
                // Base
                p.Black = "rgba(18,12,14,1)";
                p.Dark = "rgba(18,12,14,1)";

                // Keep the theme consistent: Primary/Secondary/Tertiary are all red nuances
                p.Primary = "rgba(255,114,136,1)";              // crimson rose (main accent)
                //p.Secondary = "rgba(255,153,170,1)";            // softer blush (secondary)
                p.Secondary = "rgba(255,114,136,1)";              // crimson rose (main accent)
                //p.Tertiary = "rgba(214,78,96,1)";               // deeper ruby (tertiary)
                p.Tertiary = "rgba(255,114,136,1)";              // crimson rose (main accent)

                // Mud's PaletteDark doesn't expose contrast text properties, so ensure
                // the chosen values remain readable against dark surfaces.

                // Semantic colors (cohesive, still readable)
                //p.Info = "rgba(255,153,170,1)";                 // align with Secondary
                //p.Success = "rgba(34,197,94,1)";
                //p.Warning = "rgba(245,158,11,1)";
                //p.Error = "rgba(255,92,114,1)";

                // Text/actions
                p.TextPrimary = "rgba(255,255,255,0.82)";
                p.TextSecondary = "rgba(255,255,255,0.58)";
                p.TextDisabled = "rgba(255,255,255,0.24)";
                p.ActionDefault = "rgba(255,255,255,0.72)";
                p.ActionDisabled = "rgba(255,255,255,0.26)";
                p.ActionDisabledBackground = "rgba(255,255,255,0.12)";

                // Backgrounds/surfaces
                p.Background = "rgba(24,16,18,1)";
                p.BackgroundGray = "rgba(18,12,14,1)";
                p.Surface = "rgba(36,24,28,1)";
                p.DrawerBackground = "rgba(18,12,14,1)";
                p.DrawerText = "rgba(255,255,255,0.62)";
                p.DrawerIcon = "rgba(255,255,255,0.62)";

                p.AppbarBackground = "rgba(18,12,14,1)";
                p.AppbarText = "rgba(255,255,255,0.85)";

                // Lines / dividers
                p.LinesDefault = "rgba(255,255,255,0.10)";
                p.LinesInputs = "rgba(255,255,255,0.26)";
                p.Divider = "rgba(255,255,255,0.10)";
                p.DividerLight = "rgba(255,255,255,0.05)";
                p.TableLines = "rgba(255,255,255,0.10)";
                p.TableStriped = "rgba(255,255,255,0.06)";

                // Ramps for the red accents
                p.PrimaryDarken = "rgb(255,92,114)";
                p.PrimaryLighten = "rgb(255,156,172)";

                // Map secondary/tertiary ramps into available dark slots (PaletteDark has no Secondary*/Tertiary*)
                // Use Info as the “secondary lane” and Error as the “tertiary lane” for ramps.
                p.InfoDarken = "rgb(255,114,136)";
                p.InfoLighten = "rgb(255,193,203)";

                p.ErrorDarken = "rgb(214,78,96)";
                p.ErrorLighten = "rgb(255,153,170)";

                // Keep remaining ramps reasonable
                p.SuccessDarken = "rgb(22,163,74)";
                p.SuccessLighten = "rgb(74,222,128)";
                p.WarningDarken = "rgb(217,119,6)";
                p.WarningLighten = "rgb(252,211,77)";

                p.DarkDarken = "rgb(9,7,8)";
                p.DarkLighten = "rgb(54,38,44)";
            });

        /// <summary>
        /// Evergreen: green-on-soft natural neutrals (light) and deep forest/charcoal (dark).
        /// Based on DefaultTheme; changes colors only.
        /// </summary>
        public static MudTheme GreenRiverTheme() => CreateFromDefault(
            light: p =>
            {
                // Core
                p.Black = "rgba(18,32,24,1)";
                p.White = "rgba(255,255,255,1)";

                // Greens (nuanced, readable)
                p.Primary = "rgba(18,128,84,1)";                // evergreen
                p.PrimaryContrastText = "rgba(255,255,255,1)";

                //p.Secondary = "rgba(34,162,110,1)";             // fresh pine
                p.Secondary = "rgba(18,128,84,1)";                // evergreen
                p.SecondaryContrastText = "rgba(255,255,255,1)";

                //p.Tertiary = "rgba(12,92,62,1)";                // deep spruce
                p.Tertiary = "rgba(18,128,84,1)";                // evergreen
                p.TertiaryContrastText = "rgba(255,255,255,1)";

                // Semantic (cohesive)
                //p.Info = "rgba(22,140,96,1)";
                p.InfoContrastText = "rgba(255,255,255,1)";
                //p.Success = "rgba(16,140,80,1)";                // keep success green but aligned
                p.SuccessContrastText = "rgba(255,255,255,1)";
                //p.Warning = "rgba(245,158,11,1)";
                p.WarningContrastText = "rgba(255,255,255,1)";
                //p.Error = "rgba(220,38,38,1)";
                p.ErrorContrastText = "rgba(255,255,255,1)";

                // Text & actions
                p.TextPrimary = "rgba(18,32,24,1)";
                p.TextSecondary = "rgba(18,32,24,0.62)";
                p.TextDisabled = "rgba(18,32,24,0.38)";
                p.ActionDefault = "rgba(18,32,24,0.60)";
                p.ActionDisabled = "rgba(18,32,24,0.26)";
                p.ActionDisabledBackground = "rgba(18,32,24,0.12)";

                // Surfaces (subtle green-tinted neutrals)
                p.Background = "rgba(248,252,249,1)";           // misty green-white
                p.BackgroundGray = "rgba(238,246,241,1)";       // soft sage tint
                //p.Surface = "rgba(255,255,255,1)";
                p.Surface = "rgba(238,246,241,1)";

                // Navigation chrome
                //.DrawerBackground = "rgba(255,255,255,1)";
                p.DrawerBackground = "rgba(238,246,241,1)";
                p.DrawerText = "rgba(18,32,24,1)";
                p.DrawerIcon = "rgba(64,90,76,1)";

                p.AppbarBackground = "rgba(18,128,84,1)";
                p.AppbarText = "rgba(255,255,255,1)";

                // Lines / dividers / tables (subtle green tint)
                p.LinesDefault = "rgba(18,32,24,0.10)";
                p.LinesInputs = "rgba(160,198,178,1)";
                p.Divider = "rgba(214,232,222,1)";
                p.DividerLight = "rgba(18,32,24,0.80)";
                p.TableLines = "rgba(214,232,222,1)";
                p.TableStriped = "rgba(18,128,84,0.03)";
                p.TableHover = "rgba(18,128,84,0.06)";

                // Lighten/Darken ramps
                p.PrimaryDarken = "rgb(12,104,68)";
                p.PrimaryLighten = "rgb(45,171,122)";
                p.SecondaryDarken = "rgb(22,136,92)";
                p.SecondaryLighten = "rgb(74,200,152)";
                p.TertiaryDarken = "rgb(8,72,48)";
                p.TertiaryLighten = "rgb(28,124,88)";

                p.InfoDarken = "rgb(16,116,80)";
                p.InfoLighten = "rgb(76,196,150)";
                p.ErrorDarken = "rgb(185,28,28)";
                p.ErrorLighten = "rgb(248,113,113)";

                // Keep Default's dark lane & overlays
                p.Dark = "rgba(66,66,66,1)";
                p.DarkContrastText = "rgba(255,255,255,1)";
                p.DarkDarken = "rgb(46,46,46)";
                p.DarkLighten = "rgb(87,87,87)";

                p.GrayDefault = "#9E9E9E";
                p.GrayLight = "#BDBDBD";
                p.GrayLighter = "#E0E0E0";
                p.GrayDark = "#757575";
                p.GrayDarker = "#616161";

                p.OverlayDark = "rgba(33,33,33,0.50)";
                p.OverlayLight = "rgba(255,255,255,0.50)";
            },
            dark: p =>
            {
                // Base: deep forest charcoal
                p.Black = "rgba(10,18,14,1)";
                p.Dark = "rgba(10,18,14,1)";

                // Consistent: Primary/Secondary/Tertiary are green nuances
                //p.Primary = "rgba(110,231,183,1)";              // luminous mint-green
                p.Primary = "rgba(34,197,94,1)";               // vivid emerald (tertiary)
                //p.Secondary = "rgba(167,243,208,1)";            // soft seafoam (secondary)
                p.Secondary = "rgba(34,197,94,1)";               // vivid emerald (tertiary)
                p.Tertiary = "rgba(34,197,94,1)";               // vivid emerald (tertiary)

                // Semantic aligned
                //p.Info = "rgba(167,243,208,1)";                 // align with Secondary
                //p.Success = "rgba(110,231,183,1)";              // aligned with Primary
                //p.Warning = "rgba(245,158,11,1)";
                //p.Error = "rgba(255,92,114,1)";                 // keep clear error

                // Text/actions
                p.TextPrimary = "rgba(255,255,255,0.82)";
                p.TextSecondary = "rgba(255,255,255,0.58)";
                p.TextDisabled = "rgba(255,255,255,0.24)";
                p.ActionDefault = "rgba(255,255,255,0.72)";
                p.ActionDisabled = "rgba(255,255,255,0.26)";
                p.ActionDisabledBackground = "rgba(255,255,255,0.12)";

                // Backgrounds/surfaces (green-tinted)
                p.Background = "rgba(14,22,18,1)";
                p.BackgroundGray = "rgba(10,18,14,1)";
                p.Surface = "rgba(22,34,28,1)";
                p.DrawerBackground = "rgba(10,18,14,1)";
                p.DrawerText = "rgba(255,255,255,0.62)";
                p.DrawerIcon = "rgba(255,255,255,0.62)";

                p.AppbarBackground = "rgba(10,18,14,1)";
                p.AppbarText = "rgba(255,255,255,0.85)";

                // Lines / dividers
                p.LinesDefault = "rgba(255,255,255,0.10)";
                p.LinesInputs = "rgba(255,255,255,0.26)";
                p.Divider = "rgba(255,255,255,0.10)";
                p.DividerLight = "rgba(255,255,255,0.05)";
                p.TableLines = "rgba(255,255,255,0.10)";
                p.TableStriped = "rgba(255,255,255,0.06)";

                // Ramps for green accents
                p.PrimaryDarken = "rgb(52,211,153)";
                p.PrimaryLighten = "rgb(167,243,208)";

                // PaletteDark has no Secondary*/Tertiary* ramps; reuse lanes:
                // Info = “secondary lane”, Error = “tertiary lane” ramps.
                p.InfoDarken = "rgb(74,222,128)";
                p.InfoLighten = "rgb(209,250,229)";

                p.ErrorDarken = "rgb(34,197,94)";              // tertiary darker
                p.ErrorLighten = "rgb(167,243,208)";           // tertiary lighter

                // Remaining ramps
                p.SuccessDarken = "rgb(16,185,129)";
                p.SuccessLighten = "rgb(110,231,183)";
                p.WarningDarken = "rgb(217,119,6)";
                p.WarningLighten = "rgb(252,211,77)";
                p.Error = "rgba(255,92,114,1)";
                p.ErrorDarken = "rgb(34,197,94)";
                p.ErrorLighten = "rgb(167,243,208)";

                p.DarkDarken = "rgb(4,8,6)";
                p.DarkLighten = "rgb(34,52,42)";
            });

        /// <summary>
        /// Teal Tea: teal-on-cool neutrals (light) and deep teal/charcoal (dark).
        /// Based on DefaultTheme; changes colors only.
        /// </summary>
        public static MudTheme AqualungTheme() => CreateFromDefault(
            light: p =>
            {
                // Core
                p.Black = "rgba(20,32,32,1)";
                p.White = "rgba(255,255,255,1)";

                // Teals (nuanced, calm, readable)
                p.Primary = "rgba(16,120,126,1)";               // classic teal
                p.PrimaryContrastText = "rgba(255,255,255,1)";

                //p.Secondary = "rgba(28,160,166,1)";             // fresh teal
                p.Secondary = "rgba(16,120,126,1)";               // classic teal
                p.SecondaryContrastText = "rgba(255,255,255,1)";

                //p.Tertiary = "rgba(10,86,90,1)";                // deep teal
                p.Tertiary = "rgba(16,120,126,1)";               // classic teal
                p.TertiaryContrastText = "rgba(255,255,255,1)";

                // Semantic (cohesive)
                //p.Info = "rgba(22,140,146,1)";
                p.InfoContrastText = "rgba(255,255,255,1)";
                //p.Success = "rgba(22,163,74,1)";
                p.SuccessContrastText = "rgba(255,255,255,1)";
                //p.Warning = "rgba(245,158,11,1)";
                p.WarningContrastText = "rgba(255,255,255,1)";
                //p.Error = "rgba(220,38,38,1)";
                p.ErrorContrastText = "rgba(255,255,255,1)";

                // Text & actions
                p.TextPrimary = "rgba(20,32,32,1)";
                p.TextSecondary = "rgba(20,32,32,0.62)";
                p.TextDisabled = "rgba(20,32,32,0.38)";
                p.ActionDefault = "rgba(20,32,32,0.60)";
                p.ActionDisabled = "rgba(20,32,32,0.26)";
                p.ActionDisabledBackground = "rgba(20,32,32,0.12)";

                // Surfaces (soft tea-tinted neutrals)
                p.Background = "rgba(248,252,252,1)";           // pale mint-tea
                p.BackgroundGray = "rgba(236,246,246,1)";       // cool gray-teal
                //p.Surface = "rgba(255,255,255,1)";
                p.Surface = "rgba(236,246,246,1)";       // cool gray-teal

                // Navigation chrome
                //p.DrawerBackground = "rgba(255,255,255,1)";
                p.DrawerBackground = "rgba(236,246,246,1)";
                p.DrawerText = "rgba(20,32,32,1)";
                p.DrawerIcon = "rgba(72,96,96,1)";

                p.AppbarBackground = "rgba(16,120,126,1)";
                p.AppbarText = "rgba(255,255,255,1)";

                // Lines / dividers / tables (subtle teal tint)
                p.LinesDefault = "rgba(20,32,32,0.10)";
                p.LinesInputs = "rgba(156,196,198,1)";
                p.Divider = "rgba(210,232,232,1)";
                p.DividerLight = "rgba(20,32,32,0.80)";
                p.TableLines = "rgba(210,232,232,1)";
                p.TableStriped = "rgba(16,120,126,0.03)";
                p.TableHover = "rgba(16,120,126,0.06)";

                // Lighten/Darken ramps
                p.PrimaryDarken = "rgb(12,96,102)";
                p.PrimaryLighten = "rgb(46,176,182)";
                p.SecondaryDarken = "rgb(22,136,142)";
                p.SecondaryLighten = "rgb(78,210,216)";
                p.TertiaryDarken = "rgb(6,68,72)";
                p.TertiaryLighten = "rgb(32,128,132)";

                p.InfoDarken = "rgb(16,116,120)";
                p.InfoLighten = "rgb(86,206,210)";
                p.ErrorDarken = "rgb(185,28,28)";
                p.ErrorLighten = "rgb(248,113,113)";

                // Keep Default's dark lane & overlays
                p.Dark = "rgba(66,66,66,1)";
                p.DarkContrastText = "rgba(255,255,255,1)";
                p.DarkDarken = "rgb(46,46,46)";
                p.DarkLighten = "rgb(87,87,87)";

                p.GrayDefault = "#9E9E9E";
                p.GrayLight = "#BDBDBD";
                p.GrayLighter = "#E0E0E0";
                p.GrayDark = "#757575";
                p.GrayDarker = "#616161";

                p.OverlayDark = "rgba(33,33,33,0.50)";
                p.OverlayLight = "rgba(255,255,255,0.50)";
            },
            dark: p =>
            {
                // Base: deep teal charcoal
                p.Black = "rgba(10,18,18,1)";
                p.Dark = "rgba(10,18,18,1)";

                // Consistent: Primary/Secondary/Tertiary are teal nuances
                //p.Primary = "rgba(94,234,212,1)";               // luminous aqua-teal
                //p.Secondary = "rgba(153,246,228,1)";            // soft sea-teal
                p.Primary = "rgba(45,212,191,1)";              // vivid teal
                p.Secondary = "rgba(45,212,191,1)";              // vivid teal
                p.Tertiary = "rgba(45,212,191,1)";              // vivid teal

                // Semantic aligned
                //p.Info = "rgba(153,246,228,1)";                 // align with Secondary
                //p.Success = "rgba(94,234,212,1)";               // align with Primary
                //p.Warning = "rgba(245,158,11,1)";
                //p.Error = "rgba(255,92,114,1)";                 // clear error color

                // Text/actions
                p.TextPrimary = "rgba(255,255,255,0.82)";
                p.TextSecondary = "rgba(255,255,255,0.58)";
                p.TextDisabled = "rgba(255,255,255,0.24)";
                p.ActionDefault = "rgba(255,255,255,0.72)";
                p.ActionDisabled = "rgba(255,255,255,0.26)";
                p.ActionDisabledBackground = "rgba(255,255,255,0.12)";

                // Backgrounds/surfaces (teal-tinted)
                p.Background = "rgba(14,22,22,1)";
                p.BackgroundGray = "rgba(10,18,18,1)";
                p.Surface = "rgba(22,34,34,1)";
                p.DrawerBackground = "rgba(10,18,18,1)";
                p.DrawerText = "rgba(255,255,255,0.62)";
                p.DrawerIcon = "rgba(255,255,255,0.62)";

                p.AppbarBackground = "rgba(10,18,18,1)";
                p.AppbarText = "rgba(255,255,255,0.85)";

                // Lines / dividers
                p.LinesDefault = "rgba(255,255,255,0.10)";
                p.LinesInputs = "rgba(255,255,255,0.26)";
                p.Divider = "rgba(255,255,255,0.10)";
                p.DividerLight = "rgba(255,255,255,0.05)";
                p.TableLines = "rgba(255,255,255,0.10)";
                p.TableStriped = "rgba(255,255,255,0.06)";

                // Ramps for teal accents
                p.PrimaryDarken = "rgb(45,212,191)";
                p.PrimaryLighten = "rgb(153,246,228)";

                // PaletteDark has no Secondary*/Tertiary* ramps; reuse lanes:
                // Info = “secondary lane”, Error = “tertiary lane” ramps.
                p.InfoDarken = "rgb(20,184,166)";
                p.InfoLighten = "rgb(204,251,241)";

                p.ErrorDarken = "rgb(45,212,191)";              // tertiary darker
                p.ErrorLighten = "rgb(153,246,228)";           // tertiary lighter

                // Remaining ramps
                p.SuccessDarken = "rgb(20,184,166)";
                p.SuccessLighten = "rgb(94,234,212)";
                p.WarningDarken = "rgb(217,119,6)";
                p.WarningLighten = "rgb(252,211,77)";

                p.DarkDarken = "rgb(4,8,8)";
                p.DarkLighten = "rgb(34,54,54)";
            });

        /// <summary>
        /// Orange Juice: orange-on-warm neutrals (light) and deep ember/charcoal (dark).
        /// Based on DefaultTheme; changes colors only.
        /// </summary>
        public static MudTheme TangerineTheme() => CreateFromDefault(
            light: p =>
            {
                // Core
                p.Black = "rgba(36,24,16,1)";
                p.White = "rgba(255,255,255,1)";

                // Oranges (nuanced, readable)
                p.Primary = "rgba(234,88,12,1)";                // deep orange
                p.PrimaryContrastText = "rgba(255,255,255,1)";

                //p.Secondary = "rgba(249,115,22,1)";             // bright orange
                p.Secondary = "rgba(234,88,12,1)";                // deep orange
                p.SecondaryContrastText = "rgba(255,255,255,1)";

                //p.Tertiary = "rgba(180,83,9,1)";                // burnt orange
                p.Tertiary = "rgba(234,88,12,1)";                // deep orange
                p.TertiaryContrastText = "rgba(255,255,255,1)";

                // Semantic (cohesive)
                //p.Info = "rgba(234,88,12,1)";
                p.InfoContrastText = "rgba(255,255,255,1)";
                //p.Success = "rgba(22,163,74,1)";
                p.SuccessContrastText = "rgba(255,255,255,1)";
                //p.Warning = "rgba(245,158,11,1)";
                p.WarningContrastText = "rgba(255,255,255,1)";
                //p.Error = "rgba(220,38,38,1)";
                p.ErrorContrastText = "rgba(255,255,255,1)";

                // Text & actions
                p.TextPrimary = "rgba(36,24,16,1)";
                p.TextSecondary = "rgba(36,24,16,0.62)";
                p.TextDisabled = "rgba(36,24,16,0.38)";
                p.ActionDefault = "rgba(36,24,16,0.60)";
                p.ActionDisabled = "rgba(36,24,16,0.26)";
                p.ActionDisabledBackground = "rgba(36,24,16,0.12)";

                // Surfaces (warm “citrus paper”)
                p.Background = "rgba(255,250,245,1)";
                p.BackgroundGray = "rgba(254,240,228,1)";
                //p.Surface = "rgba(255,255,255,1)";
                p.Surface = "rgba(254,240,228,1)";

                // Navigation chrome
                //p.DrawerBackground = "rgba(255,255,255,1)";
                p.DrawerBackground = "rgba(254,240,228,1)";
                p.DrawerText = "rgba(36,24,16,1)";
                p.DrawerIcon = "rgba(112,80,56,1)";

                p.AppbarBackground = "#C1480A";
                p.AppbarText = "rgba(255,255,255,1)";

                // Lines / dividers / tables (subtle orange tint)
                p.LinesDefault = "rgba(36,24,16,0.10)";
                p.LinesInputs = "rgba(210,168,138,1)";
                p.Divider = "rgba(240,220,202,1)";
                p.DividerLight = "rgba(36,24,16,0.80)";
                p.TableLines = "rgba(240,220,202,1)";
                p.TableStriped = "rgba(234,88,12,0.03)";
                p.TableHover = "rgba(234,88,12,0.06)";

                // Lighten/Darken ramps
                p.PrimaryDarken = "rgb(194,65,12)";
                p.PrimaryLighten = "rgb(251,146,60)";
                p.SecondaryDarken = "rgb(234,88,12)";
                p.SecondaryLighten = "rgb(253,186,116)";
                p.TertiaryDarken = "rgb(146,64,14)";
                p.TertiaryLighten = "rgb(217,119,6)";

                p.InfoDarken = "rgb(194,65,12)";
                p.InfoLighten = "rgb(253,186,116)";
                p.ErrorDarken = "rgb(185,28,28)";
                p.ErrorLighten = "rgb(248,113,113)";

                // Keep Default's dark lane & overlays
                p.Dark = "rgba(66,66,66,1)";
                p.DarkContrastText = "rgba(255,255,255,1)";
                p.DarkDarken = "rgb(46,46,46)";
                p.DarkLighten = "rgb(87,87,87)";

                p.GrayDefault = "#9E9E9E";
                p.GrayLight = "#BDBDBD";
                p.GrayLighter = "#E0E0E0";
                p.GrayDark = "#757575";
                p.GrayDarker = "#616161";

                p.OverlayDark = "rgba(33,33,33,0.50)";
                p.OverlayLight = "rgba(255,255,255,0.50)";
            },
            dark: p =>
            {
                // Base: deep ember charcoal
                p.Black = "rgba(18,12,8,1)";
                p.Dark = "rgba(18,12,8,1)";

                // Consistent: Primary/Secondary/Tertiary are orange nuances
                //p.Primary = "rgba(253,186,116,1)";              // soft orange glow
                p.Primary = "rgba(251,146,60,1)";              // vivid orange
                //p.Secondary = "rgba(254,215,170,1)";            // pale peach
                p.Secondary = "rgba(251,146,60,1)";              // vivid orange
                p.Tertiary = "rgba(251,146,60,1)";              // vivid orange

                // Semantic aligned
                //p.Info = "rgba(254,215,170,1)";                 // align with Secondary
                //p.Success = "rgba(253,186,116,1)";              // aligned (neutral success lane)
                //p.Warning = "rgba(245,158,11,1)";
                //p.Error = "rgba(255,92,114,1)";                 // clear error

                // Text/actions
                p.TextPrimary = "rgba(255,255,255,0.82)";
                p.TextSecondary = "rgba(255,255,255,0.58)";
                p.TextDisabled = "rgba(255,255,255,0.24)";
                p.ActionDefault = "rgba(255,255,255,0.72)";
                p.ActionDisabled = "rgba(255,255,255,0.26)";
                p.ActionDisabledBackground = "rgba(255,255,255,0.12)";

                // Backgrounds/surfaces (warm tint)
                p.Background = "rgba(22,16,12,1)";
                p.BackgroundGray = "rgba(18,12,8,1)";
                p.Surface = "rgba(34,24,18,1)";
                p.DrawerBackground = "rgba(18,12,8,1)";
                p.DrawerText = "rgba(255,255,255,0.62)";
                p.DrawerIcon = "rgba(255,255,255,0.62)";

                p.AppbarBackground = "rgba(18,12,8,1)";
                p.AppbarText = "rgba(255,255,255,0.85)";

                // Lines / dividers
                p.LinesDefault = "rgba(255,255,255,0.10)";
                p.LinesInputs = "rgba(255,255,255,0.26)";
                p.Divider = "rgba(255,255,255,0.10)";
                p.DividerLight = "rgba(255,255,255,0.05)";
                p.TableLines = "rgba(255,255,255,0.10)";
                p.TableStriped = "rgba(255,255,255,0.06)";

                // Ramps for orange accents
                p.PrimaryDarken = "rgb(251,146,60)";
                p.PrimaryLighten = "rgb(254,215,170)";

                // PaletteDark has no Secondary*/Tertiary* ramps; reuse lanes:
                // Info = “secondary lane”, Error = “tertiary lane” ramps.
                p.InfoDarken = "rgb(245,158,11)";
                p.InfoLighten = "rgb(255,237,213)";

                p.ErrorDarken = "rgb(251,146,60)";              // tertiary darker
                p.ErrorLighten = "rgb(254,215,170)";            // tertiary lighter

                // Remaining ramps
                p.SuccessDarken = "rgb(245,158,11)";
                p.SuccessLighten = "rgb(253,186,116)";
                p.WarningDarken = "rgb(217,119,6)";
                p.WarningLighten = "rgb(252,211,77)";

                p.DarkDarken = "rgb(8,6,4)";
                p.DarkLighten = "rgb(54,38,28)";
            });

        /// <summary>
        /// Silver Springs: silver/graphite accents on crisp neutrals (light) and refined charcoal (dark).
        /// Based on DefaultTheme; changes colors only.
        /// </summary>
        public static MudTheme GreySkiesTheme() => CreateFromDefault(
            light: p =>
            {
                // Core
                p.Black = "rgba(24,28,33,1)";                   // graphite
                p.White = "rgba(255,255,255,1)";

                // Silver/gray “accents” (use neutrals with enough separation)
                p.Primary = "rgba(96,108,122,1)";              // steel
                p.PrimaryContrastText = "rgba(255,255,255,1)";

                //p.Secondary = "rgba(132,148,165,1)";           // brushed silver
                p.Secondary = "rgba(96,108,122,1)";              // steel
                p.SecondaryContrastText = "rgba(255,255,255,1)";  

                //p.Tertiary = "rgba(70,80,92,1)";               // gunmetal
                p.Tertiary = "rgba(96,108,122,1)";              // steel
                p.TertiaryContrastText = "rgba(255,255,255,1)";

                // Semantic (keep clear)
                //p.Info = "rgba(110,122,136,1)";
                p.InfoContrastText = "rgba(255,255,255,1)";
                //p.Success = "rgba(22,163,74,1)";
                p.SuccessContrastText = "rgba(255,255,255,1)";
                //p.Warning = "rgba(245,158,11,1)";
                p.WarningContrastText = "rgba(255,255,255,1)";
                //p.Error = "rgba(220,38,38,1)";
                p.ErrorContrastText = "rgba(255,255,255,1)";

                // Text & actions
                p.TextPrimary = "rgba(24,28,33,1)";
                p.TextSecondary = "rgba(24,28,33,0.62)";
                p.TextDisabled = "rgba(24,28,33,0.38)";
                p.ActionDefault = "rgba(24,28,33,0.60)";
                p.ActionDisabled = "rgba(24,28,33,0.26)";
                p.ActionDisabledBackground = "rgba(24,28,33,0.12)";

                // Surfaces (cool neutral, “silver paper”)
                p.Background = "rgba(250,251,252,1)";
                p.BackgroundGray = "rgba(243,245,247,1)";
                //p.Surface = "rgba(255,255,255,1)";
                p.Surface = "rgba(243,245,247,1)";

                // Navigation chrome
                //p.DrawerBackground = "rgba(255,255,255,1)";
                p.DrawerBackground = "rgba(243,245,247,1)";
                p.DrawerText = "rgba(24,28,33,1)";
                p.DrawerIcon = "rgba(84,96,108,1)";

                // Appbar (silver/graphite)
                p.AppbarBackground = "#646D76";
                p.AppbarText = "rgba(255,255,255,1)";

                // Lines / dividers / tables
                p.LinesDefault = "rgba(24,28,33,0.10)";
                p.LinesInputs = "rgba(176,186,196,1)";
                p.Divider = "rgba(224,230,235,1)";
                p.DividerLight = "rgba(24,28,33,0.80)";
                p.TableLines = "rgba(224,230,235,1)";
                p.TableStriped = "rgba(24,28,33,0.02)";
                p.TableHover = "rgba(24,28,33,0.04)";

                // Lighten/Darken ramps
                p.PrimaryDarken = "rgb(70,80,92)";
                p.PrimaryLighten = "rgb(132,148,165)";
                p.SecondaryDarken = "rgb(110,122,136)";
                p.SecondaryLighten = "rgb(198,206,214)";
                p.TertiaryDarken = "rgb(52,60,70)";
                p.TertiaryLighten = "rgb(96,108,122)";

                p.InfoDarken = "rgb(84,96,108)";
                p.InfoLighten = "rgb(170,180,190)";
                p.ErrorDarken = "rgb(185,28,28)";
                p.ErrorLighten = "rgb(248,113,113)";

                // Keep Default's dark lane & overlays
                p.Dark = "rgba(66,66,66,1)";
                p.DarkContrastText = "rgba(255,255,255,1)";
                p.DarkDarken = "rgb(46,46,46)";
                p.DarkLighten = "rgb(87,87,87)";

                // Grays (slightly cooler)
                p.GrayDefault = "#9CA3AF";   // slate-ish
                p.GrayLight = "#CBD5E1";
                p.GrayLighter = "#E2E8F0";
                p.GrayDark = "#6B7280";
                p.GrayDarker = "#4B5563";

                p.OverlayDark = "rgba(33,33,33,0.50)";
                p.OverlayLight = "rgba(255,255,255,0.50)";
            },
            dark: p =>
            {
                // Base: refined charcoal
                p.Black = "rgba(14,16,20,1)";
                p.Dark = "rgba(14,16,20,1)";

                // Consistent: Primary/Secondary/Tertiary are silver nuances
                //p.Primary = "rgba(201,209,218,1)";              // bright silver
                p.Primary = "rgba(148,163,184,1)";             // cool slate
                //p.Secondary = "rgba(226,232,240,1)";            // near-white silver
                p.Secondary = "rgba(148,163,184,1)";             // cool slate
                p.Tertiary = "rgba(148,163,184,1)";             // cool slate

                // Semantic aligned (neutral lane for Info/Success, keep Warning/Error distinct)
                //p.Info = "rgba(226,232,240,1)";                 // align with Secondary
                //p.Success = "rgba(201,209,218,1)";              // align with Primary (neutral success)
                //p.Warning = "rgba(245,158,11,1)";
                //p.Error = "rgba(255,92,114,1)";                 // clear error

                // Text/actions
                p.TextPrimary = "rgba(255,255,255,0.84)";
                p.TextSecondary = "rgba(255,255,255,0.60)";
                p.TextDisabled = "rgba(255,255,255,0.24)";
                p.ActionDefault = "rgba(255,255,255,0.72)";
                p.ActionDisabled = "rgba(255,255,255,0.26)";
                p.ActionDisabledBackground = "rgba(255,255,255,0.12)";

                // Backgrounds/surfaces (cool charcoal)
                p.Background = "rgba(18,20,26,1)";
                p.BackgroundGray = "rgba(14,16,20,1)";
                p.Surface = "rgba(30,34,42,1)";
                p.DrawerBackground = "rgba(14,16,20,1)";
                p.DrawerText = "rgba(255,255,255,0.62)";
                p.DrawerIcon = "rgba(255,255,255,0.62)";

                p.AppbarBackground = "rgba(14,16,20,1)";
                p.AppbarText = "rgba(255,255,255,0.86)";

                // Lines / dividers
                p.LinesDefault = "rgba(255,255,255,0.10)";
                p.LinesInputs = "rgba(255,255,255,0.26)";
                p.Divider = "rgba(255,255,255,0.10)";
                p.DividerLight = "rgba(255,255,255,0.05)";
                p.TableLines = "rgba(255,255,255,0.10)";
                p.TableStriped = "rgba(255,255,255,0.06)";

                // Ramps for silver accents
                p.PrimaryDarken = "rgb(148,163,184)";
                p.PrimaryLighten = "rgb(226,232,240)";

                // PaletteDark has no Secondary*/Tertiary* ramps; reuse lanes:
                // Info = “secondary lane”, Error = “tertiary lane” ramps.
                p.InfoDarken = "rgb(179,190,203)";
                p.InfoLighten = "rgb(241,245,249)";

                p.ErrorDarken = "rgb(148,163,184)";             // tertiary darker
                p.ErrorLighten = "rgb(226,232,240)";            // tertiary lighter

                // Remaining ramps
                p.SuccessDarken = "rgb(148,163,184)";
                p.SuccessLighten = "rgb(226,232,240)";
                p.WarningDarken = "rgb(217,119,6)";
                p.WarningLighten = "rgb(252,211,77)";

                p.DarkDarken = "rgb(6,7,9)";
                p.DarkLighten = "rgb(44,50,60)";
            });

        /// <summary>
        /// Blue Moon: blue-on-clean cool neutrals (light) and deep navy/charcoal (dark).
        /// Based on DefaultTheme; changes colors only.
        /// </summary>
        public static MudTheme BlueMoonTheme() => CreateFromDefault(
            light: p =>
            {
                // Core
                p.Black = "rgba(20,28,40,1)";
                p.White = "rgba(255,255,255,1)";

                // Blues (nuanced, readable)
                p.Primary = "rgba(37,99,235,1)";                // cobalt blue
                p.PrimaryContrastText = "rgba(255,255,255,1)";

                //p.Secondary = "rgba(59,130,246,1)";             // bright blue
                p.Secondary = "rgba(37,99,235,1)";                // cobalt blue
                p.SecondaryContrastText = "rgba(255,255,255,1)";

                //p.Tertiary = "rgba(30,64,175,1)";               // deep royal blue
                p.Tertiary = "rgba(37,99,235,1)";                // cobalt blue
                p.TertiaryContrastText = "rgba(255,255,255,1)";

                // Semantic (cohesive)
                //p.Info = "rgba(29,78,216,1)";
                p.InfoContrastText = "rgba(255,255,255,1)";
                //p.Success = "rgba(22,163,74,1)";
                p.SuccessContrastText = "rgba(255,255,255,1)";
                //p.Warning = "rgba(245,158,11,1)";
                p.WarningContrastText = "rgba(255,255,255,1)";
                //p.Error = "rgba(220,38,38,1)";
                p.ErrorContrastText = "rgba(255,255,255,1)";

                // Text & actions
                p.TextPrimary = "rgba(20,28,40,1)";
                p.TextSecondary = "rgba(20,28,40,0.62)";
                p.TextDisabled = "rgba(20,28,40,0.38)";
                p.ActionDefault = "rgba(20,28,40,0.60)";
                p.ActionDisabled = "rgba(20,28,40,0.26)";
                p.ActionDisabledBackground = "rgba(20,28,40,0.12)";

                // Surfaces (cool moonlit neutrals)
                p.Background = "rgba(248,250,255,1)";
                p.BackgroundGray = "rgba(240,245,255,1)";
                //p.Surface = "rgba(255,255,255,1)";
                p.Surface = "rgba(240,245,255,1)";

                // Navigation chrome
                //p.DrawerBackground = "rgba(255,255,255,1)";
                p.DrawerBackground = "rgba(240,245,255,1)";
                p.DrawerText = "rgba(20,28,40,1)";
                p.DrawerIcon = "rgba(78,96,120,1)";

                p.AppbarBackground = "rgba(37,99,235,1)";
                p.AppbarText = "rgba(255,255,255,1)";

                // Lines / dividers / tables (subtle blue tint)
                p.LinesDefault = "rgba(20,28,40,0.10)";
                p.LinesInputs = "rgba(168,186,214,1)";
                p.Divider = "rgba(220,230,245,1)";
                p.DividerLight = "rgba(20,28,40,0.80)";
                p.TableLines = "rgba(220,230,245,1)";
                p.TableStriped = "rgba(37,99,235,0.03)";
                p.TableHover = "rgba(37,99,235,0.06)";

                // Lighten/Darken ramps
                p.PrimaryDarken = "rgb(29,78,216)";
                p.PrimaryLighten = "rgb(96,165,250)";
                p.SecondaryDarken = "rgb(37,99,235)";
                p.SecondaryLighten = "rgb(147,197,253)";
                p.TertiaryDarken = "rgb(30,58,138)";
                p.TertiaryLighten = "rgb(59,130,246)";

                p.InfoDarken = "rgb(30,64,175)";
                p.InfoLighten = "rgb(147,197,253)";
                p.ErrorDarken = "rgb(185,28,28)";
                p.ErrorLighten = "rgb(248,113,113)";

                // Keep Default's dark lane & overlays
                p.Dark = "rgba(66,66,66,1)";
                p.DarkContrastText = "rgba(255,255,255,1)";
                p.DarkDarken = "rgb(46,46,46)";
                p.DarkLighten = "rgb(87,87,87)";

                p.GrayDefault = "#9E9E9E";
                p.GrayLight = "#BDBDBD";
                p.GrayLighter = "#E0E0E0";
                p.GrayDark = "#757575";
                p.GrayDarker = "#616161";

                p.OverlayDark = "rgba(33,33,33,0.50)";
                p.OverlayLight = "rgba(255,255,255,0.50)";
            },
            dark: p =>
            {
                // Base: deep navy charcoal
                p.Black = "rgba(10,14,24,1)";
                p.Dark = "rgba(10,14,24,1)";

                // Consistent: Primary/Secondary/Tertiary are blue nuances
                //p.Primary = "rgba(147,197,253,1)";              // soft moonlit blue
                p.Primary = "rgba(96,165,250,1)";              // vivid blue
                //p.Secondary = "rgba(191,219,254,1)";            // pale sky-blue
                p.Secondary = "rgba(96,165,250,1)";              // vivid blue
                p.Tertiary = "rgba(96,165,250,1)";              // vivid blue

                // Semantic aligned
                //p.Info = "rgba(191,219,254,1)";                 // align with Secondary
                //p.Success = "rgba(147,197,253,1)";              // aligned (neutral success lane)
                //p.Warning = "rgba(245,158,11,1)";
                //p.Error = "rgba(255,92,114,1)";                 // clear error

                // Text/actions
                p.TextPrimary = "rgba(255,255,255,0.82)";
                p.TextSecondary = "rgba(255,255,255,0.58)";
                p.TextDisabled = "rgba(255,255,255,0.24)";
                p.ActionDefault = "rgba(255,255,255,0.72)";
                p.ActionDisabled = "rgba(255,255,255,0.26)";
                p.ActionDisabledBackground = "rgba(255,255,255,0.12)";

                // Backgrounds/surfaces (cool tint)
                p.Background = "rgba(14,18,30,1)";
                p.BackgroundGray = "rgba(10,14,24,1)";
                p.Surface = "rgba(22,28,46,1)";
                p.DrawerBackground = "rgba(10,14,24,1)";
                p.DrawerText = "rgba(255,255,255,0.62)";
                p.DrawerIcon = "rgba(255,255,255,0.62)";

                p.AppbarBackground = "rgba(10,14,24,1)";
                p.AppbarText = "rgba(255,255,255,0.85)";

                // Lines / dividers
                p.LinesDefault = "rgba(255,255,255,0.10)";
                p.LinesInputs = "rgba(255,255,255,0.26)";
                p.Divider = "rgba(255,255,255,0.10)";
                p.DividerLight = "rgba(255,255,255,0.05)";
                p.TableLines = "rgba(255,255,255,0.10)";
                p.TableStriped = "rgba(255,255,255,0.06)";

                // Ramps for blue accents
                p.PrimaryDarken = "rgb(96,165,250)";
                p.PrimaryLighten = "rgb(191,219,254)";

                // PaletteDark has no Secondary*/Tertiary* ramps; reuse lanes:
                // Info = “secondary lane”, Error = “tertiary lane” ramps.
                p.InfoDarken = "rgb(59,130,246)";
                p.InfoLighten = "rgb(219,234,254)";

                p.ErrorDarken = "rgb(96,165,250)";              // tertiary darker
                p.ErrorLighten = "rgb(191,219,254)";            // tertiary lighter

                // Remaining ramps
                p.SuccessDarken = "rgb(59,130,246)";
                p.SuccessLighten = "rgb(147,197,253)";
                p.WarningDarken = "rgb(217,119,6)";
                p.WarningLighten = "rgb(252,211,77)";

                p.DarkDarken = "rgb(4,6,12)";
                p.DarkLighten = "rgb(34,44,72)";
            });

        private static MudTheme CreateFromDefault(Action<Palette> light, Action<Palette> dark)
        {
            var t = new MudTheme
            {
                PaletteLight = CopyPaletteLight(DefaultTheme.PaletteLight),
                PaletteDark = CopyPaletteDark(DefaultTheme.PaletteDark),

                // keep non-color settings exactly as-is
                LayoutProperties = DefaultTheme.LayoutProperties,
                Typography = DefaultTheme.Typography,
                ZIndex = DefaultTheme.ZIndex,
            };

            light(t.PaletteLight);
            dark(t.PaletteDark);

            return t;
        }

        private static PaletteLight CopyPaletteLight(Palette s) => new()
        {
            Black = s.Black,
            White = s.White,
            Primary = s.Primary,
            PrimaryContrastText = s.PrimaryContrastText,
            Secondary = s.Secondary,
            SecondaryContrastText = s.SecondaryContrastText,
            Tertiary = s.Tertiary,
            TertiaryContrastText = s.TertiaryContrastText,
            Info = s.Info,
            InfoContrastText = s.InfoContrastText,
            Success = s.Success,
            SuccessContrastText = s.SuccessContrastText,
            Warning = s.Warning,
            WarningContrastText = s.WarningContrastText,
            Error = s.Error,
            ErrorContrastText = s.ErrorContrastText,
            Dark = s.Dark,
            DarkContrastText = s.DarkContrastText,
            TextPrimary = s.TextPrimary,
            TextSecondary = s.TextSecondary,
            TextDisabled = s.TextDisabled,
            ActionDefault = s.ActionDefault,
            ActionDisabled = s.ActionDisabled,
            ActionDisabledBackground = s.ActionDisabledBackground,
            Background = s.Background,
            BackgroundGray = s.BackgroundGray,
            Surface = s.Surface,
            DrawerBackground = s.DrawerBackground,
            DrawerText = s.DrawerText,
            DrawerIcon = s.DrawerIcon,
            AppbarBackground = s.AppbarBackground,
            AppbarText = s.AppbarText,
            LinesDefault = s.LinesDefault,
            LinesInputs = s.LinesInputs,
            TableLines = s.TableLines,
            TableStriped = s.TableStriped,
            TableHover = s.TableHover,
            Divider = s.Divider,
            DividerLight = s.DividerLight,
            PrimaryDarken = s.PrimaryDarken,
            PrimaryLighten = s.PrimaryLighten,
            SecondaryDarken = s.SecondaryDarken,
            SecondaryLighten = s.SecondaryLighten,
            TertiaryDarken = s.TertiaryDarken,
            TertiaryLighten = s.TertiaryLighten,
            InfoDarken = s.InfoDarken,
            InfoLighten = s.InfoLighten,
            SuccessDarken = s.SuccessDarken,
            SuccessLighten = s.SuccessLighten,
            WarningDarken = s.WarningDarken,
            WarningLighten = s.WarningLighten,
            ErrorDarken = s.ErrorDarken,
            ErrorLighten = s.ErrorLighten,
            DarkDarken = s.DarkDarken,
            DarkLighten = s.DarkLighten,
            HoverOpacity = s.HoverOpacity,
            RippleOpacity = s.RippleOpacity,
            RippleOpacitySecondary = s.RippleOpacitySecondary,
            GrayDefault = s.GrayDefault,
            GrayLight = s.GrayLight,
            GrayLighter = s.GrayLighter,
            GrayDark = s.GrayDark,
            GrayDarker = s.GrayDarker,
            OverlayDark = s.OverlayDark,
            OverlayLight = s.OverlayLight,
        };

        private static PaletteDark CopyPaletteDark(Palette s) => new()
        {
            Black = s.Black,
            Primary = s.Primary,
            Info = s.Info,
            Success = s.Success,
            Warning = s.Warning,
            Error = s.Error,
            Dark = s.Dark,
            TextPrimary = s.TextPrimary,
            TextSecondary = s.TextSecondary,
            TextDisabled = s.TextDisabled,
            ActionDefault = s.ActionDefault,
            ActionDisabled = s.ActionDisabled,
            ActionDisabledBackground = s.ActionDisabledBackground,
            Background = s.Background,
            BackgroundGray = s.BackgroundGray,
            Surface = s.Surface,
            DrawerBackground = s.DrawerBackground,
            DrawerText = s.DrawerText,
            DrawerIcon = s.DrawerIcon,
            AppbarBackground = s.AppbarBackground,
            AppbarText = s.AppbarText,
            LinesDefault = s.LinesDefault,
            LinesInputs = s.LinesInputs,
            TableLines = s.TableLines,
            TableStriped = s.TableStriped,
            Divider = s.Divider,
            DividerLight = s.DividerLight,
            PrimaryDarken = s.PrimaryDarken,
            PrimaryLighten = s.PrimaryLighten,
            InfoDarken = s.InfoDarken,
            InfoLighten = s.InfoLighten,
            SuccessDarken = s.SuccessDarken,
            SuccessLighten = s.SuccessLighten,
            WarningDarken = s.WarningDarken,
            WarningLighten = s.WarningLighten,
            ErrorDarken = s.ErrorDarken,
            ErrorLighten = s.ErrorLighten,
            DarkDarken = s.DarkDarken,
            DarkLighten = s.DarkLighten,
        };

        private static readonly Dictionary<string, MudTheme> ThemesLookup = new()
        {
            { "Default", DefaultTheme },
            { "Aqualung", AqualungTheme() },
            { "Blue Moon", BlueMoonTheme() },
            { "Green River", GreenRiverTheme() },
            { "Grey Skies", GreySkiesTheme() },
            { "Purple Rain", PurpleRainTheme() },
            { "Red Velvet", RedVelvetTheme() },
            { "Tangerine", TangerineTheme() },
        };

        public static MudTheme GetTheme(string themeName) => ThemesLookup[themeName];

        public static IDictionary<string, MudTheme> Themes => ThemesLookup;
    }
}
