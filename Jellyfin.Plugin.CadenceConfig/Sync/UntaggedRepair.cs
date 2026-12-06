using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Jellyfin.Data.Enums;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Audio;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.IO;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.Sync
{
    /// <summary>
    /// Queues a full metadata re-read for every recently added track Jellyfin holds without an
    /// artist (<see cref="UntaggedRule"/>), so the next sync can match it. Thin ILibraryManager /
    /// IProviderManager plumbing; the rule itself is unit-tested.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public sealed class UntaggedRepair
    {
        private readonly ILibraryManager _libraryManager;
        private readonly IProviderManager _providerManager;
        private readonly IFileSystem _fileSystem;
        private readonly ILogger<UntaggedRepair> _logger;

        /// <summary>Initializes a new instance of the <see cref="UntaggedRepair"/> class.</summary>
        /// <param name="libraryManager">The library manager.</param>
        /// <param name="providerManager">The provider manager (queues refreshes).</param>
        /// <param name="fileSystem">The file system (for the refresh's directory service).</param>
        /// <param name="logger">The logger.</param>
        public UntaggedRepair(ILibraryManager libraryManager, IProviderManager providerManager, IFileSystem fileSystem, ILogger<UntaggedRepair> logger)
        {
            _libraryManager = libraryManager;
            _providerManager = providerManager;
            _fileSystem = fileSystem;
            _logger = logger;
        }

        /// <summary>Queue a re-read for every half-indexed recent track.</summary>
        /// <returns>How many refreshes were queued.</returns>
        public int RefreshUntagged()
        {
            var now = DateTime.UtcNow;
            var untagged = _libraryManager.GetItemList(new InternalItemsQuery
            {
                IncludeItemTypes = new[] { BaseItemKind.Audio },
                Recursive = true,
                MinDateCreated = now - UntaggedRule.Window,
            })
                .OfType<Audio>()
                .Where(a => UntaggedRule.IsUntagged(a.Artists.Count, a.AlbumArtists.Count, a.DateCreated, now))
                .ToList();

            foreach (var item in untagged)
            {
                _providerManager.QueueRefresh(
                    item.Id,
                    new MetadataRefreshOptions(new DirectoryService(_fileSystem))
                    {
                        MetadataRefreshMode = MetadataRefreshMode.FullRefresh,
                        ReplaceAllMetadata = true,
                        ForceSave = true,
                    },
                    RefreshPriority.Normal);
            }

            if (untagged.Count > 0)
            {
                _logger.LogInformation("Untagged repair: queued a metadata re-read for {Count} recent track(s) with no artist.", untagged.Count);
            }

            return untagged.Count;
        }
    }
}
