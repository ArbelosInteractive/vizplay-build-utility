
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
        public static async Task UploadAddressables(string sdkDevKey)
        {
            string localBuildPath = $"{Directory.GetCurrentDirectory()}/ServerData/{EditorUserBuildSettings.activeBuildTarget.ToString()}";
            string containerName = Utilities.GetFriendlyBuildTarget();
            ProjectData currentProjectData = Resources.Load<ProjectData>("BuildUtilityProjectData");

            string baseURL = "https://getuploadurl-t6rhygbsvq-uc.a.run.app";

            string[] files = Directory.GetFiles(localBuildPath, "*", SearchOption.AllDirectories);
           
            foreach (string filePath in files)
            {
                string obj = await GetPreSignedURL(baseURL, sdkDevKey, "MyGame", filePath);
                PresignData data = JsonUtility.FromJson<PresignData>(obj);
                Debug.Log($"presignedURL {data.uploadUrl}");

                string blobName = Path.GetRelativePath(localBuildPath, filePath).Replace("\\", "/");
                //string uploadUrl = $"{currentProjectData.azureStorageAccountURL}/{containerName}/{blobName}";

                byte[] fileData = File.ReadAllBytes(filePath);
                string dateHeader = DateTime.UtcNow.ToString("R");
                string contentLength = fileData.Length.ToString();
                //string authorizationHeader = GetAuthorizationHeader("PUT", contentLength, blobName, dateHeader, sharedKey);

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
        }

        public static async Task<string> GetPreSignedURL(string baseURL, string sdkDevKey, string game, string fileName)
        {
            string builtURL = $"{baseURL}?game={game}&filename={fileName}";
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
    }
}
