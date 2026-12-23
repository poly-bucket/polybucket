namespace PolyBucket.Api.Features.Authentication.Login.Domain;

public readonly record struct LoginTwoFactorBackupCodeValidation(bool IsValid, Guid? BackupCodeId);