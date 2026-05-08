


using UnityEditor;
using UnityEngine.Networking;


using System.Threading.Tasks;
using UnityEngine;

using System.IO.Compression;


namespace Arbelos.BuildUtility
{
    static class Utilities
    {
        public static string GetFriendlyBuildTarget()
        {
            switch (EditorUserBuildSettings.activeBuildTarget)
            {
                case BuildTarget.Android:
                    {
                        return "android";
                    }
                case BuildTarget.iOS:
                    {
                        return "ios";
                    }
                case BuildTarget.StandaloneLinux64:
                    {
                        return "standalonelinux64";
                    }
                case BuildTarget.StandaloneOSX:
                    {
                        return "standaloneosx";
                    }
                case BuildTarget.StandaloneWindows64:
                    {
                        return "standalonewindows64";
                    }
                case BuildTarget.WebGL:
                    {
                        return "webgl";
                    }
                default:
                    return "android";

            }
        }

        public static async Task SendRequest(UnityWebRequest request)
        {
            var operation = request.SendWebRequest();

            while (!operation.isDone)
            {
                await Task.Yield();
            }

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("File uploaded successfully.");
            }
            else
            {
                Debug.LogError($"Error uploading file: {request.error} - Response Code: {request.responseCode}");
                Debug.LogError($"Response: {request.downloadHandler.text}");
            }
        }

        public static void ZipFolder(string sourceFolder, string zipPath)
        {
            if (System.IO.File.Exists(zipPath))
                System.IO.File.Delete(zipPath);

            ZipFile.CreateFromDirectory(sourceFolder, zipPath, System.IO.Compression.CompressionLevel.Optimal, false);
        }
    }
}