using System.Text.Json;
using FluentValidation;
using MediatR;
using Pharma.Identity.Application.Common.Abstractions;
using Pharma.Identity.Application.Features.TwoFactorAuthentication.DTOs;
using Pharma.Identity.Domain.Entities;
using Pharma.SharedKernel.Application.Common.Abstractions;
using Pharma.SharedKernel.Application.Common.OperationResult;

namespace Pharma.Identity.Application.Features.TwoFactorAuthentication.Commands;

public static class Verify2FaSetup
{
    public record Verify2FaSetupCommand(string Totp) : IRequest<OperationResult>;

    internal sealed class Verify2FaSetupValidator : AbstractValidator<Verify2FaSetupCommand>
    {
        public Verify2FaSetupValidator()
        {
            RuleFor(x => x.Totp)
                .NotEmpty()
                .WithMessage("TOTP code is required")
                .Length(6)
                .WithMessage("TOTP code must be 6 digits");
        }
    }

    internal sealed class Verify2FaSetupHandler(
        ICurrentUser currentUser,
        ITotpService totpService,
        ICachingService cachingService,
        IGenericRepository<User> userRepository
    ) : IRequestHandler<Verify2FaSetupCommand, OperationResult>
    {
        public async Task<OperationResult> Handle(Verify2FaSetupCommand request, CancellationToken cancellationToken)
        {
            var cacheKey = Constant.CacheKeys.TwoFactorSetup(currentUser.UserId);

            var twoFactorSetupCache = await cachingService.GetAsync<TwoFactorSetupCacheDto>(cacheKey, cancellationToken);

            if (twoFactorSetupCache == null)
            {
                return OperationResult.BadRequest("2FA setup data not found or expired.");
            }
            
            var existingUser = await userRepository.GetFirstOrDefaultAsync(
                user => user.UserId == currentUser.UserId,
                cancellationToken
            );
            
            if (existingUser == null)
            {
                return OperationResult.NotFound("User not found.");
            }

            var decryptedSecretKey = await totpService.DecryptSecretKeyAsync(twoFactorSetupCache.EncryptedSecretKey, cancellationToken);

            var isTotpValid = totpService.ValidateTotp(decryptedSecretKey, request.Totp);

            if (!isTotpValid)
            {
                return OperationResult.BadRequest("Invalid TOTP code.");
            }
    
            existingUser.IsTwoFactorEnabled = true;
            existingUser.TotpSecretEncrypted = twoFactorSetupCache.EncryptedSecretKey;
            existingUser.HashedBackupCodes = JsonSerializer.Serialize(twoFactorSetupCache.HashedBackupCodes);

            await userRepository.UpdateAsync(existingUser, cancellationToken);
            
            await cachingService.RemoveAsync(cacheKey, cancellationToken);

            return OperationResult.Ok();
        }
    }
}