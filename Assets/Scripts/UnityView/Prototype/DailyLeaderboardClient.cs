using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using SolitaireSummit.Core;

namespace SolitaireSummit.UnityView.Prototype
{
    public sealed class UnityDailyLeaderboardClient : IDailyLeaderboardClient
    {
        public const string ResourcePath = "Solivere/data/daily_leaderboard";
        public const string SessionTokenKey = "SolitaireSummit.DailyLeaderboard.SessionToken";
        public const string IdTokenKey = "SolitaireSummit.DailyLeaderboard.IdToken";
        public const string PlayerIdKey = "SolitaireSummit.DailyLeaderboard.PlayerId";
        public const string InstallKey = "SolitaireSummit.DailyLeaderboard.InstallId";
        public const string LinkedProviderKey = "SolitaireSummit.DailyLeaderboard.LinkedProvider";
        private const string AuthRoot = "https://player-auth.services.api.unity.com/v1";
        private const string LeaderboardRoot = "https://leaderboards.services.api.unity.com/v1";
        private const string CloudSaveRoot = "https://cloud-save.services.api.unity.com/v1";
        private const string ProfileCloudKey = "player_profile";

        private readonly MonoBehaviour _host;
        private readonly string _projectId;
        private readonly string _environmentName;
        private readonly string _leaderboardId;
        private bool _warming;
        private Coroutine _pushRoutine;
        private Coroutine _pushRetryRoutine;
        private PlayerProfile _pendingPush;
        private bool _pushInFlight;
        private int _pushRetryCount;

        public UnityDailyLeaderboardClient(MonoBehaviour host)
        {
            _host = host;
            _projectId = Application.cloudProjectId ?? "";
            var config = LoadConfig();
            _environmentName = string.IsNullOrEmpty(config.environmentName) ? "production" : config.environmentName;
            _leaderboardId = string.IsNullOrEmpty(config.leaderboardId)
                ? DailyLeaderboard.UnityBoardId
                : config.leaderboardId;
        }

        public string LinkedProvider => PlayerPrefs.GetString(LinkedProviderKey, "");

        public string LinkedProviderLabel => PlayerProfiles.LinkedProviderLabel(
            new PlayerProfile { auth = new AuthSaveData { linkedProvider = LinkedProvider } });

        public void WarmUp(string installId)
        {
            WarmUp(new PlayerProfile { installId = installId ?? "" }, null);
        }

        public void WarmUp(PlayerProfile profile, Action<PlayerProfile> restored)
        {
            if (_host == null || _warming || string.IsNullOrEmpty(_projectId) || profile == null)
            {
                restored?.Invoke(null);
                return;
            }

            _warming = true;
            _host.StartCoroutine(WarmUpRoutine(profile, restored));
        }

        public void QueuePush(PlayerProfile profile)
        {
            if (_host == null || profile == null || string.IsNullOrEmpty(_projectId))
            {
                return;
            }

            PlayerProfiles.MarkCloudSavePending(profile);
            _pendingPush = profile;
            if (_pushInFlight || _pushRoutine != null)
            {
                return;
            }

            _pushRoutine = _host.StartCoroutine(PushDebouncedRoutine());
        }

        public void FlushPush(PlayerProfile profile)
        {
            if (_host == null || profile == null || string.IsNullOrEmpty(_projectId))
            {
                return;
            }

            PlayerProfiles.MarkCloudSavePending(profile);
            _pendingPush = profile;
            if (_pushRoutine != null)
            {
                _host.StopCoroutine(_pushRoutine);
                _pushRoutine = null;
            }

            if (_pushRetryRoutine != null)
            {
                _host.StopCoroutine(_pushRetryRoutine);
                _pushRetryRoutine = null;
            }

            if (_pushInFlight)
            {
                return;
            }

            _host.StartCoroutine(PushNowRoutine(profile));
        }

        public void SignOut(PlayerProfile profile)
        {
            var externalId = profile != null ? profile.auth.externalId : "";
            var provider = profile != null ? profile.auth.linkedProvider : "";
            PlayerProfiles.ClearLinkedProvider(profile);
            PlayerPrefs.DeleteKey(LinkedProviderKey);
            PlayerPrefs.Save();
            if (_host != null && !string.IsNullOrEmpty(externalId))
            {
                _host.StartCoroutine(UnlinkRoutine(externalId, IdProviderPath(provider)));
            }
        }

        public void DeleteAccount(PlayerProfile profile, Action completed)
        {
            if (_host == null)
            {
                ClearSession();
                completed?.Invoke();
                return;
            }

            _host.StartCoroutine(DeleteAccountRoutine(profile, completed));
        }

        public void ClearSession()
        {
            PlayerPrefs.DeleteKey(SessionTokenKey);
            PlayerPrefs.DeleteKey(IdTokenKey);
            PlayerPrefs.DeleteKey(PlayerIdKey);
            PlayerPrefs.DeleteKey(InstallKey);
            PlayerPrefs.DeleteKey(LinkedProviderKey);
            PlayerPrefs.Save();
        }

        public void Submit(string playerId, string dateKey, int score, Action<DailyLeaderboardStanding> completed)
        {
            if (_host == null)
            {
                completed?.Invoke(DailyLeaderboardStanding.None);
                return;
            }

            _host.StartCoroutine(SubmitRoutine(playerId, dateKey, score, completed));
        }

        public void GetStanding(string playerId, string dateKey, Action<DailyLeaderboardStanding> completed)
        {
            if (_host == null)
            {
                completed?.Invoke(DailyLeaderboardStanding.None);
                return;
            }

            _host.StartCoroutine(GetStandingRoutine(playerId, dateKey, completed));
        }

        public void GetArchivedStanding(string playerId, string dateKey, Action<DailyLeaderboardQuery> completed)
        {
            if (_host == null)
            {
                completed?.Invoke(DailyLeaderboardQuery.Fail);
                return;
            }

            _host.StartCoroutine(GetArchivedStandingRoutine(playerId, dateKey, completed));
        }

        public void LinkIdentity(PlayerProfile profile, string provider, string idToken, Action<AccountLinkResult> completed)
        {
            if (_host == null || profile == null)
            {
                completed?.Invoke(AccountLinkResult.Fail("Sign-in is unavailable."));
                return;
            }

            _host.StartCoroutine(LinkIdentityRoutine(profile, provider, idToken, completed));
        }

        private IEnumerator SubmitRoutine(
            string playerId,
            string dateKey,
            int score,
            Action<DailyLeaderboardStanding> completed)
        {
            AuthSession session = null;
            yield return EnsureAuth(playerId, result => session = result);
            if (session == null || string.IsNullOrEmpty(session.IdToken))
            {
                completed?.Invoke(DailyLeaderboardStanding.None);
                yield break;
            }

            var addUrl = LeaderboardRoot + "/projects/" + _projectId +
                         "/leaderboards/" + _leaderboardId + "/scores";
            var addBody = "{\"score\":" + Math.Max(0, score) + "}";
            string addJson = null;
            yield return Send("POST", addUrl, session.IdToken, addBody, json => addJson = json);
            if (string.IsNullOrEmpty(addJson) || !TryReadInt(addJson, "rank", out var rank))
            {
                completed?.Invoke(DailyLeaderboardStanding.None);
                yield break;
            }

            var pageUrl = LeaderboardRoot + "/projects/" + _projectId +
                          "/leaderboards/" + _leaderboardId + "/scores?limit=1&offset=0";
            string pageJson = null;
            yield return Send("GET", pageUrl, session.IdToken, null, json => pageJson = json);
            var playerCount = 0;
            if (!string.IsNullOrEmpty(pageJson))
            {
                TryReadInt(pageJson, "total", out playerCount);
            }

            if (playerCount < 1)
            {
                playerCount = 1;
            }

            var displayRank = rank < 1 ? 1 : rank;
            completed?.Invoke(new DailyLeaderboardStanding(true, displayRank, playerCount, score, dateKey));
        }

        private IEnumerator GetStandingRoutine(
            string playerId,
            string dateKey,
            Action<DailyLeaderboardStanding> completed)
        {
            AuthSession session = null;
            yield return EnsureAuth(playerId, result => session = result);
            if (session == null || string.IsNullOrEmpty(session.IdToken) || string.IsNullOrEmpty(session.PlayerId))
            {
                completed?.Invoke(DailyLeaderboardStanding.None);
                yield break;
            }

            var playerUrl = LeaderboardRoot + "/projects/" + _projectId +
                            "/leaderboards/" + _leaderboardId + "/scores/players/" + session.PlayerId;
            string playerJson = null;
            yield return Send("GET", playerUrl, session.IdToken, null, json => playerJson = json);
            if (string.IsNullOrEmpty(playerJson) || !TryReadInt(playerJson, "rank", out var rank))
            {
                completed?.Invoke(DailyLeaderboardStanding.None);
                yield break;
            }

            var pageUrl = LeaderboardRoot + "/projects/" + _projectId +
                          "/leaderboards/" + _leaderboardId + "/scores?limit=1&offset=0";
            string pageJson = null;
            yield return Send("GET", pageUrl, session.IdToken, null, json => pageJson = json);
            var playerCount = 0;
            if (!string.IsNullOrEmpty(pageJson))
            {
                TryReadInt(pageJson, "total", out playerCount);
            }

            if (playerCount < 1)
            {
                playerCount = Math.Max(1, rank);
            }

            TryReadInt(playerJson, "score", out var score);
            var displayRank = rank < 1 ? 1 : rank;
            completed?.Invoke(new DailyLeaderboardStanding(true, displayRank, playerCount, score, dateKey));
        }

        private IEnumerator GetArchivedStandingRoutine(
            string playerId,
            string dateKey,
            Action<DailyLeaderboardQuery> completed)
        {
            AuthSession session = null;
            yield return EnsureAuth(playerId, result => session = result);
            if (session == null || string.IsNullOrEmpty(session.IdToken) || string.IsNullOrEmpty(session.PlayerId))
            {
                completed?.Invoke(DailyLeaderboardQuery.Fail);
                yield break;
            }

            var versionsUrl = LeaderboardRoot + "/projects/" + _projectId +
                              "/leaderboards/" + _leaderboardId + "/versions?limit=20";
            long versionsCode = 0;
            string versionsJson = null;
            yield return SendDetailed("GET", versionsUrl, session.IdToken, null, (code, json) =>
            {
                versionsCode = code;
                versionsJson = json;
            });
            if (versionsCode < 200 || versionsCode >= 300 || string.IsNullOrEmpty(versionsJson))
            {
                completed?.Invoke(DailyLeaderboardQuery.Fail);
                yield break;
            }

            var yesterday = DailyPuzzleSchedule.PreviousDateKey(DateTime.UtcNow);
            var versionId = DailyLeaderboard.FindArchivedVersionId(versionsJson, dateKey, yesterday);
            if (string.IsNullOrEmpty(versionId))
            {
                completed?.Invoke(DailyLeaderboardQuery.Fail);
                yield break;
            }

            var playerUrl = LeaderboardRoot + "/projects/" + _projectId +
                            "/leaderboards/" + _leaderboardId + "/versions/" + Uri.EscapeDataString(versionId) +
                            "/scores/players/" + session.PlayerId;
            long playerCode = 0;
            string playerJson = null;
            yield return SendDetailed("GET", playerUrl, session.IdToken, null, (code, json) =>
            {
                playerCode = code;
                playerJson = json;
            });
            if (playerCode == 404)
            {
                completed?.Invoke(DailyLeaderboardQuery.Ok(DailyLeaderboardStanding.None));
                yield break;
            }

            if (playerCode < 200 || playerCode >= 300 || string.IsNullOrEmpty(playerJson) ||
                !TryReadInt(playerJson, "rank", out var rank))
            {
                completed?.Invoke(DailyLeaderboardQuery.Fail);
                yield break;
            }

            var pageUrl = LeaderboardRoot + "/projects/" + _projectId +
                          "/leaderboards/" + _leaderboardId + "/versions/" + Uri.EscapeDataString(versionId) +
                          "/scores?limit=1&offset=0";
            string pageJson = null;
            yield return Send("GET", pageUrl, session.IdToken, null, json => pageJson = json);
            var playerCount = 0;
            if (!string.IsNullOrEmpty(pageJson))
            {
                TryReadInt(pageJson, "total", out playerCount);
            }

            if (playerCount < 1)
            {
                playerCount = Math.Max(1, rank);
            }

            TryReadInt(playerJson, "score", out var score);
            var displayRank = rank < 1 ? 1 : rank;
            completed?.Invoke(DailyLeaderboardQuery.Ok(
                new DailyLeaderboardStanding(true, displayRank, playerCount, score, dateKey)));
        }

        private IEnumerator WarmUpRoutine(PlayerProfile profile, Action<PlayerProfile> restored)
        {
            AuthSession session = null;
            yield return EnsureAuth(profile.installId, result => session = result);
            PlayerProfile remote = null;
            if (session != null)
            {
                PlayerProfiles.CaptureAuth(profile, session.PlayerId, profile.auth.linkedProvider, profile.auth.externalId);
                yield return PullProfileRoutine(pulled => remote = pulled);
            }

            _warming = false;
            if (PlayerProfiles.ShouldRestoreCloud(profile, remote, false))
            {
                StoreSession(remote.installId, session);
                restored?.Invoke(remote);
                yield break;
            }

            if (session != null)
            {
                QueuePush(profile);
            }

            restored?.Invoke(null);
        }

        private IEnumerator PushDebouncedRoutine()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            var profile = _pendingPush;
            _pushRoutine = null;
            yield return PushNowRoutine(profile);
        }

        private IEnumerator PushNowRoutine(PlayerProfile profile)
        {
            if (profile == null || _pushInFlight)
            {
                yield break;
            }

            _pushInFlight = true;
            AuthSession session = null;
            yield return EnsureAuth(profile.installId, result => session = result);
            if (session == null || string.IsNullOrEmpty(session.IdToken) || string.IsNullOrEmpty(session.PlayerId))
            {
                _pushInFlight = false;
                FinishPush(profile, false);
                yield break;
            }

            var body = "{\"key\":\"" + ProfileCloudKey + "\",\"value\":" + JsonUtility.ToJson(profile) + "}";
            long code = 0;
            yield return SendDetailed(
                "POST",
                CloudSaveRoot + "/data/projects/" + _projectId + "/players/" + session.PlayerId + "/items",
                session.IdToken,
                body,
                (status, _) => code = status);
            _pushInFlight = false;
            FinishPush(profile, code >= 200 && code < 300);
        }

        private void FinishPush(PlayerProfile profile, bool ok)
        {
            if (ok)
            {
                PlayerProfiles.MarkCloudSaveComplete(profile);
                PlayerProfileStore.Save(profile);
                _pushRetryCount = 0;
                if (_pendingPush != null &&
                    _pendingPush != profile &&
                    PlayerProfiles.HasPendingCloudSave(_pendingPush))
                {
                    QueuePush(_pendingPush);
                }

                return;
            }

            PlayerProfiles.MarkCloudSavePending(profile);
            PlayerProfileStore.Save(profile);
            SchedulePushRetry();
        }

        private void SchedulePushRetry()
        {
            if (_host == null || _pushRetryRoutine != null || _pushRetryCount >= 8)
            {
                return;
            }

            _pushRetryRoutine = _host.StartCoroutine(PushRetryRoutine());
        }

        private IEnumerator PushRetryRoutine()
        {
            _pushRetryCount++;
            yield return new WaitForSecondsRealtime(Mathf.Min(10f, 1.25f * _pushRetryCount));
            _pushRetryRoutine = null;
            var profile = _pendingPush;
            if (profile == null || !PlayerProfiles.HasPendingCloudSave(profile) || _pushInFlight)
            {
                yield break;
            }

            yield return PushNowRoutine(profile);
        }

        private IEnumerator PullProfileRoutine(Action<PlayerProfile> completed)
        {
            var cached = ReadCachedSession(PlayerPrefs.GetString(InstallKey, ""));
            if (cached == null || string.IsNullOrEmpty(cached.IdToken) || string.IsNullOrEmpty(cached.PlayerId))
            {
                completed?.Invoke(null);
                yield break;
            }

            var url = CloudSaveRoot + "/data/projects/" + _projectId + "/players/" + cached.PlayerId +
                      "/items?keys=" + ProfileCloudKey;
            string json = null;
            yield return Send("GET", url, cached.IdToken, null, text => json = text);
            completed?.Invoke(ParseCloudProfile(json));
        }

        private IEnumerator UnlinkRoutine(string externalId, string idProvider)
        {
            var cached = ReadCachedSession(PlayerPrefs.GetString(InstallKey, ""));
            if (cached == null || string.IsNullOrEmpty(cached.IdToken) || string.IsNullOrEmpty(externalId))
            {
                yield break;
            }

            var body = "{\"externalId\":\"" + JsonEscape(externalId) + "\"}";
            yield return Send(
                "POST",
                AuthRoot + "/authentication/unlink/" + idProvider,
                cached.IdToken,
                body,
                _ => { });
        }

        private IEnumerator DeleteAccountRoutine(PlayerProfile profile, Action completed)
        {
            var installId = profile != null ? profile.installId : PlayerPrefs.GetString(InstallKey, "");
            var session = ReadCachedSession(installId);
            if (session != null && !string.IsNullOrEmpty(session.SessionToken))
            {
                AuthSession refreshed = null;
                yield return SignInWithSession(session.SessionToken, result => refreshed = result);
                if (refreshed != null)
                {
                    session = refreshed;
                }
            }

            if (session != null && !string.IsNullOrEmpty(session.IdToken) && !string.IsNullOrEmpty(session.PlayerId))
            {
                yield return Send(
                    "DELETE",
                    CloudSaveRoot + "/data/projects/" + _projectId + "/players/" + session.PlayerId +
                    "/items/" + ProfileCloudKey,
                    session.IdToken,
                    null,
                    _ => { });
                yield return Send(
                    "DELETE",
                    AuthRoot + "/users/" + session.PlayerId,
                    session.IdToken,
                    null,
                    _ => { });
            }

            ClearSession();
            completed?.Invoke();
        }

        private IEnumerator LinkIdentityRoutine(
            PlayerProfile profile,
            string provider,
            string idToken,
            Action<AccountLinkResult> completed)
        {
            if (string.IsNullOrEmpty(idToken) || (provider != "apple" && provider != "google"))
            {
                completed?.Invoke(AccountLinkResult.Fail("Sign-in is unavailable."));
                yield break;
            }

            var installId = profile.installId;
            AuthSession session = null;
            yield return EnsureAuth(installId, result => session = result);
            var previousPlayerId = session != null ? session.PlayerId : profile.auth.unityPlayerId;
            var body = "{\"idToken\":\"" + JsonEscape(idToken) + "\",\"token\":\"" + JsonEscape(idToken) + "\"}";
            var url = AuthRoot + "/authentication/" + provider;
            var bearer = session != null ? session.IdToken : "";
            long code = 0;
            string json = null;
            yield return SendDetailed("POST", url, bearer, body, (status, text) =>
            {
                code = status;
                json = text;
            });

            if (code < 200 || code >= 300)
            {
                yield return SendDetailed("POST", url, null, body, (status, text) =>
                {
                    code = status;
                    json = text;
                });
            }

            var linked = ParseAuth(json);
            if (linked == null || code < 200 || code >= 300)
            {
                completed?.Invoke(AccountLinkResult.Fail(ParseAuthError(json, code)));
                yield break;
            }

            var signedIntoExisting = !string.IsNullOrEmpty(previousPlayerId) &&
                !string.IsNullOrEmpty(linked.PlayerId) &&
                previousPlayerId != linked.PlayerId;
            StoreSession(installId, linked);
            PlayerPrefs.SetString(LinkedProviderKey, provider);
            PlayerPrefs.Save();
            PlayerProfiles.CaptureAuth(profile, linked.PlayerId, provider, linked.ExternalId);

            PlayerProfile remote = null;
            yield return PullProfileRoutine(pulled => remote = pulled);
            if (PlayerProfiles.ShouldRestoreCloud(profile, remote, signedIntoExisting))
            {
                PlayerProfiles.CaptureAuth(remote, linked.PlayerId, provider, linked.ExternalId);
                StoreSession(remote.installId, linked);
                completed?.Invoke(AccountLinkResult.Restore(linked.PlayerId, provider, remote));
                yield break;
            }

            completed?.Invoke(AccountLinkResult.Linked(linked.PlayerId, provider));
        }

        private IEnumerator EnsureAuth(string installId, Action<AuthSession> completed)
        {
            if (string.IsNullOrEmpty(_projectId))
            {
                completed?.Invoke(null);
                yield break;
            }

            var cached = ReadCachedSession(installId);
            if (cached != null && !string.IsNullOrEmpty(cached.IdToken) && !string.IsNullOrEmpty(cached.SessionToken))
            {
                AuthSession refreshed = null;
                yield return SignInWithSession(cached.SessionToken, result => refreshed = result);
                if (refreshed != null)
                {
                    StoreSession(installId, refreshed);
                    completed?.Invoke(refreshed);
                    yield break;
                }
            }

            AuthSession created = null;
            yield return SignInAnonymous(result => created = result);
            if (created != null)
            {
                StoreSession(installId, created);
            }

            completed?.Invoke(created);
        }

        private IEnumerator SignInAnonymous(Action<AuthSession> completed)
        {
            yield return Send(
                "POST",
                AuthRoot + "/authentication/anonymous",
                null,
                "{}",
                json => completed?.Invoke(ParseAuth(json)));
        }

        private IEnumerator SignInWithSession(string sessionToken, Action<AuthSession> completed)
        {
            var body = "{\"sessionToken\":\"" + JsonEscape(sessionToken) + "\"}";
            yield return Send(
                "POST",
                AuthRoot + "/authentication/session-token",
                null,
                body,
                json => completed?.Invoke(ParseAuth(json)));
        }

        private IEnumerator Send(
            string method,
            string url,
            string bearer,
            string body,
            Action<string> completed)
        {
            yield return SendDetailed(method, url, bearer, body, (code, json) =>
            {
                completed?.Invoke(code >= 200 && code < 300 ? json : null);
            });
        }

        private IEnumerator SendDetailed(
            string method,
            string url,
            string bearer,
            string body,
            Action<long, string> completed)
        {
            var request = new UnityWebRequest(url, method)
            {
                timeout = 8,
                downloadHandler = new DownloadHandlerBuffer()
            };
            if (!string.IsNullOrEmpty(body))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            }

            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("ProjectId", _projectId);
            request.SetRequestHeader("UnityEnvironment", _environmentName);
            if (!string.IsNullOrEmpty(bearer))
            {
                request.SetRequestHeader("Authorization", "Bearer " + bearer);
            }

            yield return request.SendWebRequest();
            var code = request.responseCode;
            var json = request.downloadHandler != null ? request.downloadHandler.text : null;
            request.Dispose();
            completed?.Invoke(code, json);
        }

        private static Config LoadConfig()
        {
            var asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
            {
                return new Config();
            }

            try
            {
                return JsonUtility.FromJson<Config>(asset.text) ?? new Config();
            }
            catch (ArgumentException)
            {
                return new Config();
            }
        }

        private static AuthSession ParseAuth(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return null;
            }

            var parsed = JsonUtility.FromJson<AuthResponse>(json);
            if (parsed == null || string.IsNullOrEmpty(parsed.idToken))
            {
                return null;
            }

            return new AuthSession(parsed.userId, parsed.idToken, parsed.sessionToken, ReadExternalId(parsed));
        }

        private static AuthSession ReadCachedSession(string installId)
        {
            if (PlayerPrefs.GetString(InstallKey, "") != (installId ?? ""))
            {
                return null;
            }

            var idToken = PlayerPrefs.GetString(IdTokenKey, "");
            var sessionToken = PlayerPrefs.GetString(SessionTokenKey, "");
            var playerId = PlayerPrefs.GetString(PlayerIdKey, "");
            if (string.IsNullOrEmpty(idToken) || string.IsNullOrEmpty(sessionToken))
            {
                return null;
            }

            return new AuthSession(playerId, idToken, sessionToken, "");
        }

        private static void StoreSession(string installId, AuthSession session)
        {
            PlayerPrefs.SetString(InstallKey, installId ?? "");
            PlayerPrefs.SetString(PlayerIdKey, session.PlayerId ?? "");
            PlayerPrefs.SetString(IdTokenKey, session.IdToken ?? "");
            PlayerPrefs.SetString(SessionTokenKey, session.SessionToken ?? "");
            PlayerPrefs.Save();
        }

        private static bool TryReadInt(string json, string key, out int value)
        {
            value = 0;
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(key))
            {
                return false;
            }

            var needle = "\"" + key + "\":";
            var index = json.IndexOf(needle, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                return false;
            }

            index += needle.Length;
            while (index < json.Length && (json[index] == ' ' || json[index] == '\n' || json[index] == '\r'))
            {
                index++;
            }

            var end = index;
            if (end < json.Length && json[end] == '-')
            {
                end++;
            }

            while (end < json.Length && json[end] >= '0' && json[end] <= '9')
            {
                end++;
            }

            return end > index && int.TryParse(json.Substring(index, end - index), out value);
        }

        private static PlayerProfile ParseCloudProfile(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return null;
            }

            var parsed = JsonUtility.FromJson<CloudSaveList>(json);
            if (parsed?.results != null)
            {
                for (var i = 0; i < parsed.results.Length; i++)
                {
                    if (parsed.results[i] != null &&
                        parsed.results[i].key == ProfileCloudKey &&
                        PlayerProfiles.LooksIntact(parsed.results[i].value))
                    {
                        PlayerProfiles.Clamp(parsed.results[i].value);
                        return parsed.results[i].value;
                    }
                }
            }

            var valueJson = ExtractJsonObject(json, "value");
            if (PlayerProfiles.TryParse(valueJson, out var profile))
            {
                return profile;
            }

            return null;
        }

        private static string ParseAuthError(string json, long code)
        {
            var text = json ?? "";
            if (text.IndexOf("already linked", StringComparison.OrdinalIgnoreCase) >= 0 ||
                text.IndexOf("ACCOUNT_ALREADY_LINKED", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "That account is already used.";
            }

            if (text.IndexOf("invalid audience", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Apple is not configured for this app.";
            }

            if (code == 401 || code == 403)
            {
                return "Could not link that account.";
            }

            return "Could not link that account.";
        }

        private static string IdProviderPath(string provider)
        {
            if (provider == "google")
            {
                return "google.com";
            }

            if (!string.IsNullOrEmpty(provider) && provider.IndexOf('.') >= 0)
            {
                return provider;
            }

            return "apple.com";
        }

        private static string ReadExternalId(AuthResponse parsed)
        {
            if (parsed?.externalIds == null)
            {
                return "";
            }

            for (var i = 0; i < parsed.externalIds.Length; i++)
            {
                var row = parsed.externalIds[i];
                if (row != null && !string.IsNullOrEmpty(row.externalId))
                {
                    return row.externalId;
                }
            }

            return "";
        }

        private static string JsonEscape(string value)
        {
            return (value ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        private static string ExtractJsonObject(string json, string key)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(key))
            {
                return "";
            }

            var needle = "\"" + key + "\":";
            var index = json.IndexOf(needle, StringComparison.Ordinal);
            if (index < 0)
            {
                return "";
            }

            index += needle.Length;
            while (index < json.Length && char.IsWhiteSpace(json[index]))
            {
                index++;
            }

            if (index >= json.Length || json[index] != '{')
            {
                return "";
            }

            var depth = 0;
            var start = index;
            for (var i = index; i < json.Length; i++)
            {
                if (json[i] == '{')
                {
                    depth++;
                }
                else if (json[i] == '}')
                {
                    depth--;
                    if (depth == 0)
                    {
                        return json.Substring(start, i - start + 1);
                    }
                }
            }

            return "";
        }

        [Serializable]
        private sealed class Config
        {
            public string leaderboardId = DailyLeaderboard.UnityBoardId;
            public string environmentName = "production";
        }

        [Serializable]
        private sealed class AuthResponse
        {
            public string userId;
            public string idToken;
            public string sessionToken;
            public ExternalIdRow[] externalIds;
        }

        [Serializable]
        private sealed class ExternalIdRow
        {
            public string providerId;
            public string externalId;
        }

        [Serializable]
        private sealed class CloudSaveList
        {
            public CloudSaveItem[] results;
        }

        [Serializable]
        private sealed class CloudSaveItem
        {
            public string key;
            public PlayerProfile value;
        }

        private sealed class AuthSession
        {
            public AuthSession(string playerId, string idToken, string sessionToken, string externalId)
            {
                PlayerId = playerId;
                IdToken = idToken;
                SessionToken = sessionToken;
                ExternalId = externalId ?? "";
            }

            public string PlayerId { get; }
            public string IdToken { get; }
            public string SessionToken { get; }
            public string ExternalId { get; }
        }
    }

    public sealed class AccountLinkResult
    {
        public bool Ok;
        public bool RestoredExistingAccount;
        public string PlayerId;
        public string LinkedProvider;
        public string Error;
        public PlayerProfile RestoredProfile;

        public static AccountLinkResult Fail(string error)
        {
            return new AccountLinkResult
            {
                Error = string.IsNullOrEmpty(error) ? "Could not link that account." : error
            };
        }

        public static AccountLinkResult Linked(string playerId, string provider)
        {
            return new AccountLinkResult
            {
                Ok = true,
                PlayerId = playerId ?? "",
                LinkedProvider = provider ?? ""
            };
        }

        public static AccountLinkResult Restore(string playerId, string provider, PlayerProfile profile)
        {
            return new AccountLinkResult
            {
                Ok = true,
                RestoredExistingAccount = true,
                PlayerId = playerId ?? "",
                LinkedProvider = provider ?? "",
                RestoredProfile = profile
            };
        }
    }
}
