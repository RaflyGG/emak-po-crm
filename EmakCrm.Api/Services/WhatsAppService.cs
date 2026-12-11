namespace EmakCrm.Api.Services;

public class WhatsAppService
{
    public string NormalizePhoneNumber(string phone)
    {
        var clean = phone.Trim().Replace(" ", "").Replace("-", "").Replace("+", "");
        if (clean.StartsWith("0"))
            return "62" + clean[1..];

        return clean;
    }

    public string GenerateWhatsAppLink(string phone, string message)
    {
        var normalized = NormalizePhoneNumber(phone);
        var encoded = Uri.EscapeDataString(message);
        return $"https://wa.me/{normalized}?text={encoded}";
    }


}