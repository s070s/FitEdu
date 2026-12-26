namespace FitEdu.Application.ApiInterfaces;

/// <summary>
/// Closes the open real-time (SignalR) connections of a member. Whatever ends the member's sessions
/// (an admin's disable, role change or password reset, the member's own password change, an account deletion)
/// calls it, so a chat, call or notification connection that
/// is already open stops with the session instead of living on until the client reconnects. Defined here
/// (framework-agnostic) so the Application layer does not depend on SignalR; the Web layer implements it.
/// </summary>
public interface ILiveConnectionCloser
{
    void CloseAll(string userId);
}
