using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Jellyfin.Data;
using Jellyfin.Data.Enums;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Database.Implementations.Enums;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Audio;
using MediaBrowser.Controller.Library;

namespace Jellyfin.Plugin.CadenceConfig.Community
{
    /// <summary>
    /// Thin Jellyfin plumbing behind <see cref="IReaderStates"/>: every enabled user's saved play state on
    /// every AudioBook item (the same query the Storyteller bridge and Discover books use), as plain rows.
    /// Disabled accounts are skipped. No decisions here.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public sealed class JellyfinReaderStates : IReaderStates
    {
        private readonly ILibraryManager _libraryManager;
        private readonly IUserManager _userManager;
        private readonly IUserDataManager _userDataManager;

        /// <summary>Initializes a new instance of the <see cref="JellyfinReaderStates"/> class.</summary>
        /// <param name="libraryManager">The library manager.</param>
        /// <param name="userManager">The user manager.</param>
        /// <param name="userDataManager">The user-data manager.</param>
        public JellyfinReaderStates(ILibraryManager libraryManager, IUserManager userManager, IUserDataManager userDataManager)
        {
            _libraryManager = libraryManager;
            _userManager = userManager;
            _userDataManager = userDataManager;
        }

        /// <inheritdoc />
        public IReadOnlyList<ReaderStateRow> Rows()
        {
            var items = _libraryManager.GetItemList(new InternalItemsQuery
            {
                IncludeItemTypes = new[] { BaseItemKind.AudioBook },
                Recursive = true,
            }).OfType<Audio>().ToList();

            var rows = new List<ReaderStateRow>();
            foreach (var user in EnabledUsers())
            {
                foreach (var audio in items)
                {
                    var data = _userDataManager.GetUserData(user, audio);
                    rows.Add(new ReaderStateRow(
                        user.Id,
                        user.Username,
                        audio.Id,
                        audio.Album,
                        audio.Name ?? string.Empty,
                        audio.IndexNumber,
                        audio.AlbumArtists.Count > 0 ? audio.AlbumArtists[0] : audio.Artists.Count > 0 ? audio.Artists[0] : null,
                        data?.Played ?? false,
                        data?.PlaybackPositionTicks ?? 0,
                        ToOffset(data?.LastPlayedDate)));
                }
            }

            return rows;
        }

        /// <inheritdoc />
        public IReadOnlyDictionary<Guid, string> UserNames() => EnabledUsers().ToDictionary(u => u.Id, u => u.Username);

        private static DateTimeOffset? ToOffset(DateTime? date)
        {
            if (date == null)
            {
                return null;
            }

            // Jellyfin stores last-played stamps in UTC; the database hands them back with an unspecified kind.
            var value = date.Value.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(date.Value, DateTimeKind.Utc) : date.Value;
            return new DateTimeOffset(value);
        }

        private IEnumerable<User> EnabledUsers() => _userManager.GetUsers().Where(u => !u.HasPermission(PermissionKind.IsDisabled));
    }
}
