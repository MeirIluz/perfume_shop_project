namespace PerfumeShop.Models;

// How each accord is drawn: an icon (emoji) and a bar color.
public static class AccordStyle
{
    private static readonly Dictionary<string, (string Icon, string Color)> Styles = new()
    {
        ["woody"] = ("🪵", "#8B5A2B"),
        ["vanilla"] = ("🍦", "#F3E5AB"),
        ["citrus"] = ("🍋", "#F7D23E"),
        ["fresh"] = ("💧", "#9AD7E8"),
        ["fresh spicy"] = ("🌶️", "#8CC63F"),
        ["warm spicy"] = ("🔥", "#C0392B"),
        ["amber"] = ("🟠", "#D98E32"),
        ["aromatic"] = ("🌿", "#5E9C76"),
        ["green"] = ("🍃", "#4CAF50"),
        ["sweet"] = ("🍬", "#E86A92"),
        ["fruity"] = ("🍎", "#E74C3C"),
        ["floral"] = ("🌸", "#F4A7C0"),
        ["white floral"] = ("🌼", "#F2EBD9"),
        ["rose"] = ("🌹", "#C2185B"),
        ["tuberose"] = ("💮", "#F8E1E7"),
        ["lavender"] = ("💜", "#9B7FC1"),
        ["powdery"] = ("☁️", "#E6D3D8"),
        ["musky"] = ("🫧", "#D7CCC8"),
        ["aldehydic"] = ("✨", "#DCE3EA"),
        ["marine"] = ("🌊", "#2E86C1"),
        ["salty"] = ("🧂", "#B0C4CE"),
        ["smoky"] = ("💨", "#7F8C8D"),
        ["leather"] = ("👜", "#6D4C41"),
        ["tobacco"] = ("🍂", "#A0522D"),
        ["boozy"] = ("🥃", "#B5651D"),
        ["coffee"] = ("☕", "#4E342E"),
        ["patchouli"] = ("🌱", "#5D4037"),
        ["oud"] = ("🌳", "#3E2723"),
        ["metallic"] = ("⚙️", "#A8B0B8"),
    };

    public static string Icon(string accord) => Styles.TryGetValue(accord, out var s) ? s.Icon : "•";
    public static string Color(string accord) => Styles.TryGetValue(accord, out var s) ? s.Color : "#BBBBBB";
}
