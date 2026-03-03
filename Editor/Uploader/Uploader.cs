
using System;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;
using Arbelos.BuildUtility.Runtime;

namespace Arbelos.BuildUtility
{
    [Serializable]
    public class PresignData
    {
        public string uploadUrl;
        public int expiresInMinutes;
    }

    static class Uploader
    {
        public static async Task UploadAddressables(string sdkDevKey, Game game, string version)
        {
            string localBuildPath = $"{Directory.GetCurrentDirectory()}/ServerData/{EditorUserBuildSettings.activeBuildTarget.ToString()}";
            string containerName = Utilities.GetFriendlyBuildTarget();
            ProjectData currentProjectData = Resources.Load<ProjectData>("BuildUtilityProjectData");

            string baseURL = "https://getuploadurl-t6rhygbsvq-uc.a.run.app";

            string[] files = Directory.GetFiles(localBuildPath, "*", SearchOption.AllDirectories);

            string zipPath = CreateZipPath(localBuildPath, game.title);

            Utilities.ZipFolder(localBuildPath, zipPath);

            string obj = await GetPreSignedURL(baseURL, sdkDevKey, game.id, version, zipPath);

            PresignData data = JsonUtility.FromJson<PresignData>(obj);
            // Debug.Log($"presignedURL {data.uploadUrl}");

            string blobName = zipPath.Replace("\\", "/");

            byte[] fileData = File.ReadAllBytes(zipPath);
            string dateHeader = DateTime.UtcNow.ToString("R");
            string contentLength = fileData.Length.ToString();

            Debug.Log($"Uploading {blobName} to {data.uploadUrl}");

            UnityWebRequest request = new UnityWebRequest(data.uploadUrl, "PUT");
            request.uploadHandler = new UploadHandlerRaw(fileData);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("x-ms-blob-type", "BlockBlob");
            request.SetRequestHeader("x-ms-date", dateHeader);
            request.SetRequestHeader("x-ms-version", "2019-12-12");
            request.SetRequestHeader("Content-Type", "application/octet-stream");

            await Utilities.SendRequest(request);
        }

        public static async Task<string> GetPreSignedURL(string baseURL, string sdkDevKey, string gameId, string version, string fileName)
        {
            string builtURL = $"{baseURL}?gameId={gameId}&versionId={version}&filename={fileName}";
            Debug.Log($"builtURL {builtURL}");

            UnityWebRequest request = new UnityWebRequest(builtURL, "GET");
            request.SetRequestHeader("vizplay-sdk", sdkDevKey);
            request.downloadHandler = new DownloadHandlerBuffer();
            await Utilities.SendRequest(request);

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"request {request.downloadHandler.text}");
                string responseBody = request.downloadHandler.text;
                Debug.Log(responseBody);
                return responseBody;
            }
            else
            {
                Debug.LogError(request.error);
            }

            return "";
        }

        public static string CreateZipPath(string localBuildPath, string gameName)
        {
            string buildTarget = Path.GetFileName(
                localBuildPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            );

            var parentDir = Directory.GetParent(localBuildPath);

            if (parentDir == null)
                throw new System.Exception("Invalid build path");

            string zipFileName = $"{gameName}_{buildTarget}.zip";

            return Path.Combine(parentDir.FullName, zipFileName);
        }
    }

}