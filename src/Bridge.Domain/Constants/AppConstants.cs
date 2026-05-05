namespace Bridge.Domain.Constants;

public static class AppConstants
{
    public const int DefaultTimeoutSeconds = 300;
    public const int MaxTimeoutSeconds = 3600;
    public const int MinTimeoutSeconds = 30;
    public const int ApiKeyLength = 48;
    public const string ApiKeyPrefix = "raab_";
    public const int MaxTitleLength = 200;
    public const int MaxMessageLength = 5000;
    public const int MaxOptionsCount = 10;
    public const int MaxContextJsonLength = 10000;
    public const int MaxAnswerTextLength = 5000;
    public const int MaxFreeTextLength = 10000;

    public static class Roles
    {
        public const string Admin = "Admin";
        public const string User = "User";
    }

    public static class SignalRMethods
    {
        public const string RequestCreated = "RequestCreated";
        public const string RequestUpdated = "RequestUpdated";
        public const string RequestAnswered = "RequestAnswered";
        public const string RequestExpired = "RequestExpired";
        public const string RequestCancelled = "RequestCancelled";
        public const string ConnectionStatus = "ConnectionStatus";
    }
}
