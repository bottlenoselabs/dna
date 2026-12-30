// Generated from the Bottlenose Labs UI/UX design system. Do not edit by hand: change the design system and regenerate.
namespace Bottlenose.UI;

/// <summary>Design tokens. Colours are 0xRRGGBBAA. Sizes are pixels: at 1x for Studio and Web, at dev scale 1 for Dev, and at the 1080p reference for Game.</summary>
public static class Tokens
{
    public static class Color
    {
        /// <summary>Deepest surface: the 3D viewport, gutters between docked panels, the strip behind tab bars, and the inset fill of text and number fields.</summary>
        public const uint BgViewport = 0x141518FF;
        /// <summary>Default panel background: hierarchy, inspector, asset browser, console.</summary>
        public const uint BgPanel = 0x1E2024FF;
        /// <summary>Panel headers, tab bars, toolbars, hovered rows, buttons at rest.</summary>
        public const uint BgRaised = 0x2A2D33FF;
        /// <summary>Hairlines between rows and sections inside a panel. Decorative only: never the sole boundary of a control.</summary>
        public const uint Divider = 0x3A3E46FF;
        /// <summary>Control outlines (inputs, checkboxes, dropdowns) on bg-panel and bg-raised, where a 3:1 boundary is needed.</summary>
        public const uint BorderStrong = 0x6B7280FF;
        /// <summary>Primary text and icons on bg-viewport, bg-panel and bg-raised.</summary>
        public const uint Text = 0xE6E8EBFF;
        /// <summary>Property labels, units, placeholder and disabled-adjacent text on bg-panel and bg-raised.</summary>
        public const uint TextMuted = 0x9AA1ACFF;
        /// <summary>Focus rings, the one primary button, the highlight that follows the pointer or arrow keys in menus and suggestion lists, the active tab marker, checked boxes and radios, the timeline playhead, links on bg-panel. Text on an accent fill uses on-accent. Not used for something that is already selected or on: that is toggle-on.</summary>
        public const uint Accent = 0x4C9DFFFF;
        /// <summary>Text and icons on an accent fill: the primary button and the highlighted menu item.</summary>
        public const uint OnAccent = 0x141518FF;
        /// <summary>Fill of anything that is selected or on: a pressed toggle button, the chosen segment, a filter chip, the selected row in a tree, list or table, the chosen day in a calendar. A bright neutral, so a state is never mistaken for the primary action.</summary>
        public const uint ToggleOn = 0xC5CAD3FF;
        /// <summary>Text and icons on a toggle-on fill.</summary>
        public const uint OnToggle = 0x141518FF;
        /// <summary>X axis: gizmo handle, grid line, and the X field marker in vector inputs. Always paired with the letter X.</summary>
        public const uint AxisX = 0xFF5C6CFF;
        /// <summary>Y axis: gizmo handle, grid line, and the Y field marker in vector inputs. Always paired with the letter Y.</summary>
        public const uint AxisY = 0x9BDB4DFF;
        /// <summary>Z axis: gizmo handle, grid line, and the Z field marker in vector inputs. Always paired with the letter Z.</summary>
        public const uint AxisZ = 0x3D8BFFFF;
        /// <summary>Status text and marks on bg-viewport, bg-panel and bg-raised: build passed, import finished, connected. A blue-leaning green so it is not told from error by red against green alone. Always paired with a word or icon.</summary>
        public const uint Success = 0x35C9B0FF;
        /// <summary>Status text and marks on bg-viewport, bg-panel and bg-raised: stale lightmaps, deprecated API, unsaved risk. Always paired with a word or icon.</summary>
        public const uint Warning = 0xF5C04AFF;
        /// <summary>Status text and marks on bg-viewport, bg-panel and bg-raised: compile errors, missing references, failed builds, always paired with a word or icon. Also the label of a danger Button, the edge of an invalid field, and the fill of an error Badge. Never used for an axis.</summary>
        public const uint Error = 0xF4706AFF;
        /// <summary>Text on a success, warning or error fill. Only a Badge fills with a status colour.</summary>
        public const uint OnStatus = 0x141518FF;
        /// <summary>Dev timeline: the band of time inside the target frame rate. Always labelled in words.</summary>
        public const uint FrameTarget = 0x1F3324FF;
        /// <summary>Dev timeline: the band between the target and the acceptable frame rate. Always labelled in words.</summary>
        public const uint FrameAcceptable = 0x22284AFF;
        /// <summary>Dev timeline: the band past the acceptable frame rate. Always labelled in words.</summary>
        public const uint FrameSlow = 0x3B1F22FF;
        /// <summary>Dev timeline: blocks of the first kind of work. A kind keeps its colour; colours are never reused for a seventeenth kind.</summary>
        public const uint Block1 = 0xE76624FF;
        /// <summary>Dev timeline: blocks of the second kind of work.</summary>
        public const uint Block2 = 0x00A888FF;
        /// <summary>Dev timeline: blocks of the third kind of work.</summary>
        public const uint Block3 = 0xD28E05FF;
        /// <summary>Dev timeline: blocks of the fourth kind of work.</summary>
        public const uint Block4 = 0xE24D8BFF;
        /// <summary>Dev timeline: blocks of the fifth kind of work.</summary>
        public const uint Block5 = 0x0AAC23FF;
        /// <summary>Dev timeline: blocks of the sixth kind of work.</summary>
        public const uint Block6 = 0x9887EFFF;
        /// <summary>Dev timeline: blocks of the 7th kind of work.</summary>
        public const uint Block7 = 0x9CA81FFF;
        /// <summary>Dev timeline: blocks of the 8th kind of work.</summary>
        public const uint Block8 = 0xB167ABFF;
        /// <summary>Dev timeline: blocks of the 9th kind of work.</summary>
        public const uint Block9 = 0xB57133FF;
        /// <summary>Dev timeline: blocks of the 10th kind of work.</summary>
        public const uint Block10 = 0x27AFBCFF;
        /// <summary>Dev timeline: blocks of the 11th kind of work.</summary>
        public const uint Block11 = 0xDB7F67FF;
        /// <summary>Dev timeline: blocks of the 12th kind of work.</summary>
        public const uint Block12 = 0x5A8A3DFF;
        /// <summary>Dev timeline: blocks of the 13th kind of work.</summary>
        public const uint Block13 = 0xD472ACFF;
        /// <summary>Dev timeline: blocks of the 14th kind of work.</summary>
        public const uint Block14 = 0x059488FF;
        /// <summary>Dev timeline: blocks of the 15th kind of work.</summary>
        public const uint Block15 = 0x977E0DFF;
        /// <summary>Dev timeline: blocks of the 16th kind of work.</summary>
        public const uint Block16 = 0xC35E74FF;
        /// <summary>Dev timeline: blocks with no kind, and every kind past the sixteenth.</summary>
        public const uint BlockOther = 0x8A909CFF;
        /// <summary>The dimming layer behind a modal Dialog. Nothing else.</summary>
        public const uint Scrim = 0x0A0B0D99;
    }

    public static class Space
    {
        public const int S1 = 4;
        public const int S2 = 8;
        public const int S3 = 12;
        public const int S4 = 16;
        public const int S6 = 24;
        public const int S8 = 32;
        public const int S12 = 48;
        public const int S16 = 64;
    }

    public static class Radius
    {
        public const int Sm = 2;
        public const int Md = 4;
        public const int Lg = 8;
    }

    public readonly record struct TextStyle(string Family, int Size, int LineHeight, int Weight, float LetterSpacingEm = 0f, bool Uppercase = false);

    public static class Font
    {
        public const string Sans = "IBM Plex Sans";
        public const string Mono = "IBM Plex Mono";
    }

    public static class Type
    {
        public static readonly TextStyle Display = new(Font.Sans, 28, 32, 600);
        public static readonly TextStyle Heading = new(Font.Sans, 16, 24, 600);
        public static readonly TextStyle Body = new(Font.Sans, 13, 20, 400);
        public static readonly TextStyle Label = new(Font.Sans, 12, 16, 400);
        public static readonly TextStyle PanelTitle = new(Font.Sans, 11, 16, 600, 0.06f);
        public static readonly TextStyle BlockLabel = new(Font.Sans, 10, 12, 600);
        public static readonly TextStyle Value = new(Font.Mono, 12, 16, 400);
        public static readonly TextStyle GameValue = new(Font.Mono, 24, 32, 400);
        public static readonly TextStyle GameDisplay = new(Font.Sans, 64, 72, 600, -0.02f);
        public static readonly TextStyle GameTitle = new(Font.Sans, 40, 48, 600);
        public static readonly TextStyle GameBody = new(Font.Sans, 24, 32, 400);
        public static readonly TextStyle GameLabel = new(Font.Sans, 20, 24, 600, 0.04f);
    }

    public static class Shadow
    {
        /// <summary>Floating surfaces only: offset Y 8, blur 24, black at 50%.</summary>
        public const int FloatOffsetY = 8;
        public const int FloatBlur = 24;
        public const uint FloatColor = 0x00000080;
    }
}
