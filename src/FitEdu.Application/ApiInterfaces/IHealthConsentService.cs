using FitEdu.Application.Common;
using FitEdu.Application.DTOs;

namespace FitEdu.Application.ApiInterfaces;

/// <summary>
/// The member's separate consent to storing their self-assessment answers, which can be health data
/// (GDPR Art. 9): asked before the first self-assessment, withdrawn on the profile page.
/// </summary>
public interface IHealthConsentService
{
    Task<ServiceResult<HealthConsentDto>> GetAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>What the database says now, not what this request read earlier.</summary>
    Task<bool> IsGivenAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Records the consent; a consent that is already given keeps its date.</summary>
    Task<ServiceResult<HealthConsentDto>> GiveAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Ends the consent, then deletes every stored self-assessment answer.</summary>
    Task<ServiceResult<HealthConsentDto>> WithdrawAsync(string userId, CancellationToken cancellationToken = default);
}
