using System;
using System.Globalization;
using System.Text;

namespace SolitaireSummit.Core
{
    public enum ProfileHubSection
    {
        PlayerCard,
        ProgressChips,
        Settings,
        AccountActions,
        Footer
    }

    public readonly struct ProfileHubSnapshot
    {
        public ProfileHubSnapshot(
            string avatarId,
            string displayName,
            bool hasCustomDisplayName,
            string joinedMonthLabel,
            long joinedUtcTicks,
            string accountLabel,
            bool canEditName,
            int campaignLevel,
            int dailyStreak,
            bool canOpenLifetimeStats,
            bool music,
            bool sound,
            bool vibrations,
            bool canSignIn,
            bool canSignOut,
            bool canDeleteAccount,
            bool showAppleSignIn,
            bool showGoogleSignIn,
            bool showHelp,
            bool showPrivacy,
            bool showTerms)
        {
            AvatarId = avatarId;
            DisplayName = displayName;
            HasCustomDisplayName = hasCustomDisplayName;
            JoinedMonthLabel = joinedMonthLabel;
            JoinedUtcTicks = joinedUtcTicks;
            AccountLabel = accountLabel;
            CanEditName = canEditName;
            CampaignLevel = campaignLevel;
            DailyStreak = dailyStreak;
            CanOpenLifetimeStats = canOpenLifetimeStats;
            Music = music;
            Sound = sound;
            Vibrations = vibrations;
            CanSignIn = canSignIn;
            CanSignOut = canSignOut;
            CanDeleteAccount = canDeleteAccount;
            ShowAppleSignIn = showAppleSignIn;
            ShowGoogleSignIn = showGoogleSignIn;
            ShowHelp = showHelp;
            ShowPrivacy = showPrivacy;
            ShowTerms = showTerms;
        }

        public string AvatarId { get; }
        public string DisplayName { get; }
        public bool HasCustomDisplayName { get; }
        public string JoinedMonthLabel { get; }
        public long JoinedUtcTicks { get; }
        public string AccountLabel { get; }
        public bool CanEditName { get; }
        public int CampaignLevel { get; }
        public int DailyStreak { get; }
        public bool CanOpenLifetimeStats { get; }
        public bool Music { get; }
        public bool Sound { get; }
        public bool Vibrations { get; }
        public bool CanSignIn { get; }
        public bool CanSignOut { get; }
        public bool CanDeleteAccount { get; }
        public bool ShowAppleSignIn { get; }
        public bool ShowGoogleSignIn { get; }
        public bool ShowHelp { get; }
        public bool ShowPrivacy { get; }
        public bool ShowTerms { get; }

        public ProfileHubSection[] Sections => ProfileHub.Layout;
    }

    public static class ProfileHub
    {
        public const string DefaultAvatarId = "summit";
        public const int MinDisplayNameLength = 3;
        public const int MaxDisplayNameLength = 16;
        public static readonly ProfileHubSection[] Layout =
        {
            ProfileHubSection.PlayerCard,
            ProfileHubSection.ProgressChips,
            ProfileHubSection.Settings,
            ProfileHubSection.AccountActions,
            ProfileHubSection.Footer
        };

        public static IdentitySaveData CreateIdentity(string installId, DateTime utcNow)
        {
            return new IdentitySaveData
            {
                displayName = "",
                avatarId = DefaultAvatarId,
                joinedUtcTicks = NormalizeUtc(utcNow).Ticks
            };
        }

        public static void ClampIdentity(PlayerProfile profile)
        {
            if (profile == null)
            {
                return;
            }

            profile.identity ??= new IdentitySaveData();
            var identity = profile.identity;
            identity.displayName ??= "";
            identity.avatarId ??= "";
            identity.displayName = identity.displayName.Trim();
            if (!IsValidDisplayName(identity.displayName, allowEmpty: true))
            {
                identity.displayName = "";
            }

            if (identity.avatarId != DefaultAvatarId)
            {
                identity.avatarId = DefaultAvatarId;
            }

            if (identity.joinedUtcTicks < 0)
            {
                identity.joinedUtcTicks = 0;
            }
        }

        public static void EnsureIdentity(PlayerProfile profile, DateTime utcNow)
        {
            PlayerProfiles.Clamp(profile);
            if (profile == null)
            {
                return;
            }

            if (profile.identity.joinedUtcTicks <= 0)
            {
                var fallback = profile.updatedUtcTicks > 0
                    ? new DateTime(profile.updatedUtcTicks, DateTimeKind.Utc)
                    : NormalizeUtc(utcNow);
                profile.identity.joinedUtcTicks = NormalizeUtc(fallback).Ticks;
            }
        }

        public static ProfileHubSnapshot Snapshot(PlayerProfile profile, DateTime? utcNow = null)
        {
            if (profile == null)
            {
                return default;
            }

            var now = utcNow ?? DateTime.UtcNow;
            EnsureIdentity(profile, now);
            var identity = profile.identity;
            var customName = identity.displayName.Trim();
            var hasCustom = customName.Length > 0;
            var linked = PlayerProfiles.HasLinkedProvider(profile);
            return new ProfileHubSnapshot(
                identity.avatarId,
                hasCustom ? customName : GeneratedDisplayName(profile.installId),
                hasCustom,
                FormatJoinedMonth(identity.joinedUtcTicks),
                identity.joinedUtcTicks,
                PlayerProfiles.LinkedProviderLabel(profile),
                canEditName: true,
                Math.Max(1, profile.campaign.highestUnlocked),
                Math.Max(0, profile.daily.streakCount),
                canOpenLifetimeStats: true,
                profile.settings.music,
                profile.settings.sound,
                profile.settings.vibrations,
                canSignIn: !linked,
                canSignOut: linked,
                canDeleteAccount: true,
                showAppleSignIn: !linked,
                showGoogleSignIn: !linked,
                showHelp: true,
                showPrivacy: true,
                showTerms: true);
        }

        public static string GeneratedDisplayName(string installId)
        {
            var token = (installId ?? "").Replace("-", "");
            if (token.Length < 4)
            {
                token = "0000";
            }

            return "Climber " + token.Substring(token.Length - 4).ToUpperInvariant();
        }

        public static string FormatLevelChip(int campaignLevel)
        {
            return "LEVEL " + Math.Max(1, campaignLevel);
        }

        public static string FormatStreakChip(int dailyStreak)
        {
            return "STREAK " + Math.Max(0, dailyStreak);
        }

        public static string FormatMonogram(string displayName)
        {
            if (string.IsNullOrEmpty(displayName))
            {
                return "P";
            }

            for (var i = 0; i < displayName.Length; i++)
            {
                if (char.IsLetter(displayName[i]))
                {
                    return char.ToUpperInvariant(displayName[i]).ToString();
                }
            }

            return "P";
        }

        public static string FormatJoinedMonth(long utcTicks)
        {
            if (utcTicks <= 0)
            {
                return "";
            }

            var joined = new DateTime(utcTicks, DateTimeKind.Utc);
            return joined.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
        }

        public static bool TrySetDisplayName(PlayerProfile profile, string value)
        {
            if (profile == null)
            {
                return false;
            }

            PlayerProfiles.Clamp(profile);
            var trimmed = value == null ? "" : value.Trim();
            if (!IsValidDisplayName(trimmed, allowEmpty: true))
            {
                return false;
            }

            profile.identity.displayName = CollapseSpaces(trimmed);
            return true;
        }

        public static void SetMusic(PlayerProfile profile, bool enabled)
        {
            PlayerProfiles.Clamp(profile);
            if (profile != null)
            {
                profile.settings.music = enabled;
            }
        }

        public static void SetSound(PlayerProfile profile, bool enabled)
        {
            PlayerProfiles.Clamp(profile);
            if (profile != null)
            {
                profile.settings.sound = enabled;
            }
        }

        public static void SetVibrations(PlayerProfile profile, bool enabled)
        {
            PlayerProfiles.Clamp(profile);
            if (profile != null)
            {
                profile.settings.vibrations = enabled;
            }
        }

        public static bool IsValidDisplayName(string value, bool allowEmpty)
        {
            if (string.IsNullOrEmpty(value))
            {
                return allowEmpty;
            }

            if (value.Length < MinDisplayNameLength || value.Length > MaxDisplayNameLength)
            {
                return false;
            }

            var hasLetterOrDigit = false;
            var previousSpace = false;
            for (var i = 0; i < value.Length; i++)
            {
                var c = value[i];
                if (char.IsLetterOrDigit(c))
                {
                    hasLetterOrDigit = true;
                    previousSpace = false;
                    continue;
                }

                if (c == '_' || c == '-')
                {
                    previousSpace = false;
                    continue;
                }

                if (c == ' ')
                {
                    if (previousSpace)
                    {
                        return false;
                    }

                    previousSpace = true;
                    continue;
                }

                return false;
            }

            return hasLetterOrDigit && !char.IsWhiteSpace(value[0]) && !char.IsWhiteSpace(value[value.Length - 1]);
        }

        private static string CollapseSpaces(string value)
        {
            if (string.IsNullOrEmpty(value) || value.IndexOf("  ", StringComparison.Ordinal) < 0)
            {
                return value ?? "";
            }

            var builder = new StringBuilder(value.Length);
            var previousSpace = false;
            for (var i = 0; i < value.Length; i++)
            {
                var c = value[i];
                if (c == ' ')
                {
                    if (previousSpace)
                    {
                        continue;
                    }

                    previousSpace = true;
                }
                else
                {
                    previousSpace = false;
                }

                builder.Append(c);
            }

            return builder.ToString();
        }

        private static DateTime NormalizeUtc(DateTime value)
        {
            if (value.Kind == DateTimeKind.Unspecified)
            {
                return DateTime.SpecifyKind(value, DateTimeKind.Utc);
            }

            return value.ToUniversalTime();
        }
    }
}
