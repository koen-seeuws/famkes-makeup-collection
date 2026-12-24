using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetOpenPasswordReset;

namespace FamkesMakeupCollection.Infrastructure.Identity.QueryHandlers.GetOpenPasswordReset;

/// <summary>Runs for someone who can't sign in: the token from the email is the authorization.</summary>
public sealed class GetOpenPasswordResetQueryHandler : IQueryHandler<GetOpenPasswordResetQuery, GetOpenPasswordResetQueryReply?>
{
    private readonly UserManager<AppUser> _userManager;
    private readonly ILogger<GetOpenPasswordResetQueryHandler> _logger;

    public GetOpenPasswordResetQueryHandler(UserManager<AppUser> userManager, ILogger<GetOpenPasswordResetQueryHandler> logger)
    {
        _userManager = userManager;
        _logger = logger;
    }

    public async Task<GetOpenPasswordResetQueryReply?> HandleAsync(GetOpenPasswordResetQuery query, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(query.UserId);
        if (user is not null && await _userManager.VerifyUserTokenAsync(user,
                _userManager.Options.Tokens.PasswordResetTokenProvider, UserManager<AppUser>.ResetPasswordTokenPurpose,
                PasswordResetTokens.FromLink(query.Token)))
            return new GetOpenPasswordResetQueryReply { Email = user.Email! };

        _logger.LogInformation("Someone opened a link to choose a new password that is invalid, has expired or has already been used.");
        return null;
    }
}
