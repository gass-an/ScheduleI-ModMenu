using System.Globalization;
using Il2CppScheduleOne.Casino;
using Il2CppInterop.Runtime.InteropTypes;

namespace ScheduleI.ModMenu.Casino;

internal static class CardFormatting
{
    internal static string Pointer(Il2CppObjectBase? obj)
    {
        try { return obj == null ? "null" : obj.Pointer.ToInt64().ToString("X", CultureInfo.InvariantCulture); }
        catch { return "unavailable"; }
    }
    internal static string Scalar(object? value)
    {
        if (value is string s) return s.Length <= 160 ? s : s.Substring(0,160);
        return Convert.ToString(value, CultureInfo.InvariantCulture) ?? "null";
    }
    internal static string Card(PlayingCard? card)
    {
        try { return card == null ? "null" : $"{card.Suit}/{card.Value}/faceUp={card.IsFaceUp}/ptr={Pointer(card)}"; }
        catch (Exception ex) { return "card_read_error=" + ex.GetType().Name; }
    }
    internal static string Data(PlayingCard.CardData card) => $"{card.Suit}/{card.Value}";
}
