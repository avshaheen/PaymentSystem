namespace PaymentSystem.Application.Common;

public enum ReplyCode
{
    // Format:
    //                      xxx_xxx
    //          (internal code)_(HTTP code)

    Ok                              = 100_200,
    PaymentCreated                  = 101_201,
    PaymentReplayed                 = 102_201,
    ProviderCreated                 = 103_201,
    PaymentRetryQueued              = 104_202,

    ValidationError                 = 200_400,
    InvalidAmount                   = 201_400,
    InvalidCurrency                 = 202_400,
    ProviderInactive                = 203_400,
    CurrencyNotSupportedByProvider  = 204_400,
    InvalidIdempotencyKey           = 205_400,
    InvalidDateRange                = 206_400,

    InvalidCredentials              = 300_401,

    PaymentNotFound                 = 400_404,
    ProviderNotFound                = 401_404,

    IdempotencyKeyReused            = 500_409,
    PaymentNotRetryable             = 501_409,
    ProviderCodeAlreadyExists       = 502_409,
    ConcurrentRequestNotAllowed     = 503_409,

    ServerError                     = 900_500,
}
