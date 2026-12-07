namespace Domain.Clients;

public static class Genders
{
    public const string Male = "Male";
    public const string Female = "Female";
    public const string Other = "Other";

    public static bool IsValid(string? gender) => gender is Male or Female or Other;
}
