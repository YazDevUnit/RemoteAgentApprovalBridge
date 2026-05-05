namespace Bridge.Domain.Enums;

public enum AuditEventType
{
    UserCreated,
    UserLogin,
    UserLogout,
    AgentClientCreated,
    AgentClientDeactivated,
    ApiKeyGenerated,
    ApiKeyRotated,
    RequestCreated,
    RequestDelivered,
    RequestSeen,
    RequestAnswered,
    RequestExpired,
    RequestCancelled,
    RequestFailed,
    DeviceRegistered,
    DeviceDeactivated,
    NotificationSent
}
