namespace SolitaireSummit.Core
{
    public enum ProfileLoadSource
    {
        File,
        BackupFile,
        PrefsBackup,
        Legacy,
        New
    }

    public readonly struct ProfileLoadResult
    {
        public ProfileLoadResult(PlayerProfile profile, ProfileLoadSource source)
        {
            Profile = profile;
            Source = source;
        }

        public PlayerProfile Profile { get; }
        public ProfileLoadSource Source { get; }
    }

    public static class PlayerProfileRecovery
    {
        public static ProfileLoadResult Resolve(
            string primaryJson,
            string backupJson,
            string prefsJson,
            LegacyPlayerSave legacy,
            EconomyConfig config = null)
        {
            config ??= EconomyConfig.Default();
            if (PlayerProfiles.TryParse(primaryJson, out var profile))
            {
                return new ProfileLoadResult(profile, ProfileLoadSource.File);
            }

            if (PlayerProfiles.TryParse(backupJson, out profile))
            {
                return new ProfileLoadResult(profile, ProfileLoadSource.BackupFile);
            }

            if (PlayerProfiles.TryParse(prefsJson, out profile))
            {
                return new ProfileLoadResult(profile, ProfileLoadSource.PrefsBackup);
            }

            if (legacy != null && legacy.HasAnyData)
            {
                return new ProfileLoadResult(PlayerProfiles.FromLegacy(legacy, config), ProfileLoadSource.Legacy);
            }

            return new ProfileLoadResult(PlayerProfiles.CreateNew(config), ProfileLoadSource.New);
        }
    }
}
