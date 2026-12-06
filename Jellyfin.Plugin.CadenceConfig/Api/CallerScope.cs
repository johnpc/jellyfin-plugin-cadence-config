using System;

namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>
    /// Decides whose data a per-user request may touch. The user comes from the VERIFIED sign-in,
    /// never from a query parameter alone: a <c>userId</c> the client sends is accepted only when it
    /// names the caller. (It used to be trusted as given, so any signed-in user could act on another
    /// user's account.)
    /// </summary>
    public static class CallerScope
    {
        /// <summary>
        /// Resolves the user a request acts for.
        /// </summary>
        /// <param name="caller">The authenticated caller's id (empty when the token carries no user, e.g. an API key).</param>
        /// <param name="requested">The <c>userId</c> the client sent, or empty when it sent none.</param>
        /// <returns>The user to act for, or <c>null</c> when the request must be refused.</returns>
        public static Guid? Resolve(Guid caller, Guid requested) => Resolve(caller, requested, isApiKey: false);

        /// <summary>
        /// As <see cref="Resolve(Guid, Guid)"/>, but a server API key (a userless, admin-level
        /// credential — it can already delete any item) may act for the user it NAMES, so an
        /// operator can import or repair subscriptions on a user's behalf. It still has no implicit
        /// user: an API key that names nobody is refused.
        /// </summary>
        /// <param name="caller">The verified caller's user id (empty for an API key).</param>
        /// <param name="requested">The user the request wants to act for (empty = the caller).</param>
        /// <param name="isApiKey">Whether the credential is a server API key.</param>
        /// <returns>The user to act for, or null to refuse.</returns>
        public static Guid? Resolve(Guid caller, Guid requested, bool isApiKey)
        {
            if (caller == Guid.Empty)
            {
                return isApiKey && requested != Guid.Empty ? requested : null;
            }

            return requested == Guid.Empty || requested == caller ? caller : null;
        }
    }
}
