using AutoRadar.Api.Common.Result;

namespace AutoRadar.Api.Domain.Errors;

public static class AuthErrors
{
    public static readonly Error InvalidCredentials = Error.Unauthorized(
        "Auth.InvalidCredentials", 
        "The email or password you entered is incorrect.");

    public static readonly Error EmailAlreadyInUse = Error.Conflict(
        "Auth.EmailAlreadyInUse", 
        "The email address is already registered in our system.");

    public static readonly Error RefreshTokenMissing = Error.Validation(
        "Auth.RefreshTokenMissing", 
        "The refresh token is missing from the request cookies.");

    public static readonly Error RefreshTokenInvalid = Error.Unauthorized(
        "Auth.RefreshTokenInvalid", 
        "The provided refresh token is invalid or expired.");

    public static readonly Error RefreshTokenExpired = Error.Unauthorized(
        "Auth.RefreshTokenExpired", 
        "The refresh token has expired. Please log in again.");

    public static readonly Error SessionCompromised = Error.Unauthorized(
        "Auth.SessionCompromised", 
        "Security warning: This session has been compromised. All active sessions have been terminated.");

    public static readonly Error UserNotFound = Error.NotFound(
        "Auth.UserNotFound", 
        "The user associated with this session could not be found.");

    public static readonly Error ResetCodeRateLimit = Error.Conflict(
        "Auth.ResetCodeRateLimit", 
        "You can request a password reset code only once per minute.");

    public static readonly Error InvalidResetCode = Error.Validation(
        "Auth.InvalidResetCode", 
        "The code is invalid or has expired.");

    public static readonly Error TooManyResetAttempts = Error.Conflict(
        "Auth.TooManyResetAttempts", 
        "Too many failed verification attempts. Please request a new code.");

    public static readonly Error InvalidResetToken = Error.Validation(
        "Auth.InvalidResetToken", 
        "The password reset token is invalid or has expired.");

    public static readonly Error EmailNotConfirmed = Error.Unauthorized(
        "Auth.EmailNotConfirmed",
        "Your email address has not been confirmed. Please verify your email first.");

    public static readonly Error ConfirmationCodeRateLimit = Error.Conflict(
        "Auth.ConfirmationCodeRateLimit",
        "You can request a email confirmation code only once per minute.");

    public static readonly Error InvalidConfirmationCode = Error.Validation(
        "Auth.InvalidConfirmationCode",
        "The confirmation code is invalid or has expired.");

    public static readonly Error TooManyConfirmationAttempts = Error.Conflict(
        "Auth.TooManyConfirmationAttempts",
        "Too many failed confirmation attempts. Please request a new confirmation code.");
}
