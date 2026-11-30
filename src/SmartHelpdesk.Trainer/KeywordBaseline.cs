namespace SmartHelpdesk.ML;

// Frozen comparison method, never used for API classification or fallback.
public static class KeywordBaseline
{
    public static string Predict(string description)
    {
        var t = description.ToLowerInvariant();
        if (t.Contains("passcode") || t.Contains("password") || t.Contains("forgot") && t.Contains("pin")) return "passcode_forgotten";
        if ((t.Contains("cash") || t.Contains("atm") || t.Contains("withdraw")) && (t.Contains("charg") || t.Contains("fee"))) return "cash_withdrawal_charge";
        if (t.Contains("transfer") && (t.Contains("cancel") || t.Contains("stop") || t.Contains("reverse"))) return "cancel_transfer";
        if (t.Contains("transfer") && (t.Contains("pending") || t.Contains("wait") || t.Contains("long") || t.Contains("complete"))) return "pending_transfer";
        if ((t.Contains("card") || t.Contains("payment")) && (t.Contains("declin") || t.Contains("reject"))) return "declined_card_payment";
        if ((t.Contains("card") || t.Contains("payment")) && t.Contains("pending")) return "pending_card_payment";
        if (t.Contains("card") && (t.Contains("arriv") || t.Contains("deliver") || t.Contains("mail") || t.Contains("receiv"))) return "card_arrival";
        if (t.Contains("card") && (t.Contains("work") || t.Contains("broken") || t.Contains("function"))) return "card_not_working";
        return "unclassified";
    }
}
